# 01-maui-sample: Upgrade sample app to .NET 11 and MAUI 11

**Status: completed.** The opening specification below describes the pre-upgrade state. Both projects now target .NET 11 / MAUI 11; see [progress details](progress-details.md). Current rendering, search, and platform guidance lives in the [README](../../../../../../README.md) and [documentation guide](../../../../../../Doc/README.md).

## Original task specification

Align `PDFViewer.Maui.Sample` with the referenced `PDFViewer.Maui` library and the requested .NET 11 / .NET MAUI 11 baseline. The assessment identifies the sample as the only project still targeting .NET 10 and flags `Microsoft.Extensions.Logging.Debug` 10.0.12 for update to 11.0.1. The library already targets .NET 11 across Android, iOS, Mac Catalyst, and Windows and uses `Microsoft.Maui.Controls` 11.0.20; the sample must use compatible target frameworks and package versions. The assessment reports no API compatibility issues and does not recommend additional test coverage.

## Research Findings

- **Projects in scope**: `PDFViewer.Maui.Sample` is the project to change; `PDFViewer.Maui` is its project reference and already uses `net11.0-android;net11.0-ios;net11.0-maccatalyst;net11.0-windows10.0.19041.0`, `Microsoft.Maui.Controls` 11.0.20, `CommunityToolkit.Maui` 18.0.0, and `ZPF_Basics` 2.1.1.20.
- **Sample project file**: `PDFViewer.Maui.Sample/PDFViewer.Maui.Sample.csproj` now targets `net11.0-android;net11.0-ios;net11.0-maccatalyst`, conditionally appending `net11.0-windows10.0.19041.0` on Windows, and directly references `Microsoft.Maui.Controls` 11.0.20 and `Microsoft.Extensions.Logging.Debug` 11.0.1.
- **Package management**: `get_project_dependencies` found both package versions defined directly in the sample project. No CPM or local imported MSBuild package/version file was reported.
- **Assessment and build findings**: `Project.0002` required changing the sample's target frameworks; `NuGet.0002` recommended `Microsoft.Extensions.Logging.Debug` 11.0.1. The library package set provided the MAUI alignment reference: `Microsoft.Maui.Controls` 11.0.20. The MAUI 11 Community Toolkit analyzer required `.UseMauiCommunityToolkit()` after `.UseMauiApp<App>()`. A forced full-solution rebuild also exposed nullable and XML-documentation warnings; those were corrected rather than suppressed.
- **Platform compatibility**: the MAUI 11 Android workload rejected the sample's API 21 minimum because the referenced library requires API 24. The sample minimum is therefore aligned to API 24; this is a documented Android deployment-floor change.
- **Repository checks**: both projects are SDK-style; no `// STUB:` markers were found in either project. .NET 11 SDK validation succeeded and there is no `global.json`.

The assessment files are under `.github/upgrades/scenarios/dotnet-version-upgrade/assessment/`. The source of package definitions and project references is the project file itself. The assessment found no API compatibility issues; the build findings and their resolutions are recorded above.

**Done when**: Both projects target .NET 11 for their configured platforms; the sample uses MAUI Controls 11.0.20 and Microsoft.Extensions.Logging.Debug 11.0.1; the full solution builds without errors or warnings; and all applicable tests pass.
