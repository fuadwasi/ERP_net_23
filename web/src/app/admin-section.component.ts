import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService } from './api.service';
import { I18nService } from './i18n.service';
import { PagerComponent } from './pager.component';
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
import { WorkflowService } from './proxy/api/workflow.service';

@Component({
  selector: 'app-admin-section',
  imports: [FormsModule, PagerComponent, RouterLink],
  template: `
    <div class="page-content platform-wide">
      <header class="section-head">
        <h1>{{ i18n.t(headingKey()) }}</h1>
        <button type="button" class="secondary" (click)="load()">{{ i18n.t('common.refresh') }}</button>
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
            <form (ngSubmit)="inviteUser()">
              <div class="form-grid">
                <label>{{ i18n.t('common.email') }}<input name="inviteEmail" type="email" [(ngModel)]="inviteEmail" /></label>
                <label>Employee ID<input name="inviteEmployeeId" [(ngModel)]="inviteEmployeeId" /></label>
                <label>{{ i18n.t('common.role') }}
                  <select name="inviteRoleId" [(ngModel)]="inviteRoleId">
                    <option value="">{{ i18n.t('common.select') }}</option>
                    @for (r of rows('roles'); track r.id) { <option [value]="r.id">{{ r.code }}</option> }
                  </select>
                </label>
                <label>Data scope
                  <select name="inviteDataScope" [(ngModel)]="inviteDataScope">
                    @for (s of dataScopes; track s) { <option [value]="s">{{ s }}</option> }
                  </select>
                </label>
                <label>Locale
                  <select name="inviteLocale" [(ngModel)]="inviteLocale"><option value="en">en</option><option value="bn-BD">bn-BD</option></select>
                </label>
              </div>
              <button type="submit">Invite user</button>
            </form>
            <table>
              <thead><tr><th>Email</th><th>Name</th><th>Phone</th><th>Employee ID</th><th>Role</th><th>Designation / Position</th><th>Department / Unit</th><th>Manager</th><th>Joined</th><th>Status</th><th>Membership</th><th>MFA</th><th>{{ i18n.t('common.actions') }}</th></tr></thead>
              <tbody>
                @for (u of rows('users'); track u.id) {
                  <tr>
                    <td>{{ u.email }}</td><td>{{ u.displayName }}</td><td>{{ u.phoneNumber || '-' }}</td><td>{{ u.employeeId || u.employeeReference || '-' }}</td>
                    <td>{{ (u.roleCodes || []).join(', ') || '-' }}</td><td>{{ u.positionTitle || u.designation || '-' }}</td>
                    <td>{{ u.organizationUnitName || u.department || '-' }}</td><td>{{ u.managerName || u.managerEmployeeReference || '-' }}</td>
                    <td>{{ formatDate(u.joiningDateUtc) }}</td>
                    <td><span class="status-badge" [class.status-active]="u.userStatus === 'Active'" [class.status-suspended]="u.userStatus === 'Suspended'">{{ u.userStatus }}</span></td>
                    <td>{{ u.membershipStatus }}</td><td>{{ u.mfaEnabled ? 'Enabled' : 'Disabled' }}</td>
                    <td class="actions">
                      <a [routerLink]="['/users', u.id]"><button type="button" class="secondary">Profile</button></a>
                      <button type="button" class="secondary" (click)="editTenantUser(u)">Edit</button>
                      <button type="button" class="secondary" (click)="toggleTenantUserMfa(u)">{{ u.mfaEnabled ? 'Disable MFA' : 'Enable MFA' }}</button>
                      <button type="button" class="secondary" (click)="userAction(u.id, 'suspend')">Suspend</button>
                      <button type="button" class="secondary" (click)="userAction(u.id, 'disable')">Disable</button>
                      <button type="button" class="secondary" (click)="userAction(u.id, 'reactivate')">Reactivate</button>
                      <button type="button" class="secondary" (click)="userAction(u.id, 'terminate')">Terminate</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
            <app-pager [page]="usersPage()" [pageSize]="20" [totalCount]="usersTotal()" (pageChange)="changeUsersPage($event)" />
            @if (editingUserId()) {
              <div class="card" style="background: var(--erp-surface-alt)">
                <h3>Edit user ? {{ tuEmail }}</h3>
                <form (ngSubmit)="saveTenantUser()" class="form-grid">
                  <label>Display name<input name="tuName" [(ngModel)]="tuName" required /></label>
                  <label>Email<input name="tuEmail" type="email" [(ngModel)]="tuEmail" required /></label>
                  <label>Phone<input name="tuPhone" type="tel" [(ngModel)]="tuPhone" required /></label>
                  <label>Employee ID<input name="tuEmployee" [(ngModel)]="tuEmployee" /></label>
                  <label>Preferred language<input name="tuLang" [(ngModel)]="tuLang" /></label>
                  <div class="actions">
                    <button type="submit">Save user</button>
                    <button type="button" class="secondary" (click)="editingUserId.set(null)">Cancel</button>
                  </div>
                </form>
                <form (ngSubmit)="resetTenantUserPassword()" class="form-grid">
                  <label>New password<input name="tuPassword" type="password" [(ngModel)]="tuPassword" required /></label>
                  <div><button type="submit" class="secondary">Reset password</button></div>
                </form>
              </div>
            }
          </section>
        }
        @case ('organization') {
          <section class="card">
            <h2>Organization units</h2>
            <form (ngSubmit)="createUnit()">
              <div class="form-grid">
                <label>Type<select name="unitType" [(ngModel)]="unitType"><option>BusinessUnit</option><option>Branch</option><option>Department</option><option>Team</option></select></label>
                <label>Code<input name="unitCode" [(ngModel)]="unitCode" required /></label>
                <label>Name<input name="unitName" [(ngModel)]="unitName" required /></label>
                <label>Parent unit<select name="unitParentId" [(ngModel)]="unitParentId"><option value="">—</option>@for (u of rows('units'); track u.id) { <option [value]="u.id">{{ u.code }} - {{ u.name }}</option> }</select></label>
              </div>
              <button type="submit">Create unit</button>
            </form>
            <h3>Organization hierarchy</h3>
            <div class="table-wrap">
              <table><thead><tr><th>Hierarchy</th><th>Code</th><th>Name</th><th>Type</th><th>Parent</th></tr></thead><tbody>
                @for (u of hierarchyUnits(); track u.id) { <tr><td>{{ u.indent }}<span class="muted">{{ u.branch }}</span></td><td>{{ u.code }}</td><td>{{ u.name }}</td><td>{{ u.type }}</td><td>{{ unitLabel(u.parentId) }}</td></tr> }
              </tbody></table>
            </div>
          </section>
          <section class="card">
            <h2>Positions</h2>
            <form (ngSubmit)="createPosition()">
              <div class="form-grid">
                <label>Code<input name="posCode" [(ngModel)]="posCode" /></label>
                <label>Title<input name="posTitle" [(ngModel)]="posTitle" /></label>
                <label>Grade<input name="posGrade" [(ngModel)]="posGrade" /></label>
                <label>Unit<select name="posUnitId" [(ngModel)]="posUnitId"><option value="">—</option>@for (u of rows('units'); track u.id) { <option [value]="u.id">{{ u.code }}</option> }</select></label>
              </div>
              <button type="submit">Create position</button>
            </form>
            <table><thead><tr><th>Code</th><th>Title</th><th>Grade</th></tr></thead><tbody>
              @for (p of rows('positions'); track p.id) { <tr><td>{{ p.code }}</td><td>{{ p.title }}</td><td>{{ p.grade }}</td></tr> }
            </tbody></table>
          </section>
          <section class="card">
            <h2>Effective-dated transfer & reporting</h2>
            <form (ngSubmit)="createTransfer()">
              <div class="form-grid">
                <label>Employee ref<input name="transferEmpRef" [(ngModel)]="transferEmpRef" /></label>
                <label>Employee name<input name="transferEmpName" [(ngModel)]="transferEmpName" /></label>
                <label>Target unit<select name="transferUnitId" [(ngModel)]="transferUnitId"><option value="">—</option>@for (u of rows('units'); track u.id) { <option [value]="u.id">{{ u.code }} - {{ u.name }}</option> }</select></label>
                <label>Effective from<input name="transferDate" type="date" [(ngModel)]="transferDate" /></label>
                <label>Reason<input name="transferReason" [(ngModel)]="transferReason" /></label>
              </div>
              <button type="submit">Transfer</button>
            </form>
            <form (ngSubmit)="createReporting()">
              <div class="form-grid">
                <label>Employee ref<input name="reportEmpRef" [(ngModel)]="reportEmpRef" /></label>
                <label>Manager ref<input name="reportMgrRef" [(ngModel)]="reportMgrRef" /></label>
                <label>Type<select name="reportType" [(ngModel)]="reportType"><option>Primary</option><option>Secondary</option><option>Matrix</option></select></label>
                <label>From<input name="reportFrom" type="date" [(ngModel)]="reportFrom" /></label>
                <label>To<input name="reportTo" type="date" [(ngModel)]="reportTo" /></label>
                <label class="check"><input type="checkbox" name="reportActing" [(ngModel)]="reportActing" /> Acting</label>
                <label class="check"><input type="checkbox" name="reportDelegated" [(ngModel)]="reportDelegated" /> Delegated</label>
              </div>
              <button type="submit">Add reporting line</button>
            </form>
          </section>
        }
        @case ('roles') {
          <section class="card">
            <h2>{{ i18n.t('nav.roles') }}</h2>
            <form (ngSubmit)="createRole()">
              <div class="form-grid">
                <label>Code<input name="roleCode" [(ngModel)]="roleCode" /></label>
                <label>Name<input name="roleName" [(ngModel)]="roleName" /></label>
                <label>Permissions (comma separated)<input name="rolePermissions" [(ngModel)]="rolePermissions" placeholder="organization.read,users.read" /></label>
              </div>
              <button type="submit">Create role</button>
            </form>
            <table><thead><tr><th>Code</th><th>Name</th><th>System</th></tr></thead><tbody>
              @for (r of rows('roles'); track r.id) { <tr><td>{{ r.code }}</td><td>{{ r.name }}</td><td>{{ r.isSystem }}</td></tr> }
            </tbody></table>
          </section>
          <section class="card">
            <h2>Assignments, approval limits & delegations</h2>
            <form (ngSubmit)="assignRole()">
              <div class="form-grid">
                <label>Membership ID<input name="assignMembershipId" [(ngModel)]="assignMembershipId" /></label>
                <label>Role<select name="assignRoleId" [(ngModel)]="assignRoleId"><option value="">—</option>@for (r of rows('roles'); track r.id) { <option [value]="r.id">{{ r.code }}</option> }</select></label>
                <label>Data scope<select name="assignDataScope" [(ngModel)]="assignDataScope">@for (s of dataScopes; track s) { <option [value]="s">{{ s }}</option> }</select></label>
                <label>Org unit<select name="assignOrgUnitId" [(ngModel)]="assignOrgUnitId"><option value="">—</option>@for (u of rows('units'); track u.id) { <option [value]="u.id">{{ u.code }}</option> }</select></label>
              </div>
              <button type="submit">Assign role</button>
            </form>
            <form (ngSubmit)="createLimit()">
              <div class="form-grid">
                <label>Role<select name="limitRoleId" [(ngModel)]="limitRoleId"><option value="">—</option>@for (r of rows('roles'); track r.id) { <option [value]="r.id">{{ r.code }}</option> }</select></label>
                <label>Max amount<input name="limitMaxAmount" type="number" [(ngModel)]="limitMaxAmount" /></label>
                <label>Currency<input name="limitCurrency" [(ngModel)]="limitCurrency" /></label>
              </div>
              <button type="submit">Create approval limit</button>
            </form>
            <form (ngSubmit)="createDelegation()">
              <div class="form-grid">
                <label>Delegator membership<input name="delegatorMembershipId" [(ngModel)]="delegatorMembershipId" /></label>
                <label>Delegate membership<input name="delegateMembershipId" [(ngModel)]="delegateMembershipId" /></label>
                <label>Starts (UTC)<input name="delegationStart" [(ngModel)]="delegationStart" placeholder="2026-12-01T00:00:00Z" /></label>
                <label>Ends (UTC)<input name="delegationEnd" [(ngModel)]="delegationEnd" placeholder="2026-12-31T23:59:59Z" /></label>
              </div>
              <button type="submit">Create delegation</button>
            </form>
            <table><thead><tr><th>Membership</th><th>Role</th><th>Scope</th></tr></thead><tbody>
              @for (a of rows('assignments'); track a.id) { <tr><td>{{ a.membershipId }}</td><td>{{ a.roleId }}</td><td>{{ a.dataScope }}</td></tr> }
            </tbody></table>
            <table><thead><tr><th>Role/Limit</th><th>Currency</th><th>Max amount</th></tr></thead><tbody>
              @for (l of rows('limits'); track l.id) { <tr><td>{{ l.roleId || l.userId }}</td><td>{{ l.currency }}</td><td>{{ l.maxAmount }}</td></tr> }
            </tbody></table>
          </section>
        }
        @case ('configuration') {
          <section class="card">
            <h2>{{ i18n.t('nav.configuration') }}</h2>
            <form (ngSubmit)="saveConfig()">
              <div class="form-grid">
                <label>Key<input name="configKey" [(ngModel)]="configKey" /></label>
                <label>Scope<select name="configScope" [(ngModel)]="configScope"><option>Tenant</option><option>Branch</option><option>Module</option><option>User</option><option>Platform</option></select></label>
                <label>Scope reference<input name="configScopeRef" [(ngModel)]="configScopeRef" /></label>
                <label>Value<input name="configValue" [(ngModel)]="configValue" /></label>
                <label>Effective from<input name="configEffective" [(ngModel)]="configEffective" placeholder="optional ISO UTC" /></label>
              </div>
              <button type="submit">Save configuration</button>
            </form>
            <table><thead><tr><th>Key</th><th>Default</th><th>Allowed scopes</th><th>Overridable</th><th>Minimum</th></tr></thead><tbody>
              @for (d of rows('definitions'); track d.key) { <tr><td>{{ d.key }}</td><td>{{ d.defaultValue }}</td><td>{{ d.allowedScopesCsv }}</td><td>{{ d.isOverridable }}</td><td>{{ d.isMandatoryMinimum }}</td></tr> }
            </tbody></table>
          </section>
          <section class="card">
            <h2>Secrets</h2>
            <form (ngSubmit)="saveSecret()">
              <div class="form-grid">
                <label>Name<input name="secretName" [(ngModel)]="secretName" /></label>
                <label>Provider key<input name="secretProviderKey" [(ngModel)]="secretProviderKey" /></label>
                <label>Value<input name="secretValue" type="password" [(ngModel)]="secretValue" /></label>
              </div>
              <button type="submit">Save secret</button>
            </form>
            <form (ngSubmit)="rotateSecret()">
              <div class="form-grid">
                <label>Secret<select name="rotateSecretId" [(ngModel)]="rotateSecretId"><option value="">—</option>@for (x of rows('secrets'); track x.id) { <option [value]="x.id">{{ x.name }} (v{{ x.version }})</option> }</select></label>
                <label>New value<input name="rotateValue" type="password" [(ngModel)]="rotateValue" /></label>
              </div>
              <button type="submit">Rotate secret</button>
            </form>
            <table><thead><tr><th>Name</th><th>Hint</th><th>Version</th></tr></thead><tbody>
              @for (x of rows('secrets'); track x.id) { <tr><td>{{ x.name }}</td><td>{{ x.maskedHint }}</td><td>{{ x.version }}</td></tr> }
            </tbody></table>
          </section>
        }
        @case ('email-queue') {
          <section class="card">
            <h2>{{ i18n.t('nav.emailTemplates') }}</h2>
            <form (ngSubmit)="sendTestEmail()">
              <div class="form-grid">
                <label>Recipient<input name="testEmailTo" type="email" [(ngModel)]="testEmailTo" /></label>
                <label>Locale<select name="testEmailLocale" [(ngModel)]="testEmailLocale"><option value="en">en</option><option value="bn-BD">bn-BD</option></select></label>
              </div>
              <button type="submit">Send test email</button>
            </form>
            <form (ngSubmit)="saveProvider()">
              <div class="form-grid">
                <label>Host<input name="providerHost" [(ngModel)]="providerHost" /></label>
                <label>Port<input name="providerPort" type="number" [(ngModel)]="providerPort" /></label>
                <label>Username<input name="providerUsername" [(ngModel)]="providerUsername" /></label>
                <label>From address<input name="providerFromAddress" type="email" [(ngModel)]="providerFromAddress" /></label>
                <label>From name<input name="providerFromName" [(ngModel)]="providerFromName" /></label>
                <label>Reply-to<input name="providerReplyTo" [(ngModel)]="providerReplyTo" /></label>
                <label>Secret<select name="providerSecretId" [(ngModel)]="providerSecretId"><option value="">—</option>@for (x of rows('secrets'); track x.id) { <option [value]="x.id">{{ x.name }}</option> }</select></label>
                <label class="check"><input type="checkbox" name="providerTls" [(ngModel)]="providerTls" /> TLS</label>
              </div>
              <button type="submit">Save provider</button>
            </form>
            <form (ngSubmit)="enqueueCustom()">
              <div class="form-grid">
                <label>To<input name="enqueueTo" type="email" [(ngModel)]="enqueueTo" /></label>
                <label>Subject<input name="enqueueSubject" [(ngModel)]="enqueueSubject" /></label>
                <label>HTML body<input name="enqueueHtml" [(ngModel)]="enqueueHtml" /></label>
                <label>Text body<input name="enqueueText" [(ngModel)]="enqueueText" /></label>
                <label>Locale<select name="enqueueLocale" [(ngModel)]="enqueueLocale"><option value="en">en</option><option value="bn-BD">bn-BD</option></select></label>
                <label>Priority<input name="enqueuePriority" type="number" [(ngModel)]="enqueuePriority" /></label>
              </div>
              <button type="submit">Enqueue custom email</button>
            </form>
            <form (ngSubmit)="addSuppression()">
              <div class="form-grid">
                <label>Suppression email<input name="suppressionEmail" type="email" [(ngModel)]="suppressionEmail" /></label>
                <label>Reason<input name="suppressionReason" [(ngModel)]="suppressionReason" /></label>
              </div>
              <button type="submit">Add suppression</button>
            </form>
            <table><thead><tr><th>Subject</th><th>To</th><th>Status</th><th>Template</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (m of rows('queue'); track m.id) {
                <tr><td>{{ m.subject }}</td><td>{{ m.toAddress }}</td><td>{{ m.status }}</td><td>{{ m.templateKey }}</td>
                  <td class="actions"><button type="button" class="secondary" (click)="cancelMail(m.id)">Cancel</button><button type="button" class="secondary" (click)="retryMail(m.id)">Retry</button></td></tr>
              }
            </tbody></table>
            <app-pager [page]="queuePage()" [pageSize]="20" [totalCount]="queueTotal()" (pageChange)="changeQueuePage($event)" />
            <h3>Templates</h3>
            <form (ngSubmit)="saveTemplate()">
              <div class="form-grid">
                <label>Template key<input name="templateKey" [(ngModel)]="templateKey" /></label>
                <label>Locale<select name="templateLocale" [(ngModel)]="templateLocale"><option value="en">en</option><option value="bn-BD">bn-BD</option></select></label>
                <label>Subject<input name="templateSubject" [(ngModel)]="templateSubject" /></label>
                <label>HTML<input name="templateHtml" [(ngModel)]="templateHtml" /></label>
                <label>Text<input name="templateText" [(ngModel)]="templateText" /></label>
              </div>
              <button type="submit">Save template</button>
            </form>
            <table><thead><tr><th>Key</th><th>Locale</th><th>Version</th><th>Status</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (t of rows('templates'); track t.id) { <tr><td>{{ t.templateKey }}</td><td>{{ t.locale }}</td><td>{{ t.version }}</td><td>{{ t.status }}</td><td><button type="button" class="secondary" (click)="publishTemplate(t.id)">Publish</button></td></tr> }
            </tbody></table>
          </section>
        }
        @case ('localization') {
          <section class="card">
            <h2>{{ i18n.t('nav.localization') }}</h2>
            <form (ngSubmit)="saveResource()">
              <div class="form-grid">
                <label>Module<input name="resModule" [(ngModel)]="resModule" /></label>
                <label>Key<input name="resKey" [(ngModel)]="resKey" /></label>
                <label>Locale<select name="resLocale" [(ngModel)]="resLocale"><option value="en">en</option><option value="bn-BD">bn-BD</option></select></label>
                <label>Text<input name="resText" [(ngModel)]="resText" /></label>
              </div>
              <button type="submit">Create resource</button>
            </form>
            <table><thead><tr><th>Module</th><th>Key</th><th>Locale</th><th>Version</th><th>Status</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (r of rows('resources'); track r.id) {
                <tr><td>{{ r.module }}</td><td>{{ r.resourceKey }}</td><td>{{ r.locale }}</td><td>{{ r.version }}</td><td>{{ r.status }}</td>
                  <td class="actions"><button type="button" class="secondary" (click)="publishResource(r.id)">Publish</button><button type="button" class="secondary" (click)="retireResource(r.id)">Retire</button></td></tr>
              }
            </tbody></table>
          </section>
        }
        @case ('legal') {
          <section class="card">
            <h2>{{ i18n.t('nav.legal') }}</h2>
            <form (ngSubmit)="createRuleSet()">
              <div class="form-grid">
                <label>Code<input name="legalCode" [(ngModel)]="legalCode" /></label>
                <label>Jurisdiction<input name="legalJurisdiction" [(ngModel)]="legalJurisdiction" /></label>
                <label>Legal source title<input name="legalSource" [(ngModel)]="legalSource" /></label>
                <label>Name<input name="legalName" [(ngModel)]="legalName" /></label>
              </div>
              <button type="submit">Create legal rule set</button>
            </form>
            <table><thead><tr><th>Code</th><th>Name</th><th>Jurisdiction</th><th>Status</th></tr></thead><tbody>
              @for (r of rows('ruleSets'); track r.id) { <tr><td>{{ r.code }}</td><td>{{ r.name }}</td><td>{{ r.jurisdiction }}</td><td>{{ r.status }}</td></tr> }
            </tbody></table>
          </section>
          <section class="card">
            <h2>Statutory calendars & sign-offs</h2>
            <form (ngSubmit)="createCalendar()">
              <div class="form-grid">
                <label>Version<input name="calendarVersion" type="number" [(ngModel)]="calendarVersion" /></label>
                <label>Effective from<input name="calendarEffectiveFrom" type="date" [(ngModel)]="calendarEffectiveFrom" /></label>
                <label>Holiday date<input name="calendarHolidayDate" type="date" [(ngModel)]="calendarHolidayDate" /></label>
                <label>Name (Bn)<input name="calendarNameBn" [(ngModel)]="calendarNameBn" /></label>
                <label>Name (En)<input name="calendarNameEn" [(ngModel)]="calendarNameEn" /></label>
                <label>Type<input name="calendarType" [(ngModel)]="calendarType" /></label>
              </div>
              <button type="submit">Create calendar</button>
            </form>
            <table><thead><tr><th>Version</th><th>Effective from</th><th>Status</th></tr></thead><tbody>
              @for (c of rows('calendars'); track c.id) { <tr><td>{{ c.version }}</td><td>{{ c.effectiveFrom }}</td><td>{{ c.status }}</td></tr> }
            </tbody></table>
            <table><thead><tr><th>Template key</th><th>Locale</th><th>Title</th><th>Status</th></tr></thead><tbody>
              @for (t of rows('legalTemplates'); track t.id) { <tr><td>{{ t.templateKey }}</td><td>{{ t.locale }}</td><td>{{ t.title }}</td><td>{{ t.status }}</td></tr> }
            </tbody></table>
          </section>
        }
        @case ('workflows') {
          <section class="card">
            <h2>{{ i18n.t('nav.workflows') }}</h2>
            <form (ngSubmit)="createWorkflowDefinition()">
              <div class="form-grid">
                <label>Code<input name="wfCode" [(ngModel)]="wfCode" /></label>
                <label>Name<input name="wfName" [(ngModel)]="wfName" /></label>
                <label>Version<input name="wfVersion" type="number" [(ngModel)]="wfVersion" /></label>
                <label>Steps JSON<input name="wfSteps" [(ngModel)]="wfSteps" /></label>
                <label>Conditions JSON<input name="wfConditions" [(ngModel)]="wfConditions" /></label>
              </div>
              <button type="submit">Create workflow definition</button>
            </form>
            <form (ngSubmit)="simulateWorkflow()">
              <div class="form-grid">
                <label>Simulate code<input name="simCode" [(ngModel)]="simCode" /></label>
                <label>Amount<input name="simAmount" type="number" [(ngModel)]="simAmount" /></label>
              </div>
              <button type="submit">Simulate</button>
            </form>
            <form (ngSubmit)="submitWorkflow()">
              <div class="form-grid">
                <label>Code<input name="submitCode" [(ngModel)]="submitCode" /></label>
                <label>Entity type<input name="submitEntityType" [(ngModel)]="submitEntityType" /></label>
                <label>Entity ID<input name="submitEntityId" [(ngModel)]="submitEntityId" /></label>
                <label>Amount<input name="submitAmount" type="number" [(ngModel)]="submitAmount" /></label>
                <label>Currency<input name="submitCurrency" [(ngModel)]="submitCurrency" /></label>
              </div>
              <button type="submit">Submit workflow instance</button>
            </form>
            <table><thead><tr><th>Code</th><th>Name</th><th>Version</th><th>Status</th></tr></thead><tbody>
              @for (d of rows('wfDefinitions'); track d.id) { <tr><td>{{ d.code }}</td><td>{{ d.name }}</td><td>{{ d.version }}</td><td>{{ d.status }}</td></tr> }
            </tbody></table>
            <table><thead><tr><th>Entity</th><th>Amount</th><th>Status</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (i of rows('wfInstances'); track i.id) {
                <tr><td>{{ i.entityType }} / {{ i.entityId }}</td><td>{{ formatMoney(i.amount) }}</td><td>{{ i.status }}</td>
                  <td class="actions"><button type="button" class="secondary" (click)="approveWorkflow(i.id)">Approve</button><button type="button" class="secondary" (click)="rejectWorkflow(i.id)">Reject</button><button type="button" class="secondary" (click)="cancelWorkflow(i.id)">Cancel</button></td></tr>
              }
            </tbody></table>
          </section>
        }
        @case ('documents') {
          <section class="card">
            <h2>{{ i18n.t('nav.documents') }}</h2>
            <form (ngSubmit)="uploadDocument()">
              <div class="form-grid">
                <label>File<input name="documentFile" type="file" (change)="onFileSelected($event)" /></label>
                <label>Category<input name="documentCategory" [(ngModel)]="category" /></label>
                <label>Previous version ID<input name="previousVersionId" [(ngModel)]="previousVersionId" /></label>
              </div>
              <button type="submit">Upload document</button>
            </form>
            <table><thead><tr><th>File</th><th>Category</th><th>Version</th><th>Size</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (d of rows('documents'); track d.id) {
                <tr><td>{{ d.fileName }}</td><td>{{ d.category }}</td><td>{{ d.version }}</td><td>{{ d.sizeBytes }}</td>
                  <td class="actions"><button type="button" class="secondary" (click)="downloadDocument(d.id, d.fileName)">Download</button><button type="button" class="secondary" (click)="toggleHold(d.id, !d.legalHold)">Hold</button><button type="button" class="secondary" (click)="deleteDocument(d.id)">Delete</button></td></tr>
              }
            </tbody></table>
          </section>
        }
        @case ('numbering') {
          <section class="card">
            <h2>{{ i18n.t('nav.numbering') }}</h2>
            <form (ngSubmit)="createSequence()">
              <div class="form-grid">
                <label>Module<input name="seqModule" [(ngModel)]="seqModule" /></label>
                <label>Document type<input name="seqDocType" [(ngModel)]="seqDocType" /></label>
                <label>Branch<input name="seqBranch" [(ngModel)]="seqBranch" /></label>
                <label>Financial year<input name="seqYear" [(ngModel)]="seqYear" /></label>
                <label>Prefix<input name="seqPrefix" [(ngModel)]="seqPrefix" /></label>
                <label>Padding<input name="seqPadding" type="number" [(ngModel)]="seqPadding" /></label>
                <label>Gap policy<select name="seqGap" [(ngModel)]="seqGap"><option>AllowGaps</option><option>NoGaps</option></select></label>
                <label>Statutory hook<input name="seqHook" [(ngModel)]="seqHook" /></label>
              </div>
              <button type="submit">Create sequence</button>
            </form>
            <table><thead><tr><th>Type</th><th>Branch</th><th>Prefix</th><th>Gap policy</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (s of rows('sequences'); track s.id) { <tr><td>{{ s.documentType }}</td><td>{{ s.branchReference }}</td><td>{{ s.prefix }}</td><td>{{ s.gapPolicy }}</td><td><button type="button" class="secondary" (click)="allocateSequence(s.id)">Allocate</button></td></tr> }
            </tbody></table>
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
                <label>Next run UTC<input name="jobNextRun" [(ngModel)]="jobNextRun" /></label>
                <label>Timezone<input name="jobTimeZone" [(ngModel)]="jobTimeZone" /></label>
                <label>Idempotency key<input name="jobIdempotency" [(ngModel)]="jobIdempotency" /></label>
                <label class="check"><input type="checkbox" name="jobRecurring" [(ngModel)]="jobRecurring" /> Recurring</label>
              </div>
              <button type="submit">Create job</button>
            </form>
            <table><thead><tr><th>Name</th><th>Type</th><th>Timezone</th><th>Status</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (j of rows('jobs'); track j.id) {
                <tr><td>{{ j.name }}</td><td>{{ j.jobType }}</td><td>{{ j.timeZone }}</td><td>{{ j.status }}</td>
                  <td class="actions"><button type="button" class="secondary" (click)="executeJob(j.id)">Execute</button><button type="button" class="secondary" (click)="cancelJob(j.id)">Cancel</button></td></tr>
              }
            </tbody></table>
          </section>
        }
        @case ('integrations') {
          <section class="card">
            <h2>{{ i18n.t('nav.integrations') }}</h2>
            <form (ngSubmit)="createApiClient()">
              <div class="form-grid">
                <label>Client name<input name="apiClientName" [(ngModel)]="apiClientName" /></label>
                <label>Scopes (csv)<input name="apiClientScopes" [(ngModel)]="apiClientScopes" /></label>
              </div>
              <button type="submit">Create API client</button>
            </form>
            <table><thead><tr><th>Client ID</th><th>Name</th><th>Scopes</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (c of rows('apiClients'); track c.id) { <tr><td>{{ c.clientId }}</td><td>{{ c.name }}</td><td>{{ c.scopesCsv }}</td><td><button type="button" class="secondary" (click)="rotateApiClient(c.id)">Rotate secret</button></td></tr> }
            </tbody></table>
            <form (ngSubmit)="createWebhook()">
              <div class="form-grid">
                <label>Event types (csv)<input name="webhookEvents" [(ngModel)]="webhookEvents" /></label>
                <label>Target URL<input name="webhookTarget" [(ngModel)]="webhookTarget" /></label>
              </div>
              <button type="submit">Create webhook subscription</button>
            </form>
            <table><thead><tr><th>Target URL</th><th>Events</th><th>Active</th></tr></thead><tbody>
              @for (w of rows('webhooks'); track w.id) { <tr><td>{{ w.targetUrl }}</td><td>{{ w.eventTypesCsv }}</td><td>{{ w.isActive }}</td></tr> }
            </tbody></table>
          </section>
        }
        @case ('entitlements') {
          <section class="card">
            <h2>{{ i18n.t('nav.entitlements') }}</h2>
            <form (ngSubmit)="saveEntitlement()">
              <div class="form-grid">
                <label>Feature key<input name="entitlementFeature" [(ngModel)]="entitlementFeature" /></label>
                <label class="check"><input type="checkbox" name="entitlementEnabled" [(ngModel)]="entitlementEnabled" /> Enabled</label>
                <label>Limit<input name="entitlementLimit" type="number" [(ngModel)]="entitlementLimit" /></label>
                <label>Source<input name="entitlementSource" [(ngModel)]="entitlementSource" /></label>
                <label>Expires at UTC<input name="entitlementExpires" [(ngModel)]="entitlementExpires" placeholder="optional ISO UTC" /></label>
              </div>
              <button type="submit">Save entitlement</button>
            </form>
            <table><thead><tr><th>Feature</th><th>Enabled</th><th>Limit</th><th>Source</th><th>Expires</th></tr></thead><tbody>
              @for (e of rows('entitlements'); track e.id) { <tr><td>{{ e.featureKey }}</td><td>{{ e.isEnabled }}</td><td>{{ e.limitValue }}</td><td>{{ e.source }}</td><td>{{ e.expiresAtUtc }}</td></tr> }
            </tbody></table>
          </section>
        }
        @case ('bulk') {
          <section class="card">
            <h2>{{ i18n.t('nav.bulk') }}</h2>
            <form (ngSubmit)="submitImport()">
              <div class="form-grid">
                <label>File<input name="importFile" type="file" (change)="onImportFileSelected($event)" /></label>
                <label>Import type<select name="importType" [(ngModel)]="importType"><option value="users">users</option><option value="organization-units">organization-units</option></select></label>
                <label>Mode<select name="importMode" [(ngModel)]="importMode"><option>AllOrNothing</option><option>PartialSuccess</option></select></label>
                <label>Locale<select name="importLocale" [(ngModel)]="importLocale"><option value="en">en</option><option value="bn-BD">bn-BD</option></select></label>
                <label class="check"><input type="checkbox" name="importDryRun" [(ngModel)]="importDryRun" /> Dry run</label>
                <label>Idempotency key<input name="importIdempotency" [(ngModel)]="importIdempotency" /></label>
              </div>
              <button type="submit">Run import</button>
            </form>
            <p class="muted" id="bulk-result">{{ importResult }}</p>
            <form (ngSubmit)="requestExport()">
              <div class="form-grid">
                <label>Export format<select name="exportFormat" [(ngModel)]="exportFormat"><option value="json">json</option><option value="csv">csv</option></select></label>
              </div>
              <button type="submit">Request tenant export</button>
            </form>
            <p class="muted">{{ exportStatus }}</p>
            <p><button type="button" class="secondary" (click)="downloadTemplate('users', 'csv')">Users CSV template</button>
              <button type="button" class="secondary" (click)="downloadTemplate('users', 'xlsx')">Users XLSX template</button></p>
          </section>
        }
        @case ('audit') {
          <section class="card">
            <h2>{{ i18n.t('nav.auditGov') }}</h2>
            <div class="actions">
              <button type="button" (click)="verifyAudit()">{{ i18n.t('common.verify') }}</button>
              <a routerLink="/event-logs"><button type="button" class="secondary">Event logs</button></a>
            </div>
            <table><thead><tr><th>#</th><th>Action</th><th>Resource</th><th>Outcome</th><th>Time (UTC)</th></tr></thead><tbody>
              @for (a of rows('audit'); track a.id) { <tr><td>{{ a.sequenceNumber }}</td><td>{{ a.action }}</td><td>{{ a.resourceType }}</td><td>{{ a.outcome }}</td><td>{{ a.occurredAtUtc }}</td></tr> }
            </tbody></table>
            <app-pager [page]="auditPage()" [pageSize]="20" [totalCount]="auditTotal()" (pageChange)="changeAuditPage($event)" />
            <h3>Retention policies</h3>
            <form (ngSubmit)="saveRetention()">
              <div class="form-grid">
                <label>Data category<input name="retentionCategory" [(ngModel)]="retentionCategory" /></label>
                <label>Retention days<input name="retentionDays" type="number" [(ngModel)]="retentionDays" /></label>
              </div>
              <button type="submit">Save retention policy</button>
            </form>
            <table><thead><tr><th>Category</th><th>Days</th></tr></thead><tbody>
              @for (r of rows('retention'); track r.id) { <tr><td>{{ r.dataCategory }}</td><td>{{ r.retentionDays }}</td></tr> }
            </tbody></table>
          </section>
        }
        @case ('support-access') {
          <section class="card">
            <h2>{{ i18n.t('nav.support') }}</h2>
            <table><thead><tr><th>Purpose</th><th>Scope</th><th>Status</th><th>Expires</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (g of rows('grants'); track g.id) {
                <tr><td>{{ g.purpose }}</td><td>{{ g.scopePermissionsCsv }}</td><td>{{ g.status }}</td><td>{{ g.expiresAtUtc }}</td>
                  <td class="actions"><button type="button" class="secondary" (click)="approveGrant(g.id)">Approve</button><button type="button" class="secondary" (click)="revokeGrant(g.id)">Revoke</button></td></tr>
              }
            </tbody></table>
          </section>
        }
        @case ('notifications') {
          <section class="card">
            <h2>{{ i18n.t('nav.notifications') }}</h2>
            <form (ngSubmit)="createNotification()">
              <div class="form-grid">
                <label>Recipient user ID<input name="notificationRecipient" [(ngModel)]="notificationRecipient" /></label>
                <label>Template<input name="notificationTemplate" [(ngModel)]="notificationTemplate" /></label>
                <label>Title<input name="notificationTitle" [(ngModel)]="notificationTitle" /></label>
                <label>Body<input name="notificationBody" [(ngModel)]="notificationBody" /></label>
                <label>Locale<select name="notificationLocale" [(ngModel)]="notificationLocale"><option value="en">en</option><option value="bn-BD">bn-BD</option></select></label>
              </div>
              <button type="submit">Create notification</button>
            </form>
            <table><thead><tr><th>Title</th><th>Locale</th><th>Status</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (n of rows('notifications'); track n.id) {
                <tr><td>{{ n.title }}</td><td>{{ n.locale }}</td><td>{{ n.status }}</td>
                  <td class="actions"><button type="button" class="secondary" (click)="readNotification(n.id)">Read</button><button type="button" class="secondary" (click)="archiveNotification(n.id)">Archive</button></td></tr>
              }
            </tbody></table>
          </section>
        }
        @case ('modules') {
          <section class="card">
            <h2>{{ i18n.t('nav.modules') }}</h2>
            <p class="muted">Tenant modules available from the module registry. Global disable overrides tenant enablement.</p>
            <div class="table-wrap">
              <table><thead><tr><th>Module</th><th>Name</th><th>Version</th><th>Global</th><th>Tenant status</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
                @for (m of rows('modules'); track m.moduleId) {
                  <tr>
                    <td>{{ m.moduleId }}</td><td>{{ m.displayName }}</td><td>{{ m.version }}</td>
                    <td><span class="status-badge" [class.status-enabled]="m.isGlobalEnabled !== false" [class.status-disabled]="m.isGlobalEnabled === false">{{ m.isGlobalEnabled === false ? 'Disabled globally' : 'Enabled' }}</span></td>
                    <td><span class="status-badge" [class.status-enabled]="m.isEnabled" [class.status-disabled]="!m.isEnabled">{{ m.isEnabled ? 'Enabled' : (m.isGlobalEnabled === false ? 'Globally Disabled' : 'Disabled') }}</span></td>
                    <td class="actions">
                      <button type="button" class="secondary" [disabled]="m.isGlobalEnabled === false || m.isEnabled" (click)="setModule(m.moduleId, true)">Enable</button>
                      <button type="button" class="secondary" [disabled]="m.isGlobalEnabled === false || !m.isEnabled" (click)="setModule(m.moduleId, false)">Disable</button>
                    </td>
                  </tr>
                }
              </tbody></table>
            </div>
          </section>
        }
        @case ('security') {
          <section class="card">
            <h2>{{ i18n.t('nav.security') }}</h2>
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
            <table><thead><tr><th>Session</th><th>Created</th><th>Expires</th><th>{{ i18n.t('common.actions') }}</th></tr></thead><tbody>
              @for (s of rows('sessions'); track s.id) { <tr><td>{{ s.id }}</td><td>{{ s.createdAtUtc }}</td><td>{{ s.expiresAtUtc }}</td><td><button type="button" class="secondary" (click)="revokeSession(s.id)">Revoke</button></td></tr> }
            </tbody></table>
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
  readonly mfaEnrollment = signal('');
  readonly editingUserId = signal<string | null>(null);
  tuName = ''; tuEmail = ''; tuPhone = ''; tuEmployee = ''; tuLang = 'en'; tuPassword = '';
  readonly dataScopes = ['Own', 'Assigned', 'DirectReports', 'Team', 'Department', 'Branch', 'BusinessUnit', 'AllTenant', 'Explicit'];

  inviteEmail = ''; inviteEmployeeId = ''; inviteRoleId = ''; inviteDataScope = 'Own'; inviteLocale = 'en';
  unitType = 'Department'; unitCode = ''; unitName = ''; unitParentId = '';
  posCode = ''; posTitle = ''; posGrade = ''; posUnitId = '';
  transferEmpRef = ''; transferEmpName = ''; transferUnitId = ''; transferDate = '2026-01-01'; transferReason = '';
  reportEmpRef = ''; reportMgrRef = ''; reportType = 'Primary'; reportFrom = '2026-01-01'; reportTo = ''; reportActing = false; reportDelegated = false;
  roleCode = ''; roleName = ''; rolePermissions = '';
  assignMembershipId = ''; assignRoleId = ''; assignDataScope = 'AllTenant'; assignOrgUnitId = '';
  limitRoleId = ''; limitMaxAmount = 50000; limitCurrency = 'BDT';
  delegatorMembershipId = ''; delegateMembershipId = ''; delegationStart = ''; delegationEnd = '';
  configKey = ''; configScope = 'Tenant'; configScopeRef = ''; configValue = ''; configEffective = '';
  secretName = ''; secretProviderKey = ''; secretValue = ''; rotateSecretId = ''; rotateValue = '';
  testEmailTo = ''; testEmailLocale = 'en';
  providerHost = ''; providerPort = 587; providerTls = true; providerUsername = ''; providerFromAddress = ''; providerFromName = ''; providerReplyTo = ''; providerSecretId = '';
  enqueueTo = ''; enqueueSubject = ''; enqueueHtml = ''; enqueueText = ''; enqueueLocale = 'en'; enqueuePriority = 5;
  suppressionEmail = ''; suppressionReason = 'Manual';
  templateKey = ''; templateLocale = 'en'; templateSubject = ''; templateHtml = ''; templateText = '';
  resModule = 'Core'; resKey = ''; resLocale = 'en'; resText = '';
  legalCode = ''; legalJurisdiction = 'BD'; legalSource = 'Bangladesh Labour Act, 2006 (as amended)'; legalName = '';
  calendarVersion = 1; calendarEffectiveFrom = '2026-01-01'; calendarHolidayDate = '2026-03-26'; calendarNameBn = ''; calendarNameEn = ''; calendarType = 'Statutory';
  wfCode = ''; wfName = ''; wfVersion = 1; wfSteps = '[{"step":1}]'; wfConditions = '{}';
  simCode = ''; simAmount = 1000; submitCode = ''; submitEntityType = 'ExpenseClaim'; submitEntityId = ''; submitAmount = 1000; submitCurrency = 'BDT'; rejectComment = 'Rejected via UI';
  category = 'General'; selectedFile: File | null = null; previousVersionId = '';
  seqModule = 'Core'; seqDocType = ''; seqBranch = 'DHK'; seqYear = '2026'; seqPrefix = 'INV'; seqPadding = 4; seqGap = 'AllowGaps'; seqHook = '';
  jobName = ''; jobType = 'ScheduledTest'; jobCron = '0 9 * * *'; jobNextRun = '2026-12-20T03:00:00Z'; jobTimeZone = 'Asia/Dhaka'; jobRecurring = true; jobIdempotency = '';
  apiClientName = ''; apiClientScopes = 'org.read'; webhookEvents = 'user.created'; webhookTarget = 'https://example.test/hook';
  entitlementFeature = 'module:hr.employees'; entitlementEnabled = true; entitlementLimit: number | null = null; entitlementSource = 'Plan'; entitlementExpires = '';
  importFile: File | null = null; importType = 'users'; importMode = 'AllOrNothing'; importLocale = 'en'; importDryRun = true; importIdempotency = '';
  importResult = ''; exportFormat = 'json'; exportStatus = '';
  retentionCategory = 'Documents'; retentionDays = 365;
  notificationRecipient = ''; notificationTemplate = 'LeaveApproved'; notificationTitle = ''; notificationBody = ''; notificationLocale = 'en';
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
      users: 'nav.usersInvites', organization: 'nav.organization', roles: 'nav.roles', configuration: 'nav.configuration',
      'email-queue': 'nav.emailTemplates', localization: 'nav.localization', legal: 'nav.legal', workflows: 'nav.workflows',
      documents: 'nav.documents', numbering: 'nav.numbering', jobs: 'nav.jobs', integrations: 'nav.integrations',
      entitlements: 'nav.entitlements', bulk: 'nav.bulk', audit: 'nav.auditGov', 'support-access': 'nav.support',
      notifications: 'nav.notifications', modules: 'nav.modules', security: 'nav.security',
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
    const u = this.rows('units').find((x) => x.id === id);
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
    units.forEach((u) => { if (!result.some((r) => r.id === u.id)) result.push({ ...u, indent: '', branch: '?' }); });
    return result;
  }

  formatMoney(value: number | string | null | undefined): string {
    const num = Number(value ?? 0);
    return new Intl.NumberFormat(this.i18n.locale() === 'bn-BD' ? 'bn-BD' : 'en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(num) + ' BDT';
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
          const [usersResult, roles] = await Promise.all([
            firstValueFrom(this.usersProxy.getUsers(this.usersPage(), 20)),
            firstValueFrom(this.authorizationProxy.getRoles()),
          ]);
          const users = Array.isArray(usersResult) ? usersResult : (usersResult?.items ?? []);
          this.usersTotal.set(Array.isArray(usersResult) ? usersResult.length : Number(usersResult?.totalCount ?? users.length));
          await this.setRows({ users: users || [], roles: roles || [] });
          if (!this.inviteRoleId && roles?.length) this.inviteRoleId = roles[0].id;
          break;
        }
        case 'organization': {
          const [units, positions] = await Promise.all([
            firstValueFrom(this.organizationProxy.getOrgUnits()),
            firstValueFrom(this.organizationProxy.getOrgPositions()),
          ]);
          await this.setRows({ units: units || [], positions: positions || [] });
          break;
        }
        case 'roles': {
          const [roles, assignments, limits, delegations, units] = await Promise.all([
            firstValueFrom(this.authorizationProxy.getRoles()),
            firstValueFrom(this.authorizationProxy.getRolesAssignments()),
            firstValueFrom(this.authorizationProxy.getApprovalLimits()),
            firstValueFrom(this.authorizationProxy.getDelegations()),
            firstValueFrom(this.organizationProxy.getOrgUnits()).catch(() => []),
          ]);
          await this.setRows({
            roles: roles || [],
            assignments: assignments || [],
            limits: limits || [],
            delegations: delegations || [],
            units: units || [],
          });
          break;
        }
        case 'configuration': {
          const [definitions, secrets] = await Promise.all([
            firstValueFrom(this.configurationProxy.getConfigDefinitions()),
            firstValueFrom(this.secretsProxy.getSecrets()),
          ]);
          await this.setRows({ definitions: definitions || [], secrets: secrets || [] });
          break;
        }
        case 'email-queue': {
          const [queue, templates, secrets] = await Promise.all([
            firstValueFrom(this.communicationProxy.getEmailQueue(undefined, this.queuePage(), 20)),
            firstValueFrom(this.communicationProxy.getCommunicationsTemplates()),
            firstValueFrom(this.secretsProxy.getSecrets()).catch(() => []),
          ]);
          this.queueTotal.set(Number(queue?.totalCount ?? queue?.items?.length ?? 0));
          await this.setRows({
            queue: queue?.items ?? [],
            templates: templates || [],
            secrets: secrets || [],
          });
          break;
        }
        case 'localization': {
          const resources = await firstValueFrom(this.localizationProxy.getLocalizationResources());
          await this.setRows({ resources: resources || [] });
          break;
        }
        case 'legal': {
          const [ruleSets, calendars, legalTemplates] = await Promise.all([
            firstValueFrom(this.legalProxy.getLegalRuleSets()),
            firstValueFrom(this.legalProxy.getLegalCalendars()),
            firstValueFrom(this.legalProxy.getLegalTemplates()),
          ]);
          await this.setRows({
            ruleSets: ruleSets || [],
            calendars: calendars || [],
            legalTemplates: legalTemplates || [],
          });
          break;
        }
        case 'workflows': {
          const [wfDefinitions, wfInstances] = await Promise.all([
            firstValueFrom(this.workflowProxy.getWorkflowDefinitions()),
            firstValueFrom(this.workflowProxy.getWorkflowInstances()),
          ]);
          await this.setRows({ wfDefinitions: wfDefinitions || [], wfInstances: wfInstances || [] });
          break;
        }
        case 'documents': {
          const documents = await firstValueFrom(this.documentsProxy.getDocuments());
          await this.setRows({ documents: documents || [] });
          break;
        }
        case 'numbering': {
          const sequences = await firstValueFrom(this.numberingProxy.getNumberingSequences());
          await this.setRows({ sequences: sequences || [] });
          break;
        }
        case 'jobs': {
          const jobs = await firstValueFrom(this.jobsProxy.getJobs());
          await this.setRows({ jobs: jobs || [] });
          break;
        }
        case 'integrations': {
          const [apiClients, webhooks] = await Promise.all([
            firstValueFrom(this.integrationsProxy.getApiClients()),
            firstValueFrom(this.integrationsProxy.getWebhookSubscriptions()),
          ]);
          await this.setRows({ apiClients: apiClients || [], webhooks: webhooks || [] });
          break;
        }
        case 'entitlements': {
          const entitlements = await firstValueFrom(this.integrationsProxy.getEntitlements());
          await this.setRows({ entitlements: entitlements || [] });
          break;
        }
        case 'audit': {
          const [auditResult, retention] = await Promise.all([
            firstValueFrom(this.auditProxy.getAudit(this.auditPage(), 20)),
            firstValueFrom(this.governanceProxy.getRetentionPolicies()),
          ]);
          const audit = Array.isArray(auditResult) ? auditResult : (auditResult?.items ?? []);
          this.auditTotal.set(Array.isArray(auditResult) ? auditResult.length : Number(auditResult?.totalCount ?? audit.length));
          await this.setRows({ audit: audit || [], retention: retention || [] });
          break;
        }
        case 'support-access': {
          const grants = await firstValueFrom(this.supportAccessProxy.getSupportAccessGrants());
          await this.setRows({ grants: grants || [] });
          break;
        }
        case 'notifications': {
          const notifications = await firstValueFrom(this.integrationsProxy.getNotifications());
          await this.setRows({ notifications: notifications || [] });
          if (!this.notificationRecipient && this.api.user()?.id) this.notificationRecipient = this.api.user()!.id;
          break;
        }
        case 'modules': {
          const result: any = await firstValueFrom(this.modulesProxy.getModules(1, 100));
          const modules = Array.isArray(result) ? result : (result?.items ?? []);
          await this.setRows({ modules });
          break;
        }
        case 'security': {
          const sessions = await firstValueFrom(this.authProxy.getAuthSessions());
          await this.setRows({ sessions: sessions || [] });
          break;
        }
      }
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : String(e));
    } finally {
      this.loading.set(false);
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

  changeAuditPage(page: number): void {
    this.auditPage.set(page);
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
            locale: this.inviteLocale,
          }),
        ),
      'Invitation queued',
    );
  }

  editTenantUser(u: any): void {
    this.editingUserId.set(u.id);
    this.tuName = u.displayName || ''; this.tuEmail = u.email || ''; this.tuPhone = u.phoneNumber || '';
    this.tuEmployee = u.employeeId || ''; this.tuLang = u.preferredLanguage || 'en'; this.tuPassword = '';
  }

  async saveTenantUser(): Promise<void> {
    const id = this.editingUserId(); if (!id) return;
    await this.run(async () => {
      await firstValueFrom(this.platformAdmin.updateTenantUser(id, {
        displayName: this.tuName, email: this.tuEmail, phoneNumber: this.tuPhone,
        employeeId: this.tuEmployee || null, preferredLanguage: this.tuLang, status: null,
      }));
      this.editingUserId.set(null);
    }, 'User updated');
  }

  async resetTenantUserPassword(): Promise<void> {
    const id = this.editingUserId(); if (!id) return;
    await this.run(async () => {
      await firstValueFrom(this.platformAdmin.resetTenantUserPassword(id, { newPassword: this.tuPassword }));
      this.tuPassword = '';
    }, 'Password reset');
  }

  async toggleTenantUserMfa(u: any): Promise<void> {
    await this.run(() => firstValueFrom(this.platformAdmin.setTenantUserMfa(u.id, { enabled: !u.mfaEnabled })), `MFA ${u.mfaEnabled ? 'disabled' : 'enabled'}`);
  }

  userAction(id: string, action: string): Promise<void> {
    return this.run(() => {
      const request = { reason: 'UI action' };
      const call =
        action === 'suspend'
          ? this.usersProxy.postUsersByIdSuspend(id, request)
          : action === 'disable'
            ? this.usersProxy.postUsersByIdDisable(id, request)
            : action === 'reactivate'
              ? this.usersProxy.postUsersByIdReactivate(id, request)
              : this.usersProxy.postUsersByIdTerminate(id, request);
      return firstValueFrom(call);
    }, `User ${action} done`);
  }

  createUnit(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.organizationProxy.postOrgUnits({
            type: this.unitType,
            code: this.unitCode,
            name: this.unitName,
            parentId: this.unitParentId || null,
          }),
        ),
      'Organization unit created',
    );
  }

  createPosition(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.organizationProxy.postOrgPositions({
            code: this.posCode,
            title: this.posTitle,
            grade: this.posGrade || null,
            organizationUnitId: this.posUnitId || null,
          }),
        ),
      'Position created',
    );
  }

  createTransfer(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.organizationProxy.postOrgTransfers({
            employeeReference: this.transferEmpRef,
            employeeName: this.transferEmpName || null,
            targetOrgUnitId: this.transferUnitId,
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
    return this.run(
      () =>
        firstValueFrom(
          this.authorizationProxy.postRoles({
            code: this.roleCode,
            name: this.roleName,
            permissionCodes: this.rolePermissions
              .split(',')
              .map((x) => x.trim())
              .filter(Boolean),
          }),
        ),
      'Role created',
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
    return this.run(
      () =>
        firstValueFrom(
          this.authorizationProxy.postApprovalLimits({
            roleId: this.limitRoleId || null,
            maxAmount: Number(this.limitMaxAmount),
            currency: this.limitCurrency,
          }),
        ),
      'Approval limit created',
    );
  }

  createDelegation(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.authorizationProxy.postDelegations({
            delegatorMembershipId: this.delegatorMembershipId,
            delegateMembershipId: this.delegateMembershipId,
            startsAtUtc: this.delegationStart,
            endsAtUtc: this.delegationEnd,
            scopeJson: '{}',
          }),
        ),
      'Delegation created',
    );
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
    return this.run(
      () =>
        firstValueFrom(
          this.communicationProxy.postEmailProviders({
            host: this.providerHost,
            port: Number(this.providerPort),
            useTls: this.providerTls,
            username: this.providerUsername,
            fromAddress: this.providerFromAddress,
            fromName: this.providerFromName,
            replyTo: this.providerReplyTo,
            secretReferenceId: this.providerSecretId || null,
            maxPerCycle: 50,
          }),
        ),
      'Provider saved',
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

  createCalendar(): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.legalProxy.postLegalCalendars({
            version: Number(this.calendarVersion),
            effectiveFrom: this.calendarEffectiveFrom,
            holidays: [
              {
                date: this.calendarHolidayDate,
                nameBn: this.calendarNameBn,
                nameEn: this.calendarNameEn,
                type: this.calendarType,
                isRestDay: true,
              },
            ],
          }),
        ),
      'Calendar created',
    );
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

  rejectWorkflow(id: string): Promise<void> {
    return this.run(
      () =>
        firstValueFrom(
          this.workflowProxy.postWorkflowInstancesByIdReject(id, { comment: this.rejectComment }),
        ),
      'Workflow rejected',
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
            nextRunUtc: this.jobNextRun || null,
            timeZone: this.jobTimeZone,
            recurring: this.jobRecurring,
            idempotencyKey: this.jobIdempotency || null,
          }),
        ),
      'Job created',
    );
  }

  executeJob(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.jobsProxy.postJobsByIdExecute(id, false)),
      'Job executed',
    );
  }

  cancelJob(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.jobsProxy.postJobsByIdCancel(id)),
      'Job cancelled',
    );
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
          }),
        ),
      'Webhook created',
    );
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
            reason: 'Revoked via UI',
          }),
        ),
      'Grant revoked',
    );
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
      () =>
        firstValueFrom(
          this.authProxy.postAuthMfaVerify({ code: this.mfaVerifyCode }),
        ),
      'MFA verified',
    );
  }

  revokeSession(id: string): Promise<void> {
    return this.run(
      () => firstValueFrom(this.authProxy.deleteAuthSessionsById(id)),
      'Session revoked',
    );
  }
}
