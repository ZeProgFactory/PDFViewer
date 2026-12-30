# PDFViewer.Maui.Sample\PDFViewer.Maui.Sample.csproj

[← Back to the assessment index](../../assessment.md)

> Historical assessment snapshot. The sample is now a MAUI executable targeting .NET 11 on Android, iOS, MacCatalyst, and conditionally Windows. It uses MAUI Controls 11.0.20 and Logging.Debug 11.0.1. The pre-upgrade targets and generated project classification below are not current configuration. See the [completed migration](../../tasks/01-maui-sample/progress-details.md) and [current README](../../../../../../README.md).

## Project Info (at assessment time)

- **Current Target Framework:** net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows10.0.19041.0
- **Proposed Target Framework:** net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows10.0.19041.0;net11.0-windows
- **SDK-style**: True
- **Project Kind:** ClassLibrary
- **Dependencies**: 1
- **Dependants**: 0
- **Number of Files**: 15
- **Number of Files with Incidents**: 1
- **Lines of Code**: 609
- **Estimated LOC to modify**: 0+ (at least 0.0% of the project)

## Related Projects

**Depends on (1)** — projects this one references:

- [D:\GitWare\Nugets\PDFViewer\PDFViewer.Maui\PDFViewer.Maui.csproj](../projects/PDFViewer.Maui.md)

## Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["PDFViewer.Maui.Sample.csproj"]
        MAIN["<b>📦&nbsp;PDFViewer.Maui.Sample.csproj</b><br/><small>net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows10.0.19041.0</small>"]
        click MAIN "../projects/PDFViewer.Maui.Sample.md"
    end
    subgraph downstream["Dependencies (1)"]
        P2["<b>📦&nbsp;PDFViewer.Maui.csproj</b><br/><small>net11.0-android;net11.0-ios;net11.0-maccatalyst;net11.0-windows10.0.19041.0</small>"]
        click P2 "../projects/PDFViewer.Maui.md"
    end
    MAIN --> P2

```

## API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 0 |  |
| ***Total APIs Analyzed*** | ***0*** |  |

## NuGet Package Issues

| Package | Current Version | Suggested Version | Severity | Issue |
| :--- | :---: | :---: | :---: | :--- |
| Microsoft.Extensions.Logging.Debug | 10.0.12 | 11.0.1 | 🟡 Potential | NuGet package upgrade is recommended |

Every project affected by these packages, and the versions the repository settles on: [aggregate NuGet packages](../nuget/aggregate-packages.md).

