using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Erp.Application;
using Erp.Domain.Entities;

namespace Erp.Modules.Crm.Application;

public static class CrmPricingPolicy
{
    public static int ValidateQuantity(decimal? quantity)
    {
        if (!quantity.HasValue || quantity.Value != decimal.Truncate(quantity.Value) || quantity.Value < 1 || quantity.Value > int.MaxValue)
            throw new ErpException(422, ErrorCodes.LineQuantityInvalid, "LINE_QUANTITY_INVALID: quantity must be a whole number of at least 1.", new { field = "quantity" });
        return (int)quantity.Value;
    }

    public static decimal LineTotal(decimal unitPriceSnapshot, int quantity)
    {
        ValidateQuantity(quantity);
        if (unitPriceSnapshot < 0) throw new ErpException(422, ErrorCodes.ValidationFailed, "Unit price snapshot cannot be negative.");
        return decimal.Round(unitPriceSnapshot * quantity, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal QuotationTotal(IEnumerable<CrmQuotationLine> lines)
        => decimal.Round(lines.Sum(l => l.LineTotal), 2, MidpointRounding.AwayFromZero);
}

public static class CrmHash
{
    public static string Compute(IEnumerable<CrmQuotationLine> lines, decimal totalAmount, string currency, int versionNumber)
    {
        var ordered = lines
            .OrderBy(l => l.ProductId.ToString("D"), StringComparer.Ordinal)
            .ThenBy(l => l.PriceListId.ToString("D"), StringComparer.Ordinal)
            .ThenBy(l => l.UnitPriceSnapshot)
            .ThenBy(l => l.Quantity)
            .Select(l => string.Join(":", l.ProductId.ToString("D"), l.ProductCodeSnapshot, l.ProductNameSnapshot, l.PriceListId.ToString("D"), l.PriceListVersion.ToString(CultureInfo.InvariantCulture), l.Quantity.ToString(CultureInfo.InvariantCulture), l.UnitPriceSnapshot.ToString("F2", CultureInfo.InvariantCulture), l.LineTotal.ToString("F2", CultureInfo.InvariantCulture)));
        var canonical = string.Join("|", "v=" + versionNumber.ToString(CultureInfo.InvariantCulture), "cur=" + currency, "total=" + totalAmount.ToString("F2", CultureInfo.InvariantCulture), string.Join(";", ordered));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }
}

public static class CrmApprovalPolicy
{
    public const decimal DefaultThreshold = 100000m;

    public static bool RequiresApproval(decimal totalAmount, decimal threshold) => totalAmount > threshold;

    public static void EnsureSendAllowed(decimal totalAmount, decimal threshold, string approvalStatus, bool lastApprovalInvalidated, string? approvalHash, string? currentHash)
    {
        if (lastApprovalInvalidated)
            throw new ErpException(409, ErrorCodes.ApprovalStale, "APPROVAL_STALE: quotation content changed after approval or submission.");
        if (approvalStatus == CrmConstants.ApprovalStatuses.Pending)
            throw new ErpException(409, ErrorCodes.ApprovalPending, "APPROVAL_PENDING: approval is still pending.");
        if (approvalStatus == CrmConstants.ApprovalStatuses.Rejected)
            throw new ErpException(409, ErrorCodes.ApprovalRejected, "APPROVAL_REJECTED: approval was rejected.");
        var requires = RequiresApproval(totalAmount, threshold);
        if ((requires || approvalStatus == CrmConstants.ApprovalStatuses.Approved) && approvalStatus != CrmConstants.ApprovalStatuses.Approved)
            throw new ErpException(409, ErrorCodes.ApprovalRequired, "APPROVAL_REQUIRED: Director approval is required before sending.");
        if (approvalStatus == CrmConstants.ApprovalStatuses.Approved && !string.Equals(approvalHash, currentHash, StringComparison.Ordinal))
            throw new ErpException(409, ErrorCodes.ApprovalStale, "APPROVAL_STALE: approved content hash no longer matches the quotation.");
    }
}

public static class CrmValidityPolicy
{
    public const int DefaultValidityDays = 15;
    public static DateTime ComputeValidUntil(DateTime sentAtUtc, int validityDays)
    {
        if (validityDays < 1) validityDays = DefaultValidityDays;
        return DateTime.SpecifyKind(sentAtUtc, DateTimeKind.Utc).AddHours(24 * validityDays);
    }
    public static bool IsExpired(DateTime nowUtc, DateTime validUntilUtc) => nowUtc >= validUntilUtc;
}

public static class CrmLostReasonPolicy
{
    public static (string Code, string? Text) Validate(string? reasonCode, string? reasonText)
    {
        var code = (reasonCode ?? string.Empty).Trim();
        if (code.Length == 0 || !CrmConstants.LostReasons.Contains(code, StringComparer.Ordinal))
            throw new ErpException(422, ErrorCodes.LostReasonRequired, "LOST_REASON_REQUIRED: a valid Lost reason is required.", new { field = "reasonCode" });
        var text = string.IsNullOrWhiteSpace(reasonText) ? null : reasonText.Trim();
        if (code == "Other" && string.IsNullOrWhiteSpace(text))
            throw new ErpException(422, ErrorCodes.LostReasonRequired, "LOST_REASON_REQUIRED: Other reason requires explanation text.", new { field = "reasonText" });
        return (code, text);
    }
}

public static class CrmDashboardPolicy
{
    private static TimeZoneInfo Dhaka()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka"); }
        catch { return TimeZoneInfo.CreateCustomTimeZone("Asia/Dhaka", TimeSpan.FromHours(6), "Bangladesh Standard Time", "Bangladesh Standard Time"); }
    }

    public static (DateTime StartUtc, DateTime EndUtcExclusive) MonthBoundsUtc(int year, int month)
    {
        if (month < 1 || month > 12) throw new ErpException(422, ErrorCodes.ValidationFailed, "month must be 01-12.");
        var offset = Dhaka().BaseUtcOffset;
        var startLocal = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var endLocal = startLocal.AddMonths(1);
        return (DateTime.SpecifyKind(startLocal - offset, DateTimeKind.Utc), DateTime.SpecifyKind(endLocal - offset, DateTimeKind.Utc));
    }

    public static (int Year, int Month) ParseMonth(string? month, DateTime nowUtc)
    {
        if (!string.IsNullOrWhiteSpace(month))
        {
            var parts = month.Trim().Split('-');
            if (parts.Length == 2 && int.TryParse(parts[0], out var y) && int.TryParse(parts[1], out var m) && m >= 1 && m <= 12)
                return (y, m);
            throw new ErpException(422, ErrorCodes.ValidationFailed, "month must use YYYY-MM format.");
        }
        var dhakaNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc), Dhaka());
        return (dhakaNow.Year, dhakaNow.Month);
    }

    public static bool IsInMonth(DateTime? utc, DateTime startUtc, DateTime endExclusiveUtc)
        => utc.HasValue && utc.Value >= startUtc && utc.Value < endExclusiveUtc;

    public static bool IsInDhakaMonth(DateTime? utc, int year, int month)
    {
        if (!utc.HasValue) return false;
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc), Dhaka());
        return local.Year == year && local.Month == month;
    }
}

public static class CrmCurrencyFormatter
{
    private static readonly string[] BanglaDigits = ["\u09E6", "\u09E7", "\u09E8", "\u09E9", "\u09EA", "\u09EB", "\u09EC", "\u09ED", "\u09EE", "\u09EF"];

    public static string FormatLakh(decimal value, string currency = "BDT", string locale = "en", bool banglaNumerals = false)
    {
        var negative = value < 0;
        value = Math.Abs(value);
        var whole = decimal.Truncate(value);
        var hasFraction = value != whole;
        var groups = whole.ToString("0", CultureInfo.InvariantCulture);
        string grouped;
        if (groups.Length <= 3) grouped = groups;
        else
        {
            var last3 = groups[^3..];
            var rest = groups[..^3];
            var parts = new List<string>();
            while (rest.Length > 2) { parts.Insert(0, rest[^2..]); rest = rest[..^2]; }
            if (rest.Length > 0) parts.Insert(0, rest);
            grouped = string.Join(",", parts) + "," + last3;
        }
        if (hasFraction)
        {
            var frac = (value - whole).ToString("0.00", CultureInfo.InvariantCulture)[1..];
            grouped += frac;
        }
        if (banglaNumerals && locale == "bn-BD")
        {
            var sb = new StringBuilder(grouped.Length);
            foreach (var c in grouped) sb.Append(c is >= '0' and <= '9' ? BanglaDigits[c - '0'] : c);
            grouped = sb.ToString();
        }
        var prefix = locale == "bn-BD" ? "\u09F3" : (currency == "BDT" ? "BDT " : currency + " ");
        return (negative ? "-" : "") + prefix + grouped;
    }
}

public static class CrmStatePolicy
{
    public static void EnsureDraft(CrmQuotation quotation)
    {
        if (quotation.Status != CrmConstants.QuotationStatuses.Draft)
            throw new ErpException(409, ErrorCodes.QuotationNotEditable, "QUOTATION_NOT_EDITABLE: only Draft quotations can be edited.");
    }

    public static void EnsureSent(CrmQuotation quotation)
    {
        if (quotation.Status != CrmConstants.QuotationStatuses.Sent)
            throw new ErpException(409, ErrorCodes.QuotationNotAcceptable, "QUOTATION_NOT_ACCEPTABLE: quotation is not in Sent status.");
    }
}
