namespace Erp.Application;

public sealed class ErpException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }
    public object? Details { get; }
    public bool PreserveMessage { get; }

    public ErpException(int statusCode, string code, string message, object? details = null, bool preserveMessage = false) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
        Details = details;
        PreserveMessage = preserveMessage;
    }
}

public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Unauthenticated = "UNAUTHENTICATED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string TenantMismatch = "TENANT_MISMATCH";
    public const string TenantContextRequired = "TENANT_CONTEXT_REQUIRED";
    public const string TenantCodeConflict = "TENANT_CODE_CONFLICT";
    public const string DomainAlreadyAssigned = "DOMAIN_ALREADY_ASSIGNED";
    public const string InvalidTenantTransition = "INVALID_TENANT_TRANSITION";
    public const string AccountLocked = "ACCOUNT_LOCKED";
    public const string MfaRequired = "MFA_REQUIRED";
    public const string InvitationAlreadyUsed = "INVITATION_ALREADY_USED";
    public const string InvitationExpired = "INVITATION_EXPIRED";
    public const string LegalReviewRequired = "LEGAL_REVIEW_REQUIRED";
    public const string LegalMinimumViolation = "LEGAL_MINIMUM_VIOLATION";
    public const string LegalRuleUnavailable = "LEGAL_RULE_UNAVAILABLE";
    public const string LegalRuleNotFound = "LEGAL_RULE_NOT_FOUND";
    public const string LegalRuleAmbiguous = "LEGAL_RULE_AMBIGUOUS";
    public const string TemplatePlaceholderInvalid = "TEMPLATE_PLACEHOLDER_INVALID";
    public const string PermissionDenied = "PERMISSION_DENIED";
    public const string SelfApprovalNotAllowed = "SELF_APPROVAL_NOT_ALLOWED";
    public const string DelegationExpired = "DELEGATION_EXPIRED";
    public const string IdempotencyConflict = "IDEMPOTENCY_CONFLICT";
    public const string RateLimitExceeded = "RATE_LIMIT_EXCEEDED";
    public const string FileTypeNotAllowed = "FILE_TYPE_NOT_ALLOWED";
    public const string EntitlementRequired = "ENTITLEMENT_REQUIRED";
    public const string OrgCodeConflict = "ORG_CODE_CONFLICT";
    public const string OrgUnitInUse = "ORG_UNIT_IN_USE";
    public const string AssignmentOverlap = "ASSIGNMENT_OVERLAP";
    public const string InvalidEffectiveRange = "INVALID_EFFECTIVE_RANGE";
    public const string ConfigMinimumViolation = "CONFIG_MINIMUM_VIOLATION";
    public const string SecretAccessDenied = "SECRET_ACCESS_DENIED";
    public const string SupportGrantExpired = "SUPPORT_GRANT_EXPIRED_OR_REVOKED";
    public const string PlatformAccessRequired = "PLATFORM_ACCESS_REQUIRED";
    public const string PlanUserLimitExceeded = "PLAN_USER_LIMIT_EXCEEDED";
    public const string ApprovalLimitExceeded = "APPROVAL_LIMIT_EXCEEDED";
    public const string RateLimit = "RATE_LIMIT_EXCEEDED";
    public const string ResourceNotFound = "RESOURCE_NOT_FOUND";
    public const string LineQuantityInvalid = "LINE_QUANTITY_INVALID";
    public const string QuotationNotEditable = "QUOTATION_NOT_EDITABLE";
    public const string QuotationNoLines = "QUOTATION_NO_LINES";
    public const string ApprovalRequired = "APPROVAL_REQUIRED";
    public const string ApprovalPending = "APPROVAL_PENDING";
    public const string ApprovalRejected = "APPROVAL_REJECTED";
    public const string ApprovalStale = "APPROVAL_STALE";
    public const string ApproverIsCreator = "APPROVER_IS_CREATOR";
    public const string PriceListItemUnavailable = "PRICE_LIST_ITEM_UNAVAILABLE";
    public const string QuotationExpired = "QUOTATION_EXPIRED";
    public const string QuotationNotAcceptable = "QUOTATION_NOT_ACCEPTABLE";
    public const string DealAlreadyClosed = "DEAL_ALREADY_CLOSED";
    public const string EvidenceRequired = "EVIDENCE_REQUIRED";
    public const string LostReasonRequired = "LOST_REASON_REQUIRED";
    public const string DealWonByAcceptanceOnly = "DEAL_WON_BY_ACCEPTANCE_ONLY";
    public const string IdempotencyKeyReused = "IDEMPOTENCY_KEY_REUSED";
    public const string OwnerInactive = "OWNER_INACTIVE";
    public const string ReopenNotAllowed = "REOPEN_NOT_ALLOWED";
    public const string OwnerRequired = "OWNER_REQUIRED";
}
