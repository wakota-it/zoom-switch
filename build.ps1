[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Invoke-Dotnet {
    param([string[]] $Arguments)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed with exit code $LASTEXITCODE" }
}

$project = Join-Path $PSScriptRoot 'src/ZoomSwitch/Ekran.csproj'
[xml] $projectXml = Get-Content -LiteralPath $project -Raw
$version = [string] $projectXml.Project.PropertyGroup.Version
$releaseRoot = Join-Path $PSScriptRoot 'outputs/releases'
# Use a fresh staging directory so an existing portable configuration is never packaged.
$stage = Join-Path $releaseRoot ('staging-' + [Guid]::NewGuid().ToString('N'))
$package = Join-Path $stage 'PrzelacznikEkranu'
$archive = Join-Path $releaseRoot "PrzelacznikEkranu-$version-win-x64-portable.zip"

Push-Location $PSScriptRoot
try {
    Invoke-Dotnet -Arguments @('restore', $project, '-r', 'win-x64', '--configfile', (Join-Path $PSScriptRoot 'NuGet.Config'))
    Invoke-Dotnet -Arguments @('build', $project, '-c', 'Release', '-r', 'win-x64', '--no-restore', '--nologo')

    $testExe = Join-Path $PSScriptRoot 'src/ZoomSwitch/bin/Release/net10.0-windows/win-x64/PrzelacznikEkranu.exe'
    $testProcess = Start-Process -FilePath $testExe -ArgumentList '--self-test' -Wait -PassThru -WindowStyle Hidden
    if ($testProcess.ExitCode -ne 0) { throw "Self-tests failed with exit code $($testProcess.ExitCode)" }
    Write-Host 'Self-tests passed.'
    $nativeTests = Start-Process -FilePath $testExe -ArgumentList '--native-test' -Wait -PassThru -WindowStyle Hidden
    if ($nativeTests.ExitCode -ne 0) { throw "Native window tests failed with exit code $($nativeTests.ExitCode)" }
    Write-Host 'Native window tests passed.'

    Invoke-Dotnet -Arguments @('publish', $project, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true', '-p:DebugType=none', '-p:DebugSymbols=false', '--no-restore', '-o', $package, '--nologo')

    $portableExe = Join-Path $package 'PrzelacznikEkranu.exe'
    $portableTest = Start-Process -FilePath $portableExe -ArgumentList '--self-test' -Wait -PassThru -WindowStyle Hidden
    if ($portableTest.ExitCode -ne 0) { throw "Portable self-tests failed with exit code $($portableTest.ExitCode)" }

    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'docs/Instrukcja.txt') -Destination $package
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'THIRD-PARTY-NOTICES.txt') -Destination $package
    Copy-Item -LiteralPath (Join-Path (Split-Path $project) 'Assets/QuickStart.ico') -Destination (Join-Path $package 'SzybkiStart.ico')
    $sourceFolder = Join-Path $package 'zrodla'
    New-Item -ItemType Directory -Path $sourceFolder -Force | Out-Null
    Get-ChildItem -LiteralPath (Split-Path $project) -File | Where-Object { $_.Extension -in '.cs', '.csproj', '.ico', '.manifest' } | Copy-Item -Destination $sourceFolder
    Copy-Item -LiteralPath (Join-Path (Split-Path $project) 'Assets') -Destination $sourceFolder -Recurse
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'NuGet.Config') -Destination $sourceFolder
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'THIRD-PARTY-NOTICES.txt') -Destination $sourceFolder
    Compress-Archive -LiteralPath $package -DestinationPath $archive -Force
    $digest = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    "$digest  $(Split-Path $archive -Leaf)" | Set-Content -LiteralPath "$archive.sha256" -Encoding ascii
    Write-Host "Portable package: $archive"
    Write-Host "SHA256: $digest"
}
finally {
    Pop-Location
}
