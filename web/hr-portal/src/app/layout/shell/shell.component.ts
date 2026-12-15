import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../../core/auth/auth.service';
import { ToastContainerComponent } from '../../shared/toast/toast-container.component';

interface NavItem {
  label: string;
  route: string;
  icon: 'job' | 'posted' | 'calendar' | 'eval' | 'verify' | 'mail' | 'offer' | 'share' | 'setup';
}

interface NavGroup {
  id: string;
  label: string;
  items: NavItem[];
}

const NAV_GROUPS: NavGroup[] = [
  {
    id: 'recruitment',
    label: 'Recruitment',
    items: [
      { label: 'Job Posting', route: '/jobs', icon: 'job' },
      { label: 'Posted Jobs', route: '/posted-jobs', icon: 'posted' },
      { label: 'Interview Schedule', route: '/interviews', icon: 'calendar' },
      { label: 'Interview Evaluation', route: '/evaluation', icon: 'eval' },
      { label: 'HR Verification', route: '/hr-verification', icon: 'verify' },
    ],
  },
  {
    id: 'templates',
    label: 'Templates',
    items: [
      { label: 'Email Templates', route: '/templates', icon: 'mail' },
      { label: 'Offer Letter Template', route: '/templates/offer', icon: 'offer' },
      { label: 'LinkedIn Post Template', route: '/templates/linkedin', icon: 'share' },
    ],
  },
  {
    id: 'setup',
    label: 'Setup',
    items: [{ label: 'Setup', route: '/setup', icon: 'setup' }],
  },
];

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive, ToastContainerComponent],
  template: `
    <div class="min-h-screen flex bg-[var(--page)] text-[var(--ink)]">
      <!-- Sidebar -->
      <aside
        class="bg-white border-r border-[var(--line)] flex flex-col shrink-0 transition-[width] duration-150"
        [style.width.px]="collapsed() ? 72 : 260"
      >
        <!-- Logo area 72px high -->
        <div class="h-[72px] px-4 flex items-center gap-3 border-b border-[var(--line)]">
          <div class="w-9 h-9 rounded-[4px] bg-[var(--brand)] text-white flex items-center justify-center font-bold text-[16px] shrink-0">
            JP
          </div>
          @if (!collapsed()) {
            <div class="min-w-0">
              <div class="font-bold text-[15px] text-[var(--navy)] truncate">
                {{ auth.user()?.companyName || 'HR Portal' }}
              </div>
              <div class="text-[11px] text-[var(--muted)] truncate">Recruitment Platform</div>
            </div>
          }
        </div>

        <nav class="flex-1 py-3 px-2 overflow-y-auto" aria-label="Main navigation">
          @for (group of navGroups; track group.id) {
            <div class="mb-2">
              @if (!collapsed()) {
                <button
                  type="button"
                  class="w-full flex items-center justify-between px-3 py-2 text-[12px] font-semibold text-[var(--muted)] uppercase tracking-wider bg-transparent border-0 cursor-pointer"
                  (click)="toggleGroup(group.id)"
                >
                  <span>{{ group.label }}</span>
                  <span>{{ expandedGroups().has(group.id) ? '▾' : '▸' }}</span>
                </button>
              }

              @if (collapsed() || expandedGroups().has(group.id)) {
                <ul class="list-none m-0 p-0 flex flex-col gap-1">
                  @for (item of group.items; track item.route) {
                    <li>
                      <a
                        [routerLink]="item.route"
                        routerLinkActive="bg-[var(--brand)] !text-white font-semibold"
                        [routerLinkActiveOptions]="{ exact: item.route === '/templates' }"
                        [attr.title]="collapsed() ? item.label : null"
                        class="h-[44px] px-3 rounded-[4px] flex items-center gap-3 text-[14px] text-[var(--ink)] no-underline hover:bg-[var(--row-hover)]"
                      >
                        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" class="shrink-0" aria-hidden="true">
                          @switch (item.icon) {
                            @case ('job') { <rect x="2" y="7" width="20" height="14" rx="2" /><path d="M16 7V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v2" /> }
                            @case ('posted') { <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" /><polyline points="14 2 14 8 20 8" /> }
                            @case ('calendar') { <rect x="3" y="4" width="18" height="18" rx="2" /><line x1="16" y1="2" x2="16" y2="6" /><line x1="8" y1="2" x2="8" y2="6" /><line x1="3" y1="10" x2="21" y2="10" /> }
                            @case ('eval') { <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2" /> }
                            @case ('verify') { <path d="M9 11l3 3L22 4" /><path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11" /> }
                            @case ('mail') { <path d="M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z" /><polyline points="22,6 12,13 2,6" /> }
                            @case ('offer') { <path d="M12 20h9" /><path d="M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4Z" /> }
                            @case ('share') { <circle cx="18" cy="5" r="3" /><circle cx="6" cy="12" r="3" /><circle cx="18" cy="19" r="3" /><line x1="8.59" y1="13.51" x2="15.42" y2="17.49" /><line x1="15.41" y1="6.51" x2="8.59" y2="10.49" /> }
                            @case ('setup') { <circle cx="12" cy="12" r="3" /><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 0 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 0 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 0 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 0 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.6.85 1 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1Z" /> }
                          }
                        </svg>
                        @if (!collapsed()) {
                          <span class="truncate">{{ item.label }}</span>
                        }
                      </a>
                    </li>
                  }
                </ul>
              }
            </div>
          }
        </nav>
      </aside>

      <!-- Main Column -->
      <div class="flex-1 min-w-0 flex flex-col">
        <!-- Top Bar 64px high -->
        <header class="h-[64px] bg-white border-b border-[var(--line)] px-6 flex items-center justify-between gap-4">
          <div class="flex items-center gap-4 min-w-0">
            <button
              type="button"
              class="w-9 h-9 flex items-center justify-center rounded-[4px] bg-transparent border border-transparent hover:border-[var(--line)] cursor-pointer text-[var(--ink)]"
              aria-label="Toggle sidebar"
              (click)="collapsed.set(!collapsed())"
            >
              <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
                <line x1="3" y1="6" x2="21" y2="6" />
                <line x1="3" y1="12" x2="21" y2="12" />
                <line x1="3" y1="18" x2="21" y2="18" />
              </svg>
            </button>
            <h1 class="m-0 text-[22px] font-bold text-[var(--brand)] truncate">{{ pageMeta().title }}</h1>
          </div>

          <div class="flex items-center gap-4 shrink-0">
            <span class="text-[13px] font-semibold text-[var(--ink)] hidden sm:inline">
              Welcome: {{ (auth.user()?.fullName || 'HR USER').toUpperCase() }}
            </span>

            <div class="flex items-center gap-1">
              <button type="button" class="w-9 h-9 flex items-center justify-center bg-transparent border-0 cursor-pointer text-[var(--ink)]" aria-label="Notifications">
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
                  <path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9" />
                  <path d="M13.73 21a2 2 0 0 1-3.46 0" />
                </svg>
              </button>
              <a routerLink="/jobs" class="w-9 h-9 flex items-center justify-center text-[var(--ink)]" aria-label="Search jobs">
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
                  <circle cx="11" cy="11" r="8" />
                  <line x1="21" y1="21" x2="16.65" y2="16.65" />
                </svg>
              </a>
              <a routerLink="/templates" class="w-9 h-9 flex items-center justify-center text-[var(--ink)]" aria-label="Email templates">
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
                  <path d="M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z" />
                  <polyline points="22,6 12,13 2,6" />
                </svg>
              </a>
              <button
                type="button"
                class="w-9 h-9 flex items-center justify-center bg-transparent border-0 cursor-pointer text-[var(--danger)]"
                aria-label="Sign out"
                (click)="signOut()"
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
                  <path d="M18.36 6.64a9 9 0 1 1-12.73 0" />
                  <line x1="12" y1="2" x2="12" y2="12" />
                </svg>
              </button>
            </div>
          </div>
        </header>

        <!-- Breadcrumb Row -->
        <div class="px-6 pt-3 flex justify-end text-[13px] text-[var(--muted)]">
          <span>Home / {{ pageMeta().section }} / <strong class="text-[var(--ink)]">{{ pageMeta().title }}</strong></span>
        </div>

        <!-- Content 24px padding -->
        <main class="flex-1 p-6">
          <router-outlet />
        </main>

        <!-- Footer Bar -->
        <footer class="px-6 py-3 border-t border-[var(--line)] bg-white flex items-center justify-between text-[13px] text-[var(--muted)]">
          <span>Automated Job Posting &amp; Recruitment Platform</span>
          <span>v{{ version }}</span>
        </footer>
      </div>
    </div>

    <app-toast-container />
  `,
})
export class ShellComponent {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly navGroups = NAV_GROUPS;
  readonly version = environment.version;
  readonly collapsed = signal(false);
  readonly expandedGroups = signal<Set<string>>(new Set(['recruitment', 'templates', 'setup']));
  readonly currentUrl = signal(this.router.url);

  readonly pageMeta = computed(() => {
    const url = this.currentUrl();
    if (url.includes('/platforms')) return { section: 'Recruitment', title: 'Platform Posting' };
    if (url.startsWith('/applications/')) return { section: 'Recruitment', title: 'Candidate Details' };
    if (url.includes('/shortlisted/email')) return { section: 'Recruitment', title: 'Compose Shortlist Email' };
    if (url.includes('/shortlisted/interview')) return { section: 'Recruitment', title: 'Schedule Interview' };
    if (url.startsWith('/posted-jobs')) return { section: 'Recruitment', title: 'Posted Jobs' };
    if (url.startsWith('/interviews')) return { section: 'Recruitment', title: 'Interview Schedule' };
    if (url.includes('/offer/')) return { section: 'Recruitment', title: 'Offer Letter' };
    if (url.startsWith('/evaluation')) return { section: 'Recruitment', title: 'Interview Evaluation' };
    if (url.startsWith('/hr-verification')) return { section: 'Recruitment', title: 'HR Verification' };
    if (url.startsWith('/templates/linkedin')) return { section: 'Templates', title: 'LinkedIn Post Template' };
    if (url.startsWith('/templates/offer')) return { section: 'Templates', title: 'Offer Letter Template' };
    if (url.startsWith('/templates')) return { section: 'Templates', title: 'Email Templates' };
    if (url.startsWith('/setup')) return { section: 'Setup', title: 'Setup' };
    return { section: 'Recruitment', title: 'Job Posting' };
  });

  constructor() {
    this.router.events
      .pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd))
      .subscribe((e) => this.currentUrl.set(e.urlAfterRedirects));
  }

  toggleGroup(id: string): void {
    this.expandedGroups.update((set) => {
      const next = new Set(set);
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });
  }

  signOut(): void {
    this.auth.logout().subscribe();
  }
}
