import { Component, OnInit, inject, signal } from '@angular/core';
import { JsonPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';
import { PagerComponent } from './pager.component';
import { TableBarComponent } from './table-bar.component';
import { AuthService as AbpAuthService } from './proxy/api/auth.service';
import { AuditService } from './proxy/api/audit.service';
import { AuthorizationService } from './proxy/api/authorization.service';
import { BulkService } from './proxy/api/bulk.service';
import { CommunicationService } from './proxy/api/communication.service';
import { ConfigurationService } from './proxy/api/configuration.service';
import { DocumentsService } from './proxy/api/documents.service';
import { GovernanceService } from './proxy/api/governance.service';
import { IntegrationsService } from './proxy/api/integrations.service';
import { JobsService } from './proxy/api/jobs.service';
import { LegalService } from './proxy/api/legal.service';
import { LocalizationService } from './proxy/api/localization.service';
import { ModulesService } from './proxy/api/modules.service';
import { NumberingService } from './proxy/api/numbering.service';
import { OrganizationService } from './proxy/api/organization.service';
import { SecretsService } from './proxy/api/secrets.service';
import { SupportAccessService } from './proxy/api/support-access.service';
import { UsersService } from './proxy/api/users.service';
import { PlatformAdminService } from './proxy/api/platform-admin.service';
import { PagedApiService } from './paged-api.service';
import { WorkflowService } from './proxy/api/workflow.service';

@Component({
  selector: 'app-admin-section',
  imports: [FormsModule, PagerComponent, RouterLink, JsonPipe, TableBarComponent],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t(headingKey()) }}</h1>
        <button type="button" class="secondary" (click)="load()">
          {{ i18n.t('common.refresh') }}
        </button>
      </header>
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (message()) {
        <p class="success" role="status">{{ message() }}</p>
      }
      @if (loading()) {
        <p class="muted">{{ i18n.t('common.loading') }}</p>
      }

      @switch (section()) {
        @case ('users') {
          <section class="card">
            <h2>{{ i18n.t('nav.usersInvites') }}</h2>
            <form (ngSubmit)="applyUserSearch()" class="form-grid">
              <label
                >Search users<input
                  name="usersSearch"
                  [(ngModel)]="usersSearch"
                  placeholder="Name, email, employee ID, phone"
              /></label>
              <label
                >Status
                <select name="usersStatusFilter" [(ngModel)]="usersStatusFilter">
                  <option value="">All statuses</option>
                  <option>Active</option>
                  <option>Invited</option>
                  <option>TemporarilySuspended</option>
                  <option>Disabled</option>
                  <option>Terminated</option>
                </select>
              </label>
              <label
                >System role
                <select name="usersRoleFilter" [(ngModel)]="usersRoleFilter">
                  <option value="">All roles</option>
                  @for (r of rows('roleOptions'); track r.code) {
                    <option [value]="r.code">{{ r.code }}</option>
                  }
                </select>
              </label>
              <label
                >Department / Unit
                <select name="usersOrgUnitFilter" [(ngModel)]="usersOrgUnitFilter">
                  <option value="">All departments</option>
                  @for (u of rows('unitOptions'); track u.id) {
                    <option [value]="u.id">{{ u.code }} - {{ u.name }}</option>
                  }
                </select>
              </label>
              <label
                >Page size
                <select
                  name="usersPageSize"
                  [ngModel]="usersPageSize"
                  (ngModelChange)="changeUsersPageSize($event)"
                >
                  <option [ngValue]="10">10</option>
                  <option [ngValue]="20">20</option>
                  <option [ngValue]="50">50</option>
                </select>
              </label>
              <label
                >Sort by
                <select name="usersSortBy" [(ngModel)]="usersSortBy">
                  <option value="">Default</option>
                  <option value="displayName">Name</option>
                  <option value="email">Email</option>
                  <option value="userStatus">Status</option>
                  <option value="roleCodes">System role</option>
                  <option value="positionTitle">Designation</option>
                  <option value="organizationUnitName">Department</option>
                  <option value="joiningDateUtc">Joined date</option>
                  <option value="mfaEnabled">MFA</option>
                </select>
              </label>
              <label
                >Direction
                <select name="usersSortDir" [(ngModel)]="usersSortDir">
                  <option value="asc">ASC</option>
                  <option value="desc">DESC</option>
                </select>
              </label>
              <div><button type="submit">Search / Sort</button></div>
            </form>
            <form (ngSubmit)="inviteUser()">
              <div class="form-grid">
                <label
                  >{{ i18n.t('common.email')
                  }}<input name="inviteEmail" type="email" [(ngModel)]="inviteEmail"
                /></label>
                <label
                  >Employee ID<input name="inviteEmployeeId" [(ngModel)]="inviteEmployeeId"
                /></label>
                <label
                  >{{ i18n.t('common.role') }}
                  <select name="inviteRoleId" [(ngModel)]="inviteRoleId">
                    <option value="">{{ i18n.t('common.select') }}</option>
                    @for (r of rows('roleOptions'); track r.id) {
                      <option [value]="r.id">{{ r.code }}</option>
                    }
                  </select>
                </label>
                <label
                  >Department / Organization unit
                  <select name="inviteOrgUnitId" [(ngModel)]="inviteOrgUnitId">
                    <option value="">Select department/unit</option>
                    @for (u of rows('unitOptions'); track u.id) {
                      <option [value]="u.id">{{ u.code }} - {{ u.name }}</option>
                    }
                  </select>
                </label>
                <label
                  >Position
                  <select name="invitePositionId" [(ngModel)]="invitePositionId">
                    <option value="">Select position</option>
                    @for (p of rows('positionOptions'); track p.id) {
                      <option [value]="p.id">
                        {{ p.title }} ({{ unitLabel(p.organizationUnitId) }})
                      </option>
                    }
                  </select>
                </label>
                <label
                  >Data scope
                  <select name="inviteDataScope" [(ngModel)]="inviteDataScope">
                    @for (s of dataScopes; track s) {
                      <option [value]="s">{{ s }}</option>
                    }
                  </select>
                </label>
                <label
                  >Locale
                  <select name="inviteLocale" [(ngModel)]="inviteLocale">
                    <option value="en">en</option>
                    <option value="bn-BD">bn-BD</option>
                  </select>
                </label>
              </div>
              <button type="submit">Invite user</button>
            </form>
            <table>
              <thead>
                <tr>
                  <th>Email</th>
                  <th>Name</th>
                  <th>Phone</th>
                  <th>Employee ID</th>
                  <th>Role</th>
                  <th>Designation / Position</th>
                  <th>Department / Unit</th>
                  <th>Manager</th>
                  <th>Joined</th>
                  <th>Status</th>
                  <th>Membership</th>
                  <th>MFA</th>
                  <th>{{ i18n.t('common.actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (u of rows('users'); track u.id) {
                  <tr>
                    <td>{{ u.email }}</td>
                    <td>{{ u.displayName }}</td>
                    <td>{{ u.phoneNumber || '-' }}</td>
                    <td>{{ u.employeeId || u.employeeReference || '-' }}</td>
                    <td>{{ (u.roleCodes || []).join(', ') || '-' }}</td>
                    <td>{{ u.positionTitle || u.designation || '-' }}</td>
                    <td>{{ u.organizationUnitName || u.department || '-' }}</td>
                    <td>{{ u.managerName || u.managerEmployeeReference || '-' }}</td>
                    <td>{{ formatDate(u.joiningDateUtc) }}</td>
                    <td>
                      <span
                        class="status-badge"
                        [class.status-active]="u.userStatus === 'Active'"
                        [class.status-suspended]="u.userStatus === 'Suspended'"
                        >{{ u.userStatus }}</span
                      >
                    </td>
                    <td>{{ u.membershipStatus }}</td>
                    <td>{{ u.mfaEnabled ? 'Enabled' : 'Disabled' }}</td>
                    <td class="actions">
                      <a [routerLink]="['/users', u.id]"
                        ><button type="button" class="secondary">Profile</button></a
                      >
                      <button type="button" class="secondary" (click)="editTenantUser(u)">
                        Edit
                      </button>
                      <button type="button" class="secondary" (click)="toggleTenantUserMfa(u)">
                        {{ u.mfaEnabled ? 'Disable MFA' : 'Enable MFA' }}
                      </button>
                      @if (!isSelf(u)) {
                        <button
                          type="button"
                          class="secondary"
                          (click)="requestUserAction(u, 'suspend')"
                        >
                          Suspend
                        </button>
                        <button
                          type="button"
                          class="secondary"
                          (click)="requestUserAction(u, 'disable')"
                        >
                          Disable
                        </button>
                        <button
                          type="button"
                          class="secondary"
                          (click)="requestUserAction(u, 'reactivate')"
                        >
                          Reactivate
                        </button>
                        <button
                          type="button"
                          class="secondary"
                          (click)="requestUserAction(u, 'terminate')"
                        >
                          Terminate
                        </button>
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
            <app-pager
              [page]="usersPage()"
              [pageSize]="usersPageSize"
              [totalCount]="usersTotal()"
              (pageChange)="changeUsersPage($event)"
            />
            @if (pendingAction(); as pa) {
              <div class="card" style="background: var(--erp-surface-alt)">
                <h3>Confirm {{ pa.action }} for {{ pa.email }}</h3>
                <div class="form-grid">
                  <label
                    >Reason<input
                      name="actionReason"
                      [(ngModel)]="actionReason"
                      placeholder="Reason for audit trail"
                      required
                  /></label>
                  <div class="actions">
                    <button type="button" class="danger" (click)="confirmUserAction()">
                      Confirm {{ pa.action }}
                    </button>
                    <button type="button" class="secondary" (click)="pendingAction.set(null)">
                      Cancel
                    </button>
                  </div>
                </div>
              </div>
            }
            @if (editingUserId()) {
              <div class="card" style="background: var(--erp-surface-alt)">
                <h3>Edit user ? {{ tuEmail }}</h3>
                <form (ngSubmit)="saveTenantUser()" class="form-grid">
                  <label>Display name<input name="tuName" [(ngModel)]="tuName" required /></label>
                  <label
                    >Email<input name="tuEmail" type="email" [(ngModel)]="tuEmail" required
                  /></label>
                  <label
                    >Phone<input name="tuPhone" type="tel" [(ngModel)]="tuPhone" required
                  /></label>
                  <label>Employee ID<input name="tuEmployee" [(ngModel)]="tuEmployee" /></label>
                  <label>Preferred language<input name="tuLang" [(ngModel)]="tuLang" /></label>
                  <div class="actions">
                    <button type="submit">Save user</button>
                    <button type="button" class="secondary" (click)="editingUserId.set(null)">
                      Cancel
                    </button>
                  </div>
                </form>
                <form (ngSubmit)="resetTenantUserPassword()" class="form-grid">
                  <label
                    >New password<input
                      name="tuPassword"
                      type="password"
                      [(ngModel)]="tuPassword"
                      required
                  /></label>
                  <div><button type="submit" class="secondary">Reset password</button></div>
                </form>
              </div>
            }
            <h3>Pending invitations</h3>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Email / Employee</th>
                    <th>Role</th>
                    <th>Scope</th>
                    <th>Status</th>
                    <th>Expires</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (i of rows('invitations'); track i.id) {
                    <tr>
                      <td>{{ i.email || i.employeeId }}</td>
                      <td>{{ roleLabel(i.roleId) }}</td>
                      <td>{{ i.dataScope }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="i.status === 'Accepted'"
                          [class.status-pending]="i.status === 'Pending'"
                          >{{ i.isExpired ? 'Expired' : i.status }}</span
                        >
                      </td>
                      <td>{{ formatDate(i.expiresAtUtc) }}</td>
                      <td class="actions">
                        @if (i.status !== 'Accepted' && i.status !== 'Cancelled') {
                          <button type="button" class="secondary" (click)="resendInvitation(i.id)">
                            Resend
                          </button>
                          <button type="button" class="danger" (click)="cancelInvitation(i.id)">
                            Cancel
                          </button>
                        }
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
        }
        @case ('organization') {
          <section class="card">
            <h2>Organization units</h2>
            <form (ngSubmit)="createUnit()">
              <div class="form-grid">
                <label
                  >Type<select name="unitType" [(ngModel)]="unitType">
                    <option>BusinessUnit</option>
                    <option>Branch</option>
                    <option>Department</option>
                    <option>Team</option>
                  </select></label
                >
                <label>Code<input name="unitCode" [(ngModel)]="unitCode" required /></label>
                <label>Name<input name="unitName" [(ngModel)]="unitName" required /></label>
                <label
                  >Parent unit<select name="unitParentId" [(ngModel)]="unitParentId">
                    <option value="">—</option>
                    @for (u of rows('unitOptions'); track u.id) {
                      <option [value]="u.id">{{ u.code }} - {{ u.name }}</option>
                    }
                  </select></label
                >
              </div>
              <div class="actions">
                <button type="submit">{{ editingUnitId ? 'Update unit' : 'Create unit' }}</button>
                @if (editingUnitId) {
                  <button type="button" class="secondary" (click)="cancelEditUnit()">Cancel</button>
                }
              </div>
            </form>
            <h3>Organization hierarchy</h3>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Hierarchy</th>
                    <th>Code</th>
                    <th>Name</th>
                    <th>Type</th>
                    <th>Parent</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (u of hierarchyUnits(); track u.id) {
                    <tr>
                      <td>
                        {{ u.indent }}<span class="muted">{{ u.branch }}</span>
                      </td>
                      <td>{{ u.code }}</td>
                      <td>{{ u.name }}</td>
                      <td>{{ u.type }}</td>
                      <td>{{ unitLabel(u.parentId) }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="editUnit(u)">Edit</button
                        ><button type="button" class="danger" (click)="deleteUnit(u.id)">
                          Delete
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
              <app-table-bar
                tableKey="units"
                label="Organization units"
                [search]="searchOf('units')"
                [sortBy]="sortByOf('units')"
                [sortDir]="sortDirOf('units')"
                [sortFields]="sortFields('units')"
                [page]="pageOf('units')"
                [pageSize]="pageSizeOf('units')"
                [totalCount]="totalOf('units')"
                (searchChange)="setSearchDraft('units', $event)"
                (searchApply)="applyTableSearch('units')"
                (sortByChange)="setSortBy('units', $event)"
                (sortDirToggle)="toggleSortDir('units')"
                (pageSizeChange)="changeTableSize('units', $event)"
                (pageChange)="changeTablePage('units', $event)"
              />
            </div>
          </section>
          <section class="card">
            <h2>Positions</h2>
            <form (ngSubmit)="createPosition()">
              <div class="form-grid">
                <label>Code<input name="posCode" [(ngModel)]="posCode" /></label>
                <label>Title<input name="posTitle" [(ngModel)]="posTitle" /></label>
                <label>Grade<input name="posGrade" [(ngModel)]="posGrade" /></label>
                <label
                  >Unit<select name="posUnitId" [(ngModel)]="posUnitId">
                    <option value="">—</option>
                    @for (u of rows('unitOptions'); track u.id) {
                      <option [value]="u.id">{{ u.code }}</option>
                    }
                  </select></label
                >
              </div>
              <div class="actions">
                <button type="submit">
                  {{ editingPositionId ? 'Update position' : 'Create position' }}
                </button>
                @if (editingPositionId) {
                  <button type="button" class="secondary" (click)="cancelEditPosition()">
                    Cancel
                  </button>
                }
              </div>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Code</th>
                    <th>Title</th>
                    <th>Grade</th>
                    <th>Unit</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (p of rows('positions'); track p.id) {
                    <tr>
                      <td>{{ p.code }}</td>
                      <td>{{ p.title }}</td>
                      <td>{{ p.grade }}</td>
                      <td>{{ unitLabel(p.organizationUnitId) }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="editPosition(p)">
                          Edit</button
                        ><button type="button" class="danger" (click)="deletePosition(p.id)">
                          Delete
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="positions"
              label="Positions"
              [search]="searchOf('positions')"
              [sortBy]="sortByOf('positions')"
              [sortDir]="sortDirOf('positions')"
              [sortFields]="sortFields('positions')"
              [page]="pageOf('positions')"
              [pageSize]="pageSizeOf('positions')"
              [totalCount]="totalOf('positions')"
              (searchChange)="setSearchDraft('positions', $event)"
              (searchApply)="applyTableSearch('positions')"
              (sortByChange)="setSortBy('positions', $event)"
              (sortDirToggle)="toggleSortDir('positions')"
              (pageSizeChange)="changeTableSize('positions', $event)"
              (pageChange)="changeTablePage('positions', $event)"
            />
          </section>
          <section class="card">
            <h2>Effective-dated transfer & reporting</h2>
            <form (ngSubmit)="createTransfer()">
              <div class="form-grid">
                <label
                  >User / Employee<select
                    name="transferEmpRef"
                    [(ngModel)]="transferEmpRef"
                    (ngModelChange)="onTransferUserChange($event)"
                  >
                    <option value="">Select user</option>
                    @for (u of rows('userOptions'); track u.id) {
                      <option [value]="u.employeeId || u.employeeReference || u.id">
                        {{ u.displayName }} ({{ u.email }}) -
                        {{ u.employeeId || u.employeeReference || 'no ref' }}
                      </option>
                    }
                  </select></label
                >
                <label
                  >Employee name<input name="transferEmpName" [(ngModel)]="transferEmpName"
                /></label>
                <label
                  >Target unit<select name="transferUnitId" [(ngModel)]="transferUnitId">
                    <option value="">—</option>
                    @for (u of rows('unitOptions'); track u.id) {
                      <option [value]="u.id">{{ u.code }} - {{ u.name }}</option>
                    }
                  </select></label
                >
                <label
                  >Position<select name="transferPositionId" [(ngModel)]="transferPositionId">
                    <option value="">-</option>
                    @for (p of rows('positionOptions'); track p.id) {
                      <option [value]="p.id">
                        {{ p.title }} ({{ unitLabel(p.organizationUnitId) }})
                      </option>
                    }
                  </select></label
                >
                <label
                  >Effective from<input name="transferDate" type="date" [(ngModel)]="transferDate"
                /></label>
                <label>Reason<input name="transferReason" [(ngModel)]="transferReason" /></label>
              </div>
              <button type="submit">Transfer</button>
            </form>
            <h3>Employee assignment history & reporting lookup</h3>
            <form (ngSubmit)="lookupOrgHistory()" class="form-grid">
              <label>Employee ref<input name="orgLookupRef" [(ngModel)]="orgLookupRef" /></label>
              <label
                >As of date<input name="orgLookupAsOf" type="date" [(ngModel)]="orgLookupAsOf"
              /></label>
              <div><button type="submit">View history & reporting</button></div>
            </form>
            @if (
              rows('orgHistory').length ||
              rows('orgReporting').length ||
              rows('orgAssignment').length
            ) {
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Type</th>
                      <th>Unit</th>
                      <th>Position</th>
                      <th>From</th>
                      <th>To</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (a of rows('orgAssignment'); track a.id) {
                      <tr>
                        <td>As of {{ orgLookupAsOf }}</td>
                        <td>{{ unitLabel(a.organizationUnitId) }}</td>
                        <td>{{ positionLabel(a.positionId) }}</td>
                        <td>{{ a.effectiveFrom }}</td>
                        <td>{{ a.effectiveTo || 'Current' }}</td>
                      </tr>
                    }
                    @for (a of rows('orgHistory'); track a.id) {
                      <tr>
                        <td>History</td>
                        <td>{{ unitLabel(a.organizationUnitId) }}</td>
                        <td>{{ positionLabel(a.positionId) }}</td>
                        <td>{{ a.effectiveFrom }}</td>
                        <td>{{ a.effectiveTo || 'Current' }}</td>
                      </tr>
                    }
                    @for (r of rows('orgReporting'); track r.id) {
                      <tr>
                        <td>Reporting: {{ r.relationshipType }}</td>
                        <td colspan="4">
                          Manager: {{ r.managerEmployeeReference }} - From {{ r.effectiveFrom }} to
                          {{ r.effectiveTo || 'Current' }}
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
            <form (ngSubmit)="createReporting()">
              <div class="form-grid">
                <label>Employee ref<input name="reportEmpRef" [(ngModel)]="reportEmpRef" /></label>
                <label>Manager ref<input name="reportMgrRef" [(ngModel)]="reportMgrRef" /></label>
                <label
                  >Type<select name="reportType" [(ngModel)]="reportType">
                    <option>Primary</option>
                    <option>Secondary</option>
                    <option>Matrix</option>
                  </select></label
                >
                <label>From<input name="reportFrom" type="date" [(ngModel)]="reportFrom" /></label>
                <label>To<input name="reportTo" type="date" [(ngModel)]="reportTo" /></label>
                <label class="check"
                  ><input type="checkbox" name="reportActing" [(ngModel)]="reportActing" />
                  Acting</label
                >
                <label class="check"
                  ><input type="checkbox" name="reportDelegated" [(ngModel)]="reportDelegated" />
                  Delegated</label
                >
              </div>
              <button type="submit">Add reporting line</button>
            </form>
            <h3>Reporting lines</h3>
            <div class="form-grid">
              <label
                >End date for selected reporting line<input
                  name="reportingEndDate"
                  type="date"
                  [(ngModel)]="reportingEndDate"
              /></label>
            </div>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Employee ref</th>
                    <th>Manager ref</th>
                    <th>Type</th>
                    <th>Effective from</th>
                    <th>Effective to</th>
                    <th>Flags</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (r of rows('reporting'); track r.id) {
                    <tr>
                      <td>{{ r.employeeReference }}</td>
                      <td>{{ r.managerEmployeeReference }}</td>
                      <td>{{ r.relationshipType }}</td>
                      <td>{{ r.effectiveFrom }}</td>
                      <td>{{ r.effectiveTo || 'Current' }}</td>
                      <td>
                        {{ r.isActing ? 'Acting ' : '' }}{{ r.isDelegated ? 'Delegated' : '' }}
                      </td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="endReporting(r)">
                          End</button
                        ><button type="button" class="danger" (click)="deleteReporting(r.id)">
                          Delete
                        </button>
                      </td>
                    </tr>
                  } @empty {
                    <tr>
                      <td colspan="7" class="muted">{{ i18n.t('common.noData') }}</td>
                    </tr>
                  }
                </tbody>
              </table>
              <app-table-bar
                tableKey="reporting"
                label="Reporting lines"
                [search]="searchOf('reporting')"
                [sortBy]="sortByOf('reporting')"
                [sortDir]="sortDirOf('reporting')"
                [sortFields]="sortFields('reporting')"
                [page]="pageOf('reporting')"
                [pageSize]="pageSizeOf('reporting')"
                [totalCount]="totalOf('reporting')"
                (searchChange)="setSearchDraft('reporting', $event)"
                (searchApply)="applyTableSearch('reporting')"
                (sortByChange)="setSortBy('reporting', $event)"
                (sortDirToggle)="toggleSortDir('reporting')"
                (pageSizeChange)="changeTableSize('reporting', $event)"
                (pageChange)="changeTablePage('reporting', $event)"
              />
            </div>
          </section>
        }
        @case ('roles') {
          <section class="card">
            <h2>{{ i18n.t('nav.roles') }}</h2>
            <form (ngSubmit)="createRole()">
              <div class="form-grid">
                <label
                  >Code<input name="roleCode" [(ngModel)]="roleCode" [disabled]="!!editingRoleId"
                /></label>
                <label>Name<input name="roleName" [(ngModel)]="roleName" /></label>
              </div>
              <h3>Permissions catalog</h3>
              <div class="form-grid">
                @for (perm of rows('permissions'); track perm.code) {
                  <label class="check"
                    ><input
                      type="checkbox"
                      [name]="'perm-' + perm.code"
                      [checked]="selectedPermissions.includes(perm.code)"
                      (change)="togglePermission(perm.code, $event)"
                    />
                    <span>{{ perm.code }}</span></label
                  >
                }
              </div>
              <div class="actions">
                <button type="submit">{{ editingRoleId ? 'Update role' : 'Create role' }}</button>
                @if (editingRoleId) {
                  <button type="button" class="secondary" (click)="cancelEditRole()">Cancel</button>
                }
              </div>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Code</th>
                    <th>Name</th>
                    <th>System</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (r of rows('roles'); track r.id) {
                    <tr>
                      <td>{{ r.code }}</td>
                      <td>{{ r.name }}</td>
                      <td>{{ r.isSystem }}</td>
                      <td class="actions">
                        @if (!r.isSystem) {
                          <button type="button" class="secondary" (click)="editRole(r)">
                            Edit
                          </button>
                          <button type="button" class="danger" (click)="deleteRole(r)">
                            Delete
                          </button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="roles"
              label="Roles"
              [search]="searchOf('roles')"
              [sortBy]="sortByOf('roles')"
              [sortDir]="sortDirOf('roles')"
              [sortFields]="sortFields('roles')"
              [page]="pageOf('roles')"
              [pageSize]="pageSizeOf('roles')"
              [totalCount]="totalOf('roles')"
              (searchChange)="setSearchDraft('roles', $event)"
              (searchApply)="applyTableSearch('roles')"
              (sortByChange)="setSortBy('roles', $event)"
              (sortDirToggle)="toggleSortDir('roles')"
              (pageSizeChange)="changeTableSize('roles', $event)"
              (pageChange)="changeTablePage('roles', $event)"
            />
          </section>
          <section class="card">
            <h2>Assignments, approval limits & delegations</h2>
            <form (ngSubmit)="assignRole()">
              <div class="form-grid">
                <label
                  >User<select name="assignMembershipId" [(ngModel)]="assignMembershipId">
                    <option value="">Select user</option>
                    @for (u of rows('userOptions'); track u.membershipId) {
                      <option [value]="u.membershipId">{{ u.displayName }} ({{ u.email }})</option>
                    }
                  </select></label
                >
                <label
                  >Role<select name="assignRoleId" [(ngModel)]="assignRoleId">
                    <option value="">—</option>
                    @for (r of rows('roleOptions'); track r.id) {
                      <option [value]="r.id">{{ r.code }}</option>
                    }
                  </select></label
                >
                <label
                  >Data scope<select name="assignDataScope" [(ngModel)]="assignDataScope">
                    @for (s of dataScopes; track s) {
                      <option [value]="s">{{ s }}</option>
                    }
                  </select></label
                >
                <label
                  >Org unit<select name="assignOrgUnitId" [(ngModel)]="assignOrgUnitId">
                    <option value="">—</option>
                    @for (u of rows('unitOptions'); track u.id) {
                      <option [value]="u.id">{{ u.code }}</option>
                    }
                  </select></label
                >
              </div>
              <button type="submit">Assign role</button>
            </form>
            <form (ngSubmit)="createLimit()">
              <div class="form-grid">
                <label
                  >Role<select name="limitRoleId" [(ngModel)]="limitRoleId">
                    <option value="">—</option>
                    @for (r of rows('roleOptions'); track r.id) {
                      <option [value]="r.id">{{ r.code }}</option>
                    }
                  </select></label
                >
                <label
                  >Position<select name="limitPositionId" [(ngModel)]="limitPositionId">
                    <option value="">-</option>
                    @for (p of rows('positionOptions'); track p.id) {
                      <option [value]="p.id">{{ p.title }}</option>
                    }
                  </select></label
                >
                <label
                  >User<select name="limitUserId" [(ngModel)]="limitUserId">
                    <option value="">-</option>
                    @for (u of rows('userOptions'); track u.id) {
                      <option [value]="u.id">{{ u.displayName }} ({{ u.email }})</option>
                    }
                  </select></label
                >
                <label
                  >Max amount<input
                    name="limitMaxAmount"
                    type="number"
                    [(ngModel)]="limitMaxAmount"
                /></label>
                <label>Currency<input name="limitCurrency" [(ngModel)]="limitCurrency" /></label>
              </div>
              <div class="actions">
                <button type="submit">
                  {{ editingLimitId ? 'Update approval limit' : 'Create approval limit' }}
                </button>
                @if (editingLimitId) {
                  <button type="button" class="secondary" (click)="cancelEditLimit()">
                    Cancel
                  </button>
                }
              </div>
            </form>
            <form (ngSubmit)="createDelegation()">
              <div class="form-grid">
                <label
                  >Delegator<select
                    name="delegatorMembershipId"
                    [(ngModel)]="delegatorMembershipId"
                  >
                    <option value="">Select user</option>
                    @for (u of rows('userOptions'); track u.membershipId) {
                      <option [value]="u.membershipId">{{ u.displayName }} ({{ u.email }})</option>
                    }
                  </select></label
                >
                <label
                  >Delegate<select name="delegateMembershipId" [(ngModel)]="delegateMembershipId">
                    <option value="">Select user</option>
                    @for (u of rows('userOptions'); track u.membershipId) {
                      <option [value]="u.membershipId">{{ u.displayName }} ({{ u.email }})</option>
                    }
                  </select></label
                >
                <label
                  >Starts<input
                    name="delegationStart"
                    type="datetime-local"
                    [(ngModel)]="delegationStart"
                /></label>
                <label
                  >Ends<input
                    name="delegationEnd"
                    type="datetime-local"
                    [(ngModel)]="delegationEnd"
                /></label>
              </div>
              <div class="actions">
                <button type="submit">
                  {{ editingDelegationId ? 'Update delegation' : 'Create delegation' }}
                </button>
                @if (editingDelegationId) {
                  <button type="button" class="secondary" (click)="cancelEditDelegation()">
                    Cancel
                  </button>
                }
              </div>
            </form>
            <h3>Role assignments</h3>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>User</th>
                    <th>Role</th>
                    <th>Scope</th>
                    <th>Unit</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (a of rows('assignments'); track a.id) {
                    <tr>
                      <td>{{ userByMembership(a.membershipId) }}</td>
                      <td>{{ roleLabel(a.roleId) }}</td>
                      <td>{{ a.dataScope }}</td>
                      <td>{{ unitLabel(a.orgUnitId) }}</td>
                      <td>
                        <button type="button" class="danger" (click)="removeAssignment(a.id)">
                          Remove
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="assignments"
              label="Role assignments"
              [search]="searchOf('assignments')"
              [sortBy]="sortByOf('assignments')"
              [sortDir]="sortDirOf('assignments')"
              [sortFields]="sortFields('assignments')"
              [page]="pageOf('assignments')"
              [pageSize]="pageSizeOf('assignments')"
              [totalCount]="totalOf('assignments')"
              (searchChange)="setSearchDraft('assignments', $event)"
              (searchApply)="applyTableSearch('assignments')"
              (sortByChange)="setSortBy('assignments', $event)"
              (sortDirToggle)="toggleSortDir('assignments')"
              (pageSizeChange)="changeTableSize('assignments', $event)"
              (pageChange)="changeTablePage('assignments', $event)"
            />
            <h3>Approval limits</h3>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Scope / target</th>
                    <th>Currency</th>
                    <th>Max amount</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (l of rows('limits'); track l.id) {
                    <tr>
                      <td>{{ limitTarget(l) }}</td>
                      <td>{{ l.currency }}</td>
                      <td>{{ l.maxAmount }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="editLimit(l)">Edit</button
                        ><button type="button" class="danger" (click)="deleteLimit(l.id)">
                          Delete
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="limits"
              label="Approval limits"
              [search]="searchOf('limits')"
              [sortBy]="sortByOf('limits')"
              [sortDir]="sortDirOf('limits')"
              [sortFields]="sortFields('limits')"
              [page]="pageOf('limits')"
              [pageSize]="pageSizeOf('limits')"
              [totalCount]="totalOf('limits')"
              (searchChange)="setSearchDraft('limits', $event)"
              (searchApply)="applyTableSearch('limits')"
              (sortByChange)="setSortBy('limits', $event)"
              (sortDirToggle)="toggleSortDir('limits')"
              (pageSizeChange)="changeTableSize('limits', $event)"
              (pageChange)="changeTablePage('limits', $event)"
            />
            <h3>Delegations</h3>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Delegator</th>
                    <th>Delegate</th>
                    <th>Starts</th>
                    <th>Ends</th>
                    <th>Status</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (d of rows('delegations'); track d.id) {
                    <tr>
                      <td>{{ userByMembership(d.delegatorMembershipId) }}</td>
                      <td>{{ userByMembership(d.delegateMembershipId) }}</td>
                      <td>{{ d.startsAtUtc }}</td>
                      <td>{{ d.endsAtUtc }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="d.isActive"
                          [class.status-inactive]="!d.isActive"
                          >{{ d.isActive ? 'Active' : 'Inactive' }}</span
                        >
                      </td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="editDelegation(d)">
                          Edit
                        </button>
                        @if (d.isActive) {
                          <button type="button" class="danger" (click)="revokeDelegation(d.id)">
                            Revoke
                          </button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="delegations"
              label="Delegations"
              [search]="searchOf('delegations')"
              [sortBy]="sortByOf('delegations')"
              [sortDir]="sortDirOf('delegations')"
              [sortFields]="sortFields('delegations')"
              [page]="pageOf('delegations')"
              [pageSize]="pageSizeOf('delegations')"
              [totalCount]="totalOf('delegations')"
              (searchChange)="setSearchDraft('delegations', $event)"
              (searchApply)="applyTableSearch('delegations')"
              (sortByChange)="setSortBy('delegations', $event)"
              (sortDirToggle)="toggleSortDir('delegations')"
              (pageSizeChange)="changeTableSize('delegations', $event)"
              (pageChange)="changeTablePage('delegations', $event)"
            />
            <h3>ABAC data access policies</h3>
            <form (ngSubmit)="createDataPolicy()">
              <div class="form-grid">
                <label
                  >Resource type<input
                    name="policyResourceType"
                    [(ngModel)]="policyResourceType"
                    required
                /></label>
                <label
                  >Data scope<select name="policyDataScope" [(ngModel)]="policyDataScope">
                    @for (s of dataScopes; track s) {
                      <option [value]="s">{{ s }}</option>
                    }
                  </select></label
                >
                <label
                  >Role<select name="policyRoleId" [(ngModel)]="policyRoleId">
                    <option value="">-</option>
                    @for (r of rows('roleOptions'); track r.id) {
                      <option [value]="r.id">{{ r.code }}</option>
                    }
                  </select></label
                >
                <label
                  >User<select name="policyMembershipId" [(ngModel)]="policyMembershipId">
                    <option value="">-</option>
                    @for (u of rows('userOptions'); track u.membershipId) {
                      <option [value]="u.membershipId">{{ u.displayName }} ({{ u.email }})</option>
                    }
                  </select></label
                >
                <label
                  >Conditions JSON<input
                    name="policyConditionsJson"
                    [(ngModel)]="policyConditionsJson"
                /></label>
              </div>
              <div class="actions">
                <button type="submit">
                  {{ editingPolicyId ? 'Update data access policy' : 'Create data access policy' }}
                </button>
                @if (editingPolicyId) {
                  <button type="button" class="secondary" (click)="cancelEditPolicy()">
                    Cancel
                  </button>
                }
              </div>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Resource</th>
                    <th>Scope</th>
                    <th>Role</th>
                    <th>User</th>
                    <th>Conditions</th>
                    <th>Active</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (p of rows('policies'); track p.id) {
                    <tr>
                      <td>{{ p.resourceType }}</td>
                      <td>{{ p.dataScope }}</td>
                      <td>{{ p.roleId ? roleLabel(p.roleId) : '-' }}</td>
                      <td>{{ p.membershipId ? userByMembership(p.membershipId) : '-' }}</td>
                      <td>{{ p.conditionsJson }}</td>
                      <td>{{ p.isActive }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="editPolicy(p)">Edit</button
                        ><button type="button" class="danger" (click)="deletePolicy(p.id)">
                          Delete
                        </button>
                      </td>
                    </tr>
                  }
                  @if (!rows('policies').length) {
                    <tr>
                      <td colspan="7" class="muted">{{ i18n.t('common.noData') }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="policies"
              label="Data access policies"
              [search]="searchOf('policies')"
              [sortBy]="sortByOf('policies')"
              [sortDir]="sortDirOf('policies')"
              [sortFields]="sortFields('policies')"
              [page]="pageOf('policies')"
              [pageSize]="pageSizeOf('policies')"
              [totalCount]="totalOf('policies')"
              (searchChange)="setSearchDraft('policies', $event)"
              (searchApply)="applyTableSearch('policies')"
              (sortByChange)="setSortBy('policies', $event)"
              (sortDirToggle)="toggleSortDir('policies')"
              (pageSizeChange)="changeTableSize('policies', $event)"
              (pageChange)="changeTablePage('policies', $event)"
            />
          </section>
        }
        @case ('configuration') {
          <section class="card">
            <h2>{{ i18n.t('nav.configuration') }}</h2>
            <form (ngSubmit)="saveConfig()">
              <div class="form-grid">
                <label>Key<input name="configKey" [(ngModel)]="configKey" /></label>
                <label
                  >Scope<select name="configScope" [(ngModel)]="configScope">
                    <option>Tenant</option>
                    <option>Branch</option>
                    <option>Module</option>
                    <option>User</option>
                  </select></label
                >
                <label
                  >Scope reference<input name="configScopeRef" [(ngModel)]="configScopeRef"
                /></label>
                <label>Value<input name="configValue" [(ngModel)]="configValue" /></label>
                <label
                  >Effective from<input
                    name="configEffective"
                    type="datetime-local"
                    [(ngModel)]="configEffective"
                /></label>
              </div>
              <button type="submit">Save configuration</button>
            </form>
            <div class="form-grid">
              <label
                >Resolve key<select name="configResolveKey" [(ngModel)]="configResolveKey">
                  <option value="">Select key</option>
                  @for (d of rows('definitions'); track d.key) {
                    <option [value]="d.key">{{ d.key }}</option>
                  }
                </select></label
              >
              <label
                >Branch<input name="configResolveBranch" [(ngModel)]="configResolveBranch"
              /></label>
              <label
                >Module<input name="configResolveModule" [(ngModel)]="configResolveModule"
              /></label>
              <div>
                <button type="button" class="secondary" (click)="resolveConfig()">
                  Resolve effective value
                </button>
              </div>
            </div>
            @if (configResolveResult(); as r) {
              <p class="success">
                Resolved: {{ r.key }} = <strong>{{ r.value }}</strong> (source {{ r.sourceScope }},
                version {{ r.version }})
              </p>
            }
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Key</th>
                    <th>Default</th>
                    <th>Allowed scopes</th>
                    <th>Overridable</th>
                    <th>Minimum</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (d of rows('definitions'); track d.key) {
                    <tr>
                      <td>{{ d.key }}</td>
                      <td>{{ d.defaultValue }}</td>
                      <td>{{ d.allowedScopesCsv }}</td>
                      <td>{{ d.isOverridable }}</td>
                      <td>{{ d.isMandatoryMinimum }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="configKey = d.key">
                          Use</button
                        ><button type="button" class="secondary" (click)="loadConfigHistory(d.key)">
                          History
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
              <app-table-bar
                tableKey="definitions"
                label="Configuration definitions"
                [search]="searchOf('definitions')"
                [sortBy]="sortByOf('definitions')"
                [sortDir]="sortDirOf('definitions')"
                [sortFields]="sortFields('definitions')"
                [page]="pageOf('definitions')"
                [pageSize]="pageSizeOf('definitions')"
                [totalCount]="totalOf('definitions')"
                (searchChange)="setSearchDraft('definitions', $event)"
                (searchApply)="applyTableSearch('definitions')"
                (sortByChange)="setSortBy('definitions', $event)"
                (sortDirToggle)="toggleSortDir('definitions')"
                (pageSizeChange)="changeTableSize('definitions', $event)"
                (pageChange)="changeTablePage('definitions', $event)"
              />
            </div>
            @if (configHistory().length) {
              <h3>Configuration history ? {{ configHistoryKey }}</h3>
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Scope</th>
                      <th>Reference</th>
                      <th>Value</th>
                      <th>Version</th>
                      <th>Effective from</th>
                      <th>Effective to</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (h of configHistory(); track h.id) {
                      <tr>
                        <td>{{ h.scope }}</td>
                        <td>{{ h.scopeReference }}</td>
                        <td>{{ h.value }}</td>
                        <td>{{ h.version }}</td>
                        <td>{{ h.effectiveFromUtc }}</td>
                        <td>{{ h.effectiveToUtc || 'Current' }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
            <h3>Custom configuration definition</h3>
            <form (ngSubmit)="createConfigDefinition()" class="form-grid">
              <label>Key<input name="configDefKey" [(ngModel)]="configDefKey" required /></label>
              <label
                >Display name key<input
                  name="configDefNameKey"
                  [(ngModel)]="configDefNameKey"
                  required
              /></label>
              <label
                >Data type<select name="configDefType" [(ngModel)]="configDefType">
                  <option>string</option>
                  <option>int</option>
                  <option>decimal</option>
                  <option>bool</option>
                </select></label
              >
              <label
                >Default value<input name="configDefDefault" [(ngModel)]="configDefDefault"
              /></label>
              <label
                >Allowed scopes<input
                  name="configDefAllowedScopes"
                  [(ngModel)]="configDefAllowedScopes"
              /></label>
              <label
                >Validation pattern<input name="configDefPattern" [(ngModel)]="configDefPattern"
              /></label>
              <label
                >Sensitivity<select name="configDefSensitivity" [(ngModel)]="configDefSensitivity">
                  <option>Public</option>
                  <option>Sensitive</option>
                  <option>Secret</option>
                </select></label
              >
              <label class="check"
                ><input
                  type="checkbox"
                  name="configDefOverridable"
                  [(ngModel)]="configDefOverridable"
                />
                Overridable</label
              >
              <label class="check"
                ><input
                  type="checkbox"
                  name="configDefMandatory"
                  [(ngModel)]="configDefMandatory"
                />
                Mandatory minimum</label
              >
              <div><button type="submit">Create definition</button></div>
            </form>
          </section>
          <section class="card">
            <h2>Secrets</h2>
            <form (ngSubmit)="saveSecret()">
              <div class="form-grid">
                <label>Name<input name="secretName" [(ngModel)]="secretName" /></label>
                <label
                  >Provider key<input name="secretProviderKey" [(ngModel)]="secretProviderKey"
                /></label>
                <label
                  >Value<input name="secretValue" type="password" [(ngModel)]="secretValue"
                /></label>
              </div>
              <button type="submit">Save secret</button>
            </form>
            <form (ngSubmit)="rotateSecret()">
              <div class="form-grid">
                <label
                  >Secret<select name="rotateSecretId" [(ngModel)]="rotateSecretId">
                    <option value="">—</option>
                    @for (x of rows('secrets'); track x.id) {
                      <option [value]="x.id">{{ x.name }} (v{{ x.version }})</option>
                    }
                  </select></label
                >
                <label
                  >New value<input name="rotateValue" type="password" [(ngModel)]="rotateValue"
                /></label>
              </div>
              <button type="submit">Rotate secret</button>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Name</th>
                    <th>Provider key</th>
                    <th>Hint</th>
                    <th>Version</th>
                    <th>Last rotated</th>
                    <th>Status</th>
                  </tr>
                </thead>
                <tbody>
                  @for (x of rows('secrets'); track x.id) {
                    <tr>
                      <td>{{ x.name }}</td>
                      <td>{{ x.providerKey }}</td>
                      <td>{{ x.maskedHint }}</td>
                      <td>{{ x.version }}</td>
                      <td>{{ x.lastRotatedAtUtc || x.createdAtUtc }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="!x.isRevoked"
                          [class.status-inactive]="x.isRevoked"
                          >{{ x.isRevoked ? 'Revoked' : 'Active' }}</span
                        >
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="secrets"
              label="Secrets"
              [search]="searchOf('secrets')"
              [sortBy]="sortByOf('secrets')"
              [sortDir]="sortDirOf('secrets')"
              [sortFields]="sortFields('secrets')"
              [page]="pageOf('secrets')"
              [pageSize]="pageSizeOf('secrets')"
              [totalCount]="totalOf('secrets')"
              (searchChange)="setSearchDraft('secrets', $event)"
              (searchApply)="applyTableSearch('secrets')"
              (sortByChange)="setSortBy('secrets', $event)"
              (sortDirToggle)="toggleSortDir('secrets')"
              (pageSizeChange)="changeTableSize('secrets', $event)"
              (pageChange)="changeTablePage('secrets', $event)"
            />
          </section>
        }
        @case ('email-queue') {
          <section class="card">
            <h2>{{ i18n.t('nav.emailTemplates') }}</h2>
            <form (ngSubmit)="sendTestEmail()">
              <div class="form-grid">
                <label
                  >Recipient<input name="testEmailTo" type="email" [(ngModel)]="testEmailTo"
                /></label>
                <label
                  >Locale<select name="testEmailLocale" [(ngModel)]="testEmailLocale">
                    <option value="en">en</option>
                    <option value="bn-BD">bn-BD</option>
                  </select></label
                >
              </div>
              <button type="submit">Send test email</button>
            </form>
            <form (ngSubmit)="saveProvider()">
              <div class="form-grid">
                <label>Host<input name="providerHost" [(ngModel)]="providerHost" required /></label>
                <label
                  >Port<input name="providerPort" type="number" [(ngModel)]="providerPort"
                /></label>
                <label
                  >Username<input name="providerUsername" [(ngModel)]="providerUsername"
                /></label>
                <label
                  >From address<input
                    name="providerFromAddress"
                    type="email"
                    [(ngModel)]="providerFromAddress"
                    required
                /></label>
                <label
                  >From name<input name="providerFromName" [(ngModel)]="providerFromName"
                /></label>
                <label
                  >Reply-to<input name="providerReplyTo" [(ngModel)]="providerReplyTo"
                /></label>
                <label
                  >Secret<select name="providerSecretId" [(ngModel)]="providerSecretId">
                    <option value="">—</option>
                    @for (x of rows('secrets'); track x.id) {
                      <option [value]="x.id">{{ x.name }}</option>
                    }
                  </select></label
                >
                <label class="check"
                  ><input type="checkbox" name="providerTls" [(ngModel)]="providerTls" /> TLS</label
                >
                <label class="check"
                  ><input type="checkbox" name="providerIsActive" [(ngModel)]="providerIsActive" />
                  Active</label
                >
              </div>
              <div class="actions">
                <button type="submit">
                  {{ editingProviderId ? 'Update provider' : 'Save provider' }}
                </button>
                @if (editingProviderId) {
                  <button type="button" class="secondary" (click)="cancelEditProvider()">
                    Cancel
                  </button>
                }
              </div>
            </form>
            <form (ngSubmit)="enqueueCustom()">
              <div class="form-grid">
                <label>To<input name="enqueueTo" type="email" [(ngModel)]="enqueueTo" /></label>
                <label>Subject<input name="enqueueSubject" [(ngModel)]="enqueueSubject" /></label>
                <label>HTML body<input name="enqueueHtml" [(ngModel)]="enqueueHtml" /></label>
                <label>Text body<input name="enqueueText" [(ngModel)]="enqueueText" /></label>
                <label
                  >Locale<select name="enqueueLocale" [(ngModel)]="enqueueLocale">
                    <option value="en">en</option>
                    <option value="bn-BD">bn-BD</option>
                  </select></label
                >
                <label
                  >Priority<input
                    name="enqueuePriority"
                    type="number"
                    [(ngModel)]="enqueuePriority"
                /></label>
                <label
                  >Scheduled for (optional)<input
                    name="enqueueScheduledFor"
                    type="datetime-local"
                    [(ngModel)]="enqueueScheduledFor"
                /></label>
              </div>
              <button type="submit">Enqueue custom email</button>
            </form>
            <form (ngSubmit)="addSuppression()">
              <div class="form-grid">
                <label
                  >Suppression email<input
                    name="suppressionEmail"
                    type="email"
                    [(ngModel)]="suppressionEmail"
                /></label>
                <label
                  >Reason<input name="suppressionReason" [(ngModel)]="suppressionReason"
                /></label>
              </div>
              <button type="submit">Add suppression</button>
            </form>
            <div class="form-grid">
              <label
                >Queue status filter
                <select
                  name="queueStatusFilter"
                  [ngModel]="queueStatusFilter"
                  (ngModelChange)="changeQueueStatus($event)"
                >
                  <option value="">All statuses</option>
                  <option>Queued</option>
                  <option>Processing</option>
                  <option>Sent</option>
                  <option>Failed</option>
                  <option>DeadLettered</option>
                  <option>Cancelled</option>
                  <option>Suppressed</option>
                </select>
              </label>
              <label
                >Recipient search<input
                  name="queueRecipient"
                  [(ngModel)]="queueRecipient"
                  placeholder="Email address or subject"
              /></label>
              <div>
                <button type="button" class="secondary" (click)="applyQueueFilters()">
                  Search
                </button>
              </div>
            </div>
            <table>
              <thead>
                <tr>
                  <th>Subject</th>
                  <th>To</th>
                  <th>Status</th>
                  <th>Template</th>
                  <th>Locale</th>
                  <th>Attempts</th>
                  <th>{{ i18n.t('common.actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (m of rows('queue'); track m.id) {
                  <tr>
                    <td>{{ m.subject }}</td>
                    <td>{{ m.toAddress }}</td>
                    <td>
                      <span
                        class="status-badge"
                        [class.status-active]="m.status === 'Sent'"
                        [class.status-disabled]="
                          m.status === 'Cancelled' || m.status === 'DeadLettered'
                        "
                        >{{ m.status }}</span
                      >
                    </td>
                    <td>{{ m.templateKey }}</td>
                    <td>{{ m.locale }}</td>
                    <td>{{ m.attemptCount }}/{{ m.maxAttempts }}</td>
                    <td class="actions">
                      <button type="button" class="secondary" (click)="inspectMail(m)">
                        Inspect</button
                      ><button type="button" class="secondary" (click)="cancelMail(m.id)">
                        Cancel</button
                      ><button type="button" class="secondary" (click)="retryMail(m.id)">
                        Retry
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
            <app-pager
              [page]="queuePage()"
              [pageSize]="20"
              [totalCount]="queueTotal()"
              (pageChange)="changeQueuePage($event)"
            />
            @if (selectedMail(); as sm) {
              <div class="card" style="background: var(--erp-surface-alt)">
                <h3>Email preview ? {{ sm.subject }}</h3>
                <p>
                  <strong>To:</strong> {{ sm.toAddress }} ? <strong>Status:</strong>
                  {{ sm.status }} ? <strong>Locale:</strong> {{ sm.locale }} ?
                  <strong>Last error:</strong> {{ sm.lastErrorCode || '-' }}
                  {{ sm.lastErrorMessageMasked || '' }}
                </p>
                <pre class="code-block">{{
                  sm.safePreview || sm.htmlBody || sm.textBody || sm.subject
                }}</pre>
                <h3>Delivery attempts</h3>
                <table>
                  <thead>
                    <tr>
                      <th>Attempt</th>
                      <th>Started</th>
                      <th>Outcome</th>
                      <th>Error</th>
                      <th>Duration ms</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (a of mailAttempts(); track a.id) {
                      <tr>
                        <td>{{ a.attemptNumber }}</td>
                        <td>{{ a.startedAtUtc }}</td>
                        <td>{{ a.outcome }}</td>
                        <td>{{ a.errorMessage || '-' }}</td>
                        <td>{{ a.durationMs }}</td>
                      </tr>
                    }
                    @if (!mailAttempts().length) {
                      <tr>
                        <td colspan="5" class="muted">No delivery attempts yet.</td>
                      </tr>
                    }
                  </tbody>
                </table>
                <button
                  type="button"
                  class="secondary"
                  (click)="selectedMail.set(null); mailAttempts.set([])"
                >
                  Close preview
                </button>
              </div>
            }
            <h3>Email providers</h3>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Host</th>
                    <th>Port</th>
                    <th>From</th>
                    <th>From name</th>
                    <th>TLS</th>
                    <th>Active</th>
                    <th>Default</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (p of rows('providers'); track p.id) {
                    <tr>
                      <td>{{ p.host }}</td>
                      <td>{{ p.port }}</td>
                      <td>{{ p.fromAddress }}</td>
                      <td>{{ p.fromName }}</td>
                      <td>{{ p.useTls ? 'Yes' : 'No' }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="p.isActive"
                          [class.status-inactive]="!p.isActive"
                          >{{ p.isActive ? 'Active' : 'Inactive' }}</span
                        >
                      </td>
                      <td>{{ p.isDefault ? 'Yes' : 'No' }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="toggleProvider(p)">
                          {{ p.isActive ? 'Deactivate' : 'Activate' }}</button><button
                          type="button"
                          class="secondary"
                          (click)="editProvider(p)"
                        >
                          Edit</button
                        ><button type="button" class="danger" (click)="deleteProvider(p.id)">
                          Delete
                        </button>
                      </td>
                    </tr>
                  }
                  @if (!rows('providers').length) {
                    <tr>
                      <td colspan="8" class="muted">{{ i18n.t('common.noData') }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="providers"
              label="Email providers"
              [search]="searchOf('providers')"
              [sortBy]="sortByOf('providers')"
              [sortDir]="sortDirOf('providers')"
              [sortFields]="sortFields('providers')"
              [page]="pageOf('providers')"
              [pageSize]="pageSizeOf('providers')"
              [totalCount]="totalOf('providers')"
              (searchChange)="setSearchDraft('providers', $event)"
              (searchApply)="applyTableSearch('providers')"
              (sortByChange)="setSortBy('providers', $event)"
              (sortDirToggle)="toggleSortDir('providers')"
              (pageSizeChange)="changeTableSize('providers', $event)"
              (pageChange)="changeTablePage('providers', $event)"
            />
            <h3>Email suppressions</h3>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Email</th>
                    <th>Reason</th>
                    <th>Created</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (s of rows('suppressions'); track s.id) {
                    <tr>
                      <td>{{ s.emailAddress || s.email }}</td>
                      <td>{{ s.reason }}</td>
                      <td>{{ s.createdAtUtc }}</td>
                      <td>
                        <button type="button" class="danger" (click)="removeSuppression(s.id)">
                          Remove
                        </button>
                      </td>
                    </tr>
                  }
                  @if (!rows('suppressions').length) {
                    <tr>
                      <td colspan="4" class="muted">{{ i18n.t('common.noData') }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="suppressions"
              label="Email suppressions"
              [search]="searchOf('suppressions')"
              [sortBy]="sortByOf('suppressions')"
              [sortDir]="sortDirOf('suppressions')"
              [sortFields]="sortFields('suppressions')"
              [page]="pageOf('suppressions')"
              [pageSize]="pageSizeOf('suppressions')"
              [totalCount]="totalOf('suppressions')"
              (searchChange)="setSearchDraft('suppressions', $event)"
              (searchApply)="applyTableSearch('suppressions')"
              (sortByChange)="setSortBy('suppressions', $event)"
              (sortDirToggle)="toggleSortDir('suppressions')"
              (pageSizeChange)="changeTableSize('suppressions', $event)"
              (pageChange)="changeTablePage('suppressions', $event)"
            />
            <h3>Templates</h3>
            <form (ngSubmit)="saveTemplate()">
              <div class="form-grid">
                <label>Template key<input name="templateKey" [(ngModel)]="templateKey" /></label>
                <label
                  >Locale<select name="templateLocale" [(ngModel)]="templateLocale">
                    <option value="en">en</option>
                    <option value="bn-BD">bn-BD</option>
                  </select></label
                >
                <label>Subject<input name="templateSubject" [(ngModel)]="templateSubject" /></label>
                <label>HTML<input name="templateHtml" [(ngModel)]="templateHtml" /></label>
                <label>Text<input name="templateText" [(ngModel)]="templateText" /></label>
              </div>
              <div class="actions">
                <button type="submit">
                  {{ editingTemplateId ? 'Update template' : 'Save template' }}
                </button>
                @if (editingTemplateId) {
                  <button type="button" class="secondary" (click)="cancelEditTemplate()">
                    Cancel
                  </button>
                }
              </div>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Key</th>
                    <th>Locale</th>
                    <th>Version</th>
                    <th>Status</th>
                    <th>Subject</th>
                    <th>HTML preview</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (t of rows('templates'); track t.id) {
                    <tr>
                      <td>{{ t.templateKey }}</td>
                      <td>{{ t.locale }}</td>
                      <td>{{ t.version }}</td>
                      <td>{{ t.status }}</td>
                      <td>{{ t.subject }}</td>
                      <td>{{ t.html || t.text }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="previewTemplate(t)">
                          Preview</button
                        ><button type="button" class="secondary" (click)="editTemplate(t)">
                          Edit</button
                        ><button type="button" class="secondary" (click)="publishTemplate(t.id)">
                          Publish
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            @if (templatePreview()) {
              <div class="card" style="background: var(--erp-surface-alt)">
                <h3>Template preview</h3>
                <pre class="code-block">{{ templatePreview() }}</pre>
                <button type="button" class="secondary" (click)="templatePreview.set('')">
                  Close preview
                </button>
              </div>
            }
            <app-table-bar
              tableKey="templates"
              label="Email templates"
              [search]="searchOf('templates')"
              [sortBy]="sortByOf('templates')"
              [sortDir]="sortDirOf('templates')"
              [sortFields]="sortFields('templates')"
              [page]="pageOf('templates')"
              [pageSize]="pageSizeOf('templates')"
              [totalCount]="totalOf('templates')"
              (searchChange)="setSearchDraft('templates', $event)"
              (searchApply)="applyTableSearch('templates')"
              (sortByChange)="setSortBy('templates', $event)"
              (sortDirToggle)="toggleSortDir('templates')"
              (pageSizeChange)="changeTableSize('templates', $event)"
              (pageChange)="changeTablePage('templates', $event)"
            />
          </section>
        }
        @case ('localization') {
          <section class="card">
            <h2>{{ i18n.t('nav.localization') }}</h2>
            <form (ngSubmit)="applyLocalizationFilters()" class="form-grid">
              <label
                >Module filter<input name="locModuleFilter" [(ngModel)]="locModuleFilter"
              /></label>
              <label
                >Locale filter<select name="locLocaleFilter" [(ngModel)]="locLocaleFilter">
                  <option value="">All</option>
                  <option value="en">en</option>
                  <option value="bn-BD">bn-BD</option>
                </select></label
              >
              <label>Key search<input name="locKeyFilter" [(ngModel)]="locKeyFilter" /></label>
              <div class="actions">
                <button type="submit">Filter</button
                ><button type="button" class="secondary" (click)="checkMissingTranslations()">
                  Check missing translations
                </button>
              </div>
            </form>
            @if (locCheckResult(); as cr) {
              <pre class="code-block">{{ cr | json }}</pre>
            }
            <h3>Bangla PDF rendering test tool</h3>
            <form (ngSubmit)="renderBanglaPdf()" class="form-grid">
              <label>PDF title<input name="pdfTitle" [(ngModel)]="pdfTitle" required /></label>
              <label>PDF body<input name="pdfBody" [(ngModel)]="pdfBody" required /></label>
              <label
                >Locale<select name="pdfLocale" [(ngModel)]="pdfLocale">
                  <option value="bn-BD">bn-BD</option>
                  <option value="en">en</option>
                </select></label
              >
              <div><button type="submit">Render sample Bangla PDF</button></div>
            </form>
            <form (ngSubmit)="saveResource()">
              <div class="form-grid">
                <label>Module<input name="resModule" [(ngModel)]="resModule" /></label>
                <label>Key<input name="resKey" [(ngModel)]="resKey" /></label>
                <label
                  >Locale<select name="resLocale" [(ngModel)]="resLocale">
                    <option value="en">en</option>
                    <option value="bn-BD">bn-BD</option>
                  </select></label
                >
                <label>Text<input name="resText" [(ngModel)]="resText" /></label>
              </div>
              <div class="actions">
                <button type="submit">
                  {{ editingResourceId ? 'Save translation version' : 'Create resource' }}
                </button>
                @if (editingResourceId) {
                  <button type="button" class="secondary" (click)="cancelEditResource()">
                    Cancel
                  </button>
                }
              </div>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Module</th>
                    <th>Key</th>
                    <th>Locale</th>
                    <th>Text</th>
                    <th>Version</th>
                    <th>Status</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (r of filteredResources(); track r.id) {
                    <tr>
                      <td>{{ r.module }}</td>
                      <td>{{ r.resourceKey }}</td>
                      <td>{{ r.locale }}</td>
                      <td>{{ r.text }}</td>
                      <td>{{ r.version }}</td>
                      <td>{{ r.status }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="editResource(r)">
                          Edit</button
                        ><button type="button" class="secondary" (click)="publishResource(r.id)">
                          Publish</button
                        ><button type="button" class="secondary" (click)="retireResource(r.id)">
                          Retire
                        </button>
                      </td>
                    </tr>
                  }
                  @if (!filteredResources().length) {
                    <tr>
                      <td colspan="7" class="muted">{{ i18n.t('common.noData') }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-pager
              [page]="locPage()"
              [pageSize]="locPageSize"
              [totalCount]="locTotal()"
              (pageChange)="changeLocPage($event)"
            />
          </section>
        }
        @case ('legal') {
          <section class="card">
            <h2>{{ i18n.t('nav.legal') }}</h2>
            <form (ngSubmit)="createRuleSet()">
              <div class="form-grid">
                <label>Code<input name="legalCode" [(ngModel)]="legalCode" /></label>
                <label
                  >Jurisdiction<input name="legalJurisdiction" [(ngModel)]="legalJurisdiction"
                /></label>
                <label
                  >Legal source title<input name="legalSource" [(ngModel)]="legalSource"
                /></label>
                <label>Name<input name="legalName" [(ngModel)]="legalName" /></label>
              </div>
              <button type="submit">Create legal rule set</button>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Code</th>
                    <th>Name</th>
                    <th>Jurisdiction</th>
                    <th>Status</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (r of rows('ruleSets'); track r.id) {
                    <tr>
                      <td>{{ r.code }}</td>
                      <td>{{ r.name }}</td>
                      <td>{{ r.jurisdiction }}</td>
                      <td>{{ r.status }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="loadLegalVersions(r)">
                          Versions
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="ruleSets"
              label="Legal rule sets"
              [search]="searchOf('ruleSets')"
              [sortBy]="sortByOf('ruleSets')"
              [sortDir]="sortDirOf('ruleSets')"
              [sortFields]="sortFields('ruleSets')"
              [page]="pageOf('ruleSets')"
              [pageSize]="pageSizeOf('ruleSets')"
              [totalCount]="totalOf('ruleSets')"
              (searchChange)="setSearchDraft('ruleSets', $event)"
              (searchApply)="applyTableSearch('ruleSets')"
              (sortByChange)="setSortBy('ruleSets', $event)"
              (sortDirToggle)="toggleSortDir('ruleSets')"
              (pageSizeChange)="changeTableSize('ruleSets', $event)"
              (pageChange)="changeTablePage('ruleSets', $event)"
            />
            @if (selectedRuleSetId) {
              <h3>Rule versions ? {{ selectedRuleSetId }}</h3>
              <form (ngSubmit)="addLegalVersion()" class="form-grid">
                <label
                  >Version<input
                    name="legalVersionNumber"
                    type="number"
                    [(ngModel)]="legalVersionNumber"
                /></label>
                <label
                  >Effective from<input
                    name="legalVersionEffective"
                    type="date"
                    [(ngModel)]="legalVersionEffective"
                /></label>
                <label
                  >Parameters JSON<input
                    name="legalVersionRulesJson"
                    [(ngModel)]="legalVersionRulesJson"
                /></label>
                <label
                  >Labels JSON<input
                    name="legalVersionLabelsJson"
                    [(ngModel)]="legalVersionLabelsJson"
                /></label>
                <label
                  >Legal review reference<input name="legalReviewRef" [(ngModel)]="legalReviewRef"
                /></label>
                <div><button type="submit">Add rule version</button></div>
              </form>
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Version</th>
                      <th>Effective from</th>
                      <th>Status</th>
                      <th>Approved by</th>
                      <th>Review ref</th>
                      <th>{{ i18n.t('common.actions') }}</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (v of legalVersions(); track v.id) {
                      <tr>
                        <td>{{ v.version }}</td>
                        <td>{{ v.effectiveFrom }}</td>
                        <td>
                          <span
                            class="status-badge"
                            [class.status-active]="v.status === 'Approved'"
                            [class.status-pending]="v.status === 'Draft'"
                            >{{ v.status }}</span
                          >
                        </td>
                        <td>{{ v.approvedByUserId || '-' }}</td>
                        <td>{{ v.legalReviewReference || '-' }}</td>
                        <td class="actions">
                          @if (v.status !== 'Approved' && v.status !== 'Retired') {
                            <button
                              type="button"
                              class="secondary"
                              (click)="approveLegalVersion(v.id)"
                            >
                              Approve
                            </button>
                          }
                          @if (v.status === 'Approved') {
                            <button
                              type="button"
                              class="secondary"
                              (click)="retireLegalVersion(v.id)"
                            >
                              Retire
                            </button>
                          }
                        </td>
                      </tr>
                    }
                    @if (!legalVersions().length) {
                      <tr>
                        <td colspan="6" class="muted">{{ i18n.t('common.noData') }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
            <h3>Rule resolver & tenant policy validator</h3>
            <div class="form-grid">
              <label>Rule key<input name="legalResolveKey" [(ngModel)]="legalResolveKey" /></label>
              <label
                >As of date<input
                  name="legalResolveAsOf"
                  type="date"
                  [(ngModel)]="legalResolveAsOf"
              /></label>
              <div>
                <button type="button" class="secondary" (click)="resolveLegalRule()">
                  Resolve rule as-of
                </button>
              </div>
            </div>
            @if (legalResolveResult(); as rr) {
              <pre class="code-block">{{ rr | json }}</pre>
            }
            <div class="form-grid">
              <label
                >Policy rule key<input name="policyRuleKey" [(ngModel)]="policyRuleKey"
              /></label>
              <label
                >Policy value<input name="policyValue" type="number" [(ngModel)]="policyValue"
              /></label>
              <div>
                <button type="button" class="secondary" (click)="validateTenantPolicy()">
                  Validate tenant policy
                </button>
              </div>
            </div>
            @if (policyValidateResult(); as pv) {
              <pre class="code-block">{{ pv | json }}</pre>
            }
          </section>
          <section class="card">
            <h2>Statutory calendars & sign-offs</h2>
            <form (ngSubmit)="createCalendar()">
              <div class="form-grid">
                <label
                  >Version<input name="calendarVersion" type="number" [(ngModel)]="calendarVersion"
                /></label>
                <label
                  >Effective from<input
                    name="calendarEffectiveFrom"
                    type="date"
                    [(ngModel)]="calendarEffectiveFrom"
                /></label>
              </div>
              <h3>Holidays in this calendar</h3>
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Date</th>
                      <th>Name (English)</th>
                      <th>Name (Bangla)</th>
                      <th>Type</th>
                      <th>Rest day</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (h of calendarHolidays; track $index) {
                      <tr>
                        <td>
                          <input
                            [attr.name]="'calDate' + $index"
                            aria-label="Holiday date"
                            type="date"
                            [(ngModel)]="h.date"
                            [ngModelOptions]="{ standalone: true }"
                            required
                          />
                        </td>
                        <td>
                          <input
                            [attr.name]="'calNameEn' + $index"
                            aria-label="Holiday name (English)"
                            [(ngModel)]="h.nameEn"
                            [ngModelOptions]="{ standalone: true }"
                            required
                            placeholder="Holiday name (English)"
                          />
                        </td>
                        <td>
                          <input
                            [attr.name]="'calNameBn' + $index"
                            aria-label="Holiday name (Bangla)"
                            [(ngModel)]="h.nameBn"
                            [ngModelOptions]="{ standalone: true }"
                            placeholder="Holiday name (Bangla)"
                          />
                        </td>
                        <td>
                          <input
                            [attr.name]="'calType' + $index"
                            aria-label="Holiday type"
                            [(ngModel)]="h.type"
                            [ngModelOptions]="{ standalone: true }"
                            placeholder="Statutory / Festival"
                          />
                        </td>
                        <td>
                          <input
                            [attr.name]="'calRest' + $index"
                            aria-label="Rest day"
                            type="checkbox"
                            [(ngModel)]="h.isRestDay"
                            [ngModelOptions]="{ standalone: true }"
                          />
                        </td>
                        <td>
                          <button
                            type="button"
                            class="danger"
                            (click)="removeCalendarHoliday($index)"
                          >
                            Remove
                          </button>
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
              <div class="actions">
                <button type="button" class="secondary" (click)="addCalendarHoliday()">
                  Add holiday
                </button>
                <button type="submit">Create calendar</button>
              </div>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Version</th>
                    <th>Effective from</th>
                    <th>Status</th>
                    <th>Review ref</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (c of rows('calendars'); track c.id) {
                    <tr>
                      <td>{{ c.version }}</td>
                      <td>{{ c.effectiveFrom }}</td>
                      <td>{{ c.status }}</td>
                      <td>{{ c.legalReviewReference || '-' }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="loadCalendarHolidays(c)">
                          View holidays
                        </button>
                        @if (c.status !== 'Approved') {
                          <button type="button" class="secondary" (click)="approveCalendar(c.id)">
                            Approve
                          </button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            @if (selectedCalendarId()) {
              <h3>Calendar holidays ? {{ selectedCalendarId() }}</h3>
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Date</th>
                      <th>Name (English)</th>
                      <th>Name (Bangla)</th>
                      <th>Type</th>
                      <th>Rest day</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (h of calendarHolidaysView(); track h.id) {
                      <tr>
                        <td>{{ h.date }}</td>
                        <td>{{ h.nameEn }}</td>
                        <td>{{ h.nameBn }}</td>
                        <td>{{ h.type }}</td>
                        <td>{{ h.isRestDay ? 'Yes' : 'No' }}</td>
                      </tr>
                    }
                    @if (!calendarHolidaysView().length) {
                      <tr>
                        <td colspan="5" class="muted">{{ i18n.t('common.noData') }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
            <h3>Resolve statutory calendar for a date</h3>
            <div class="form-grid">
              <label
                >As of date<input
                  name="calendarResolveAsOf"
                  type="date"
                  [(ngModel)]="calendarResolveAsOf"
              /></label>
              <label
                >Locale<select name="calendarResolveLocale" [(ngModel)]="calendarResolveLocale">
                  <option value="en">en</option>
                  <option value="bn-BD">bn-BD</option>
                </select></label
              >
              <div>
                <button type="button" class="secondary" (click)="resolveCalendar()">
                  Resolve calendar
                </button>
              </div>
            </div>
            @if (calendarResolveResult(); as crr) {
              <div class="card" style="background: var(--erp-surface-alt)">
                <h4>Calendar version {{ crr.version }} ? {{ crr.asOfDate }} ({{ crr.locale }})</h4>
                <div class="table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>Date</th>
                        <th>Name (English)</th>
                        <th>Name (Bangla)</th>
                        <th>Type</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (h of crr.holidays || []; track h.id || h.date) {
                        <tr>
                          <td>{{ h.date }}</td>
                          <td>{{ h.nameEn }}</td>
                          <td>{{ h.nameBn }}</td>
                          <td>{{ h.type }}</td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              </div>
            }
            <app-table-bar
              tableKey="calendars"
              label="Statutory calendars"
              [search]="searchOf('calendars')"
              [sortBy]="sortByOf('calendars')"
              [sortDir]="sortDirOf('calendars')"
              [sortFields]="sortFields('calendars')"
              [page]="pageOf('calendars')"
              [pageSize]="pageSizeOf('calendars')"
              [totalCount]="totalOf('calendars')"
              (searchChange)="setSearchDraft('calendars', $event)"
              (searchApply)="applyTableSearch('calendars')"
              (sortByChange)="setSortBy('calendars', $event)"
              (sortDirToggle)="toggleSortDir('calendars')"
              (pageSizeChange)="changeTableSize('calendars', $event)"
              (pageChange)="changeTablePage('calendars', $event)"
            />
            <h3>Statutory templates</h3>
            <form (ngSubmit)="createStatutoryTemplate()" class="form-grid">
              <label
                >Template key<input name="statTemplateKey" [(ngModel)]="statTemplateKey" required
              /></label>
              <label
                >Locale<select name="statTemplateLocale" [(ngModel)]="statTemplateLocale">
                  <option value="en">en</option>
                  <option value="bn-BD">bn-BD</option>
                </select></label
              >
              <label
                >Version<input
                  name="statTemplateVersion"
                  type="number"
                  [(ngModel)]="statTemplateVersion"
              /></label>
              <label
                >Title<input name="statTemplateTitle" [(ngModel)]="statTemplateTitle" required
              /></label>
              <label
                >Effective from<input
                  name="statTemplateEffective"
                  type="date"
                  [(ngModel)]="statTemplateEffective"
              /></label>
              <label
                >Body template<input
                  name="statTemplateBody"
                  [(ngModel)]="statTemplateBody"
                  required
              /></label>
              <div><button type="submit">Create statutory template</button></div>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Template key</th>
                    <th>Locale</th>
                    <th>Version</th>
                    <th>Title</th>
                    <th>Status</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (t of rows('legalTemplates'); track t.id) {
                    <tr>
                      <td>{{ t.templateKey }}</td>
                      <td>{{ t.locale }}</td>
                      <td>{{ t.version }}</td>
                      <td>{{ t.title }}</td>
                      <td>{{ t.status }}</td>
                      <td>
                        @if (t.status !== 'Approved') {
                          <button
                            type="button"
                            class="secondary"
                            (click)="approveLegalTemplate(t.id)"
                          >
                            Approve
                          </button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <h3>Render statutory template preview</h3>
            <div class="form-grid">
              <label
                >Template key<input name="renderTemplateKey" [(ngModel)]="renderTemplateKey"
              /></label>
              <label
                >Locale<select name="renderLocale" [(ngModel)]="renderLocale">
                  <option value="en">en</option>
                  <option value="bn-BD">bn-BD</option>
                </select></label
              >
              <label
                >As of date<input name="renderAsOf" type="date" [(ngModel)]="renderAsOf"
              /></label>
              <label
                >Employee name<input name="renderDataName" [(ngModel)]="renderDataName"
              /></label>
              <label
                >Document date<input name="renderDataDate" type="date" [(ngModel)]="renderDataDate"
              /></label>
              <label
                >Subject<input name="renderDataSubject" [(ngModel)]="renderDataSubject"
              /></label>
              <div>
                <button type="button" class="secondary" (click)="renderStatutoryTemplate()">
                  Render template
                </button>
              </div>
            </div>
            @if (renderResult(); as rd) {
              <div class="card" style="background: var(--erp-surface-alt)">
                <h4>Rendered statutory document</h4>
                <div class="code-block" style="white-space: pre-wrap; line-height: 1.6">
                  {{ rd.rendered || (rd | json) }}
                </div>
              </div>
            }
            <app-table-bar
              tableKey="legalTemplates"
              label="Statutory templates"
              [search]="searchOf('legalTemplates')"
              [sortBy]="sortByOf('legalTemplates')"
              [sortDir]="sortDirOf('legalTemplates')"
              [sortFields]="sortFields('legalTemplates')"
              [page]="pageOf('legalTemplates')"
              [pageSize]="pageSizeOf('legalTemplates')"
              [totalCount]="totalOf('legalTemplates')"
              (searchChange)="setSearchDraft('legalTemplates', $event)"
              (searchApply)="applyTableSearch('legalTemplates')"
              (sortByChange)="setSortBy('legalTemplates', $event)"
              (sortDirToggle)="toggleSortDir('legalTemplates')"
              (pageSizeChange)="changeTableSize('legalTemplates', $event)"
              (pageChange)="changeTablePage('legalTemplates', $event)"
            />
            <h3>Legal review sign-offs</h3>
            <form (ngSubmit)="createSignoff()" class="form-grid">
              <label
                >Rule version ID<input
                  name="signoffRuleVersionId"
                  [(ngModel)]="signoffRuleVersionId"
              /></label>
              <label
                >Reviewer name<input
                  name="signoffReviewerName"
                  [(ngModel)]="signoffReviewerName"
                  required
              /></label>
              <label
                >Reviewer organization<input
                  name="signoffReviewerOrg"
                  [(ngModel)]="signoffReviewerOrg"
                  required
              /></label>
              <label
                >Sign-off reference<input
                  name="signoffReference"
                  [(ngModel)]="signoffReference"
                  required
              /></label>
              <label>Scope<input name="signoffScope" [(ngModel)]="signoffScope" /></label>
              <div><button type="submit">Record sign-off</button></div>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Reviewer</th>
                    <th>Organization</th>
                    <th>Reference</th>
                    <th>Scope</th>
                    <th>Signed at</th>
                  </tr>
                </thead>
                <tbody>
                  @for (s of rows('signoffs'); track s.id) {
                    <tr>
                      <td>{{ s.reviewerName }}</td>
                      <td>{{ s.reviewerOrganization }}</td>
                      <td>{{ s.signoffReference }}</td>
                      <td>{{ s.scope }}</td>
                      <td>{{ s.signedAtUtc || s.createdAtUtc }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="signoffs"
              label="Legal sign-offs"
              [search]="searchOf('signoffs')"
              [sortBy]="sortByOf('signoffs')"
              [sortDir]="sortDirOf('signoffs')"
              [sortFields]="sortFields('signoffs')"
              [page]="pageOf('signoffs')"
              [pageSize]="pageSizeOf('signoffs')"
              [totalCount]="totalOf('signoffs')"
              (searchChange)="setSearchDraft('signoffs', $event)"
              (searchApply)="applyTableSearch('signoffs')"
              (sortByChange)="setSortBy('signoffs', $event)"
              (sortDirToggle)="toggleSortDir('signoffs')"
              (pageSizeChange)="changeTableSize('signoffs', $event)"
              (pageChange)="changeTablePage('signoffs', $event)"
            />
          </section>
        }
        @case ('workflows') {
          <section class="card">
            <h2>{{ i18n.t('nav.workflows') }}</h2>
            <form (ngSubmit)="createWorkflowDefinition()">
              <div class="form-grid">
                <label>Code<input name="wfCode" [(ngModel)]="wfCode" /></label>
                <label>Name<input name="wfName" [(ngModel)]="wfName" /></label>
                <label
                  >Version<input name="wfVersion" type="number" [(ngModel)]="wfVersion"
                /></label>
                <label>Steps JSON<input name="wfSteps" [(ngModel)]="wfSteps" /></label>
                <label
                  >Conditions JSON<input name="wfConditions" [(ngModel)]="wfConditions"
                /></label>
              </div>
              <button type="submit">Create workflow definition</button>
            </form>
            <form (ngSubmit)="simulateWorkflow()">
              <div class="form-grid">
                <label
                  >Simulate definition<select name="simCode" [(ngModel)]="simCode">
                    <option value="">Select definition</option>
                    @for (d of rows('wfDefinitions'); track d.id) {
                      <option [value]="d.code">{{ d.code }}</option>
                    }
                  </select></label
                >
                <label
                  >Amount<input name="simAmount" type="number" [(ngModel)]="simAmount"
                /></label>
              </div>
              <button type="submit">Simulate</button>
            </form>
            <div class="form-grid">
              <label
                >Instance status filter<input
                  name="wfStatusFilter"
                  [(ngModel)]="wfStatusFilter"
                  placeholder="Draft / Pending / Approved / Rejected"
              /></label>
              <label
                >Reject reason<input name="wfRejectReason" [(ngModel)]="wfRejectReason"
              /></label>
            </div>
            <form (ngSubmit)="submitWorkflow()">
              <div class="form-grid">
                <label
                  >Definition<select name="submitCode" [(ngModel)]="submitCode">
                    <option value="">Select definition</option>
                    @for (d of rows('wfDefinitions'); track d.id) {
                      <option [value]="d.code">{{ d.code }}</option>
                    }
                  </select></label
                >
                <label
                  >Entity type<input name="submitEntityType" [(ngModel)]="submitEntityType"
                /></label>
                <label>Entity ID<input name="submitEntityId" [(ngModel)]="submitEntityId" /></label>
                <label
                  >Amount<input name="submitAmount" type="number" [(ngModel)]="submitAmount"
                /></label>
                <label>Currency<input name="submitCurrency" [(ngModel)]="submitCurrency" /></label>
              </div>
              <button type="submit">Submit workflow instance</button>
            </form>
            <table>
              <thead>
                <tr>
                  <th>Code</th>
                  <th>Name</th>
                  <th>Version</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                @for (d of rows('wfDefinitions'); track d.id) {
                  <tr>
                    <td>{{ d.code }}</td>
                    <td>{{ d.name }}</td>
                    <td>{{ d.version }}</td>
                    <td>{{ d.status }}</td>
                  </tr>
                }
              </tbody>
            </table>
            <app-table-bar
              tableKey="wfDefinitions"
              label="Workflow definitions"
              [search]="searchOf('wfDefinitions')"
              [sortBy]="sortByOf('wfDefinitions')"
              [sortDir]="sortDirOf('wfDefinitions')"
              [sortFields]="sortFields('wfDefinitions')"
              [page]="pageOf('wfDefinitions')"
              [pageSize]="pageSizeOf('wfDefinitions')"
              [totalCount]="totalOf('wfDefinitions')"
              (searchChange)="setSearchDraft('wfDefinitions', $event)"
              (searchApply)="applyTableSearch('wfDefinitions')"
              (sortByChange)="setSortBy('wfDefinitions', $event)"
              (sortDirToggle)="toggleSortDir('wfDefinitions')"
              (pageSizeChange)="changeTableSize('wfDefinitions', $event)"
              (pageChange)="changeTablePage('wfDefinitions', $event)"
            />
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Entity</th>
                    <th>Amount</th>
                    <th>Status</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (i of filteredWorkflowInstances(); track i.id) {
                    <tr>
                      <td>{{ i.entityType }} / {{ i.entityId }}</td>
                      <td>{{ formatMoney(i.amount) }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="i.status === 'Approved'"
                          [class.status-suspended]="
                            i.status === 'Rejected' || i.status === 'Pending'
                          "
                          >{{ i.status }}</span
                        >
                      </td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="viewWorkflow(i.id)">
                          History</button
                        ><button type="button" class="secondary" (click)="approveWorkflow(i.id)">
                          Approve</button
                        ><button
                          type="button"
                          class="secondary"
                          (click)="rejectWorkflow(i.id, wfRejectReason)"
                        >
                          Reject</button
                        ><button type="button" class="secondary" (click)="resubmitWorkflow(i.id)">
                          Resubmit</button
                        ><button type="button" class="secondary" (click)="cancelWorkflow(i.id)">
                          Cancel
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="wfInstances"
              label="Workflow instances"
              [search]="searchOf('wfInstances')"
              [sortBy]="sortByOf('wfInstances')"
              [sortDir]="sortDirOf('wfInstances')"
              [sortFields]="sortFields('wfInstances')"
              [page]="pageOf('wfInstances')"
              [pageSize]="pageSizeOf('wfInstances')"
              [totalCount]="totalOf('wfInstances')"
              (searchChange)="setSearchDraft('wfInstances', $event)"
              (searchApply)="applyTableSearch('wfInstances')"
              (sortByChange)="setSortBy('wfInstances', $event)"
              (sortDirToggle)="toggleSortDir('wfInstances')"
              (pageSizeChange)="changeTableSize('wfInstances', $event)"
              (pageChange)="changeTablePage('wfInstances', $event)"
            />
            @if (wfInstanceDetail(); as wd) {
              <div class="card" style="background: var(--erp-surface-alt)">
                <h3>Workflow history ? {{ wd.id }}</h3>
                <pre class="code-block">{{ wd | json }}</pre>
                <button type="button" class="secondary" (click)="wfInstanceDetail.set(null)">
                  Close
                </button>
              </div>
            }
          </section>
        }
        @case ('documents') {
          <section class="card">
            <h2>{{ i18n.t('nav.documents') }}</h2>
            <form (ngSubmit)="uploadDocument()">
              <div class="form-grid">
                <label
                  >File<input name="documentFile" type="file" (change)="onFileSelected($event)"
                /></label>
                <label>Category<input name="documentCategory" [(ngModel)]="category" /></label>
                <label
                  >Previous version ID<input
                    name="previousVersionId"
                    [(ngModel)]="previousVersionId"
                /></label>
                <label
                  >Related resource type<select
                    name="documentRelatedType"
                    [(ngModel)]="documentRelatedType"
                  >
                    <option value="">None</option>
                    <option>Employee</option>
                    <option>OrgUnit</option>
                    <option>Tenant</option>
                    <option>Workflow</option>
                  </select></label
                >
                <label
                  >Related resource ID<input
                    name="documentRelatedId"
                    [(ngModel)]="documentRelatedId"
                /></label>
              </div>
              <button type="submit">Upload document</button>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>File</th>
                    <th>Category</th>
                    <th>Version</th>
                    <th>Size</th>
                    <th>Legal hold</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (d of rows('documents'); track d.id) {
                    <tr>
                      <td>{{ d.fileName }}</td>
                      <td>{{ d.category }}</td>
                      <td>{{ d.version }}</td>
                      <td>{{ d.sizeBytes }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-suspended]="d.legalHold"
                          [class.status-active]="!d.legalHold"
                          >{{ d.legalHold ? 'Under Legal Hold' : 'Normal' }}</span
                        >
                      </td>
                      <td class="actions">
                        <button
                          type="button"
                          class="secondary"
                          (click)="downloadDocument(d.id, d.fileName)"
                        >
                          Download</button
                        ><button type="button" class="secondary" (click)="loadDocVersions(d)">
                          Versions</button
                        ><button
                          type="button"
                          class="secondary"
                          (click)="toggleHold(d.id, !d.legalHold)"
                        >
                          {{ d.legalHold ? 'Release hold' : 'Hold' }}</button
                        ><button type="button" class="secondary" (click)="deleteDocument(d.id)">
                          Delete
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="documents"
              label="Documents"
              [search]="searchOf('documents')"
              [sortBy]="sortByOf('documents')"
              [sortDir]="sortDirOf('documents')"
              [sortFields]="sortFields('documents')"
              [page]="pageOf('documents')"
              [pageSize]="pageSizeOf('documents')"
              [totalCount]="totalOf('documents')"
              (searchChange)="setSearchDraft('documents', $event)"
              (searchApply)="applyTableSearch('documents')"
              (sortByChange)="setSortBy('documents', $event)"
              (sortDirToggle)="toggleSortDir('documents')"
              (pageSizeChange)="changeTableSize('documents', $event)"
              (pageChange)="changeTablePage('documents', $event)"
            />
            @if (docVersions().length) {
              <h3>Version history ? {{ docVersionsTitle }}</h3>
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Version</th>
                      <th>File</th>
                      <th>Category</th>
                      <th>Created</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (v of docVersions(); track v.id) {
                      <tr>
                        <td>{{ v.version }}</td>
                        <td>{{ v.fileName }}</td>
                        <td>{{ v.category }}</td>
                        <td>{{ v.createdAtUtc }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>
        }
        @case ('numbering') {
          <section class="card">
            <h2>{{ i18n.t('nav.numbering') }}</h2>
            <form (ngSubmit)="createSequence()">
              <div class="form-grid">
                <label>Module<input name="seqModule" [(ngModel)]="seqModule" /></label>
                <label>Document type<input name="seqDocType" [(ngModel)]="seqDocType" /></label>
                <label
                  >Branch<select name="seqBranch" [(ngModel)]="seqBranch">
                    <option value="">Select branch/unit</option>
                    @for (u of rows('unitOptions'); track u.id) {
                      <option [value]="u.code">{{ u.code }} - {{ u.name }}</option>
                    }
                  </select></label
                >
                <label>Financial year<input name="seqYear" [(ngModel)]="seqYear" /></label>
                <label>Prefix<input name="seqPrefix" [(ngModel)]="seqPrefix" /></label>
                <label
                  >Padding<input name="seqPadding" type="number" [(ngModel)]="seqPadding"
                /></label>
                <label
                  >Gap policy<select name="seqGap" [(ngModel)]="seqGap">
                    <option>AllowGaps</option>
                    <option>NoGaps</option>
                  </select></label
                >
                <label>Statutory hook<input name="seqHook" [(ngModel)]="seqHook" /></label>
              </div>
              <button type="submit">Create sequence</button>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Type</th>
                    <th>Branch</th>
                    <th>Prefix</th>
                    <th>Gap policy</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (s of rows('sequences'); track s.id) {
                    <tr>
                      <td>{{ s.documentType }}</td>
                      <td>{{ s.branchReference }}</td>
                      <td>{{ s.prefix }}</td>
                      <td>{{ s.gapPolicy }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="allocateSequence(s.id)">
                          Allocate</button
                        ><button type="button" class="secondary" (click)="loadAllocations(s.id)">
                          Allocations
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="sequences"
              label="Number sequences"
              [search]="searchOf('sequences')"
              [sortBy]="sortByOf('sequences')"
              [sortDir]="sortDirOf('sequences')"
              [sortFields]="sortFields('sequences')"
              [page]="pageOf('sequences')"
              [pageSize]="pageSizeOf('sequences')"
              [totalCount]="totalOf('sequences')"
              (searchChange)="setSearchDraft('sequences', $event)"
              (searchApply)="applyTableSearch('sequences')"
              (sortByChange)="setSortBy('sequences', $event)"
              (sortDirToggle)="toggleSortDir('sequences')"
              (pageSizeChange)="changeTableSize('sequences', $event)"
              (pageChange)="changeTablePage('sequences', $event)"
            />
            @if (seqAllocationsSeqId) {
              <h3>Allocations ? {{ seqAllocationsSeqId }}</h3>
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Allocated number</th>
                      <th>Allocated at</th>
                      <th>Status</th>
                      <th>{{ i18n.t('common.actions') }}</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (a of seqAllocations(); track a.id) {
                      <tr>
                        <td>{{ a.allocatedNumber || a.number }}</td>
                        <td>{{ a.allocatedAtUtc || a.createdAtUtc }}</td>
                        <td>{{ a.status }}</td>
                        <td>
                          @if (a.status !== 'Voided') {
                            <button
                              type="button"
                              class="danger"
                              (click)="voidAllocation(seqAllocationsSeqId, a.id)"
                            >
                              Void
                            </button>
                          }
                        </td>
                      </tr>
                    }
                    @if (!seqAllocations().length) {
                      <tr>
                        <td colspan="4" class="muted">{{ i18n.t('common.noData') }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>
        }
        @case ('jobs') {
          <section class="card">
            <h2>{{ i18n.t('nav.jobs') }}</h2>
            <form (ngSubmit)="createJob()">
              <div class="form-grid">
                <label>Name<input name="jobName" [(ngModel)]="jobName" /></label>
                <label>Job type<input name="jobType" [(ngModel)]="jobType" /></label>
                <label>Cron<input name="jobCron" [(ngModel)]="jobCron" /></label>
                <label
                  >Next run (local)<input
                    name="jobNextRun"
                    type="datetime-local"
                    [(ngModel)]="jobNextRun"
                /></label>
                <label>Timezone<input name="jobTimeZone" [(ngModel)]="jobTimeZone" /></label>
                <label
                  >Idempotency key<input name="jobIdempotency" [(ngModel)]="jobIdempotency"
                /></label>
                <label class="check"
                  ><input type="checkbox" name="jobRecurring" [(ngModel)]="jobRecurring" />
                  Recurring</label
                >
              </div>
              <button type="submit">Create job</button>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Name</th>
                    <th>Type</th>
                    <th>Timezone</th>
                    <th>Status</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (j of rows('jobs'); track j.id) {
                    <tr>
                      <td>{{ j.name }}</td>
                      <td>{{ j.jobType }}</td>
                      <td>{{ j.timeZone }}</td>
                      <td>{{ j.status }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="loadJobExecutions(j.id)">
                          Executions</button
                        ><button type="button" class="secondary" (click)="executeJob(j.id)">
                          Execute</button
                        ><button type="button" class="secondary" (click)="cancelJob(j.id)">
                          Cancel
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="jobs"
              label="Scheduled jobs"
              [search]="searchOf('jobs')"
              [sortBy]="sortByOf('jobs')"
              [sortDir]="sortDirOf('jobs')"
              [sortFields]="sortFields('jobs')"
              [page]="pageOf('jobs')"
              [pageSize]="pageSizeOf('jobs')"
              [totalCount]="totalOf('jobs')"
              (searchChange)="setSearchDraft('jobs', $event)"
              (searchApply)="applyTableSearch('jobs')"
              (sortByChange)="setSortBy('jobs', $event)"
              (sortDirToggle)="toggleSortDir('jobs')"
              (pageSizeChange)="changeTableSize('jobs', $event)"
              (pageChange)="changeTablePage('jobs', $event)"
            />
            @if (jobExecutions().length) {
              <h3>Job execution history</h3>
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Started</th>
                      <th>Status</th>
                      <th>Attempt</th>
                      <th>Error</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (e of jobExecutions(); track e.id) {
                      <tr>
                        <td>{{ e.startedAtUtc || e.createdAtUtc }}</td>
                        <td>{{ e.status }}</td>
                        <td>{{ e.attempt }}</td>
                        <td>{{ e.errorMessage || '-' }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>
        }
        @case ('integrations') {
          <section class="card">
            <h2>{{ i18n.t('nav.integrations') }}</h2>
            <form (ngSubmit)="createApiClient()">
              <div class="form-grid">
                <label>Client name<input name="apiClientName" [(ngModel)]="apiClientName" /></label>
                <label
                  >Scopes (csv)<input name="apiClientScopes" [(ngModel)]="apiClientScopes"
                /></label>
              </div>
              <button type="submit">Create API client</button>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Client ID</th>
                    <th>Name</th>
                    <th>Scopes</th>
                    <th>Status</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (c of rows('apiClients'); track c.id) {
                    <tr>
                      <td>{{ c.clientId }}</td>
                      <td>{{ c.name }}</td>
                      <td>{{ c.scopesCsv }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="c.isActive"
                          [class.status-inactive]="!c.isActive"
                          >{{ c.isActive ? 'Active' : 'Revoked' }}</span
                        >
                      </td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="rotateApiClient(c.id)">
                          Rotate secret
                        </button>
                        @if (c.isActive) {
                          <button type="button" class="danger" (click)="revokeApiClient(c.id)">
                            Revoke
                          </button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="apiClients"
              label="API clients"
              [search]="searchOf('apiClients')"
              [sortBy]="sortByOf('apiClients')"
              [sortDir]="sortDirOf('apiClients')"
              [sortFields]="sortFields('apiClients')"
              [page]="pageOf('apiClients')"
              [pageSize]="pageSizeOf('apiClients')"
              [totalCount]="totalOf('apiClients')"
              (searchChange)="setSearchDraft('apiClients', $event)"
              (searchApply)="applyTableSearch('apiClients')"
              (sortByChange)="setSortBy('apiClients', $event)"
              (sortDirToggle)="toggleSortDir('apiClients')"
              (pageSizeChange)="changeTableSize('apiClients', $event)"
              (pageChange)="changeTablePage('apiClients', $event)"
            />
            <form (ngSubmit)="createWebhook()">
              <div class="form-grid">
                <label
                  >Event types (csv)<input name="webhookEvents" [(ngModel)]="webhookEvents"
                /></label>
                <label>Target URL<input name="webhookTarget" [(ngModel)]="webhookTarget" /></label>
                <label
                  >Signing secret<select name="webhookSecretId" [(ngModel)]="webhookSecretId">
                    <option value="">None</option>
                    @for (x of rows('secrets'); track x.id) {
                      <option [value]="x.id">{{ x.name }}</option>
                    }
                  </select></label
                >
              </div>
              <button type="submit">Create webhook subscription</button>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Target URL</th>
                    <th>Events</th>
                    <th>Active</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (w of rows('webhooks'); track w.id) {
                    <tr>
                      <td>{{ w.targetUrl }}</td>
                      <td>{{ w.eventTypesCsv }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="w.isActive"
                          [class.status-inactive]="!w.isActive"
                          >{{ w.isActive ? 'Active' : 'Inactive' }}</span
                        >
                      </td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="triggerWebhook(w)">
                          Test delivery</button
                        ><button
                          type="button"
                          class="secondary"
                          (click)="loadWebhookDeliveries(w.id)"
                        >
                          Deliveries
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="webhooks"
              label="Webhooks"
              [search]="searchOf('webhooks')"
              [sortBy]="sortByOf('webhooks')"
              [sortDir]="sortDirOf('webhooks')"
              [sortFields]="sortFields('webhooks')"
              [page]="pageOf('webhooks')"
              [pageSize]="pageSizeOf('webhooks')"
              [totalCount]="totalOf('webhooks')"
              (searchChange)="setSearchDraft('webhooks', $event)"
              (searchApply)="applyTableSearch('webhooks')"
              (sortByChange)="setSortBy('webhooks', $event)"
              (sortDirToggle)="toggleSortDir('webhooks')"
              (pageSizeChange)="changeTableSize('webhooks', $event)"
              (pageChange)="changeTablePage('webhooks', $event)"
            />
            @if (webhookDeliveries().length) {
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Event</th>
                      <th>Attempt</th>
                      <th>Status</th>
                      <th>Response</th>
                      <th>Delivered</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (d of webhookDeliveries(); track d.id) {
                      <tr>
                        <td>{{ d.eventType }}</td>
                        <td>{{ d.attemptNumber }}</td>
                        <td>{{ d.status }}</td>
                        <td>{{ d.responseStatusCode }}</td>
                        <td>{{ d.deliveredAtUtc || '-' }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>
        }
        @case ('entitlements') {
          <section class="card">
            <h2>{{ i18n.t('nav.entitlements') }}</h2>
            <form (ngSubmit)="saveEntitlement()">
              <div class="form-grid">
                <label
                  >Feature key<input name="entitlementFeature" [(ngModel)]="entitlementFeature"
                /></label>
                <label class="check"
                  ><input
                    type="checkbox"
                    name="entitlementEnabled"
                    [(ngModel)]="entitlementEnabled"
                  />
                  Enabled</label
                >
                <label
                  >Limit<input name="entitlementLimit" type="number" [(ngModel)]="entitlementLimit"
                /></label>
                <label
                  >Source<input name="entitlementSource" [(ngModel)]="entitlementSource"
                /></label>
                <label
                  >Expires at UTC<input
                    name="entitlementExpires"
                    [(ngModel)]="entitlementExpires"
                    placeholder="optional ISO UTC"
                /></label>
              </div>
              <button type="submit">Save entitlement</button>
            </form>
            <table>
              <thead>
                <tr>
                  <th>Feature</th>
                  <th>Enabled</th>
                  <th>Limit</th>
                  <th>Source</th>
                  <th>Expires</th>
                </tr>
              </thead>
              <tbody>
                @for (e of rows('entitlements'); track e.id) {
                  <tr>
                    <td>{{ e.featureKey }}</td>
                    <td>{{ e.isEnabled }}</td>
                    <td>{{ e.limitValue }}</td>
                    <td>{{ e.source }}</td>
                    <td>{{ e.expiresAtUtc }}</td>
                  </tr>
                }
              </tbody>
            </table>
            <app-table-bar
              tableKey="entitlements"
              label="Entitlements"
              [search]="searchOf('entitlements')"
              [sortBy]="sortByOf('entitlements')"
              [sortDir]="sortDirOf('entitlements')"
              [sortFields]="sortFields('entitlements')"
              [page]="pageOf('entitlements')"
              [pageSize]="pageSizeOf('entitlements')"
              [totalCount]="totalOf('entitlements')"
              (searchChange)="setSearchDraft('entitlements', $event)"
              (searchApply)="applyTableSearch('entitlements')"
              (sortByChange)="setSortBy('entitlements', $event)"
              (sortDirToggle)="toggleSortDir('entitlements')"
              (pageSizeChange)="changeTableSize('entitlements', $event)"
              (pageChange)="changeTablePage('entitlements', $event)"
            />
          </section>
        }
        @case ('bulk') {
          <section class="card">
            <h2>{{ i18n.t('nav.bulk') }}</h2>
            <form (ngSubmit)="submitImport()">
              <div class="form-grid">
                <label
                  >File<input name="importFile" type="file" (change)="onImportFileSelected($event)"
                /></label>
                <label
                  >Import type<select name="importType" [(ngModel)]="importType">
                    <option value="users">users</option>
                    <option value="organization-units">organization-units</option>
                  </select></label
                >
                <label
                  >Mode<select name="importMode" [(ngModel)]="importMode">
                    <option>AllOrNothing</option>
                    <option>PartialSuccess</option>
                  </select></label
                >
                <label
                  >Locale<select name="importLocale" [(ngModel)]="importLocale">
                    <option value="en">en</option>
                    <option value="bn-BD">bn-BD</option>
                  </select></label
                >
                <label class="check"
                  ><input type="checkbox" name="importDryRun" [(ngModel)]="importDryRun" /> Dry
                  run</label
                >
                <label
                  >Idempotency key<input name="importIdempotency" [(ngModel)]="importIdempotency"
                /></label>
              </div>
              <button type="submit">Run import</button>
            </form>
            <p class="muted" id="bulk-result">{{ importResult }}</p>
            <form (ngSubmit)="requestExport()">
              <div class="form-grid">
                <label
                  >Export format<select name="exportFormat" [(ngModel)]="exportFormat">
                    <option value="json">json</option>
                    <option value="csv">csv</option>
                  </select></label
                >
              </div>
              <button type="submit">Request tenant export</button>
            </form>
            <p class="muted">{{ exportStatus }}</p>
            <p>
              <button type="button" class="secondary" (click)="downloadTemplate('users', 'csv')">
                Users CSV template
              </button>
              <button type="button" class="secondary" (click)="downloadTemplate('users', 'xlsx')">
                Users XLSX template
              </button>
              <button
                type="button"
                class="secondary"
                (click)="downloadTemplate('organization-units', 'csv')"
              >
                Organization Units CSV template
              </button>
              <button
                type="button"
                class="secondary"
                (click)="downloadTemplate('organization-units', 'xlsx')"
              >
                Organization Units XLSX template
              </button>
            </p>
            <h3>Import batch history</h3>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>File</th>
                    <th>Type</th>
                    <th>Mode</th>
                    <th>Dry run</th>
                    <th>Status</th>
                    <th>Rows / Valid / Errors / Committed</th>
                    <th>Created</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (b of rows('importBatches'); track b.id) {
                    <tr>
                      <td>{{ b.fileName }}</td>
                      <td>{{ b.importType }}</td>
                      <td>{{ b.mode }}</td>
                      <td>{{ b.isDryRun ? 'Yes' : 'No' }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="
                            b.status === 'Completed' || b.status === 'PartiallyCompleted'
                          "
                          [class.status-suspended]="
                            b.status === 'Queued' ||
                            b.status === 'Processing' ||
                            b.status === 'Validating'
                          "
                          >{{ b.status }}</span
                        >
                      </td>
                      <td>
                        {{ b.totalRows }} / {{ b.validRows }} / {{ b.errorRows }} /
                        {{ b.committedRows }}
                      </td>
                      <td>{{ b.createdAtUtc }}</td>
                      <td class="actions">
                        <button
                          type="button"
                          class="secondary"
                          (click)="downloadImportErrors(b.id)"
                        >
                          Download errors
                        </button>
                        @if (
                          b.status === 'Queued' ||
                          b.status === 'Processing' ||
                          b.status === 'Validating'
                        ) {
                          <button type="button" class="danger" (click)="cancelImportBatch(b.id)">
                            Cancel
                          </button>
                        }
                      </td>
                    </tr>
                  } @empty {
                    <tr>
                      <td colspan="8" class="muted">{{ i18n.t('common.noData') }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="importBatches"
              label="Import batches"
              [search]="searchOf('importBatches')"
              [sortBy]="sortByOf('importBatches')"
              [sortDir]="sortDirOf('importBatches')"
              [sortFields]="sortFields('importBatches')"
              [page]="pageOf('importBatches')"
              [pageSize]="pageSizeOf('importBatches')"
              [totalCount]="totalOf('importBatches')"
              (searchChange)="setSearchDraft('importBatches', $event)"
              (searchApply)="applyTableSearch('importBatches')"
              (sortByChange)="setSortBy('importBatches', $event)"
              (sortDirToggle)="toggleSortDir('importBatches')"
              (pageSizeChange)="changeTableSize('importBatches', $event)"
              (pageChange)="changeTablePage('importBatches', $event)"
            />
          </section>
        }
        @case ('audit') {
          <section class="card">
            <h2>{{ i18n.t('nav.auditGov') }}</h2>
            <div class="actions">
              <button type="button" (click)="verifyAudit()">{{ i18n.t('common.verify') }}</button>
              <a routerLink="/event-logs"
                ><button type="button" class="secondary">Event logs</button></a
              >
            </div>
            <form (ngSubmit)="applyAuditFilters()" class="form-grid">
              <label
                >Action<input
                  name="auditAction"
                  [(ngModel)]="auditAction"
                  placeholder="e.g. user.update"
              /></label>
              <label>Actor user ID<input name="auditActor" [(ngModel)]="auditActor" /></label>
              <label
                >Outcome<select name="auditOutcome" [(ngModel)]="auditOutcome">
                  <option value="">All</option>
                  <option>Success</option>
                  <option>Denied</option>
                  <option>Failed</option>
                </select></label
              >
              <label
                >From (UTC)<input name="auditFrom" type="datetime-local" [(ngModel)]="auditFrom"
              /></label>
              <label
                >To (UTC)<input name="auditTo" type="datetime-local" [(ngModel)]="auditTo"
              /></label>
              <label>Search<input name="auditSearch" [(ngModel)]="auditSearch" /></label>
              <label
                >Page size<select
                  name="auditPageSize"
                  [ngModel]="auditPageSize"
                  (ngModelChange)="changeAuditPageSize($event)"
                >
                  <option [ngValue]="10">10</option>
                  <option [ngValue]="20">20</option>
                  <option [ngValue]="50">50</option>
                </select></label
              >
              <div><button type="submit">Filter audit</button></div>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>#</th>
                    <th>Action</th>
                    <th>Resource</th>
                    <th>Actor</th>
                    <th>Outcome</th>
                    <th>Details</th>
                    <th>Time (UTC)</th>
                  </tr>
                </thead>
                <tbody>
                  @for (a of rows('audit'); track a.id) {
                    <tr>
                      <td>{{ a.sequenceNumber }}</td>
                      <td>{{ a.action }}</td>
                      <td>{{ a.resourceType }} {{ a.resourceId }}</td>
                      <td>{{ a.actorUserId || 'system' }}</td>
                      <td>{{ a.outcome }}</td>
                      <td>{{ a.detailsJson }}</td>
                      <td>{{ a.occurredAtUtc }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-pager
              [page]="auditPage()"
              [pageSize]="auditPageSize"
              [totalCount]="auditTotal()"
              (pageChange)="changeAuditPage($event)"
            />
            <h3>Retention policies</h3>
            <form (ngSubmit)="saveRetention()">
              <div class="form-grid">
                <label
                  >Data category<input name="retentionCategory" [(ngModel)]="retentionCategory"
                /></label>
                <label
                  >Retention days<input
                    name="retentionDays"
                    type="number"
                    [(ngModel)]="retentionDays"
                /></label>
              </div>
              <div class="actions">
                <button type="submit">Save retention policy</button>
                <button type="button" class="secondary" (click)="runRetentionCleanup()">
                  Run document cleanup
                </button>
              </div>
            </form>
            <table>
              <thead>
                <tr>
                  <th>Category</th>
                  <th>Days</th>
                </tr>
              </thead>
              <tbody>
                @for (r of rows('retention'); track r.id) {
                  <tr>
                    <td>{{ r.dataCategory }}</td>
                    <td>{{ r.retentionDays }}</td>
                  </tr>
                }
              </tbody>
            </table>
            <app-table-bar
              tableKey="retention"
              label="Retention policies"
              [search]="searchOf('retention')"
              [sortBy]="sortByOf('retention')"
              [sortDir]="sortDirOf('retention')"
              [sortFields]="sortFields('retention')"
              [page]="pageOf('retention')"
              [pageSize]="pageSizeOf('retention')"
              [totalCount]="totalOf('retention')"
              (searchChange)="setSearchDraft('retention', $event)"
              (searchApply)="applyTableSearch('retention')"
              (sortByChange)="setSortBy('retention', $event)"
              (sortDirToggle)="toggleSortDir('retention')"
              (pageSizeChange)="changeTableSize('retention', $event)"
              (pageChange)="changeTablePage('retention', $event)"
            />
          </section>
        }
        @case ('support-access') {
          <section class="card">
            <h2>{{ i18n.t('nav.support') }}</h2>
            <div class="form-grid">
              <label
                >Revoke reason<input name="grantRevokeReason" [(ngModel)]="grantRevokeReason"
              /></label>
            </div>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Purpose</th>
                    <th>Scope</th>
                    <th>Requested by</th>
                    <th>Approved by</th>
                    <th>Status</th>
                    <th>Expires</th>
                    <th>Revocation reason</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (g of rows('grants'); track g.id) {
                    <tr>
                      <td>{{ g.purpose }}</td>
                      <td>{{ g.scopePermissionsCsv }}</td>
                      <td>
                        <code style="font-size:.72rem">{{ g.requestedByUserId }}</code>
                      </td>
                      <td>
                        <code style="font-size:.72rem">{{ g.approvedByUserId || '-' }}</code>
                      </td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="g.status === 'Active'"
                          [class.status-pending]="g.status === 'Pending'"
                          >{{ g.status }}</span
                        >
                      </td>
                      <td>{{ g.expiresAtUtc }}</td>
                      <td>{{ g.revocationReason || '-' }}</td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="approveGrant(g.id)">
                          Approve</button
                        ><button type="button" class="secondary" (click)="revokeGrant(g.id)">
                          Revoke
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="grants"
              label="Support access grants"
              [search]="searchOf('grants')"
              [sortBy]="sortByOf('grants')"
              [sortDir]="sortDirOf('grants')"
              [sortFields]="sortFields('grants')"
              [page]="pageOf('grants')"
              [pageSize]="pageSizeOf('grants')"
              [totalCount]="totalOf('grants')"
              (searchChange)="setSearchDraft('grants', $event)"
              (searchApply)="applyTableSearch('grants')"
              (sortByChange)="setSortBy('grants', $event)"
              (sortDirToggle)="toggleSortDir('grants')"
              (pageSizeChange)="changeTableSize('grants', $event)"
              (pageChange)="changeTablePage('grants', $event)"
            />
          </section>
        }
        @case ('notifications') {
          <section class="card">
            <h2>{{ i18n.t('nav.notifications') }}</h2>
            <form (ngSubmit)="createNotification()">
              <div class="form-grid">
                <label
                  >Recipient<select
                    name="notificationRecipient"
                    [(ngModel)]="notificationRecipient"
                  >
                    <option value="">Select user</option>
                    @for (u of rows('userOptions'); track u.id) {
                      <option [value]="u.id">{{ u.displayName }} ({{ u.email }})</option>
                    }
                  </select></label
                >
                <label
                  >Template<input name="notificationTemplate" [(ngModel)]="notificationTemplate"
                /></label>
                <label
                  >Title<input name="notificationTitle" [(ngModel)]="notificationTitle"
                /></label>
                <label>Body<input name="notificationBody" [(ngModel)]="notificationBody" /></label>
                <label
                  >Link URL<input name="notificationLink" [(ngModel)]="notificationLink"
                /></label>
                <label
                  >Locale<select name="notificationLocale" [(ngModel)]="notificationLocale">
                    <option value="en">en</option>
                    <option value="bn-BD">bn-BD</option>
                  </select></label
                >
                <label
                  >Status filter<select
                    name="notificationStatusFilter"
                    [(ngModel)]="notificationStatusFilter"
                  >
                    <option value="">All</option>
                    <option>Unread</option>
                    <option>Read</option>
                    <option>Archived</option>
                  </select></label
                >
              </div>
              <button type="submit">Create notification</button>
            </form>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Title</th>
                    <th>Body</th>
                    <th>Link</th>
                    <th>Locale</th>
                    <th>Status</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (n of filteredNotifications(); track n.id) {
                    <tr>
                      <td>{{ n.title }}</td>
                      <td>{{ n.body }}</td>
                      <td>
                        @if (n.linkUrl) {
                          <a [href]="n.linkUrl" target="_blank" rel="noopener">{{ n.linkUrl }}</a>
                        } @else {
                          -
                        }
                      </td>
                      <td>{{ n.locale }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-active]="n.status === 'Read'"
                          [class.status-pending]="n.status === 'Unread'"
                          >{{ n.status }}</span
                        >
                      </td>
                      <td class="actions">
                        <button type="button" class="secondary" (click)="readNotification(n.id)">
                          Read</button
                        ><button
                          type="button"
                          class="secondary"
                          (click)="archiveNotification(n.id)"
                        >
                          Archive
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <app-table-bar
              tableKey="notifications"
              label="Notifications"
              [search]="searchOf('notifications')"
              [sortBy]="sortByOf('notifications')"
              [sortDir]="sortDirOf('notifications')"
              [sortFields]="sortFields('notifications')"
              [page]="pageOf('notifications')"
              [pageSize]="pageSizeOf('notifications')"
              [totalCount]="totalOf('notifications')"
              (searchChange)="setSearchDraft('notifications', $event)"
              (searchApply)="applyTableSearch('notifications')"
              (sortByChange)="setSortBy('notifications', $event)"
              (sortDirToggle)="toggleSortDir('notifications')"
              (pageSizeChange)="changeTableSize('notifications', $event)"
              (pageChange)="changeTablePage('notifications', $event)"
            />
          </section>
        }
        @case ('modules') {
          <section class="card">
            <h2>{{ i18n.t('nav.modules') }}</h2>
            <p class="muted">
              Tenant modules available from the module registry. Global disable overrides tenant
              enablement.
            </p>
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Module</th>
                    <th>Name</th>
                    <th>Version</th>
                    <th>Global</th>
                    <th>Tenant status</th>
                    <th>{{ i18n.t('common.actions') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (m of rows('modules'); track m.moduleId) {
                    <tr>
                      <td>{{ m.moduleId }}</td>
                      <td>{{ m.displayName }}</td>
                      <td>{{ m.version }}</td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-enabled]="m.isGlobalEnabled !== false"
                          [class.status-disabled]="m.isGlobalEnabled === false"
                          >{{ m.isGlobalEnabled === false ? 'Disabled globally' : 'Enabled' }}</span
                        >
                      </td>
                      <td>
                        <span
                          class="status-badge"
                          [class.status-enabled]="m.isEnabled"
                          [class.status-disabled]="!m.isEnabled"
                          >{{
                            m.isEnabled
                              ? 'Enabled'
                              : m.isGlobalEnabled === false
                                ? 'Globally Disabled'
                                : 'Disabled'
                          }}</span
                        >
                      </td>
                      <td class="actions">
                        <button
                          type="button"
                          class="secondary"
                          [disabled]="m.isGlobalEnabled === false || m.isEnabled"
                          (click)="setModule(m.moduleId, true)"
                        >
                          Enable
                        </button>
                        <button
                          type="button"
                          class="secondary"
                          [disabled]="m.isGlobalEnabled === false || !m.isEnabled"
                          (click)="setModule(m.moduleId, false)"
                        >
                          Disable
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
              <app-table-bar
                tableKey="modules"
                label="Modules"
                [search]="searchOf('modules')"
                [sortBy]="sortByOf('modules')"
                [sortDir]="sortDirOf('modules')"
                [sortFields]="sortFields('modules')"
                [page]="pageOf('modules')"
                [pageSize]="pageSizeOf('modules')"
                [totalCount]="totalOf('modules')"
                (searchChange)="setSearchDraft('modules', $event)"
                (searchApply)="applyTableSearch('modules')"
                (sortByChange)="setSortBy('modules', $event)"
                (sortDirToggle)="toggleSortDir('modules')"
                (pageSizeChange)="changeTableSize('modules', $event)"
                (pageChange)="changeTablePage('modules', $event)"
              />
            </div>
          </section>
        }
        @case ('security') {
          <section class="card">
            <h2>{{ i18n.t('nav.security') }}</h2>
            <h3>My profile</h3>
            <form (ngSubmit)="saveMyProfile()" class="form-grid">
              <label
                >Display name<input name="myDisplayName" [(ngModel)]="myDisplayName" required
              /></label>
              <label>Phone number<input name="myPhone" [(ngModel)]="myPhone" required /></label>
              <label
                >Preferred language<select name="myLanguage" [(ngModel)]="myLanguage">
                  <option value="en">en</option>
                  <option value="bn-BD">bn-BD</option>
                </select></label
              >
              <div><button type="submit">Save my profile</button></div>
            </form>
            <h3>Change my password</h3>
            <form (ngSubmit)="changeMyPassword()" class="form-grid">
              <label
                >Current password<input
                  name="currentPassword"
                  type="password"
                  [(ngModel)]="currentPassword"
                  required
              /></label>
              <label
                >New password<input
                  name="newPassword"
                  type="password"
                  [(ngModel)]="newPassword"
                  required
              /></label>
              <div><button type="submit">Change password</button></div>
            </form>
            <h3>MFA</h3>
            <button type="button" (click)="enrollMfa()">{{ i18n.t('auth.enrollMfa') }}</button>
            @if (mfaEnrollment()) {
              <pre class="code-block">{{ mfaEnrollment() }}</pre>
            }
            <form (ngSubmit)="verifyMfa()">
              <div class="form-grid">
                <label>MFA code<input name="mfaVerifyCode" [(ngModel)]="mfaVerifyCode" /></label>
              </div>
              <button type="submit">{{ i18n.t('auth.verifyMfa') }}</button>
            </form>
            <h3>Sessions</h3>
            <table>
              <thead>
                <tr>
                  <th>Session</th>
                  <th>Created</th>
                  <th>Expires</th>
                  <th>{{ i18n.t('common.actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (s of rows('sessions'); track s.id) {
                  <tr>
                    <td>{{ s.id }}</td>
                    <td>{{ s.createdAtUtc }}</td>
                    <td>{{ s.expiresAtUtc }}</td>
                    <td>
                      <button type="button" class="secondary" (click)="revokeSession(s.id)">
                        Revoke
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
            <app-table-bar
              tableKey="sessions"
              label="Sessions"
              [search]="searchOf('sessions')"
              [sortBy]="sortByOf('sessions')"
              [sortDir]="sortDirOf('sessions')"
              [sortFields]="sortFields('sessions')"
              [page]="pageOf('sessions')"
              [pageSize]="pageSizeOf('sessions')"
              [totalCount]="totalOf('sessions')"
              (searchChange)="setSearchDraft('sessions', $event)"
              (searchApply)="applyTableSearch('sessions')"
              (sortByChange)="setSortBy('sessions', $event)"
              (sortDirToggle)="toggleSortDir('sessions')"
              (pageSizeChange)="changeTableSize('sessions', $event)"
              (pageChange)="changeTablePage('sessions', $event)"
            />
          </section>
        }
      }
    </div>
  `,
})
export class AdminSectionComponent implements OnInit {
  readonly i18n = inject(I18nService);
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly authProxy = inject(AbpAuthService);
  private readonly auditProxy = inject(AuditService);
  private readonly authorizationProxy = inject(AuthorizationService);
  private readonly bulkProxy = inject(BulkService);
  private readonly communicationProxy = inject(CommunicationService);
  private readonly configurationProxy = inject(ConfigurationService);
  private readonly documentsProxy = inject(DocumentsService);
  private readonly governanceProxy = inject(GovernanceService);
  private readonly integrationsProxy = inject(IntegrationsService);
  private readonly jobsProxy = inject(JobsService);
  private readonly legalProxy = inject(LegalService);
  private readonly localizationProxy = inject(LocalizationService);
  private readonly modulesProxy = inject(ModulesService);
  private readonly numberingProxy = inject(NumberingService);
  private readonly organizationProxy = inject(OrganizationService);
  private readonly secretsProxy = inject(SecretsService);
  private readonly supportAccessProxy = inject(SupportAccessService);
  private readonly usersProxy = inject(UsersService);
  private readonly platformAdmin = inject(PlatformAdminService);
  private readonly workflowProxy = inject(WorkflowService);
  private readonly pagedApi = inject(PagedApiService);
  readonly section = signal('users');
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly data = signal<Record<string, any[]>>({});
  readonly usersPage = signal(1);
  readonly usersTotal = signal(0);
  readonly queuePage = signal(1);
  readonly queueTotal = signal(0);
  readonly auditPage = signal(1);
  readonly auditTotal = signal(0);
  readonly locPage = signal(1);
  readonly locTotal = signal(0);
  locPageSize = 20;
  readonly mfaEnrollment = signal('');
  readonly editingUserId = signal<string | null>(null);
  tuName = '';
  tuEmail = '';
  tuPhone = '';
  tuEmployee = '';
  tuLang = 'en';
  tuPassword = '';
  readonly dataScopes = [
    'Own',
    'Assigned',
    'DirectReports',
    'Team',
    'Department',
    'Branch',
    'BusinessUnit',
    'AllTenant',
    'Explicit',
  ];

  inviteEmail = '';
  inviteEmployeeId = '';
  inviteRoleId = '';
  inviteDataScope = 'Own';
  inviteLocale = 'en';
  usersSearch = '';
  selectedPermissions: string[] = [];
  inviteOrgUnitId = '';
  invitePositionId = '';
  usersPageSize = 20;
  usersStatusFilter = '';
  usersRoleFilter = '';
  usersOrgUnitFilter = '';
  usersSortBy = '';
  usersSortDir = 'asc';
  reportingEndDate = '2026-12-18';
  auditAction = '';
  auditActor = '';
  auditOutcome = '';
  auditFrom = '';
  auditTo = '';
  auditSearch = '';
  auditPageSize = 20;
  queueRecipient = '';
  editingDelegationId = '';
  editingProviderId = '';
  enqueueScheduledFor = '';
  readonly templatePreview = signal('');
  webhookSecretId = '';
  notificationLink = '';
  notificationStatusFilter = '';
  grantRevokeReason = 'Revoked via UI';
  documentRelatedType = '';
  documentRelatedId = '';
  legalResolveKey = 'annualLeaveDaysMin';
  legalResolveAsOf = '2026-12-18';
  readonly legalResolveResult = signal<any>(null);
  policyRuleKey = 'annualLeaveDaysMin';
  policyValue = 15;
  readonly policyValidateResult = signal<any>(null);
  renderTemplateKey = 'StatutoryNotice';
  renderLocale = 'en';
  renderAsOf = '2026-12-18';
  readonly renderResult = signal<any>(null);
  renderDataName = 'Sample Employee';
  renderDataDate = '2026-12-18';
  renderDataSubject = 'Statutory Notice';
  calendarHolidays: Array<{
    date: string;
    nameBn: string;
    nameEn: string;
    type: string;
    isRestDay: boolean;
  }> = [
    {
      date: '2026-02-21',
      nameBn: '\u09b6\u09b9\u09c0\u09a6 \u09a6\u09bf\u09ac\u09b8',
      nameEn: 'Language Martyrs Day',
      type: 'Statutory',
      isRestDay: true,
    },
    {
      date: '2026-03-26',
      nameBn: '\u09b8\u09cd\u09ac\u09be\u09a7\u09c0\u09a8\u09a4\u09be \u09a6\u09bf\u09ac\u09b8',
      nameEn: 'Independence Day',
      type: 'Statutory',
      isRestDay: true,
    },
    {
      date: '2026-05-01',
      nameBn: '\u09ae\u09c7 \u09a6\u09bf\u09ac\u09b8',
      nameEn: 'May Day',
      type: 'Statutory',
      isRestDay: true,
    },
  ];
  readonly selectedCalendarId = signal('');
  readonly calendarHolidaysView = signal<any[]>([]);
  calendarResolveAsOf = '2026-03-26';
  calendarResolveLocale = 'en';
  readonly calendarResolveResult = signal<any>(null);
  providerIsActive = true;
  pdfTitle =
    '\u09ac\u09be\u0982\u09b2\u09be \u09aa\u09bf\u09a1\u09bf\u098f\u09ab \u09aa\u09b0\u09c0\u0995\u09cd\u09b7\u09be';
  pdfBody =
    '\u09ac\u09be\u0982\u09b2\u09be \u09b2\u09c7\u0996\u09be \u09b0\u09c7\u09a8\u09cd\u09a1\u09be\u09b0\u09bf\u0982 \u09aa\u09b0\u09c0\u0995\u09cd\u09b7\u09be\u0964';
  pdfLocale = 'bn-BD';
  editingPolicyId = '';
  editingLimitId = '';
  myDisplayName = '';
  myPhone = '';
  myLanguage = 'en';
  currentPassword = '';
  newPassword = '';
  readonly pendingAction = signal<{ id: string; action: string; email: string } | null>(null);
  legalVersionNumber = 1;
  legalReviewRef = 'LEGAL-REVIEW-2026';
  legalVersionLabelsJson = '{}';
  statTemplateKey = '';
  statTemplateLocale = 'en';
  statTemplateVersion = 1;
  statTemplateTitle = '';
  statTemplateBody = '';
  statTemplateEffective = '2026-01-01';
  signoffRuleVersionId = '';
  signoffReviewerName = '';
  signoffReviewerOrg = '';
  signoffReference = '';
  signoffScope = 'Labour Act compliance';
  wfInstanceDetail = signal<any>(null);
  seqAllocationsSeqId = '';
  actionReason = '';
  editingUnitId = '';
  editingPositionId = '';
  editingRoleId = '';
  policyResourceType = 'Invoice';
  policyDataScope = 'Department';
  policyRoleId = '';
  policyMembershipId = '';
  policyConditionsJson = '{}';
  configResolveKey = '';
  configResolveBranch = '';
  configResolveModule = '';
  configResolveResult = signal<any>(null);
  configHistoryKey = '';
  configHistory = signal<any[]>([]);
  queueStatusFilter = '';
  selectedMail = signal<any>(null);
  mailAttempts = signal<any[]>([]);
  locModuleFilter = '';
  locLocaleFilter = '';
  locKeyFilter = '';
  locUrlFilterKey = '';
  readonly totals = signal<Record<string, number>>({});
  readonly tableState = signal<
    Record<
      string,
      { page: number; pageSize: number; search: string; sortBy: string; sortDir: string }
    >
  >({});
  private readonly tableDrafts: Record<string, string> = {};
  private readonly sortFieldMap: Record<string, string[]> = {
    units: ['code', 'name', 'type'],
    positions: ['code', 'title', 'grade'],
    reporting: [
      'employeeReference',
      'managerEmployeeReference',
      'relationshipType',
      'effectiveFrom',
    ],
    roles: ['code', 'name'],
    assignments: ['dataScope', 'createdAtUtc'],
    limits: ['currency', 'maxAmount'],
    delegations: ['startsAtUtc', 'endsAtUtc'],
    policies: ['resourceType', 'dataScope'],
    definitions: ['key', 'dataType'],
    secrets: ['name', 'version', 'lastRotatedAtUtc'],
    providers: ['host', 'fromAddress'],
    suppressions: ['email', 'reason', 'createdAtUtc'],
    templates: ['templateKey', 'locale', 'status'],
    ruleSets: ['code', 'name'],
    calendars: ['version', 'effectiveFrom'],
    legalTemplates: ['templateKey', 'locale', 'status'],
    signoffs: ['reviewerName', 'signedAtUtc'],
    wfDefinitions: ['code', 'name', 'version'],
    wfInstances: ['amount', 'status'],
    documents: ['fileName', 'category', 'version'],
    sequences: ['documentType', 'branchReference'],
    jobs: ['name', 'jobType', 'status'],
    apiClients: ['name', 'clientId'],
    webhooks: ['targetUrl', 'isActive'],
    importBatches: ['fileName', 'status', 'importType', 'createdAtUtc'],
    entitlements: ['featureKey', 'isEnabled'],
    retention: ['dataCategory', 'retentionDays'],
    grants: ['purpose', 'status'],
    notifications: ['title', 'status'],
    sessions: ['createdAtUtc', 'expiresAtUtc'],
    modules: ['moduleId', 'displayName', 'version'],
  };
  legalVersions = signal<any[]>([]);
  selectedRuleSetId = '';
  legalVersionEffective = '2026-01-01';
  legalVersionRulesJson = '[]';
  wfStatusFilter = '';
  wfRejectReason = 'Rejected via UI';
  docVersions = signal<any[]>([]);
  docVersionsTitle = '';
  jobExecutions = signal<any[]>([]);
  seqAllocations = signal<any[]>([]);
  webhookDeliveries = signal<any[]>([]);
  unitType = 'Department';
  unitCode = '';
  unitName = '';
  unitParentId = '';
  posCode = '';
  posTitle = '';
  posGrade = '';
  posUnitId = '';
  transferEmpRef = '';
  transferEmpName = '';
  transferUnitId = '';
  transferPositionId = '';
  transferDate = '2026-01-01';
  transferReason = '';
  reportEmpRef = '';
  reportMgrRef = '';
  reportType = 'Primary';
  reportFrom = '2026-01-01';
  reportTo = '';
  reportActing = false;
  reportDelegated = false;
  roleCode = '';
  roleName = '';
  rolePermissions = '';
  orgLookupRef = '';
  orgLookupAsOf = '2026-12-18';
  assignMembershipId = '';
  assignRoleId = '';
  assignDataScope = 'AllTenant';
  assignOrgUnitId = '';
  limitRoleId = '';
  limitPositionId = '';
  limitUserId = '';
  limitMaxAmount = 50000;
  limitCurrency = 'BDT';
  delegatorMembershipId = '';
  delegateMembershipId = '';
  delegationStart = '';
  delegationEnd = '';
  configKey = '';
  configScope = 'Tenant';
  configScopeRef = '';
  configValue = '';
  configEffective = '';
  configDefKey = '';
  configDefNameKey = '';
  configDefType = 'string';
  configDefDefault = '';
  configDefAllowedScopes = 'Platform,Tenant';
  configDefOverridable = true;
  configDefMandatory = false;
  configDefPattern = '';
  configDefSensitivity = 'Public';
  secretName = '';
  secretProviderKey = '';
  secretValue = '';
  rotateSecretId = '';
  rotateValue = '';
  testEmailTo = '';
  testEmailLocale = 'en';
  providerHost = '';
  providerPort = 587;
  providerTls = true;
  providerUsername = '';
  providerFromAddress = '';
  providerFromName = '';
  providerReplyTo = '';
  providerSecretId = '';
  enqueueTo = '';
  enqueueSubject = '';
  enqueueHtml = '';
  enqueueText = '';
  enqueueLocale = 'en';
  enqueuePriority = 5;
  suppressionEmail = '';
  suppressionReason = 'Manual';
  templateKey = '';
  templateLocale = 'en';
  templateSubject = '';
  templateHtml = '';
  templateText = '';
  editingTemplateId = '';
  resModule = 'Core';
  resKey = '';
  resLocale = 'en';
  resText = '';
  editingResourceId = '';
  locCheckResult = signal<any>(null);
  legalCode = '';
  legalJurisdiction = 'BD';
  legalSource = 'Bangladesh Labour Act, 2006 (as amended)';
  legalName = '';
  calendarVersion = 1;
  calendarEffectiveFrom = '2026-01-01';
  calendarHolidayDate = '2026-03-26';
  calendarNameBn = '';
  calendarNameEn = '';
  calendarType = 'Statutory';
  wfCode = '';
  wfName = '';
  wfVersion = 1;
  wfSteps = '[{"step":1}]';
  wfConditions = '{}';
  simCode = '';
  simAmount = 1000;
  submitCode = '';
  submitEntityType = 'ExpenseClaim';
  submitEntityId = '';
  submitAmount = 1000;
  submitCurrency = 'BDT';
  rejectComment = 'Rejected via UI';
  category = 'General';
  selectedFile: File | null = null;
  previousVersionId = '';
  seqModule = 'Core';
  seqDocType = '';
  seqBranch = 'DHK';
  seqYear = '2026';
  seqPrefix = 'INV';
  seqPadding = 4;
  seqGap = 'AllowGaps';
  seqHook = '';
  jobName = '';
  jobType = 'ScheduledTest';
  jobCron = '0 9 * * *';
  jobNextRun = '2026-12-20T09:00';
  jobTimeZone = 'Asia/Dhaka';
  jobRecurring = true;
  jobIdempotency = '';
  apiClientName = '';
  apiClientScopes = 'org.read';
  webhookEvents = 'user.created';
  webhookTarget = 'https://example.test/hook';
  entitlementFeature = 'module:hr.employees';
  entitlementEnabled = true;
  entitlementLimit: number | null = null;
  entitlementSource = 'Plan';
  entitlementExpires = '';
  importFile: File | null = null;
  importType = 'users';
  importMode = 'AllOrNothing';
  importLocale = 'en';
  importDryRun = true;
  importIdempotency = '';
  importResult = '';
  exportFormat = 'json';
  exportStatus = '';
  retentionCategory = 'Documents';
  retentionDays = 365;
  notificationRecipient = '';
  notificationTemplate = 'LeaveApproved';
  notificationTitle = '';
  notificationBody = '';
  notificationLocale = 'en';
  mfaVerifyCode = '';

  constructor() {
    this.route.data.subscribe((d) => {
      this.section.set((d['section'] as string) || 'users');
      void this.load();
    });
  }

  ngOnInit(): void {}

  headingKey(): string {
    const map: Record<string, string> = {
      users: 'nav.usersInvites',
      organization: 'nav.organization',
      roles: 'nav.roles',
      configuration: 'nav.configuration',
      'email-queue': 'nav.emailTemplates',
      localization: 'nav.localization',
      legal: 'nav.legal',
      workflows: 'nav.workflows',
      documents: 'nav.documents',
      numbering: 'nav.numbering',
      jobs: 'nav.jobs',
      integrations: 'nav.integrations',
      entitlements: 'nav.entitlements',
      bulk: 'nav.bulk',
      audit: 'nav.auditGov',
      'support-access': 'nav.support',
      notifications: 'nav.notifications',
      modules: 'nav.modules',
      security: 'nav.security',
    };
    return map[this.section()] ?? 'nav.dashboard';
  }

  rows(key: string): any[] {
    return this.data()[key] ?? [];
  }

  formatDate(value: string | null | undefined): string {
    if (!value) return '-';
    const d = new Date(value);
    return Number.isNaN(d.getTime()) ? value : d.toISOString().slice(0, 10);
  }

  unitLabel(id: string | null | undefined): string {
    if (!id) return '-';
    const u =
      this.rows('unitOptions').find((x) => x.id === id) ??
      this.rows('units').find((x) => x.id === id);
    return u ? `${u.code} - ${u.name}` : id;
  }

  hierarchyUnits(): any[] {
    const units = this.rows('units');
    const result: any[] = [];
    const visit = (parentId: string | null | undefined, depth: number, branch: string) => {
      const children = units.filter((u) => (u.parentId ?? null) === (parentId ?? null));
      children.forEach((child, index) => {
        result.push({ ...child, indent: '? '.repeat(depth), branch: branch + (index + 1) + '.' });
        visit(child.id, depth + 1, branch + (index + 1) + '.');
      });
    };
    visit(null, 0, '');
    units.forEach((u) => {
      if (!result.some((r) => r.id === u.id)) result.push({ ...u, indent: '', branch: '?' });
    });
    return result;
  }

  formatMoney(value: number | string | null | undefined): string {
    const num = Number(value ?? 0);
    return (
      new Intl.NumberFormat(this.i18n.locale() === 'bn-BD' ? 'bn-BD' : 'en-US', {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      }).format(num) + ' BDT'
    );
  }

  private async setRows(values: Record<string, any[]>): Promise<void> {
    this.data.set({ ...this.data(), ...values });
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      switch (this.section()) {
        case 'users': {
          const [usersResult, roles, units, positions, invitations] = await Promise.all([
            firstValueFrom(
              this.usersProxy.getUsers(
                this.usersPage(),
                this.usersPageSize,
                this.usersSearch || undefined,
                this.usersStatusFilter || undefined,
                this.usersRoleFilter || undefined,
                this.usersOrgUnitFilter || undefined,
                this.usersSortBy || undefined,
                this.usersSortDir || undefined,
              ),
            ),
            firstValueFrom(this.authorizationProxy.getRoles()).catch(() => []),
            firstValueFrom(this.organizationProxy.getOrgUnits()).catch(() => []),
            firstValueFrom(this.organizationProxy.getOrgPositions()).catch(() => []),
            firstValueFrom(this.usersProxy.getInvitations()).catch(() => []),
          ]);
          const users = Array.isArray(usersResult) ? usersResult : (usersResult?.items ?? []);
          this.usersTotal.set(
            Array.isArray(usersResult)
              ? usersResult.length
              : Number(usersResult?.totalCount ?? users.length),
          );
          await this.setRows({
            users: users || [],
            roles: roles || [],
            units: units || [],
            positions: positions || [],
            invitations: Array.isArray(invitations) ? invitations : [],
            roleOptions: roles || [],
            unitOptions: units || [],
            positionOptions: positions || [],
            userOptions: users || [],
          });
          if (!this.inviteRoleId && roles?.length) this.inviteRoleId = roles[0].id;
          break;
        }
        case 'organization': {
          const [units, positions, users, reporting, unitOptions, positionOptions, userOptions] =
            await Promise.all([
              this.getPaged('units', '/api/app/org/units'),
              this.getPaged('positions', '/api/app/org/positions'),
              firstValueFrom(this.usersProxy.getUsers(1, 100)).catch(() => []),
              this.getPaged('reporting', '/api/app/org/reporting'),
              this.getAll('/api/app/org/units'),
              this.getAll('/api/app/org/positions'),
              this.getAll('/api/app/users?page=1&pageSize=200').catch(() => []),
            ]);
          const normalizedUsers = Array.isArray(users) ? users : (users?.items ?? []);
          await this.setRows({
            units,
            positions,
            users: normalizedUsers,
            reporting,
            unitOptions,
            positionOptions,
            userOptions: userOptions.length ? userOptions : normalizedUsers,
          });
          break;
        }
        case 'roles': {
          const [
            roles,
            assignments,
            limits,
            delegations,
            units,
            permissions,
            users,
            positions,
            policies,
            roleOptions,
          ] = await Promise.all([
            this.getPaged('roles', '/api/app/roles'),
            this.getPaged('assignments', '/api/app/roles/assignments'),
            this.getPaged('limits', '/api/app/approval-limits'),
            this.getPaged('delegations', '/api/app/delegations'),
            firstValueFrom(this.organizationProxy.getOrgUnits()).catch(() => []),
            firstValueFrom(this.authorizationProxy.getPermissions()).catch(() => []),
            firstValueFrom(this.usersProxy.getUsers(1, 100)).catch(() => []),
            firstValueFrom(this.organizationProxy.getOrgPositions()).catch(() => []),
            this.getPaged('policies', '/api/app/data-access-policies'),
            firstValueFrom(this.authorizationProxy.getRoles()).catch(() => []),
          ]);
          const normalizedUnits = Array.isArray(units) ? units : [];
          const normalizedPositions = Array.isArray(positions) ? positions : [];
          const normalizedUsers = Array.isArray(users) ? users : (users?.items ?? []);
          await this.setRows({
            roles,
            assignments,
            limits,
            delegations,
            units: normalizedUnits,
            unitOptions: normalizedUnits,
            permissions: Array.isArray(permissions) ? permissions : [],
            users: normalizedUsers,
            userOptions: normalizedUsers,
            positions: normalizedPositions,
            positionOptions: normalizedPositions,
            roleOptions: Array.isArray(roleOptions) ? roleOptions : roles,
            policies,
          });
          break;
        }
        case 'configuration': {
          const [definitions, secrets] = await Promise.all([
            this.getPaged('definitions', '/api/app/config/definitions'),
            this.getPaged('secrets', '/api/app/secrets/'),
          ]);
          await this.setRows({ definitions, secrets });
          break;
        }
        case 'email-queue': {
          const [queue, templates, secrets, providers, suppressions] = await Promise.all([
            firstValueFrom(
              this.communicationProxy.getEmailQueue(
                this.queueStatusFilter || undefined,
                this.queuePage(),
                20,
                this.queueRecipient || undefined,
              ),
            ),
            this.getPaged('templates', '/api/app/communications/templates'),
            firstValueFrom(this.secretsProxy.getSecrets()).catch(() => []),
            this.getPaged('providers', '/api/app/email/providers'),
            this.getPaged('suppressions', '/api/app/email-queue/suppressions'),
          ]);
          this.queueTotal.set(Number(queue?.totalCount ?? queue?.items?.length ?? 0));
          await this.setRows({
            queue: queue?.items ?? [],
            templates,
            secrets: Array.isArray(secrets) ? secrets : [],
            providers,
            suppressions,
          });
          break;
        }
        case 'localization': {
          const result: any = await firstValueFrom(
            this.localizationProxy.getLocalizationResources(
              this.locModuleFilter || undefined,
              this.locLocaleFilter || undefined,
              this.locPage(),
              this.locPageSize,
            ),
          );
          const resources = Array.isArray(result) ? result : (result?.items ?? []);
          this.locTotal.set(
            Array.isArray(result) ? result.length : Number(result?.totalCount ?? resources.length),
          );
          await this.setRows({ resources });
          break;
        }
        case 'legal': {
          const [ruleSets, calendars, legalTemplates, signoffs] = await Promise.all([
            this.getPaged('ruleSets', '/api/app/legal/rule-sets'),
            this.getPaged('calendars', '/api/app/legal/calendars'),
            this.getPaged('legalTemplates', '/api/app/legal/templates'),
            this.getPaged('signoffs', '/api/app/legal/signoffs'),
          ]);
          await this.setRows({ ruleSets, calendars, legalTemplates, signoffs });
          break;
        }
        case 'workflows': {
          const [wfDefinitions, wfInstances] = await Promise.all([
            this.getPaged('wfDefinitions', '/api/app/workflow/definitions'),
            this.getPaged('wfInstances', '/api/app/workflow/instances'),
          ]);
          await this.setRows({ wfDefinitions, wfInstances });
          break;
        }
        case 'documents': {
          const documents = await this.getPaged('documents', '/api/app/documents/');
          await this.setRows({ documents });
          break;
        }
        case 'numbering': {
          const [sequences, unitOptions] = await Promise.all([
            this.getPaged('sequences', '/api/app/numbering/sequences'),
            this.getAll('/api/app/org/units').catch(() => []),
          ]);
          await this.setRows({ sequences, unitOptions });
          break;
        }
        case 'bulk': {
          const importBatches = await this.getPaged('importBatches', '/api/app/imports');
          await this.setRows({ importBatches });
          break;
        }
        case 'jobs': {
          const jobs = await this.getPaged('jobs', '/api/app/jobs/');
          await this.setRows({ jobs });
          break;
        }
        case 'integrations': {
          const [apiClients, webhooks] = await Promise.all([
            this.getPaged('apiClients', '/api/app/api-clients'),
            this.getPaged('webhooks', '/api/app/webhook-subscriptions'),
          ]);
          await this.setRows({ apiClients, webhooks });
          break;
        }
        case 'entitlements': {
          const entitlements = await this.getPaged('entitlements', '/api/app/entitlements');
          await this.setRows({ entitlements });
          break;
        }
        case 'audit': {
          const [auditResult, retention] = await Promise.all([
            firstValueFrom(
              this.auditProxy.getAudit(
                this.auditPage(),
                this.auditPageSize,
                this.auditAction || undefined,
                this.auditActor || undefined,
                this.auditOutcome || undefined,
                this.auditFrom ? new Date(this.auditFrom).toISOString() : undefined,
                this.auditTo ? new Date(this.auditTo).toISOString() : undefined,
                this.auditSearch || undefined,
              ),
            ),
            this.getPaged('retention', '/api/app/retention-policies'),
          ]);
          const audit = Array.isArray(auditResult) ? auditResult : (auditResult?.items ?? []);
          this.auditTotal.set(
            Array.isArray(auditResult)
              ? auditResult.length
              : Number(auditResult?.totalCount ?? audit.length),
          );
          await this.setRows({ audit: audit || [], retention });
          break;
        }
        case 'support-access': {
          const grants = await this.getPaged('grants', '/api/app/support-access/grants');
          await this.setRows({ grants });
          break;
        }
        case 'notifications': {
          const [notifications, users] = await Promise.all([
            this.getPaged('notifications', '/api/app/notifications'),
            firstValueFrom(this.usersProxy.getUsers(1, 100)).catch(() => []),
          ]);
          const normalizedUsers = Array.isArray(users) ? users : (users?.items ?? []);
          await this.setRows({
            notifications,
            users: normalizedUsers,
            userOptions: normalizedUsers,
          });
          if (!this.notificationRecipient && this.api.user()?.id)
            this.notificationRecipient = this.api.user()!.id;
          break;
        }
        case 'modules': {
          const result: any = await firstValueFrom(this.modulesProxy.getModules(1, 100));
          const modules = Array.isArray(result) ? result : (result?.items ?? []);
          this.setTotal('modules', Number(result?.totalCount ?? modules.length));
          await this.setRows({ modules });
          break;
        }
        case 'security': {
          const sessions = await this.getPaged('sessions', '/connect/sessions');
          await this.setRows({ sessions });
          const me: any = this.api.user();
          if (me) {
            this.myDisplayName = me.displayName || '';
            this.myPhone = (me as any).phoneNumber || '';
            this.myLanguage = me.preferredLanguage || 'en';
          }
          break;
        }
      }
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
    }
  }

  private tableStateOf(key: string): {
    page: number;
    pageSize: number;
    search: string;
    sortBy: string;
    sortDir: string;
  } {
    return (
      this.tableState()[key] ?? { page: 1, pageSize: 20, search: '', sortBy: '', sortDir: 'asc' }
    );
  }
  private patchTable(
    key: string,
    patch: Partial<{
      page: number;
      pageSize: number;
      search: string;
      sortBy: string;
      sortDir: string;
    }>,
  ): void {
    this.tableState.set({ ...this.tableState(), [key]: { ...this.tableStateOf(key), ...patch } });
  }
  pageOf(key: string): number {
    return this.tableStateOf(key).page;
  }
  pageSizeOf(key: string): number {
    return this.tableStateOf(key).pageSize;
  }
  totalOf(key: string): number {
    return this.totals()[key] ?? 0;
  }
  searchOf(key: string): string {
    return this.tableDrafts[key] ?? this.tableStateOf(key).search;
  }
  sortByOf(key: string): string {
    return this.tableStateOf(key).sortBy;
  }
  sortDirOf(key: string): string {
    return this.tableStateOf(key).sortDir;
  }
  sortFields(key: string): string[] {
    return this.sortFieldMap[key] ?? [];
  }
  setSearchDraft(key: string, value: string): void {
    this.tableDrafts[key] = value;
  }
  applyTableSearch(key: string): void {
    this.patchTable(key, { page: 1, search: (this.tableDrafts[key] ?? '').trim() });
    void this.load();
  }
  changeTablePage(key: string, page: number): void {
    this.patchTable(key, { page });
    void this.load();
  }
  changeTableSize(key: string, size: number): void {
    this.patchTable(key, { page: 1, pageSize: Number(size) || 20 });
    void this.load();
  }
  setSortBy(key: string, field: string): void {
    this.patchTable(key, { page: 1, sortBy: field });
    void this.load();
  }
  toggleSortDir(key: string): void {
    this.patchTable(key, {
      page: 1,
      sortDir: this.tableStateOf(key).sortDir === 'asc' ? 'desc' : 'asc',
    });
    void this.load();
  }
  private setTotal(key: string, total: number): void {
    this.totals.set({ ...this.totals(), [key]: total });
  }
  private tableQuery(key: string): Record<string, any> {
    const state = this.tableStateOf(key);
    const params: Record<string, any> = { page: state.page, pageSize: state.pageSize };
    if (state.search) params['search'] = state.search;
    if (state.sortBy) {
      params['sortBy'] = state.sortBy;
      params['sortDir'] = state.sortDir;
    }
    return params;
  }
  private async getAll(url: string): Promise<any[]> {
    const result: any = await firstValueFrom(this.pagedApi.get(url));
    return Array.isArray(result) ? result : (result?.items ?? []);
  }
  private async getPaged(key: string, url: string): Promise<any[]> {
    const result: any = await firstValueFrom(this.pagedApi.get(url, this.tableQuery(key)));
    if (Array.isArray(result)) {
      this.setTotal(key, result.length);
      return result;
    }
    const items = result?.items ?? [];
    this.setTotal(key, Number(result?.totalCount ?? items.length));
    if (result?.page && result.page !== this.tableStateOf(key).page)
      this.patchTable(key, { page: Number(result.page) });
    return items;
  }

  applyUserSearch(): void {
    this.usersPage.set(1);
    void this.load();
  }
  togglePermission(code: string, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.selectedPermissions = checked
      ? Array.from(new Set([...this.selectedPermissions, code]))
      : this.selectedPermissions.filter((c) => c !== code);
  }
  userByMembership(membershipId: string | null | undefined): string {
    if (!membershipId) return '-';
    const u =
      this.rows('userOptions').find((x) => x.membershipId === membershipId) ??
      this.rows('users').find((x) => x.membershipId === membershipId);
    return u ? `${u.displayName} (${u.email})` : membershipId;
  }
  roleLabel(roleId: string | null | undefined): string {
    if (!roleId) return '-';
    return (
      this.rows('roleOptions').find((r) => r.id === roleId)?.code ||
      this.rows('roleOptions').find((r) => r.id === roleId)?.name ||
      this.rows('roles').find((r) => r.id === roleId)?.code ||
      roleId
    );
  }
  positionLabel(positionId: string | null | undefined): string {
    if (!positionId) return '-';
    return (
      this.rows('positionOptions').find((p) => p.id === positionId)?.title ||
      this.rows('positions').find((p) => p.id === positionId)?.title ||
      positionId
    );
  }
  limitTarget(l: any): string {
    if (l.roleId) return 'Role: ' + this.roleLabel(l.roleId);
    if (l.positionId) return 'Position: ' + this.positionLabel(l.positionId);
    if (l.userId) {
      const u =
        this.rows('userOptions').find((x) => x.id === l.userId) ??
        this.rows('users').find((x) => x.id === l.userId);
      return 'User: ' + (u ? u.displayName + ' (' + u.email + ')' : l.userId);
    }
    return '-';
  }
  onTransferUserChange(empRef: string): void {
    const u =
      this.rows('userOptions').find(
        (x) => (x.employeeId || x.employeeReference || x.id) === empRef,
      ) ?? this.rows('users').find((x) => (x.employeeId || x.employeeReference || x.id) === empRef);
    if (u) this.transferEmpName = u.displayName;
  }
  deleteUnit(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.organizationProxy.deleteOrgUnitsById(id)),
      'Organization unit deleted',
    );
  }
  removeAssignment(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.authorizationProxy.deleteRolesAssignmentsById(id)),
      'Role assignment removed',
    );
  }
  async lookupOrgHistory(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      const ref = this.orgLookupRef;
      const [assignment, history, reporting] = await Promise.all([
        firstValueFrom(
          this.organizationProxy.getOrgEmployeesByReferenceAssignment(
            ref,
            this.orgLookupAsOf || undefined,
          ),
        ).catch(() => null),
        firstValueFrom(this.organizationProxy.getOrgEmployeesByReferenceAssignments(ref)).catch(
          () => [],
        ),
        firstValueFrom(
          this.organizationProxy.getOrgEmployeesByReferenceReporting(
            ref,
            this.orgLookupAsOf || undefined,
          ),
        ).catch(() => []),
      ]);
      await this.setRows({
        orgAssignment: assignment ? [assignment] : [],
        orgHistory: Array.isArray(history) ? history : [],
        orgReporting: Array.isArray(reporting) ? reporting : [],
      });
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  changeUsersPage(page: number): void {
    this.usersPage.set(page);
    void this.load();
  }

  changeQueuePage(page: number): void {
    this.queuePage.set(page);
    void this.load();
  }

  applyQueueFilters(): void {
    this.queuePage.set(1);
    void this.load();
  }

  changeAuditPage(page: number): void {
    this.auditPage.set(page);
    void this.load();
  }

  changeAuditPageSize(size: number): void {
    this.auditPageSize = Number(size) || 20;
    this.auditPage.set(1);
    void this.load();
  }

  applyAuditFilters(): void {
    this.auditPage.set(1);
    void this.load();
  }

  private async run(action: () => Promise<unknown>, success = 'Saved'): Promise<void> {
    this.error.set('');
    this.message.set('');
    this.loading.set(true);
    try {
      await action();
      this.message.set(success);
      await this.load();
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
    }
  }

  inviteUser(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.usersProxy.postInvitations({
            email: this.inviteEmail || null,
            employeeId: this.inviteEmployeeId || null,
            roleId: this.inviteRoleId,
            dataScope: this.inviteDataScope,
            orgUnitId: this.inviteOrgUnitId || null,
            positionId: this.invitePositionId || null,
            locale: this.inviteLocale,
          }),
        ),
      'Invitation queued',
    );
  }

  editTenantUser(u: any): void {
    this.editingUserId.set(u.id);
    this.tuName = u.displayName || '';
    this.tuEmail = u.email || '';
    this.tuPhone = u.phoneNumber || '';
    this.tuEmployee = u.employeeId || '';
    this.tuLang = u.preferredLanguage || 'en';
    this.tuPassword = '';
  }

  async saveTenantUser(): Promise<void> {
    const id = this.editingUserId();
    if (!id) return;
    await this.run(async () => {
      await firstValueFrom(
        this.platformAdmin.updateTenantUser(id, {
          displayName: this.tuName,
          email: this.tuEmail,
          phoneNumber: this.tuPhone,
          employeeId: this.tuEmployee || null,
          preferredLanguage: this.tuLang,
          status: null,
        }),
      );
      this.editingUserId.set(null);
    }, 'User updated');
  }

  async resetTenantUserPassword(): Promise<void> {
    const id = this.editingUserId();
    if (!id) return;
    await this.run(async () => {
      await firstValueFrom(
        this.platformAdmin.resetTenantUserPassword(id, { newPassword: this.tuPassword }),
      );
      this.tuPassword = '';
    }, 'Password reset');
  }

  async toggleTenantUserMfa(u: any): Promise<void> {
    await this.run(
      () => firstValueFrom(this.platformAdmin.setTenantUserMfa(u.id, { enabled: !u.mfaEnabled })),
      `MFA ${u.mfaEnabled ? 'disabled' : 'enabled'}`,
    );
  }

  isSelf(u: any): boolean {
    return !!u?.id && u.id === this.api.user()?.id;
  }

  changeUsersPageSize(size: number): void {
    this.usersPageSize = Number(size) || 20;
    this.usersPage.set(1);
    void this.load();
  }

  requestUserAction(u: any, action: string): void {
    if (this.isSelf(u)) {
      this.error.set('You cannot suspend, disable, or terminate your own account.');
      return;
    }
    this.actionReason = '';
    this.pendingAction.set({ id: u.id, action, email: u.email || u.displayName });
  }

  confirmUserAction(): Promise<void> {
    const pa = this.pendingAction();
    if (!pa) return Promise.resolve();
    return this.run(async () => {
      const request = { reason: this.actionReason || `${pa.action} via tenant admin UI` };
      const call =
        pa.action === 'suspend'
          ? this.usersProxy.postUsersByIdSuspend(pa.id, request)
          : pa.action === 'disable'
            ? this.usersProxy.postUsersByIdDisable(pa.id, request)
            : pa.action === 'reactivate'
              ? this.usersProxy.postUsersByIdReactivate(pa.id, request)
              : this.usersProxy.postUsersByIdTerminate(pa.id, request);
      await firstValueFrom(call);
      this.pendingAction.set(null);
      this.actionReason = '';
    }, `User ${pa.action} done`);
  }

  resendInvitation(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.usersProxy.postInvitationsByIdResend(id)),
      'Invitation resent',
    );
  }

  cancelInvitation(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.usersProxy.postInvitationsByIdCancel(id)),
      'Invitation cancelled',
    );
  }

  createUnit(): Promise<void> {
    const body = {
      type: this.unitType,
      code: this.unitCode,
      name: this.unitName,
      parentId: this.unitParentId || null,
    };
    return this.run(
      () =>
        firstValueFrom(
          this.editingUnitId
            ? this.organizationProxy.putOrgUnitsById(this.editingUnitId, body)
            : this.organizationProxy.postOrgUnits(body),
        ),
      this.editingUnitId ? 'Organization unit updated' : 'Organization unit created',
    ).then(() => this.cancelEditUnit());
  }

  editUnit(u: any): void {
    this.editingUnitId = u.id;
    this.unitType = u.type;
    this.unitCode = u.code;
    this.unitName = u.name;
    this.unitParentId = u.parentId ?? '';
  }

  cancelEditUnit(): void {
    this.editingUnitId = '';
    this.unitCode = '';
    this.unitName = '';
    this.unitParentId = '';
  }

  deletePosition(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.organizationProxy.deleteOrgPositionsById(id)),
      'Position deleted',
    );
  }

  endReporting(r: any): Promise<void> {
    if (!this.reportingEndDate) {
      this.error.set('Select an end date for the reporting line.');
      return Promise.resolve();
    }
    return this.run(
      () =>
        firstValueFrom(
          this.organizationProxy.putOrgReportingByIdEnd(r.id, {
            effectiveTo: this.reportingEndDate,
          }),
        ),
      'Reporting line ended',
    );
  }

  deleteReporting(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.organizationProxy.deleteOrgReportingById(id)),
      'Reporting line deleted',
    );
  }

  createPosition(): Promise<void> {
    const body = {
      code: this.posCode,
      title: this.posTitle,
      grade: this.posGrade || null,
      organizationUnitId: this.posUnitId || null,
    };
    return this.run(
      () =>
        firstValueFrom(
          this.editingPositionId
            ? this.organizationProxy.putOrgPositionsById(this.editingPositionId, body)
            : this.organizationProxy.postOrgPositions(body),
        ),
      this.editingPositionId ? 'Position updated' : 'Position created',
    ).then(() => this.cancelEditPosition());
  }

  editPosition(p: any): void {
    this.editingPositionId = p.id;
    this.posCode = p.code;
    this.posTitle = p.title;
    this.posGrade = p.grade ?? '';
    this.posUnitId = p.organizationUnitId ?? '';
  }

  cancelEditPosition(): void {
    this.editingPositionId = '';
    this.posCode = '';
    this.posTitle = '';
    this.posGrade = '';
    this.posUnitId = '';
  }

  createTransfer(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.organizationProxy.postOrgTransfers({
            employeeReference: this.transferEmpRef,
            employeeName: this.transferEmpName || null,
            targetOrgUnitId: this.transferUnitId,
            positionId: this.transferPositionId || null,
            effectiveFrom: this.transferDate,
            reason: this.transferReason || null,
          }),
        ),
      'Transfer saved',
    );
  }

  createReporting(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.organizationProxy.postOrgReporting({
            employeeReference: this.reportEmpRef,
            managerEmployeeReference: this.reportMgrRef,
            relationshipType: this.reportType,
            effectiveFrom: this.reportFrom,
            effectiveTo: this.reportTo || null,
            isActing: this.reportActing,
            isDelegated: this.reportDelegated,
          }),
        ),
      'Reporting line saved',
    );
  }

  createRole(): Promise<void> {
    const permissionCodes = this.selectedPermissions.length
      ? this.selectedPermissions
      : this.rolePermissions
          .split(',')
          .map((x) => x.trim())
          .filter(Boolean);
    return this.run(
      () =>
        firstValueFrom(
          this.editingRoleId
            ? this.authorizationProxy.putRolesById(this.editingRoleId, {
                name: this.roleName,
                permissionCodes,
              })
            : this.authorizationProxy.postRoles({
                code: this.roleCode,
                name: this.roleName,
                permissionCodes,
              }),
        ),
      this.editingRoleId ? 'Role updated' : 'Role created',
    ).then(() => this.cancelEditRole());
  }

  async editRole(r: any): Promise<void> {
    this.error.set('');
    try {
      const permissions = await firstValueFrom(
        this.authorizationProxy.getRolesByIdPermissions(r.id),
      );
      this.editingRoleId = r.id;
      this.roleCode = r.code;
      this.roleName = r.name;
      this.selectedPermissions = Array.isArray(permissions)
        ? permissions.map((p: any) => p.code)
        : [];
      this.rolePermissions = this.selectedPermissions.join(', ');
      this.data.update((d) => ({ ...d }));
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  cancelEditRole(): void {
    this.editingRoleId = '';
    this.roleCode = '';
    this.roleName = '';
    this.rolePermissions = '';
    this.selectedPermissions = [];
  }

  deleteRole(r: any): Promise<void> {
    return this.run(
      () => firstValueFrom(this.authorizationProxy.deleteRolesById(r.id)),
      'Role deleted',
    );
  }

  deleteLimit(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.authorizationProxy.deleteApprovalLimitsById(id)),
      'Approval limit deleted',
    );
  }

  revokeDelegation(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.authorizationProxy.postDelegationsByIdRevoke(id)),
      'Delegation revoked',
    );
  }

  createDataPolicy(): Promise<void> {
    const body = {
      roleId: this.policyRoleId || null,
      membershipId: this.policyMembershipId || null,
      resourceType: this.policyResourceType,
      dataScope: this.policyDataScope,
      conditionsJson: this.policyConditionsJson || '{}',
    };
    return this.run(
      () =>
        firstValueFrom(
          this.editingPolicyId
            ? this.authorizationProxy.putDataAccessPoliciesById(this.editingPolicyId, body)
            : this.authorizationProxy.postDataAccessPolicies(body),
        ),
      this.editingPolicyId ? 'Data access policy updated' : 'Data access policy created',
    ).then(() => this.cancelEditPolicy());
  }

  editPolicy(p: any): void {
    this.editingPolicyId = p.id;
    this.policyResourceType = p.resourceType || '';
    this.policyDataScope = p.dataScope || 'Department';
    this.policyRoleId = p.roleId || '';
    this.policyMembershipId = p.membershipId || '';
    this.policyConditionsJson = p.conditionsJson || '{}';
  }

  cancelEditPolicy(): void {
    this.editingPolicyId = '';
    this.policyResourceType = 'Invoice';
    this.policyDataScope = 'Department';
    this.policyRoleId = '';
    this.policyMembershipId = '';
    this.policyConditionsJson = '{}';
  }

  deletePolicy(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.authorizationProxy.deleteDataAccessPoliciesById(id)),
      'Data access policy deleted',
    );
  }

  assignRole(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.authorizationProxy.postRolesAssignments({
            membershipId: this.assignMembershipId,
            roleId: this.assignRoleId,
            dataScope: this.assignDataScope,
            orgUnitId: this.assignOrgUnitId || null,
          }),
        ),
      'Role assigned',
    );
  }

  createLimit(): Promise<void> {
    const body = {
      roleId: this.limitRoleId || null,
      positionId: this.limitPositionId || null,
      userId: this.limitUserId || null,
      maxAmount: Number(this.limitMaxAmount),
      currency: this.limitCurrency,
    };
    return this.run(
      () =>
        firstValueFrom(
          this.editingLimitId
            ? this.authorizationProxy.putApprovalLimitsById(this.editingLimitId, body)
            : this.authorizationProxy.postApprovalLimits(body),
        ),
      this.editingLimitId ? 'Approval limit updated' : 'Approval limit created',
    ).then(() => this.cancelEditLimit());
  }

  editLimit(l: any): void {
    this.editingLimitId = l.id;
    this.limitRoleId = l.roleId || '';
    this.limitPositionId = l.positionId || '';
    this.limitUserId = l.userId || '';
    this.limitMaxAmount = Number(l.maxAmount ?? 0);
    this.limitCurrency = l.currency || 'BDT';
  }

  cancelEditLimit(): void {
    this.editingLimitId = '';
    this.limitRoleId = '';
    this.limitPositionId = '';
    this.limitUserId = '';
    this.limitMaxAmount = 50000;
    this.limitCurrency = 'BDT';
  }

  createDelegation(): Promise<void> {
    const body = {
      delegatorMembershipId: this.delegatorMembershipId,
      delegateMembershipId: this.delegateMembershipId,
      startsAtUtc: new Date(this.delegationStart).toISOString(),
      endsAtUtc: new Date(this.delegationEnd).toISOString(),
      scopeJson: '{}',
    };
    return this.run(
      () =>
        firstValueFrom(
          this.editingDelegationId
            ? this.authorizationProxy.putDelegationsById(this.editingDelegationId, body)
            : this.authorizationProxy.postDelegations(body),
        ),
      this.editingDelegationId ? 'Delegation updated' : 'Delegation created',
    ).then(() => this.cancelEditDelegation());
  }

  editDelegation(d: any): void {
    this.editingDelegationId = d.id;
    this.delegatorMembershipId = d.delegatorMembershipId || '';
    this.delegateMembershipId = d.delegateMembershipId || '';
    this.delegationStart = d.startsAtUtc ? String(d.startsAtUtc).slice(0, 16) : '';
    this.delegationEnd = d.endsAtUtc ? String(d.endsAtUtc).slice(0, 16) : '';
  }

  cancelEditDelegation(): void {
    this.editingDelegationId = '';
    this.delegatorMembershipId = '';
    this.delegateMembershipId = '';
    this.delegationStart = '';
    this.delegationEnd = '';
  }

  async resolveConfig(): Promise<void> {
    if (!this.configResolveKey) {
      this.error.set('Select a configuration key to resolve.');
      return;
    }
    this.error.set('');
    this.message.set('');
    try {
      const result = await firstValueFrom(
        this.configurationProxy.getConfigResolve(
          this.configResolveKey,
          this.configResolveBranch || undefined,
          this.configResolveModule || undefined,
        ),
      );
      this.configResolveResult.set(result);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async loadConfigHistory(key: string): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      const history = await firstValueFrom(this.configurationProxy.getConfigHistory(key));
      this.configHistoryKey = key;
      this.configHistory.set(Array.isArray(history) ? history : []);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  createConfigDefinition(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.configurationProxy.postConfigDefinitions({
            key: this.configDefKey,
            displayNameKey: this.configDefNameKey || this.configDefKey,
            descriptionKey: this.configDefNameKey || this.configDefKey,
            dataType: this.configDefType,
            defaultValue: this.configDefDefault,
            allowedScopesCsv: this.configDefAllowedScopes,
            isOverridable: this.configDefOverridable,
            isMandatoryMinimum: this.configDefMandatory,
            validationPattern: this.configDefPattern || null,
            sensitivity: this.configDefSensitivity,
          }),
        ),
      'Configuration definition created',
    ).then(() => {
      this.configDefKey = '';
      this.configDefNameKey = '';
      this.configDefDefault = '';
      this.configDefPattern = '';
    });
  }

  changeQueueStatus(status: string): void {
    this.queueStatusFilter = status;
    this.queuePage.set(1);
    void this.load();
  }

  async inspectMail(m: any): Promise<void> {
    this.error.set('');
    try {
      const [detail, attempts] = await Promise.all([
        firstValueFrom(this.communicationProxy.getEmailQueueById(m.id)),
        firstValueFrom(this.communicationProxy.getEmailQueueByIdAttempts(m.id)).catch(() => []),
      ]);
      this.selectedMail.set({ ...m, ...(detail || {}) });
      this.mailAttempts.set(Array.isArray(attempts) ? attempts : []);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  editTemplate(t: any): void {
    this.editingTemplateId = t.id;
    this.templateKey = t.templateKey;
    this.templateLocale = t.locale;
    this.templateSubject = t.subject || '';
    this.templateHtml = t.html || '';
    this.templateText = t.text || '';
  }

  cancelEditTemplate(): void {
    this.editingTemplateId = '';
    this.templateKey = '';
    this.templateSubject = '';
    this.templateHtml = '';
    this.templateText = '';
  }

  applyLocalizationFilters(): void {
    this.locPage.set(1);
    void this.load();
  }
  changeLocPage(page: number): void {
    this.locPage.set(page);
    void this.load();
  }

  filteredResources(): any[] {
    const key = (this.locKeyFilter || '').trim().toLowerCase();
    if (!key) return this.rows('resources');
    return this.rows('resources').filter(
      (r) =>
        String(r.resourceKey || '')
          .toLowerCase()
          .includes(key) ||
        String(r.text || '')
          .toLowerCase()
          .includes(key),
    );
  }

  async renderBanglaPdf(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      const blob = (await firstValueFrom(
        this.localizationProxy.postLocalizationPdf(
          { title: this.pdfTitle, body: this.pdfBody, locale: this.pdfLocale },
          { responseType: 'blob' as any },
        ),
      )) as Blob;
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `sample-${this.pdfLocale}.pdf`;
      a.click();
      URL.revokeObjectURL(url);
      this.message.set('Sample Bangla PDF rendered and downloaded');
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async checkMissingTranslations(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      const result = await firstValueFrom(this.localizationProxy.getLocalizationCheck());
      this.locCheckResult.set(result);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  editResource(r: any): void {
    this.editingResourceId = r.id;
    this.resModule = r.module || 'Core';
    this.resKey = r.resourceKey || '';
    this.resLocale = r.locale || 'en';
    this.resText = r.text || '';
  }

  cancelEditResource(): void {
    this.editingResourceId = '';
    this.resKey = '';
    this.resText = '';
  }

  saveConfig(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.configurationProxy.putConfigValues({
            key: this.configKey,
            scope: this.configScope,
            scopeReference: this.configScopeRef,
            value: this.configValue,
            effectiveFromUtc: this.configEffective || null,
          }),
        ),
      'Configuration saved',
    );
  }

  saveSecret(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.secretsProxy.postSecrets({
            name: this.secretName,
            providerKey: this.secretProviderKey || this.secretName,
            value: this.secretValue,
          }),
        ),
      'Secret saved',
    );
  }

  rotateSecret(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.secretsProxy.postSecretsByIdRotate(this.rotateSecretId, { value: this.rotateValue }),
        ),
      'Secret rotated',
    );
  }

  sendTestEmail(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.communicationProxy.postEmailTest({
            toAddress: this.testEmailTo,
            locale: this.testEmailLocale,
          }),
        ),
      'Test email queued',
    );
  }

  saveProvider(): Promise<void> {
    if (!this.providerHost.trim() || !this.providerFromAddress.trim()) {
      this.error.set('SMTP host and from address are required.');
      this.message.set('');
      return Promise.resolve();
    }
    if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(this.providerFromAddress.trim())) {
      this.error.set('From address must be a valid email address.');
      this.message.set('');
      return Promise.resolve();
    }
    this.error.set('');
    const body = {
      host: this.providerHost,
      port: Number(this.providerPort),
      useTls: this.providerTls,
      username: this.providerUsername,
      fromAddress: this.providerFromAddress,
      fromName: this.providerFromName,
      replyTo: this.providerReplyTo,
      secretReferenceId: this.providerSecretId || null,
      maxPerCycle: 50,
      isActive: this.providerIsActive,
    };
    return this.run(
      () =>
        firstValueFrom(
          this.editingProviderId
            ? this.communicationProxy.putEmailProvidersById(this.editingProviderId, body)
            : this.communicationProxy.postEmailProviders(body),
        ),
      this.editingProviderId ? 'Provider updated' : 'Provider saved',
    ).then(() => this.cancelEditProvider());
  }

  editProvider(p: any): void {
    this.editingProviderId = p.id;
    this.providerHost = p.host || '';
    this.providerPort = Number(p.port ?? 587);
    this.providerTls = !!p.useTls;
    this.providerUsername = p.username || '';
    this.providerFromAddress = p.fromAddress || '';
    this.providerFromName = p.fromName || '';
    this.providerReplyTo = p.replyTo || '';
    this.providerSecretId = p.secretReferenceId || '';
    this.providerIsActive = p.isActive !== false;
  }

  cancelEditProvider(): void {
    this.editingProviderId = '';
    this.providerHost = '';
    this.providerPort = 587;
    this.providerTls = true;
    this.providerUsername = '';
    this.providerFromAddress = '';
    this.providerFromName = '';
    this.providerReplyTo = '';
    this.providerSecretId = '';
    this.providerIsActive = true;
  }

  deleteProvider(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.communicationProxy.deleteEmailProvidersById(id)),
      'Provider deleted',
    );
  }

  toggleProvider(p: any): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.communicationProxy.putEmailProvidersById(p.id, {
            host: p.host,
            port: Number(p.port ?? 587),
            useTls: !!p.useTls,
            username: p.username || '',
            fromAddress: p.fromAddress,
            fromName: p.fromName || '',
            replyTo: p.replyTo || '',
            secretReferenceId: p.secretReferenceId || null,
            maxPerCycle: Number(p.maxPerCycle ?? 50),
            isActive: !p.isActive,
          }),
        ),
      p.isActive ? 'Provider deactivated' : 'Provider activated',
    );
  }

  removeSuppression(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.communicationProxy.deleteEmailQueueSuppressionsById(id)),
      'Suppression removed',
    );
  }

  previewTemplate(t: any): void {
    const sample: Record<string, string> = {
      name: 'Sample User',
      tenant: 'DEMO',
      token: 'SAMPLE-TOKEN',
      expires: '7 days',
      date: new Date().toISOString().slice(0, 10),
    };
    const render = (value: string) =>
      String(value || '').replace(/\{\{(\w+)\}\}/g, (_, k) => sample[k] ?? `{{${k}}}`);
    this.templatePreview.set(
      `Subject: ${render(t.subject)}\n\nHTML:\n${render(t.html)}\n\nText:\n${render(t.text)}`,
    );
  }

  enqueueCustom(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.communicationProxy.postCommunicationsEnqueue({
            toAddress: this.enqueueTo,
            subject: this.enqueueSubject,
            htmlBody: this.enqueueHtml,
            textBody: this.enqueueText,
            locale: this.enqueueLocale,
            priority: Number(this.enqueuePriority),
            scheduledForUtc: this.enqueueScheduledFor
              ? new Date(this.enqueueScheduledFor).toISOString()
              : null,
          }),
        ),
      'Email queued',
    );
  }

  addSuppression(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.communicationProxy.postEmailQueueSuppressions({
            email: this.suppressionEmail,
            reason: this.suppressionReason,
          }),
        ),
      'Suppression added',
    );
  }

  cancelMail(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.communicationProxy.postEmailQueueByIdCancel(id)),
      'Email cancelled',
    );
  }

  retryMail(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.communicationProxy.postEmailQueueByIdRetry(id)),
      'Email retried',
    );
  }

  saveTemplate(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.communicationProxy.postCommunicationsTemplates({
            module: 'Core',
            templateKey: this.templateKey,
            locale: this.templateLocale,
            subject: this.templateSubject,
            html: this.templateHtml,
            text: this.templateText,
          }),
        ),
      'Template saved',
    );
  }

  publishTemplate(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.communicationProxy.postCommunicationsTemplatesByIdPublish(id)),
      'Template published',
    );
  }

  saveResource(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.localizationProxy.postLocalizationResources({
            module: this.resModule,
            key: this.resKey,
            locale: this.resLocale,
            text: this.resText,
          }),
        ),
      'Localization resource created',
    );
  }

  publishResource(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.localizationProxy.postLocalizationResourcesByIdPublish(id)),
      'Resource published',
    );
  }

  retireResource(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.localizationProxy.postLocalizationResourcesByIdRetire(id)),
      'Resource retired',
    );
  }

  async loadLegalVersions(r: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      const versions = await firstValueFrom(this.legalProxy.getLegalRuleSetsByIdVersions(r.id));
      this.selectedRuleSetId = r.id;
      this.legalVersions.set(Array.isArray(versions) ? versions : []);
      this.legalVersionNumber =
        (this.legalVersions().reduce((m, v) => Math.max(m, Number(v.version) || 0), 0) || 0) + 1;
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  addLegalVersion(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.legalProxy.postLegalRuleSetsByIdVersions(this.selectedRuleSetId, {
            version: Number(this.legalVersionNumber),
            effectiveFrom: this.legalVersionEffective,
            effectiveTo: null,
            parametersJson: this.legalVersionRulesJson || '{}',
            labelsJson: this.legalVersionLabelsJson || '{}',
            status: 'Draft',
          }),
        ),
      'Legal rule version added',
    ).then(() => {
      const r = this.rows('ruleSets').find((x) => x.id === this.selectedRuleSetId);
      if (r) void this.loadLegalVersions(r);
    });
  }

  approveLegalVersion(id: string): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.legalProxy.postLegalRuleVersionsByIdApprove(id, {
            legalReviewReference: this.legalReviewRef,
          }),
        ),
      'Legal rule version approved',
    );
  }

  retireLegalVersion(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.legalProxy.postLegalRuleVersionsByIdRetire(id)),
      'Legal rule version retired',
    );
  }

  approveCalendar(id: string): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.legalProxy.postLegalCalendarsByIdApprove(id, {
            legalReviewReference: this.legalReviewRef,
          }),
        ),
      'Statutory calendar approved',
    );
  }

  approveLegalTemplate(id: string): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.legalProxy.postLegalTemplatesByIdApprove(id, {
            legalReviewReference: this.legalReviewRef,
          }),
        ),
      'Statutory template approved',
    );
  }

  createStatutoryTemplate(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.legalProxy.postLegalTemplates({
            templateKey: this.statTemplateKey,
            locale: this.statTemplateLocale,
            version: Number(this.statTemplateVersion),
            title: this.statTemplateTitle,
            bodyTemplate: this.statTemplateBody,
            effectiveFrom: this.statTemplateEffective,
            effectiveTo: null,
          }),
        ),
      'Statutory template created',
    );
  }

  createSignoff(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.legalProxy.postLegalSignoffs({
            ruleVersionId: this.signoffRuleVersionId || null,
            statutoryCalendarId: null,
            reviewerName: this.signoffReviewerName,
            reviewerOrganization: this.signoffReviewerOrg,
            signoffReference: this.signoffReference,
            scope: this.signoffScope,
          }),
        ),
      'Legal sign-off recorded',
    );
  }

  async resolveLegalRule(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      this.legalResolveResult.set(
        await firstValueFrom(
          this.legalProxy.getLegalRulesResolve(this.legalResolveKey, this.legalResolveAsOf),
        ),
      );
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async validateTenantPolicy(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      this.policyValidateResult.set(
        await firstValueFrom(
          this.legalProxy.postLegalTenantPolicyValidate({
            ruleKey: this.policyRuleKey,
            value: Number(this.policyValue),
            asOfDate: this.legalResolveAsOf,
          }),
        ),
      );
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async renderStatutoryTemplate(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      this.renderResult.set(
        await firstValueFrom(
          this.legalProxy.postLegalTemplatesRender({
            templateKey: this.renderTemplateKey,
            locale: this.renderLocale,
            asOfDate: this.renderAsOf,
            data: {
              name: this.renderDataName,
              date: this.renderDataDate,
              subject: this.renderDataSubject,
            },
          }),
        ),
      );
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  createRuleSet(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.legalProxy.postLegalRuleSets({
            code: this.legalCode,
            jurisdiction: this.legalJurisdiction,
            legalSourceTitle: this.legalSource,
            name: this.legalName,
          }),
        ),
      'Legal rule set created',
    );
  }

  addCalendarHoliday(): void {
    this.calendarHolidays = [
      ...this.calendarHolidays,
      {
        date: this.calendarEffectiveFrom || '2026-01-01',
        nameBn: '',
        nameEn: '',
        type: 'Statutory',
        isRestDay: true,
      },
    ];
  }

  removeCalendarHoliday(index: number): void {
    if (this.calendarHolidays.length <= 1) {
      this.error.set('At least one holiday is required for a calendar.');
      return;
    }
    this.calendarHolidays = this.calendarHolidays.filter((_, i) => i !== index);
  }

  createCalendar(): Promise<void> {
    if (
      !this.calendarHolidays.length ||
      this.calendarHolidays.some((h) => !h.date || !h.nameEn.trim() || !h.nameBn.trim())
    ) {
      this.error.set('Every holiday row requires a date, English name and Bangla name.');
      return Promise.resolve();
    }
    return this.run(
      () =>
        firstValueFrom(
          this.legalProxy.postLegalCalendars({
            version: Number(this.calendarVersion),
            effectiveFrom: this.calendarEffectiveFrom,
            holidays: this.calendarHolidays.map((h) => ({
              date: h.date,
              nameBn: h.nameBn.trim(),
              nameEn: h.nameEn.trim(),
              type: h.type || 'Statutory',
              isRestDay: h.isRestDay,
            })),
          }),
        ),
      'Calendar created',
    );
  }

  async loadCalendarHolidays(c: any): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      const holidays = await firstValueFrom(this.legalProxy.getLegalCalendarsByIdHolidays(c.id));
      this.selectedCalendarId.set(c.id);
      this.calendarHolidaysView.set(Array.isArray(holidays) ? holidays : []);
      this.message.set(
        `Loaded ${Array.isArray(holidays) ? holidays.length : 0} holiday(s) for calendar version ${c.version}`,
      );
      this.data.update((d) => ({ ...d }));
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async resolveCalendar(): Promise<void> {
    this.error.set('');
    this.message.set('');
    try {
      this.calendarResolveResult.set(
        await firstValueFrom(
          this.legalProxy.getLegalCalendarsResolve(
            this.calendarResolveAsOf,
            this.calendarResolveLocale,
          ),
        ),
      );
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
      this.calendarResolveResult.set(null);
    }
  }

  createWorkflowDefinition(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.workflowProxy.postWorkflowDefinitions({
            code: this.wfCode,
            name: this.wfName,
            version: Number(this.wfVersion),
            stepsJson: this.wfSteps,
            conditionsJson: this.wfConditions,
          }),
        ),
      'Workflow definition created',
    );
  }

  async simulateWorkflow(): Promise<void> {
    await this.run(async () => {
      const r = await firstValueFrom(
        this.workflowProxy.postWorkflowSimulate({
          code: this.simCode,
          amount: Number(this.simAmount),
        }),
      );
      this.message.set(JSON.stringify(r));
    }, 'Simulation complete');
  }

  submitWorkflow(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.workflowProxy.postWorkflowInstances({
            code: this.submitCode,
            entityType: this.submitEntityType,
            entityId: this.submitEntityId,
            amount: Number(this.submitAmount),
            currency: this.submitCurrency,
          }),
        ),
      'Workflow submitted',
    );
  }

  approveWorkflow(id: string): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.workflowProxy.postWorkflowInstancesByIdApprove(id, { comment: 'UI approval' }),
        ),
      'Workflow approved',
    );
  }

  rejectWorkflow(id: string, comment?: string): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.workflowProxy.postWorkflowInstancesByIdReject(id, {
            comment: comment || this.rejectComment,
          }),
        ),
      'Workflow rejected',
    );
  }

  filteredWorkflowInstances(): any[] {
    const term = (this.wfStatusFilter || '').trim().toLowerCase();
    if (!term) return this.rows('wfInstances');
    return this.rows('wfInstances').filter((i) =>
      String(i.status || '')
        .toLowerCase()
        .includes(term),
    );
  }

  async viewWorkflow(id: string): Promise<void> {
    this.error.set('');
    try {
      this.wfInstanceDetail.set(
        await firstValueFrom(this.workflowProxy.getWorkflowInstancesById(id)),
      );
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  resubmitWorkflow(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.workflowProxy.postWorkflowInstancesByIdResubmit(id)),
      'Workflow resubmitted',
    );
  }

  cancelWorkflow(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.workflowProxy.postWorkflowInstancesByIdCancel(id)),
      'Workflow cancelled',
    );
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile = input.files?.[0] ?? null;
  }

  uploadDocument(): Promise<void> {
    return this.run(async () => {
      if (!this.selectedFile) throw new Error('FILE_REQUIRED: Select a file first');
      const form = new FormData();
      form.append('file', this.selectedFile);
      form.append('category', this.category || 'General');
      if (this.previousVersionId) form.append('previousVersionId', this.previousVersionId);
      if (this.documentRelatedType) form.append('relatedResourceType', this.documentRelatedType);
      if (this.documentRelatedId) form.append('relatedResourceId', this.documentRelatedId);
      await firstValueFrom(this.documentsProxy.postDocuments(form));
    }, 'Document uploaded');
  }

  async downloadDocument(id: string, name: string): Promise<void> {
    try {
      const blob = (await firstValueFrom(
        this.documentsProxy.getDocumentsByIdDownload(id, {
          responseType: 'blob' as any,
        }),
      )) as Blob;
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = name;
      a.click();
      URL.revokeObjectURL(url);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  async loadDocVersions(d: any): Promise<void> {
    this.error.set('');
    try {
      const versions = await firstValueFrom(this.documentsProxy.getDocumentsByIdVersions(d.id));
      this.docVersionsTitle = d.fileName;
      this.docVersions.set(Array.isArray(versions) ? versions : []);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  toggleHold(id: string, hold: boolean): Promise<void> {
    return this.run(
      () => firstValueFrom(this.documentsProxy.postDocumentsByIdLegalHold(id, { hold })),
      'Legal hold updated',
    );
  }

  deleteDocument(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.documentsProxy.deleteDocumentsById(id)),
      'Document deleted',
    );
  }

  createSequence(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.numberingProxy.postNumberingSequences({
            module: this.seqModule,
            documentType: this.seqDocType,
            branchReference: this.seqBranch,
            financialYear: this.seqYear,
            prefix: this.seqPrefix,
            padding: Number(this.seqPadding),
            gapPolicy: this.seqGap,
            statutoryHookKey: this.seqHook || null,
          }),
        ),
      'Sequence created',
    );
  }

  async loadAllocations(id: string): Promise<void> {
    this.error.set('');
    try {
      const allocations = await firstValueFrom(
        this.numberingProxy.getNumberingSequencesByIdAllocations(id),
      );
      this.seqAllocationsSeqId = id;
      this.seqAllocations.set(Array.isArray(allocations) ? allocations : []);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  voidAllocation(sequenceId: string, allocationId: string): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.numberingProxy.postNumberingSequencesByIdAllocationsByAllocationIdVoid(
            sequenceId,
            allocationId,
            { reason: 'Voided via tenant UI' },
          ),
        ),
      'Allocation voided',
    );
  }

  async allocateSequence(id: string): Promise<void> {
    await this.run(async () => {
      const r = await firstValueFrom(this.numberingProxy.postNumberingSequencesByIdAllocate(id));
      this.message.set(`Allocated: ${r?.number ?? ''}`);
    }, 'Allocation complete');
  }

  createJob(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.jobsProxy.postJobs({
            name: this.jobName,
            jobType: this.jobType,
            cron: this.jobCron || null,
            nextRunUtc: this.jobNextRun ? new Date(this.jobNextRun).toISOString() : null,
            timeZone: this.jobTimeZone,
            recurring: this.jobRecurring,
            idempotencyKey: this.jobIdempotency || null,
          }),
        ),
      'Job created',
    );
  }

  async loadJobExecutions(id: string): Promise<void> {
    this.error.set('');
    try {
      const exec = await firstValueFrom(this.jobsProxy.getJobsByIdExecutions(id));
      this.jobExecutions.set(Array.isArray(exec) ? exec : []);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  executeJob(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.jobsProxy.postJobsByIdExecute(id, false)),
      'Job executed',
    );
  }

  cancelJob(id: string): Promise<void> {
    return this.run(() => firstValueFrom(this.jobsProxy.postJobsByIdCancel(id)), 'Job cancelled');
  }

  createApiClient(): Promise<void> {
    return this.run(async () => {
      const r = await firstValueFrom(
        this.integrationsProxy.postApiClients({
          name: this.apiClientName,
          scopes: this.apiClientScopes
            .split(',')
            .map((x) => x.trim())
            .filter(Boolean),
        }),
      );
      this.message.set(`API client created. One-time secret: ${r?.secret ?? ''}`);
    }, 'API client created');
  }

  rotateApiClient(id: string): Promise<void> {
    return this.run(async () => {
      const r = await firstValueFrom(this.integrationsProxy.postApiClientsByIdRotate(id));
      this.message.set(`New one-time secret: ${r?.secret ?? ''}`);
    }, 'API client rotated');
  }

  revokeApiClient(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.integrationsProxy.postApiClientsByIdRevoke(id)),
      'API client revoked',
    );
  }

  createWebhook(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.integrationsProxy.postWebhookSubscriptions({
            eventTypes: this.webhookEvents
              .split(',')
              .map((x) => x.trim())
              .filter(Boolean),
            targetUrl: this.webhookTarget,
            secretReferenceId: this.webhookSecretId || null,
          }),
        ),
      'Webhook created',
    );
  }

  triggerWebhook(w: any): Promise<void> {
    const eventType =
      String(w.eventTypesCsv || 'test.event')
        .split(',')[0]
        .trim() || 'test.event';
    return this.run(
      () =>
        firstValueFrom(
          this.integrationsProxy.postWebhookSubscriptionsByIdDeliveries(w.id, {
            eventType,
            payload: { message: 'Manual test delivery', sentAtUtc: new Date().toISOString() },
          }),
        ),
      'Webhook test delivery queued',
    ).then(() => this.loadWebhookDeliveries(w.id));
  }

  saveEntitlement(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.integrationsProxy.putEntitlements({
            featureKey: this.entitlementFeature,
            isEnabled: this.entitlementEnabled,
            limit: this.entitlementLimit ? Number(this.entitlementLimit) : null,
            source: this.entitlementSource,
            expiresAtUtc: this.entitlementExpires || null,
          }),
        ),
      'Entitlement saved',
    );
  }

  onImportFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.importFile = input.files?.[0] ?? null;
  }

  submitImport(): Promise<void> {
    return this.run(async () => {
      if (!this.importFile) throw new Error('FILE_REQUIRED: Select an import file first');
      const form = new FormData();
      form.append('file', this.importFile);
      form.append('importType', this.importType);
      form.append('mode', this.importMode);
      form.append('dryRun', String(this.importDryRun));
      form.append('locale', this.importLocale);
      const key = this.importIdempotency || `ui-${Date.now()}`;
      form.append('idempotencyKey', key);
      const result = await firstValueFrom(this.bulkProxy.postImports(form));
      this.importResult = JSON.stringify(result);
    }, 'Import processed');
  }

  async downloadImportErrors(id: string): Promise<void> {
    try {
      const blob = (await firstValueFrom(
        this.bulkProxy.getImportsByIdErrors(id, 'csv', this.i18n.locale(), {
          responseType: 'blob' as any,
        }),
      )) as Blob;
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `import-${id}-errors.csv`;
      a.click();
      URL.revokeObjectURL(url);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  cancelImportBatch(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.bulkProxy.postImportsByIdCancel(id)),
      'Import batch cancelled',
    );
  }

  requestExport(): Promise<void> {
    return this.run(async () => {
      const r = await firstValueFrom(
        this.bulkProxy.postExports({ exportType: 'TenantData', format: this.exportFormat }),
      );
      const blob = (await firstValueFrom(
        this.bulkProxy.getExportsByIdDownload(r.exportId, r.downloadToken, {
          responseType: 'blob' as any,
        }),
      )) as Blob;
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `export-${r.exportId}.${this.exportFormat}`;
      a.click();
      URL.revokeObjectURL(url);
      this.exportStatus = `Export requested and downloaded (expires ${r.expiresAtUtc}).`;
    }, 'Export ready');
  }

  async downloadTemplate(type: string, format: string): Promise<void> {
    try {
      const blob = (await firstValueFrom(
        this.bulkProxy.getImportsTemplatesByImportType(type, format, this.i18n.locale(), {
          responseType: 'blob' as any,
        }),
      )) as Blob;
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `template-${type}.${format}`;
      a.click();
      URL.revokeObjectURL(url);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  verifyAudit(): Promise<void> {
    return this.run(async () => {
      const r = await firstValueFrom(this.auditProxy.getAuditVerify());
      this.message.set(JSON.stringify(r));
    }, 'Audit verified');
  }

  saveRetention(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.governanceProxy.putRetentionPolicies({
            dataCategory: this.retentionCategory,
            retentionDays: Number(this.retentionDays),
          }),
        ),
      'Retention policy saved',
    );
  }

  runRetentionCleanup(): Promise<void> {
    return this.run(async () => {
      const r = await firstValueFrom(this.governanceProxy.postRetentionCleanupDocuments());
      this.message.set(`Retention cleanup complete: ${JSON.stringify(r)}`);
    }, 'Retention cleanup complete');
  }

  approveGrant(id: string): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.supportAccessProxy.postSupportAccessGrantsByIdApprove(id, {
            approvedByUserId: this.api.user()?.id,
          }),
        ),
      'Grant approved',
    );
  }

  revokeGrant(id: string): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.supportAccessProxy.postSupportAccessGrantsByIdRevoke(id, {
            reason: this.grantRevokeReason || 'Revoked via UI',
          }),
        ),
      'Grant revoked',
    );
  }

  async loadWebhookDeliveries(id: string): Promise<void> {
    this.error.set('');
    try {
      const deliveries = await firstValueFrom(
        this.integrationsProxy.getWebhookSubscriptionsByIdDeliveries(id),
      );
      this.webhookDeliveries.set(Array.isArray(deliveries) ? deliveries : []);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    }
  }

  filteredNotifications(): any[] {
    const status = this.notificationStatusFilter;
    return status
      ? this.rows('notifications').filter((n) => n.status === status)
      : this.rows('notifications');
  }

  createNotification(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.integrationsProxy.postNotifications({
            recipientUserId: this.notificationRecipient,
            templateKey: this.notificationTemplate,
            title: this.notificationTitle,
            body: this.notificationBody,
            locale: this.notificationLocale,
            linkUrl: this.notificationLink || null,
          }),
        ),
      'Notification created',
    );
  }

  readNotification(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.integrationsProxy.postNotificationsByIdRead(id)),
      'Notification marked read',
    );
  }

  archiveNotification(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.integrationsProxy.postNotificationsByIdArchive(id)),
      'Notification archived',
    );
  }

  setModule(id: string, enable: boolean): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          enable
            ? this.modulesProxy.postModulesByModuleIdEnable(id)
            : this.modulesProxy.postModulesByModuleIdDisable(id),
        ),
      `Module ${enable ? 'enabled' : 'disabled'}`,
    );
  }

  enrollMfa(): Promise<void> {
    return this.run(async () => {
      const r = await firstValueFrom(this.authProxy.postAuthMfaEnroll());
      this.mfaEnrollment.set(JSON.stringify(r, null, 2));
    }, 'MFA enrollment started');
  }

  verifyMfa(): Promise<void> {
    return this.run(
      () => firstValueFrom(this.authProxy.postAuthMfaVerify({ code: this.mfaVerifyCode })),
      'MFA verified',
    );
  }

  saveMyProfile(): Promise<void> {
    return this.run(async () => {
      const updated: any = await firstValueFrom(
        this.platformAdmin.updateMyProfile({
          displayName: this.myDisplayName,
          phoneNumber: this.myPhone,
          preferredLanguage: this.myLanguage,
        }),
      );
      const current: any = this.api.user() || {};
      const next = {
        ...current,
        displayName: updated.displayName ?? this.myDisplayName,
        preferredLanguage: updated.preferredLanguage ?? this.myLanguage,
        phoneNumber: updated.phoneNumber ?? this.myPhone,
      };
      this.api.user.set(next);
      if (typeof localStorage !== 'undefined')
        localStorage.setItem('erp.user', JSON.stringify(next));
    }, 'Profile updated');
  }

  changeMyPassword(): Promise<void> {
    return this.run(async () => {
      await firstValueFrom(
        this.platformAdmin.changeMyPassword({
          currentPassword: this.currentPassword,
          newPassword: this.newPassword,
        }),
      );
      this.currentPassword = '';
      this.newPassword = '';
      this.message.set('Password changed. Existing sessions were revoked; please sign in again.');
    }, 'Password changed');
  }

  revokeSession(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.authProxy.deleteAuthSessionsById(id)),
      'Session revoked',
    );
  }
}
