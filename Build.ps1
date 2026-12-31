param([string]$Game = $env:STARDEW_GAME_PATH)
$ErrorActionPreference = 'Stop'
if (!$Game -and $IsWindows) {
    $steam = Get-ItemPropertyValue -Path 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam' -Name InstallPath -ErrorAction SilentlyContinue
    if ($steam) { $Game = Join-Path $steam 'steamapps\common\Stardew Valley' }
}
if (!$Game -or !(Test-Path -LiteralPath "$Game\Stardew Valley.dll")) {
    throw 'Pass -Game with the path to your Stardew Valley installation.'
}
$api = if (Test-Path "$Game\StardewModdingAPI.dll") { $Game } else { "$PSScriptRoot\build\smapi" }
if (!(Test-Path -LiteralPath "$api\StardewModdingAPI.dll")) {
    throw 'Install SMAPI in your Stardew Valley folder first.'
}
$paths = @(
    foreach ($file in 'System.Private.CoreLib','System.Runtime','System.Collections','System.Linq',
        'System.Text.Json','System.Memory','System.Console','System.Runtime.Extensions','System.ComponentModel','System.Xml.ReaderWriter',
        'System.Private.Xml','System.Xml.XmlSerializer','System.Numerics.Vectors','System.ObjectModel','netstandard',
        'Stardew Valley','StardewValley.GameData','MonoGame.Framework','xTile') {
        Join-Path $Game "$file.dll"
    }
    "$api\StardewModdingAPI.dll"
    "$api\smapi-internal\SMAPI.Toolkit.CoreInterfaces.dll"
)
$refs = [Microsoft.CodeAnalysis.MetadataReference[]]@(
    foreach ($path in $paths) { [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($path) }
)

$trees = Get-ChildItem -LiteralPath $PSScriptRoot -Filter "*.cs" | ForEach-Object { [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($_.FullName),$null,$_.Name) }
$options = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new(
    [Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary
).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true)
$compilation = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create(
    'ValleyPhone',[Microsoft.CodeAnalysis.SyntaxTree[]]@($trees),$refs,$options)
$buffer = [IO.MemoryStream]::new()
try {
    $result = $compilation.Emit($buffer)
    $result.Diagnostics | ForEach-Object { Write-Host $_.ToString() }
    if (!$result.Success) { throw 'Compilation failed' }
    [IO.File]::WriteAllBytes("$PSScriptRoot\ValleyPhone\ValleyPhone.dll", $buffer.ToArray())
} finally {
    $buffer.Dispose()
}
