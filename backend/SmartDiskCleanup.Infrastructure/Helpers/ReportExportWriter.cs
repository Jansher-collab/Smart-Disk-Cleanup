using System.Globalization;
using System.Text;
using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Infrastructure.Helpers;

/// <summary>
/// Dependency-free CSV and PDF report writers. Both serialize the exact same StorageReportDto
/// shown in the UI, using identical byte formatting so exported values match displayed values.
/// PDF output is a standards-compliant PDF 1.4 document with built-in Helvetica fonts.
/// </summary>
public static class ReportExportWriter
{
    private const double PageWidth = 612;
    private const double PageHeight = 792;
    private const double MarginX = 50;
    private const double FirstLineY = 744;
    private const double LineHeight = 14;
    private const int LinesPerPage = 48;

    public static string FormatBytes(long bytes)
    {
        if (bytes < 0) return "0 B";
        if (bytes == 0) return "0 B";
        string[] units = ["B", "KB", "MB", "GB", "TB", "PB"];
        var i = Math.Min((int)Math.Floor(Math.Log(bytes) / Math.Log(1024)), units.Length - 1);
        var value = bytes / Math.Pow(1024, i);
        var decimals = value >= 100 || i == 0 ? 0 : 1;
        return $"{value.ToString($"F{decimals}", CultureInfo.InvariantCulture)} {units[i]}";
    }

    public static string FormatUtc(DateTime? value) =>
        value?.ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture) ?? "Unavailable";

    public static string FormatSignedBytes(long? bytes) =>
        bytes is null ? "Unavailable" : (bytes.Value >= 0 ? "+" : "") + FormatBytes(bytes.Value);

    public static byte[] BuildCsv(StorageReportDto report)
    {
        var sb = new StringBuilder();
        void Row(params string?[] fields) => sb.AppendLine(string.Join(",", fields.Select(EscapeCsv)));
        void Section(string title)
        {
            sb.AppendLine();
            Row(title);
        }

        sb.Append('\uFEFF');
        Row("Smart Disk Cleanup - Storage Report");
        Row("Generated", FormatUtc(report.GeneratedAtUtc));
        Row("Recycled Size Note", "Recycled file size is the size of files verified moved to the Recycle Bin. Actual freed disk space is only shown when reliable before/after readings exist and may not increase until the Recycle Bin is emptied.");

        Section("Live Storage Summary");
        if (report.LiveStorage is null)
        {
            Row("Live capacity", "Unavailable");
        }
        else
        {
            Row("Generated", FormatUtc(report.LiveStorage.GeneratedAtUtc));
            Row("Ready Drives", report.LiveStorage.ReadyDriveCount.ToString(CultureInfo.InvariantCulture));
            Row("Total Drives", report.LiveStorage.DriveCount.ToString(CultureInfo.InvariantCulture));
            Row("Total Bytes", report.LiveStorage.TotalBytes.ToString(CultureInfo.InvariantCulture), FormatBytes(report.LiveStorage.TotalBytes));
            Row("Used Bytes", report.LiveStorage.UsedBytes.ToString(CultureInfo.InvariantCulture), FormatBytes(report.LiveStorage.UsedBytes));
            Row("Free Bytes", report.LiveStorage.FreeBytes.ToString(CultureInfo.InvariantCulture), FormatBytes(report.LiveStorage.FreeBytes));
            Row("Usage Percent", FormatPercent(report.LiveStorage.UsagePercent));
        }

        Section("Drive-wise Storage (Live Snapshot)");
        Row("Drive", "Label", "Type", "Format", "Ready", "Total Bytes", "Total", "Used Bytes", "Used", "Free Bytes", "Free", "Usage Percent");
        foreach (var d in report.LiveStorage?.Drives ?? [])
        {
            Row(d.Name, d.Label, d.DriveType, d.DriveFormat, d.IsReady ? "Yes" : "No",
                d.TotalBytes.ToString(CultureInfo.InvariantCulture), FormatBytes(d.TotalBytes),
                d.UsedBytes.ToString(CultureInfo.InvariantCulture), FormatBytes(d.UsedBytes),
                d.FreeBytes.ToString(CultureInfo.InvariantCulture), FormatBytes(d.FreeBytes),
                FormatPercent(d.UsagePercent));
        }
        if (report.LiveStorage?.Drives.Count is null or 0) Row("No live drive data available");

        Section("Drive Analysis Reports (Persisted Completed Scans)");
        Row("Drive", "Scan ID", "Scanned At", "Total Bytes", "Total", "Used Bytes", "Used", "Free Bytes", "Free", "Usage Percent", "Files Scanned", "Bytes Scanned", "Bytes Scanned (Formatted)");
        foreach (var d in report.DriveReports)
        {
            Row(d.Drive, d.ScanId, FormatUtc(d.ScannedAtUtc),
                d.TotalBytes?.ToString(CultureInfo.InvariantCulture) ?? "Unavailable", FormatOptionalBytes(d.TotalBytes),
                d.UsedBytes?.ToString(CultureInfo.InvariantCulture) ?? "Unavailable", FormatOptionalBytes(d.UsedBytes),
                d.FreeBytes?.ToString(CultureInfo.InvariantCulture) ?? "Unavailable", FormatOptionalBytes(d.FreeBytes),
                d.UsagePercent is null ? "Unavailable" : FormatPercent(d.UsagePercent.Value),
                d.FilesScanned.ToString(CultureInfo.InvariantCulture),
                d.BytesScanned.ToString(CultureInfo.InvariantCulture), FormatBytes(d.BytesScanned));
        }
        if (report.DriveReports.Count == 0) Row("No completed drive analysis scans recorded");

        Section("File Category Breakdown (From Latest Completed Drive Analysis)");
        Row("Category", "Bytes", "Formatted", "Files", "Percent", "Source Scan ID", "Scanned At");
        foreach (var c in report.CategoryBreakdown?.Categories ?? [])
        {
            Row(c.Category, c.Bytes.ToString(CultureInfo.InvariantCulture), FormatBytes(c.Bytes),
                c.Files.ToString(CultureInfo.InvariantCulture), FormatPercent(c.Percent),
                report.CategoryBreakdown?.SourceScanId ?? "", FormatUtc(report.CategoryBreakdown?.SourceScannedAtUtc));
        }
        if (report.CategoryBreakdown?.Categories.Count is null or 0) Row("No category breakdown available");

        WriteFindingSection(Section, fields => Row(fields), "Large Files Summary", report.LargeFilesSummary);
        WriteFindingSection(Section, fields => Row(fields), "Temporary Files Summary", report.TempFilesSummary);

        Section("Duplicate Files Summary");
        if (report.DuplicatesSummary is null)
        {
            Row("No completed duplicate scan recorded");
        }
        else
        {
            var dup = report.DuplicatesSummary;
            Row("Scan ID", dup.ScanId);
            Row("Scanned At", FormatUtc(dup.ScannedAtUtc));
            Row("Groups", dup.GroupCount.ToString(CultureInfo.InvariantCulture));
            Row("Duplicate File Count", dup.DuplicateFileCount.ToString(CultureInfo.InvariantCulture));
            Row("Redundant Bytes", dup.RedundantBytes.ToString(CultureInfo.InvariantCulture), FormatBytes(dup.RedundantBytes));
            Row("Truncated", dup.Truncated ? "Yes" : "No");
            Row("Findings Metadata", dup.FindingsAvailable ? "Available" : "Unavailable");
            Row("Summary", dup.Summary ?? "Unavailable");
        }

        Section("Cleanup Summary (Recycle Bin Only)");
        var cs = report.CleanupSummary;
        Row("Operations", cs.OperationCount.ToString(CultureInfo.InvariantCulture));
        Row("Files Recycled", cs.FilesSucceeded.ToString(CultureInfo.InvariantCulture));
        Row("Files Skipped", cs.FilesSkipped.ToString(CultureInfo.InvariantCulture));
        Row("Files Failed", cs.FilesFailed.ToString(CultureInfo.InvariantCulture));
        Row("Recycled File Size (Bytes)", cs.BytesReclaimed.ToString(CultureInfo.InvariantCulture), FormatBytes(cs.BytesReclaimed));
        Row("Operations With Reliable Before/After", cs.ReliableBeforeAfterCount.ToString(CultureInfo.InvariantCulture));
        Row("Actual Freed Disk Space", "Not aggregated; see per-operation observed free-space changes below. Recycle Bin files still occupy disk until emptied.");

        Section("Cleanup Operations (Before/After)");
        Row("Cleanup ID", "Started At", "Status", "Drive", "Recycled", "Skipped", "Failed",
            "Recycled Size Bytes", "Recycled Size", "Free Before", "Free After", "Observed Free Space Change", "Summary");
        foreach (var op in report.CleanupOperations)
        {
            Row(op.CleanupId, FormatUtc(op.StartedAtUtc), op.Status, op.DriveName ?? "",
                op.FilesSucceeded.ToString(CultureInfo.InvariantCulture),
                op.FilesSkipped.ToString(CultureInfo.InvariantCulture),
                op.FilesFailed.ToString(CultureInfo.InvariantCulture),
                op.BytesReclaimed.ToString(CultureInfo.InvariantCulture), FormatBytes(op.BytesReclaimed),
                FormatOptionalBytes(op.BytesBefore), FormatOptionalBytes(op.BytesAfter),
                FormatSignedBytes(op.ObservedFreeSpaceChange), op.Summary ?? "");
            foreach (var error in op.ErrorSamples)
                Row("", "Error sample", error);
        }
        if (report.CleanupOperations.Count == 0) Row("No cleanup operations recorded");

        Section("Historical Summary");
        var h = report.HistoricalSummary;
        Row("Scan Count", h.ScanCount.ToString(CultureInfo.InvariantCulture));
        Row("Cleanup Count", h.CleanupCount.ToString(CultureInfo.InvariantCulture));
        Row("Oldest Record", FormatUtc(h.OldestRecordUtc));
        Row("Newest Record", FormatUtc(h.NewestRecordUtc));
        foreach (var kv in h.ScansByType.OrderBy(k => k.Key))
            Row($"Scans by Type: {kv.Key}", kv.Value.ToString(CultureInfo.InvariantCulture));
        foreach (var kv in h.ScansByStatus.OrderBy(k => k.Key))
            Row($"Scans by Status: {kv.Key}", kv.Value.ToString(CultureInfo.InvariantCulture));
        foreach (var kv in h.CleanupsByStatus.OrderBy(k => k.Key))
            Row($"Cleanups by Status: {kv.Key}", kv.Value.ToString(CultureInfo.InvariantCulture));

        if (report.Notes.Count > 0)
        {
            Section("Notes");
            foreach (var note in report.Notes) Row(note);
        }

        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(sb.ToString());
    }

    public static byte[] BuildPdf(StorageReportDto report)
    {
        var lines = new List<(string Text, int Font)>
        {
            ("Smart Disk Cleanup - Storage Report", 2),
            ($"Generated: {FormatUtc(report.GeneratedAtUtc)}", 1),
            ("Recycled file size = files verified moved to the Recycle Bin.", 1),
            ("Actual freed disk space is shown only where reliable before/after readings exist", 1),
            ("and may not increase until the Recycle Bin is emptied.", 1),
            ("", 1)
        };

        void Heading(string text)
        {
            lines.Add(("", 1));
            lines.Add((text, 2));
        }
        void Line(string text, int font = 1) => lines.Add((text, font));

        Heading("Live Storage Summary");
        if (report.LiveStorage is null)
        {
            Line("Live drive capacity unavailable.");
        }
        else
        {
            var s = report.LiveStorage;
            Line($"Generated: {FormatUtc(s.GeneratedAtUtc)} | Ready drives: {s.ReadyDriveCount}/{s.DriveCount}");
            Line($"Total: {FormatBytes(s.TotalBytes)} | Used: {FormatBytes(s.UsedBytes)} | Free: {FormatBytes(s.FreeBytes)} | Usage: {FormatPercent(s.UsagePercent)}");
            foreach (var d in s.Drives)
                Line($"  {d.Name} ({d.Label}): Total {FormatBytes(d.TotalBytes)}, Used {FormatBytes(d.UsedBytes)}, Free {FormatBytes(d.FreeBytes)}, {FormatPercent(d.UsagePercent)}");
        }

        Heading("Drive Analysis Reports (Persisted Completed Scans)");
        if (report.DriveReports.Count == 0) Line("No completed drive analysis scans recorded.");
        foreach (var d in report.DriveReports)
            Line($"  {d.Drive} | {FormatUtc(d.ScannedAtUtc)} | Total {FormatOptionalBytes(d.TotalBytes)} | Used {FormatOptionalBytes(d.UsedBytes)} | Free {FormatOptionalBytes(d.FreeBytes)} | Files {d.FilesScanned:N0}");

        Heading("File Category Breakdown");
        if (report.CategoryBreakdown?.Categories.Count is null or 0)
        {
            Line("No category breakdown available.");
        }
        else
        {
            Line($"Source: {report.CategoryBreakdown.SourceScanId} ({FormatUtc(report.CategoryBreakdown.SourceScannedAtUtc)})");
            foreach (var c in report.CategoryBreakdown.Categories)
                Line($"  {c.Category}: {FormatBytes(c.Bytes)} ({FormatPercent(c.Percent)}), {c.Files:N0} files");
        }

        Heading("Large Files Summary");
        WriteFindingLines(text => Line(text), report.LargeFilesSummary, "No completed large-file scan recorded.");

        Heading("Temporary Files Summary");
        WriteFindingLines(text => Line(text), report.TempFilesSummary, "No completed temp-file scan recorded.");

        Heading("Duplicate Files Summary");
        if (report.DuplicatesSummary is null)
        {
            Line("No completed duplicate scan recorded.");
        }
        else
        {
            var dup = report.DuplicatesSummary;
            Line($"  {FormatUtc(dup.ScannedAtUtc)} | Groups: {dup.GroupCount:N0} | Duplicate files: {dup.DuplicateFileCount:N0} | Redundant: {FormatBytes(dup.RedundantBytes)} | Findings: {(dup.FindingsAvailable ? "Available" : "Unavailable")} | Truncated: {(dup.Truncated ? "Yes" : "No")}");
        }

        Heading("Cleanup Summary (Recycle Bin Only)");
        var cs = report.CleanupSummary;
        Line($"  Operations: {cs.OperationCount:N0} | Recycled: {cs.FilesSucceeded:N0} files ({FormatBytes(cs.BytesReclaimed)}) | Skipped: {cs.FilesSkipped:N0} | Failed: {cs.FilesFailed:N0}");
        Line($"  Operations with reliable before/after free space: {cs.ReliableBeforeAfterCount:N0}");

        Heading("Cleanup Operations (Before/After)");
        if (report.CleanupOperations.Count == 0) Line("No cleanup operations recorded.");
        foreach (var op in report.CleanupOperations)
        {
            Line($"  {FormatUtc(op.StartedAtUtc)} | {op.Status} | Recycled {FormatBytes(op.BytesReclaimed)} ({op.FilesSucceeded:N0} files)");
            Line($"    Free before: {FormatOptionalBytes(op.BytesBefore)} | Free after: {FormatOptionalBytes(op.BytesAfter)} | Observed change: {FormatSignedBytes(op.ObservedFreeSpaceChange)}");
            foreach (var error in op.ErrorSamples)
                Line($"    Error sample: {Truncate(error, 96)}");
        }

        Heading("Historical Summary");
        var h = report.HistoricalSummary;
        Line($"  Scans: {h.ScanCount:N0} | Cleanups: {h.CleanupCount:N0} | Oldest: {FormatUtc(h.OldestRecordUtc)} | Newest: {FormatUtc(h.NewestRecordUtc)}");
        foreach (var kv in h.ScansByType.OrderBy(k => k.Key))
            Line($"  Scan type {kv.Key}: {kv.Value:N0}");
        foreach (var kv in h.ScansByStatus.OrderBy(k => k.Key))
            Line($"  Scan status {kv.Key}: {kv.Value:N0}");
        foreach (var kv in h.CleanupsByStatus.OrderBy(k => k.Key))
            Line($"  Cleanup status {kv.Key}: {kv.Value:N0}");

        foreach (var note in report.Notes)
            Line(note);

        return BuildPdfDocument(lines, report.GeneratedAtUtc);
    }

    private static void WriteFindingSection(
        Action<string> section,
        Action<string[]> row,
        string title,
        ReportFindingSummaryDto? summary)
    {
        section(title);
        if (summary is null)
        {
            row(["No completed scan recorded"]);
            return;
        }
        row(["Scan ID", summary.ScanId]);
        row(["Scanned At", FormatUtc(summary.ScannedAtUtc)]);
        row(["Result Count", summary.ResultCount.ToString(CultureInfo.InvariantCulture)]);
        row(["Flagged Bytes", summary.TotalFlaggedBytes.ToString(CultureInfo.InvariantCulture), FormatBytes(summary.TotalFlaggedBytes)]);
        row(["Min Size Bytes", summary.MinSizeBytes?.ToString(CultureInfo.InvariantCulture) ?? "Unavailable"]);
        row(["Truncated", summary.Truncated ? "Yes" : "No"]);
        row(["Findings Metadata", summary.FindingsAvailable ? "Available" : "Unavailable"]);
        row(["Summary", summary.Summary ?? "Unavailable"]);
        foreach (var f in summary.TopFiles)
            row(["Top File", f.Path, $"{FormatBytes(f.SizeBytes)} ({f.Category})"]);
    }

    private static void WriteFindingLines(
        Action<string> line,
        ReportFindingSummaryDto? summary,
        string emptyMessage)
    {
        if (summary is null)
        {
            line(emptyMessage);
            return;
        }
        line($"  {FormatUtc(summary.ScannedAtUtc)} | Results: {summary.ResultCount:N0} | Flagged: {FormatBytes(summary.TotalFlaggedBytes)} | Findings: {(summary.FindingsAvailable ? "Available" : "Unavailable")} | Truncated: {(summary.Truncated ? "Yes" : "No")}");
        foreach (var f in summary.TopFiles)
            line($"    {Truncate(f.Name, 48)}: {FormatBytes(f.SizeBytes)} ({f.Category})");
    }

    private static byte[] BuildPdfDocument(List<(string Text, int Font)> lines, DateTime generatedAtUtc)
    {
        var pages = new List<List<(string Text, int Font)>>();
        for (var i = 0; i < lines.Count; i += LinesPerPage)
            pages.Add(lines.Skip(i).Take(LinesPerPage).ToList());
        if (pages.Count == 0) pages.Add([]);

        var objects = new List<string>();
        void AddObject(string body) => objects.Add(body);

        // 1 = Catalog, 2 = Pages, then page/content pairs.
        AddObject("<< /Type /Catalog /Pages 2 0 R >>");
        var kids = string.Join(" ", Enumerable.Range(0, pages.Count).Select(i => $"{3 + i * 2} 0 R"));
        AddObject($"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>");

        for (var i = 0; i < pages.Count; i++)
        {
            var pageId = 3 + i * 2;
            var contentId = pageId + 1;
            var stream = BuildPageStream(pages[i]);
            if (!stream.EndsWith('\n')) stream += "\n";
            AddObject(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth} {PageHeight}] " +
                $"/Resources << /Font << /F1 {3 + pages.Count * 2} 0 R /F2 {4 + pages.Count * 2} 0 R >> >> " +
                $"/Contents {contentId} 0 R >>");
            AddObject($"<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}endstream");
        }

        var fontRegularId = 3 + pages.Count * 2;
        var fontBoldId = fontRegularId + 1;
        var infoId = fontBoldId + 1;
        AddObject("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        AddObject("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
        var creation = generatedAtUtc.ToUniversalTime().ToString("yyyyMMddHHmmss'Z'", CultureInfo.InvariantCulture);
        AddObject($"<< /Title (Smart Disk Cleanup - Storage Report) /Producer (Smart Disk Cleanup) /CreationDate (D:{creation}) >>");

        var sb = new StringBuilder();
        sb.Append("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(sb.ToString()));
            sb.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        var xrefOffset = Encoding.ASCII.GetByteCount(sb.ToString());
        sb.Append($"xref\n0 {objects.Count + 1}\n");
        sb.Append("0000000000 65535 f \n");
        foreach (var offset in offsets)
            sb.Append($"{offset:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R /Info {infoId} 0 R >>\n");
        sb.Append($"startxref\n{xrefOffset}\n%%EOF\n");

        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private static string BuildPageStream(List<(string Text, int Font)> lines)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < lines.Count; i++)
        {
            var (text, font) = lines[i];
            if (string.IsNullOrWhiteSpace(text)) continue;
            var y = FirstLineY - i * LineHeight;
            var size = font == 2 ? 11 : 9;
            sb.Append($"BT /F{font} {size} Tf 1 0 0 1 {MarginX} {y.ToString(CultureInfo.InvariantCulture)} Tm ({EscapePdf(Truncate(text, 105))}) Tj ET\n");
        }
        return sb.ToString();
    }

    private static string EscapeCsv(string? value)
    {
        var text = value ?? string.Empty;
        if (text.IndexOfAny([',', '"', '\r', '\n']) >= 0)
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        return text;
    }

    private static string EscapePdf(string text)
    {
        var sb = new StringBuilder();
        foreach (var ch in text)
        {
            if (ch is '(' or ')' or '\\')
                sb.Append('\\').Append(ch);
            else if (ch >= 32 && ch <= 126)
                sb.Append(ch);
            else
                sb.Append('?');
        }
        return sb.ToString();
    }

    private static string FormatOptionalBytes(long? value) =>
        value is null ? "Unavailable" : FormatBytes(value.Value);

    private static string FormatPercent(double value) =>
        $"{value.ToString("F1", CultureInfo.InvariantCulture)}%";

    private static string Truncate(string text, int max) =>
        text.Length <= max ? text : text[..(max - 3)] + "...";
}
