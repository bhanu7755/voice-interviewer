import type { Debrief } from "./types";
import { hireRecommendationLabels } from "./types";

interface DebriefViewProps {
  title: string;
  debrief: Debrief;
  turns: { question: string; answer: string }[];
  actionLabel: string;
  onAction: () => void;
}

export function DebriefView({ title, debrief, turns, actionLabel, onAction }: DebriefViewProps) {
  return (
    <section className="card">
      <h2>{title}</h2>
      <p className="overall-score">
        {debrief.overallScore} / 100 &mdash; {hireRecommendationLabels[debrief.recommendation]}
      </p>
      <p className="summary">{debrief.overallSummary}</p>
      <ul className="skill-scores">
        {debrief.skillScores.map((skill) => (
          <li key={skill.skillName}>
            <div className="skill-header">
              <span>{skill.skillName}</span>
              <span>{skill.score} / 100</span>
            </div>
            <p className="rationale">{skill.rationale}</p>
          </li>
        ))}
      </ul>
      <p className="meta">
        {debrief.questionsAsked} of {debrief.questionsPlanned} questions asked
      </p>

      <h3>Answer-by-answer coaching</h3>
      {turns.map((turn, i) => {
        const coaching = debrief.answerCoaching.find((c) => c.questionIndex === i + 1);
        return (
          <div className="transcript-turn" key={i}>
            <p className="question">{turn.question}</p>
            <p className="answer">{turn.answer}</p>
            {coaching && (
              <div className="coaching">
                <span className="coaching-label">How a senior engineer might answer this</span>
                <p>{coaching.suggestedAnswer}</p>
              </div>
            )}
          </div>
        );
      })}

      <button className="primary" onClick={onAction}>
        {actionLabel}
      </button>
    </section>
  );
}
