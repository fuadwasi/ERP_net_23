using Erp.Modules.Crm.Application;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Erp.Modules.Crm.Infrastructure.Pdf;

public sealed class CrmPdfRenderer : ICrmPdfRenderer
{
    private static readonly object Sync = new();
    private static bool _initialized;

    private static void Initialize()
    {
        lock (Sync)
        {
            if (_initialized) return;
            QuestPDF.Settings.License = LicenseType.Community;
            var asm = typeof(CrmPdfRenderer).Assembly;
            var resourceName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("NotoSansBengali-Regular.ttf", StringComparison.OrdinalIgnoreCase));
            if (resourceName is not null)
            {
                using var stream = asm.GetManifestResourceStream(resourceName)!;
                FontManager.RegisterFontFromStream(stream);
            }
            _initialized = true;
        }
    }

    public byte[] RenderQuotationPdf(CrmPdfModel model)
    {
        Initialize();
        var bn = model.Locale == "bn-BD";
        string T(string en, string bnText) => bn ? bnText : en;
        var font = "Noto Sans Bengali";
        string StatusLabel(string status) => status switch
        {
            "Draft" => T("Draft", "খসড়া"),
            "Sent" => T("Sent", "প্রেরিত"),
            "Accepted" => T("Accepted", "গৃহীত"),
            "Rejected" => T("Rejected", "প্রত্যাখ্যাত"),
            "Withdrawn" => T("Withdrawn", "প্রত্যাহৃত"),
            "Expired" => T("Expired", "মেয়াদোত্তীর্ণ"),
            "Cancelled" => T("Cancelled", "বাতিল"),
            _ => status
        };
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontFamily(font).FontSize(10));
                page.Content().Column(col =>
                {
                    col.Item().Text(model.CompanyName).Bold().FontSize(16);
                    col.Item().PaddingTop(4).Text(model.IsDraft ? T("QUOTATION (DRAFT)", "কোটেশন (খসড়া)") : T("QUOTATION", "কোটেশন")).Bold().FontSize(14);
                    col.Item().PaddingTop(8).Text($"{T("Deal", "ডিল")}: {model.DealNumber}   {T("Version", "সংস্করণ")}: {model.VersionNumber}   {T("Status", "অবস্থা")}: {StatusLabel(model.Status)}");
                    col.Item().Text($"{T("Customer", "গ্রাহক")}: {model.CustomerName}{(string.IsNullOrWhiteSpace(model.CustomerContact) ? "" : " (" + model.CustomerContact + ")")}");
                    col.Item().Text($"{T("Salesperson", "বিক্রয়কর্মী")}: {model.OwnerName}");
                    col.Item().Text($"{T("Issued (Asia/Dhaka)", "প্রদানের তারিখ (এশিয়া/ঢাকা)")}: {model.IssuedDateDisplay}");
                    if (!string.IsNullOrWhiteSpace(model.ValidUntilDisplay))
                        col.Item().Text($"{T("Valid until (Asia/Dhaka)", "মেয়াদ শেষ (এশিয়া/ঢাকা)")}: {model.ValidUntilDisplay}");
                    col.Item().PaddingTop(10).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.ConstantColumn(60);
                            columns.ConstantColumn(50);
                            columns.ConstantColumn(95);
                            columns.ConstantColumn(95);
                        });
                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(T("Product", "পণ্য")).Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(T("Unit price", "একক মূল্য")).Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(T("Qty", "পরিমাণ")).Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(T("Line total", "লাইন মোট")).Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(T("Code", "কোড")).Bold();
                        });
                        foreach (var line in model.Lines)
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(line.ProductName);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(CrmCurrencyFormatter.FormatLakh(line.UnitPrice, model.Currency, model.Locale));
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(line.Quantity.ToString());
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(CrmCurrencyFormatter.FormatLakh(line.LineTotal, model.Currency, model.Locale));
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(line.ProductCode);
                        }
                    });
                    col.Item().PaddingTop(10).AlignRight().Text($"{T("Total", "মোট")}: {CrmCurrencyFormatter.FormatLakh(model.TotalAmount, model.Currency, model.Locale)}").Bold().FontSize(12);
                    if (!string.IsNullOrWhiteSpace(model.TermsText))
                        col.Item().PaddingTop(10).Text($"{T("Terms", "শর্তাবলী")}: {model.TermsText}");
                    col.Item().PaddingTop(8).Text($"{T("Content hash", "কনটেন্ট হ্যাশ")}: {model.ContentHash}").FontSize(7).FontColor(Colors.Grey.Darken1);
                });
                if (model.IsDraft)
                {
                    page.Foreground().AlignCenter().AlignMiddle().Text("DRAFT").FontFamily(font).FontSize(110).Bold().FontColor(Colors.Grey.Lighten2);
                }
            });
        }).GeneratePdf();
    }
}
