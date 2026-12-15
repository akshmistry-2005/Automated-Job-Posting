import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { extractApiError } from '../../core/models/api-error.model';
import { PlaceholderPaletteComponent } from '../../shared/placeholder-palette/placeholder-palette.component';
import { ToastService } from '../../shared/toast/toast.service';
import { PlaceholderInfo } from '../emails/email-api.service';
import {
  LinkedInApiService,
  LinkedInVisualConfig,
  PreviewLinkedInTemplateResult,
  UpdateLinkedInTemplatePayload,
} from './linkedin-api.service';

@Component({
  selector: 'app-linkedin-template',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PlaceholderPaletteComponent],
  template: `
    <div class="flex flex-col gap-4">
      @if (loading()) {
        <div class="panel p-6 text-[var(--muted)]">Loading LinkedIn post template...</div>
      } @else if (loadError(); as err) {
        <div class="panel p-6">
          <div class="text-[var(--danger)] mb-3">{{ err }}</div>
          <button type="button" class="btn btn-neutral" (click)="load()">Retry</button>
        </div>
      } @else {
        <div class="panel p-4 flex items-center justify-between gap-4">
          <div>
            <h1 class="m-0 text-[18px] font-bold text-[var(--navy)]">LinkedIn Post &amp; Image Template</h1>
            <p class="m-0 text-[13px] text-[var(--muted)]">
              Automatically renders a job card PNG and caption with a tracked <code>src=linkedin</code> apply link whenever a job is posted to LinkedIn.
            </p>
          </div>
          <div class="flex gap-2">
            <button type="button" class="btn btn-neutral" [disabled]="previewing()" (click)="preview()">
              {{ previewing() ? 'Rendering...' : 'Preview with Sample Data' }}
            </button>
            <button type="button" class="btn btn-primary" [disabled]="saving()" (click)="save()">
              {{ saving() ? 'Saving...' : 'Save Template' }}
            </button>
          </div>
        </div>

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <form [formGroup]="form" (ngSubmit)="save()" class="panel p-6 flex flex-col gap-4" novalidate>
            @if (formError(); as err) {
              <div role="alert" class="p-3 rounded-[4px] border border-[var(--danger)] bg-red-50 text-[var(--danger)] text-[13px]">
                {{ err }}
              </div>
            }

            <div>
              <label for="li-tpl-name" class="block text-[13px] font-semibold mb-1">Template Name</label>
              <input id="li-tpl-name" type="text" class="form-input" formControlName="name" />
            </div>

            <app-placeholder-palette
              [placeholders]="placeholders()"
              (selectToken)="insertToken($event)"
            />

            <div>
              <label for="li-caption" class="block text-[13px] font-semibold mb-1">
                LinkedIn Caption Template (include <code>{{ '{{apply_url}}' }}</code> for <code>src=linkedin</code> tracking)
              </label>
              <textarea
                id="li-caption"
                rows="8"
                class="form-input font-mono text-[13px]"
                formControlName="captionTemplate"
                (focus)="activeField.set('caption')"
              ></textarea>
            </div>

            <div class="border-t border-[var(--line)] pt-4 flex flex-col gap-3">
              <div class="flex items-center justify-between gap-2">
                <h2 class="m-0 text-[15px] font-bold text-[var(--navy)]">Image Card Design</h2>
                <label class="inline-flex items-center gap-2 text-[13px] font-semibold cursor-pointer">
                  <input type="checkbox" formControlName="useCustomSvg" />
                  Edit Raw SVG Template
                </label>
              </div>

              @if (!form.controls.useCustomSvg.value) {
                <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
                  <div>
                    <label for="li-bg-start" class="block text-[12px] font-semibold mb-1">Background Start</label>
                    <input id="li-bg-start" type="color" class="form-input !p-1 h-10" formControlName="backgroundStart" />
                  </div>
                  <div>
                    <label for="li-bg-end" class="block text-[12px] font-semibold mb-1">Background End</label>
                    <input id="li-bg-end" type="color" class="form-input !p-1 h-10" formControlName="backgroundEnd" />
                  </div>
                  <div>
                    <label for="li-accent" class="block text-[12px] font-semibold mb-1">Accent Color</label>
                    <input id="li-accent" type="color" class="form-input !p-1 h-10" formControlName="accentColor" />
                  </div>
                </div>

                <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                  <div>
                    <label for="li-badge" class="block text-[12px] font-semibold mb-1">Top Badge Text</label>
                    <input id="li-badge" type="text" class="form-input" formControlName="badgeText" />
                  </div>
                  <div>
                    <label for="li-footer" class="block text-[12px] font-semibold mb-1">Footer Text</label>
                    <input id="li-footer" type="text" class="form-input" formControlName="footerText" />
                  </div>
                </div>

                <div class="flex flex-wrap gap-4 pt-1 text-[13px]">
                  <label class="inline-flex items-center gap-2 cursor-pointer">
                    <input type="checkbox" formControlName="showDepartment" />
                    Show Department
                  </label>
                  <label class="inline-flex items-center gap-2 cursor-pointer">
                    <input type="checkbox" formControlName="showSkills" />
                    Show Key Skills Bar
                  </label>
                </div>
              } @else {
                <div>
                  <label for="li-svg" class="block text-[13px] font-semibold mb-1">Custom Image SVG Template (1200x627)</label>
                  <textarea
                    id="li-svg"
                    rows="11"
                    class="form-input font-mono text-[12px]"
                    formControlName="imageSvgTemplate"
                    (focus)="activeField.set('svg')"
                  ></textarea>
                </div>
              }
            </div>
          </form>

          <div class="panel p-6 flex flex-col gap-4">
            <div class="flex items-center justify-between gap-2">
              <h2 class="m-0 text-[18px] font-bold text-[var(--navy)]">Sample Preview</h2>
              @if (previewDataUrl(); as url) {
                <a [href]="url" download="linkedin-job-card-sample.png" class="btn btn-neutral !h-8 !px-3 text-[12px] no-underline">
                  Download Sample PNG
                </a>
              }
            </div>

            @if (previewResult(); as p) {
              <div>
                <div class="text-[12px] font-semibold uppercase tracking-wider text-[var(--muted)] mb-2">
                  Generated Job Image (1200 x 627 PNG)
                </div>
                <div class="border border-[var(--line)] rounded-[4px] overflow-hidden bg-slate-100">
                  <img [src]="previewDataUrl()" alt="LinkedIn job card preview" class="w-full h-auto block" />
                </div>
              </div>

              <div>
                <div class="text-[12px] font-semibold uppercase tracking-wider text-[var(--muted)] mb-2">
                  Generated LinkedIn Caption
                </div>
                <pre class="m-0 p-3 border border-[var(--line)] rounded-[4px] bg-[var(--head)] whitespace-pre-wrap font-sans text-[13px] leading-relaxed">{{ p.caption }}</pre>
              </div>
            } @else {
              <div class="text-[var(--muted)] text-[13px]">Click "Preview with Sample Data" to render the PNG card and caption.</div>
            }
          </div>
        </div>
      }
    </div>
  `,
})
export class LinkedInTemplateComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(LinkedInApiService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly formError = signal<string | null>(null);
  readonly previewing = signal(false);
  readonly saving = signal(false);
  readonly activeField = signal<'caption' | 'svg'>('caption');
  readonly placeholders = signal<PlaceholderInfo[]>([]);
  readonly previewResult = signal<PreviewLinkedInTemplateResult | null>(null);

  readonly previewDataUrl = computed(() => {
    const p = this.previewResult();
    return p?.imageBase64Png ? `data:image/png;base64,${p.imageBase64Png}` : null;
  });

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required]],
    captionTemplate: ['', [Validators.required]],
    imageSvgTemplate: [''],
    backgroundStart: ['#0f172a'],
    backgroundEnd: ['#1e3a8a'],
    accentColor: ['#f97316'],
    badgeText: ["WE'RE HIRING"],
    footerText: ['Apply now using the link in post'],
    showDepartment: [true],
    showSkills: [true],
    useCustomSvg: [false],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.api.getPlaceholders().subscribe({
      next: (ph) => this.placeholders.set(ph),
    });

    this.api.getTemplate().subscribe({
      next: (tpl) => {
        this.patchFromTemplate(tpl.name, tpl.captionTemplate, tpl.imageSvgTemplate, tpl.visualConfig);
        this.loading.set(false);
        this.preview();
      },
      error: (err) => {
        this.loadError.set(extractApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  insertToken(token: string): void {
    const control = this.activeField() === 'svg' && this.form.controls.useCustomSvg.value
      ? this.form.controls.imageSvgTemplate
      : this.form.controls.captionTemplate;
    const curr = control.value;
    control.setValue(curr ? `${curr}${curr.endsWith(' ') || curr.endsWith('\n') ? '' : ' '}${token}` : token);
  }

  preview(): void {
    this.previewing.set(true);
    this.formError.set(null);
    this.api.previewTemplate(this.buildPayload()).subscribe({
      next: (res) => {
        this.previewResult.set(res);
        if (!this.form.controls.useCustomSvg.value) {
          this.form.controls.imageSvgTemplate.setValue(res.imageSvg);
        }
        this.previewing.set(false);
      },
      error: (err) => {
        this.previewing.set(false);
        const msg = extractApiError(err).message;
        this.formError.set(msg);
        this.toast.error(msg);
      },
    });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.toast.error('Please fill in template name and caption.');
      return;
    }

    this.saving.set(true);
    this.formError.set(null);
    this.api.updateTemplate(this.buildPayload()).subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.patchFromTemplate(saved.name, saved.captionTemplate, saved.imageSvgTemplate, saved.visualConfig);
        this.toast.success('LinkedIn post template saved.');
        this.preview();
      },
      error: (err) => {
        this.saving.set(false);
        const msg = extractApiError(err).message;
        this.formError.set(msg);
        this.toast.error(msg);
      },
    });
  }

  private patchFromTemplate(
    name: string,
    captionTemplate: string,
    imageSvgTemplate: string,
    vc: LinkedInVisualConfig,
  ): void {
    this.form.patchValue({
      name,
      captionTemplate,
      imageSvgTemplate,
      backgroundStart: vc.backgroundStart,
      backgroundEnd: vc.backgroundEnd,
      accentColor: vc.accentColor,
      badgeText: vc.badgeText,
      footerText: vc.footerText,
      showDepartment: vc.showDepartment,
      showSkills: vc.showSkills,
      useCustomSvg: vc.useCustomSvg,
    });
  }

  private buildPayload(): UpdateLinkedInTemplatePayload {
    const raw = this.form.getRawValue();
    return {
      name: raw.name,
      captionTemplate: raw.captionTemplate,
      imageSvgTemplate: raw.useCustomSvg ? raw.imageSvgTemplate : null,
      visualConfig: {
        backgroundStart: raw.backgroundStart,
        backgroundEnd: raw.backgroundEnd,
        accentColor: raw.accentColor,
        badgeText: raw.badgeText,
        footerText: raw.footerText,
        showDepartment: raw.showDepartment,
        showSkills: raw.showSkills,
        useCustomSvg: raw.useCustomSvg,
      },
    };
  }
}
