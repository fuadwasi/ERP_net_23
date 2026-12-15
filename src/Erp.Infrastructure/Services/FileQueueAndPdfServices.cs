using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Erp.Application;
using Erp.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Erp.Infrastructure.Services;

public sealed class LocalDocumentStorage : IDocumentStorage
{
    private readonly string _root;
    public LocalDocumentStorage(IConfiguration configuration)
    {
        _root = configuration["Storage:LocalPath"] ?? Path.Combine(Path.GetTempPath(), "erpnet-documents");
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Guid tenantId, string category, string fileName, byte[] content, CancellationToken ct = default)
    {
        var safeCategory = Regex.Replace(string.IsNullOrWhiteSpace(category) ? "General" : category, "[^A-Za-z0-9_-]", "_");
        var safeName = Path.GetFileName(fileName);
        var relative = Path.Combine(tenantId.ToString("D"), safeCategory, $"{Guid.NewGuid():N}_{safeName}");
        var full = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await File.WriteAllBytesAsync(full, content, ct);
        return relative.Replace('\\', '/');
    }

    public async Task<byte[]> ReadAsync(string storageKey, CancellationToken ct = default)
    {
        if (storageKey.Contains("..", StringComparison.Ordinal)) throw new ErpException(400, ErrorCodes.ValidationFailed, "Invalid storage key.");
        var full = Path.Combine(_root, storageKey.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(full)) throw new ErpException(404, ErrorCodes.NotFound, "Stored file not found.");
        return await File.ReadAllBytesAsync(full, ct);
    }

    public Task<bool> DeleteAsync(string storageKey, CancellationToken ct = default)
    {
        if (storageKey.Contains("..", StringComparison.Ordinal)) return Task.FromResult(false);
        var full = Path.Combine(_root, storageKey.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(full)) { File.Delete(full); return Task.FromResult(true); }
        return Task.FromResult(false);
    }
}

public sealed class ImportExportCodec : IImportExportCodec
{
    public Task<List<Dictionary<string, string>>> ReadAsync(string fileName, byte[] content, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(fileName ?? "").ToLowerInvariant();
        if (ext == ".xlsx") return Task.FromResult(ReadXlsx(content));
        var text = Encoding.UTF8.GetString(content);
        if (text.Length > 0 && text[0] == '\uFEFF') text = text[1..];
        var lines = ParseCsv(text);
        return Task.FromResult(ToRows(lines));
    }

    public byte[] WriteCsv(IEnumerable<IReadOnlyList<string>> rows)
    {
        var sb = new StringBuilder();
        foreach (var row in rows) sb.AppendLine(string.Join(",", row.Select(EscapeCsv)));
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(sb.ToString());
    }

    private static string EscapeCsv(string? value)
    {
        value ??= "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r')) return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }

    private static List<List<string>> ParseCsv(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>(); var field = new StringBuilder(); var inQuotes = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuotes = false;
                }
                else field.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { row.Add(field.ToString()); field.Clear(); }
            else if (c == '\r') { }
            else if (c == '\n') { row.Add(field.ToString()); field.Clear(); if (row.Any(r => !string.IsNullOrWhiteSpace(r))) rows.Add(row); row = new List<string>(); }
            else field.Append(c);
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); if (row.Any(r => !string.IsNullOrWhiteSpace(r))) rows.Add(row); }
        return rows;
    }

    private static List<Dictionary<string, string>> ToRows(List<List<string>> lines)
    {
        var rows = new List<Dictionary<string, string>>();
        if (lines.Count == 0) return rows;
        var headers = lines[0].Select(h => h.Trim()).ToList();
        foreach (var line in lines.Skip(1))
        {
            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < headers.Count; i++) row[headers[i]] = i < line.Count ? line[i].Trim() : string.Empty;
            rows.Add(row);
        }
        return rows;
    }

    public byte[] WriteXlsx(IEnumerable<IReadOnlyList<string>> rows, string sheetName = "Sheet1")
    {
        var rowList = rows.ToList();
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            WriteEntry(zip, "[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
            WriteEntry(zip, "_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            WriteEntry(zip, "xl/workbook.xml", $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"{XmlEscape(sheetName)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            WriteEntry(zip, "xl/_rels/workbook.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
            for (var r = 0; r < rowList.Count; r++)
            {
                sb.Append($"<row r=\"{r + 1}\">");
                for (var c = 0; c < rowList[r].Count; c++)
                {
                    var cellRef = ColumnName(c) + (r + 1);
                    sb.Append($"<c r=\"{cellRef}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{XmlEscape(rowList[r][c] ?? "")}</t></is></c>");
                }
                sb.Append("</row>");
            }
            sb.Append("</sheetData></worksheet>");
            WriteEntry(zip, "xl/worksheets/sheet1.xml", sb.ToString());
        }
        return ms.ToArray();
    }

    private static void WriteEntry(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name);
        using var stream = entry.Open();
        var bytes = new UTF8Encoding(false).GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static string ColumnName(int index)
    {
        var name = string.Empty; index++;
        while (index > 0) { var rem = (index - 1) % 26; name = (char)('A' + rem) + name; index = (index - rem) / 26; }
        return name;
    }

    private static string XmlEscape(string value) => System.Security.SecurityElement.Escape(value) ?? string.Empty;

    private static List<Dictionary<string, string>> ReadXlsx(byte[] content)
    {
        using var ms = new MemoryStream(content);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        var shared = new List<string>();
        var sharedEntry = zip.GetEntry("xl/sharedStrings.xml");
        if (sharedEntry is not null)
        {
            using var s = sharedEntry.Open(); var doc = XDocument.Load(s);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            shared = doc.Descendants(ns + "si").Select(si => string.Concat(si.Descendants(ns + "t").Select(t => t.Value))).ToList();
        }
        var sheetEntry = zip.GetEntry("xl/worksheets/sheet1.xml") ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "XLSX worksheet not found.");
        using var sheetStream = sheetEntry.Open(); var sheet = XDocument.Load(sheetStream);
        XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var lines = new List<List<string>>();
        foreach (var rowEl in sheet.Descendants(main + "row"))
        {
            var dict = new SortedDictionary<int, string>();
            foreach (var c in rowEl.Descendants(main + "c"))
            {
                var reference = c.Attribute("r")?.Value ?? "";
                var colIndex = ColumnIndex(Regex.Match(reference, "[A-Z]+").Value);
                var type = c.Attribute("t")?.Value;
                string value;
                if (type == "inlineStr") value = string.Concat(c.Descendants(main + "t").Select(t => t.Value));
                else if (type == "s") value = int.TryParse(c.Element(main + "v")?.Value, out var idx) && idx < shared.Count ? shared[idx] : "";
                else value = c.Element(main + "v")?.Value ?? "";
                dict[colIndex] = value;
            }
            if (dict.Count == 0) continue;
            var max = dict.Keys.Max();
            var line = new List<string>(); for (var i = 0; i <= max; i++) line.Add(dict.TryGetValue(i, out var v) ? v : string.Empty);
            if (line.Any(x => !string.IsNullOrWhiteSpace(x))) lines.Add(line);
        }
        return ToRows(lines);
    }

    private static int ColumnIndex(string letters)
    {
        var index = 0;
        foreach (var ch in letters) index = index * 26 + (ch - 'A' + 1);
        return index - 1;
    }
}

public sealed class InMemoryBackgroundTaskQueue : IBackgroundTaskQueue
{
    private readonly System.Threading.Channels.Channel<Guid> _channel = System.Threading.Channels.Channel.CreateUnbounded<Guid>();
    public ValueTask EnqueueImportAsync(Guid batchId) => _channel.Writer.WriteAsync(batchId);
    public ValueTask<Guid> DequeueImportAsync(CancellationToken ct) => _channel.Reader.ReadAsync(ct);
}

public sealed class ImportBackgroundService : BackgroundService
{
    private readonly IBackgroundTaskQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    public ImportBackgroundService(IBackgroundTaskQueue queue, IServiceScopeFactory scopeFactory, IConfiguration configuration)
    { _queue = queue; _scopeFactory = scopeFactory; _configuration = configuration; }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue("Bulk:BackgroundWorkerEnabled", true)) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var id = await _queue.DequeueImportAsync(stoppingToken);
                using var itemScope = _scopeFactory.CreateScope();
                var context = itemScope.ServiceProvider.GetRequiredService<ITenantContext>();
                context.IsGlobalAccess = true;
                var framework = itemScope.ServiceProvider.GetRequiredService<IBulkImportFramework>();
                await framework.ProcessBatchAsync(id, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch { /* recorded via batch/audit in processor where possible */ }
        }
    }
}

public sealed class QuestPdfRenderer : IPdfRenderer
{
    private static readonly object Sync = new();
    private static bool _initialized;

    public QuestPdfRenderer()
    {
        lock (Sync)
        {
            if (_initialized) return;
            QuestPDF.Settings.License = LicenseType.Community;
            var asm = typeof(QuestPdfRenderer).Assembly;
            var resourceName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("NotoSansBengali-Regular.ttf", StringComparison.OrdinalIgnoreCase));
            if (resourceName is not null)
            {
                using var stream = asm.GetManifestResourceStream(resourceName)!;
                FontManager.RegisterFontFromStream(stream);
            }
            _initialized = true;
        }
    }

    public byte[] RenderTextPdf(string title, string body, string locale)
    {
        var fontFamily = "Noto Sans Bengali";
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontFamily(fontFamily).FontSize(11));
                page.Content().Column(col =>
                {
                    col.Item().Text(title).Bold().FontSize(16);
                    col.Item().PaddingTop(10).Text(body);
                });
            });
        }).GeneratePdf();
    }
}
