# Package compatibility

The solution uses the SDK in the repository's `global.json`. The standalone consumer uses the exact .NET SDK in [tests/Compatibility/global.json](../tests/Compatibility/global.json) to exercise the Visual Studio 2026 18.6 compiler baseline. Install both SDKs and run these commands from the repository root in PowerShell 7.3 or later.

```powershell
dotnet restore Fluentify.slnx --locked-mode
dotnet pack src/Fluentify/Fluentify.csproj --configuration Release --no-restore --output ./artifacts -p:PackageVersion=0.0.0-compatibility
./scripts/Test-Compatibility.ps1
```

The script expects exactly one Fluentify package in `./artifacts`. Pass `-PackageDirectory` to select another folder. Each run uses a temporary project and an empty package cache. Its only package source contains the local package under test, so it cannot fall back to a published version.

## Updating dependencies

After an intentional dependency change, run `dotnet restore Fluentify.slnx --force-evaluate` and review the resulting `packages.lock.json` changes alongside the project changes. CI and release builds restore the solution in locked mode. The temporary consumer references the exact version just packed, whose content changes with each build.