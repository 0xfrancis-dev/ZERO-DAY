/**
 * Typed models for the Laravel API v1.
 * Source: backend/laravel/API.md and routes/api.php in the audited source archive (zeroday-engine.zip).
 * These are NOT yet in shared/API_CONTRACT.md; see INTEGRATION-HANDOVER.md.
 */

export interface ApiUser {
  name: string;
  email: string;
  is_admin: boolean;
}

export interface AuthResponse {
  token: string;
  user: ApiUser;
}

export interface MeResponse {
  user: ApiUser;
  /** Programme keys of certificates the server currently considers active. */
  certificates: string[];
}

export interface RegisterInput {
  name: string;
  email: string;
  password: string;
  password_confirmation: string;
  device_name?: string;
}

export interface LoginInput {
  email: string;
  password: string;
  device_name?: string;
}

export type Difficulty = 'beginner' | 'intermediate' | 'advanced';

export interface AssessmentSummary {
  id: number;
  course_id: number;
  key: string;
  title: string;
  pass_percent: number;
  /** 0 means unlimited. */
  max_attempts: number;
}

export interface Course {
  id: number;
  key: string;
  title: string;
  description: string | null;
  difficulty: Difficulty | string;
  skills: string[] | null;
  assessments: AssessmentSummary[];
}

export interface CoursesResponse {
  courses: Course[];
}

export type QuestionType = 'single' | 'multi' | 'truefalse' | 'short';

export interface AssessmentQuestion {
  id: number;
  type: QuestionType;
  prompt: string;
  options: string[] | null;
  points: number;
}

export interface AssessmentPaper {
  key: string;
  title: string;
  pass_percent: number;
  max_attempts: number;
  questions: AssessmentQuestion[];
}

/** Answer shapes: single => option index as string, multi => string[], truefalse => boolean, short => string. */
export type AnswerValue = string | string[] | boolean;
export type AnswerMap = Record<string, AnswerValue>;

export interface SubmitAssessmentResponse {
  score_percent: number;
  passed: boolean;
  pass_percent: number;
  attempts_used: number;
  attempts_allowed: number;
  certificate: { id: string; programme: string } | null;
}

export type CertificateStatus = 'active' | 'revoked' | 'superseded' | string;

export interface Certificate {
  id: string;
  programme: string;
  skills: string[] | null;
  issued_at: string;
  issuer: string;
  version: number;
  status: CertificateStatus;
  verify_url: string;
}

export interface CertificatesResponse {
  certificates: Certificate[];
  disclaimer: string;
}

export type VerifyStatus = 'valid' | 'revoked' | 'superseded' | 'tampered' | 'unknown';

export interface VerifyResponse {
  status: VerifyStatus;
  valid: boolean;
  disclaimer: string;
  certificate?: {
    id: string;
    holder: string;
    programme: string;
    skills: string[] | null;
    issued_at: string;
    issuer: string;
    version: number;
  };
  revoked_at?: string;
}

/**
 * The engine's summary/profile shapes are not documented in the API contract.
 * The app treats `summary` as opaque display data and `profile` as an opaque, checksummed envelope it never edits.
 */
export interface CareerResponse {
  career: string;
  summary: unknown;
  profile: unknown;
}

export interface PromoteResponse {
  message: string;
  summary: unknown;
  profile: unknown;
}

export interface ApiErrorBody {
  message?: string;
  errors?: Record<string, string[]>;
}

/* ===== Owner-approved additions (PROPOSED-CONTRACT-ADDITIONS.md). Server support pending (Agent 1). ===== */

export interface LessonRef {
  key: string;
  title: string;
  position: number;
  estimated_minutes: number | null;
  completed: boolean;
}

export interface CourseModule {
  key: string;
  title: string;
  position: number;
  lessons: LessonRef[];
}

export interface CourseProgress {
  completed_lessons: number;
  total_lessons: number;
  percent: number;
  last_activity_at: string | null;
  next_lesson_key: string | null;
}

export interface CourseAssessmentRef extends Omit<AssessmentSummary, 'id' | 'course_id'> {
  unlocked?: boolean;
}

export interface CourseDetail {
  key: string;
  title: string;
  description: string | null;
  difficulty: Difficulty | string;
  skills: string[] | null;
  modules: CourseModule[];
  assessments: CourseAssessmentRef[];
  progress: CourseProgress;
}

export type LessonBlock =
  | { type: 'heading'; text: string }
  | { type: 'paragraph'; text: string }
  | { type: 'list'; items: string[] }
  | { type: 'code'; language?: string; text: string }
  | { type: 'callout'; tone?: string; text: string };

export interface LessonContent {
  key: string;
  course_key: string;
  title: string;
  position: number;
  estimated_minutes: number | null;
  blocks: Array<LessonBlock | { type: string; [k: string]: unknown }>;
  completed: boolean;
  previous_lesson_key: string | null;
  next_lesson_key: string | null;
}

export interface CompleteLessonResponse {
  lesson_key: string;
  completed: boolean;
  already_completed: boolean;
  progress: CourseProgress;
}

export interface ProgressRow {
  course_key: string;
  title: string;
  completed_lessons: number;
  total_lessons: number;
  percent: number;
  last_activity_at: string | null;
  assessment_passed: boolean;
  certificate_public_id: string | null;
}

export interface ProgressResponse {
  courses: ProgressRow[];
}

export interface Achievement {
  key: string;
  title: string;
  description: string;
  earned_at: string;
  source?: { type: string; ref: string };
}

export interface AchievementsResponse {
  achievements: Achievement[];
}

export interface PortfolioResponse {
  visibility: { is_public: boolean; public_slug: string | null };
  headline: string | null;
  certificates: Array<{ public_id: string; programme: string; issued_at: string; status: string; verify_url: string }>;
  skills: string[];
  projects: Array<{ id: string; title: string; summary: string | null; url: string | null }>;
  achievements: Array<{ key: string; title: string; earned_at: string }>;
  career: { rank_title?: string } | null;
}

export interface NotificationItem {
  id: string;
  type: string;
  title: string;
  body: string | null;
  created_at: string;
  read_at: string | null;
  link: { type: string; ref: string } | null;
}

export interface NotificationsResponse {
  data: NotificationItem[];
  next_cursor: string | null;
  unread_count: number;
}
