/** Mirrors the server's community limits for fast feedback only; the server is the authority. */
export function validatePost(title: string, body: string): { title?: string; body?: string } {
  const errors: { title?: string; body?: string } = {};
  const t = title.trim().length;
  const b = body.trim().length;
  if (t < 3 || t > 120) errors.title = 'Title must be 3 to 120 characters.';
  if (b < 2 || b > 2000) errors.body = 'Message must be 2 to 2000 characters.';
  return errors;
}
