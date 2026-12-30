# PDFViewer

A .NET MAUI PDF viewer using the native PDF engines on Android, iOS, MacCatalyst, and Windows. Based on ideas and code from [vitalii-vov/Maui.PDFView](https://github.com/vitalii-vov/Maui.PDFView).

_“Powered by native PDF engines. Wrapped in simplicity.”_

![NuGet Version](https://img.shields.io/nuget/v/ZPF.PDFViewer.Maui)
![NuGet Downloads](https://img.shields.io/nuget/dt/ZPF.PDFViewer.Maui)
![GitHub License](https://img.shields.io/github/license/ZeProgFactory/PDFViewer)
![Last commit](https://img.shields.io/github/last-commit/ZeProgFactory/PDFViewer)
[![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/ZeProgFactory/PDFViewer)

## Current status

The source targets **.NET 11 and .NET MAUI 11**. Text search, match navigation, and highlights are retained. The experimental viewport cache, prefetch queue, estimated page sizes, and automatic resize-to-fit behavior were rolled back following first-page latency and resize-freeze reports. No measured native responsiveness improvement is claimed.

| Platform | Configured minimum OS | Text search | Password-protected PDFs |
|---|---|---|---|
| Android | Android 7.0 / API 24 | Android 15 / API 35 or later | Android 15 / API 35 or later |
| iOS | iOS 15.0 | PDFKit search | Supported by PDFKit |
| MacCatalyst | MacCatalyst 15.0 | PDFKit search; device validation pending | Supported by PDFKit |
| Windows | Windows 10 version 1809 / build 17763 | Not supported by the current implementation | Supported by Windows.Data.Pdf |

Both projects build for all configured targets. Builds and isolated regression checks are not a substitute for device testing: first-page latency, native resizing responsiveness, and highlight alignment on intrinsically rotated PDF pages still need verification. MacCatalyst has not been runtime-tested. The Windows target framework uses SDK version `10.0.19041.0`; its configured deployment minimum is `10.0.17763.0`.

## Screenshots

These existing screenshots are preserved for reference and may not show the latest search toolbar.

<div id="image-table">
  <table>
    <tr>
      <td style="padding:10px">
        <img src="https://raw.githubusercontent.com/ZeProgFactory/PDFViewer/refs/heads/main/Doc/ScreenShots/iOS01.png" alt="PDFViewer on iOS" height="500">
      </td>
      <td style="padding:10px">
        <img src="https://raw.githubusercontent.com/ZeProgFactory/PDFViewer/refs/heads/main/Doc/ScreenShots/Android01.png" alt="PDFViewer on Android" height="500">
      </td>
      <td style="padding:10px">
        <img src="https://raw.githubusercontent.com/ZeProgFactory/PDFViewer/refs/heads/main/Doc/ScreenShots/WinUI01.png" alt="PDFViewer on Windows" height="500">
      </td>
    </tr>
  </table>
</div>

## Installation

Install [ZPF.PDFViewer.Maui from NuGet](https://www.nuget.org/packages/ZPF.PDFViewer.Maui):

```powershell
dotnet add package ZPF.PDFViewer.Maui
```

Or use the Visual Studio Package Manager Console:

```powershell
Install-Package ZPF.PDFViewer.Maui
```

The NuGet badge describes the published package, not the current source branch. Check the chosen package's framework requirements; use a project reference when testing changes from this repository.

Register CommunityToolkit.Maui in your app's `MauiProgram`:

```csharp
using CommunityToolkit.Maui;

builder
    .UseMauiApp<App>()
    .UseMauiCommunityToolkit();
```

Add a named viewer to a page. The control currently uses its own binding context internally.

```xaml
<ContentPage
    x:Class="Example.MainPage"
    xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    xmlns:pdf="clr-namespace:ZPF.PDFViewer.Maui;assembly=PDFViewer.Maui">

    <pdf:PDFViewer x:Name="pdfViewer"
                   IsToolbarVisible="True"
                   BackgroundColor="AntiqueWhite"
                   ToolbarColor="LightGray" />
</ContentPage>
```

## Loading documents

Call viewer methods on the UI thread. The examples below run in the hosting page's code-behind after initialization.

```csharp
using ZPF.PDFViewer.DataSources;

// A local PDF file; optionally supply a password.
bool loaded = await pdfViewer.LoadPDF(fullPath);
bool unlocked = await pdfViewer.LoadPDF(fullPath, password);

// Explicit file source, HTTP download, or embedded resource.
bool fromFile = await pdfViewer.LoadPDF(new FilePdfSource(), fullPath);
bool fromUrl = await pdfViewer.LoadPDF(new HttpPdfSource(), pdfUrl);
bool fromResource = await pdfViewer.LoadPDF(new AssetPdfSource(), "Example.Resources.PDF.document.pdf");
```

These are alternative loading examples; each new load replaces the previous document. Configure embedded PDFs with the **EmbeddedResource** build action in the application assembly. `AssetPdfSource` resolves a unique resource-name suffix; it is not a general MAUI raw-asset loader. `HttpPdfSource` downloads to a temporary file and uses a 15-second HTTP timeout. Android apps need Internet permission for HTTP sources; the sample manifest includes it.

`IPdfSource` provides a local file path to the native renderer. Implement its `LastMessage`, `GetFilePathAsync()`, and `LoadPDF(string)` members to support other sources. Files returned by custom sources remain the caller's responsibility.

### Load results and errors

```csharp
if (!await pdfViewer.LoadPDF(fullPath, password))
{
    await DisplayAlertAsync("Could not load PDF", pdfViewer.LastMessage, "OK");
}
```

`LoadPDF` returns `false` on failure or when superseded/cancelled. Cancellation does not necessarily set an error message. `LastMessage` reports load/render and temporary-file cleanup errors; search errors appear in the search bar instead. `IsBusy` covers document loading, not completion of page rendering or text search. A successful load does not guarantee that the first page image is already displayed.

### Rendering, resizing, and document lifetime

- Images are requested directly by page bindings, without waiting for viewport layout. Page views are still created for the entire document: this is **not UI virtualization**.
- There is **no bounded image cache or viewport prefetch**. Rendered images are retained while their pages remain in the viewer; long documents can use substantial memory.
- Window resizing does not automatically rescale every page, evict images, or request new page renders. To fit pages to a new width, use the zoom controls or call `await pdfViewer.DoZoom(pdfViewer.ZoomFactor)` after resizing has finished.
- Loading another document or calling `UnloadPDF()` invalidates obsolete render results and releases the native document. It also cancels built-in HTTP/embedded-resource acquisition and clears search state.
- The viewer deletes temporary PDFs that it acquired through the built-in `HttpPdfSource` and `AssetPdfSource`. It does not delete caller-owned local files or files returned by custom sources or subclasses of these source types.
- The current `IPdfSource` interface has no cancellation token. An obsolete custom acquisition must finish before its result can be ignored.
- `ClearPages()` removes page views and search state but leaves the native document open; it does not repopulate the views. Use `UnloadPDF()` to release the document, or load it again to recreate views.

Call `pdfViewer.UnloadPDF()` when the host no longer needs the document. Do not call the legacy global `PdfTempFileHelper.DeleteTempFiles()` while other viewers may be using temporary PDFs.

## Text search and match navigation

With `IsToolbarVisible="True"`:

1. Enter text and select **Find**, or submit using the keyboard's search action.
2. Use the previous/next buttons to navigate matches. Navigation wraps at the first and last match.
3. The status shows the current match and total count. Matches are highlighted; the current match uses a different color.
4. Edit the query or select the clear button to cancel the current query and clear results. Loading, unloading, or clearing the document also resets search.

Search uses PDFKit on Apple platforms and native PDF text search on Android API 35 or later. Windows and older Android versions show an explicit unsupported message, not an empty successful result. Scanned/image-only PDFs need an existing OCR text layer; **OCR is not included**. Matching behavior follows the native engine; Apple search is case-insensitive. There is currently no public programmatic search API.

Search takes a cancellable temporary copy in the app cache and uses a separate native document on a worker thread. Obsolete results are ignored, but an active native search call may not stop immediately. Copies are deleted after the search completes; abnormal termination can leave a copy in the app cache. Device validation of highlights, particularly intrinsic page rotation, remains outstanding.

## Page navigation, zoom, and rotation

```csharp
await pdfViewer.ScrollToFirstAsync();
await pdfViewer.ScrollToAsync(3);       // One-based page number.
await pdfViewer.ScrollToLastAsync();

await pdfViewer.DoZoom(1.0);            // Fit to the current viewer width.
await pdfViewer.DoZoom(1.5);            // 150% of the width-fit scale.
pdfViewer.RotateClockwise();
pdfViewer.RotateCounterClockwise();
pdfViewer.PageRotation = 180;
```

`CurrentPageNumber` is one-based, or zero when no page is current. `Infos` exposes document metadata and `Pages` contains page models. `ScrollToAsync(0)` goes to the first page; a page past the end goes to the last. `ClickOnPage` and `DoubleClickOnPage` are available for page interactions; the sample demonstrates event handlers and zooming on double-click.

## Exporting page images

The save methods write **PNG** regardless of the output filename extension. Use a valid writable path and a `.png` filename. File-export page indexes are **zero-based**, unlike navigation and image-source rendering.

```csharp
await pdfViewer.SaveFirstPageAsImageAsync(outputPngPath);
await pdfViewer.SavePageAsImageAsync(outputPngPath, pageNumber: 0);

// Helpers create a temporary viewer for an existing local file.
await PDFToImageHelper.SaveFirstPageAsImageAsync(fullPath, outputPngPath);
await PDFToImageHelper.SavePageAsImageAsync(fullPath, outputPngPath, pageNumber: 0);
```

Import `ZPF.PDFViewer.Maui` for `PDFToImageHelper`. Its experimental `GetFirstPageAsImageSourceAsync` and `GetPageAsImageSourceAsync` methods return image sources; the latter uses **one-based** page numbers (default `1`). These helpers must also run on the UI thread because they create a MAUI control. Export APIs have platform-specific error handling; do not assume completion alone guarantees a file was written. For password-protected PDFs, load a viewer with the password and use its export methods; the static helpers have no password parameter.

## Building and trying the sample

Use a .NET 11 SDK, compatible MAUI 11 workloads, and each target platform's SDK/toolchain. Apple device builds and deployment require a Mac with a compatible Xcode installation. Windows targets are included only when building on Windows.

From the repository root:

```powershell
dotnet workload restore PDFViewer.slnx
dotnet restore PDFViewer.slnx
dotnet build PDFViewer.slnx --no-restore -p:GeneratePackageOnBuild=false
```

Open `PDFViewer.slnx` in Visual Studio and run `PDFViewer.Maui.Sample` on a configured target. Its toolbar offers embedded PDFs, HTTP sources, password input, a file picker, and error examples. A fresh launch does not load a PDF until one is selected; an existing remembered file can be restored. The optional hidden cover thumbnail is not exported while hidden.

There is no persistent test project in the solution. Recent validation consists of full multi-target builds and session-only regression harnesses using UI/native stubs; it does not establish native latency or highlight accuracy. For remaining device checks and API details, see the [documentation guide](https://github.com/ZeProgFactory/PDFViewer/blob/main/Doc/README.md).

## Additional documentation

- [Documentation guide and API conventions](https://github.com/ZeProgFactory/PDFViewer/blob/main/Doc/README.md) is the maintained companion to this README.
- [Archived generated PDF](https://github.com/ZeProgFactory/PDFViewer/blob/main/Doc/DocGen/index.pdf) and the ZIP exports under `Doc` are historical snapshots, not current API or platform guidance.
- The `.github/upgrades/scenarios/dotnet-version-upgrade` documents record the completed .NET 11 migration. Their assessment figures describe the pre-upgrade snapshot, not the current source.

See [LICENSE](https://github.com/ZeProgFactory/PDFViewer/blob/main/LICENSE) for the MIT license.
