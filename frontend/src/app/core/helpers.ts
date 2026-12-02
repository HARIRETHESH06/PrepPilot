import { HttpErrorResponse } from '@angular/common/http';

export type Tone = 'good' | 'ok' | 'low' | 'none';

/** Maps a 0-10 score to a tone used for colour AND a text label (never colour alone). */
export function scoreTone(score: number | null | undefined): Tone {
  if (score === null || score === undefined) return 'none';
  if (score >= 7) return 'good';
  if (score >= 4) return 'ok';
  return 'low';
}

export function scoreLabel(score: number | null | undefined): string {
  switch (scoreTone(score)) {
    case 'good':
      return 'Strong answer';
    case 'ok':
      return 'Decent, can be sharper';
    case 'low':
      return 'Needs more work';
    default:
      return 'Not answered';
  }
}

/** Per-question time limits offered in the dropdowns, in seconds (0 = no timer). */
export const TIMER_OPTIONS = [0, 60, 120, 180, 300];

/** 125 -> "2:05". Used by the question countdown. */
export function formatClock(totalSeconds: number): string {
  const s = Math.max(0, Math.floor(totalSeconds));
  return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;
}

/** Label for a timer setting in the dropdowns (0 means no timer). */
export function timerLabel(seconds: number): string {
  if (seconds === 0) return 'No timer';
  return seconds % 60 === 0 ? `${seconds / 60} min per question` : `${seconds} sec per question`;
}

/** Turns whatever the API (or the network) throws into one friendly sentence. */
export function errorMessage(err: unknown): string {
  if (err instanceof HttpErrorResponse) {
    if (err.status === 0) {
      return 'Cannot reach the server. Make sure the API is running on http://localhost:5080.';
    }
    const body = err.error;
    // ASP.NET validation errors: { errors: { Field: ["message", ...] } }
    if (body?.errors && typeof body.errors === 'object') {
      return Object.values(body.errors as Record<string, string[]>).flat().join(' ');
    }
    if (body?.title) return body.title as string;
  }
  return 'Something went wrong. Please try again.';
}
