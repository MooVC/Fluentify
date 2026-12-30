param(
    [string] $PackageDirectory = './artifacts'
)

$ErrorActionPreference = 'Stop'
$packages = @(Get-ChildItem -LiteralPath $PackageDirectory -Filter 'Fluentify.*.nupkg' -File)
if ($packages.Count -ne 1) {
    throw "Expected one Fluentify package in $PackageDirectory, found $($packages.Count)."
}

$package = $packages[0]
$version = $package.BaseName.Substring('Fluentify.'.Length)

$archive = [System.IO.Compression.ZipFile]::OpenRead($package.FullName)
try {
    if ($null -eq $archive.GetEntry('analyzers/dotnet/cs/Fluentify.CodeFixes.dll')) {
        throw 'The package is missing the Fluentify code fixes.'
    }

    if ($archive.Entries.FullName -match '/Microsoft\.CodeAnalysis[^/]*\.dll$') {
        throw 'The package must use the Roslyn assemblies supplied by the host.'
    }
}
finally {
    $archive.Dispose()
}

function Invoke-FluentifyConsumer([string] $Directory, [string] $Label) {
    Push-Location -LiteralPath $Directory
    try {
        Write-Host "Testing $Label with .NET SDK $(dotnet --version)"
        dotnet run --configuration Release --property:PackageUnderTest=$version `
            --property:ImportDirectoryBuildProps=false --property:ImportDirectoryPackagesProps=false -- results.txt
        if ($LASTEXITCODE -ne 0) {
            throw "$Label failed the consumer compatibility test."
        }
    }
    finally {
        Pop-Location
    }
}

$consumer = [System.IO.Directory]::CreateTempSubdirectory('Fluentify-')
try {
    $fixture = Join-Path $PSScriptRoot '../tests/Compatibility'
    $published = Join-Path $PSScriptRoot '../tests/Baseline'
    $baseline = $consumer.CreateSubdirectory('baseline')
    $candidate = $consumer.CreateSubdirectory('candidate')
    $feed = $candidate.CreateSubdirectory('feed')
    Copy-Item -LiteralPath "$fixture/global.json" -Destination $consumer.FullName
    Copy-Item -LiteralPath "$published/Baseline.csproj", "$published/Program.cs", "$published/packages.lock.json", "$published/ExistingCalls.cs" -Destination $baseline.FullName
    Copy-Item -LiteralPath "$fixture/Compatibility.csproj", "$fixture/Program.cs", "$fixture/FeatureCombinations.cs", "$published/ExistingCalls.cs" -Destination $candidate.FullName
    Copy-Item -LiteralPath $package.FullName -Destination $feed.FullName

    Invoke-FluentifyConsumer $baseline.FullName 'Fluentify 4.1.0'
    Invoke-FluentifyConsumer $candidate.FullName $package.Name

    $expected = Get-Content -LiteralPath "$($baseline.FullName)/results.txt"
    $actual = Get-Content -LiteralPath "$($candidate.FullName)/results.txt"
    if ($expected.Count -ne $actual.Count) {
        throw "Expected $($expected.Count) results from existing calls but received $($actual.Count)."
    }

    for ($index = 0; $index -lt $expected.Count; $index++) {
        if ($expected[$index] -cne $actual[$index]) {
            throw "Consumer result $index changed from '$($expected[$index])' to '$($actual[$index])'."
        }
    }

    Write-Host "All $($expected.Count) results matched Fluentify 4.1.0. Combined feature checks passed."
}
finally {
    $resolved = (Resolve-Path -LiteralPath $consumer.FullName).Path
    $temporaryRoot = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath())
    if ($resolved -eq $consumer.FullName -and $consumer.Parent.FullName -eq $temporaryRoot) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}