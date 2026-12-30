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

# Use a clean consumer, independent of the repository's SDK, build props and NuGet cache.
$consumer = [System.IO.Directory]::CreateTempSubdirectory('Fluentify-')
try {
    $fixture = Join-Path $PSScriptRoot '../tests/Compatibility'
    Copy-Item -LiteralPath "$fixture/Compatibility.csproj", "$fixture/global.json", "$fixture/Program.cs" -Destination $consumer.FullName
    $feed = New-Item -Path "$($consumer.FullName)/feed" -ItemType Directory
    Copy-Item -LiteralPath $package.FullName -Destination $feed.FullName

    Push-Location -LiteralPath $consumer.FullName
    try {
        Write-Host "Testing $($package.Name) with .NET SDK $(dotnet --version)"
        dotnet run --configuration Release --property:PackageUnderTest=$version `
            --property:ImportDirectoryBuildProps=false --property:ImportDirectoryPackagesProps=false
        if ($LASTEXITCODE -ne 0) {
            throw "Fluentify $version failed the consumer compatibility test."
        }
    }
    finally {
        Pop-Location
    }
}
finally {
    $resolved = (Resolve-Path -LiteralPath $consumer.FullName).Path
    $temporaryRoot = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath())
    if ($resolved -eq $consumer.FullName -and $consumer.Parent.FullName -eq $temporaryRoot) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}