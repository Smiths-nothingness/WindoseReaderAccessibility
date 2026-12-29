#Requires -Version 7.0
# Fixed package and independent artifacts for both build and deployment.
$workspace = (Resolve-Path -LiteralPath "$PSScriptRoot\..\..").Path
$package = 'NEEDY GIRL OVERDOSE'
$game = if ($env:WINDOSE_GAME_DIR) { $env:WINDOSE_GAME_DIR } else { Join-Path (Split-Path -Parent $workspace) $package }
if (!$env:WINDOSE_GAME_DIR -and !(Test-Path -LiteralPath (Join-Path $game 'Windose.exe') -PathType Leaf)) {
    $installed = 'D:\Steam\steamapps\common\NEEDY GIRL OVERDOSE'
    if (Test-Path -LiteralPath (Join-Path $installed 'Windose.exe') -PathType Leaf) { $game = $installed }
}
$data = Join-Path $game 'Windose_Data'
$managed = Join-Path $data 'Managed'
$main = Join-Path $managed 'Assembly-CSharp.dll'
$prism = Join-Path $PSScriptRoot 'vendor\prism.dll'
$out = Join-Path $PSScriptRoot 'out\ngo-prism'
$backup = Join-Path $workspace 'backup\ngo-prism'
$record = Join-Path $workspace 'reports\ngo-prism-install.json'

function AssertLocalPath([string]$Path) {
    if ((Test-Path -LiteralPath $Path) -and ((Get-Item -Force -LiteralPath $Path).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Refusing redirected path: $(Split-Path -Leaf $Path)."
    }
}
foreach ($path in $game,$data,$managed,$main,"$data\Plugins","$data\Plugins\x86_64",
                  "$PSScriptRoot\out",$out,"$workspace\backup",$backup,"$workspace\reports",$record) {
    AssertLocalPath $path
}
if (!(Test-Path -LiteralPath "$game\Windose.exe" -PathType Leaf) -or !(Test-Path -LiteralPath $main -PathType Leaf)) {
    throw 'NEEDY GIRL OVERDOSE package not found. No fallback to other packages.'
}
