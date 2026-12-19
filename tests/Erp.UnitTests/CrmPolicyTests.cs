using Erp.Application;
using Erp.Domain.Entities;
using Erp.Modules.Crm.Application;
using Xunit;

namespace Erp.UnitTests;

public class CrmPolicyTests
{
    private static CrmQuotationLine Line(Guid productId, string code, int qty, decimal price, Guid? priceListId = null, int version = 1)
        => new()
        {
            ProductId = productId,
            ProductCodeSnapshot = code,
            ProductNameSnapshot = code,
            PriceListId = priceListId ?? Guid.NewGuid(),
            PriceListVersion = version,
            Quantity = qty,
            UnitPriceSnapshot = price,
            LineTotal = CrmPricingPolicy.LineTotal(price, qty)
        };

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("-2")]
    [InlineData("1.5")]
    public void Pricing_WhenQuantityInvalid_ThrowsLineQuantityInvalid(string? raw)
    {
        decimal? value = raw is null ? null : decimal.Parse(raw, System.Globalization.CultureInfo.InvariantCulture);
        var ex = Assert.Throws<ErpException>(() => CrmPricingPolicy.ValidateQuantity(value));
        Assert.Equal(422, ex.StatusCode);
        Assert.Equal(ErrorCodes.LineQuantityInvalid, ex.Code);
    }

    [Fact]
    public void Pricing_WhenCalculatingLineAndQuotationTotals_RoundsToTwoDecimals()
    {
        var sofa = Line(Guid.NewGuid(), "SOFA-3S", 1, 60000m);
        var cushions = Line(Guid.NewGuid(), "CUSHION", 2, 1500m);
        Assert.Equal(60000m, sofa.LineTotal);
        Assert.Equal(3000m, cushions.LineTotal);
        Assert.Equal(63000m, CrmPricingPolicy.QuotationTotal(new[] { sofa, cushions }));
        Assert.Equal(1234.57m, CrmPricingPolicy.LineTotal(1234.565m, 1));
    }

    [Fact]
    public void Hash_WhenLinesReordered_IsDeterministicAndChangesOnContent()
    {
        var p1 = Guid.NewGuid(); var p2 = Guid.NewGuid();
        var a = new[] { Line(p1, "A", 1, 100m), Line(p2, "B", 2, 50m) };
        var b = new[] { a[1], a[0] };
        var hashA = CrmHash.Compute(a, 200m, "BDT", 1);
        var hashB = CrmHash.Compute(b, 200m, "BDT", 1);
        Assert.Equal(hashA, hashB);
        var changedQty = new[] { Line(p1, "A", 2, 100m), a[1] };
        Assert.NotEqual(hashA, CrmHash.Compute(changedQty, 300m, "BDT", 1));
        Assert.NotEqual(hashA, CrmHash.Compute(a, 200m, "BDT", 2));
    }

    [Fact]
    public void Approval_WhenThresholdBoundary_RequiresStrictlyAboveAndChecksStateAndHash()
    {
        Assert.False(CrmApprovalPolicy.RequiresApproval(100000m, 100000m));
        Assert.True(CrmApprovalPolicy.RequiresApproval(100001m, 100000m));
        CrmApprovalPolicy.EnsureSendAllowed(100000m, 100000m, CrmConstants.ApprovalStatuses.NotRequired, false, null, "H1");
        var pending = Assert.Throws<ErpException>(() => CrmApprovalPolicy.EnsureSendAllowed(120000m, 100000m, CrmConstants.ApprovalStatuses.Pending, false, null, "H1"));
        Assert.Equal(ErrorCodes.ApprovalPending, pending.Code);
        var required = Assert.Throws<ErpException>(() => CrmApprovalPolicy.EnsureSendAllowed(100001m, 100000m, CrmConstants.ApprovalStatuses.NotRequired, false, null, "H1"));
        Assert.Equal(ErrorCodes.ApprovalRequired, required.Code);
        var rejected = Assert.Throws<ErpException>(() => CrmApprovalPolicy.EnsureSendAllowed(120000m, 100000m, CrmConstants.ApprovalStatuses.Rejected, false, null, "H1"));
        Assert.Equal(ErrorCodes.ApprovalRejected, rejected.Code);
        var staleInvalidated = Assert.Throws<ErpException>(() => CrmApprovalPolicy.EnsureSendAllowed(50000m, 100000m, CrmConstants.ApprovalStatuses.NotRequired, true, null, "H2"));
        Assert.Equal(ErrorCodes.ApprovalStale, staleInvalidated.Code);
        var staleHash = Assert.Throws<ErpException>(() => CrmApprovalPolicy.EnsureSendAllowed(120000m, 100000m, CrmConstants.ApprovalStatuses.Approved, false, "H1", "H2"));
        Assert.Equal(ErrorCodes.ApprovalStale, staleHash.Code);
        CrmApprovalPolicy.EnsureSendAllowed(120000m, 100000m, CrmConstants.ApprovalStatuses.Approved, false, "H2", "H2");
    }

    [Fact]
    public void Validity_WhenBoundaryChecked_ExpiresAtExactly15Times24Hours()
    {
        var sent = new DateTime(2026, 12, 1, 4, 0, 0, DateTimeKind.Utc);
        var validUntil = CrmValidityPolicy.ComputeValidUntil(sent, 15);
        Assert.Equal(new DateTime(2026, 12, 16, 4, 0, 0, DateTimeKind.Utc), validUntil);
        Assert.False(CrmValidityPolicy.IsExpired(validUntil.AddSeconds(-1), validUntil));
        Assert.True(CrmValidityPolicy.IsExpired(validUntil, validUntil));
        Assert.True(CrmValidityPolicy.IsExpired(validUntil.AddSeconds(1), validUntil));
    }

    [Fact]
    public void LostReason_WhenBlankInvalidOrOtherWithoutText_ThrowsLostReasonRequired()
    {
        Assert.Equal(ErrorCodes.LostReasonRequired, Assert.Throws<ErpException>(() => CrmLostReasonPolicy.Validate(null, null)).Code);
        Assert.Throws<ErpException>(() => CrmLostReasonPolicy.Validate("Unknown", null));
        Assert.Throws<ErpException>(() => CrmLostReasonPolicy.Validate("Other", "  "));
        var (code, text) = CrmLostReasonPolicy.Validate("Other", " Customer bought locally ");
        Assert.Equal("Other", code);
        Assert.Equal("Customer bought locally", text);
    }

    [Fact]
    public void Dashboard_WhenMonthBoundaryAtDhakaMidnight_ClassifiesInDhakaMonth()
    {
        var (start, end) = CrmDashboardPolicy.MonthBoundsUtc(2026, 12);
        Assert.Equal(new DateTime(2026, 11, 30, 18, 0, 0, DateTimeKind.Utc), start);
        Assert.Equal(new DateTime(2026, 12, 31, 18, 0, 0, DateTimeKind.Utc), end);
        Assert.True(CrmDashboardPolicy.IsInMonth(new DateTime(2026, 11, 30, 23, 30, 0, DateTimeKind.Utc), start, end));
        Assert.False(CrmDashboardPolicy.IsInMonth(new DateTime(2026, 11, 30, 17, 59, 59, DateTimeKind.Utc), start, end));
        Assert.True(CrmDashboardPolicy.IsInDhakaMonth(new DateTime(2026, 11, 30, 23, 30, 0, DateTimeKind.Utc), 2026, 12));
        Assert.Equal((2026, 12), CrmDashboardPolicy.ParseMonth("2026-12", DateTime.UtcNow));
        Assert.Throws<ErpException>(() => CrmDashboardPolicy.ParseMonth("2026-13", DateTime.UtcNow));
    }

    [Fact]
    public void CurrencyFormatter_WhenLakhGrouping_UsesIndianGroupingAndLocaleNumerals()
    {
        Assert.Equal("BDT 4,20,000", CrmCurrencyFormatter.FormatLakh(420000m, "BDT", "en"));
        Assert.Equal("BDT 1,00,000.50", CrmCurrencyFormatter.FormatLakh(100000.5m, "BDT", "en"));
        Assert.Equal("BDT 1,20,000", CrmCurrencyFormatter.FormatLakh(120000m, "BDT", "en"));
        var bn = CrmCurrencyFormatter.FormatLakh(120000m, "BDT", "bn-BD", banglaNumerals: true);
        Assert.Contains("\u09F3", bn);
        Assert.Contains("\u09E7", bn);
        Assert.Contains("\u09E6", bn);
        Assert.Contains("1,20,000", CrmCurrencyFormatter.FormatLakh(120000m, "BDT", "bn-BD"));
    }

    [Fact]
    public void StatePolicy_WhenNonDraftOrNonSent_ReturnsStableCodes()
    {
        var quote = new CrmQuotation { Status = "Sent" };
        var edit = Assert.Throws<ErpException>(() => CrmStatePolicy.EnsureDraft(quote));
        Assert.Equal(ErrorCodes.QuotationNotEditable, edit.Code);
        quote.Status = "Draft";
        var accept = Assert.Throws<ErpException>(() => CrmStatePolicy.EnsureSent(quote));
        Assert.Equal(ErrorCodes.QuotationNotAcceptable, accept.Code);
    }
}
