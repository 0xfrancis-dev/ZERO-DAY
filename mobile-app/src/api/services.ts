import type { ApiClient } from './client';
import type {
  AchievementsResponse,
  CompleteLessonResponse,
  CourseDetail,
  LessonContent,
  NotificationsResponse,
  PortfolioResponse,
  ProgressResponse,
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
  // Owner-approved additions; server support pending
  courseDetail: (course: string) => `/academy/courses/${encodeURIComponent(course)}`,
  lesson: (course: string, lesson: string) => `/academy/courses/${encodeURIComponent(course)}/lessons/${encodeURIComponent(lesson)}`,
  completeLesson: (course: string, lesson: string) =>
    `/academy/courses/${encodeURIComponent(course)}/lessons/${encodeURIComponent(lesson)}/complete`,
  progress: '/academy/progress',
  achievements: '/game/achievements',
  portfolio: '/portfolio',
  portfolioVisibility: '/portfolio/visibility',
  notifications: '/notifications',
  notificationRead: (id: string) => `/notifications/${encodeURIComponent(id)}/read`,
  notificationsReadAll: '/notifications/read-all',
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
    courseDetail: (course: string) => api.request<CourseDetail>(endpoints.courseDetail(course)),
    lesson: (course: string, lesson: string) => api.request<LessonContent>(endpoints.lesson(course, lesson)),
    /** Body is empty on purpose: the server stamps the time and accepts no client score or percent. */
    completeLesson: (course: string, lesson: string, idempotencyKey: string) =>
      api.request<CompleteLessonResponse>(endpoints.completeLesson(course, lesson), {
        method: 'POST',
        body: {},
        headers: { 'Idempotency-Key': idempotencyKey },
      }),
    progress: () => api.request<ProgressResponse>(endpoints.progress),
    achievements: () => api.request<AchievementsResponse>(endpoints.achievements),
    portfolio: () => api.request<PortfolioResponse>(endpoints.portfolio),
    setPortfolioVisibility: (isPublic: boolean) =>
      api.request<{ visibility: PortfolioResponse['visibility'] }>(endpoints.portfolioVisibility, {
        method: 'PATCH',
        body: { is_public: isPublic },
      }),
    notifications: (cursor?: string) =>
      api.request<NotificationsResponse>(`${endpoints.notifications}?limit=20${cursor ? `&cursor=${encodeURIComponent(cursor)}` : ''}`),
    markNotificationRead: (id: string) => api.request<unknown>(endpoints.notificationRead(id), { method: 'POST', body: {} }),
    markAllNotificationsRead: () => api.request<unknown>(endpoints.notificationsReadAll, { method: 'POST', body: {} }),
  };
}

export type Services = ReturnType<typeof createServices>;
