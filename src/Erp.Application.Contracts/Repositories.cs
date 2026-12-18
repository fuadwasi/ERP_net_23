using Erp.Domain.Entities;

namespace Erp.Application;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default);
}

public interface ITenantRepository
{
    Task<Tenant?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Tenant?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<Tenant?> GetByDomainAsync(string domain, CancellationToken ct = default);
    Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken ct = default);
    Task<PagedResult<Tenant>> ListPagedAsync(int page, int pageSize, string? search = null, string? status = null, CancellationToken ct = default);
    Task AddAsync(Tenant tenant, CancellationToken ct = default);
    Task UpdateAsync(Tenant tenant, CancellationToken ct = default);
}

public interface IPlanRepository
{
    Task<Plan?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Plan?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<Plan>> ListAsync(CancellationToken ct = default);
    Task AddAsync(Plan plan, CancellationToken ct = default);
    Task UpdateAsync(Plan plan, CancellationToken ct = default);
}

public interface ITenantDomainRepository
{
    Task<TenantDomain?> GetByDomainAsync(string domain, CancellationToken ct = default);
    Task<IReadOnlyList<TenantDomain>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<TenantDomain?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(TenantDomain domain, CancellationToken ct = default);
    Task DeleteAsync(TenantDomain domain, CancellationToken ct = default);
}

public interface ICountryRepository
{
    Task<IReadOnlyList<Country>> ListAsync(CancellationToken ct = default);
    Task<Country?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<Country> countries, CancellationToken ct = default);
}

public interface IStateProvinceRepository
{
    Task<IReadOnlyList<StateProvince>> ListByCountryAsync(Guid countryId, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<StateProvince> states, CancellationToken ct = default);
}

public interface ILanguagePackRepository
{
    Task<IReadOnlyList<LanguagePack>> ListAsync(CancellationToken ct = default);
    Task<LanguagePack?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task AddAsync(LanguagePack pack, CancellationToken ct = default);
}

public interface IAddressRepository
{
    Task<IReadOnlyList<Address>> ListAsync(Guid? tenantId, string ownerType, Guid ownerId, CancellationToken ct = default);
    Task<IReadOnlyList<Address>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<Address?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Address address, CancellationToken ct = default);
    Task UpdateAsync(Address address, CancellationToken ct = default);
    Task DeleteAsync(Address address, CancellationToken ct = default);
}

public interface IEventLogRepository
{
    Task<IReadOnlyList<EventLog>> ListAsync(Guid? tenantId, bool platformView, int limit = 500, CancellationToken ct = default);
    Task<PagedResult<EventLog>> ListPagedAsync(Guid? tenantId, bool platformView, int page, int pageSize, string? severity = null, DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default);
    Task<EventLog?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(EventLog log, CancellationToken ct = default);
}

public interface IEmployeeProfileRepository
{
    Task<IReadOnlyList<EmployeeCareerEvent>> ListCareerAsync(Guid tenantId, string employeeReference, CancellationToken ct = default);
    Task AddCareerAsync(EmployeeCareerEvent item, CancellationToken ct = default);
    Task<IReadOnlyList<AttendanceRecord>> ListAttendanceAsync(Guid tenantId, string employeeReference, DateOnly from, DateOnly to, CancellationToken ct = default);
    Task AddAttendanceAsync(AttendanceRecord record, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveType>> ListLeaveTypesAsync(Guid tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveAllocation>> ListLeaveAllocationsAsync(Guid tenantId, string employeeReference, int year, CancellationToken ct = default);
    Task<IReadOnlyList<LeaveRequest>> ListLeaveRequestsAsync(Guid tenantId, string employeeReference, CancellationToken ct = default);
    Task AddLeaveRequestAsync(LeaveRequest request, CancellationToken ct = default);
    Task UpdateLeaveRequestAsync(LeaveRequest request, CancellationToken ct = default);
    Task AddLeaveAllocationAsync(LeaveAllocation allocation, CancellationToken ct = default);
    Task UpdateLeaveAllocationAsync(LeaveAllocation allocation, CancellationToken ct = default);
    Task AddLeaveTypeAsync(LeaveType type, CancellationToken ct = default);
}

public interface IPlatformMfaCodeRepository
{
    Task<IReadOnlyList<PlatformMfaCode>> ListAsync(CancellationToken ct = default);
    Task<PlatformMfaCode?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<int> CountActiveAsync(CancellationToken ct = default);
    Task AddAsync(PlatformMfaCode code, CancellationToken ct = default);
    Task UpdateAsync(PlatformMfaCode code, CancellationToken ct = default);
    Task DeleteAsync(PlatformMfaCode code, CancellationToken ct = default);
}

public interface ITenantSubscriptionRepository
{
    Task<TenantSubscription?> GetByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(TenantSubscription subscription, CancellationToken ct = default);
}

public interface ITenantLegalDocumentRequirementRepository
{
    Task<IReadOnlyList<TenantLegalDocumentRequirement>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<TenantLegalDocumentRequirement?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task AddAsync(TenantLegalDocumentRequirement requirement, CancellationToken ct = default);
    Task UpdateAsync(TenantLegalDocumentRequirement requirement, CancellationToken ct = default);
    Task DeleteAsync(TenantLegalDocumentRequirement requirement, CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<User?> GetByEmployeeIdAsync(string employeeId, CancellationToken ct = default);
    Task<IReadOnlyList<User>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<User>> ListAllAsync(CancellationToken ct = default);
    Task AddAsync(User user, CancellationToken ct = default);
    Task UpdateAsync(User user, CancellationToken ct = default);
    Task DeleteAsync(User user, CancellationToken ct = default);
}

public interface IPasswordRecoveryTokenRepository
{
    Task<PasswordRecoveryToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
    Task AddAsync(PasswordRecoveryToken token, CancellationToken ct = default);
    Task UpdateAsync(PasswordRecoveryToken token, CancellationToken ct = default);
}

public interface IUserSessionRepository
{
    Task<UserSession?> GetByRefreshHashAsync(string hash, CancellationToken ct = default);
    Task<UserSession?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<UserSession>> ListByUserAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<UserSession>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<UserSession>> ListAllAsync(CancellationToken ct = default);
    Task AddAsync(UserSession session, CancellationToken ct = default);
    Task UpdateAsync(UserSession session, CancellationToken ct = default);
    Task DeleteAsync(UserSession session, CancellationToken ct = default);
    Task RevokeAllForUserAsync(Guid userId, CancellationToken ct = default);
}

public interface ITenantMembershipRepository
{
    Task<TenantMembership?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<TenantMembership?> GetByTenantAndUserAsync(Guid tenantId, Guid userId, CancellationToken ct = default);
    Task<TenantMembership?> GetByEmployeeReferenceAsync(Guid tenantId, string employeeReference, CancellationToken ct = default);
    Task<IReadOnlyList<TenantMembership>> ListByUserAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<TenantMembership>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<PagedResult<TenantMembership>> ListPagedByTenantAsync(Guid tenantId, int page, int pageSize, string? search = null, CancellationToken ct = default);
    Task AddAsync(TenantMembership membership, CancellationToken ct = default);
    Task UpdateAsync(TenantMembership membership, CancellationToken ct = default);
}

public interface IInvitationRepository
{
    Task<Invitation?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Invitation?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default);
    Task<IReadOnlyList<Invitation>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(Invitation invitation, CancellationToken ct = default);
    Task UpdateAsync(Invitation invitation, CancellationToken ct = default);
}

public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Role?> GetByCodeAsync(Guid? tenantId, string code, CancellationToken ct = default);
    Task<IReadOnlyList<Role>> ListAsync(Guid? tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<Role>> ListAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Permission>> GetPermissionsAsync(Guid roleId, CancellationToken ct = default);
    Task AddAsync(Role role, CancellationToken ct = default);
    Task UpdateAsync(Role role, CancellationToken ct = default);
    Task DeleteAsync(Role role, CancellationToken ct = default);
    Task AddPermissionAsync(RolePermission rolePermission, CancellationToken ct = default);
    Task ReplacePermissionsAsync(Role role, IEnumerable<Guid> permissionIds, CancellationToken ct = default);
}

public interface IPermissionRepository
{
    Task<IReadOnlyList<Permission>> ListAsync(CancellationToken ct = default);
    Task<Permission?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task AddAsync(Permission permission, CancellationToken ct = default);
}

public interface IRoleAssignmentRepository
{
    Task<IReadOnlyList<RoleAssignment>> ListByMembershipAsync(Guid membershipId, CancellationToken ct = default);
    Task<IReadOnlyList<RoleAssignment>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<RoleAssignment>> ListByRoleAsync(Guid roleId, CancellationToken ct = default);
    Task AddAsync(RoleAssignment assignment, CancellationToken ct = default);
    Task RemoveAsync(RoleAssignment assignment, CancellationToken ct = default);
}

public interface IDataAccessPolicyRepository
{
    Task<IReadOnlyList<DataAccessPolicy>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<DataAccessPolicy?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(DataAccessPolicy policy, CancellationToken ct = default);
    Task UpdateAsync(DataAccessPolicy policy, CancellationToken ct = default);
    Task DeleteAsync(DataAccessPolicy policy, CancellationToken ct = default);
}

public interface IApprovalLimitRepository
{
    Task<IReadOnlyList<ApprovalLimit>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<ApprovalLimit?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(ApprovalLimit limit, CancellationToken ct = default);
    Task UpdateAsync(ApprovalLimit limit, CancellationToken ct = default);
    Task DeleteAsync(ApprovalLimit limit, CancellationToken ct = default);
}

public interface IDelegationRepository
{
    Task<IReadOnlyList<Delegation>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<Delegation?> GetActiveForDelegateAsync(Guid tenantId, Guid delegateMembershipId, DateTime now, CancellationToken ct = default);
    Task AddAsync(Delegation delegation, CancellationToken ct = default);
    Task UpdateAsync(Delegation delegation, CancellationToken ct = default);
}

public interface IOrganizationUnitRepository
{
    Task<OrganizationUnit?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<OrganizationUnit?> GetByCodeAsync(Guid tenantId, string code, CancellationToken ct = default);
    Task<IReadOnlyList<OrganizationUnit>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(OrganizationUnit unit, CancellationToken ct = default);
    Task UpdateAsync(OrganizationUnit unit, CancellationToken ct = default);
    Task RemoveAsync(OrganizationUnit unit, CancellationToken ct = default);
}

public interface IPositionRepository
{
    Task<Position?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Position>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(Position position, CancellationToken ct = default);
    Task UpdateAsync(Position position, CancellationToken ct = default);
    Task DeleteAsync(Position position, CancellationToken ct = default);
}

public interface IEmployeeAssignmentRepository
{
    Task<EmployeeOrganizationAssignment?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<EmployeeOrganizationAssignment>> ListByEmployeeAsync(Guid tenantId, string employeeReference, CancellationToken ct = default);
    Task<IReadOnlyList<EmployeeOrganizationAssignment>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<EmployeeOrganizationAssignment?> GetOpenAsync(Guid tenantId, string employeeReference, CancellationToken ct = default);
    Task AddAsync(EmployeeOrganizationAssignment assignment, CancellationToken ct = default);
    Task UpdateAsync(EmployeeOrganizationAssignment assignment, CancellationToken ct = default);
}

public interface IReportingRelationshipRepository
{
    Task<IReadOnlyList<ReportingRelationship>> ListByEmployeeAsync(Guid tenantId, string employeeReference, CancellationToken ct = default);
    Task<IReadOnlyList<ReportingRelationship>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(ReportingRelationship relationship, CancellationToken ct = default);
    Task UpdateAsync(ReportingRelationship relationship, CancellationToken ct = default);
    Task DeleteAsync(ReportingRelationship relationship, CancellationToken ct = default);
}

public interface IConfigurationRepository
{
    Task<IReadOnlyList<ConfigurationDefinition>> ListDefinitionsAsync(CancellationToken ct = default);
    Task<ConfigurationDefinition?> GetDefinitionAsync(string key, CancellationToken ct = default);
    Task AddDefinitionAsync(ConfigurationDefinition definition, CancellationToken ct = default);
    Task<IReadOnlyList<ConfigurationValue>> ListValuesAsync(Guid? tenantId, string key, DateTime asOfUtc, CancellationToken ct = default);
    Task<IReadOnlyList<ConfigurationValue>> ListAllTenantValuesAsync(Guid? tenantId, CancellationToken ct = default);
    Task AddValueAsync(ConfigurationValue value, CancellationToken ct = default);
    Task UpdateValueAsync(ConfigurationValue value, CancellationToken ct = default);
    Task AddVersionAsync(ConfigurationVersion version, CancellationToken ct = default);
    Task<IReadOnlyList<ConfigurationVersion>> ListVersionsAsync(Guid? tenantId, string key, CancellationToken ct = default);
}

public interface ISecretReferenceRepository
{
    Task<IReadOnlyList<SecretReference>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<SecretReference?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(SecretReference reference, CancellationToken ct = default);
    Task UpdateAsync(SecretReference reference, CancellationToken ct = default);
}

public interface IEmailProviderConfigurationRepository
{
    Task<IReadOnlyList<EmailProviderConfiguration>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<EmailProviderConfiguration?> GetActiveDefaultAsync(Guid tenantId, CancellationToken ct = default);
    Task<EmailProviderConfiguration?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(EmailProviderConfiguration config, CancellationToken ct = default);
    Task UpdateAsync(EmailProviderConfiguration config, CancellationToken ct = default);
    Task DeleteAsync(EmailProviderConfiguration config, CancellationToken ct = default);
}

public interface IEmailQueueRepository
{
    Task<EmailQueueMessage?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<EmailQueueMessage?> GetByIdWithTenantAsync(Guid tenantId, Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<EmailQueueMessage>> ListAsync(Guid tenantId, string? status = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<int> CountAsync(Guid tenantId, string? status = null, CancellationToken ct = default);
    Task<IReadOnlyList<EmailQueueMessage>> ListFilteredAsync(Guid tenantId, string? status, string? recipientSearch, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountFilteredAsync(Guid tenantId, string? status, string? recipientSearch, CancellationToken ct = default);
    Task<EmailQueueMessage?> FindByIdempotencyAsync(Guid tenantId, string idempotencyKey, CancellationToken ct = default);
    Task AddAsync(EmailQueueMessage message, CancellationToken ct = default);
    Task UpdateAsync(EmailQueueMessage message, CancellationToken ct = default);
}

public interface IEmailDeliveryAttemptRepository
{
    Task AddAsync(EmailDeliveryAttempt attempt, CancellationToken ct = default);
    Task<IReadOnlyList<EmailDeliveryAttempt>> ListByMessageAsync(Guid messageId, CancellationToken ct = default);
    Task RemoveOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default);
}

public interface IEmailSuppressionRepository
{
    Task<IReadOnlyList<EmailSuppression>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<EmailSuppression?> GetByEmailAsync(Guid tenantId, string email, CancellationToken ct = default);
    Task AddAsync(EmailSuppression suppression, CancellationToken ct = default);
    Task DeleteAsync(EmailSuppression suppression, CancellationToken ct = default);
}

public interface INotificationTemplateRepository
{
    Task<NotificationTemplate?> GetPublishedAsync(Guid? tenantId, string templateKey, string locale, DateTime now, CancellationToken ct = default);
    Task<NotificationTemplate?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationTemplate>> ListAsync(Guid? tenantId, string? templateKey = null, CancellationToken ct = default);
    Task AddAsync(NotificationTemplate template, CancellationToken ct = default);
    Task UpdateAsync(NotificationTemplate template, CancellationToken ct = default);
}

public interface INotificationMessageRepository
{
    Task<NotificationMessage?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationMessage>> ListByRecipientAsync(Guid tenantId, Guid recipientUserId, CancellationToken ct = default);
    Task AddAsync(NotificationMessage message, CancellationToken ct = default);
    Task UpdateAsync(NotificationMessage message, CancellationToken ct = default);
}

public interface ILocalizationResourceRepository
{
    Task<LocalizationResource?> GetPublishedAsync(Guid? tenantId, string module, string key, string locale, CancellationToken ct = default);
    Task<LocalizationResource?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<LocalizationResource>> ListAsync(string? module = null, string? locale = null, Guid? tenantId = null, CancellationToken ct = default);
    Task AddAsync(LocalizationResource resource, CancellationToken ct = default);
    Task UpdateAsync(LocalizationResource resource, CancellationToken ct = default);
}

public interface IAuditRepository
{
    Task<IReadOnlyList<AuditEvent>> ListAsync(Guid? tenantId, int limit = 200, long? afterSequence = null, CancellationToken ct = default);
    Task<PagedResult<AuditEvent>> ListPagedAsync(Guid? tenantId, int page, int pageSize, string? action = null, Guid? actorUserId = null, DateTime? fromUtc = null, DateTime? toUtc = null, string? outcome = null, string? search = null, CancellationToken ct = default);
    Task<AuditEvent?> GetLastAsync(Guid? tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEvent>> ListByResourceAsync(Guid? tenantId, string resourceType, string resourceId, int limit = 200, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEvent>> ListAllForVerifyAsync(Guid? tenantId, CancellationToken ct = default);
    Task AddAsync(AuditEvent auditEvent, CancellationToken ct = default);
}

public interface IWorkflowRepository
{
    Task<WorkflowDefinition?> GetDefinitionAsync(Guid id, CancellationToken ct = default);
    Task<WorkflowDefinition?> GetDefinitionByCodeAsync(Guid? tenantId, string code, int? version = null, CancellationToken ct = default);
    Task<IReadOnlyList<WorkflowDefinition>> ListDefinitionsAsync(Guid? tenantId, CancellationToken ct = default);
    Task AddDefinitionAsync(WorkflowDefinition definition, CancellationToken ct = default);
    Task<WorkflowInstance?> GetInstanceAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<WorkflowInstance>> ListInstancesAsync(Guid tenantId, CancellationToken ct = default);
    Task AddInstanceAsync(WorkflowInstance instance, CancellationToken ct = default);
    Task UpdateInstanceAsync(WorkflowInstance instance, CancellationToken ct = default);
    Task AddTransitionAsync(WorkflowTransition transition, CancellationToken ct = default);
    Task<IReadOnlyList<WorkflowTransition>> ListTransitionsAsync(Guid instanceId, CancellationToken ct = default);
}

public interface IDocumentRepository
{
    Task<DocumentMetadata?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<DocumentMetadata>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<DocumentMetadata>> ListVersionsAsync(Guid tenantId, Guid rootId, CancellationToken ct = default);
    Task AddAsync(DocumentMetadata document, CancellationToken ct = default);
    Task UpdateAsync(DocumentMetadata document, CancellationToken ct = default);
}

public interface INumberSequenceRepository
{
    Task<NumberSequence?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<NumberSequence?> GetByIdForUpdateAsync(Guid id, CancellationToken ct = default);
    Task<NumberSequence?> GetByScopeAsync(Guid tenantId, string module, string documentType, string branchReference, string financialYear, CancellationToken ct = default);
    Task<IReadOnlyList<NumberSequence>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(NumberSequence sequence, CancellationToken ct = default);
    Task UpdateAsync(NumberSequence sequence, CancellationToken ct = default);
    Task AddAllocationAsync(SequenceAllocation allocation, CancellationToken ct = default);
    Task UpdateAllocationAsync(SequenceAllocation allocation, CancellationToken ct = default);
    Task<IReadOnlyList<SequenceAllocation>> ListAllocationsAsync(Guid sequenceId, CancellationToken ct = default);
}

public interface IJobRepository
{
    Task<ScheduledJob?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ScheduledJob>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(ScheduledJob job, CancellationToken ct = default);
    Task UpdateAsync(ScheduledJob job, CancellationToken ct = default);
    Task AddExecutionAsync(JobExecution execution, CancellationToken ct = default);
    Task<IReadOnlyList<JobExecution>> ListExecutionsAsync(Guid jobId, CancellationToken ct = default);
}

public interface IApiClientRepository
{
    Task<ApiClient?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiClient?> GetByClientIdAsync(string clientId, CancellationToken ct = default);
    Task<IReadOnlyList<ApiClient>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(ApiClient client, CancellationToken ct = default);
    Task UpdateAsync(ApiClient client, CancellationToken ct = default);
}

public interface IWebhookRepository
{
    Task<WebhookSubscription?> GetSubscriptionAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<WebhookSubscription>> ListSubscriptionsAsync(Guid tenantId, CancellationToken ct = default);
    Task AddSubscriptionAsync(WebhookSubscription subscription, CancellationToken ct = default);
    Task AddDeliveryAsync(WebhookDelivery delivery, CancellationToken ct = default);
    Task<IReadOnlyList<WebhookDelivery>> ListDeliveriesAsync(Guid subscriptionId, CancellationToken ct = default);
}

public interface IEntitlementRepository
{
    Task<IReadOnlyList<FeatureEntitlement>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<FeatureEntitlement?> GetAsync(Guid tenantId, string featureKey, CancellationToken ct = default);
    Task AddAsync(FeatureEntitlement entitlement, CancellationToken ct = default);
    Task UpdateAsync(FeatureEntitlement entitlement, CancellationToken ct = default);
}

public interface IModuleRepository
{
    Task<IReadOnlyList<ModuleRegistration>> ListAsync(CancellationToken ct = default);
    Task<PagedResult<ModuleRegistration>> ListPagedAsync(int page, int pageSize, CancellationToken ct = default);
    Task<ModuleRegistration?> GetByModuleIdAsync(string moduleId, CancellationToken ct = default);
    Task AddAsync(ModuleRegistration registration, CancellationToken ct = default);
    Task UpdateAsync(ModuleRegistration registration, CancellationToken ct = default);
    Task<TenantModuleEnablement?> GetTenantModuleAsync(Guid tenantId, string moduleId, CancellationToken ct = default);
    Task AddTenantModuleAsync(TenantModuleEnablement enablement, CancellationToken ct = default);
    Task UpdateTenantModuleAsync(TenantModuleEnablement enablement, CancellationToken ct = default);
}

public interface IImportRepository
{
    Task<ImportBatch?> GetBatchAsync(Guid id, CancellationToken ct = default);
    Task<ImportBatch?> GetBatchByIdempotencyAsync(Guid tenantId, string key, CancellationToken ct = default);
    Task<IReadOnlyList<ImportBatch>> ListBatchesAsync(Guid tenantId, CancellationToken ct = default);
    Task AddBatchAsync(ImportBatch batch, CancellationToken ct = default);
    Task UpdateBatchAsync(ImportBatch batch, CancellationToken ct = default);
    Task AddRowAsync(ImportRow row, CancellationToken ct = default);
    Task<IReadOnlyList<ImportRow>> ListRowsAsync(Guid batchId, CancellationToken ct = default);
}

public interface IExportRepository
{
    Task<ExportRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<ExportRequest?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default);
    Task<IReadOnlyList<ExportRequest>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(ExportRequest request, CancellationToken ct = default);
    Task UpdateAsync(ExportRequest request, CancellationToken ct = default);
}

public interface ILegalRepository
{
    Task<IReadOnlyList<BangladeshLegalRuleSet>> ListRuleSetsAsync(Guid? tenantId, CancellationToken ct = default);
    Task<BangladeshLegalRuleSet?> GetRuleSetByIdAsync(Guid id, CancellationToken ct = default);
    Task<BangladeshLegalRuleSet?> GetRuleSetByCodeAsync(Guid? tenantId, string code, CancellationToken ct = default);
    Task AddRuleSetAsync(BangladeshLegalRuleSet set, CancellationToken ct = default);
    Task<IReadOnlyList<BangladeshLegalRuleVersion>> ListVersionsAsync(Guid ruleSetId, Guid? tenantId, CancellationToken ct = default);
    Task<BangladeshLegalRuleVersion?> GetVersionByIdAsync(Guid id, CancellationToken ct = default);
    Task AddVersionAsync(BangladeshLegalRuleVersion version, CancellationToken ct = default);
    Task UpdateVersionAsync(BangladeshLegalRuleVersion version, CancellationToken ct = default);
    Task<IReadOnlyList<StatutoryCalendar>> ListCalendarsAsync(Guid? tenantId, CancellationToken ct = default);
    Task<StatutoryCalendar?> GetCalendarByIdAsync(Guid id, CancellationToken ct = default);
    Task AddCalendarAsync(StatutoryCalendar calendar, CancellationToken ct = default);
    Task UpdateCalendarAsync(StatutoryCalendar calendar, CancellationToken ct = default);
    Task<IReadOnlyList<StatutoryHoliday>> ListHolidaysAsync(Guid calendarId, CancellationToken ct = default);
    Task AddHolidayAsync(StatutoryHoliday holiday, CancellationToken ct = default);
    Task<IReadOnlyList<StatutoryTemplate>> ListStatutoryTemplatesAsync(Guid? tenantId, string? templateKey = null, string? locale = null, CancellationToken ct = default);
    Task<StatutoryTemplate?> GetStatutoryTemplateByIdAsync(Guid id, CancellationToken ct = default);
    Task AddStatutoryTemplateAsync(StatutoryTemplate template, CancellationToken ct = default);
    Task UpdateStatutoryTemplateAsync(StatutoryTemplate template, CancellationToken ct = default);
    Task AddSignoffAsync(LegalReviewSignoff signoff, CancellationToken ct = default);
    Task<IReadOnlyList<LegalReviewSignoff>> ListSignoffsAsync(Guid? tenantId, CancellationToken ct = default);
}

public interface ISupportAccessGrantRepository
{
    Task<IReadOnlyList<SupportAccessGrant>> ListByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<SupportAccessGrant>> ListAllAsync(CancellationToken ct = default);
    Task<SupportAccessGrant?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(SupportAccessGrant grant, CancellationToken ct = default);
    Task UpdateAsync(SupportAccessGrant grant, CancellationToken ct = default);
}

public interface IRetentionPolicyRepository
{
    Task<IReadOnlyList<RetentionPolicy>> ListAsync(Guid? tenantId, CancellationToken ct = default);
    Task<RetentionPolicy?> GetAsync(Guid? tenantId, string dataCategory, CancellationToken ct = default);
    Task AddAsync(RetentionPolicy policy, CancellationToken ct = default);
    Task UpdateAsync(RetentionPolicy policy, CancellationToken ct = default);
}

public interface ICacheVersionRepository
{
    Task<CacheVersionStamp?> GetAsync(Guid? tenantId, string ns, CancellationToken ct = default);
    Task AddAsync(CacheVersionStamp stamp, CancellationToken ct = default);
    Task UpdateAsync(CacheVersionStamp stamp, CancellationToken ct = default);
}

public interface IIdempotencyRepository
{
    Task<IdempotencyRecord?> GetAsync(Guid? tenantId, string key, CancellationToken ct = default);
    Task AddAsync(IdempotencyRecord record, CancellationToken ct = default);
    Task UpdateAsync(IdempotencyRecord record, CancellationToken ct = default);
}

public interface ISearchRepository
{
    Task<IReadOnlyList<SearchHit>> SearchAsync(Guid tenantId, string query, int limit, CancellationToken ct = default);
}

public sealed record SearchHit(string Type, string Id, string Title, string? Subtitle);
