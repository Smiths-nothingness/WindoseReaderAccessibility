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

function CheckFile([string]$File,[string]$Label) {
    AssertLocalPath $File
    if (!(Test-Path -LiteralPath $File -PathType Leaf)) {
        throw "Missing: $Label. Refusing to proceed."
    }
}
function CheckTarget($State) {
    if ($State.target -cne $package) {
        throw 'Manifest does not match this game package.'
    }
}
function VerifyFiles($State) {
    CheckTarget $State
    CheckFile $original 'clean backup'
    CheckFile $main 'Assembly-CSharp.dll'
    CheckFile $reader 'WindoseReader.dll'
    CheckFile $native 'prism.dll'
    Write-Host 'PASS: installed Assembly-CSharp, WindoseReader and prism.dll are present.'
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
    Write-Host 'Already installed, no files written.'
    return
}
$transaction = Join-Path $backup ([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fffffff'))
function Restore($State) {
    if (!(Test-Path -LiteralPath $original -PathType Leaf)) { throw 'Missing clean backup. Rollback refused.' }
    [IO.File]::Copy($main,"$transaction\patched.saved",$true)
    [IO.File]::Copy($original,"$transaction\restore.tmp",$true)
    [IO.File]::Copy("$transaction\restore.tmp",$main,$true)
    # Archive only the two files owned by this installation.
    if (Test-Path -LiteralPath $reader) { Move-Item -LiteralPath $reader -Destination "$transaction\reader.saved" }
    if (Test-Path -LiteralPath $native) { Move-Item -LiteralPath $native -Destination "$transaction\prism.saved" }
    if ((Test-Path -LiteralPath $statusFile) -and (Get-Content -LiteralPath $statusFile -Raw) -match '^WindoseReader startup ') {
        Move-Item -LiteralPath $statusFile -Destination "$transaction\startup.saved"
    }
    Record $State 'rolled-back'
    Write-Host 'PASS: original restored and added libraries archived.'
}
if ($Action -eq 'Rollback') {
    if (!$state -or $state.status -notin @('installing','installed')) { throw 'No installation to roll back.' }
    New-Item -ItemType Directory -Path $transaction | Out-Null
    Restore $state
    return
}
if ($state -and $state.status -ne 'rolled-back') { throw 'Pending transaction. Review and roll back first.' }
AssertLocalPath "$out\build.json"
$build = Get-Content -LiteralPath "$out\build.json" -Raw | ConvertFrom-Json
CheckTarget $build
CheckFile "$out\Assembly-CSharp.dll.preview" 'Assembly-CSharp.dll.preview'
CheckFile "$out\WindoseReader.dll" 'WindoseReader.dll'
CheckFile "$out\prism.dll" 'out\prism.dll'
CheckFile $prism 'vendor\prism.dll'
foreach ($path in $reader,$native,$statusFile,"$game\prism.dll","$data\Managed\prism.dll") {
    if (Test-Path -LiteralPath $path) { throw 'Conflicting pre-existing library; nothing overwritten.' }
}
$state = [pscustomobject]@{
    target=$package; status=''; updatedAt=''
}
if (!(Test-Path -LiteralPath "$data\Plugins\x86_64" -PathType Container)) { throw 'Missing x64 plugin directory.' }
if (!(Test-Path -LiteralPath "$workspace\reports")) { New-Item -ItemType Directory -Path "$workspace\reports" | Out-Null }
if (!(Test-Path -LiteralPath $backup)) { New-Item -ItemType Directory -Path $backup | Out-Null }
New-Item -ItemType Directory -Path $transaction | Out-Null
if (!(Test-Path -LiteralPath $original)) { [IO.File]::Copy($main,$original) }
[IO.File]::Copy("$out\Assembly-CSharp.dll.preview","$transaction\patched.tmp",$true)
Record $state 'installing'
try {
    [IO.File]::Copy("$out\prism.dll",$native)
    [IO.File]::Copy("$out\WindoseReader.dll",$reader)
    [IO.File]::Copy($main,"$transaction\before.saved",$true)
    [IO.File]::Copy("$transaction\patched.tmp",$main,$true)
    VerifyFiles $state
    Record $state 'installed'
} catch {
    Restore $state
    throw
}
