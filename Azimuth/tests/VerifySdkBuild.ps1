# Run in Windows PowerShell 5.1 after rebuilding the requested configuration.
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$output = Join-Path $project "bin\$Configuration"
function Assert-True([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
}
$copied = @(
    'Localizations.json'
    'Localizations\Localizations_Russian07.json'
    'Localizations\README.txt'
    'Localizations\README_07.txt'
    'ConfigDefaults\9972-L007.xml'
    'ConfigDefaults\9973-L007.xml'
    'ConfigDefaults\SettingNames.json'
    'ConfigDefaults\SettingNames_07.json'
    'ConfigDefaults\9972-L044.xml'
    'ConfigDefaults\9973-L044.xml'
    'HelpCustomMusic.txt'
    'HelpCustomMusic_07.txt'
    'HelpMain.txt'
    'HelpMain_07.txt'
    'LICENSE.txt'
    'LICENSE_Newtonsoft.Json.txt'
    'ReleaseNotes.txt'
    'ReleaseNotes_07.txt'
    'TBullets.txt'
    'TShields.txt'
    'TLaser.txt'
    'TShips.txt'
)
foreach ($relative in $copied) {
    $source = Join-Path $project $relative
    $target = Join-Path $output $relative
    Assert-True (Test-Path -LiteralPath $target -PathType Leaf) "Missing output: $relative"
    Assert-True ((Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash -eq (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash) "Stale or changed output: $relative"
}
$exe = Join-Path $output 'Azimuth.exe'
$dependency = Join-Path $output 'Newtonsoft.Json.dll'
foreach ($file in @($exe, $dependency, (Join-Path $output 'Azimuth.exe.config'), (Join-Path $output 'Newtonsoft.Json.xml'))) {
    Assert-True (Test-Path -LiteralPath $file -PathType Leaf) "Missing output: $file"
}
[xml]$config = Get-Content -LiteralPath (Join-Path $output 'Azimuth.exe.config') -Raw
Assert-True ($config.configuration.startup.supportedRuntime.sku -eq '.NETFramework,Version=v4.7.2') 'Unexpected application configuration runtime target.'
$assembly = [Reflection.Assembly]::LoadFrom($exe)
Assert-True ($assembly.GetName().Version.ToString() -eq '2.1.0.0') 'Unexpected assembly version.'
Assert-True ([Diagnostics.FileVersionInfo]::GetVersionInfo($exe).FileVersion -eq '2.1.0.0') 'Unexpected file version.'
$framework = @($assembly.GetCustomAttributesData() | Where-Object { $_.AttributeType.FullName -eq 'System.Runtime.Versioning.TargetFrameworkAttribute' })
Assert-True ($framework.Count -eq 1) 'Missing or duplicate target framework attribute.'
Assert-True ($framework[0].ConstructorArguments[0].Value -eq '.NETFramework,Version=v4.7.2') 'Unexpected assembly target framework.'
$actualResources = @($assembly.GetManifestResourceNames())
$expectedResources = @(
    'Azimuth.AboutDialog.resources'
    'Azimuth.GameConfigEditor.resources'
    'Azimuth.ShipsWeapons.ico'
    'Azimuth.Config.ico'
    'Azimuth.CustomMusic.resources'
    'Azimuth.FirstRun.resources'
    'Azimuth.Form1.resources'
    'Azimuth.Persist.resources'
    'Azimuth.SectorEdit.resources'
    'Azimuth.WeaponsEditor.resources'
    'Azimuth.English.json'
    'Azimuth.HelpCustomMusic.txt'
)
foreach ($name in $expectedResources) {
    Assert-True ($actualResources -contains $name) "Missing embedded resource: $name"
}
Assert-True ($actualResources.Count -eq $expectedResources.Count) 'Unexpected embedded resource count.'
# Verify the RC2 cleanup, not just the expected resource count.
$removedTypes = @(
    'X3_Mayhem_Galaxy_Generator.Tips'
    'Azimuth.X3MapPath'
    'Azimuth.X3PathLocation'
    'Azimuth.ERelationship'
    'Azimuth.Properties.Resources'
    'Azimuth.Properties.Settings'
)
foreach ($type in $removedTypes) {
    Assert-True ($null -eq $assembly.GetType($type, $false)) "Removed type is still present: $type"
}
$testTypes = @($assembly.GetTypes() | Where-Object { $_.Name -in @('ThemeTests','GenerationTests','ConfigDefaultTests','NativeFolderDialogTests','OwnershipRulesTests','RandomizerTests','TerritoryPlannerTests','RandomizerTestLocalization') })
Assert-True ($testTypes.Count -eq 0) 'Standalone tests were compiled into the application.'
Assert-True ([Reflection.AssemblyName]::GetAssemblyName($dependency).Version.ToString() -eq '13.0.0.0') 'Unexpected Newtonsoft.Json assembly identity.'
$legacyDll = Join-Path $project '..\packages\Newtonsoft.Json.13.0.1\lib\net45\Newtonsoft.Json.dll'
if (Test-Path -LiteralPath $legacyDll -PathType Leaf) {
    Assert-True ((Get-FileHash -LiteralPath $legacyDll -Algorithm SHA256).Hash -eq (Get-FileHash -LiteralPath $dependency -Algorithm SHA256).Hash) 'Restored Newtonsoft.Json differs from the previous package DLL.'
}
# Read the CLR header, including the original AnyCPU / Prefer32Bit choice.
$bytes = [IO.File]::ReadAllBytes($exe)
$pe = [BitConverter]::ToInt32($bytes, 0x3c)
$opt = $pe + 24
Assert-True ([BitConverter]::ToUInt16($bytes, $opt) -eq 0x10b) 'Expected PE32 executable.'
Assert-True ([BitConverter]::ToUInt16($bytes, $opt + 68) -eq 2) 'Expected GUI executable.'
$clrRva = [BitConverter]::ToUInt32($bytes, $opt + 96 + 14 * 8)
$sections = $opt + [BitConverter]::ToUInt16($bytes, $pe + 20)
$flags = $null
for ($i = 0; $i -lt [BitConverter]::ToUInt16($bytes, $pe + 6); $i++) {
    $s = $sections + $i * 40
    $va = [BitConverter]::ToUInt32($bytes, $s + 12)
    $size = [Math]::Max([BitConverter]::ToUInt32($bytes, $s + 8), [BitConverter]::ToUInt32($bytes, $s + 16))
    if ($clrRva -ge $va -and $clrRva -lt ($va + $size)) {
        $raw = [BitConverter]::ToUInt32($bytes, $s + 20)
        $flags = [BitConverter]::ToUInt32($bytes, [int]($raw + $clrRva - $va + 16))
        break
    }
}
Assert-True ($null -ne $flags -and ($flags -band 0x20003) -eq 0x20003) 'Expected IL-only AnyCPU executable with Prefer32Bit.'
Write-Host "PASS: $Configuration SDK build inventory, resources, assembly metadata, runtime target and PE flags." -ForegroundColor Green
