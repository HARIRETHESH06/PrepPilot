import { DecimalPipe } from '@angular/common';
import { Component, OnDestroy, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { errorMessage, formatClock, scoreLabel, scoreTone } from '../../core/helpers';
import { AnswerResult, Question, SessionDetail } from '../../core/models';
import { SpeechService } from '../../core/speech.service';

/** Same wording the API stores when the countdown ends with nothing typed. */
const NO_ANSWER_TEXT = '(No answer: time ran out)';
const MAX_ANSWER_LENGTH = 4000;

@Component({
  selector: 'app-interview-page',
  imports: [ReactiveFormsModule, RouterLink, DecimalPipe],
  template: `
    @if (loading()) {
      <p class="muted">Loading your interview…</p>
    } @else if (loadError()) {
      <div class="alert" role="alert">{{ loadError() }}</div>
      <a routerLink="/" class="btn">Back to start</a>
    } @else if (session(); as s) {
      @if (!finished()) {
        @let q = s.questions[activeIndex()];

        <header class="page-head">
          <p class="eyebrow">{{ s.source === 'Resume' ? 'From your resume' : s.role }} · {{ s.level }}</p>
          <h1>Question {{ activeIndex() + 1 }} of {{ s.questions.length }}</h1>
        </header>

        <div
          class="progress"
          role="progressbar"
          aria-label="Interview progress"
          aria-valuemin="0"
          [attr.aria-valuemax]="s.questions.length"
          [attr.aria-valuenow]="s.answeredQuestions"
        >
          <div class="progress-bar" [style.width.%]="progressPct()"></div>
        </div>

        <article class="card question">
          <div class="q-meta">
            @if (q.isFollowUp) {
              <span class="tag tag-accent">Follow-up</span>
            }
            @if (q.topic) {
              <span class="tag">{{ q.topic }}</span>
            }

            @if (timeLeft() !== null && !result()) {
              <span class="timer" role="timer" [attr.data-state]="timerState()">
                <svg viewBox="0 0 24 24" width="16" height="16" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                  <circle cx="12" cy="13" r="8" />
                  <path d="M12 9v4l2 2M9 2h6" />
                </svg>
                {{ clock(timeLeft()!) }}
              </span>
            }
          </div>

          @if (timeLeft() !== null && !result()) {
            <div class="timer-track" aria-hidden="true">
              <div class="timer-fill" [attr.data-state]="timerState()" [style.width.%]="timerPct()"></div>
            </div>
            <span class="sr-only" aria-live="polite">{{ timerAnnouncement() }}</span>
          }

          <h2>{{ q.text }}</h2>

          @if (result(); as r) {
            <div class="result" [attr.data-tone]="tone(r.score)">
              <div class="score-row">
                <div class="score-big">{{ r.score }}<small>/10</small></div>
                <p class="verdict">{{ label(r.score) }}</p>
              </div>

              <h3>Your answer</h3>
              <p class="quote">{{ q.answer }}</p>

              <h3>Feedback</h3>
              <p>{{ r.feedback }}</p>

              <h3>What a strong answer looks like</h3>
              <p>{{ r.idealAnswer }}</p>

              @if (r.followUp) {
                <div class="followup-note" role="status">
                  <strong>Your interviewer has a follow-up.</strong>
                  The next question digs into your answer.
                </div>
              }

              <button type="button" class="btn btn-primary" (click)="next()">
                {{ r.followUp ? 'Answer the follow-up' : isLast() ? 'See my results' : 'Next question' }}
              </button>
            </div>
          } @else {
            <form (submit)="submit($event)">
              <label for="answer" class="sr-only">Your answer</label>
              <textarea
                id="answer"
                rows="9"
                [attr.maxlength]="maxLength"
                [formControl]="answer"
                placeholder="Type your answer as you would say it in the interview, or use the microphone…"
              ></textarea>

              @if (error()) {
                <div class="alert" role="alert">
                  {{ error() }}
                  @if (retryTimedOut()) {
                    <button type="button" class="btn btn-small" (click)="retry()">Try again</button>
                  }
                </div>
              }
              @if (speech.error()) {
                <div class="alert" role="alert">{{ speech.error() }}</div>
              }

              <div class="row">
                <div class="row-left">
                  @if (speech.supported) {
                    <button
                      type="button"
                      class="btn mic"
                      [class.live]="speech.listening()"
                      [attr.aria-pressed]="speech.listening()"
                      [disabled]="submitting()"
                      (click)="toggleMic()"
                    >
                      <svg viewBox="0 0 24 24" width="18" height="18" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <rect x="9" y="2" width="6" height="12" rx="3" />
                        <path d="M5 11a7 7 0 0 0 14 0M12 18v4" />
                      </svg>
                      {{ speech.listening() ? 'Listening… tap to stop' : 'Speak your answer' }}
                    </button>
                  }
                  <span class="muted">{{ answer.value.length }} / {{ maxLength }}</span>
                </div>
                <button type="submit" class="btn btn-primary" [disabled]="submitting() || answer.invalid">
                  {{ submitting() ? 'Evaluating your answer…' : 'Submit answer' }}
                </button>
              </div>
            </form>
          }
        </article>
      } @else {
        <header class="page-head">
          <p class="eyebrow">{{ s.source === 'Resume' ? 'From your resume' : s.role }} · {{ s.level }}</p>
          <h1>Interview complete</h1>
        </header>

        <article class="card summary" [attr.data-tone]="tone(s.averageScore)">
          <div class="score-row">
            <div class="score-big">{{ s.averageScore ?? 0 | number: '1.0-1' }}<small>/10</small></div>
            <p class="verdict">{{ label(s.averageScore) }} overall</p>
          </div>
          <div class="actions">
            <a routerLink="/" class="btn btn-primary">Practice again</a>
            <a routerLink="/dashboard" class="btn">View dashboard</a>
          </div>
        </article>

        <h2 class="section-title">Review your answers</h2>
        @for (item of s.questions; track item.id) {
          <details class="card review">
            <summary>
              <span class="q-text">
                {{ item.order }}. {{ item.text }}
                @if (item.isFollowUp) {
                  <span class="tag tag-accent">Follow-up</span>
                }
              </span>
              <span class="chip" [attr.data-tone]="tone(item.score)">{{ item.score ?? '–' }}/10</span>
            </summary>
            @if (item.topic) {
              <p class="muted">Topic: {{ item.topic }}</p>
            }
            <h3>Your answer</h3>
            <p class="quote">{{ item.answer }}</p>
            <h3>Feedback</h3>
            <p>{{ item.feedback }}</p>
            <h3>What a strong answer looks like</h3>
            <p>{{ item.idealAnswer }}</p>
          </details>
        }
      }
    }
  `,
})
export class InterviewPage implements OnInit, OnDestroy {
  private readonly api = inject(ApiService);
  protected readonly speech = inject(SpeechService);

  /** Route param ":id" arrives as an input (withComponentInputBinding). Route params are strings. */
  readonly id = input.required<string>();

  protected readonly maxLength = MAX_ANSWER_LENGTH;

  protected readonly session = signal<SessionDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal('');

  /** Index of the question on screen. Equal to the question count once everything is answered. */
  protected readonly activeIndex = signal(0);
  /** Feedback for the question that was just submitted (shown before moving on). */
  protected readonly result = signal<AnswerResult | null>(null);
  protected readonly submitting = signal(false);
  protected readonly error = signal('');
  /** True when a "time ran out" submit failed, so we can offer a Try again button. */
  protected readonly retryTimedOut = signal(false);

  /** Seconds left on the countdown, or null when this interview has no timer. */
  protected readonly timeLeft = signal<number | null>(null);
  private timerId: ReturnType<typeof setInterval> | null = null;
  private deadline = 0;

  protected readonly answer = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.pattern(/\S/)],
  });

  private voiceBase = '';

  protected readonly finished = computed(() => {
    const s = this.session();
    return !!s && this.activeIndex() >= s.questions.length;
  });
  protected readonly isLast = computed(() => {
    const s = this.session();
    return !!s && this.activeIndex() === s.questions.length - 1;
  });
  protected readonly progressPct = computed(() => {
    const s = this.session();
    return s && s.questions.length > 0 ? (s.answeredQuestions / s.questions.length) * 100 : 0;
  });

  protected readonly timerPct = computed(() => {
    const limit = this.session()?.timeLimitSeconds ?? 0;
    const left = this.timeLeft();
    return limit > 0 && left !== null ? (left / limit) * 100 : 0;
  });
  protected readonly timerState = computed(() => {
    const left = this.timeLeft();
    if (left === null) return 'idle';
    if (left <= 10) return 'danger';
    if (left <= 30) return 'warn';
    return 'ok';
  });
  /** Screen readers hear only a few key moments, not every second. */
  protected readonly timerAnnouncement = computed(() => {
    switch (this.timeLeft()) {
      case 30:
        return '30 seconds left';
      case 10:
        return '10 seconds left';
      case 0:
        return 'Time is up. Submitting your answer.';
      default:
        return '';
    }
  });

  protected readonly tone = scoreTone;
  protected readonly label = scoreLabel;
  protected readonly clock = formatClock;

  ngOnInit(): void {
    this.api.getInterview(Number(this.id())).subscribe({
      next: (s) => {
        this.session.set(s);
        // Resume at the first unanswered question (or the summary if everything is answered).
        const firstOpen = s.questions.findIndex((q) => !q.answered);
        this.activeIndex.set(firstOpen === -1 ? s.questions.length : firstOpen);
        this.loading.set(false);
        this.startTimer();
      },
      error: (err) => {
        this.loadError.set(errorMessage(err));
        this.loading.set(false);
      },
    });
  }

  ngOnDestroy(): void {
    this.stopTimer();
    this.speech.stop();
  }

  // ------------------------------------------------------------------ timer

  private startTimer(): void {
    this.stopTimer();
    const limit = this.session()?.timeLimitSeconds ?? 0;
    if (limit <= 0 || this.finished() || this.result()) {
      this.timeLeft.set(null);
      return;
    }

    // We compare against a deadline instead of counting ticks, so the countdown stays correct
    // even when the browser slows timers down in a background tab.
    this.deadline = Date.now() + limit * 1000;
    this.timeLeft.set(limit);

    this.timerId = setInterval(() => {
      const left = Math.max(0, Math.ceil((this.deadline - Date.now()) / 1000));
      this.timeLeft.set(left);
      if (left === 0) {
        this.stopTimer();
        this.onTimeUp();
      }
    }, 250);
  }

  private stopTimer(): void {
    if (this.timerId !== null) {
      clearInterval(this.timerId);
      this.timerId = null;
    }
  }

  /** Countdown reached zero: send whatever has been typed, or record "no answer". */
  private onTimeUp(): void {
    if (this.submitting() || this.result()) return;
    const text = this.answer.value.trim();
    this.send(text, text.length === 0);
  }

  // ------------------------------------------------------------------ voice

  protected toggleMic(): void {
    if (this.speech.listening()) {
      this.speech.stop();
      return;
    }

    // Keep what was already typed and add the spoken words after it.
    const typed = this.answer.value.trimEnd();
    this.voiceBase = typed ? typed + ' ' : '';
    this.speech.start((transcript) => {
      this.answer.setValue((this.voiceBase + transcript).slice(0, MAX_ANSWER_LENGTH));
      this.answer.markAsDirty();
    });
  }

  // ------------------------------------------------------------------ answering

  protected submit(event: Event): void {
    event.preventDefault();
    const text = this.answer.value.trim();
    if (this.answer.invalid || !text) return;
    this.send(text, false);
  }

  protected retry(): void {
    this.send('', true);
  }

  private currentQuestion(): Question | null {
    return this.session()?.questions[this.activeIndex()] ?? null;
  }

  private send(text: string, timedOut: boolean): void {
    const session = this.session();
    const question = this.currentQuestion();
    if (!session || !question || this.submitting() || this.result()) return;

    this.stopTimer();
    this.speech.stop();
    this.error.set('');
    this.retryTimedOut.set(false);
    this.submitting.set(true);

    this.api.submitAnswer(session.id, question.id, text, timedOut).subscribe({
      next: (r) => {
        const shownAnswer = timedOut && !text ? NO_ANSWER_TEXT : text;
        this.applyResult(question.id, shownAnswer, r);
        this.result.set(r);
        this.submitting.set(false);
        this.timeLeft.set(null);
      },
      error: (err) => {
        this.error.set(errorMessage(err));
        this.retryTimedOut.set(timedOut && !text);
        this.submitting.set(false);
      },
    });
  }

  /** Update the local copy so the review screen is instantly correct without another request. */
  private applyResult(questionId: number, answerText: string, r: AnswerResult): void {
    this.session.update((s) => {
      if (!s) return s;

      let questions = s.questions.map((q) =>
        q.id === questionId
          ? { ...q, answered: true, answer: answerText, score: r.score, feedback: r.feedback, idealAnswer: r.idealAnswer }
          : q,
      );

      if (r.followUp) {
        // Mirror what the server did: the follow-up goes right after this question, later ones shift down.
        const parentOrder = questions.find((q) => q.id === questionId)!.order;
        questions = questions.map((q) => (q.order > parentOrder ? { ...q, order: q.order + 1 } : q));
        questions.push(r.followUp);
        questions.sort((a, b) => a.order - b.order);
      }

      return {
        ...s,
        questions,
        totalQuestions: questions.length,
        answeredQuestions: questions.filter((q) => q.answered).length,
        averageScore: r.sessionAverageScore ?? s.averageScore,
        completedAt: r.sessionCompleted ? new Date().toISOString() : s.completedAt,
      };
    });
  }

  protected next(): void {
    this.result.set(null);
    this.error.set('');
    this.answer.reset('');
    this.activeIndex.update((i) => i + 1);
    this.startTimer();
  }
}
