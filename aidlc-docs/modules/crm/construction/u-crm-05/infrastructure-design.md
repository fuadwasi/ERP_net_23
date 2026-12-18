# U-CRM-05 Infrastructure Design

**Title:** Director dashboard, snapshot PDF and queued notifications
**Date:** 2026-12-19

- `CrmService.Dashboard.cs`, `CrmService.Pdf.cs`, `CrmPdfRenderer` QuestPDF with embedded NotoSansBengali-Regular.ttf; `CrmQuotationPdf` record + `IDocumentStorage`.
- Notification helpers use `INotificationMessageRepository` and `ICommunicationService.EnqueueLocalizedAsync(deferSave:true)`.

BMAD agent: Amelia
