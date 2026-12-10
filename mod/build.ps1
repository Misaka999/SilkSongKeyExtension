param(
    [Parameter(Mandatory=$true)][string]$GameDir,
    [string]$Compiler
)
$ErrorActionPreference = 'Stop'
$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
$managed = Join-Path $GameDir 'Hollow Knight Silksong_Data/Managed'
$core = Join-Path $GameDir 'BepInEx/core'
if (!$Compiler) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    $vs = & $vswhere -latest -products '*' -property installationPath
    if (!$vs) { throw 'Visual Studio/MSBuild with the C# compiler is required' }
    $Compiler = Join-Path $vs 'MSBuild/Current/Bin/Roslyn/csc.exe'
}
$out = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$refs = @('mscorlib.dll','System.dll','System.Core.dll','netstandard.dll',
    'Assembly-CSharp.dll','UnityEngine.dll','UnityEngine.CoreModule.dll','UnityEngine.InputLegacyModule.dll') |
    ForEach-Object { '/reference:' + (Join-Path $managed $_) }
$refs += '/reference:' + (Join-Path $core 'BepInEx.dll')
$refs += '/reference:' + (Join-Path $core '0Harmony.dll')
$dll = Join-Path $out 'SilkSongKeyExtensionMod.dll'
& $Compiler /nologo /target:library /optimize+ /nostdlib+ /langversion:latest @refs "/out:$dll" (Join-Path $PSScriptRoot 'Plugin.cs') (Join-Path $PSScriptRoot 'InputModel.cs') (Join-Path $PSScriptRoot 'KeyBindings.cs')
if ($LASTEXITCODE -ne 0) { throw 'Mod compilation failed.' }
$testExe = Join-Path $out 'InputModelTests.exe'
& $Compiler /nologo /target:exe /optimize+ "/out:$testExe" (Join-Path $PSScriptRoot 'InputModel.cs') (Join-Path $PSScriptRoot 'InputModelTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
& $testExe
if ($LASTEXITCODE -ne 0) { throw 'Input model tests failed' }
Write-Output "Built and tested: $dll"
Write-Output 'No game files were modified. Copy only SilkSongKeyExtensionMod.dll to BepInEx/plugins/SilkSongKeyExtensionMod/'
