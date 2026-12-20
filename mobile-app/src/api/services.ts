import type { ApiClient } from './client';
import type {
  AnswerMap,
  AssessmentPaper,
  AuthResponse,
  CareerResponse,
  CertificatesResponse,
  CoursesResponse,
  LoginInput,
  MeResponse,
  PromoteResponse,
  RegisterInput,
  SubmitAssessmentResponse,
  VerifyResponse,
} from './types';

/** Every endpoint the app uses lives here. Paths are relative to /api/v1. */
export const endpoints = {
  register: '/auth/register',
  login: '/auth/login',
  logout: '/auth/logout',
  me: '/me',
  courses: '/academy/courses',
  assessment: (key: string) => `/academy/assessments/${encodeURIComponent(key)}`,
  submitAssessment: (key: string) => `/academy/assessments/${encodeURIComponent(key)}/submit`,
  certificates: '/certificates',
  verify: (publicId: string) => `/verify/${encodeURIComponent(publicId)}`,
  career: '/game/career',
  promote: '/game/promote',
} as const;

export function createServices(api: ApiClient) {
  return {
    register: (input: RegisterInput) =>
      api.request<AuthResponse>(endpoints.register, { method: 'POST', body: input, auth: false }),
    login: (input: LoginInput) =>
      api.request<AuthResponse>(endpoints.login, { method: 'POST', body: input, auth: false }),
    logout: () => api.request<{ message: string }>(endpoints.logout, { method: 'POST' }),
    me: () => api.request<MeResponse>(endpoints.me),
    courses: () => api.request<CoursesResponse>(endpoints.courses),
    assessment: (key: string) => api.request<AssessmentPaper>(endpoints.assessment(key)),
    submitAssessment: (key: string, answers: AnswerMap) =>
      api.request<SubmitAssessmentResponse>(endpoints.submitAssessment(key), { method: 'POST', body: { answers } }),
    certificates: () => api.request<CertificatesResponse>(endpoints.certificates),
    verify: (publicId: string) => api.request<VerifyResponse>(endpoints.verify(publicId), { auth: false }),
    career: () => api.request<CareerResponse>(endpoints.career),
    promote: () => api.request<PromoteResponse>(endpoints.promote, { method: 'POST' }),
  };
}

export type Services = ReturnType<typeof createServices>;
