import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { extractApiError } from '../../core/models/api-error.model';
import { IstDatePipe, IstTimePipe } from '../../shared/pipes/ist-date.pipe';
import { ToastService } from '../../shared/toast/toast.service';
import { JobPlatform } from '../jobs/jobs-api.service';
import { LinkedInApiService } from '../linkedin/linkedin-api.service';
import { JobPlatformPosts, PlatformPostItem, PlatformPostingApiService } from './platform-posting-api.service';

@Component({
  selector: 'app-platform-posting',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, IstDatePipe, IstTimePipe],
  template: `
    <div class="flex flex-col gap-5">
      <div class="flex items-center justify-between">
        <h1 class="m-0 text-[20px] font-bold text-[var(--navy)]">
          @if (data(); as d) {
            {{ d.jobCode }} — {{ d.jobTitle }} (Platform Posting)
          } @else {
            Platform Posting
          }
        </h1>
        <a routerLink="/jobs" class="btn btn-neutral">Back to Job Posting</a>
      </div>

      @if (loading()) {
        <div class="panel p-6 text-[var(--muted)]">Loading platform listings...</div>
      } @else if (error(); as err) {
        <div class="panel p-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
        </div>
      } @else if (data(); as d) {
        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          @for (item of d.platforms; track item.platform) {
            <section class="panel p-5 flex flex-col gap-4">
              <div class="flex items-center justify-between gap-2">
                <h2 class="m-0 text-[17px] font-bold text-[var(--navy)]">{{ item.platformLabel }}</h2>
                <span
                  class="px-2.5 py-0.5 rounded-[4px] text-[12px] font-bold"
                  [class.bg-emerald-50]="item.status === 'LIVE' || item.status === 'POSTED'"
                  [class.text-emerald-700]="item.status === 'LIVE' || item.status === 'POSTED'"
                  [class.bg-amber-50]="item.status === 'READY_TO_POST'"
                  [class.text-amber-700]="item.status === 'READY_TO_POST'"
                  [class.bg-red-50]="item.status === 'FAILED'"
                  [class.text-red-700]="item.status === 'FAILED'"
                >
                  {{ item.status }}
                </span>
              </div>

              @if (item.lastError) {
                <div class="p-2.5 rounded-[4px] border border-red-300 bg-red-50 text-red-800 text-[12px]">
                  Auto-post error: {{ item.lastError }}
                </div>
              }

              @if (item.postedAt) {
                <div class="text-[12px] text-[var(--muted)]">
                  Updated at {{ item.postedAt | istDate }} {{ item.postedAt | istTime }}
                  @if (item.externalUrl) {
                    · <a [href]="item.externalUrl" target="_blank" rel="noopener noreferrer" class="text-[var(--link)]">View external listing</a>
                  }
                </div>
              }

              <div>
                <label class="block text-[12px] font-semibold uppercase tracking-wider text-[var(--muted)] mb-1">
                  Tracked Apply Link
                </label>
                <div class="flex gap-2">
                  <input
                    type="text"
                    readonly
                    class="form-input font-mono text-[12px]"
                    [attr.aria-label]="item.platformLabel + ' Apply link'"
                    [value]="item.applyUrl"
                  />
                  <button
                    type="button"
                    class="btn btn-neutral shrink-0"
                    (click)="copy(item.applyUrl, item.platformLabel + ' apply link')"
                  >
                    Copy Link
                  </button>
                </div>
              </div>

              <div>
                <div class="flex items-center justify-between mb-1">
                  <label class="text-[12px] font-semibold uppercase tracking-wider text-[var(--muted)]">
                    Generated Listing Copy
                  </label>
                  <button
                    type="button"
                    class="btn btn-neutral !h-8 !px-3 text-[12px]"
                    (click)="copy(item.listingText, item.platformLabel + ' listing text')"
                  >
                    Copy Text
                  </button>
                </div>
                <textarea
                  readonly
                  rows="7"
                  class="form-input font-mono text-[12px]"
                  [attr.aria-label]="item.platformLabel + ' listing copy'"
                >{{ item.listingText }}</textarea>
              </div>

              @if (item.platform === 'LINKEDIN') {
                <div>
                  <div class="flex items-center justify-between mb-1">
                    <label class="text-[12px] font-semibold uppercase tracking-wider text-[var(--muted)]">
                      Generated LinkedIn Job Card Image
                    </label>
                    @if (linkedInImageUrl(); as imgUrl) {
                      <a [href]="imgUrl" [download]="d.jobCode + '-linkedin.png'" class="btn btn-neutral !h-8 !px-3 text-[12px] no-underline">
                        Download PNG
                      </a>
                    }
                  </div>
                  @if (linkedInImageUrl(); as imgUrl) {
                    <div class="border border-[var(--line)] rounded-[4px] overflow-hidden bg-slate-100">
                      <img [src]="imgUrl" [alt]="d.jobCode + ' LinkedIn image'" class="w-full h-auto block" />
                    </div>
                  } @else {
                    <div class="p-3 border border-[var(--line)] rounded-[4px] text-[12px] text-[var(--muted)]">
                      Rendering job card image...
                    </div>
                  }
                </div>
              }

              @if (item.platform !== 'CAREER_PAGE') {
                <div class="pt-3 border-t border-[var(--line)] flex flex-wrap items-center gap-2">
                  @if (item.platform === 'LINKEDIN') {
                    <button
                      type="button"
                      class="btn btn-primary shrink-0"
                      [disabled]="publishingLinkedIn()"
                      (click)="publishLinkedIn(item)"
                    >
                      {{ publishingLinkedIn() ? 'Publishing...' : (item.status === 'POSTED' ? 'Post Again to LinkedIn' : 'Publish to LinkedIn') }}
                    </button>
                  }
                  <input
                    type="url"
                    class="form-input flex-1"
                    [attr.aria-label]="item.platformLabel + ' external URL'"
                    placeholder="Optional external job URL (https://...)"
                    [(ngModel)]="externalUrls[item.platform]"
                  />
                  <button
                    type="button"
                    class="btn btn-neutral shrink-0"
                    [disabled]="savingPlatform() === item.platform"
                    (click)="markPosted(item)"
                  >
                    {{ item.status === 'POSTED' ? 'Update Posted URL' : 'Mark as Posted' }}
                  </button>
                </div>
              }
            </section>
          }
        </div>
      }
    </div>
  `,
})
export class PlatformPostingComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(PlatformPostingApiService);
  private readonly linkedInApi = inject(LinkedInApiService);
  private readonly toast = inject(ToastService);

  private jobId = 0;
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly data = signal<JobPlatformPosts | null>(null);
  readonly savingPlatform = signal<JobPlatform | null>(null);
  readonly publishingLinkedIn = signal(false);
  readonly linkedInImageUrl = signal<string | null>(null);
  readonly externalUrls: Partial<Record<JobPlatform, string>> = {};

  ngOnInit(): void {
    this.jobId = Number(this.route.snapshot.paramMap.get('id'));
    this.load();
  }

  ngOnDestroy(): void {
    const url = this.linkedInImageUrl();
    if (url) {
      URL.revokeObjectURL(url);
    }
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.getJobPlatformPosts(this.jobId).subscribe({
      next: (res) => {
        this.data.set(res);
        for (const p of res.platforms) {
          this.externalUrls[p.platform] = p.externalUrl ?? '';
        }
        this.loading.set(false);
        if (res.platforms.some((p) => p.platform === 'LINKEDIN')) {
          this.loadLinkedInImage();
        }
      },
      error: (err) => {
        this.error.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  loadLinkedInImage(): void {
    this.linkedInApi.getJobImageBlob(this.jobId).subscribe({
      next: (blob) => {
        const prev = this.linkedInImageUrl();
        if (prev) {
          URL.revokeObjectURL(prev);
        }
        this.linkedInImageUrl.set(URL.createObjectURL(blob));
      },
    });
  }

  publishLinkedIn(item: PlatformPostItem): void {
    this.publishingLinkedIn.set(true);
    this.linkedInApi.publishJob(this.jobId).subscribe({
      next: (res) => {
        this.publishingLinkedIn.set(false);
        this.data.update((curr) =>
          curr
            ? {
                ...curr,
                platforms: curr.platforms.map((p) =>
                  p.platform === 'LINKEDIN'
                    ? { ...p, status: res.status, externalUrl: res.externalUrl, lastError: res.lastError, postedAt: res.postedAt }
                    : p,
                ),
              }
            : curr,
        );
        if (res.externalUrl) {
          this.externalUrls['LINKEDIN'] = res.externalUrl;
        }
        this.toast.success('Job published to LinkedIn!');
      },
      error: (err) => {
        this.publishingLinkedIn.set(false);
        const msg = extractApiError(err).message;
        this.toast.error(msg);
        this.load();
      },
    });
  }

  copy(text: string, label: string): void {
    if (navigator.clipboard?.writeText) {
      void navigator.clipboard.writeText(text);
    }
    this.toast.success(`Copied ${label}.`);
  }

  markPosted(item: PlatformPostItem): void {
    const extUrl = this.externalUrls[item.platform] ?? null;
    this.savingPlatform.set(item.platform);
    this.api.markAsPosted(this.jobId, item.platform, extUrl).subscribe({
      next: (updated) => {
        this.data.update((curr) =>
          curr
            ? {
                ...curr,
                platforms: curr.platforms.map((p) => (p.platform === updated.platform ? updated : p)),
              }
            : curr,
        );
        this.savingPlatform.set(null);
        this.toast.success(`${item.platformLabel} marked Posted.`);
      },
      error: (err) => {
        this.savingPlatform.set(null);
        this.toast.error(extractApiError(err).message);
      },
    });
  }
}
