import { HubConnection, HubConnectionBuilder, Subject } from "@microsoft/signalr";
import type {
  Debrief,
  InterviewDetails,
  InterviewStreamChunk,
  InterviewSummary,
  PracticeQuestion,
  PrepTopic,
  TranscriptEvent,
} from "./types";

const hubUrl = import.meta.env.VITE_HUB_URL ?? "http://localhost:5287/hubs/interview";

let connection: HubConnection | null = null;

async function getConnection(): Promise<HubConnection> {
  if (connection && connection.state === "Connected") {
    return connection;
  }

  // No auth/cookies in this phase; withCredentials defaults to true in the SignalR client,
  // which forces the browser to require Access-Control-Allow-Credentials on every CORS
  // preflight. Disabling it keeps the server's plain WithOrigins(...) CORS policy sufficient.
  connection = new HubConnectionBuilder().withUrl(hubUrl, { withCredentials: false }).build();
  await connection.start();
  return connection;
}

function base64ToBytes(base64: string): Uint8Array {
  const binary = atob(base64);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) {
    bytes[i] = binary.charCodeAt(i);
  }
  return bytes;
}

function bytesToBase64(bytes: Uint8Array): string {
  let binary = "";
  for (let i = 0; i < bytes.length; i++) {
    binary += String.fromCharCode(bytes[i]);
  }
  return btoa(binary);
}

export async function startInterview(
  sessionId: string,
  jobDescription: string,
  candidateName: string | undefined,
  targetQuestionCount: number | undefined,
  onToken: (token: string) => void,
  onAudio: (bytes: Uint8Array) => void,
  roleTitle?: string,
  seniorityLevel?: string,
  interviewerPersona?: string,
): Promise<void> {
  const hub = await getConnection();
  const stream = hub.stream<InterviewStreamChunk>(
    "StartInterview",
    sessionId,
    jobDescription,
    candidateName,
    targetQuestionCount,
    roleTitle,
    seniorityLevel,
    interviewerPersona,
  );

  return new Promise((resolve, reject) => {
    stream.subscribe({
      next: (chunk) => {
        if (chunk.textToken !== null) onToken(chunk.textToken);
        if (chunk.sentenceAudio !== null) onAudio(base64ToBytes(chunk.sentenceAudio));
      },
      error: reject,
      complete: resolve,
    });
  });
}

export async function submitTurn(
  sessionId: string,
  answer: string,
  onToken: (token: string) => void,
  onAudio: (bytes: Uint8Array) => void,
): Promise<number> {
  const hub = await getConnection();
  const stream = hub.stream<InterviewStreamChunk>("SubmitTurn", sessionId, answer);

  let tokenCount = 0;
  return new Promise((resolve, reject) => {
    stream.subscribe({
      next: (chunk) => {
        if (chunk.textToken !== null) {
          tokenCount += 1;
          onToken(chunk.textToken);
        }
        if (chunk.sentenceAudio !== null) onAudio(base64ToBytes(chunk.sentenceAudio));
      },
      error: reject,
      complete: () => resolve(tokenCount),
    });
  });
}

export async function completeInterview(sessionId: string): Promise<Debrief> {
  const hub = await getConnection();
  return hub.invoke<Debrief>("CompleteInterview", sessionId);
}

export async function getPrepTopics(jobDescription: string): Promise<PrepTopic[]> {
  const hub = await getConnection();
  return hub.invoke<PrepTopic[]>("GetPrepTopics", jobDescription);
}

export async function getPracticeQuestions(
  jobDescription: string,
  roleTitle: string | undefined,
  seniorityLevel: string | undefined,
  topic: string | undefined,
  alreadyAskedQuestions: string[],
): Promise<PracticeQuestion[]> {
  const hub = await getConnection();
  return hub.invoke<PracticeQuestion[]>(
    "GetPracticeQuestions",
    jobDescription,
    roleTitle,
    seniorityLevel,
    topic,
    alreadyAskedQuestions,
  );
}

export async function getInterviewHistory(): Promise<InterviewSummary[]> {
  const hub = await getConnection();
  return hub.invoke<InterviewSummary[]>("GetInterviewHistory");
}

export async function getInterviewDetails(sessionId: string): Promise<InterviewDetails> {
  const hub = await getConnection();
  return hub.invoke<InterviewDetails>("GetInterviewDetails", sessionId);
}

interface AudioFrameMessage {
  pcm: string;
  sequenceNumber: number;
  timestamp: string;
}

export interface SpokenTurnHandle {
  pushFrame: (pcm: Uint8Array) => void;
  complete: () => void;
  done: Promise<number>;
}

// Bidirectional: the same hub.stream() call both uploads mic audio frames (via the Subject,
// mapped server-side to a ChannelReader<AudioFrame>) and subscribes to the server's returned
// stream of interim/final transcripts, next-question text, and next-question audio.
export async function submitSpokenTurn(
  sessionId: string,
  onToken: (token: string) => void,
  onAudio: (bytes: Uint8Array) => void,
  onTranscript: (transcript: TranscriptEvent) => void,
): Promise<SpokenTurnHandle> {
  const hub = await getConnection();
  const audioSubject = new Subject<AudioFrameMessage>();
  let sequenceNumber = 0;
  let tokenCount = 0;

  const stream = hub.stream<InterviewStreamChunk>("SubmitSpokenTurn", sessionId, audioSubject);

  const done = new Promise<number>((resolve, reject) => {
    stream.subscribe({
      next: (chunk) => {
        if (chunk.textToken !== null) {
          tokenCount += 1;
          onToken(chunk.textToken);
        }
        if (chunk.sentenceAudio !== null) onAudio(base64ToBytes(chunk.sentenceAudio));
        if (chunk.transcript !== null) onTranscript(chunk.transcript);
      },
      error: reject,
      complete: () => resolve(tokenCount),
    });
  });

  return {
    pushFrame: (pcm: Uint8Array) => {
      audioSubject.next({
        pcm: bytesToBase64(pcm),
        sequenceNumber: sequenceNumber++,
        timestamp: "00:00:00",
      });
    },
    complete: () => audioSubject.complete(),
    done,
  };
}
