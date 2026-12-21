#Requires -Version 7.4
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [string]$Commit,
    [string]$Version,
    [switch]$SkipAot,
    [string]$ExternalSource
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..' '..'))
$runId = [guid]::NewGuid().ToString('N')
$cache = Join-Path $root 'artifacts' 'consumer-cache' $runId
$aotCache = Join-Path $root 'artifacts' 'aot-cache' $runId
$aotOut = Join-Path $root 'artifacts' 'aot-smoke' $runId
$tempConfig = $null

Push-Location $root
try {
    if ([string]::IsNullOrEmpty($Commit)) {
        $Commit = (& git rev-parse HEAD).Trim()
        if ($LASTEXITCODE -ne 0) { throw 'Cannot determine the source commit.' }
    }

    if ([string]::IsNullOrEmpty($Version)) {
        $fsProj = Join-Path $root 'src' 'Shmuelie.Zio.FileSystems' 'Shmuelie.Zio.FileSystems.csproj'
        $Version = (& dotnet msbuild $fsProj `
            -nologo "-p:Configuration=$Configuration" -getProperty:PackageVersion).Trim()
        if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($Version)) {
            throw 'Cannot determine the project-owned package version.'
        }
    }

    $policyPath = Join-Path $root 'package-policy.json'
    $policies = @(Get-Content -LiteralPath $policyPath -Raw | ConvertFrom-Json)
    $artifacts = Join-Path $root 'artifacts' 'packages'

    $expectedFiles = @(
        foreach ($policy in $policies) {
            "$($policy.packageId).$Version.nupkg"
            "$($policy.packageId).$Version.snupkg"
        }
    )
    $actualFiles = @(Get-ChildItem -LiteralPath $artifacts -File |
        Where-Object { $_.Extension -in '.nupkg', '.snupkg' } |
        Select-Object -ExpandProperty Name)

    if ((($actualFiles | Sort-Object -CaseSensitive) -join "`n") -cne
        (($expectedFiles | Sort-Object -CaseSensitive) -join "`n")) {
        throw "Expected exact package/symbol set for version '$Version'. Remove stale archives and repack.`nExpected:`n$($expectedFiles | Sort-Object | Out-String)`nActual:`n$($actualFiles | Sort-Object | Out-String)"
    }

    foreach ($policy in $policies) {
        & (Join-Path $PSScriptRoot 'Test-LibraryPackage.ps1') `
            -ArtifactDirectory $artifacts `
            -PolicyPath $policyPath `
            -Commit $Commit `
            -PackageId $policy.packageId `
            -ExpectedVersion $Version
    }

    $consumerDir = Join-Path $root 'eng' 'consumer'
    $consumer = Join-Path $consumerDir 'Shmuelie.Zio.PackageSmoke.csproj'
    $consumerNuGetConfig = Join-Path $consumerDir 'NuGet.Config'
    $consumerAssetsPath = Join-Path $consumerDir 'obj' 'project.assets.json'

    if (-not [string]::IsNullOrWhiteSpace($ExternalSource)) {
        $tempConfig = Join-Path $root 'artifacts' "consumer-nuget-$runId.config"
        $escapedArtifacts = [Security.SecurityElement]::Escape($artifacts)
        $escapedExternal = [Security.SecurityElement]::Escape($ExternalSource)
        @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local-artifacts" value="$escapedArtifacts" />
    <add key="external" value="$escapedExternal" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local-artifacts">
      <package pattern="Shmuelie.Zio.*" />
    </packageSource>
    <packageSource key="external">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content -LiteralPath $tempConfig -Encoding utf8
        $consumerNuGetConfig = $tempConfig
    }

    function Assert-LocalPackagesResolved {
        param([string]$AssetsPath)
        $assets = Get-Content -LiteralPath $AssetsPath -Raw | ConvertFrom-Json
        foreach ($policy in $policies) {
            $libKey = "$($policy.packageId)/$Version"
            $libProp = $assets.libraries.PSObject.Properties[$libKey]
            if ($null -eq $libProp -or $libProp.Value.type -cne 'package') {
                throw "Consumer did not resolve local library package '$libKey'."
            }

            $nupkgPath = Join-Path $artifacts "$($policy.packageId).$Version.nupkg"
            $expectedHash = [Convert]::ToBase64String([Security.Cryptography.SHA512]::HashData([IO.File]::ReadAllBytes($nupkgPath)))
            if ($libProp.Value.sha512 -cne $expectedHash) {
                throw "Consumer resolved '$libKey' with mismatched SHA-512 hash (stale cache entry)."
            }
        }
    }

    # Isolated managed consumer smoke test
    & dotnet restore $consumer --configfile $consumerNuGetConfig --packages $cache "-p:ZioPackageVersion=$Version"
    if ($LASTEXITCODE -ne 0) { throw 'Local-package consumer restore failed.' }
    Assert-LocalPackagesResolved -AssetsPath $consumerAssetsPath

    & dotnet run --project $consumer --configuration $Configuration --no-restore "-p:ZioPackageVersion=$Version"
    if ($LASTEXITCODE -ne 0) { throw 'Local-package consumer execution failed.' }

    if (-not $SkipAot) {
        $rid = [System.Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier
        & dotnet restore $consumer `
            --configfile $consumerNuGetConfig `
            --packages $aotCache `
            --runtime $rid `
            '-p:PublishAot=true' `
            "-p:ZioPackageVersion=$Version"
        if ($LASTEXITCODE -ne 0) { throw "NativeAOT consumer restore failed for RID '$rid'." }
        Assert-LocalPackagesResolved -AssetsPath $consumerAssetsPath

        & dotnet publish $consumer `
            --configuration $Configuration `
            --runtime $rid `
            --no-restore `
            '-p:PublishAot=true' `
            '-p:TreatWarningsAsErrors=true' `
            '-p:TrimmerSingleWarn=false' `
            "-p:ZioPackageVersion=$Version" `
            --output $aotOut
        if ($LASTEXITCODE -ne 0) { throw "NativeAOT publish failed for RID '$rid'." }

        $aotExe = if ($IsWindows) {
            Join-Path $aotOut 'Shmuelie.Zio.PackageSmoke.exe'
        } else {
            Join-Path $aotOut 'Shmuelie.Zio.PackageSmoke'
        }
        if (-not (Test-Path -LiteralPath $aotExe)) {
            throw "Expected NativeAOT executable at '$aotExe'."
        }
        $managedDll = Join-Path $aotOut 'Shmuelie.Zio.PackageSmoke.dll'
        if (Test-Path -LiteralPath $managedDll) {
            throw "Unexpected managed assembly '$managedDll' in NativeAOT publish output."
        }

        & $aotExe
        if ($LASTEXITCODE -ne 0) { throw "NativeAOT smoke executable failed with exit code $LASTEXITCODE." }
    }

    $aotNote = if ($SkipAot) { ' (NativeAOT skipped)' } else { ' and NativeAOT native binary' }
    Write-Host "All $($policies.Count) package archives, isolated consumer$aotNote smoke tests passed."
} finally {
    Pop-Location
    foreach ($path in @($cache, $aotCache, $aotOut, $tempConfig)) {
        if ($path -and (Test-Path -LiteralPath $path)) {
            Remove-Item -LiteralPath $path -Recurse -Force
        }
    }
}
