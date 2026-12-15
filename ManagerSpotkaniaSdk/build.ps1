[CmdletBinding()]
param(
    [string] $SdkPath = (Join-Path $PSScriptRoot '../work/zoom-plugin-sdk-7.2.0.3001-x64')
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Assert-ExitCode([string] $step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed (exit code $LASTEXITCODE)." }
}

$sdkRoot = (Resolve-Path -LiteralPath $SdkPath).Path
$project = Join-Path $PSScriptRoot 'ManagerSpotkaniaSdk.csproj'
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version
$projectRoot = Split-Path $PSScriptRoot -Parent
$releaseRoot = Join-Path $projectRoot 'outputs/sdk-releases'
$stage = Join-Path $releaseRoot ('staging-' + [Guid]::NewGuid().ToString('N'))
$app = Join-Path $stage 'ManagerSpotkaniaSdk'
$native = Join-Path $app 'ZoomSdk'
$archive = Join-Path $releaseRoot "ManagerSpotkaniaSdk-$version-win-x64-portable.zip"
New-Item -ItemType Directory -Path $native -Force | Out-Null

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
$tools = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$tools) { throw 'MSVC Build Tools for x64 were not found.' }
$initialize = Join-Path $tools 'VC/Auxiliary/Build/vcvars64.bat'
$bridge = Join-Path $PSScriptRoot 'NativeSdk/Bridge.cpp'
$include = Join-Path $sdkRoot 'export_h'
$library = Join-Path $sdkRoot 'lib'
$object = Join-Path $stage 'Bridge.obj'
$output = Join-Path $native 'MeetingBridge.exe'
$compile = Join-Path $stage 'compile-bridge.cmd'
@(
    '@echo off',
    "call `"$initialize`" >nul",
    'if errorlevel 1 exit /b 1',
    "cl.exe /nologo /EHsc /std:c++17 /MT /O2 /I`"$include`" /Fo`"$object`" /Fe`"$output`" `"$bridge`" /link /LIBPATH:`"$library`" zToolSuiteIPCProxy.lib user32.lib cfgmgr32.lib"
) | Set-Content -LiteralPath $compile -Encoding ascii
& $compile
Assert-ExitCode 'Native SDK build'

Get-ChildItem -LiteralPath (Join-Path $sdkRoot 'bin') -File | Where-Object Extension -in '.dll','.7z' |
    Copy-Item -Destination $native

dotnet restore $project -r win-x64 --configfile (Join-Path $projectRoot 'NuGet.Config')
Assert-ExitCode 'Restore'
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false --no-restore -o $app --nologo
Assert-ExitCode 'Managed publish'

$exe = Join-Path $app 'ManagerSpotkaniaSdk.exe'
foreach ($test in @('--self-test','--native-test')) {
    $result = Start-Process -FilePath $exe -ArgumentList $test -WindowStyle Hidden -Wait -PassThru
    if ($result.ExitCode -ne 0) { throw "Manager SDK $test failed (exit code $($result.ExitCode))." }
}
$result = Start-Process -FilePath $output -ArgumentList 'connect' -WindowStyle Hidden -Wait -PassThru -RedirectStandardInput (Join-Path $PSScriptRoot 'NativeSdk/empty.txt')
if ($result.ExitCode -ne 3) { throw "Native bridge smoke test failed (exit code $($result.ExitCode))." }
$result = Start-Process -FilePath $output -ArgumentList '--self-test' -WindowStyle Hidden -Wait -PassThru
if ($result.ExitCode -ne 0) { throw "Native bridge self-test failed (exit code $($result.ExitCode))." }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Instrukcja.md') -Destination $app
Copy-Item -LiteralPath (Join-Path $projectRoot 'THIRD-PARTY-NOTICES.txt') -Destination $app
Compress-Archive -LiteralPath $app -DestinationPath $archive -Force
$hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $(Split-Path $archive -Leaf)" | Set-Content -LiteralPath "$archive.sha256" -Encoding ascii
Write-Output "Portable: $archive"
Write-Output "EXE: $exe"
