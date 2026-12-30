# .NET Version Upgrade

**Completed migration record.** The instructions below describe the original .NET 11 / MAUI 11 upgrade, not a new task. Both projects are upgraded. For current rendering, text search, platform support, and validation limits, see the [README](../../../../README.md) and [documentation guide](../../../../Doc/README.md).

## Original preferences
- **Flow Mode**: Automatic
- **Target Framework**: net11.0
- **MAUI Target**: .NET MAUI 11
- **Commit Strategy**: Single Commit at End (recommended for the All-at-Once strategy)

## Upgrade Options

### Strategy
- Upgrade Strategy: All-at-Once

## Strategy
**Selected**: All-at-Once
**Rationale**: Two modern SDK-style projects; the library is already on .NET 11 and the sample requires TFM/package alignment.

### Execution Constraints
- Upgrade the sample TFM and package references together, keeping all configured platforms aligned.
- Keep the library at its existing .NET 11 / MAUI 11 baseline.
- Restore, build the full solution, and run all applicable tests after the change.
- Commit once after the task is validated.

## Source Control
- **Source Branch**: main
- **Working Branch**: main (user requested changes on main)
- **Pending Changes at scenario start**: None detected; not a current working-tree assertion
- **Commit Strategy**: Single commit at end of the migration task
- **Branch Sync**: Disabled (work remains on main)
