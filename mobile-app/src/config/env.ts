/** Public client configuration only. Never place secrets here. */
const raw = process.env.EXPO_PUBLIC_API_BASE_URL ?? '';

export const API_BASE_URL: string = raw.trim().replace(/\/+$/, '');

export const isApiConfigured: boolean = API_BASE_URL.length > 0;
