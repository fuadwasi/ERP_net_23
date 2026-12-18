import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { I18nService } from './i18n.service';
import { OrganizationService } from './proxy/api/organization.service';
import { PlatformAdminService } from './proxy/api/platform-admin.service';

@Component({
  selector: 'app-user-profile',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>User Profile — {{ profile()?.user?.displayName || '...' }}</h1>
        <div class="actions">
          <a routerLink="/users"><button type="button" class="secondary">Back to users</button></a>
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
        <div class="kpi-grid">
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
            <div class="kpi-label">Role(s)</div>
            <div class="kpi-value">{{ roleCodes() }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Designation / Position</div>
            <div class="kpi-value">{{ p.organization.positionTitle || '-' }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Department / Unit</div>
            <div class="kpi-value">{{ p.organization.organizationUnitName || '-' }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Joining</div>
            <div class="kpi-value">{{ formatDate(p.organization.joiningDateUtc) }}</div>
          </article>
          <article class="kpi">
            <div class="kpi-label">Status / Membership</div>
            <div class="kpi-value">{{ p.user.status }} · {{ p.membership.status }}</div>
          </article>
        </div>

        <section class="card">
          <h2>Organization & hierarchy</h2>
          <div class="form-grid">
            <div>
              <strong>Unit:</strong> {{ p.organization.organizationUnitCode }} —
              {{ p.organization.organizationUnitName }} ({{ p.organization.organizationUnitType }})
            </div>
            <div>
              <strong>Position:</strong> {{ p.organization.positionTitle }} ({{
                p.organization.positionGrade || '—'
              }})
            </div>
            <div><strong>Effective from:</strong> {{ p.organization.effectiveFrom || '-' }}</div>
          </div>
          @if (p.organization.hierarchy?.length) {
            <h3>Higher organization hierarchy</h3>
            <div class="actions">
              @for (h of p.organization.hierarchy; track h.id) {
                <span class="status-badge status-enabled"
                  >{{ h.type }}: {{ h.code }} - {{ h.name }}</span
                >
              }
            </div>
          }
          <h3>Reporting / manager</h3>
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
                    <td>{{ m.name }} ({{ m.employeeReference }})</td>
                    <td>{{ m.email || '-' }}</td>
                    <td>{{ m.relationshipType }}</td>
                    <td>{{ m.positionTitle || '-' }}</td>
                    <td>{{ m.organizationUnit || '-' }}</td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="5" class="muted">
                      No active manager/reporting line. Assign one below.
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <h3>Assign department / position / manager</h3>
          <form (ngSubmit)="assignOrg()" class="form-grid">
            <label
              >Department / Unit
              <select name="orgUnitId" [(ngModel)]="orgUnitId" required>
                <option value="">Select unit</option>
                @for (u of p.organizationUnits; track u.id) {
                  <option [value]="u.id">{{ u.code }} - {{ u.name }} ({{ u.type }})</option>
                }
              </select>
            </label>
            <label
              >Position
              <select name="orgPositionId" [(ngModel)]="orgPositionId">
                <option value="">Select position</option>
                @for (pos of p.positions; track pos.id) {
                  <option [value]="pos.id">
                    {{ pos.code }} - {{ pos.title }} ({{ pos.grade || '-' }})
                  </option>
                }
              </select>
            </label>
            <label
              >Effective from<input
                name="orgEffectiveFrom"
                type="date"
                [(ngModel)]="orgEffectiveFrom"
                required
            /></label>
            <label>Reason<input name="orgReason" [(ngModel)]="orgReason" /></label>
            <div><button type="submit">Save assignment</button></div>
          </form>
          <form (ngSubmit)="assignManager()" class="form-grid">
            <label
              >Manager employee ref<input
                name="managerRef"
                [(ngModel)]="managerRef"
                placeholder="e.g. DEMO-MGR-001"
                required
            /></label>
            <label
              >Relationship
              <select name="managerType" [(ngModel)]="managerType">
                <option>Primary</option>
                <option>Secondary</option>
                <option>Matrix</option>
                <option>Acting</option>
                <option>Delegated</option>
              </select>
            </label>
            <label
              >Effective from<input
                name="managerFrom"
                type="date"
                [(ngModel)]="managerFrom"
                required
            /></label>
            <div><button type="submit">Add reporting line</button></div>
          </form>
          <h3>Assignment history</h3>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Effective from</th>
                  <th>Effective to</th>
                  <th>Unit</th>
                  <th>Position</th>
                  <th>Reason</th>
                </tr>
              </thead>
              <tbody>
                @for (a of p.assignmentHistory || []; track a.id) {
                  <tr>
                    <td>{{ a.effectiveFrom }}</td>
                    <td>{{ a.effectiveTo || 'Current' }}</td>
                    <td>{{ unitName(a.organizationUnitId) }}</td>
                    <td>{{ positionName(a.positionId) }}</td>
                    <td>{{ a.reason || '-' }}</td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="5" class="muted">{{ i18n.t('common.noData') }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <h2>Addresses</h2>
          <form (ngSubmit)="saveAddress()" class="form-grid">
            <label>Label<input name="upAddrLabel" [(ngModel)]="addrLabel" /></label>
            <label
              >Recipient<input name="upAddrRecipient" [(ngModel)]="addrRecipient" required
            /></label>
            <label>Phone<input name="upAddrPhone" [(ngModel)]="addrPhone" required /></label>
            <label
              >Address line 1<input name="upAddrLine1" [(ngModel)]="addrLine1" required
            /></label>
            <label>City<input name="upAddrCity" [(ngModel)]="addrCity" required /></label>
            <label
              >Country
              <select
                name="upAddrCountry"
                [(ngModel)]="addrCountryId"
                (ngModelChange)="loadStates($event)"
              >
                <option value="">Select country</option>
                @for (c of countries(); track c.id) {
                  <option [value]="c.id">{{ c.name }} ({{ c.code }})</option>
                }
              </select>
            </label>
            <label
              >District / State
              <select name="upAddrState" [(ngModel)]="addrStateId">
                <option value="">Select state</option>
                @for (s of states(); track s.id) {
                  <option [value]="s.id">{{ s.name }}</option>
                }
              </select>
            </label>
            <label>Postal code<input name="upAddrPostal" [(ngModel)]="addrPostal" /></label>
            <div><button type="submit">Save address</button></div>
          </form>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Label</th>
                  <th>Recipient</th>
                  <th>Phone</th>
                  <th>Address</th>
                  <th>City</th>
                  <th>Actions</th>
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
                    <td>
                      <button type="button" class="danger" (click)="deleteAddress(a)">
                        Delete
                      </button>
                    </td>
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
          <h2>Promotion & appraisal log</h2>
          <form (ngSubmit)="addCareer()" class="form-grid">
            <label
              >Type<select name="careerType" [(ngModel)]="careerType">
                <option>Promotion</option>
                <option>Appraisal</option>
                <option>Increment</option>
                <option>Training</option>
              </select></label
            >
            <label>Title<input name="careerTitle" [(ngModel)]="careerTitle" required /></label>
            <label
              >Effective date<input name="careerDate" type="date" [(ngModel)]="careerDate" required
            /></label>
            <label>Previous position<input name="careerPrev" [(ngModel)]="careerPrev" /></label>
            <label>New position<input name="careerNew" [(ngModel)]="careerNew" /></label>
            <label>Score / grade<input name="careerScore" [(ngModel)]="careerScore" /></label>
            <label
              >Details<input
                name="careerDetails"
                [(ngModel)]="careerDetails"
                placeholder="Notes / appraisal details"
            /></label>
            <div><button type="submit">Add career event</button></div>
          </form>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Date</th>
                  <th>Type</th>
                  <th>Title</th>
                  <th>Previous</th>
                  <th>New</th>
                  <th>Score</th>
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
          <div class="section-head" style="margin-top:0">
            <h2>Attendance log</h2>
            <label class="inline-control"
              >Group by
              <select name="upAttendanceGroup" [(ngModel)]="attendanceGroup">
                <option value="day">Day</option>
                <option value="week">Week</option>
                <option value="month">Month</option>
              </select>
            </label>
          </div>
          <form (ngSubmit)="addAttendance()" class="form-grid">
            <label>Date<input name="attDate" type="date" [(ngModel)]="attDate" required /></label>
            <label
              >Status<select name="attStatus" [(ngModel)]="attStatus">
                <option>Present</option>
                <option>Absent</option>
                <option>Leave</option>
                <option>Late</option>
                <option>Holiday</option>
              </select></label
            >
            <label
              >Work hours<input name="attHours" type="number" step="0.5" [(ngModel)]="attHours"
            /></label>
            <label>Note / remarks<input name="attNotes" [(ngModel)]="attNotes" /></label>
            <div><button type="submit">Add attendance</button></div>
          </form>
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
                        <strong>{{ g.label }}</strong> ? {{ g.rows.length }} day(s),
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
          <h2>Leave allocation & requests</h2>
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
                    <td>{{ a.leaveTypeName }} ({{ a.leaveTypeCode }})</td>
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
          <form (ngSubmit)="addLeaveRequest()" class="form-grid">
            <label
              >Leave type
              <select name="leaveTypeId" [(ngModel)]="leaveTypeId" required>
                <option value="">Select type</option>
                @for (lt of p.leaveTypes || []; track lt.id) {
                  <option [value]="lt.id">{{ lt.name }} ({{ lt.code }})</option>
                }
              </select>
            </label>
            <label
              >Start date<input name="leaveStart" type="date" [(ngModel)]="leaveStart" required
            /></label>
            <label
              >End date<input name="leaveEnd" type="date" [(ngModel)]="leaveEnd" required
            /></label>
            <label>Reason<input name="leaveReason" [(ngModel)]="leaveReason" /></label>
            <div><button type="submit">Apply leave</button></div>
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
          <h2>Approval rules & limits</h2>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Scope</th>
                  <th>Max amount</th>
                </tr>
              </thead>
              <tbody>
                @for (r of p.approvalRules || []; track r.id) {
                  <tr>
                    <td>{{ r.scope }}</td>
                    <td>{{ r.maxAmount }} {{ r.currency }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          @if (!p.approvalRules?.length) {
            <p class="muted">No active approval limit assigned to this user, role or position.</p>
          }
        </section>
      }
    </div>
  `,
  styles: [
    `
      :host .section-head {
        display: flex;
        justify-content: space-between;
        align-items: center;
        gap: 1rem;
        flex-wrap: wrap;
      }
      :host .kpi-grid {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
        gap: 0.85rem;
        margin-bottom: 1rem;
      }
      :host .kpi {
        display: flex;
        flex-direction: column;
        justify-content: flex-start;
        gap: 0.3rem;
        min-width: 0;
      }
      :host .kpi-label {
        font-size: 0.78rem;
        color: var(--erp-muted, #64748b);
        text-transform: uppercase;
        letter-spacing: 0.03em;
      }
      :host .kpi-value {
        font-size: 1.08rem;
        line-height: 1.35;
        font-weight: 600;
        overflow-wrap: anywhere;
      }
      :host .card h2 {
        display: flex;
        align-items: center;
        gap: 0.5rem;
      }
      :host .form-grid {
        align-items: end;
      }
      :host .form-grid > label {
        display: flex;
        flex-direction: column;
        gap: 0.3rem;
        min-width: 0;
      }
      :host .form-grid > div {
        display: flex;
        align-items: flex-end;
      }
      :host .actions {
        display: flex;
        flex-wrap: wrap;
        align-items: center;
        gap: 0.5rem;
      }
      :host .actions button,
      :host .form-grid button {
        white-space: nowrap;
      }
      :host .table-wrap {
        overflow-x: auto;
      }
      :host table td,
      :host table th {
        vertical-align: middle;
      }
      :host .group-row td {
        background: var(--erp-surface-alt, #f8fafc);
        font-size: 0.88rem;
      }
      :host .inline-control {
        display: flex;
        align-items: center;
        gap: 0.45rem;
        margin: 0;
        white-space: nowrap;
      }
      @media (max-width: 720px) {
        :host .section-head {
          align-items: flex-start;
        }
      }
    `,
  ],
})
export class UserProfileComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(PlatformAdminService);
  private readonly orgProxy = inject(OrganizationService);
  readonly error = signal('');
  readonly message = signal('');
  readonly profile = signal<any>(null);
  readonly countries = signal<any[]>([]);
  readonly states = signal<any[]>([]);
  userId = '';
  orgUnitId = '';
  orgPositionId = '';
  orgEffectiveFrom = '2026-01-01';
  orgReason = '';
  managerRef = '';
  managerType = 'Primary';
  managerFrom = '2026-01-01';
  addrLabel = 'Primary';
  addrRecipient = '';
  addrPhone = '';
  addrLine1 = '';
  addrCity = '';
  addrCountryId = '';
  addrStateId = '';
  addrPostal = '';
  careerType = 'Promotion';
  careerTitle = '';
  careerDate = '2026-01-01';
  careerPrev = '';
  careerNew = '';
  careerScore = '';
  careerDetails = '';
  attDate = '2026-01-01';
  attStatus = 'Present';
  attHours = 8;
  attNotes = '';
  attendanceGroup = 'day';
  leaveTypeId = '';
  leaveStart = '';
  leaveEnd = '';
  leaveReason = '';

  async ngOnInit(): Promise<void> {
    this.userId = this.route.snapshot.paramMap.get('id') ?? '';
    const countries: any = await firstValueFrom(this.api.getCountries()).catch(() => []);
    this.countries.set(Array.isArray(countries) ? countries : []);
    const bd = this.countries().find((c) => c.code === 'BD');
    if (bd) {
      this.addrCountryId = bd.id;
      await this.loadStates(bd.id);
    }
    await this.load();
  }

  roleCodes(): string {
    return (
      (this.profile()?.roles ?? [])
        .map((r: any) => r.roleCode)
        .filter(Boolean)
        .join(', ') || '-'
    );
  }
  formatDate(v: string | null | undefined): string {
    if (!v) return '-';
    return String(v).slice(0, 10);
  }
  unitName(id: string | null | undefined): string {
    return this.profile()?.organizationUnits?.find((u: any) => u.id === id)?.name ?? id ?? '-';
  }
  positionName(id: string | null | undefined): string {
    return this.profile()?.positions?.find((p: any) => p.id === id)?.title ?? id ?? '-';
  }

  async load(): Promise<void> {
    this.error.set('');
    try {
      const result = await firstValueFrom(this.api.getTenantUserProfile(this.userId));
      this.profile.set(result);
      if (!this.orgUnitId) this.orgUnitId = result?.organization?.organizationUnitId ?? '';
      if (!this.orgPositionId) this.orgPositionId = result?.organization?.positionId ?? '';
      if (!this.addrRecipient) {
        this.addrRecipient = result?.user?.displayName ?? '';
        this.addrPhone = result?.user?.phoneNumber ?? '';
      }
      if (!this.leaveTypeId) this.leaveTypeId = result?.leaveTypes?.[0]?.id ?? '';
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async loadStates(countryId: string): Promise<void> {
    if (!countryId) {
      this.states.set([]);
      return;
    }
    const states: any = await firstValueFrom(this.api.getStates(countryId)).catch(() => []);
    this.states.set(Array.isArray(states) ? states : []);
  }

  async assignOrg(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.orgProxy.postOrgTransfers({
          employeeReference: this.profile()?.organization?.employeeReference,
          employeeName: this.profile()?.user?.displayName,
          targetOrgUnitId: this.orgUnitId,
          positionId: this.orgPositionId || null,
          effectiveFrom: this.orgEffectiveFrom,
          reason: this.orgReason || null,
        }),
      );
      this.message.set('Department/position assignment saved');
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async assignManager(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.orgProxy.postOrgReporting({
          employeeReference: this.profile()?.organization?.employeeReference,
          managerEmployeeReference: this.managerRef,
          relationshipType: this.managerType,
          effectiveFrom: this.managerFrom,
          effectiveTo: null,
          isActing: false,
          isDelegated: false,
        }),
      );
      this.message.set('Reporting line saved');
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async saveAddress(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.api.saveTenantAddress({
          ownerType: 'User',
          ownerId: this.userId,
          label: this.addrLabel,
          recipientName: this.addrRecipient,
          phoneNumber: this.addrPhone,
          line1: this.addrLine1,
          city: this.addrCity,
          countryId: this.addrCountryId || null,
          stateProvinceId: this.addrStateId || null,
          postalCode: this.addrPostal || null,
          isDefault: true,
        }),
      );
      this.message.set('Address saved');
      this.addrLine1 = '';
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async deleteAddress(a: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(this.api.deleteTenantAddress(a.id));
      this.message.set('Address deleted');
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async addCareer(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.api.postUserCareerEvent(this.userId, {
          eventType: this.careerType,
          title: this.careerTitle,
          effectiveDate: this.careerDate,
          previousPosition: this.careerPrev || null,
          newPosition: this.careerNew || null,
          score: this.careerScore || null,
          details: JSON.stringify({ note: this.careerDetails }),
        }),
      );
      this.message.set('Career event added');
      this.careerTitle = '';
      this.careerDetails = '';
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  attendanceGroups(): any[] {
    const records = this.profile()?.attendance?.records ?? [];
    const groups = new Map<
      string,
      { key: string; label: string; rows: any[]; totalHours: number; presentDays: number }
    >();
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

  async addAttendance(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.api.postUserAttendance(this.userId, {
          workDate: this.attDate,
          status: this.attStatus,
          workHours: Number(this.attHours),
          notes: this.attNotes || null,
        }),
      );
      this.message.set('Attendance recorded');
      this.attNotes = '';
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async addLeaveRequest(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      await firstValueFrom(
        this.api.postUserLeaveRequest(this.userId, {
          leaveTypeId: this.leaveTypeId,
          startDate: this.leaveStart,
          endDate: this.leaveEnd,
          reason: this.leaveReason || null,
        }),
      );
      this.message.set('Leave request submitted');
      this.leaveReason = '';
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }
}
