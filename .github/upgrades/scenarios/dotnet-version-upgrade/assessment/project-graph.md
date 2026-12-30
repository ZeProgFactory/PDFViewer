# Projects Relationship Graph

[← Back to the assessment index](../assessment.md)

> Historical pre-upgrade graph. Both projects now target .NET 11 / MAUI 11; the sample still references the library. See [migration results](../tasks/01-maui-sample/progress-details.md) and the [current README](../../../../../README.md).

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart LR
    P1["<b>📦&nbsp;PDFViewer.Maui.Sample.csproj</b><br/><small>net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows10.0.19041.0</small>"]
    P2["<b>📦&nbsp;PDFViewer.Maui.csproj</b><br/><small>net11.0-android;net11.0-ios;net11.0-maccatalyst;net11.0-windows10.0.19041.0</small>"]
    P1 --> P2
    click P1 "projects/PDFViewer.Maui.Sample.md"
    click P2 "projects/PDFViewer.Maui.md"

```

