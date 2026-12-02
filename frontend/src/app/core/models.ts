export interface AuthResponse {
  token: string;
  name: string;
  email: string;
}

export interface Profile {
  name: string;
  email: string;
  createdAt: string;
}

export interface UpdateProfileBody {
  name: string;
  currentPassword?: string;
  newPassword?: string;
}

export interface Question {
  id: number;
  order: number;
  text: string;
  topic: string | null;
  isFollowUp: boolean;
  answered: boolean;
  answer: string | null;
  score: number | null;
  feedback: string | null;
  idealAnswer: string | null;
}

export interface SessionSummary {
  id: number;
  role: string;
  level: string;
  source: 'Role' | 'Resume';
  startedAt: string;
  completedAt: string | null;
  averageScore: number | null;
  totalQuestions: number;
  answeredQuestions: number;
}

export interface SessionDetail extends SessionSummary {
  timeLimitSeconds: number;
  followUpsEnabled: boolean;
  questions: Question[];
}

export interface StartInterviewBody {
  role: string;
  level: string;
  questionCount: number;
  timeLimitSeconds: number;
  followUps: boolean;
}

export interface AnswerResult {
  score: number;
  feedback: string;
  idealAnswer: string;
  sessionCompleted: boolean;
  sessionAverageScore: number | null;
  followUp: Question | null;
}

export interface TrendPoint {
  sessionId: number;
  date: string;
  role: string;
  score: number;
}

export interface RoleStat {
  role: string;
  sessions: number;
  averageScore: number;
}

export interface TopicStat {
  topic: string;
  answered: number;
  averageScore: number;
}

export interface Dashboard {
  totalSessions: number;
  completedSessions: number;
  overallAverage: number | null;
  bestScore: number | null;
  trend: TrendPoint[];
  byRole: RoleStat[];
  /** Weakest topic first. */
  topics: TopicStat[];
}

export type AiMode = 'gemini' | 'demo';
