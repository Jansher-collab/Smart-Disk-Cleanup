# Project Blueprint

## Product
Smart Disk Cleanup & Storage Analyzer is a local-first Windows desktop application that helps users understand disk usage and safely clean unnecessary files.

## Core Goals
- Provide clear visibility into storage usage.
- Identify large, temporary, and duplicate files.
- Support safe cleanup with explicit confirmation.
- Keep all actual files on the local machine.
- Store only metadata/history/settings in MongoDB.

## Planned Features
1. **Storage Dashboard** - overview of drives, usage, recent activity.
2. **Drive Analyzer** - folder/category breakdown for selected drives.
3. **Large File Finder** - find files above configurable size thresholds.
4. **Temporary Files Scanner** - detect safe-to-review temp files.
5. **Duplicate File Finder** - detect duplicates (size prefilter + SHA-256 verification).
6. **Safe Cleanup Manager** - review/confirm/recycle-bin cleanup workflow.
7. **Before/After Storage Reports** - compare space before and after cleanup.
8. **Scan & Cleanup History** - metadata history stored in MongoDB.
9. **Application Settings** - safe defaults and user preferences.

## Non-Goals (Foundation Phase)
- No full scan/cleanup engine implementation yet.
- No cloud sync or paid APIs.
- No permanent deletion by default.
- No storing file contents in MongoDB.

## Technology
- Frontend: React, TypeScript, Vite, Tailwind CSS v4
- Backend: ASP.NET Core (.NET 10), C#
- Database: MongoDB (local)
- Desktop: Electron
- Testing: xUnit/Moq/Coverlet, frontend tests added as features land

## Design System
- Midnight Navy: `#111827`
- Dark Slate: `#1F2937`
- Electric Cyan: `#06B6D4`
- Off White: `#F9FAFB`
- Cool Grey: `#9CA3AF`
- Electric Violet: `#8B5CF6`
- Emerald Green: `#10B981`
- Amber: `#F59E0B`
