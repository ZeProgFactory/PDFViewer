# 01-maui-sample Progress Details

**Status: migration completed.** This record covers framework alignment, not a guarantee of native runtime correctness or performance. Both projects remain on .NET 11 / MAUI 11. Later changes retained text search/navigation and rolled back viewport caching, prefetch, and automatic resize-to-fit; see the [current README](../../../../../../README.md) and [documentation guide](../../../../../../Doc/README.md).

## Changes

- Moved the sample app's Android, iOS, Mac Catalyst, and Windows targets to .NET 11; aligned MAUI Controls to 11.0.20 and Logging.Debug to 11.0.1.
- Registered CommunityToolkit.Maui in the sample builder and raised its Android deployment minimum from API 21 to API 24, matching the referenced library and the MAUI 11 workload requirement.
- Replaced the sample's obsolete ListView/ViewCell example with CollectionView, corrected nullability and resource-loading checks, and documented the supported MAUI and Android minimums in README.md.
- Fixed existing nullable/platform API warnings and supplied missing XML documentation in the library; no warnings were suppressed.

## Validation

- `dotnet restore PDFViewer.slnx`: succeeded.
- `dotnet build PDFViewer.slnx -t:Rebuild --no-restore -nologo`: succeeded for all configured targets with 0 warnings and 0 errors.
- Visual Studio build: succeeded.
- Test Explorer run for `PDFViewer.Maui.Sample`: 0 tests found; the solution has no test project.
- `git diff --check`: clean.
- Confirmed both project files target .NET 11 and package versions are aligned with the library.

## Issues and Resolution

- The first MAUI 11 build rejected the sample's Android API 21 minimum; raised it to API 24.
- CommunityToolkit.Maui emitted MCT001 until `.UseMauiCommunityToolkit()` followed `.UseMauiApp<App>()`; added the required registration.
- The full rebuild exposed existing nullable and XML documentation warnings across the sample and library. Corrected the underlying contracts, guards, callbacks, and documentation; final forced rebuild is warning-free.
- Password-protected PDF rendering uses Android API 35 APIs. Added an API-level guard that reports the requirement on older Android versions rather than attempting an unavailable call.

## Self-Review

- **Quality**: The sample and library target matrices, package versions, Android minimum, and builder setup are aligned. The Apple image-rendering path no longer calls UIKit image-context APIs unavailable on iOS 17 and later. No unresolved build findings remain.
- **Integrity**: No dependencies were invented, no warning suppressions or test deletions were added, and all code changes address build compatibility, nullable behavior, or warnings surfaced by the required full rebuild.
- **Verdict**: Reviewed; no blocking findings.

## Source control

The migration was completed on `main`; consult the Git history for commits. This document does not request another commit or describe the current working-tree status.
