import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { extractApiError } from '../../core/models/api-error.model';
import { IstDatePipe, IstTimePipe } from '../../shared/pipes/ist-date.pipe';
import { ToastService } from '../../shared/toast/toast.service';
import { EmailApiService, SetupChecklist, SmtpSecurityMode } from '../emails/email-api.service';
import { GoogleConnectionStatus, InterviewsApiService } from '../interviews/interviews-api.service';
import { LinkedInApiService, LinkedInConnectionStatus } from '../linkedin/linkedin-api.service';
import { AuditLogItem, PlatformPostingApiService } from '../platform-posting/platform-posting-api.service';
import { SetupApiService } from './setup-api.service';

type SetupTab = 'company' | 'email' | 'google' | 'linkedin' | 'origins' | 'audit';

@Component({
  selector: 'app-setup',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, FormsModule, IstDatePipe, IstTimePipe],
  template: `
    <div class="panel p-6">
      <!-- Tabs -->
      <div class="flex border-b border-[var(--line)] mb-6 gap-2" role="tablist">
        @for (t of tabs; track t.id) {
          <button
            type="button"
            role="tab"
            [attr.aria-selected]="activeTab() === t.id"
            class="px-4 py-2.5 text-[14px] font-semibold bg-transparent border-0 border-b-2 cursor-pointer"
            [style.border-bottom-color]="activeTab() === t.id ? 'var(--brand)' : 'transparent'"
            [style.color]="activeTab() === t.id ? 'var(--brand)' : 'var(--muted)'"
            (click)="selectTab(t.id)"
          >
            {{ t.label }}
          </button>
        }
      </div>

      @if (loading()) {
        <div class="text-[var(--muted)] py-8">Loading setup settings...</div>
      } @else if (loadError(); as err) {
        <div class="py-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="loadAll()">Retry</button>
        </div>
      } @else {
        @switch (activeTab()) {
          @case ('company') {
            <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
              <!-- Company Profile Form -->
              <form [formGroup]="companyForm" (ngSubmit)="saveCompany()" class="lg:col-span-2 flex flex-col gap-4" novalidate>
                <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">Company Profile</h2>

                <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div>
                    <label for="company-name" class="block text-[13px] font-semibold mb-1">Company Name</label>
                    <input id="company-name" type="text" class="form-input" formControlName="companyName" />
                  </div>
                  <div>
                    <label for="career-url" class="block text-[13px] font-semibold mb-1">Career Site Base URL</label>
                    <input id="career-url" type="url" class="form-input" formControlName="careerSiteBaseUrl" />
                  </div>
                  <div>
                    <label for="contact-email" class="block text-[13px] font-semibold mb-1">Contact Email</label>
                    <input id="contact-email" type="email" class="form-input" formControlName="contactEmail" />
                  </div>
                  <div>
                    <label for="hr-name" class="block text-[13px] font-semibold mb-1">HR Name</label>
                    <input id="hr-name" type="text" class="form-input" formControlName="hrName" />
                  </div>
                  <div>
                    <label for="hr-email" class="block text-[13px] font-semibold mb-1">HR Email</label>
                    <input id="hr-email" type="email" class="form-input" formControlName="hrEmail" />
                  </div>
                  <div>
                    <label for="job-id-width" class="block text-[13px] font-semibold mb-1">
                      Job ID Width (Preview: {{ jobIdPreview() }})
                    </label>
                    <input id="job-id-width" type="number" min="3" max="8" class="form-input" formControlName="jobIdPadWidth" />
                  </div>
                </div>

                <div>
                  <label for="company-address" class="block text-[13px] font-semibold mb-1">Company Address</label>
                  <input id="company-address" type="text" class="form-input" formControlName="address" />
                </div>

                <div class="flex justify-end">
                  <button type="submit" class="btn btn-primary" [disabled]="savingCompany()">
                    {{ savingCompany() ? 'Saving...' : 'Save Company Profile' }}
                  </button>
                </div>
              </form>

              <!-- Logo Upload + Password Card -->
              <div class="flex flex-col gap-6">
                <div class="border border-[var(--line)] rounded-[4px] p-4">
                  <h3 class="m-0 text-[15px] font-bold text-[var(--navy)] mb-3">Company Logo</h3>
                  @if (logoUrl(); as src) {
                    <div class="mb-3 p-3 bg-[var(--head)] border border-[var(--line)] flex justify-center">
                      <img [src]="src" alt="Company logo" class="max-h-20 object-contain" />
                    </div>
                  } @else {
                    <div class="mb-3 p-4 bg-[var(--head)] border border-[var(--line)] text-center text-[13px] text-[var(--muted)]">
                      No logo uploaded
                    </div>
                  }
                  <label class="block text-[12px] text-[var(--muted)] mb-2">PNG or JPEG, up to 1 MB</label>
                  <input
                    type="file"
                    accept=".png,.jpg,.jpeg,image/png,image/jpeg"
                    aria-label="Upload company logo"
                    (change)="onLogoSelected($event)"
                  />
                </div>

                <form [formGroup]="passwordForm" (ngSubmit)="changePassword()" class="border border-[var(--line)] rounded-[4px] p-4 flex flex-col gap-3" novalidate>
                  <h3 class="m-0 text-[15px] font-bold text-[var(--navy)]">Change Password</h3>
                  <div>
                    <label for="curr-pass" class="block text-[12px] font-semibold mb-1">Current Password</label>
                    <input id="curr-pass" type="password" class="form-input" formControlName="currentPassword" />
                  </div>
                  <div>
                    <label for="new-pass" class="block text-[12px] font-semibold mb-1">New Password (min 8 chars)</label>
                    <input id="new-pass" type="password" class="form-input" formControlName="newPassword" />
                  </div>
                  <button type="submit" class="btn btn-neutral" [disabled]="savingPassword()">
                    {{ savingPassword() ? 'Updating...' : 'Update Password' }}
                  </button>
                </form>
              </div>
            </div>
          }

          @case ('origins') {
            <div class="max-w-2xl flex flex-col gap-4">
              <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">Allowed Website Origins (CORS)</h2>
              <p class="m-0 text-[13px] text-[var(--muted)]">
                Only these origins are permitted to call the public Careers API with <code>x-tenant-slug</code>.
              </p>

              <div class="flex gap-2">
                <input
                  type="url"
                  class="form-input"
                  placeholder="https://careers.pravion.com"
                  aria-label="New website origin"
                  [ngModel]="newOrigin()"
                  (ngModelChange)="newOrigin.set($event)"
                />
                <button type="button" class="btn btn-neutral" (click)="addOrigin()">Add Origin</button>
              </div>

              <ul class="list-none m-0 p-0 border border-[var(--line)] divide-y divide-[var(--row-sep)]">
                @for (origin of origins(); track origin) {
                  <li class="px-3 py-2.5 flex items-center justify-between">
                    <span class="font-mono text-[13px]">{{ origin }}</span>
                    <button
                      type="button"
                      class="btn btn-danger !h-8 !px-3 text-[12px]"
                      (click)="removeOrigin(origin)"
                    >
                      Remove
                    </button>
                  </li>
                } @empty {
                  <li class="px-3 py-4 text-center text-[var(--muted)] text-[13px]">No website origins configured.</li>
                }
              </ul>

              <div class="flex justify-end">
                <button type="button" class="btn btn-primary" [disabled]="savingOrigins()" (click)="saveOrigins()">
                  {{ savingOrigins() ? 'Saving...' : 'Save Allowed Origins' }}
                </button>
              </div>
            </div>
          }

          @case ('email') {
            <div class="max-w-3xl flex flex-col gap-5">
              @if (checklist(); as chk) {
                <div class="p-3 rounded-[4px] border border-[var(--line)] bg-[var(--head)] flex flex-wrap gap-3 items-center text-[13px]">
                  <span class="font-bold text-[var(--navy)]">Setup Checklist:</span>
                  <span [class.text-emerald-700]="chk.emailConfigured" [class.text-amber-700]="!chk.emailConfigured">
                    {{ chk.emailConfigured ? '✓ Email (SMTP)' : '○ Email (SMTP not configured)' }}
                  </span>
                  <span [class.text-emerald-700]="chk.templatesConfigured">
                    {{ chk.templatesConfigured ? '✓ Email Templates' : '○ Email Templates' }}
                  </span>
                  <span class="text-[var(--muted)]">
                    {{ chk.googleConfigured ? '✓ Google Meet' : '○ Google Meet (Module 8)' }}
                  </span>
                </div>
              }

              <form [formGroup]="emailForm" (ngSubmit)="saveEmail()" class="flex flex-col gap-4" novalidate>
                <div class="flex items-center justify-between gap-4">
                  <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">Email Connection (SMTP)</h2>
                  @if (lastTestAt(); as testedAt) {
                    <span
                      class="px-2.5 py-1 rounded-[4px] text-[12px] font-semibold"
                      [class.bg-emerald-50]="lastTestOk() === true"
                      [class.text-emerald-700]="lastTestOk() === true"
                      [class.bg-red-50]="lastTestOk() === false"
                      [class.text-red-700]="lastTestOk() === false"
                    >
                      {{ lastTestOk() ? 'Test Passed' : 'Test Failed' }} · {{ testedAt | istDate }} {{ testedAt | istTime }}
                    </span>
                  }
                </div>

                @if (emailTestBanner(); as tb) {
                  <div
                    role="status"
                    class="p-3 rounded-[4px] border text-[13px]"
                    [class.border-emerald-400]="tb.ok"
                    [class.bg-emerald-50]="tb.ok"
                    [class.text-emerald-800]="tb.ok"
                    [class.border-red-400]="!tb.ok"
                    [class.bg-red-50]="!tb.ok"
                    [class.text-red-800]="!tb.ok"
                  >
                    {{ tb.message }}
                  </div>
                }

                <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
                  <div class="md:col-span-2">
                    <label for="smtp-host" class="block text-[13px] font-semibold mb-1">SMTP Host</label>
                    <input id="smtp-host" type="text" class="form-input" formControlName="host" placeholder="smtp.gmail.com" />
                  </div>
                  <div>
                    <label for="smtp-port" class="block text-[13px] font-semibold mb-1">SMTP Port</label>
                    <input id="smtp-port" type="number" class="form-input" formControlName="port" />
                  </div>
                  <div>
                    <label for="smtp-security" class="block text-[13px] font-semibold mb-1">Security</label>
                    <select id="smtp-security" class="form-input" formControlName="security">
                      <option value="STARTTLS">STARTTLS</option>
                      <option value="SSL">SSL</option>
                      <option value="NONE">NONE</option>
                    </select>
                  </div>
                  <div>
                    <label for="smtp-user" class="block text-[13px] font-semibold mb-1">Username</label>
                    <input id="smtp-user" type="text" class="form-input" formControlName="username" />
                  </div>
                  <div>
                    <label for="smtp-pass" class="block text-[13px] font-semibold mb-1">Password</label>
                    <input
                      id="smtp-pass"
                      type="password"
                      class="form-input"
                      formControlName="password"
                      [placeholder]="hasStoredPassword() ? 'Leave blank to keep saved password' : 'Enter SMTP password'"
                    />
                  </div>
                  <div>
                    <label for="smtp-from-name" class="block text-[13px] font-semibold mb-1">From Name</label>
                    <input id="smtp-from-name" type="text" class="form-input" formControlName="fromName" />
                  </div>
                  <div class="md:col-span-2">
                    <label for="smtp-from-address" class="block text-[13px] font-semibold mb-1">From Address</label>
                    <input id="smtp-from-address" type="email" class="form-input" formControlName="fromAddress" />
                  </div>
                </div>

                <div class="flex justify-end gap-2">
                  <button
                    type="button"
                    class="btn btn-neutral"
                    [disabled]="testingEmail() || !emailConfigured()"
                    (click)="sendTestEmail()"
                  >
                    {{ testingEmail() ? 'Sending Test...' : 'Send Test Email' }}
                  </button>
                  <button type="submit" class="btn btn-primary" [disabled]="savingEmail()">
                    {{ savingEmail() ? 'Saving...' : 'Save Email Settings' }}
                  </button>
                </div>
              </form>
            </div>
          }

          @case ('google') {
            <div class="max-w-2xl flex flex-col gap-4">
              <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">Google Calendar &amp; Meet</h2>
              <p class="m-0 text-[13px] text-[var(--muted)]">
                Connect your Google account to automatically generate Google Meet links when scheduling online interviews.
                If the app is in Google Testing mode, refresh tokens expire after about 7 days — use Reconnect if scheduling prompts for re-authorization.
              </p>

              @if (googleBanner(); as gb) {
                <div
                  role="status"
                  class="p-3 rounded-[4px] border text-[13px]"
                  [class.border-emerald-400]="gb.ok"
                  [class.bg-emerald-50]="gb.ok"
                  [class.text-emerald-800]="gb.ok"
                  [class.border-red-400]="!gb.ok"
                  [class.bg-red-50]="!gb.ok"
                  [class.text-red-800]="!gb.ok"
                >
                  {{ gb.message }}
                </div>
              }

              @if (googleStatus(); as gs) {
                <div class="p-4 border border-[var(--line)] rounded-[4px] bg-white flex flex-col gap-3">
                  <div class="flex items-center justify-between gap-4">
                    <div>
                      <div class="text-[14px] font-bold text-[var(--navy)]">
                        @if (gs.connected) {
                          Connected as {{ gs.accountEmail }}
                        } @else {
                          Not connected
                        }
                      </div>
                      @if (gs.connected && gs.connectedAt) {
                        <div class="text-[12px] text-[var(--muted)]">
                          Connected at {{ gs.connectedAt | istDate }} {{ gs.connectedAt | istTime }}
                        </div>
                      } @else if (!gs.oauthConfigured) {
                        <div class="text-[12px] text-[var(--danger)]">
                          Server Google__ClientId / Google__ClientSecret are not configured yet.
                        </div>
                      }
                    </div>

                    <div class="flex gap-2">
                      @if (gs.connected) {
                        <button type="button" class="btn btn-neutral" [disabled]="connectingGoogle()" (click)="connectGoogle()">
                          Reconnect
                        </button>
                        <button type="button" class="btn btn-danger" [disabled]="disconnectingGoogle()" (click)="disconnectGoogle()">
                          {{ disconnectingGoogle() ? 'Disconnecting...' : 'Disconnect' }}
                        </button>
                      } @else {
                        <button
                          type="button"
                          class="btn btn-primary"
                          [disabled]="connectingGoogle() || !gs.oauthConfigured"
                          (click)="connectGoogle()"
                        >
                          {{ connectingGoogle() ? 'Redirecting...' : 'Connect with Google' }}
                        </button>
                      }
                    </div>
                  </div>
                </div>
              } @else {
                <div class="text-[13px] text-[var(--muted)]">Loading Google connection status...</div>
              }
            </div>
          }

          @case ('linkedin') {
            <div class="max-w-2xl flex flex-col gap-4">
              <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">LinkedIn Auto-Posting</h2>
              <p class="m-0 text-[13px] text-[var(--muted)]">
                Connect your LinkedIn account to automatically publish a job post with a generated job card image, caption, and tracked <code>src=linkedin</code> apply link whenever a job is posted with LinkedIn selected.
              </p>

              @if (linkedInBanner(); as lb) {
                <div
                  role="status"
                  class="p-3 rounded-[4px] border text-[13px]"
                  [class.border-emerald-400]="lb.ok"
                  [class.bg-emerald-50]="lb.ok"
                  [class.text-emerald-800]="lb.ok"
                  [class.border-red-400]="!lb.ok"
                  [class.bg-red-50]="!lb.ok"
                  [class.text-red-800]="!lb.ok"
                >
                  {{ lb.message }}
                </div>
              }

              @if (linkedInStatus(); as ls) {
                <div class="p-4 border border-[var(--line)] rounded-[4px] bg-white flex flex-col gap-3">
                  <div class="flex items-center justify-between gap-4">
                    <div>
                      <div class="text-[14px] font-bold text-[var(--navy)]">
                        @if (ls.connected) {
                          Connected as {{ ls.displayName }}
                          @if (ls.accountEmail) {
                            <span class="font-normal text-[var(--muted)]">({{ ls.accountEmail }})</span>
                          }
                        } @else {
                          Not connected
                        }
                      </div>
                      @if (ls.connected && ls.connectedAt) {
                        <div class="text-[12px] text-[var(--muted)]">
                          Connected at {{ ls.connectedAt | istDate }} {{ ls.connectedAt | istTime }}
                          @if (ls.accessTokenExpiresAt) {
                            · Token expires {{ ls.accessTokenExpiresAt | istDate }}
                          }
                        </div>
                      } @else if (!ls.oauthConfigured) {
                        <div class="text-[12px] text-[var(--danger)]">
                          Server LinkedIn__ClientId / LinkedIn__ClientSecret are not configured yet in .env.
                        </div>
                      }
                    </div>

                    <div class="flex gap-2">
                      @if (ls.connected) {
                        <button type="button" class="btn btn-neutral" [disabled]="connectingLinkedIn()" (click)="connectLinkedIn()">
                          Reconnect
                        </button>
                        <button type="button" class="btn btn-danger" [disabled]="disconnectingLinkedIn()" (click)="disconnectLinkedIn()">
                          {{ disconnectingLinkedIn() ? 'Disconnecting...' : 'Disconnect' }}
                        </button>
                      } @else {
                        <button
                          type="button"
                          class="btn btn-primary"
                          [disabled]="connectingLinkedIn() || !ls.oauthConfigured"
                          (click)="connectLinkedIn()"
                        >
                          {{ connectingLinkedIn() ? 'Redirecting...' : 'Connect with LinkedIn' }}
                        </button>
                      }
                    </div>
                  </div>
                </div>
              } @else {
                <div class="text-[13px] text-[var(--muted)]">Loading LinkedIn connection status...</div>
              }
            </div>
          }

          @case ('audit') {
            <div class="flex flex-col gap-4">
              <div class="flex items-center justify-between">
                <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">Tenant Audit Log</h2>
                <button type="button" class="btn btn-neutral" (click)="loadAuditLogs()">Refresh</button>
              </div>
              <div class="overflow-x-auto border border-[var(--line)]">
                <table class="w-full border-collapse">
                  <thead>
                    <tr class="h-[40px] border-b border-[var(--line-strong)] bg-[var(--head)] text-left text-[12px] uppercase tracking-wider">
                      <th class="px-3">Time (IST)</th>
                      <th class="px-3">Actor</th>
                      <th class="px-3">Action</th>
                      <th class="px-3">Entity</th>
                      <th class="px-3">Details</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (log of auditLogs(); track log.id) {
                      <tr class="h-[40px] border-b border-[var(--row-sep)] text-[13px]">
                        <td class="px-3">{{ log.createdAt | istDate }} {{ log.createdAt | istTime }}</td>
                        <td class="px-3">{{ log.actor }}</td>
                        <td class="px-3 font-semibold text-[var(--navy)]">{{ log.action }}</td>
                        <td class="px-3">{{ log.entityType }} · {{ log.entityId }}</td>
                        <td class="px-3 font-mono text-[12px] text-[var(--muted)]">{{ log.detailsJson || '-' }}</td>
                      </tr>
                    } @empty {
                      <tr>
                        <td colspan="5" class="px-3 py-6 text-center text-[var(--muted)] text-[13px]">No audit entries recorded yet.</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>
          }
        }
      }
    </div>
  `,
})
export class SetupComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly setupApi = inject(SetupApiService);
  private readonly emailApi = inject(EmailApiService);
  private readonly interviewsApi = inject(InterviewsApiService);
  private readonly linkedInApi = inject(LinkedInApiService);
  private readonly platformApi = inject(PlatformPostingApiService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);

  readonly tabs: { id: SetupTab; label: string }[] = [
    { id: 'company', label: 'Company' },
    { id: 'email', label: 'Email' },
    { id: 'google', label: 'Google' },
    { id: 'linkedin', label: 'LinkedIn' },
    { id: 'origins', label: 'Website origins' },
    { id: 'audit', label: 'Audit log' },
  ];

  readonly activeTab = signal<SetupTab>('company');
  readonly loading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly savingCompany = signal(false);
  readonly savingOrigins = signal(false);
  readonly savingPassword = signal(false);
  readonly savingEmail = signal(false);
  readonly testingEmail = signal(false);
  readonly emailConfigured = signal(false);
  readonly hasStoredPassword = signal(false);
  readonly lastTestAt = signal<string | null>(null);
  readonly lastTestOk = signal<boolean | null>(null);
  readonly emailTestBanner = signal<{ ok: boolean; message: string } | null>(null);
  readonly checklist = signal<SetupChecklist | null>(null);
  readonly googleStatus = signal<GoogleConnectionStatus | null>(null);
  readonly googleBanner = signal<{ ok: boolean; message: string } | null>(null);
  readonly connectingGoogle = signal(false);
  readonly disconnectingGoogle = signal(false);
  readonly linkedInStatus = signal<LinkedInConnectionStatus | null>(null);
  readonly linkedInBanner = signal<{ ok: boolean; message: string } | null>(null);
  readonly connectingLinkedIn = signal(false);
  readonly disconnectingLinkedIn = signal(false);
  readonly auditLogs = signal<AuditLogItem[]>([]);
  private emailLoaded = false;
  private googleLoaded = false;
  private linkedInLoaded = false;
  private auditLoaded = false;

  readonly emailForm = this.fb.nonNullable.group({
    host: ['', [Validators.required]],
    port: [587, [Validators.required, Validators.min(1), Validators.max(65535)]],
    security: ['STARTTLS' as SmtpSecurityMode, [Validators.required]],
    username: [''],
    password: [''],
    fromName: ['', [Validators.required]],
    fromAddress: ['', [Validators.required, Validators.email]],
  });

  readonly logoUrl = signal<string | null>(null);
  readonly origins = signal<string[]>([]);
  readonly newOrigin = signal('');
  readonly padWidthSignal = signal(4);

  readonly jobIdPreview = computed(() => `JOB${'1'.padStart(this.padWidthSignal(), '0')}`);

  readonly companyForm = this.fb.nonNullable.group({
    companyName: ['', [Validators.required]],
    address: [''],
    contactEmail: ['', [Validators.required, Validators.email]],
    hrName: ['', [Validators.required]],
    hrEmail: ['', [Validators.required, Validators.email]],
    careerSiteBaseUrl: ['', [Validators.required]],
    jobIdPadWidth: [4, [Validators.required, Validators.min(3), Validators.max(8)]],
  });

  readonly passwordForm = this.fb.nonNullable.group({
    currentPassword: ['', [Validators.required]],
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
  });

  constructor() {
    this.companyForm.controls.jobIdPadWidth.valueChanges.subscribe((v) => {
      if (v >= 3 && v <= 8) {
        this.padWidthSignal.set(v);
      }
    });
  }

  ngOnInit(): void {
    const requestedTab = this.route.snapshot.queryParamMap.get('tab') as SetupTab | null;
    if (requestedTab && this.tabs.some((t) => t.id === requestedTab)) {
      this.activeTab.set(requestedTab);
    }
    const gStatus = this.route.snapshot.queryParamMap.get('google');
    const gErr = this.route.snapshot.queryParamMap.get('googleError');
    if (gStatus === 'connected') {
      this.googleBanner.set({ ok: true, message: 'Google Calendar account connected successfully.' });
    } else if (gErr) {
      this.googleBanner.set({ ok: false, message: `Google connection failed: ${gErr}` });
    }
    const liStatus = this.route.snapshot.queryParamMap.get('linkedin');
    const liErr = this.route.snapshot.queryParamMap.get('linkedinError');
    if (liStatus === 'connected') {
      this.linkedInBanner.set({ ok: true, message: 'LinkedIn account connected successfully.' });
    } else if (liErr) {
      this.linkedInBanner.set({ ok: false, message: `LinkedIn connection failed: ${liErr}` });
    }
    this.loadAll();
  }

  selectTab(tab: SetupTab): void {
    this.activeTab.set(tab);
    if (tab === 'email' && !this.emailLoaded) {
      this.loadEmailSettings();
    } else if (tab === 'google' && !this.googleLoaded) {
      this.loadGoogleStatus();
    } else if (tab === 'linkedin' && !this.linkedInLoaded) {
      this.loadLinkedInStatus();
    } else if (tab === 'audit' && !this.auditLoaded) {
      this.loadAuditLogs();
    }
  }

  loadAll(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.setupApi.getCompanyProfile().subscribe({
      next: (profile) => {
        this.companyForm.patchValue({
          companyName: profile.companyName,
          address: profile.address,
          contactEmail: profile.contactEmail,
          hrName: profile.hrName,
          hrEmail: profile.hrEmail,
          careerSiteBaseUrl: profile.careerSiteBaseUrl,
          jobIdPadWidth: profile.jobIdPadWidth,
        });
        this.padWidthSignal.set(profile.jobIdPadWidth);
        this.logoUrl.set(profile.hasLogo ? this.setupApi.logoFullUrl() : null);

        this.setupApi.getOrigins().subscribe({
          next: (res) => {
            this.origins.set(res.origins);
            this.loading.set(false);
            if (this.activeTab() === 'email') {
              this.loadEmailSettings();
            } else if (this.activeTab() === 'google') {
              this.loadGoogleStatus();
            } else if (this.activeTab() === 'linkedin') {
              this.loadLinkedInStatus();
            }
          },
          error: (err) => {
            this.loadError.set(extractApiError(err).message);
            this.loading.set(false);
          },
        });
      },
      error: (err) => {
        this.loadError.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  saveCompany(): void {
    if (this.companyForm.invalid) {
      this.companyForm.markAllAsTouched();
      this.toast.error('Please fill all required company profile fields.');
      return;
    }

    this.savingCompany.set(true);
    this.setupApi.updateCompanyProfile(this.companyForm.getRawValue()).subscribe({
      next: (updated) => {
        this.savingCompany.set(false);
        this.padWidthSignal.set(updated.jobIdPadWidth);
        this.toast.success('Company profile saved.');
      },
      error: (err) => {
        this.savingCompany.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  onLogoSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) {
      return;
    }

    this.setupApi.uploadLogo(file).subscribe({
      next: (updated) => {
        this.logoUrl.set(updated.hasLogo ? this.setupApi.logoFullUrl() : null);
        this.toast.success('Company logo updated.');
      },
      error: (err) => {
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  addOrigin(): void {
    const candidate = this.newOrigin().trim().replace(/\/+$/, '');
    if (!candidate) {
      return;
    }
    if (!this.origins().includes(candidate)) {
      this.origins.update((list) => [...list, candidate]);
    }
    this.newOrigin.set('');
  }

  removeOrigin(origin: string): void {
    this.origins.update((list) => list.filter((o) => o !== origin));
  }

  saveOrigins(): void {
    this.savingOrigins.set(true);
    this.setupApi.updateOrigins(this.origins()).subscribe({
      next: (res) => {
        this.origins.set(res.origins);
        this.savingOrigins.set(false);
        this.toast.success('Allowed origins updated.');
      },
      error: (err) => {
        this.savingOrigins.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  changePassword(): void {
    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      this.toast.error('Please enter your current password and a new password (min 8 characters).');
      return;
    }

    this.savingPassword.set(true);
    this.auth.changePassword(this.passwordForm.getRawValue()).subscribe({
      next: () => {
        this.savingPassword.set(false);
        this.passwordForm.reset();
        this.toast.success('Password updated successfully.');
      },
      error: (err) => {
        this.savingPassword.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  loadEmailSettings(): void {
    this.emailLoaded = true;
    this.emailApi.getEmailConnection().subscribe({
      next: (conn) => {
        this.emailConfigured.set(conn.configured);
        this.hasStoredPassword.set(conn.hasPassword);
        this.lastTestAt.set(conn.lastTestAt);
        this.lastTestOk.set(conn.lastTestOk);
        this.emailForm.patchValue({
          host: conn.host,
          port: conn.port,
          security: conn.security,
          username: conn.username,
          password: '',
          fromName: conn.fromName,
          fromAddress: conn.fromAddress,
        });
      },
      error: (err) => this.toast.error(extractApiError(err).message),
    });

    this.emailApi.getChecklist().subscribe({
      next: (chk) => this.checklist.set(chk),
    });
  }

  saveEmail(): void {
    if (this.emailForm.invalid) {
      this.emailForm.markAllAsTouched();
      this.toast.error('Please fill all required SMTP settings.');
      return;
    }

    const raw = this.emailForm.getRawValue();
    this.savingEmail.set(true);
    this.emailTestBanner.set(null);
    this.emailApi
      .saveEmailConnection({
        host: raw.host,
        port: Number(raw.port),
        security: raw.security,
        username: raw.username,
        password: raw.password ? raw.password : null,
        fromName: raw.fromName,
        fromAddress: raw.fromAddress,
      })
      .subscribe({
        next: (saved) => {
          this.savingEmail.set(false);
          this.emailConfigured.set(saved.configured);
          this.hasStoredPassword.set(saved.hasPassword);
          this.emailForm.controls.password.setValue('');
          this.toast.success('Email settings saved securely.');
          this.emailApi.getChecklist().subscribe({ next: (chk) => this.checklist.set(chk) });
        },
        error: (err) => {
          this.savingEmail.set(false);
          this.toast.error(extractApiError(err).message);
        },
      });
  }

  sendTestEmail(): void {
    this.testingEmail.set(true);
    this.emailTestBanner.set(null);
    this.emailApi.sendTestEmail().subscribe({
      next: (res) => {
        this.testingEmail.set(false);
        this.lastTestOk.set(res.ok);
        this.lastTestAt.set(new Date().toISOString());
        if (res.ok) {
          this.emailTestBanner.set({ ok: true, message: 'Test email sent successfully!' });
          this.toast.success('Test email sent.');
        } else {
          this.emailTestBanner.set({ ok: false, message: res.error || 'SMTP test failed.' });
          this.toast.error(res.error || 'SMTP test failed.');
        }
      },
      error: (err) => {
        this.testingEmail.set(false);
        const msg = extractApiError(err).message;
        this.emailTestBanner.set({ ok: false, message: msg });
        this.toast.error(msg);
      },
    });
  }

  loadGoogleStatus(): void {
    this.googleLoaded = true;
    this.interviewsApi.getGoogleStatus().subscribe({
      next: (gs) => this.googleStatus.set(gs),
      error: (err) => this.toast.error(extractApiError(err).message),
    });
  }

  connectGoogle(): void {
    this.connectingGoogle.set(true);
    this.interviewsApi.getGoogleConnectUrl().subscribe({
      next: ({ authorizationUrl }) => {
        this.connectingGoogle.set(false);
        this.navigateExternal(authorizationUrl);
      },
      error: (err) => {
        this.connectingGoogle.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  disconnectGoogle(): void {
    this.disconnectingGoogle.set(true);
    this.interviewsApi.disconnectGoogle().subscribe({
      next: () => {
        this.disconnectingGoogle.set(false);
        this.googleStatus.update((prev) =>
          prev
            ? { ...prev, connected: false, accountEmail: null, connectedAt: null }
            : { oauthConfigured: true, connected: false, accountEmail: null, connectedAt: null },
        );
        this.googleBanner.set({ ok: true, message: 'Google account disconnected.' });
        this.toast.success('Google account disconnected.');
      },
      error: (err) => {
        this.disconnectingGoogle.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  navigateExternal(url: string): void {
    window.location.assign(url);
  }

  loadLinkedInStatus(): void {
    this.linkedInLoaded = true;
    this.linkedInApi.getStatus().subscribe({
      next: (ls) => this.linkedInStatus.set(ls),
      error: (err) => this.toast.error(extractApiError(err).message),
    });
  }

  connectLinkedIn(): void {
    this.connectingLinkedIn.set(true);
    this.linkedInApi.getConnectUrl().subscribe({
      next: ({ authorizationUrl }) => {
        this.connectingLinkedIn.set(false);
        this.navigateExternal(authorizationUrl);
      },
      error: (err) => {
        this.connectingLinkedIn.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  disconnectLinkedIn(): void {
    this.disconnectingLinkedIn.set(true);
    this.linkedInApi.disconnect().subscribe({
      next: () => {
        this.disconnectingLinkedIn.set(false);
        this.linkedInStatus.update((prev) =>
          prev
            ? { ...prev, connected: false, displayName: null, accountEmail: null, connectedAt: null, accessTokenExpiresAt: null }
            : { oauthConfigured: true, connected: false, displayName: null, accountEmail: null, connectedAt: null, accessTokenExpiresAt: null },
        );
        this.linkedInBanner.set({ ok: true, message: 'LinkedIn account disconnected.' });
        this.toast.success('LinkedIn account disconnected.');
      },
      error: (err) => {
        this.disconnectingLinkedIn.set(false);
        this.toast.error(extractApiError(err).message);
      },
    });
  }

  loadAuditLogs(): void {
    this.auditLoaded = true;
    this.platformApi.listAuditLogs(100).subscribe({
      next: (rows) => this.auditLogs.set(rows),
      error: (err) => this.toast.error(extractApiError(err).message),
    });
  }
}
