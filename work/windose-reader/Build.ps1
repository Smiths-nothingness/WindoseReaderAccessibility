# Run with PowerShell 7. Offline build, no SDK/loader required.
[CmdletBinding()]
param(
    [string]$CecilDir = "$env:USERPROFILE\.nuget\packages\mono.cecil\0.11.6\lib\net40",
    [switch]$SpeakTest
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot\Target.ps1"
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$original = (Get-FileHash -LiteralPath $main -Algorithm SHA256).Hash
if ($original -ne $cleanHash) {
    throw 'Unrecognized game assembly. Review the JINE UI and dialog targets for this build first.'
}
# Only the six type names are taken from the workspace plan, not paths or binaries.
$plan = Get-Content -Raw -LiteralPath "$workspace\games\windose\02-decide\plan.json" -Encoding UTF8 | ConvertFrom-Json
$dialogs = @(foreach ($point in $plan.patchPoints) {
    if ($point.target -notmatch '^Assembly-CSharp\.dll!/(ngov3\.\w+Dialog):OnLanguageChanged$') {
        throw 'Expected only the Windose dialog targets in this plan.'
    }
    $Matches[1]
})
if ($dialogs.Count -ne 6) { throw 'Expected six dialog targets.' }
if (!(Test-Path -LiteralPath $out)) { New-Item -ItemType Directory -Path $out | Out-Null }
foreach ($item in Get-ChildItem -LiteralPath $out -Force) { AssertLocalPath $item.FullName }
foreach ($file in 'Mono.Cecil.dll','Mono.Cecil.Rocks.dll') {
    Copy-Item -LiteralPath (Join-Path $CecilDir $file) -Destination $out
}
# Pin the exact user-supplied x64 ABI; fail before executing a different binary.
if ((Get-FileHash -LiteralPath $prism).Hash -ne $prismHash) { throw 'Unrecognized prism.dll.' }
Copy-Item -LiteralPath $prism -Destination $out
if ((Get-FileHash -LiteralPath "$out\prism.dll").Hash -ne $prismHash) { throw 'Prism copy mismatch.' }
function Compile([string[]]$Parameters) {
    & "$fx\csc.exe" /nologo /noconfig /utf8output /optimize+ /warnaserror+ @Parameters
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed ($LASTEXITCODE)." }
}
$oldLib = $env:LIB
try {
    $env:LIB = '' # no unrelated Visual C++ paths
    # The stripped mscorlib has the runtime setter but lacks the C# property metadata.
    # Unity also declares unused Span overloads (CS1684); Preview resolves all APIs actually emitted against the game.
    Compile @('/target:library', '/nostdlib+', '/nowarn:1684', "/r:$fx\mscorlib.dll", "/r:$managed\UnityEngine.CoreModule.dll", "/r:$managed\UnityEngine.IMGUIModule.dll",
        "/r:$managed\UnityEngine.UI.dll", "/r:$managed\UnityEngine.UIModule.dll", "/r:$managed\UnityEngine.InputLegacyModule.dll",
        "/r:$managed\UnityEngine.TextRenderingModule.dll", "/r:$managed\Unity.TextMeshPro.dll",
        "/out:$out\WindoseReader.dll", "$PSScriptRoot\Prism.cs", "$PSScriptRoot\Loc.cs", "$PSScriptRoot\Reader.cs", "$PSScriptRoot\Speech.cs", "$PSScriptRoot\Automation.cs",
        "$PSScriptRoot\TransformationDescription.cs", "$PSScriptRoot\TextEditing.cs",
        "$PSScriptRoot\Focus.cs", "$PSScriptRoot\GameUI.cs", "$PSScriptRoot\Navigator.cs")
    Compile @('/platform:x64', "/r:$out\WindoseReader.dll", "/out:$out\ReaderTests.exe", "$PSScriptRoot\ReaderTests.cs")
    Compile @('/platform:x64', '/r:System.Core.dll', '/r:System.dll', "/r:$out\Mono.Cecil.dll", "/r:$out\Mono.Cecil.Rocks.dll",
        "/out:$out\Preview.exe", "$PSScriptRoot\Preview.cs")
    if ($SpeakTest) { & "$out\ReaderTests.exe" --speak } else { & "$out\ReaderTests.exe" }
    if ($LASTEXITCODE -ne 0) { throw "Reader tests failed ($LASTEXITCODE)." }
    & "$out\Preview.exe" $managed @dialogs
    if ($LASTEXITCODE -ne 0) { throw "Preview failed ($LASTEXITCODE)." }
} finally {
    $env:LIB = $oldLib
    if ((Get-FileHash -LiteralPath $main -Algorithm SHA256).Hash -ne $original) {
        throw 'Game assembly changed while building.'
    }
}
[pscustomobject]@{
    target=$package; originalSha256=$original; prismSha256=$prismHash
    patchedSha256=(Get-FileHash -LiteralPath "$out\Assembly-CSharp.dll.preview").Hash
    readerSha256=(Get-FileHash -LiteralPath "$out\WindoseReader.dll").Hash
} | ConvertTo-Json | Set-Content -LiteralPath "$out\build.json" -Encoding utf8
Write-Host "PASS: $package original assembly unchanged. Build completed; no installation performed by this command."
