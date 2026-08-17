import type { TranscriptTurn } from "./types";
import { Spinner } from "./Spinner";

export interface InterviewCallScreenProps {
  phase: "inProgress" | "readyToFinish";
  candidateName: string;
  roleTitle: string;
  seniorityLevel: string;
  interviewerPersona: string;
  questionsPlanned: number;
  transcript: TranscriptTurn[];
  currentQuestion: string;
  isStreaming: boolean;
  isSpeaking: boolean;
  isRecording: boolean;
  liveTranscript: string;
  answer: string;
  onAnswerChange: (value: string) => void;
  onSubmitAnswer: () => void;
  onRecordAnswer: () => void;
  onSkip: () => void;
  onFinish: () => void;
  isCompleting: boolean;
  elapsedSeconds: number;
  isPaused: boolean;
  onTogglePause: () => void;
  isMuted: boolean;
  onToggleMute: () => void;
  showCaptions: boolean;
  onToggleCaptions: () => void;
  showTranscriptPanel: boolean;
  onToggleTranscriptPanel: () => void;
  showStats: boolean;
  onToggleStats: () => void;
  showTypedAnswer: boolean;
  onToggleTypedAnswer: () => void;
  voiceAnswerCount: number;
  typedAnswerCount: number;
}

function formatElapsed(totalSeconds: number): string {
  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;
  return `${minutes}:${seconds.toString().padStart(2, "0")}`;
}

function MicOffIcon() {
  return (
    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" strokeWidth="2">
      <path d="M3 3l18 18M9 9v3a3 3 0 0 0 4.6 2.55M15 9.34V5a3 3 0 0 0-5.94-.6" strokeLinecap="round" />
      <path d="M19 11a7 7 0 0 1-7 7c-.6 0-1.18-.08-1.73-.23M5 11a7 7 0 0 0 1.5 4.33" strokeLinecap="round" />
      <path d="M12 18v3" strokeLinecap="round" />
    </svg>
  );
}

function CaptionsIcon() {
  return (
    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" strokeWidth="2">
      <rect x="3" y="5" width="18" height="14" rx="2" />
      <path d="M7 13h3M7 16h6M14 13h3" strokeLinecap="round" />
    </svg>
  );
}

function ListIcon() {
  return (
    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" strokeWidth="2">
      <path d="M8 6h13M8 12h13M8 18h13" strokeLinecap="round" />
      <circle cx="3.5" cy="6" r="1.2" fill="currentColor" stroke="none" />
      <circle cx="3.5" cy="12" r="1.2" fill="currentColor" stroke="none" />
      <circle cx="3.5" cy="18" r="1.2" fill="currentColor" stroke="none" />
    </svg>
  );
}

function PauseIcon() {
  return (
    <svg viewBox="0 0 24 24" width="18" height="18" fill="currentColor">
      <rect x="6" y="5" width="4" height="14" rx="1" />
      <rect x="14" y="5" width="4" height="14" rx="1" />
    </svg>
  );
}

function PlayIcon() {
  return (
    <svg viewBox="0 0 24 24" width="18" height="18" fill="currentColor">
      <path d="M8 5l11 7-11 7V5z" />
    </svg>
  );
}

function SkipIcon() {
  return (
    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" strokeWidth="2">
      <path d="M6 5l9 7-9 7V5z" fill="currentColor" stroke="none" />
      <path d="M17 5v14" strokeLinecap="round" />
    </svg>
  );
}

function PhoneOffIcon() {
  return (
    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" strokeWidth="2">
      <path
        d="M4 5c1.5-1 3.3-1.5 5-1.3l1 3.6-2 1.6c.7 1.6 2 3 3.6 3.7l1.6-2 3.6 1c.2 1.7-.3 3.5-1.3 5"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      <path d="M3 3l18 18" strokeLinecap="round" />
    </svg>
  );
}

export function InterviewCallScreen(props: InterviewCallScreenProps) {
  const {
    phase,
    candidateName,
    roleTitle,
    seniorityLevel,
    interviewerPersona,
    questionsPlanned,
    transcript,
    currentQuestion,
    isStreaming,
    isSpeaking,
    isRecording,
    liveTranscript,
    answer,
    onAnswerChange,
    onSubmitAnswer,
    onRecordAnswer,
    onSkip,
    onFinish,
    isCompleting,
    elapsedSeconds,
    isPaused,
    onTogglePause,
    isMuted,
    onToggleMute,
    showCaptions,
    onToggleCaptions,
    showTranscriptPanel,
    onToggleTranscriptPanel,
    showStats,
    onToggleStats,
    showTypedAnswer,
    onToggleTypedAnswer,
    voiceAnswerCount,
    typedAnswerCount,
  } = props;

  const questionNumber = Math.min(transcript.length + 1, questionsPlanned);
  const tailoredParts = [roleTitle, seniorityLevel, interviewerPersona].filter((p) => p.trim().length > 0);
  const displayName = candidateName.trim() || "You";
  const busy = isStreaming || isRecording || isPaused;

  return (
    <section className="call-stage">
      <div className="top-bar">
        <div className="top-bar-left">
          <span className="timer-chip">
            <span className="live-dot" aria-hidden="true" />
            {formatElapsed(elapsedSeconds)}
          </span>
          <span className="role-badge">📄 {roleTitle || "Mock Interview"}</span>
          {tailoredParts.length > 0 && (
            <span className="tailored-line">Tailored for: {tailoredParts.join(" · ")}</span>
          )}
        </div>
        <div className="top-bar-right">
          <span className="question-badge">
            {phase === "inProgress" ? `Question ${questionNumber} of ${questionsPlanned}` : "Final review"}
          </span>
          <button type="button" className="stats-button" onClick={onToggleStats}>
            📈 Stats
          </button>
        </div>
      </div>

      {showStats && (
        <div className="stats-popover">
          <div className="stats-row">
            <span>Elapsed</span>
            <strong>{formatElapsed(elapsedSeconds)}</strong>
          </div>
          <div className="stats-row">
            <span>Questions</span>
            <strong>
              {transcript.length} / {questionsPlanned}
            </strong>
          </div>
          <div className="stats-row">
            <span>Spoken answers</span>
            <strong>{voiceAnswerCount}</strong>
          </div>
          <div className="stats-row">
            <span>Typed answers</span>
            <strong>{typedAnswerCount}</strong>
          </div>
        </div>
      )}

      <div className={showTranscriptPanel ? "stage-body with-panel" : "stage-body"}>
        <div className="tiles-column">
          <div className="tiles-row">
            <div className="tile">
              {isSpeaking && <span className="tile-badge">🔊 Speaking</span>}
              <div className={isSpeaking ? "tile-avatar ai speaking" : "tile-avatar ai"}>
                <span aria-hidden="true">🤖</span>
              </div>
              <p className="tile-name">AI Interviewer</p>
              <p className="tile-status">
                {isSpeaking ? "Speaking" : isStreaming ? "Thinking…" : "Waiting"}
              </p>
              <div className="tile-footer">AI Interviewer · Interviewer · AI</div>
            </div>

            <div className="tile">
              <div className={isMuted ? "tile-avatar candidate muted" : "tile-avatar candidate"}>
                <span aria-hidden="true">{displayName.charAt(0).toUpperCase()}</span>
              </div>
              <p className="tile-name">{displayName}</p>
              <p className="tile-status">{isMuted ? "Muted" : isRecording ? "Mic live" : "Idle"}</p>
              {isRecording && !isMuted && (
                <div className="waveform" aria-hidden="true">
                  {Array.from({ length: 14 }).map((_, i) => (
                    <span key={i} className="waveform-bar" style={{ animationDelay: `${i * 0.06}s` }} />
                  ))}
                </div>
              )}
              <div className="tile-footer">{displayName} (you)</div>
            </div>
          </div>

          {showCaptions && (
            <div className="captions">
              {isRecording ? (
                <p className="caption-line">
                  <span className="caption-speaker">{displayName}</span>
                  {liveTranscript || "…"}
                </p>
              ) : (
                <p className="caption-line">
                  <span className="caption-speaker">AI Interviewer</span>
                  {currentQuestion}
                  {isStreaming && <span className="cursor">▍</span>}
                </p>
              )}
            </div>
          )}

          {phase === "inProgress" && (
            <div className="type-answer-toggle">
              <button type="button" className="link-button" onClick={onToggleTypedAnswer}>
                {showTypedAnswer ? "Hide typed answer" : "⌨️ Type answer instead"}
              </button>
              {showTypedAnswer && (
                <div className="typed-answer-box">
                  <textarea
                    rows={3}
                    value={answer}
                    onChange={(e) => onAnswerChange(e.target.value)}
                    disabled={busy || !currentQuestion}
                    placeholder="Type your answer…"
                  />
                  <button
                    type="button"
                    className="primary"
                    onClick={onSubmitAnswer}
                    disabled={busy || !answer.trim() || !currentQuestion}
                  >
                    {isStreaming ? (
                      <>
                        <Spinner /> Submitting…
                      </>
                    ) : (
                      "Submit Answer"
                    )}
                  </button>
                </div>
              )}
            </div>
          )}

          {phase === "inProgress" && (
            <div className="record-row">
              <button
                type="button"
                className="primary record-button"
                onClick={onRecordAnswer}
                disabled={busy || !currentQuestion}
              >
                {isRecording ? (
                  <>
                    <Spinner /> Listening…
                  </>
                ) : (
                  "🎤 Record Answer"
                )}
              </button>
            </div>
          )}

          {phase === "readyToFinish" && (
            <div className="ready-to-finish">
              <p>That's the end of the planned questions. Ready to see your results?</p>
              <button type="button" className="primary" onClick={onFinish} disabled={isCompleting}>
                {isCompleting ? (
                  <>
                    <Spinner /> Completing…
                  </>
                ) : (
                  "Complete Interview"
                )}
              </button>
            </div>
          )}
        </div>

        {showTranscriptPanel && (
          <div className="transcript-panel">
            <div className="transcript-panel-header">
              <span>Transcript</span>
              <button
                type="button"
                className="icon-button"
                onClick={onToggleTranscriptPanel}
                aria-label="Close transcript"
              >
                ✕
              </button>
            </div>
            <div className="transcript-panel-body">
              {transcript.map((turn, i) => (
                <div className="transcript-entry" key={i}>
                  <span className="transcript-speaker">AI Interviewer</span>
                  <p>{turn.question}</p>
                  <span className="transcript-speaker candidate">{displayName}</span>
                  <p>{turn.answer}</p>
                </div>
              ))}
              {currentQuestion && (
                <div className="transcript-entry">
                  <span className="transcript-speaker">AI Interviewer</span>
                  <p>
                    {currentQuestion}
                    {isStreaming && <span className="cursor">▍</span>}
                  </p>
                </div>
              )}
              {isRecording && liveTranscript && (
                <div className="transcript-entry">
                  <span className="transcript-speaker candidate">{displayName}</span>
                  <p>{liveTranscript}</p>
                </div>
              )}
            </div>
          </div>
        )}
      </div>

      <div className="control-bar">
        <button
          type="button"
          className={isMuted ? "control-button active" : "control-button"}
          onClick={onToggleMute}
          title={isMuted ? "Unmute" : "Mute"}
        >
          <MicOffIcon />
          <span>Mute</span>
        </button>
        <button
          type="button"
          className={showCaptions ? "control-button active" : "control-button"}
          onClick={onToggleCaptions}
          title="Toggle captions"
        >
          <CaptionsIcon />
          <span>Captions</span>
        </button>
        <button
          type="button"
          className={showTranscriptPanel ? "control-button active" : "control-button"}
          onClick={onToggleTranscriptPanel}
          title="Toggle transcript"
        >
          <ListIcon />
          <span>Transcript</span>
        </button>
        <button
          type="button"
          className={isPaused ? "control-button active" : "control-button"}
          onClick={onTogglePause}
          title={isPaused ? "Resume" : "Pause"}
        >
          {isPaused ? <PlayIcon /> : <PauseIcon />}
          <span>{isPaused ? "Resume" : "Pause"}</span>
        </button>
        <button
          type="button"
          className="control-button"
          onClick={onSkip}
          disabled={busy || !currentQuestion || phase !== "inProgress"}
          title="Skip this question"
        >
          <SkipIcon />
          <span>Skip</span>
        </button>
        <button
          type="button"
          className="control-button danger"
          onClick={onFinish}
          disabled={isCompleting}
          title="End interview"
        >
          <PhoneOffIcon />
          <span>{isCompleting ? "Ending…" : "End"}</span>
        </button>
      </div>

      <p className="privacy-note">🔒 Audio is live only, never recorded.</p>
    </section>
  );
}
