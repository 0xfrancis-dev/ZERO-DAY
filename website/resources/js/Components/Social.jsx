const LABEL = { google: 'Google', facebook: 'Facebook' };

/** Sign-in buttons for providers the server has configured. Renders nothing when none are. */
export default function SocialButtons({ providers = [] }) {
    if (!providers.length) return null;
    return (
        <div className="mt-6">
            <p className="text-center text-xs uppercase tracking-wider text-muted">or continue with</p>
            <div className="mt-3 grid gap-2">
                {providers.map((p) => (
                    <a key={p} href={`/auth/${p}/redirect`} className="rounded-md border border-line px-4 py-2 text-center text-sm hover:border-cyan hover:text-cyan">{LABEL[p] ?? p}</a>
                ))}
            </div>
        </div>
    );
}
