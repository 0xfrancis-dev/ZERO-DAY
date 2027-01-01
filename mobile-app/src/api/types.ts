/**
 * Typed models for the Laravel API v1, matched to Agent 1's implemented backend
 * (website branch: docs/API.md, routes/api.php, routes/game.php). The server is the only authority.
 */

export interface UserProfile {
  bio: string | null;
  country_code: string | null;
  portfolio_visibility: 'public' | 'private' | string;
  /** '/portfolio/<slug>' once the owner has made the portfolio public, otherwise null. */
  portfolio_path?: string | null;
}

export interface ApiUser {
  name: string;
  email: string;
  is_admin: boolean;
  /** Not sent by register/login; present on GET /profile and /auth/me. */
  email_verified?: boolean;
  profile?: UserProfile;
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
  key: string;
  title: string;
  pass_percent: number;
  /** 0 means unlimited. */
  max_attempts: number;
}

export interface Course {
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
  /** Website page and PDF links; null unless the certificate is active. */
  page_url?: string | null;
  pdf_url?: string | null;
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

/** The engine's `summary` is rendered generically; `profile` is an opaque, checksummed envelope the app never edits. */
export interface LadderRank {
  index: number;
  key: string;
  title: string;
  monthly_salary: number;
  requirements: Array<{ key: string; description: string }>;
}

export interface PromotionEntry {
  from_rank: number;
  to_rank: number;
  provisional: boolean;
  promoted_at: string;
}

export interface CareerResponse {
  career: string;
  summary: unknown;
  profile: unknown;
  ladder: LadderRank[];
  history: PromotionEntry[];
}

export interface PromoteResponse {
  message: string;
  summary: unknown;
  profile: unknown;
}

export interface Mission {
  mission_id: string;
  title: string;
  passed: boolean;
  best_score: number;
  attempts: number;
  first_passed_at: string | null;
}

export interface MissionsResponse {
  missions: Mission[];
}

export interface ApiErrorBody {
  message?: string;
  errors?: Record<string, string[]>;
}

/* ===== Learning (explicit enrolment, Markdown lessons) ===== */

export type LessonKind = 'reading' | 'guided_exercise' | 'knowledge_check';
export type LessonStatus = 'not_started' | 'in_progress' | 'completed';

export interface LessonRef {
  key: string;
  title: string;
  kind: LessonKind | string;
  estimated_minutes: number | null;
  required: boolean;
  position: number;
  status: LessonStatus | string;
  assessment_key: string | null;
}

export interface CourseModule {
  key: string;
  title: string;
  summary: string | null;
  position: number;
  lessons: LessonRef[];
}

export interface CourseProgress {
  required_total: number;
  required_done: number;
  percent: number;
  all_required_done: boolean;
  next_lesson_key: string | null;
}

export interface Enrollment {
  status: string;
  enrolled_at: string | null;
  completed_at: string | null;
}

export interface FinalAssessmentRef {
  key: string;
  title: string;
  pass_percent: number;
  max_attempts: number;
  unlocked: boolean;
  passed: boolean;
}

export interface CourseDetail {
  course: { key: string; title: string; description: string | null; difficulty: Difficulty | string; skills: string[] | null };
  enrollment: Enrollment | null;
  progress: CourseProgress;
  modules: CourseModule[];
  final_assessment: FinalAssessmentRef | null;
}

export type LessonBlock =
  | { type: 'heading'; text: string }
  | { type: 'paragraph'; text: string }
  | { type: 'list'; items: string[]; ordered?: boolean }
  | { type: 'code'; language?: string; text: string }
  | { type: 'callout'; text: string };

export interface LessonContent {
  lesson: {
    key: string;
    title: string;
    kind: LessonKind | string;
    /** Markdown. Rendered by src/logic/markdown.ts into safe native blocks; never as HTML. */
    body: string;
    estimated_minutes: number | null;
    required: boolean;
    version: number;
    assessment_key: string | null;
  };
  status: LessonStatus | string;
  module: { key: string; title: string } | null;
  course_key: string;
  previous_key: string | null;
  next_key: string | null;
}

export interface CompleteLessonResponse {
  status: string;
  enrollment: Enrollment | null;
  progress: CourseProgress;
}

export interface ProgressRow {
  course_key: string;
  course_title: string;
  enrollment: Enrollment | null;
  progress: CourseProgress;
}

export interface ProgressResponse {
  enrollments: ProgressRow[];
}

export interface Achievement {
  key: string;
  title: string;
  description: string;
  /** null = not earned yet (shown as locked). */
  awarded_at: string | null;
}

export interface AchievementsResponse {
  achievements: Achievement[];
}

export interface PublicPortfolio {
  name: string;
  bio: string | null;
  country_code: string | null;
  certificates: Array<{ id: string; programme: string; skills: string[] | null; issued_at: string }>;
  completed_programmes: string[];
  achievements: Array<{ key: string; title: string; awarded_at: string }>;
  disclaimer: string;
}

export interface ProfileUpdate {
  name?: string;
  bio?: string | null;
  country_code?: string | null;
  portfolio_visibility?: 'public' | 'private';
}

export interface Page<T> {
  data: T[];
  meta: { page: number; per_page: number; total: number; last_page: number };
}

export interface NotificationItem {
  id: number | string;
  type: string;
  title: string;
  body: string | null;
  data: unknown;
  read: boolean;
  created_at: string;
}

export interface NotificationsResponse extends Page<NotificationItem> {
  unread_count: number;
}

export interface CommunityPost {
  id: number;
  parent_id: number | null;
  title: string | null;
  body: string;
  author: string;
  created_at: string;
  reply_count?: number;
}

export interface CommunityThread {
  post: CommunityPost;
  replies: CommunityPost[];
}

export interface ForgotPasswordResponse {
  message: string;
}
