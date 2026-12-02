import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { TIMER_OPTIONS, errorMessage, timerLabel } from '../../core/helpers';

const MAX_BYTES = 5 * 1024 * 1024;
const ALLOWED = ['.pdf', '.docx', '.txt'];

/** Returns an error message for a bad file, or '' when the file is fine. Checked here for fast feedback; the API checks again. */
export function validateResumeFile(file: { name: string; size: number }): string {
  const ext = file.name.slice(file.name.lastIndexOf('.')).toLowerCase();
  if (!ALLOWED.includes(ext)) return 'Please choose a PDF, DOCX or TXT file.';
  if (file.size === 0) return 'That file is empty.';
  if (file.size > MAX_BYTES) return 'That file is larger than 5 MB.';
  return '';
}

@Component({
  selector: 'app-resume-page',
  imports: [ReactiveFormsModule],
  template: `
    <header class="page-head">
      <p class="eyebrow">Resume interview</p>
      <h1>Get questions about your own resume</h1>
      <p class="muted">
        Upload your resume and the AI asks about the projects and skills you listed, just like a real interviewer reading
        your CV.
      </p>
    </header>

    <form class="card" [formGroup]="form" (ngSubmit)="start()" novalidate>
      <div class="field">
        <label for="file">Resume file (PDF, DOCX or TXT, up to 5 MB)</label>
        <input id="file" type="file" accept=".pdf,.docx,.txt" (change)="onFile($event)" />
        @if (file(); as f) {
          <small class="muted">Selected: {{ f.name }} ({{ sizeText(f.size) }})</small>
        }
        @if (fileError()) {
          <small class="err">{{ fileError() }}</small>
        }
      </div>

      <div class="grid-2">
        <div class="field">
          <label for="level">Experience level</label>
          <select id="level" formControlName="level">
            @for (l of levels; track l) {
              <option [value]="l">{{ l }}</option>
            }
          </select>
        </div>

        <div class="field">
          <label for="count">Number of questions</label>
          <select id="count" formControlName="questionCount">
            @for (n of counts; track n) {
              <option [ngValue]="n">{{ n }}</option>
            }
          </select>
        </div>
      </div>

      <div class="grid-2">
        <div class="field">
          <label for="timer">Timer</label>
          <select id="timer" formControlName="timeLimitSeconds">
            @for (t of timers; track t) {
              <option [ngValue]="t">{{ timerText(t) }}</option>
            }
          </select>
        </div>

        <div class="field">
          <span class="label">Follow-up questions</span>
          <label class="check">
            <input type="checkbox" formControlName="followUps" />
            <span>Let the interviewer dig deeper after each answer</span>
          </label>
        </div>
      </div>

      <p class="privacy">
        <strong>Privacy:</strong> your resume is read once to create the questions. The file and its text are not saved.
        With Gemini AI switched on, the text is also sent to Google to write the questions. With Demo AI it is only
        read by this app's own server.
      </p>

      @if (error()) {
        <div class="alert" role="alert">{{ error() }}</div>
      }

      <button type="submit" class="btn btn-primary" [disabled]="loading()">
        {{ loading() ? 'Reading your resume…' : 'Start resume interview' }}
      </button>
    </form>
  `,
})
export class ResumePage {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  protected readonly levels = ['Fresher', 'Junior', 'Mid-level'];
  protected readonly counts = [3, 5, 7, 10];
  protected readonly timers = TIMER_OPTIONS;
  protected readonly timerText = timerLabel;

  protected readonly file = signal<File | null>(null);
  protected readonly fileError = signal('');
  protected readonly loading = signal(false);
  protected readonly error = signal('');

  protected readonly form = this.fb.nonNullable.group({
    level: ['Fresher'],
    questionCount: [5],
    timeLimitSeconds: [0],
    followUps: [true],
  });

  protected sizeText(bytes: number): string {
    return bytes < 1024 * 1024 ? `${Math.max(1, Math.round(bytes / 1024))} KB` : `${(bytes / 1024 / 1024).toFixed(1)} MB`;
  }

  protected onFile(event: Event): void {
    const picked = (event.target as HTMLInputElement).files?.[0] ?? null;
    this.error.set('');

    if (!picked) {
      this.file.set(null);
      this.fileError.set('');
      return;
    }

    const problem = validateResumeFile(picked);
    this.fileError.set(problem);
    this.file.set(problem ? null : picked);
  }

  protected start(): void {
    this.error.set('');
    const file = this.file();
    if (!file) {
      this.fileError.set(this.fileError() || 'Choose your resume file first.');
      return;
    }

    this.loading.set(true);
    this.api.startResumeInterview(file, this.form.getRawValue()).subscribe({
      next: (session) => this.router.navigate(['/interview', session.id]),
      error: (err) => {
        this.error.set(errorMessage(err));
        this.loading.set(false);
      },
    });
  }
}
