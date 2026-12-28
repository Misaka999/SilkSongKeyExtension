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
    'Assembly-CSharp.dll','UnityEngine.dll','UnityEngine.CoreModule.dll','UnityEngine.InputLegacyModule.dll','UnityEngine.IMGUIModule.dll','UnityEngine.TextRenderingModule.dll') |
    ForEach-Object { '/reference:' + (Join-Path $managed $_) }
$refs += '/reference:' + (Join-Path $core 'BepInEx.dll')
$refs += '/reference:' + (Join-Path $core '0Harmony.dll')
$dll = Join-Path $out 'SilkSongKeyExtensionMod.dll'
& $Compiler /nologo /target:library /optimize+ /nostdlib+ /langversion:latest @refs "/out:$dll" (Join-Path $PSScriptRoot 'Plugin.cs') (Join-Path $PSScriptRoot 'InputModel.cs') (Join-Path $PSScriptRoot 'KeyBindings.cs') (Join-Path $PSScriptRoot 'ConflictDetector.cs') (Join-Path $PSScriptRoot 'ConflictDiagnostics.cs') (Join-Path $PSScriptRoot 'FeatureSet.cs') (Join-Path $PSScriptRoot 'FeatureSettings.cs') (Join-Path $PSScriptRoot 'LocalText.cs') (Join-Path $PSScriptRoot 'LocalizedConfig.cs') (Join-Path $PSScriptRoot 'SettingsWindow.cs') (Join-Path $PSScriptRoot 'SettingsWindowState.cs')
if ($LASTEXITCODE -ne 0) { throw 'Mod compilation failed' }
$testExe = Join-Path $out 'InputModelTests.exe'
& $Compiler /nologo /target:exe /optimize+ "/out:$testExe" (Join-Path $PSScriptRoot 'InputModel.cs') (Join-Path $PSScriptRoot 'InputModelTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
& $testExe
if ($LASTEXITCODE -ne 0) { throw 'Input model tests failed' }
$conflictTests = Join-Path $out 'ConflictDetectorTests.exe'
& $Compiler /nologo /target:exe /optimize+ "/out:$conflictTests" (Join-Path $PSScriptRoot 'ConflictDetector.cs') (Join-Path $PSScriptRoot 'ConflictDetectorTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Conflict test compilation failed' }
& $conflictTests
if ($LASTEXITCODE -ne 0) { throw 'Binding conflict tests failed' }
$featureTests = Join-Path $out 'FeatureSetTests.exe'
& $Compiler /nologo /target:exe /optimize+ "/out:$featureTests" (Join-Path $PSScriptRoot 'InputModel.cs') (Join-Path $PSScriptRoot 'FeatureSet.cs') (Join-Path $PSScriptRoot 'FeatureSetTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Feature test compilation failed' }
& $featureTests
if ($LASTEXITCODE -ne 0) { throw 'Feature switch tests failed' }
$languageTests = Join-Path $out 'LocalizationTests.exe'
& $Compiler /nologo /target:exe /optimize+ "/out:$languageTests" (Join-Path $PSScriptRoot 'LocalText.cs') (Join-Path $PSScriptRoot 'ConflictDetector.cs') (Join-Path $PSScriptRoot 'LocalizationTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Localization test compilation failed' }
& $languageTests
if ($LASTEXITCODE -ne 0) { throw 'Localization tests failed' }
$windowTests = Join-Path $out 'SettingsWindowStateTests.exe'
& $Compiler /nologo /target:exe /optimize+ "/out:$windowTests" (Join-Path $PSScriptRoot 'SettingsWindowState.cs') (Join-Path $PSScriptRoot 'SettingsWindowStateTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Settings window test compilation failed' }
& $windowTests
if ($LASTEXITCODE -ne 0) { throw 'Settings window input-gate tests failed' }
Write-Output "Built and tested: $dll"
Write-Output 'No game files were modified. Copy only SilkSongKeyExtensionMod.dll to BepInEx/plugins/SilkSongKeyExtensionMod/'
