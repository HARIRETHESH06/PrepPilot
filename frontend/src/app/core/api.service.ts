import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { API_URL } from './config';
import {
  AiMode,
  AnswerResult,
  AuthResponse,
  Dashboard,
  Profile,
  SessionDetail,
  SessionSummary,
  StartInterviewBody,
  UpdateProfileBody,
} from './models';

/** One place for every call to the .NET API, so components never build URLs themselves. */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  systemInfo() {
    return this.http.get<{ aiMode: AiMode }>(`${API_URL}/system/info`);
  }

  startInterview(body: StartInterviewBody) {
    return this.http.post<SessionDetail>(`${API_URL}/interviews`, body);
  }

  /** Resume upload is a multipart form (a file plus a few fields), not JSON. */
  startResumeInterview(file: File, options: Omit<StartInterviewBody, 'role'>) {
    const form = new FormData();
    form.append('file', file, file.name);
    form.append('level', options.level);
    form.append('questionCount', String(options.questionCount));
    form.append('timeLimitSeconds', String(options.timeLimitSeconds));
    form.append('followUps', String(options.followUps));
    return this.http.post<SessionDetail>(`${API_URL}/resume/interview`, form);
  }

  listInterviews() {
    return this.http.get<SessionSummary[]>(`${API_URL}/interviews`);
  }

  getInterview(id: number) {
    return this.http.get<SessionDetail>(`${API_URL}/interviews/${id}`);
  }

  deleteInterview(id: number) {
    return this.http.delete<void>(`${API_URL}/interviews/${id}`);
  }

  submitAnswer(sessionId: number, questionId: number, answer: string, timedOut = false) {
    return this.http.post<AnswerResult>(
      `${API_URL}/interviews/${sessionId}/questions/${questionId}/answer`,
      { answer, timedOut },
    );
  }

  dashboard() {
    return this.http.get<Dashboard>(`${API_URL}/dashboard`);
  }

  getProfile() {
    return this.http.get<Profile>(`${API_URL}/profile`);
  }

  updateProfile(body: UpdateProfileBody) {
    return this.http.put<AuthResponse>(`${API_URL}/profile`, body);
  }
}
