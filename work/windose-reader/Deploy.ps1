# Local, reversible install. Never edit a save, engine library or the Forge ledger.
[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('Install','Verify','VerifyRuntime','VerifyMenu','Rollback')][string]$Action)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Target.ps1"
$statusFile = Join-Path $game 'WindoseReader.status'
$reader = Join-Path $managed 'WindoseReader.dll'
$native = Join-Path $data 'Plugins\x86_64\prism.dll'
$original = Join-Path $backup 'Assembly-CSharp.dll.original'

function CheckHash([string]$File,[string]$Hash) {
    AssertLocalPath $File
    if (!(Test-Path -LiteralPath $File -PathType Leaf) -or (Get-FileHash -LiteralPath $File).Hash -ne $Hash) {
        throw "Missing or changed: $(Split-Path $File -Leaf). Refusing to proceed."
    }
}
function CheckTarget($State) {
    if ($State.target -cne $package -or $State.prismSha256 -ne $prismHash -or $State.originalSha256 -ne $cleanHash) {
        throw 'Manifest does not match this game package.'
    }
}
function VerifyFiles($State) {
    CheckTarget $State
    CheckHash $original $cleanHash
    CheckHash $main $State.patchedSha256
    CheckHash $reader $State.readerSha256
    CheckHash $native $prismHash
    Write-Host 'PASS: installed Assembly-CSharp, WindoseReader, prism.dll and clean backup hashes.'
}
function Record($State, [string]$Phase) {
    $State.status = $Phase
    $State.updatedAt = [DateTime]::UtcNow.ToString('o')
    $State | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $record -Encoding utf8
}
foreach ($path in $reader,$native,$statusFile,$original) { AssertLocalPath $path }
$readOnly = $Action -in @('Verify','VerifyRuntime','VerifyMenu')
if (!$readOnly -and (Get-Process -Name Windose -ErrorAction SilentlyContinue)) { throw 'Close Windose before making changes.' }
$state = if (Test-Path -LiteralPath $record) { Get-Content -LiteralPath $record -Raw | ConvertFrom-Json }
if ($state) { CheckTarget $state }
if ($readOnly) {
    if (!$state -or $state.status -ne 'installed') { throw 'No completed Prism installation.' }
    VerifyFiles $state
    if ($Action -in @('VerifyRuntime','VerifyMenu')) {
        if (!(Test-Path -LiteralPath $statusFile -PathType Leaf)) { throw 'No startup status from this installation yet.' }
        $status = Get-Item -LiteralPath $statusFile
        if ($status.LastWriteTimeUtc -lt ([datetime]$state.updatedAt).ToUniversalTime() -or
            (Get-Content -LiteralPath $statusFile -Raw) -notmatch '^WindoseReader startup accepted Prism/(\w+)(?: menu=(\w+) view=[A-Za-z]+ pos=\d+/\d+ moved=[01])?$') {
            throw 'No successful Prism startup request from this installation.'
        }
        Write-Host "PASS: game startup request accepted by Prism/$($Matches[1])."
        if ($Action -eq 'VerifyMenu') {
            if (!$Matches.ContainsKey(2)) { throw 'No accepted focused item announcement from this installation yet.' }
            Write-Host "PASS: focused item announcement accepted by Prism/$($Matches[2])."
        }
    }
    return
}
if ($Action -eq 'Install' -and $state -and $state.status -eq 'installed') {
    VerifyFiles $state
    CheckHash "$out\Assembly-CSharp.dll.preview" $state.patchedSha256
    CheckHash "$out\WindoseReader.dll" $state.readerSha256
    Write-Host 'Already installed, no files written.'
    return
}
$transaction = Join-Path $backup ([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fffffff'))
function Restore($State) {
    CheckHash $original $cleanHash
    $hash = (Get-FileHash -LiteralPath $main).Hash
    if ($hash -notin @($State.patchedSha256, $cleanHash)) { throw 'Game updated externally. Rollback refused.' }
    if (Test-Path -LiteralPath $reader) { CheckHash $reader $State.readerSha256 }
    if (Test-Path -LiteralPath $native) { CheckHash $native $prismHash }
    if ($hash -ne $cleanHash) {
        # The workspace and game may be on different volumes; Replace is
        # same-volume only. Keep the verified patched file, then restore.
        [IO.File]::Copy($main,"$transaction\patched.saved",$true)
        [IO.File]::Copy($original,"$transaction\restore.tmp",$true)
        CheckHash "$transaction\restore.tmp" $cleanHash
        [IO.File]::Copy("$transaction\restore.tmp",$main,$true)
    }
    CheckHash $main $cleanHash
    # Archive only the two verified files owned by this installation.
    if (Test-Path -LiteralPath $reader) { Move-Item -LiteralPath $reader -Destination "$transaction\reader.saved" }
    if (Test-Path -LiteralPath $native) { Move-Item -LiteralPath $native -Destination "$transaction\prism.saved" }
    if ((Test-Path -LiteralPath $statusFile) -and (Get-Content -LiteralPath $statusFile -Raw) -match '^WindoseReader startup ') {
        Move-Item -LiteralPath $statusFile -Destination "$transaction\startup.saved"
    }
    Record $State 'rolled-back'
    Write-Host 'PASS: exact original restored and added libraries archived.'
}
if ($Action -eq 'Rollback') {
    if (!$state -or $state.status -notin @('installing','installed')) { throw 'No installation to roll back.' }
    New-Item -ItemType Directory -Path $transaction | Out-Null
    Restore $state
    return
}
if ($state -and $state.status -ne 'rolled-back') { throw 'Pending transaction. Review and roll back first.' }
CheckHash $main $cleanHash
AssertLocalPath "$out\build.json"
$build = Get-Content -LiteralPath "$out\build.json" -Raw | ConvertFrom-Json
CheckTarget $build
CheckHash "$out\Assembly-CSharp.dll.preview" $build.patchedSha256
CheckHash "$out\WindoseReader.dll" $build.readerSha256
CheckHash "$out\prism.dll" $prismHash
CheckHash $prism $prismHash
foreach ($path in $reader,$native,$statusFile,"$game\prism.dll","$data\Managed\prism.dll") {
    if (Test-Path -LiteralPath $path) { throw 'Conflicting pre-existing library; nothing overwritten.' }
}
$state = [pscustomobject]@{
    target=$package; status=''; updatedAt=''; originalSha256=$cleanHash; prismSha256=$prismHash
    patchedSha256=$build.patchedSha256; readerSha256=$build.readerSha256
}
if ($state.patchedSha256 -eq $cleanHash) { throw 'Missing preview changes.' }
if (!(Test-Path -LiteralPath "$data\Plugins\x86_64" -PathType Container)) { throw 'Missing x64 plugin directory.' }
if (!(Test-Path -LiteralPath "$workspace\reports")) { New-Item -ItemType Directory -Path "$workspace\reports" | Out-Null }
if (!(Test-Path -LiteralPath $backup)) { New-Item -ItemType Directory -Path $backup | Out-Null }
New-Item -ItemType Directory -Path $transaction | Out-Null
if (!(Test-Path -LiteralPath $original)) { [IO.File]::Copy($main,$original) }
CheckHash $original $cleanHash
    [IO.File]::Copy("$out\Assembly-CSharp.dll.preview","$transaction\patched.tmp",$true)
    CheckHash "$transaction\patched.tmp" $state.patchedSha256
Record $state 'installing'
try {
    [IO.File]::Copy("$out\prism.dll",$native)
    [IO.File]::Copy("$out\WindoseReader.dll",$reader)
    CheckHash $main $cleanHash
    # Same verified transaction without cross-volume File.Replace.
    [IO.File]::Copy($main,"$transaction\before.saved",$true)
    CheckHash "$transaction\before.saved" $cleanHash
    [IO.File]::Copy("$transaction\patched.tmp",$main,$true)
    VerifyFiles $state
    Record $state 'installed'
} catch {
    Restore $state
    throw
}
