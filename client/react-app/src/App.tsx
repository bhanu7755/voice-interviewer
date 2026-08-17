import { useEffect, useRef, useState } from "react";
import "./App.css";
import {
  completeInterview,
  getInterviewDetails,
  getInterviewHistory,
  getPracticeQuestions,
  getPrepTopics,
  startInterview,
  submitSpokenTurn,
  submitTurn,
} from "./interviewClient";
import {
  type Debrief,
  type InterviewDetails,
  type InterviewSummary,
  type PracticeQuestion,
  type PrepTopic,
  type TranscriptEvent,
  type TranscriptTurn,
  hireRecommendationLabels,
  sessionStateLabels,
} from "./types";
import { startMicCapture } from "./micRecorder";
import { InterviewCallScreen } from "./InterviewCallScreen";
import { DebriefView } from "./DebriefView";
import { Spinner } from "./Spinner";

const RECORDING_TIMEOUT_MS = 45_000;
const DEFAULT_TARGET_QUESTION_COUNT = 16;

type Phase = "setup" | "inProgress" | "readyToFinish" | "debrief" | "history" | "historyDetails";

function App() {
  const [phase, setPhase] = useState<Phase>("setup");
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [jobDescription, setJobDescription] = useState("");
  const [candidateName, setCandidateName] = useState("Bhanu");
  const [targetQuestionCount, setTargetQuestionCount] = useState("");
  const [roleTitle, setRoleTitle] = useState("");
  const [seniorityLevel, setSeniorityLevel] = useState("");
  const [interviewerPersona, setInterviewerPersona] = useState("");

  const [currentQuestion, setCurrentQuestion] = useState("");
  const [transcript, setTranscript] = useState<TranscriptTurn[]>([]);
  const [answer, setAnswer] = useState("");
  const [isStreaming, setIsStreaming] = useState(false);

  const [debrief, setDebrief] = useState<Debrief | null>(null);
  const [isCompleting, setIsCompleting] = useState(false);

  const [prepTopics, setPrepTopics] = useState<PrepTopic[] | null>(null);
  const [isLoadingTopics, setIsLoadingTopics] = useState(false);

  const [historyItems, setHistoryItems] = useState<InterviewSummary[] | null>(null);
  const [isLoadingHistory, setIsLoadingHistory] = useState(false);
  const [historyDetails, setHistoryDetails] = useState<InterviewDetails | null>(null);
  const [isLoadingHistoryDetails, setIsLoadingHistoryDetails] = useState(false);
  const [completingSessionId, setCompletingSessionId] = useState<string | null>(null);

  // topic is null for a general (broad-mix) batch — kept distinct from a display string so
  // "More on this topic" can pass it straight back to handleGetPracticeQuestions and get another
  // broad-mix batch rather than treating "General questions" itself as a literal topic to focus on.
  const [practiceBatches, setPracticeBatches] = useState<
    { topic: string | null; questions: PracticeQuestion[] }[]
  >([]);
  const [isLoadingPractice, setIsLoadingPractice] = useState(false);
  const [practiceTopicInput, setPracticeTopicInput] = useState("");

  const [isRecording, setIsRecording] = useState(false);
  const [liveTranscript, setLiveTranscript] = useState("");
  const [voiceAnswerCount, setVoiceAnswerCount] = useState(0);
  const [typedAnswerCount, setTypedAnswerCount] = useState(0);

  const [elapsedSeconds, setElapsedSeconds] = useState(0);
  const [isPaused, setIsPaused] = useState(false);

  const [isMuted, setIsMuted] = useState(false);
  const isMutedRef = useRef(false);

  const [showTranscriptPanel, setShowTranscriptPanel] = useState(true);
  const [showCaptions, setShowCaptions] = useState(true);
  const [showStats, setShowStats] = useState(false);
  const [showTypedAnswer, setShowTypedAnswer] = useState(false);

  const [isSpeaking, setIsSpeaking] = useState(false);
  const audioQueueRef = useRef<Blob[]>([]);
  const audioElementRef = useRef<HTMLAudioElement | null>(null);
  const isPlayingRef = useRef(false);
  const currentAudioUrlRef = useRef<string | null>(null);

  // Elapsed-time ticker for the live call screen. Runs while the interview is actively underway
  // (including the brief "readyToFinish" review) and freezes on Pause — re-arming naturally
  // whenever phase or isPaused changes, no manual interval bookkeeping needed elsewhere.
  useEffect(() => {
    if ((phase !== "inProgress" && phase !== "readyToFinish") || isPaused) {
      return;
    }
    const id = setInterval(() => setElapsedSeconds((s) => s + 1), 1000);
    return () => clearInterval(id);
  }, [phase, isPaused]);

  function playNextIfIdle() {
    if (isPlayingRef.current) {
      return;
    }

    const next = audioQueueRef.current.shift();
    if (!next) {
      setIsSpeaking(false);
      return;
    }

    isPlayingRef.current = true;
    setIsSpeaking(true);

    if (!audioElementRef.current) {
      audioElementRef.current = new Audio();
      audioElementRef.current.onended = () => {
        isPlayingRef.current = false;
        playNextIfIdle();
      };
      audioElementRef.current.onerror = () => {
        const err = audioElementRef.current?.error;
        console.error("Audio element error:", err?.code, err?.message);
        isPlayingRef.current = false;
        playNextIfIdle();
      };
    }

    if (currentAudioUrlRef.current) {
      URL.revokeObjectURL(currentAudioUrlRef.current);
    }

    const url = URL.createObjectURL(next);
    currentAudioUrlRef.current = url;
    audioElementRef.current.src = url;
    audioElementRef.current.play().catch((err) => {
      console.error("Audio play() failed:", err);
      isPlayingRef.current = false;
    });
  }

  function enqueueAudio(bytes: Uint8Array) {
    // Re-copy into a plain ArrayBuffer: Uint8Array's .buffer is typed as ArrayBufferLike
    // (which admits SharedArrayBuffer), but Blob's constructor requires a real ArrayBuffer.
    const buffer = new ArrayBuffer(bytes.byteLength);
    new Uint8Array(buffer).set(bytes);
    audioQueueRef.current.push(new Blob([buffer], { type: "audio/wav" }));
    playNextIfIdle();
  }

  function reset() {
    setPhase("setup");
    setSessionId(null);
    setError(null);
    setJobDescription("");
    setCandidateName("");
    setTargetQuestionCount("");
    setRoleTitle("");
    setSeniorityLevel("");
    setInterviewerPersona("");
    setCurrentQuestion("");
    setTranscript([]);
    setAnswer("");
    setIsStreaming(false);
    setDebrief(null);
    setIsCompleting(false);
    setPrepTopics(null);
    setIsLoadingTopics(false);
    setPracticeBatches([]);
    setIsLoadingPractice(false);
    setPracticeTopicInput("");
    setIsRecording(false);
    setLiveTranscript("");
    setVoiceAnswerCount(0);
    setTypedAnswerCount(0);
    setElapsedSeconds(0);
    setIsPaused(false);
    setIsMuted(false);
    isMutedRef.current = false;
    setShowTranscriptPanel(true);
    setShowCaptions(true);
    setShowStats(false);
    setShowTypedAnswer(false);

    audioQueueRef.current = [];
    isPlayingRef.current = false;
    setIsSpeaking(false);
    if (audioElementRef.current) {
      audioElementRef.current.pause();
    }
    if (currentAudioUrlRef.current) {
      URL.revokeObjectURL(currentAudioUrlRef.current);
      currentAudioUrlRef.current = null;
    }
  }

  async function handleGetPrepTopics() {
    if (!jobDescription.trim()) {
      setError("Job description is required.");
      return;
    }

    setError(null);
    setIsLoadingTopics(true);
    try {
      const topics = await getPrepTopics(jobDescription);
      setPrepTopics(topics);
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setIsLoadingTopics(false);
    }
  }

  async function handleOpenHistory() {
    setError(null);
    setIsLoadingHistory(true);
    setPhase("history");
    try {
      const items = await getInterviewHistory();
      setHistoryItems(items);
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setIsLoadingHistory(false);
    }
  }

  async function handleViewHistoryDetails(id: string) {
    setError(null);
    setIsLoadingHistoryDetails(true);
    try {
      const details = await getInterviewDetails(id);
      setHistoryDetails(details);
      setPhase("historyDetails");
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setIsLoadingHistoryDetails(false);
    }
  }

  // Scores an in-progress session directly from the history list — reuses the exact same
  // CompleteInterview flow the live call screen's "Finish Interview Now" button uses. Added
  // because a session's local browser state (transcript, sessionId) only ever lives in this one
  // tab; once that's gone (tab closed/reloaded), the interview would otherwise be stuck showing
  // "In progress" forever with no way to finish it, even though it's fully answerable server-side.
  async function handleCompleteFromHistory(id: string) {
    setError(null);
    setCompletingSessionId(id);
    try {
      await completeInterview(id);
      const items = await getInterviewHistory();
      setHistoryItems(items);
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setCompletingSessionId(null);
    }
  }

  async function handleGetPracticeQuestions(topic?: string | null) {
    if (!jobDescription.trim()) {
      setError("Job description is required.");
      return;
    }

    setError(null);
    setIsLoadingPractice(true);
    try {
      const normalizedTopic = topic?.trim() || undefined;
      const alreadyAsked = practiceBatches.flatMap((batch) => batch.questions.map((q) => q.question));
      const questions = await getPracticeQuestions(
        jobDescription,
        roleTitle.trim() || undefined,
        seniorityLevel.trim() || undefined,
        normalizedTopic,
        alreadyAsked,
      );
      setPracticeBatches((prev) => [...prev, { topic: normalizedTopic ?? null, questions }]);
      setPracticeTopicInput("");
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setIsLoadingPractice(false);
    }
  }

  async function handleStart() {
    if (!jobDescription.trim()) {
      setError("Job description is required.");
      return;
    }

    const newSessionId = crypto.randomUUID();
    setSessionId(newSessionId);
    setError(null);
    setCurrentQuestion("");
    setIsStreaming(true);
    setPhase("inProgress");

    try {
      await startInterview(
        newSessionId,
        jobDescription,
        candidateName.trim() || undefined,
        targetQuestionCount ? Number(targetQuestionCount) : undefined,
        (token) => setCurrentQuestion((prev) => prev + token),
        enqueueAudio,
        roleTitle.trim() || undefined,
        seniorityLevel.trim() || undefined,
        interviewerPersona.trim() || undefined,
      );
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setIsStreaming(false);
    }
  }

  // Shared by both the typed and Skip paths — they differ only in what's actually sent to the
  // brain vs. what's shown in the transcript (Skip sends a real sentence so the brain isn't
  // confused mid-conversation, but displays "(Skipped)" to the candidate).
  async function submitAnswer(givenAnswer: string, displayAnswer: string) {
    if (!sessionId) {
      return;
    }

    const askedQuestion = currentQuestion;
    setTranscript((prev) => [...prev, { question: askedQuestion, answer: displayAnswer }]);
    setAnswer("");
    setCurrentQuestion("");
    setIsStreaming(true);

    try {
      const tokenCount = await submitTurn(
        sessionId,
        givenAnswer,
        (token) => setCurrentQuestion((prev) => prev + token),
        enqueueAudio,
      );
      if (tokenCount === 0) {
        setPhase("readyToFinish");
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setIsStreaming(false);
    }
  }

  async function handleSubmitAnswer() {
    if (!sessionId || !answer.trim() || isPaused) {
      return;
    }

    setTypedAnswerCount((c) => c + 1);
    await submitAnswer(answer, answer);
  }

  async function handleSkip() {
    if (!sessionId || isStreaming || isRecording || isPaused || !currentQuestion) {
      return;
    }

    await submitAnswer(
      "The candidate chose to skip this question and would like to move on.",
      "(Skipped)",
    );
  }

  function toggleMute() {
    setIsMuted((prev) => {
      const next = !prev;
      isMutedRef.current = next;
      return next;
    });
  }

  function togglePause() {
    setIsPaused((prev) => !prev);
  }

  async function handleRecordAnswer() {
    if (!sessionId || isStreaming || isRecording || isPaused || !currentQuestion) {
      return;
    }

    setError(null);
    setLiveTranscript("");
    setIsRecording(true);

    const askedQuestion = currentQuestion;
    let stopMic: (() => void) | null = null;
    let spokenHandle: { complete: () => void } | null = null;
    const finalSegments: string[] = [];
    let sttPhaseEnded = false;
    let timedOut = false;

    // The backend keeps listening across multiple finalized segments (a candidate's natural
    // mid-answer pauses each produce one) and only truly ends the turn after a longer trailing
    // silence. The first TextToken/SentenceAudio chunk is the reliable signal that it has moved
    // past the STT phase — only then is it safe to stop the mic and close the upload stream.
    function endSttPhase(spoken: { complete: () => void }) {
      if (sttPhaseEnded) {
        return;
      }
      sttPhaseEnded = true;
      clearTimeout(timeoutId);
      stopMic?.();
      spoken.complete();
      setLiveTranscript("");
    }

    // An inactivity watchdog, not a cap on answer length: it re-arms on every interim/final
    // transcript event, so it only ever fires if nothing has been heard at all for this long
    // (dead mic, stuck connection, or the candidate never speaking) — a long, continuously
    // recognized answer must never trip it.
    // Definite-assignment assertion: armTimeout() below assigns it synchronously before any
    // other reference to timeoutId can execute.
    let timeoutId!: ReturnType<typeof setTimeout>;
    function armTimeout() {
      clearTimeout(timeoutId);
      timeoutId = setTimeout(() => {
        timedOut = true;
        stopMic?.();
        // The backend no longer imposes any time limit on waiting for the candidate to start
        // speaking (see SubmitSpokenTurnCommandHandler) — closing the upload stream here is what
        // lets it notice this turn is abandoned and stop waiting, rather than hanging until the
        // connection itself drops.
        spokenHandle?.complete();
        setError("No speech detected — recording timed out. Try again.");
        setIsRecording(false);
        setLiveTranscript("");
      }, RECORDING_TIMEOUT_MS);
    }
    armTimeout();

    try {
      const spoken = await submitSpokenTurn(
        sessionId,
        (token) => {
          endSttPhase(spoken);
          setCurrentQuestion((prev) => prev + token);
        },
        (bytes) => {
          endSttPhase(spoken);
          enqueueAudio(bytes);
        },
        (transcript: TranscriptEvent) => {
          armTimeout();
          setLiveTranscript(transcript.text);
          if (transcript.isFinal) {
            finalSegments.push(transcript.text);
          }
        },
      );
      spokenHandle = spoken;

      // Muted frames are captured but dropped before reaching the upload subject, so the mic
      // device itself stays alive (no repeat permission prompt) while the server sees nothing.
      stopMic = await startMicCapture((pcm) => {
        if (!isMutedRef.current) {
          spoken.pushFrame(pcm);
        }
      });
      setCurrentQuestion("");

      const tokenCount = await spoken.done;
      // Covers the "this was the last planned question" case: the backend never emits a
      // TextToken/SentenceAudio chunk then, so endSttPhase never fired above — this is the
      // guaranteed fallback that still stops the mic and closes the upload stream.
      endSttPhase(spoken);
      clearTimeout(timeoutId);

      if (timedOut) {
        return;
      }

      setTranscript((prev) => [
        ...prev,
        { question: askedQuestion, answer: finalSegments.join(" ") || "(no speech recognized)" },
      ]);
      setVoiceAnswerCount((c) => c + 1);
      setLiveTranscript("");
      if (tokenCount === 0) {
        setPhase("readyToFinish");
      }
    } catch (err) {
      clearTimeout(timeoutId);
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      stopMic?.();
      setIsRecording(false);
    }
  }

  async function handleFinish() {
    if (!sessionId) {
      return;
    }

    setError(null);
    setIsCompleting(true);
    try {
      const result = await completeInterview(sessionId);
      setDebrief(result);
      setPhase("debrief");
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    } finally {
      setIsCompleting(false);
    }
  }

  return (
    <div className="app">
      <header className="app-header">
        <h1>Voice AI Interviewer</h1>
        <p className="subtitle">Text-pipeline demo — streaming Claude-powered mock interview</p>
      </header>

      {error && (
        <div className="banner banner-error">
          <span>{error}</span>
          <button onClick={() => setError(null)}>Dismiss</button>
        </div>
      )}

      {phase === "setup" && (
        <section className="card">
          <h2>Start a mock interview</h2>
          <label className="field">
            <span>Job description</span>
            <textarea
              rows={6}
              value={jobDescription}
              onChange={(e) => setJobDescription(e.target.value)}
              placeholder="Paste the job description here..."
            />
          </label>
          <label className="field">
            <span>Candidate name (optional)</span>
            <input
              type="text"
              value={candidateName}
              onChange={(e) => setCandidateName(e.target.value)}
            />
          </label>
          <label className="field">
            <span>Target question count (optional, default 16)</span>
            <input
              type="number"
              min={1}
              max={50}
              value={targetQuestionCount}
              onChange={(e) => setTargetQuestionCount(e.target.value)}
            />
          </label>
          <label className="field">
            <span>Role title (optional)</span>
            <input
              type="text"
              value={roleTitle}
              onChange={(e) => setRoleTitle(e.target.value)}
              placeholder="e.g. Senior Backend Engineer"
            />
          </label>
          <label className="field">
            <span>Seniority level (optional)</span>
            <select value={seniorityLevel} onChange={(e) => setSeniorityLevel(e.target.value)}>
              <option value="">Not specified</option>
              <option value="Junior">Junior</option>
              <option value="Mid">Mid</option>
              <option value="Senior">Senior</option>
              <option value="Staff">Staff</option>
            </select>
          </label>
          <label className="field">
            <span>Interviewer persona (optional)</span>
            <select value={interviewerPersona} onChange={(e) => setInterviewerPersona(e.target.value)}>
              <option value="">Not specified</option>
              <option value="Friendly Coach">Friendly Coach</option>
              <option value="Formal Panel">Formal Panel</option>
              <option value="Rapid-fire Technical">Rapid-fire Technical</option>
            </select>
          </label>
          <div className="button-row">
            <button className="primary" onClick={handleStart} disabled={isStreaming}>
              {isStreaming ? (
                <>
                  <Spinner /> Starting…
                </>
              ) : (
                "Start Interview"
              )}
            </button>
            <button
              className="secondary"
              onClick={handleGetPrepTopics}
              disabled={isLoadingTopics || !jobDescription.trim()}
            >
              {isLoadingTopics ? (
                <>
                  <Spinner /> Loading topics…
                </>
              ) : (
                "📋 Get Prep Topics"
              )}
            </button>
            <button className="secondary" onClick={handleOpenHistory} disabled={isLoadingHistory}>
              {isLoadingHistory ? (
                <>
                  <Spinner /> Loading…
                </>
              ) : (
                "📜 My Interviews"
              )}
            </button>
          </div>

          {prepTopics && (
            <div className="prep-topics">
              <h3>Topics to prepare</h3>
              <ul>
                {prepTopics.map((topic) => (
                  <li key={topic.title}>
                    <div className="prep-topic-row">
                      <div>
                        <strong>{topic.title}</strong>
                        <p>{topic.description}</p>
                      </div>
                      <button
                        type="button"
                        className="link-button"
                        onClick={() => handleGetPracticeQuestions(topic.title)}
                        disabled={isLoadingPractice}
                      >
                        Practice this ▸
                      </button>
                    </div>
                  </li>
                ))}
              </ul>

              <div className="practice-request-row">
                <button
                  type="button"
                  className="secondary"
                  onClick={() => handleGetPracticeQuestions()}
                  disabled={isLoadingPractice}
                >
                  {isLoadingPractice ? (
                    <>
                      <Spinner /> Loading questions…
                    </>
                  ) : (
                    "📝 General practice questions"
                  )}
                </button>
                <input
                  type="text"
                  value={practiceTopicInput}
                  onChange={(e) => setPracticeTopicInput(e.target.value)}
                  placeholder="Or ask about a specific topic…"
                  disabled={isLoadingPractice}
                />
                <button
                  type="button"
                  className="secondary"
                  onClick={() => handleGetPracticeQuestions(practiceTopicInput)}
                  disabled={isLoadingPractice || !practiceTopicInput.trim()}
                >
                  Get Questions
                </button>
              </div>

              {practiceBatches.map((batch, i) => (
                <div className="practice-batch" key={i}>
                  <div className="practice-batch-header">
                    <h4>{batch.topic ?? "General questions"}</h4>
                    <button
                      type="button"
                      className="link-button"
                      onClick={() => handleGetPracticeQuestions(batch.topic)}
                      disabled={isLoadingPractice}
                    >
                      More on this topic ▸
                    </button>
                  </div>
                  {batch.questions.map((q, j) => (
                    <div className="practice-qa" key={j}>
                      <p className="practice-question">{q.question}</p>
                      <p className="practice-answer">{q.suggestedAnswer}</p>
                    </div>
                  ))}
                </div>
              ))}
            </div>
          )}
        </section>
      )}

      {(phase === "inProgress" || phase === "readyToFinish") && (
        <InterviewCallScreen
          phase={phase}
          candidateName={candidateName}
          roleTitle={roleTitle}
          seniorityLevel={seniorityLevel}
          interviewerPersona={interviewerPersona}
          questionsPlanned={Number(targetQuestionCount) || DEFAULT_TARGET_QUESTION_COUNT}
          transcript={transcript}
          currentQuestion={currentQuestion}
          isStreaming={isStreaming}
          isSpeaking={isSpeaking}
          isRecording={isRecording}
          liveTranscript={liveTranscript}
          answer={answer}
          onAnswerChange={setAnswer}
          onSubmitAnswer={handleSubmitAnswer}
          onRecordAnswer={handleRecordAnswer}
          onSkip={handleSkip}
          onFinish={handleFinish}
          isCompleting={isCompleting}
          elapsedSeconds={elapsedSeconds}
          isPaused={isPaused}
          onTogglePause={togglePause}
          isMuted={isMuted}
          onToggleMute={toggleMute}
          showCaptions={showCaptions}
          onToggleCaptions={() => setShowCaptions((v) => !v)}
          showTranscriptPanel={showTranscriptPanel}
          onToggleTranscriptPanel={() => setShowTranscriptPanel((v) => !v)}
          showStats={showStats}
          onToggleStats={() => setShowStats((v) => !v)}
          showTypedAnswer={showTypedAnswer}
          onToggleTypedAnswer={() => setShowTypedAnswer((v) => !v)}
          voiceAnswerCount={voiceAnswerCount}
          typedAnswerCount={typedAnswerCount}
        />
      )}

      {phase === "debrief" && debrief && (
        <DebriefView
          title="Debrief"
          debrief={debrief}
          turns={transcript}
          actionLabel="Start New Interview"
          onAction={reset}
        />
      )}

      {phase === "history" && (
        <section className="card">
          <h2>My Interviews</h2>
          {isLoadingHistory && (
            <p>
              <Spinner /> Loading interview history…
            </p>
          )}
          {!isLoadingHistory && historyItems && historyItems.length === 0 && (
            <p>No interviews yet — start one from the setup screen.</p>
          )}
          {!isLoadingHistory && historyItems && historyItems.length > 0 && (
            <ul className="history-list">
              {historyItems.map((item) => (
                <li className="history-item" key={item.id}>
                  <div>
                    <strong>{item.roleTitle ?? item.jobDescription.slice(0, 80)}</strong>
                    <p className="meta">
                      <span className={`history-badge history-badge-${item.state}`}>
                        {sessionStateLabels[item.state]}
                      </span>{" "}
                      &middot; {new Date(item.createdAt).toLocaleString()}
                      {item.overallScore !== null && item.recommendation !== null && (
                        <>
                          {" "}
                          &middot;{" "}
                          <span className="history-score">
                            {item.overallScore} / 100 &mdash; {hireRecommendationLabels[item.recommendation]}
                          </span>
                        </>
                      )}
                    </p>
                  </div>
                  {item.state === 3 && (
                    <button
                      className="secondary"
                      onClick={() => handleViewHistoryDetails(item.id)}
                      disabled={isLoadingHistoryDetails}
                    >
                      {isLoadingHistoryDetails ? (
                        <>
                          <Spinner /> Loading…
                        </>
                      ) : (
                        "View debrief"
                      )}
                    </button>
                  )}
                  {item.state === 1 && (
                    <button
                      className="secondary"
                      onClick={() => handleCompleteFromHistory(item.id)}
                      disabled={completingSessionId !== null}
                    >
                      {completingSessionId === item.id ? (
                        <>
                          <Spinner /> Scoring…
                        </>
                      ) : (
                        "Complete now"
                      )}
                    </button>
                  )}
                </li>
              ))}
            </ul>
          )}
          <div className="button-row">
            <button className="secondary" onClick={() => setPhase("setup")}>
              ← Back
            </button>
          </div>
        </section>
      )}

      {phase === "historyDetails" && historyDetails && historyDetails.debrief && (
        <DebriefView
          title="Past Interview"
          debrief={historyDetails.debrief}
          turns={historyDetails.turns}
          actionLabel="← Back to My Interviews"
          onAction={() => setPhase("history")}
        />
      )}
    </div>
  );
}

export default App;
