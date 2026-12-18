using Erp.Domain.Entities;

namespace Erp.Application;

public sealed class EmployeeProfileService
{
    private readonly IUserRepository _users;
    private readonly ITenantMembershipRepository _memberships;
    private readonly IRoleAssignmentRepository _assignments;
    private readonly IRoleRepository _roles;
    private readonly IEmployeeAssignmentRepository _employeeAssignments;
    private readonly IPositionRepository _positions;
    private readonly IOrganizationUnitRepository _units;
    private readonly IReportingRelationshipRepository _reporting;
    private readonly IAddressRepository _addresses;
    private readonly IApprovalLimitRepository _approvalLimits;
    private readonly IEmployeeProfileRepository _profile;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IAuditService _audit;

    public EmployeeProfileService(IUserRepository users, ITenantMembershipRepository memberships, IRoleAssignmentRepository assignments,
        IRoleRepository roles, IEmployeeAssignmentRepository employeeAssignments, IPositionRepository positions, IOrganizationUnitRepository units,
        IReportingRelationshipRepository reporting, IAddressRepository addresses, IApprovalLimitRepository approvalLimits,
        IEmployeeProfileRepository profile, IUnitOfWork uow, IClock clock, IAuditService audit)
    {
        _users = users; _memberships = memberships; _assignments = assignments; _roles = roles; _employeeAssignments = employeeAssignments;
        _positions = positions; _units = units; _reporting = reporting; _addresses = addresses; _approvalLimits = approvalLimits;
        _profile = profile; _uow = uow; _clock = clock; _audit = audit;
    }

    public async Task<object> GetUserProfileAsync(Guid tenantId, Guid userId, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        var membership = await _memberships.GetByTenantAndUserAsync(tenantId, userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User is not a member of this tenant.");
        var employeeRef = membership.EmployeeReference ?? user.EmployeeId ?? user.Id.ToString();
        var roleAssignments = await _assignments.ListByMembershipAsync(membership.Id, ct);
        var allRoles = await _roles.ListAsync(tenantId, ct);
        var roleIds = roleAssignments.Select(a => a.RoleId).ToList();
        var roleNames = allRoles.Where(r => roleIds.Contains(r.Id) || roleAssignments.Any(a => a.RoleId == r.Id)).Select(r => r.Code).Distinct().ToList();

        var assignmentHistory = (await _employeeAssignments.ListByEmployeeAsync(tenantId, employeeRef, ct)).OrderByDescending(a => a.EffectiveFrom).ToList();
        var today = _clock.TodayBd;
        var current = assignmentHistory.FirstOrDefault(a => a.EffectiveFrom <= today && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value >= today)) ?? assignmentHistory.FirstOrDefault();
        var positions = await _positions.ListByTenantAsync(tenantId, ct);
        var units = await _units.ListByTenantAsync(tenantId, ct);
        Guid? currentUnitId = current?.OrganizationUnitId;
        var currentUnit = units.FirstOrDefault(u => u.Id == currentUnitId);
        var currentPosition = positions.FirstOrDefault(p => p.Id == current?.PositionId);
        var reporting = (await _reporting.ListByEmployeeAsync(tenantId, employeeRef, ct))
            .Where(r => r.EffectiveFrom <= today && (!r.EffectiveTo.HasValue || r.EffectiveTo.Value >= today)).ToList();
        var managerRefs = reporting.Select(r => r.ManagerEmployeeReference).Distinct().ToList();
        var managers = new List<object>();
        foreach (var mgrRef in managerRefs)
        {
            var mgrUser = await _users.GetByEmployeeIdAsync(mgrRef, ct);
            var mgrMembers = await _memberships.ListByTenantAsync(tenantId, ct);
            var mgrMembership = mgrUser is null ? null : mgrMembers.FirstOrDefault(m => m.UserId == mgrUser.Id);
            var mgrAssignment = mgrMembership is null ? null : (await _employeeAssignments.ListByEmployeeAsync(tenantId, mgrMembership.EmployeeReference ?? mgrRef, ct)).OrderByDescending(a => a.EffectiveFrom).FirstOrDefault();
            managers.Add(new
            {
                employeeReference = mgrRef,
                name = mgrUser?.DisplayName ?? mgrAssignment?.EmployeeName ?? mgrRef,
                email = mgrUser?.Email,
                relationshipType = reporting.FirstOrDefault(r => r.ManagerEmployeeReference == mgrRef)?.RelationshipType ?? "Primary",
                positionTitle = mgrAssignment?.PositionId is Guid pid ? positions.FirstOrDefault(p => p.Id == pid)?.Title : null,
                organizationUnit = mgrAssignment?.OrganizationUnitId is Guid uid ? units.FirstOrDefault(u => u.Id == uid)?.Name : null
            });
        }

        var addresses = await _addresses.ListAsync(tenantId, "User", userId, ct);
        var career = await _profile.ListCareerAsync(tenantId, employeeRef, ct);
        var todayDate = today;
        var attendance = await _profile.ListAttendanceAsync(tenantId, employeeRef, todayDate.AddDays(-90), todayDate, ct);
        var leaveTypes = await _profile.ListLeaveTypesAsync(tenantId, ct);
        var leaveTypesById = leaveTypes.ToDictionary(t => t.Id);
        var leaveAllocations = await _profile.ListLeaveAllocationsAsync(tenantId, employeeRef, todayDate.Year, ct);
        var leaveRequests = await _profile.ListLeaveRequestsAsync(tenantId, employeeRef, ct);
        var approvalLimits = (await _approvalLimits.ListByTenantAsync(tenantId, ct))
            .Where(l => l.IsActive && ((l.UserId.HasValue && l.UserId == userId) || (l.RoleId.HasValue && roleIds.Contains(l.RoleId.Value)) || (l.PositionId.HasValue && l.PositionId == current?.PositionId)))
            .Select(l => new { l.Id, scope = l.UserId.HasValue ? "User" : l.RoleId.HasValue ? "Role" : "Position", l.Currency, l.MaxAmount, roleId = l.RoleId, positionId = l.PositionId }).ToList();

        var daily = GroupAttendance(attendance.Where(a => a.WorkDate >= todayDate.AddDays(-13)));
        var weekly = attendance.GroupBy(a => System.Globalization.ISOWeek.GetWeekOfYear(a.WorkDate.ToDateTime(TimeOnly.MinValue)))
            .OrderByDescending(g => g.Key).Take(8)
            .Select(g => new { week = g.Key, days = g.Count(), present = g.Count(x => x.Status == "Present"), hours = g.Sum(x => x.WorkHours) }).ToList();
        var monthly = attendance.GroupBy(a => new { a.WorkDate.Year, a.WorkDate.Month }).OrderByDescending(g => g.Key.Year).ThenByDescending(g => g.Key.Month)
            .Select(g => new { year = g.Key.Year, month = g.Key.Month, days = g.Count(), present = g.Count(x => x.Status == "Present"), hours = g.Sum(x => x.WorkHours) }).ToList();
        var attendanceRecords = attendance.OrderByDescending(a => a.WorkDate).ThenByDescending(a => a.CheckInUtc).Select(a =>
        {
            var hasTimes = a.CheckInUtc.HasValue && a.CheckOutUtc.HasValue;
            var totalHours = hasTimes ? Math.Round((decimal)(a.CheckOutUtc!.Value - a.CheckInUtc!.Value).TotalHours, 2) : a.WorkHours;
            return new
            {
                a.Id,
                date = a.WorkDate.ToString("yyyy-MM-dd"),
                dayOfWeek = a.WorkDate.DayOfWeek.ToString(),
                entryTime = FormatBdTime(a.CheckInUtc),
                outTime = FormatBdTime(a.CheckOutUtc),
                totalHours,
                status = a.Status,
                workingDayStatus = a.Status == "Present" ? "Working Day" : a.Status,
                notes = a.Notes ?? string.Empty
            };
        }).ToList();

        return new
        {
            user = new { user.Id, user.Email, user.EmployeeId, user.PhoneNumber, user.DisplayName, user.PreferredLanguage, user.Status, user.MfaEnabled, user.IsPlatformAdmin },
            membership = new { membership.Id, membership.Status, membership.EmployeeReference, membership.JoinedAtUtc },
            roles = roleAssignments.Select(a => new { a.Id, roleId = a.RoleId, roleCode = allRoles.FirstOrDefault(r => r.Id == a.RoleId)?.Code, roleName = allRoles.FirstOrDefault(r => r.Id == a.RoleId)?.Name, a.DataScope, a.OrgUnitId }),
            organization = new
            {
                employeeReference = employeeRef,
                organizationUnitId = currentUnit?.Id,
                organizationUnitCode = currentUnit?.Code,
                organizationUnitName = currentUnit?.Name,
                organizationUnitType = currentUnit?.Type,
                positionId = currentPosition?.Id,
                positionCode = currentPosition?.Code,
                positionTitle = currentPosition?.Title,
                positionGrade = currentPosition?.Grade,
                effectiveFrom = current?.EffectiveFrom,
                joiningDateUtc = membership.JoinedAtUtc,
                reportingLines = reporting.Select(r => new { r.EmployeeReference, r.ManagerEmployeeReference, r.RelationshipType, r.EffectiveFrom, r.EffectiveTo, r.IsActing, r.IsDelegated }),
                managers,
                hierarchy = BuildHierarchy(currentUnitId, units)
            },
            assignmentHistory,
            positions = positions.Select(p => new { p.Id, p.Code, p.Title, p.Grade, p.OrganizationUnitId }),
            organizationUnits = units.Select(u => new { u.Id, u.Code, u.Name, u.Type, u.ParentId }),
            addresses = addresses.Select(a => new { a.Id, a.TenantId, a.OwnerType, a.OwnerId, a.Label, a.RecipientName, a.PhoneNumber, a.Line1, a.Line2, a.City, a.CountryId, a.StateProvinceId, a.PostalCode, a.IsDefault }),
            careerEvents = career.Select(c => new { c.Id, c.EventType, c.Title, c.EffectiveDate, c.PreviousPosition, c.NewPosition, c.Score, c.Details }),
            attendance = new { daily, weekly, monthly, records = attendanceRecords },
            leaveTypes = leaveTypes.Select(t => new { t.Id, t.Code, t.Name, t.AnnualAllocationDays, t.IsPaid }),
            leaveAllocations = leaveAllocations.Select(a => new { a.Id, a.LeaveTypeId, leaveTypeCode = leaveTypesById.GetValueOrDefault(a.LeaveTypeId)?.Code, leaveTypeName = leaveTypesById.GetValueOrDefault(a.LeaveTypeId)?.Name, a.Year, a.AllocatedDays, a.UsedDays, remainingDays = a.AllocatedDays - a.UsedDays }),
            leaveRequests = leaveRequests.Select(r => new { r.Id, r.LeaveTypeId, leaveTypeName = leaveTypesById.GetValueOrDefault(r.LeaveTypeId)?.Name, r.StartDate, r.EndDate, r.Days, r.Status, r.Reason }),
            approvalRules = approvalLimits
        };
    }

    private static string? FormatBdTime(DateTime? utc)
    {
        if (!utc.HasValue) return null;
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka");
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc), tz).ToString("HH:mm");
        }
        catch
        {
            return utc.Value.AddHours(6).ToString("HH:mm");
        }
    }

    private async Task<(TenantMembership Membership, string EmployeeReference)> GetOwnMembershipAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User not found.");
        var membership = await _memberships.GetByTenantAndUserAsync(tenantId, userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "User is not a member of this tenant.");
        var employeeRef = membership.EmployeeReference ?? user.EmployeeId ?? user.Id.ToString();
        return (membership, employeeRef);
    }

    private async Task<List<string>> GetDirectReportReferencesAsync(Guid tenantId, string managerReference, CancellationToken ct)
    {
        var today = _clock.TodayBd;
        var links = await _reporting.ListByTenantAsync(tenantId, ct);
        return links.Where(r => string.Equals(r.ManagerEmployeeReference, managerReference, StringComparison.OrdinalIgnoreCase)
                && r.EffectiveFrom <= today && (!r.EffectiveTo.HasValue || r.EffectiveTo.Value >= today))
            .Select(r => r.EmployeeReference).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<IReadOnlyList<object>> GetManagerLeaveApprovalsAsync(Guid tenantId, Guid managerUserId, CancellationToken ct = default)
    {
        var (_, managerRef) = await GetOwnMembershipAsync(tenantId, managerUserId, ct);
        var directRefs = await GetDirectReportReferencesAsync(tenantId, managerRef, ct);
        if (directRefs.Count == 0) return [];
        var leaveTypes = (await _profile.ListLeaveTypesAsync(tenantId, ct)).ToDictionary(t => t.Id);
        var memberships = await _memberships.ListByTenantAsync(tenantId, ct);
        var assignments = await _employeeAssignments.ListByTenantAsync(tenantId, ct);
        var result = new List<(int Sort, DateTime CreatedAtUtc, object Item)>();
        foreach (var directRef in directRefs)
        {
            var member = memberships.FirstOrDefault(m => string.Equals(m.EmployeeReference, directRef, StringComparison.OrdinalIgnoreCase));
            var user = member is null ? null : await _users.GetByIdAsync(member.UserId, ct);
            var employeeName = user?.DisplayName ?? assignments.FirstOrDefault(a => string.Equals(a.EmployeeReference, directRef, StringComparison.OrdinalIgnoreCase))?.EmployeeName ?? directRef;
            foreach (var request in await _profile.ListLeaveRequestsAsync(tenantId, directRef, ct))
            {
                var lt = leaveTypes.GetValueOrDefault(request.LeaveTypeId);
                result.Add((request.Status == "Pending" ? 0 : 1, request.CreatedAtUtc, (object)new
                {
                    request.Id,
                    request.EmployeeReference,
                    employeeName,
                    request.LeaveTypeId,
                    leaveTypeCode = lt?.Code,
                    leaveTypeName = lt?.Name ?? "Leave",
                    request.StartDate,
                    request.EndDate,
                    request.Days,
                    request.Status,
                    request.Reason,
                    request.CreatedAtUtc
                }));
            }
        }
        return result.OrderBy(r => r.Sort).ThenByDescending(r => r.CreatedAtUtc).Select(r => r.Item).ToList();
    }

    public async Task<object> ReviewLeaveRequestAsync(Guid tenantId, Guid managerUserId, Guid requestId, bool approve, string? comment, CancellationToken ct = default)
    {
        var (_, managerRef) = await GetOwnMembershipAsync(tenantId, managerUserId, ct);
        var directRefs = await GetDirectReportReferencesAsync(tenantId, managerRef, ct);
        LeaveRequest? request = null;
        foreach (var directRef in directRefs)
        {
            var candidates = await _profile.ListLeaveRequestsAsync(tenantId, directRef, ct);
            request = candidates.FirstOrDefault(r => r.Id == requestId);
            if (request is not null) break;
        }
        if (request is null) throw new ErpException(404, ErrorCodes.NotFound, "Leave request not found or employee is not your direct report.");
        if (request.Status != "Pending") throw new ErpException(409, ErrorCodes.Conflict, "Leave request is already processed.");
        request.Status = approve ? "Approved" : "Rejected";
        await _profile.UpdateLeaveRequestAsync(request, ct);
        if (approve)
        {
            var allocation = (await _profile.ListLeaveAllocationsAsync(tenantId, request.EmployeeReference, request.StartDate.Year, ct))
                .FirstOrDefault(a => a.LeaveTypeId == request.LeaveTypeId);
            if (allocation is not null)
            {
                allocation.UsedDays += request.Days;
                await _profile.UpdateLeaveAllocationAsync(allocation, ct);
            }
        }
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, approve ? "employee.leave.approve" : "employee.leave.reject", "LeaveRequest", request.Id.ToString(), actorUserId: managerUserId,
            details: new { request.EmployeeReference, request.LeaveTypeId, request.StartDate, request.EndDate, request.Days, comment }, ct: ct);
        return new { request.Id, request.EmployeeReference, request.Status, request.Days };
    }

    private static IReadOnlyList<object> BuildHierarchy(Guid? unitId, IReadOnlyList<OrganizationUnit> units)
    {
        var chain = new List<object>();
        var map = units.ToDictionary(u => u.Id);
        var current = unitId.HasValue && map.TryGetValue(unitId.Value, out var u) ? u : null;
        var guard = 0;
        while (current is not null && guard++ < 10)
        {
            chain.Add(new { current.Id, current.Code, current.Name, current.Type, current.ParentId });
            current = current.ParentId.HasValue && map.TryGetValue(current.ParentId.Value, out var parent) ? parent : null;
        }
        chain.Reverse();
        return chain;
    }

    private static IReadOnlyList<object> GroupAttendance(IEnumerable<AttendanceRecord> rows)
        => rows.GroupBy(a => a.WorkDate).OrderByDescending(g => g.Key)
            .Select(g => (object)new { date = g.Key.ToString("yyyy-MM-dd"), status = g.All(x => x.Status == "Present") ? "Present" : g.First().Status, hours = g.Sum(x => x.WorkHours) }).ToList();

    public async Task<object> AddCareerEventAsync(Guid tenantId, Guid userId, string eventType, string title, DateOnly effectiveDate, string? previousPosition, string? newPosition, string? score, string details, Guid? actorUserId, CancellationToken ct = default)
    {
        var membership = await _memberships.GetByTenantAndUserAsync(tenantId, userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Membership not found.");
        var employeeRef = membership.EmployeeReference ?? userId.ToString();
        var item = new EmployeeCareerEvent { TenantId = tenantId, EmployeeReference = employeeRef, EventType = eventType, Title = title, EffectiveDate = effectiveDate, PreviousPosition = previousPosition, NewPosition = newPosition, Score = score, Details = details, RecordedByUserId = actorUserId };
        await _profile.AddCareerAsync(item, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "employee.career.add", "EmployeeCareerEvent", item.Id.ToString(), actorUserId: actorUserId, details: new { employeeRef, eventType, title }, ct: ct);
        return item;
    }

    public async Task<object> AddAttendanceAsync(Guid tenantId, Guid userId, DateOnly workDate, string status, decimal workHours, string? notes, Guid? actorUserId, CancellationToken ct = default)
    {
        var membership = await _memberships.GetByTenantAndUserAsync(tenantId, userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Membership not found.");
        var employeeRef = membership.EmployeeReference ?? userId.ToString();
        var record = new AttendanceRecord { TenantId = tenantId, EmployeeReference = employeeRef, WorkDate = workDate, Status = status, WorkHours = workHours, Notes = notes, CheckInUtc = _clock.UtcNow.AddHours(-(double)workHours), CheckOutUtc = _clock.UtcNow };
        await _profile.AddAttendanceAsync(record, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "employee.attendance.add", "AttendanceRecord", record.Id.ToString(), actorUserId: actorUserId, details: new { employeeRef, workDate, status, workHours }, ct: ct);
        return record;
    }

    public async Task<object> AddLeaveRequestAsync(Guid tenantId, Guid userId, Guid leaveTypeId, DateOnly startDate, DateOnly endDate, string? reason, Guid? actorUserId, CancellationToken ct = default)
    {
        var membership = await _memberships.GetByTenantAndUserAsync(tenantId, userId, ct) ?? throw new ErpException(404, ErrorCodes.NotFound, "Membership not found.");
        if (endDate < startDate) throw new ErpException(422, ErrorCodes.ValidationFailed, "End date cannot be before start date.");
        var currentUser = await _users.GetByIdAsync(userId, ct);
        var employeeRef = membership.EmployeeReference ?? currentUser?.EmployeeId ?? userId.ToString();
        var leaveType = (await _profile.ListLeaveTypesAsync(tenantId, ct)).FirstOrDefault(t => t.Id == leaveTypeId) ?? throw new ErpException(422, ErrorCodes.ValidationFailed, "Leave type not found.");
        var days = endDate.DayNumber - startDate.DayNumber + 1;
        var request = new LeaveRequest { TenantId = tenantId, EmployeeReference = employeeRef, LeaveTypeId = leaveTypeId, StartDate = startDate, EndDate = endDate, Days = days, Status = "Pending", Reason = reason };
        await _profile.AddLeaveRequestAsync(request, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.AppendAsync(tenantId, "employee.leave.request", "LeaveRequest", request.Id.ToString(), actorUserId: actorUserId, details: new { employeeRef, leaveTypeId, startDate, endDate, days }, ct: ct);
        return request;
    }
}
