# Projects and dependencies analysis

> Historical pre-upgrade assessment. The migration is complete: both projects now target .NET 11 with MAUI Controls 11.0.20, and the sample uses Logging.Debug 11.0.1. Counts, package versions, diagrams, and proposed frameworks below are preserved assessment inputs, not current requirements. The proposed mixed .NET 10/.NET 11 Windows target was not adopted. See [migration results](tasks/01-maui-sample/progress-details.md), the [current README](../../../../README.md), and the [documentation guide](../../../../Doc/README.md).

This document records the projects and their dependencies as assessed before upgrading to .NETCoreApp,Version=v11.0.

Detailed findings live alongside this file in `assessment/`. This page is the index: read it first, then open only the documents you need.

## Table of Contents

- [Executive Summary](#executive-summary)
  - [Highlevel Metrics](#highlevel-metrics)
  - [Projects Compatibility](#projects-compatibility)
  - [Package Compatibility](#package-compatibility)
  - [API Compatibility](#api-compatibility)
- [Top API Migration Challenges](#top-api-migration-challenges)
  - [Technologies and Features](#technologies-and-features)
  - [Most Frequent API Issues](#most-frequent-api-issues)
- [Detailed Reports](#detailed-reports)
  - [Projects Relationship Graph](assessment/project-graph.md)
  - [Aggregate NuGet packages details](assessment/nuget/aggregate-packages.md)
  - [Most Frequent API Issues (complete list)](assessment/api-issues/most-frequent-api-issues.md)
  - [Project Details](#project-details)

## Executive Summary

### Highlevel Metrics

| Metric | Count | Status |
| :--- | :---: | :--- |
| Total Projects | 2 | 1 require upgrade |
| Total NuGet Packages | 119 | 1 need upgrade |
| Total Code Files | 33 |  |
| Total Code Files with Incidents | 1 |  |
| Total Lines of Code | 2699 |  |
| Total Number of Issues | 2 |  |
| Proposed Target Framework | net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows10.0.19041.0;net11.0-windows |  |
| Estimated LOC to modify | 0+ | at least 0.0% of codebase |

### Projects Compatibility

| Project | Target Framework | Difficulty | Package Issues | API Issues | Binding Issues | Est. LOC Impact | Description |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| [PDFViewer.Maui.Sample\PDFViewer.Maui.Sample.csproj](assessment/projects/PDFViewer.Maui.Sample.md) | net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows10.0.19041.0 | 🟢 Low | 1 | 0 | 0 |  | ClassLibrary, Sdk Style = True |
| [PDFViewer.Maui\PDFViewer.Maui.csproj](assessment/projects/PDFViewer.Maui.md) | net11.0-android;net11.0-ios;net11.0-maccatalyst;net11.0-windows10.0.19041.0 | ✅ None | 0 | 0 | 0 |  | ClassLibrary, Sdk Style = True |

### Package Compatibility

| Status | Count | Percentage |
| :--- | :---: | :---: |
| ✅ Compatible | 118 | 99.2% |
| ⚠️ Incompatible | 0 | 0.0% |
| 🔄 Upgrade Recommended | 1 | 0.8% |
| ***Total NuGet Packages*** | ***119*** | ***100%*** |

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 0 |  |
| ***Total APIs Analyzed*** | ***0*** |  |

## Top API Migration Challenges

### Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |

### Most Frequent API Issues

| API | Count | Percentage | Category |
| :--- | :---: | :---: | :--- |

The table above is the top 10. See [the complete list](assessment/api-issues/most-frequent-api-issues.md) for every affected API.

## Detailed Reports

- [Projects Relationship Graph](assessment/project-graph.md)
- [Aggregate NuGet packages details](assessment/nuget/aggregate-packages.md)
- [Most Frequent API Issues (complete list)](assessment/api-issues/most-frequent-api-issues.md)

### Project Details

- [PDFViewer.Maui.Sample\PDFViewer.Maui.Sample.csproj](assessment/projects/PDFViewer.Maui.Sample.md)
- [PDFViewer.Maui\PDFViewer.Maui.csproj](assessment/projects/PDFViewer.Maui.md)


