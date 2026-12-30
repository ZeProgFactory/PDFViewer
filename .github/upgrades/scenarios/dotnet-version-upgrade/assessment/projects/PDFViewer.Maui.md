# PDFViewer.Maui\PDFViewer.Maui.csproj

[← Back to the assessment index](../../assessment.md)

> Historical assessment snapshot. The library remains on .NET 11 / MAUI 11 and the sample has also completed that migration; the diagram below preserves its earlier .NET 10 state. Source counts are not current. See the [current README](../../../../../../README.md) for rendering rollback, search support, and platform limits.

## Project Info (at assessment time)

- **Current Target Framework:** net11.0-android;net11.0-ios;net11.0-maccatalyst;net11.0-windows10.0.19041.0✅
- **SDK-style**: True
- **Project Kind:** ClassLibrary
- **Dependencies**: 0
- **Dependants**: 1
- **Number of Files**: 20
- **Lines of Code**: 2090
- **Estimated LOC to modify**: 0+ (at least 0.0% of the project)

## Related Projects

**Depended on by (1)** — projects that reference this one:

- [D:\GitWare\Nugets\PDFViewer\PDFViewer.Maui.Sample\PDFViewer.Maui.Sample.csproj](../projects/PDFViewer.Maui.Sample.md)

## Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph upstream["Dependants (1)"]
        P1["<b>📦&nbsp;PDFViewer.Maui.Sample.csproj</b><br/><small>net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows10.0.19041.0</small>"]
        click P1 "../projects/PDFViewer.Maui.Sample.md"
    end
    subgraph current["PDFViewer.Maui.csproj"]
        MAIN["<b>📦&nbsp;PDFViewer.Maui.csproj</b><br/><small>net11.0-android;net11.0-ios;net11.0-maccatalyst;net11.0-windows10.0.19041.0</small>"]
        click MAIN "../projects/PDFViewer.Maui.md"
    end
    P1 --> MAIN

```

## API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 0 |  |
| ***Total APIs Analyzed*** | ***0*** |  |

