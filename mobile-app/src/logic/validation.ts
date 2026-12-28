/** Client-side form checks mirror the server rules only to give fast feedback. The server remains the authority. */

export interface RegisterForm {
  name: string;
  email: string;
  password: string;
  confirm: string;
}

export type FormErrors<T> = Partial<Record<keyof T, string>>;

const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function validateEmail(email: string): string | undefined {
  return EMAIL.test(email.trim()) ? undefined : 'Enter a valid email address.';
}

/** Server rule: 10+ characters with letters and numbers. */
export function validatePassword(password: string): string | undefined {
  if (password.length < 10) return 'Use at least 10 characters.';
  if (!/[A-Za-z]/.test(password)) return 'Include at least one letter.';
  if (!/\d/.test(password)) return 'Include at least one number.';
  return undefined;
}

export function validateRegister(f: RegisterForm): FormErrors<RegisterForm> {
  const errors: FormErrors<RegisterForm> = {};
  const name = f.name.trim();
  if (name.length < 2 || name.length > 80) errors.name = 'Name must be 2 to 80 characters.';
  const email = validateEmail(f.email);
  if (email) errors.email = email;
  const pw = validatePassword(f.password);
  if (pw) errors.password = pw;
  if (f.confirm !== f.password) errors.confirm = 'Passwords do not match.';
  return errors;
}

export function validateLogin(f: { email: string; password: string }): FormErrors<{ email: string; password: string }> {
  const errors: FormErrors<{ email: string; password: string }> = {};
  const email = validateEmail(f.email);
  if (email) errors.email = email;
  if (!f.password) errors.password = 'Enter your password.';
  return errors;
}

/** Certificate public IDs are opaque; only reject obviously unusable input before calling the server. */
export function normalizePublicId(input: string): string {
  const t = input.trim();
  const m = t.match(/\/verify\/([^/?#\s]+)/);
  if (!m?.[1]) return t;
  try {
    return decodeURIComponent(m[1]).trim();
  } catch {
    return m[1].trim(); // malformed % sequence: use it as typed
  }
}
