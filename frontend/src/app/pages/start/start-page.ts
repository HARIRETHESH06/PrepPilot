import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { TIMER_OPTIONS, errorMessage, timerLabel } from '../../core/helpers';

@Component({
  selector: 'app-start-page',
  imports: [ReactiveFormsModule],
  template: `
    <header class="page-head">
      <p class="eyebrow">Hi {{ firstName() }}</p>
      <h1>What role are you interviewing for?</h1>
      <p class="muted">
        Pick a role (or type your own). The AI will ask the questions, score each answer, and show you what a strong
        answer looks like.
      </p>
    </header>

    <form class="card" [formGroup]="form" (ngSubmit)="start()" novalidate>
      <div class="field">
        <label for="role">Role or topic</label>
        <input id="role" type="text" formControlName="role" placeholder="e.g. .NET Developer" maxlength="100" />
        @if (form.controls.role.invalid && form.controls.role.touched) {
          <small class="err">Enter a role (at least 2 characters).</small>
        }
        <div class="chips" role="group" aria-label="Suggested roles">
          @for (r of suggestions; track r) {
            <button type="button" class="chip-btn" [attr.aria-pressed]="form.controls.role.value === r" (click)="form.controls.role.setValue(r)">
              {{ r }}
            </button>
          }
        </div>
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

      @if (error()) {
        <div class="alert" role="alert">{{ error() }}</div>
      }

      <button type="submit" class="btn btn-primary" [disabled]="loading()">
        {{ loading() ? 'Preparing your questions…' : 'Start interview' }}
      </button>
    </form>
  `,
})
export class StartPage implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  /** Optional ?role=... in the URL (the dashboard's "Practice" links use it). Arrives via withComponentInputBinding(). */
  readonly role = input<string>();

  protected readonly suggestions = [
    '.NET Developer',
    'Angular Developer',
    'Full Stack Developer',
    'Frontend Developer',
    'HR / Behavioural',
  ];
  protected readonly levels = ['Fresher', 'Junior', 'Mid-level'];
  protected readonly counts = [3, 5, 7, 10];
  protected readonly timers = TIMER_OPTIONS;
  protected readonly timerText = timerLabel;

  protected readonly loading = signal(false);
  protected readonly error = signal('');

  protected readonly form = this.fb.nonNullable.group({
    role: ['.NET Developer', [Validators.required, Validators.minLength(2)]],
    level: ['Fresher'],
    questionCount: [5],
    timeLimitSeconds: [0],
    followUps: [true],
  });

  ngOnInit(): void {
    const fromUrl = this.role()?.trim();
    if (fromUrl) this.form.controls.role.setValue(fromUrl);
  }

  protected firstName(): string {
    return this.auth.user()?.name.split(' ')[0] ?? 'there';
  }

  protected start(): void {
    this.error.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { role, ...options } = this.form.getRawValue();
    this.loading.set(true);

    this.api.startInterview({ role: role.trim(), ...options }).subscribe({
      next: (session) => this.router.navigate(['/interview', session.id]),
      error: (err) => {
        this.error.set(errorMessage(err));
        this.loading.set(false);
      },
    });
  }
}
