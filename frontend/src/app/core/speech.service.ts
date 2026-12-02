import { Injectable, NgZone, inject, signal } from '@angular/core';

/** The small part of the browser's Web Speech API that we use (TypeScript has no built-in types for it). */
interface SpeechRecognitionLike {
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  onresult: ((event: SpeechResultEvent) => void) | null;
  onerror: ((event: { error: string }) => void) | null;
  onend: (() => void) | null;
  start(): void;
  stop(): void;
}

interface SpeechResultEvent {
  resultIndex: number;
  results: ArrayLike<ArrayLike<{ transcript: string }> & { isFinal: boolean }>;
}

type SpeechRecognitionCtor = new () => SpeechRecognitionLike;

/**
 * Voice answers using the browser's built-in speech recognition (no server, no API key).
 * Works in Chrome, Edge and Safari. Firefox does not support it, so `supported` is false there.
 * Note: Chrome sends the audio to Google's speech service to transcribe it.
 */
@Injectable({ providedIn: 'root' })
export class SpeechService {
  private readonly zone = inject(NgZone);
  private recognition: SpeechRecognitionLike | null = null;

  readonly supported = !!SpeechService.ctor();
  readonly listening = signal(false);
  readonly error = signal('');

  private static ctor(): SpeechRecognitionCtor | null {
    const w = window as unknown as Record<string, SpeechRecognitionCtor | undefined>;
    return w['SpeechRecognition'] ?? w['webkitSpeechRecognition'] ?? null;
  }

  /**
   * Start listening. `onText` receives the full transcript so far (finished + in-progress words),
   * so the caller can simply put "text typed before + transcript" into the answer box.
   */
  start(onText: (transcript: string) => void): void {
    const Ctor = SpeechService.ctor();
    if (!Ctor || this.listening()) return;

    this.error.set('');
    const rec = new Ctor();
    rec.lang = navigator.language || 'en-US';
    rec.continuous = true;
    rec.interimResults = true;

    let finalText = '';

    rec.onresult = (event) => {
      let interim = '';
      for (let i = event.resultIndex; i < event.results.length; i++) {
        const result = event.results[i];
        const piece = result[0].transcript;
        if (result.isFinal) finalText += piece;
        else interim += piece;
      }
      this.zone.run(() => onText((finalText + interim).trim()));
    };

    rec.onerror = (event) => {
      this.zone.run(() => {
        if (event.error === 'not-allowed' || event.error === 'service-not-allowed') {
          this.error.set('Microphone access was blocked. Allow the microphone in your browser, or type your answer.');
        } else if (event.error === 'no-speech') {
          this.error.set("We didn't hear anything. Check your microphone and try again.");
        } else if (event.error !== 'aborted') {
          this.error.set('Voice input stopped working. You can keep typing your answer.');
        }
      });
    };

    rec.onend = () => {
      this.zone.run(() => this.listening.set(false));
      this.recognition = null;
    };

    this.recognition = rec;
    try {
      rec.start();
      this.listening.set(true);
    } catch {
      this.recognition = null;
      this.error.set('Voice input could not start. You can keep typing your answer.');
    }
  }

  stop(): void {
    this.recognition?.stop();
    this.listening.set(false);
  }
}
