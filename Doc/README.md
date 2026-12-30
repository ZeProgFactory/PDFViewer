# Documentation guide

[Back to the project README](../README.md)

## Which documentation is current?

The root README and this guide describe the current .NET 11 / MAUI 11 source. The root README is also included in the NuGet package during packing; the published package may predate the source branch.

| Item | Purpose and status |
|---|---|
| `ScreenShots` | Existing iOS, Android, and Windows screenshots. Preserved; they may predate the search toolbar. |
| `PDFViewer.Maui.DSjson` | Configuration for an external assembly/XML-documentation generator, updated to read .NET 11 output. Its absolute paths must be adapted to a different checkout. |
| `DocGen/index.pdf` | Archived generated API documentation; not regenerated for the current search and rendering changes. |
| `DocGen.zip`, `DocGen (2).zip` | Historical generated Markdown/PDF exports. Do not treat their platform or API descriptions as current. |
| `icon.png` | NuGet package icon. |
| `../.github/upgrades/scenarios/dotnet-version-upgrade` | Completed migration record, including explicitly historical assessment reports. |

No documentation-generator executable or source project is included in this repository. Do not label the PDF/ZIP snapshots as regenerated without running the external generator and checking its output.

## Rendering behavior after rollback

The viewer uses a two-axis `ScrollView` with a page view for every page; it does not use a virtualized `CollectionView`. The experimental viewport selection, image eviction, prefetch queue, estimated dimensions, and automatic resize-to-fit handlers have been removed.

Page-image bindings trigger instance-specific render requests immediately. Duplicate in-flight requests for the same page are coalesced, and results from an obsolete document generation are ignored. Images are retained until pages are cleared or the document is unloaded; there is no image-count or byte-budget limit. This restores binding-driven behavior but does not guarantee low memory use or a particular first-page time.

Resizing does not automatically rescale all pages or schedule new rendering. Reapply `DoZoom(ZoomFactor)` once resizing has settled if a new width-fit scale is desired. Zoom and rotation change display geometry; they do not increase the native page-render resolution.

## API conventions

| API | Convention |
|---|---|
| `LoadPDF(...)` | Returns a document-load result, not a first-image-visible signal. `genPages: false` opens the document without creating page views. |
| `IsBusy` | Document-load state only; not a render-completion or search-progress signal. |
| `LastMessage` | Load, render, or owned-file cleanup message. Cancelled/superseded loads can return `false` without setting an error. |
| `ScrollToAsync(uint)` | One-based page number. Zero selects the first page; values past the end select the last. |
| `CurrentPageNumber` | One-based current page, or zero when no page is current. |
| `RenderPageToImageSource(int)` | One-based page number. |
| `SavePageAsImageAsync(string, uint)` | Zero-based page index; writes PNG. |
| `PDFToImageHelper.SavePageAsImageAsync(...)` | Zero-based page index; writes PNG. |
| `PDFToImageHelper.GetPageAsImageSourceAsync(...)` | Experimental, one-based page number. |
| `ClearPages()` | Removes page views, invalidates render results, and clears search state; does not close the native document or recreate views. |
| `UnloadPDF()` | Clears pages/search, cancels built-in acquisition, releases the native document, and deletes the viewer-owned temporary source. |

Invoke viewer APIs and static image helpers on the UI thread. Some native render/export work is synchronous even when exposed through a task-returning method. Export methods are not uniform across platforms in how they report errors; verify output and applicable messages rather than assuming task completion proves success.

The viewer owns temporary files returned by the exact built-in HTTP and embedded-resource source types. Custom implementations and subclasses retain responsibility for their files. The `IPdfSource` contract does not expose cancellation. Avoid sharing a mutable source instance between concurrent loads, and do not call the legacy global `PdfTempFileHelper.DeleteTempFiles()` while any viewer may still need files in that folder.

## Search behavior and limitations

- Search is driven by the toolbar; there is no public search method or results collection.
- Android requires API 35 or later. Older Android and Windows display an explicit unsupported message.
- Apple platforms use PDFKit with case-insensitive matching. Android matching follows its native engine.
- Previous/next navigation wraps. Editing the query or clearing it invalidates old results; replacing or unloading the document also resets search.
- Highlights share the page's display transform for zoom and user rotation. Native alignment for intrinsically rotated pages is still unverified.
- Search uses a cancellable cache copy and a separate native document on a worker thread. An active native call may finish before cancellation takes effect; stale results are discarded.
- The cache copy is removed after search completion, with cleanup errors logged/reported. Abnormal process termination can leave it behind under `PDFViewerSearch` in the app cache.
- No OCR is performed. A scanned PDF without a searchable text layer can return no matches.

## Updating generated API documentation

1. Build the Windows library from the repository root:

   ```powershell
   dotnet build PDFViewer.Maui\PDFViewer.Maui.csproj -f net11.0-windows10.0.19041.0 -p:GeneratePackageOnBuild=false
   ```

2. Confirm that `PDFViewer.Maui.dll` and `PDFViewer.Maui.xml` exist under `PDFViewer.Maui\bin\Debug\net11.0-windows10.0.19041.0`.
3. Adapt the DLL, XML, and output paths in `PDFViewer.Maui.DSjson` to the local checkout and open that configuration in the external generator used for the existing exports.
4. Review the generated output against the current source, especially platform search support, threading, PNG export, and page-number conventions. Only then replace the archived PDF/ZIP exports and remove their historical labels from both guides.

## Validation and remaining device checks

The most recent full solution build after the rendering rollback completed for Android, iOS, MacCatalyst, and Windows with zero warnings and errors. Session-only regression checks against linked production code and UI/native stubs covered immediate binding requests, duplicate/stale result handling, explicit zoom, and 1,000 simulated resizes without viewer-triggered render/rescale work. Source acquisition and lifecycle checks were also exercised during implementation. These harnesses are not checked-in tests; the solution has no persistent test project.

Native end-to-end responsiveness has not been remeasured after rollback. A previous Android emulator attempt was blocked by insufficient storage when installing the self-contained sample. Apple runtime and rotated-page highlight checks remain outstanding. Building successfully does not resolve these validation gaps.

When a suitable device or simulator is available, check:

- Time to the first visible page for short, long, and complex PDFs; distinguish `LoadPDF` completion from actual display.
- Repeated window resizing, two-axis scrolling, explicit width-fit zoom, and all quarter-turn rotations, with and without search results.
- Search counts, next/previous wrap, clearing/editing during search, unsupported platforms, and scanned PDFs with/without an OCR layer.
- Highlight alignment for portrait, landscape, non-zero PDF box origins, and intrinsic PDF rotations.
- Rapid document replacement, unload during acquisition/search, two independent viewers, and cleanup without deleting caller-owned PDFs.
- Password success/failure, export output and indexing, and memory use with large documents.
