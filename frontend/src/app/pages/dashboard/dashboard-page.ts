import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { errorMessage, scoreLabel, scoreTone } from '../../core/helpers';
import { Dashboard, SessionSummary } from '../../core/models';

@Component({
  selector: 'app-dashboard-page',
  imports: [RouterLink, DatePipe, DecimalPipe],
  template: `
    <header class="page-head">
      <p class="eyebrow">Your progress</p>
      <h1>Dashboard</h1>
    </header>

    @if (loading()) {
      <p class="muted">Loading your stats…</p>
    } @else if (error()) {
      <div class="alert" role="alert">{{ error() }}</div>
    } @else if (data(); as d) {
      @if (d.totalSessions === 0) {
        <div class="card empty">
          <h2>No interviews yet</h2>
          <p class="muted">Take your first practice interview and your progress will show up here.</p>
          <a routerLink="/" class="btn btn-primary">Start your first interview</a>
        </div>
      } @else {
        <div class="stats">
          <div class="card stat">
            <span class="stat-label">Interviews started</span>
            <span class="stat-value">{{ d.totalSessions }}</span>
          </div>
          <div class="card stat">
            <span class="stat-label">Completed</span>
            <span class="stat-value">{{ d.completedSessions }}</span>
          </div>
          <div class="card stat">
            <span class="stat-label">Average score</span>
            <span class="stat-value">{{ d.overallAverage !== null ? (d.overallAverage | number: '1.0-1') : '–' }}<small>/10</small></span>
          </div>
          <div class="card stat">
            <span class="stat-label">Best score</span>
            <span class="stat-value">{{ d.bestScore !== null ? (d.bestScore | number: '1.0-1') : '–' }}<small>/10</small></span>
          </div>
        </div>

        @if (d.topics.length > 0) {
          <section class="card">
            <h2 class="section-title">Weak topics</h2>
            @if (d.topics[0].averageScore < 7) {
              <p class="muted">
                Start with <strong>{{ d.topics[0].topic }}</strong>. It is your lowest-scoring topic so far.
              </p>
            } @else {
              <p class="muted">Nice work: every topic you have practised averages 7 or higher.</p>
            }

            @for (t of weakTopics(d); track t.topic) {
              <div class="role-row">
                <div class="role-head">
                  <span>{{ t.topic }}</span>
                  <span class="muted">
                    {{ t.averageScore | number: '1.0-1' }}/10 · {{ label(t.averageScore) }} · {{ t.answered }}
                    {{ t.answered === 1 ? 'answer' : 'answers' }}
                  </span>
                </div>
                <div class="meter"><div class="meter-fill" [attr.data-tone]="tone(t.averageScore)" [style.width.%]="t.averageScore * 10"></div></div>
                <a class="practice-link" routerLink="/" [queryParams]="{ role: t.topic }">Practice {{ t.topic }}</a>
              </div>
            }
          </section>
        }

        @if (d.trend.length > 0) {
          <section class="card">
            <h2 class="section-title">Score trend</h2>
            <p class="muted">
              Average score of your {{ d.trend.length === 1 ? 'completed interview' : 'last ' + d.trend.length + ' completed interviews' }}.
            </p>
            <div class="trend" role="img" [attr.aria-label]="trendSummary(d)">
              @for (p of d.trend; track p.sessionId) {
                <div class="trend-col">
                  <span class="trend-val">{{ p.score | number: '1.0-1' }}</span>
                  <div class="trend-bar" [attr.data-tone]="tone(p.score)" [style.height.%]="p.score * 10"></div>
                  <span class="trend-lbl">{{ p.date | date: 'd MMM' }}</span>
                </div>
              }
            </div>
          </section>
        }

        @if (d.byRole.length > 0) {
          <section class="card">
            <h2 class="section-title">By role</h2>
            @for (r of d.byRole; track r.role) {
              <div class="role-row">
                <div class="role-head">
                  <span>{{ r.role }}</span>
                  <span class="muted">{{ r.sessions }} {{ r.sessions === 1 ? 'interview' : 'interviews' }} · {{ r.averageScore | number: '1.0-1' }}/10</span>
                </div>
                <div class="meter"><div class="meter-fill" [attr.data-tone]="tone(r.averageScore)" [style.width.%]="r.averageScore * 10"></div></div>
              </div>
            }
          </section>
        }

        <section class="card">
          <h2 class="section-title">History</h2>
          @if (deleteError()) {
            <div class="alert" role="alert">{{ deleteError() }}</div>
          }
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th scope="col">Role</th>
                  <th scope="col">Level</th>
                  <th scope="col">Date</th>
                  <th scope="col">Progress</th>
                  <th scope="col">Score</th>
                  <th scope="col"><span class="sr-only">Actions</span></th>
                </tr>
              </thead>
              <tbody>
                @for (s of sessions(); track s.id) {
                  <tr>
                    <td>
                      {{ s.role }}
                      @if (s.source === 'Resume') {
                        <span class="tag">Resume</span>
                      }
                    </td>
                    <td>{{ s.level }}</td>
                    <td>{{ s.startedAt | date: 'd MMM y' }}</td>
                    <td>{{ s.answeredQuestions }}/{{ s.totalQuestions }}</td>
                    <td>
                      @if (s.averageScore !== null) {
                        <span class="chip" [attr.data-tone]="tone(s.averageScore)">{{ s.averageScore | number: '1.0-1' }}/10</span>
                      } @else {
                        <span class="muted">In progress</span>
                      }
                    </td>
                    <td class="actions-cell">
                      <a [routerLink]="['/interview', s.id]">{{ s.completedAt ? 'Review' : 'Resume' }}</a>
                      <button
                        type="button"
                        class="link-danger"
                        [disabled]="deletingId() === s.id"
                        [attr.aria-label]="'Delete ' + s.role + ' interview from ' + (s.startedAt | date: 'd MMM y')"
                        (click)="remove(s)"
                      >
                        {{ deletingId() === s.id ? 'Deleting…' : 'Delete' }}
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>
      }
    }
  `,
})
export class DashboardPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly data = signal<Dashboard | null>(null);
  protected readonly sessions = signal<SessionSummary[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly deletingId = signal<number | null>(null);
  protected readonly deleteError = signal('');

  protected readonly tone = scoreTone;
  protected readonly label = scoreLabel;

  ngOnInit(): void {
    // Two independent requests, fired together; we continue when both are back.
    forkJoin({ dashboard: this.api.dashboard(), sessions: this.api.listInterviews() }).subscribe({
      next: ({ dashboard, sessions }) => {
        this.data.set(dashboard);
        this.sessions.set(sessions);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(errorMessage(err));
        this.loading.set(false);
      },
    });
  }

  /** The five weakest topics (the API already sorts weakest first). */
  protected weakTopics(d: Dashboard) {
    return d.topics.slice(0, 5);
  }

  protected trendSummary(d: Dashboard): string {
    return 'Scores of your recent interviews: ' + d.trend.map((p) => `${p.score} out of 10`).join(', ');
  }

  protected remove(s: SessionSummary): void {
    const ok = confirm(`Delete this ${s.role} interview and all of its answers? This cannot be undone.`);
    if (!ok) return;

    this.deleteError.set('');
    this.deletingId.set(s.id);

    this.api.deleteInterview(s.id).subscribe({
      next: () => {
        this.sessions.update((list) => list.filter((x) => x.id !== s.id));
        this.deletingId.set(null);
        // Totals, trend and topics change when a session disappears, so ask the API for fresh numbers.
        this.api.dashboard().subscribe({ next: (d) => this.data.set(d) });
      },
      error: (err) => {
        this.deleteError.set(errorMessage(err));
        this.deletingId.set(null);
      },
    });
  }
}
