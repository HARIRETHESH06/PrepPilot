import { HttpErrorResponse } from '@angular/common/http';
import { describe, expect, it } from 'vitest';
import { isTokenExpired } from './auth.service';
import { validateResumeFile } from '../pages/resume/resume-page';
import { TIMER_OPTIONS, errorMessage, formatClock, scoreLabel, scoreTone, timerLabel } from './helpers';

/** Builds a fake (unsigned) JWT whose payload has the given expiry in seconds. */
function fakeJwt(expSeconds: number): string {
  const encode = (o: object) => btoa(JSON.stringify(o)).replace(/=/g, '');
  return `${encode({ alg: 'HS256' })}.${encode({ exp: expSeconds })}.sig`;
}

describe('scoreTone / scoreLabel', () => {
  it('maps scores to tones at the boundaries', () => {
    expect(scoreTone(10)).toBe('good');
    expect(scoreTone(7)).toBe('good');
    expect(scoreTone(6.9)).toBe('ok');
    expect(scoreTone(4)).toBe('ok');
    expect(scoreTone(3.9)).toBe('low');
    expect(scoreTone(0)).toBe('low');
  });

  it('treats missing scores as "none"', () => {
    expect(scoreTone(null)).toBe('none');
    expect(scoreTone(undefined)).toBe('none');
    expect(scoreLabel(null)).toBe('Not answered');
  });
});

describe('isTokenExpired', () => {
  const now = Date.UTC(2026, 0, 1);

  it('is false for a token that expires in the future', () => {
    expect(isTokenExpired(fakeJwt(now / 1000 + 3600), now)).toBe(false);
  });

  it('is true for a token that already expired', () => {
    expect(isTokenExpired(fakeJwt(now / 1000 - 1), now)).toBe(true);
  });

  it('is true for garbage', () => {
    expect(isTokenExpired('not-a-jwt', now)).toBe(true);
  });
});

describe('errorMessage', () => {
  it('explains an unreachable server', () => {
    const err = new HttpErrorResponse({ status: 0 });
    expect(errorMessage(err)).toContain('Cannot reach the server');
  });

  it('uses the ProblemDetails title', () => {
    const err = new HttpErrorResponse({ status: 409, error: { title: 'An account with this email already exists.' } });
    expect(errorMessage(err)).toBe('An account with this email already exists.');
  });

  it('joins ASP.NET validation errors', () => {
    const err = new HttpErrorResponse({
      status: 400,
      error: { errors: { Password: ['Too short.'], Email: ['Invalid email.'] } },
    });
    expect(errorMessage(err)).toBe('Too short. Invalid email.');
  });

  it('falls back to a generic message', () => {
    expect(errorMessage(new Error('boom'))).toContain('Something went wrong');
  });
});

describe('formatClock', () => {
  it('formats seconds as m:ss', () => {
    expect(formatClock(125)).toBe('2:05');
    expect(formatClock(60)).toBe('1:00');
    expect(formatClock(9)).toBe('0:09');
    expect(formatClock(0)).toBe('0:00');
  });

  it('never shows negative time', () => {
    expect(formatClock(-5)).toBe('0:00');
  });
});

describe('timerLabel', () => {
  it('describes each timer option', () => {
    expect(timerLabel(0)).toBe('No timer');
    expect(timerLabel(60)).toBe('1 min per question');
    expect(timerLabel(180)).toBe('3 min per question');
    expect(timerLabel(45)).toBe('45 sec per question');
  });

  it('offers "no timer" first', () => {
    expect(TIMER_OPTIONS[0]).toBe(0);
  });
});

describe('validateResumeFile', () => {
  it('accepts pdf, docx and txt (any letter case)', () => {
    expect(validateResumeFile({ name: 'cv.pdf', size: 1000 })).toBe('');
    expect(validateResumeFile({ name: 'My CV.DOCX', size: 1000 })).toBe('');
    expect(validateResumeFile({ name: 'cv.txt', size: 1000 })).toBe('');
  });

  it('rejects other types', () => {
    expect(validateResumeFile({ name: 'cv.exe', size: 1000 })).toContain('PDF, DOCX or TXT');
    expect(validateResumeFile({ name: 'noextension', size: 1000 })).toContain('PDF, DOCX or TXT');
  });

  it('rejects empty and oversized files', () => {
    expect(validateResumeFile({ name: 'cv.pdf', size: 0 })).toContain('empty');
    expect(validateResumeFile({ name: 'cv.pdf', size: 5 * 1024 * 1024 + 1 })).toContain('5 MB');
    expect(validateResumeFile({ name: 'cv.pdf', size: 5 * 1024 * 1024 })).toBe('');
  });
});
