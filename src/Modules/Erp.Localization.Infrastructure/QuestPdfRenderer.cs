using Erp.Application;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Erp.Infrastructure.Services;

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
