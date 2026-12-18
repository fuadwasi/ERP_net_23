import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';

interface AttendanceGroup {
  key: string;
  label: string;
  rows: any[];
  totalHours: number;
  presentDays: number;
}

@Component({
  selector: 'app-my-workspace',
  imports: [FormsModule],
  template: `
    <div class="page-content platform-wide workspace-page">
      <header class="section-head">
        <div>
          <h1>My Workspace</h1>
          <p class="muted" style="margin:.25rem 0 0">
            My profile, attendance, leave and team approvals
          </p>
        </div>
        <div class="actions">
          <button type="button" class="secondary" (click)="load()">
            {{ i18n.t('common.refresh') }}
          </button>
        </div>
      </header>

      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (message()) {
        <p class="success" role="status">{{ message() }}</p>
      }

      @if (profile(); as p) {
        <section class="card">
          <div class="section-title-row">
            <h2>My profile</h2>
            <span class="status-badge" [class.status-active]="p.user.status === 'Active'">{{
              p.user.status
            }}</span>
          </div>
          <div class="kpi-grid workspace-kpis">
            <article class="kpi">
              <div class="kpi-label">Full name</div>
              <div class="kpi-value">{{ p.user.displayName }}</div>
            </article>
            <article class="kpi">
              <div class="kpi-label">Email</div>
              <div class="kpi-value">{{ p.user.email }}</div>
            </article>
            <article class="kpi">
              <div class="kpi-label">Phone</div>
              <div class="kpi-value">{{ p.user.phoneNumber || '-' }}</div>
            </article>
            <article class="kpi">
              <div class="kpi-label">Employee ID</div>
              <div class="kpi-value">{{ p.organization.employeeReference || '-' }}</div>
            </article>
            <article class="kpi">
              <div class="kpi-label">System role(s)</div>
              <div class="kpi-value">{{ roleCodes() }}</div>
            </article>
            <article class="kpi">
              <div class="kpi-label">Designation / Position</div>
              <div class="kpi-value">{{ p.organization.positionTitle || '-' }}</div>
            </article>
            <article class="kpi">
              <div class="kpi-label">Department / Organization unit</div>
              <div class="kpi-value">{{ p.organization.organizationUnitName || '-' }}</div>
            </article>
            <article class="kpi">
              <div class="kpi-label">Joining date</div>
              <div class="kpi-value">{{ formatDate(p.organization.joiningDateUtc) }}</div>
            </article>
          </div>

          <div class="detail-grid">
            <div class="detail-item">
              <span class="detail-label">Organization unit</span
              ><span class="detail-value"
                >{{ p.organization.organizationUnitCode || '-' }} —
                {{ p.organization.organizationUnitName || '-' }} ({{
                  p.organization.organizationUnitType || '-'
                }})</span
              >
            </div>
            <div class="detail-item">
              <span class="detail-label">Position</span
              ><span class="detail-value"
                >{{ p.organization.positionTitle || '-' }}
                {{
                  p.organization.positionGrade ? '(' + p.organization.positionGrade + ')' : ''
                }}</span
              >
            </div>
            <div class="detail-item">
              <span class="detail-label">Effective from</span
              ><span class="detail-value">{{ p.organization.effectiveFrom || '-' }}</span>
            </div>
            <div class="detail-item">
              <span class="detail-label">Membership status</span
              ><span class="detail-value">{{ p.membership.status }}</span>
            </div>
          </div>

          <h3>Organization hierarchy</h3>
          @if (p.organization.hierarchy?.length) {
            <div class="chip-row">
              @for (h of p.organization.hierarchy; track h.id) {
                <span class="status-badge status-enabled"
                  >{{ h.type }}: {{ h.code }} — {{ h.name }}</span
                >
              }
            </div>
          } @else {
            <p class="muted">No organization hierarchy assigned.</p>
          }

          <h3>Reporting manager</h3>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Manager</th>
                  <th>Email</th>
                  <th>Relationship</th>
                  <th>Position</th>
                  <th>Department</th>
                </tr>
              </thead>
              <tbody>
                @for (m of p.organization.managers || []; track m.employeeReference) {
                  <tr>
                    <td>
                      <strong>{{ m.name }}</strong>
                      <span class="muted">({{ m.employeeReference }})</span>
                    </td>
                    <td>{{ m.email || '-' }}</td>
                    <td>{{ m.relationshipType }}</td>
                    <td>{{ m.positionTitle || '-' }}</td>
                    <td>{{ m.organizationUnit || '-' }}</td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="5" class="muted">No active reporting manager.</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <h3>Addresses</h3>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Label</th>
                  <th>Recipient</th>
                  <th>Phone</th>
                  <th>Address</th>
                  <th>City / District</th>
                </tr>
              </thead>
              <tbody>
                @for (a of p.addresses || []; track a.id) {
                  <tr>
                    <td>{{ a.label }}</td>
                    <td>{{ a.recipientName }}</td>
                    <td>{{ a.phoneNumber }}</td>
                    <td>{{ a.line1 }} {{ a.line2 }}</td>
                    <td>{{ a.city }}</td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="5" class="muted">{{ i18n.t('common.noData') }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <h3>Promotion &amp; appraisal log</h3>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Date</th>
                  <th>Type</th>
                  <th>Title</th>
                  <th>Previous position</th>
                  <th>New position</th>
                  <th>Score / grade</th>
                  <th>Details</th>
                </tr>
              </thead>
              <tbody>
                @for (c of p.careerEvents || []; track c.id) {
                  <tr>
                    <td>{{ c.effectiveDate }}</td>
                    <td>
                      <span class="status-badge status-pending">{{ c.eventType }}</span>
                    </td>
                    <td>{{ c.title }}</td>
                    <td>{{ c.previousPosition || '-' }}</td>
                    <td>{{ c.newPosition || '-' }}</td>
                    <td>{{ c.score || '-' }}</td>
                    <td>{{ c.details }}</td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="7" class="muted">{{ i18n.t('common.noData') }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="section-title-row">
            <h2>Attendance</h2>
            <label class="inline-control"
              >Group by
              <select name="workspaceAttendanceGroup" [(ngModel)]="attendanceGroup">
                <option value="day">Day</option>
                <option value="week">Week</option>
                <option value="month">Month</option>
              </select>
            </label>
          </div>
          <div class="table-wrap">
            <table class="attendance-table">
              <thead>
                <tr>
                  <th>Date</th>
                  <th>Entry time</th>
                  <th>Out time</th>
                  <th>Total working time</th>
                  <th>Working day status</th>
                  <th>Note / remarks</th>
                </tr>
              </thead>
              <tbody>
                @for (g of attendanceGroups(); track g.key) {
                  @if (attendanceGroup !== 'day') {
                    <tr class="group-row">
                      <td colspan="6">
                        <strong>{{ g.label }}</strong> — {{ g.rows.length }} day(s),
                        {{ g.totalHours }} working hour(s), {{ g.presentDays }} present
                      </td>
                    </tr>
                  }
                  @for (a of g.rows; track a.id || a.date) {
                    <tr>
                      <td>
                        {{ a.date }} <span class="muted">({{ a.dayOfWeek }})</span>
                      </td>
                      <td>{{ a.entryTime || '-' }}</td>
                      <td>{{ a.outTime || '-' }}</td>
                      <td>{{ a.totalHours }} h</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="a.status === 'Present'"
                          [class.status-suspended]="a.status === 'Leave' || a.status === 'Late'"
                          [class.status-failed]="a.status === 'Absent'"
                          >{{ a.workingDayStatus || a.status }}</span
                        >
                      </td>
                      <td>{{ a.notes || '-' }}</td>
                    </tr>
                  }
                } @empty {
                  <tr>
                    <td colspan="6" class="muted">{{ i18n.t('common.noData') }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <h2>Leave allocation &amp; my leave requests</h2>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Leave type</th>
                  <th>Year</th>
                  <th>Allocated</th>
                  <th>Used</th>
                  <th>Remaining</th>
                </tr>
              </thead>
              <tbody>
                @for (a of p.leaveAllocations || []; track a.id) {
                  <tr>
                    <td>
                      {{ a.leaveTypeName }} <span class="muted">({{ a.leaveTypeCode }})</span>
                    </td>
                    <td>{{ a.year }}</td>
                    <td>{{ a.allocatedDays }}</td>
                    <td>{{ a.usedDays }}</td>
                    <td>
                      <strong>{{ a.remainingDays }}</strong>
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="5" class="muted">{{ i18n.t('common.noData') }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <h3>Apply for leave</h3>
          <form (ngSubmit)="applyLeave()" class="form-grid leave-form">
            <label
              >Leave type
              <select name="myLeaveTypeId" [(ngModel)]="leaveTypeId" required>
                <option value="">Select leave type</option>
                @for (lt of p.leaveTypes || []; track lt.id) {
                  <option [value]="lt.id">{{ lt.name }} ({{ lt.code }})</option>
                }
              </select>
            </label>
            <label
              >Start date<input name="myLeaveStart" type="date" [(ngModel)]="leaveStart" required
            /></label>
            <label
              >End date<input name="myLeaveEnd" type="date" [(ngModel)]="leaveEnd" required
            /></label>
            <label
              >Reason<input
                name="myLeaveReason"
                [(ngModel)]="leaveReason"
                placeholder="Reason for leave"
            /></label>
            <div class="form-action"><button type="submit">Apply leave</button></div>
          </form>

          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Leave type</th>
                  <th>From</th>
                  <th>To</th>
                  <th>Days</th>
                  <th>Status</th>
                  <th>Reason</th>
                </tr>
              </thead>
              <tbody>
                @for (r of p.leaveRequests || []; track r.id) {
                  <tr>
                    <td>{{ r.leaveTypeName }}</td>
                    <td>{{ r.startDate }}</td>
                    <td>{{ r.endDate }}</td>
                    <td>{{ r.days }}</td>
                    <td>
                      <span
                        class="status-badge"
                        [class.status-active]="r.status === 'Approved'"
                        [class.status-suspended]="r.status === 'Pending'"
                        [class.status-failed]="r.status === 'Rejected'"
                        >{{ r.status }}</span
                      >
                    </td>
                    <td>{{ r.reason || '-' }}</td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="6" class="muted">{{ i18n.t('common.noData') }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="section-title-row">
            <h2>Team leave approvals</h2>
            <span class="muted">Leave requests from employees reporting to me</span>
          </div>
          <div class="form-grid">
            <label
              >Decision comment (optional)<input
                name="decisionComment"
                [(ngModel)]="decisionComment"
                placeholder="Note for audit history"
            /></label>
          </div>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Employee</th>
                  <th>Leave type</th>
                  <th>From</th>
                  <th>To</th>
                  <th>Days</th>
                  <th>Status</th>
                  <th>Reason</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (a of approvals(); track a.id) {
                  <tr>
                    <td>
                      <strong>{{ a.employeeName }}</strong>
                      <div class="muted">{{ a.employeeReference }}</div>
                    </td>
                    <td>
                      {{ a.leaveTypeName }} <span class="muted">({{ a.leaveTypeCode }})</span>
                    </td>
                    <td>{{ a.startDate }}</td>
                    <td>{{ a.endDate }}</td>
                    <td>{{ a.days }}</td>
                    <td>
                      <span
                        class="status-badge"
                        [class.status-active]="a.status === 'Approved'"
                        [class.status-suspended]="a.status === 'Pending'"
                        [class.status-failed]="a.status === 'Rejected'"
                        >{{ a.status }}</span
                      >
                    </td>
                    <td>{{ a.reason || '-' }}</td>
                    <td class="actions">
                      @if (a.status === 'Pending') {
                        <button type="button" class="secondary" (click)="reviewLeave(a, true)">
                          Approve
                        </button>
                        <button type="button" class="danger" (click)="reviewLeave(a, false)">
                          Reject
                        </button>
                      } @else {
                        <span class="muted">Processed</span>
                      }
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="8" class="muted">No leave requests from direct reports.</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <h2>Approval rules &amp; limits</h2>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Scope</th>
                  <th>Currency</th>
                  <th>Max amount</th>
                </tr>
              </thead>
              <tbody>
                @for (r of p.approvalRules || []; track r.id) {
                  <tr>
                    <td>{{ r.scope }}</td>
                    <td>{{ r.currency }}</td>
                    <td>{{ r.maxAmount }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          @if (!p.approvalRules?.length) {
            <p class="muted">No active approval limit assigned to your user, role or position.</p>
          }
        </section>
      } @else if (!loading()) {
        <p class="muted">{{ error() || i18n.t('common.noData') }}</p>
      }
    </div>
  `,
  styles: [
    `
      .workspace-page .section-head {
        align-items: flex-start;
      }
      .section-title-row {
        display: flex;
        justify-content: space-between;
        align-items: center;
        gap: 1rem;
        flex-wrap: wrap;
      }
      .workspace-kpis {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
        gap: 0.85rem;
        margin-bottom: 1rem;
      }
      .workspace-kpis .kpi {
        display: flex;
        flex-direction: column;
        justify-content: flex-start;
        gap: 0.35rem;
        min-width: 0;
      }
      .workspace-kpis .kpi-value {
        font-size: 1.1rem;
        line-height: 1.35;
        overflow-wrap: anywhere;
      }
      .detail-grid {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
        gap: 0.75rem 1rem;
        margin: 1rem 0;
      }
      .detail-item {
        display: flex;
        flex-direction: column;
        gap: 0.2rem;
        padding: 0.65rem 0.75rem;
        border: 1px solid var(--erp-border, #e2e8f0);
        border-radius: 8px;
        background: var(--erp-surface-alt, transparent);
      }
      .detail-label {
        font-size: 0.78rem;
        color: var(--erp-muted, #64748b);
        text-transform: uppercase;
        letter-spacing: 0.03em;
      }
      .detail-value {
        font-weight: 600;
        overflow-wrap: anywhere;
      }
      .chip-row {
        display: flex;
        flex-wrap: wrap;
        gap: 0.45rem;
      }
      .inline-control {
        display: flex;
        align-items: center;
        gap: 0.45rem;
        margin: 0;
        white-space: nowrap;
      }
      .leave-form {
        align-items: end;
      }
      .form-action {
        display: flex;
        align-items: end;
      }
      .form-action button {
        width: 100%;
        min-height: 2.4rem;
      }
      .group-row td {
        background: var(--erp-surface-alt, #f8fafc);
        font-size: 0.88rem;
      }
      .attendance-table td,
      .attendance-table th {
        vertical-align: middle;
      }
      .actions {
        display: flex;
        flex-wrap: wrap;
        gap: 0.45rem;
        align-items: center;
      }
      @media (max-width: 720px) {
        .section-title-row {
          align-items: flex-start;
        }
        .inline-control {
          white-space: normal;
        }
      }
    `,
  ],
})
export class MyWorkspaceComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly api = inject(ApiService);
  readonly profile = signal<any>(null);
  readonly approvals = signal<any[]>([]);
  readonly error = signal('');
  readonly message = signal('');
  readonly loading = signal(false);
  attendanceGroup = 'day';
  leaveTypeId = '';
  leaveStart = '';
  leaveEnd = '';
  leaveReason = '';
  decisionComment = '';

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.error.set('');
    this.loading.set(true);
    try {
      const [profile, approvals] = await Promise.all([
        this.api.getMyProfile<any>(),
        this.api.getMyLeaveApprovals<any[]>().catch(() => []),
      ]);
      this.profile.set(profile);
      this.approvals.set(Array.isArray(approvals) ? approvals : []);
      if (!this.leaveTypeId && profile?.leaveTypes?.length)
        this.leaveTypeId = profile.leaveTypes[0].id;
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
    }
  }

  roleCodes(): string {
    return (
      (this.profile()?.roles ?? [])
        .map((r: any) => r.roleCode)
        .filter(Boolean)
        .join(', ') || '-'
    );
  }

  formatDate(value: string | null | undefined): string {
    if (!value) return '-';
    return String(value).slice(0, 10);
  }

  attendanceGroups(): AttendanceGroup[] {
    const records = this.profile()?.attendance?.records ?? [];
    const groups = new Map<string, AttendanceGroup>();
    for (const row of records) {
      const date = String(row.date ?? '');
      let key = date;
      let label = date;
      if (this.attendanceGroup === 'month') {
        key = date.slice(0, 7);
        label = key;
      } else if (this.attendanceGroup === 'week') {
        const d = new Date(date + 'T00:00:00Z');
        if (!Number.isNaN(d.getTime())) {
          const start = new Date(Date.UTC(d.getUTCFullYear(), 0, 1));
          const dayOfYear = Math.floor((d.getTime() - start.getTime()) / 86400000) + 1;
          const week = Math.ceil(
            (dayOfYear + new Date(Date.UTC(d.getUTCFullYear(), 0, 1)).getUTCDay()) / 7,
          );
          key = `${d.getUTCFullYear()}-W${String(week).padStart(2, '0')}`;
          label = `Week ${key}`;
        }
      }
      if (!groups.has(key))
        groups.set(key, { key, label, rows: [], totalHours: 0, presentDays: 0 });
      const group = groups.get(key)!;
      group.rows.push(row);
      group.totalHours = Math.round((group.totalHours + Number(row.totalHours ?? 0)) * 100) / 100;
      if (row.status === 'Present') group.presentDays += 1;
    }
    return Array.from(groups.values());
  }

  async applyLeave(): Promise<void> {
    this.error.set('');
    this.message.set('');
    if (!this.leaveTypeId || !this.leaveStart || !this.leaveEnd) {
      this.error.set('Leave type, start date and end date are required.');
      return;
    }
    try {
      await this.api.postMyLeaveRequest({
        leaveTypeId: this.leaveTypeId,
        startDate: this.leaveStart,
        endDate: this.leaveEnd,
        reason: this.leaveReason || null,
      });
      this.message.set('Leave request submitted');
      this.leaveReason = '';
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async reviewLeave(approval: any, approve: boolean): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await this.api.postMyLeaveDecision(approval.id, approve, {
        comment: this.decisionComment || null,
      });
      this.message.set(
        `Leave request ${approve ? 'approved' : 'rejected'} for ${approval.employeeName}`,
      );
      this.decisionComment = '';
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
