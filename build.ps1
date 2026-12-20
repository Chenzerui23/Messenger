<#
.SYNOPSIS
    Builds the AutoEquip module and assembles a ready-to-use module folder in dist\Messenger.

.DESCRIPTION
    The script compiles src\Messenger\**\*.cs with the Roslyn compiler that ships inside the
    .NET SDK and links against the assemblies of an installed Mount & Blade II: Bannerlord.

    ReSpec does not use Harmony: it only relies on the public MBSubModuleBase.OnApplicationTick
    hook and the public screen APIs, so the built module has no third party dependencies.

    Requirements:
      * .NET SDK 6/8/9 (only for csc.dll; no NuGet restore is performed)
      * .NET Framework 4.7.2 reference assemblies
      * Mount & Blade II Bannerlord (v1.5.x)

.PARAMETER BannerlordDir
    Game folder, e.g. "D:\Steam\steamapps\common\Mount & Blade II Bannerlord".
    Defaults to $env:BANNERLORD_DIR, then to well known Steam locations.

.PARAMETER RefsDir
    Path to the .NET Framework 4.7.2 reference assemblies (the folder that contains mscorlib.dll).

.PARAMETER Dotnet
    Path to dotnet.exe. Defaults to PATH, then to .tools\dotnet\dotnet.exe.

.EXAMPLE
    .\build.ps1 -BannerlordDir "D:\Steam\steamapps\common\Mount & Blade II Bannerlord"
#>
[CmdletBinding()]
param(
    [string]$BannerlordDir = $env:BANNERLORD_DIR,
    [string]$RefsDir,
    [string]$Dotnet,
    [string]$OutputDir
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'src\Messenger'
$moduleSource = Join-Path $root 'module'
if (-not $OutputDir) { $OutputDir = Join-Path $root 'dist\Messenger' }

function Find-FirstExisting {
    param([string[]]$Candidates)
    foreach ($candidate in $Candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate)) { return $candidate }
    }
    return $null
}

# ---------------------------------------------------------------- game folder
if (-not $BannerlordDir) {
    $BannerlordDir = Find-FirstExisting @(
        'C:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord',
        'C:\Program Files\Steam\steamapps\common\Mount & Blade II Bannerlord',
        'D:\Steam\steamapps\common\Mount & Blade II Bannerlord',
        'D:\SteamLibrary\steamapps\common\Mount & Blade II Bannerlord',
        'E:\SteamLibrary\steamapps\common\Mount & Blade II Bannerlord'
    )
}
if (-not $BannerlordDir -or -not (Test-Path -LiteralPath $BannerlordDir)) {
    throw 'Mount & Blade II Bannerlord was not found. Pass -BannerlordDir "<game folder>".'
}
$BannerlordDir = (Resolve-Path -LiteralPath $BannerlordDir).Path
Write-Host "Game folder : $BannerlordDir"

# ------------------------------------------------------------------- dotnet
if (-not $Dotnet) {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { $Dotnet = $cmd.Source }
    elseif (Test-Path -LiteralPath (Join-Path $root '..\.tools\dotnet\dotnet.exe')) {
        $Dotnet = Join-Path $root '..\.tools\dotnet\dotnet.exe'
    }
    elseif (Test-Path -LiteralPath (Join-Path $root '.tools\dotnet\dotnet.exe')) {
        $Dotnet = Join-Path $root '.tools\dotnet\dotnet.exe'
    }
}
if (-not $Dotnet -or -not (Test-Path -LiteralPath $Dotnet)) {
    throw 'dotnet.exe was not found. Install the .NET SDK or pass -Dotnet "<path to dotnet.exe>".'
}
$dotnetRoot = Split-Path -Parent $Dotnet
$csc = Get-ChildItem -LiteralPath (Join-Path $dotnetRoot 'sdk') -Directory -ErrorAction SilentlyContinue |
    Sort-Object Name -Descending |
    ForEach-Object { Join-Path $_.FullName 'Roslyn\bincore\csc.dll' } |
    Where-Object { Test-Path -LiteralPath $_ } |
    Select-Object -First 1
if (-not $csc) {
    throw "csc.dll was not found under $dotnetRoot\sdk. Install the .NET SDK (not only the runtime)."
}
Write-Host "Compiler    : $csc"

# ------------------------------------------------------- .NET Framework refs
if (-not $RefsDir) {
    $RefsDir = Find-FirstExisting @(
        (Join-Path $root '..\.refs\build\.NETFramework\v4.7.2'),
        (Join-Path $root '.refs\build\.NETFramework\v4.7.2'),
        (Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.7.2'),
        (Join-Path $env:USERPROFILE '.nuget\packages\microsoft.netframework.referenceassemblies.net472\1.0.3\build\.NETFramework\v4.7.2')
    )
}
if (-not $RefsDir -or -not (Test-Path -LiteralPath (Join-Path $RefsDir 'mscorlib.dll'))) {
    throw @'
The .NET Framework 4.7.2 reference assemblies were not found.
Install "Visual Studio 2022 -> .NET desktop development" (or the .NET Framework 4.7.2 targeting pack),
or restore the NuGet package microsoft.netframework.referenceassemblies.net472 and pass -RefsDir.
'@
}
$RefsDir = (Resolve-Path -LiteralPath $RefsDir).Path
Write-Host "References  : $RefsDir"

# ------------------------------------------------------------ reference list
$binDir = Join-Path $BannerlordDir 'bin\Win64_Shipping_Client'
$references = @()
$references += Get-ChildItem -LiteralPath $RefsDir -Filter *.dll |
    Where-Object { $_.Name -notmatch 'Thunk|Wrapper' } |
    ForEach-Object { $_.FullName }
$references += Join-Path $RefsDir 'Facades\netstandard.dll'
$references += Get-ChildItem -LiteralPath $binDir -Filter 'TaleWorlds.*.dll' |
    Where-Object { $_.Name -ne 'TaleWorlds.Native.dll' } |
    ForEach-Object { $_.FullName }
$references += Join-Path $BannerlordDir 'Modules\SandBox\bin\Win64_Shipping_Client\SandBox.GauntletUI.dll'
$references += 'D:\Steam\steamapps\workshop\content\261550\2859188632\bin\Win64_Shipping_Client\0Harmony.dll'

$missing = $references | Where-Object { -not (Test-Path -LiteralPath $_) }
if ($missing) { throw "Missing reference assemblies: $($missing -join ', ')" }

$sources = Get-ChildItem -LiteralPath $project -Recurse -Filter *.cs | ForEach-Object { $_.FullName }
if (-not $sources) { throw "No C# sources found under $project." }

# ---------------------------------------------------------------- compile
$targetDir = Join-Path $OutputDir 'bin\Win64_Shipping_Client'
# Start from a clean output folder, otherwise stale binaries could survive an assemble step.
if (Test-Path -LiteralPath $OutputDir) { Remove-Item -LiteralPath $OutputDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $targetDir | Out-Null

$outPath = Join-Path $targetDir 'Messenger.dll'
$arguments = @(
    $csc
    '-nologo'
    '-target:library'
    '-langversion:latest'
    '-nostdlib'
    '-debug:portable'
    '-deterministic'
    "-out:$outPath"
)
foreach ($reference in $references) { $arguments += "-r:$reference" }
foreach ($source in $sources) { $arguments += $source }

Write-Host "Compiling $($sources.Count) source file(s)..."
& $Dotnet @arguments
if ($LASTEXITCODE -ne 0) { throw "Compilation failed (csc exit code $LASTEXITCODE)." }

# ---------------------------------------------------------------- assemble
Copy-Item -Path (Join-Path $moduleSource '*') -Destination $OutputDir -Recurse -Force
Write-Host ''
Write-Host "Module assembled: $OutputDir"
Get-ChildItem -LiteralPath $OutputDir -Recurse -File | ForEach-Object {
    Write-Host ('  ' + $_.FullName.Substring($OutputDir.Length + 1))
}




