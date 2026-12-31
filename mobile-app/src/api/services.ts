import type { ApiClient } from './client';
import type {
  AchievementsResponse,
  AnswerMap,
  AssessmentPaper,
  AuthResponse,
  CareerResponse,
  CertificatesResponse,
  CommunityPost,
  CommunityThread,
  CompleteLessonResponse,
  CourseDetail,
  CoursesResponse,
  ForgotPasswordResponse,
  LessonContent,
  LoginInput,
  MeResponse,
  MissionsResponse,
  NotificationsResponse,
  Page,
  ProfileUpdate,
  ProgressResponse,
  PromoteResponse,
  PublicPortfolio,
  RegisterInput,
  SubmitAssessmentResponse,
  VerifyResponse,
} from './types';

const e = encodeURIComponent;

/** Every endpoint the app uses lives here. Paths are relative to /api/v1 and match Agent 1's backend (docs/API.md). */
export const endpoints = {
  register: '/auth/register',
  login: '/auth/login',
  logout: '/auth/logout',
  forgotPassword: '/auth/forgot-password',
  resendVerification: '/auth/email/resend',
  profile: '/profile',
  achievements: '/profile/achievements',
  courses: '/courses',
  courseDetail: (course: string) => `/courses/${e(course)}`,
  enroll: (course: string) => `/academy/courses/${e(course)}/enroll`,
  progress: '/academy/progress',
  lesson: (lesson: string) => `/academy/lessons/${e(lesson)}`,
  completeLesson: (lesson: string) => `/academy/lessons/${e(lesson)}/complete`,
  assessment: (key: string) => `/assessments/${e(key)}`,
  submitAssessment: (key: string) => `/assessments/${e(key)}/submit`,
  certificates: '/certificates',
  verify: (publicId: string) => `/certificates/verify/${e(publicId)}`,
  portfolio: (slug: string) => `/portfolio/${e(slug)}`,
  notifications: '/notifications',
  notificationRead: (id: string | number) => `/notifications/${e(String(id))}/read`,
  notificationsReadAll: '/notifications/read-all',
  career: '/career',
  promote: '/career/promote',
  missions: '/game/missions',
  community: '/community/posts',
  communityPost: (id: number) => `/community/posts/${id}`,
  communityReply: (id: number) => `/community/posts/${id}/replies`,
  communityReport: (id: number) => `/community/posts/${id}/report`,
} as const;

export function createServices(api: ApiClient) {
  return {
    register: (input: RegisterInput) => api.request<AuthResponse>(endpoints.register, { method: 'POST', body: input, auth: false }),
    login: (input: LoginInput) => api.request<AuthResponse>(endpoints.login, { method: 'POST', body: input, auth: false }),
    logout: () => api.request<{ message: string }>(endpoints.logout, { method: 'POST' }),
    forgotPassword: (email: string) =>
      api.request<ForgotPasswordResponse>(endpoints.forgotPassword, { method: 'POST', body: { email }, auth: false }),
    resendVerification: () => api.request<{ message?: string }>(endpoints.resendVerification, { method: 'POST', body: {} }),

    /** Identity + active programme certificate keys. */
    me: () => api.request<MeResponse>(endpoints.profile),
    updateProfile: (input: ProfileUpdate) => api.request<MeResponse>(endpoints.profile, { method: 'PATCH', body: input }),
    achievements: () => api.request<AchievementsResponse>(endpoints.achievements),

    courses: () => api.request<CoursesResponse>(endpoints.courses),
    courseDetail: (course: string) => api.request<CourseDetail>(endpoints.courseDetail(course)),
    enroll: (course: string) => api.request<unknown>(endpoints.enroll(course), { method: 'POST', body: {} }),
    withdraw: (course: string) => api.request<unknown>(endpoints.enroll(course), { method: 'DELETE' }),
    progress: () => api.request<ProgressResponse>(endpoints.progress),
    lesson: (lesson: string) => api.request<LessonContent>(endpoints.lesson(lesson)),
    /** Body is empty on purpose: the server stamps the time and accepts no client score. The call is natively idempotent. */
    completeLesson: (lesson: string) =>
      api.request<CompleteLessonResponse>(endpoints.completeLesson(lesson), { method: 'POST', body: {} }),

    assessment: (key: string) => api.request<AssessmentPaper>(endpoints.assessment(key)),
    submitAssessment: (key: string, answers: AnswerMap) =>
      api.request<SubmitAssessmentResponse>(endpoints.submitAssessment(key), { method: 'POST', body: { answers } }),
    certificates: () => api.request<CertificatesResponse>(endpoints.certificates),
    verify: (publicId: string) => api.request<VerifyResponse>(endpoints.verify(publicId), { auth: false }),
    publicPortfolio: (slug: string) => api.request<{ portfolio: PublicPortfolio }>(endpoints.portfolio(slug), { auth: false }),

    notifications: (page = 1) => api.request<NotificationsResponse>(`${endpoints.notifications}?page=${page}&per_page=20`),
    markNotificationRead: (id: string | number) => api.request<unknown>(endpoints.notificationRead(id), { method: 'POST', body: {} }),
    markAllNotificationsRead: () => api.request<unknown>(endpoints.notificationsReadAll, { method: 'POST', body: {} }),

    career: () => api.request<CareerResponse>(endpoints.career),
    promote: () => api.request<PromoteResponse>(endpoints.promote, { method: 'POST' }),
    missions: () => api.request<MissionsResponse>(endpoints.missions),

    communityPosts: (page = 1) => api.request<Page<CommunityPost>>(`${endpoints.community}?page=${page}&per_page=20`),
    communityThread: (id: number) => api.request<CommunityThread>(endpoints.communityPost(id)),
    createPost: (title: string, body: string) => api.request<unknown>(endpoints.community, { method: 'POST', body: { title, body } }),
    replyToPost: (id: number, body: string) => api.request<unknown>(endpoints.communityReply(id), { method: 'POST', body: { body } }),
    reportPost: (id: number, reason: string) => api.request<unknown>(endpoints.communityReport(id), { method: 'POST', body: { reason } }),
  };
}

export type Services = ReturnType<typeof createServices>;
