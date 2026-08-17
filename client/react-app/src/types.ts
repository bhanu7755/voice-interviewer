export interface SkillScore {
  skillName: string;
  score: number;
  rationale: string;
}

// HireRecommendation serializes from the server as a numeric ordinal (System.Text.Json default,
// order confirmed from HireRecommendation.cs: StrongNoHire, NoHire, Hire, StrongHire).
export type HireRecommendation = 0 | 1 | 2 | 3;

export const hireRecommendationLabels: Record<HireRecommendation, string> = {
  0: "Strong No Hire",
  1: "No Hire",
  2: "Hire",
  3: "Strong Hire",
};

export interface TranscriptEvent {
  text: string;
  isFinal: boolean;
  silenceMs: number;
}

// sentenceAudio arrives as a base64 string (System.Text.Json default for byte[]) — one full
// synthesized sentence's WAV bytes, not a raw network chunk. Exactly one of the three fields is
// ever non-null on a given chunk.
export interface InterviewStreamChunk {
  textToken: string | null;
  sentenceAudio: string | null;
  transcript: TranscriptEvent | null;
}

export interface AnswerCoaching {
  questionIndex: number;
  suggestedAnswer: string;
}

export interface TranscriptTurn {
  question: string;
  answer: string;
}

export interface PrepTopic {
  title: string;
  description: string;
}

export interface PracticeQuestion {
  question: string;
  suggestedAnswer: string;
}

export interface Debrief {
  skillScores: SkillScore[];
  overallScore: number;
  recommendation: HireRecommendation;
  overallSummary: string;
  answerCoaching: AnswerCoaching[];
  questionsAsked: number;
  questionsPlanned: number;
  scoredAt: string;
}

// SessionState serializes as a numeric ordinal (System.Text.Json default), order confirmed from
// SessionState.cs: NotStarted, InProgress, Completing, Scored, Abandoned.
export type SessionState = 0 | 1 | 2 | 3 | 4;

export const sessionStateLabels: Record<SessionState, string> = {
  0: "Not started",
  1: "In progress",
  2: "Completing",
  3: "Completed",
  4: "Abandoned",
};

export interface InterviewSummary {
  id: string;
  jobDescription: string;
  candidateName: string | null;
  roleTitle: string | null;
  seniorityLevel: string | null;
  state: SessionState;
  createdAt: string;
  completedAt: string | null;
  overallScore: number | null;
  recommendation: HireRecommendation | null;
}

export interface InterviewDetailsTurn {
  index: number;
  question: string;
  answer: string;
  answeredAt: string;
}

export interface InterviewDetails {
  id: string;
  jobDescription: string;
  candidateName: string | null;
  roleTitle: string | null;
  seniorityLevel: string | null;
  state: SessionState;
  turns: InterviewDetailsTurn[];
  debrief: Debrief | null;
}
