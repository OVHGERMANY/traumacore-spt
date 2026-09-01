# TraumaCore

TraumaCore is an SPT damage and armor overhaul that adds anatomical hitboxes, location-based wounds and bleeding, fractures, and progressive armor damage to make shot placement and repeated hits more meaningful.

Brain hits remain distinct from cervical and thoracic spinal injuries. Spinal motor and respiratory loss is severity-based, persists through painkiller use, and can cause death only through the resulting health damage rather than a scheduled-death flag.

The stable `v1.2.2` release targets official SPT 4.1.3 with EFT 0.16.9.40743. It is not built against a custom or ported EFT client.

## Validate

The portable validation project exercises the spinal-injury model and guards the armor-penetration patch source without requiring game assemblies:

```powershell
dotnet run --project .\Validation\TraumaCore.Validation.csproj --configuration Release
```

## Build

Point the client project at an official SPT 4.1.3 installation with either `SptRoot` or the `SPT_ROOT` environment variable:

```powershell
$env:SPT_ROOT = 'E:\Games\SPT'
dotnet build .\Client\TraumaCore.Client.csproj --configuration Release --property:TreatWarningsAsErrors=true
```

A normal build does not deploy or package anything. Both operations are explicit:

```powershell
dotnet build .\Client\TraumaCore.Client.csproj --configuration Release --target:Deploy --property:SptRoot='E:\Games\SPT' --property:DeployRoot='E:\Games\SPT'
dotnet build .\Client\TraumaCore.Client.csproj --configuration Release --target:Package --property:SptRoot='E:\Games\SPT'
```

The release archive is written to `dist/TraumaCore-1.2.2-SPT-4.1.3.zip`, which Git ignores. Extract it into the root of an official SPT 4.1.3 installation while SPT and EFT are stopped.

## Bug reports

Use the GitHub bug form and attach `BepInEx/LogOutput.log`. Reports must identify the exact SPT version and whether the issue reproduces without a custom client port.
