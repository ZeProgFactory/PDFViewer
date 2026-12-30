# .NET Version Upgrade Plan

**Status: completed.** This is the original migration plan, not outstanding work. Both projects now target .NET 11 / MAUI 11. See [results](tasks/01-maui-sample/progress-details.md), the [current README](../../../../README.md), and the [documentation guide](../../../../Doc/README.md) for the later rendering rollback and retained text search.

## Original overview

**Target**: Align the PDFViewer solution on .NET 11 and .NET MAUI 11.
**Scope at assessment time**: 2 SDK-style projects, 2,699 lines of code. The library already targeted .NET 11; the sample app was the remaining .NET 10 project.

## Upgrade Options

| Option | Selected | Why |
|--------|----------|-----|
| Upgrade Strategy | All-at-Once | Both projects use modern SDK-style .NET; the sample needs framework and package alignment, and the assessment found no API compatibility issues. |

### Selected Strategy
**All-at-Once** — All projects upgraded simultaneously in a single operation.
**Rationale**: Two modern SDK-style projects with a clear project reference; the library already targets .NET 11 and the sample only needs TFM and package alignment.

## Tasks

### 01-maui-sample: Upgrade sample app to .NET 11 and MAUI 11

Align `PDFViewer.Maui.Sample` with the referenced `PDFViewer.Maui` library and the requested .NET 11 / MAUI 11 baseline. The assessment identifies the sample as the only project still targeting .NET 10 and flags `Microsoft.Extensions.Logging.Debug` 10.0.12 for update to 11.0.1. The library already targets .NET 11 across Android, iOS, Mac Catalyst, and Windows and uses `Microsoft.Maui.Controls` 11.0.20; the sample must use compatible target frameworks and package versions. The assessment reports no API compatibility issues.

Before editing, verify the sample's platform minimums and package references against the library and the installed MAUI 11 workload so the upgraded target matrix remains valid.

**Done when**: Both projects target .NET 11 for their configured platforms; the sample uses MAUI Controls 11.0.20 and Microsoft.Extensions.Logging.Debug 11.0.1; the full solution builds without errors or warnings; and all applicable tests pass.
