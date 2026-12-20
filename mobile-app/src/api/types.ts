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
