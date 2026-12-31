import type { AnswerMap, AnswerValue, AssessmentQuestion } from '../api/types';

/** Is a given answer present enough to send? (Correctness is decided only by the server.) */
export function isAnswered(q: AssessmentQuestion, value: AnswerValue | undefined): boolean {
  if (value === undefined) return false;
  switch (q.type) {
    case 'single':
      return typeof value === 'string' && value !== '';
    case 'multi':
      return Array.isArray(value) && value.length > 0;
    case 'truefalse':
      return typeof value === 'boolean';
    case 'short':
      return typeof value === 'string' && value.trim() !== '';
    default:
      return false;
  }
}

export function unansweredQuestions(questions: AssessmentQuestion[], answers: AnswerMap): AssessmentQuestion[] {
  return questions.filter((q) => !isAnswered(q, answers[String(q.id)]));
}

/** Toggle one option index (as a string) in a multi-select answer. Returns a new, sorted array. */
export function toggleMulti(current: AnswerValue | undefined, optionIndex: string): string[] {
  const list = Array.isArray(current) ? current : [];
  const next = list.includes(optionIndex) ? list.filter((x) => x !== optionIndex) : [...list, optionIndex];
  return next.sort((a, b) => Number(a) - Number(b));
}

/** Only answered questions are sent, keyed by question id, in the shape the server expects. */
export function buildAnswerPayload(questions: AssessmentQuestion[], answers: AnswerMap): AnswerMap {
  const out: AnswerMap = {};
  for (const q of questions) {
    const v = answers[String(q.id)];
    if (isAnswered(q, v) && v !== undefined) out[String(q.id)] = typeof v === 'string' && q.type === 'short' ? v.trim() : v;
  }
  return out;
}

export function attemptsLabel(used: number, allowed: number): string {
  return allowed === 0 ? `${used} attempts used (unlimited)` : `${used} of ${allowed} attempts used`;
}
