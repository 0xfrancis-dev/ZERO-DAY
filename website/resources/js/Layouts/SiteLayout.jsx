import { Link, router, usePage } from '@inertiajs/react';

/** Shared header/footer. Only real links: every control here goes somewhere or does something. */
export default function SiteLayout({ children }) {
    const { auth } = usePage().props;
    return (
        <>
            <a href="#main" className="sr-only focus:not-sr-only focus:absolute focus:left-3 focus:top-3 focus:rounded focus:bg-cyan focus:px-3 focus:py-2 focus:text-ink">Skip to content</a>
            <header className="border-b border-line">
                <div className="mx-auto flex max-w-5xl items-center justify-between px-4 py-4">
                    <Link href="/" className="font-mono text-lg font-bold tracking-wider">ZERO<span className="text-cyan">//</span>DAY</Link>
                    <nav aria-label="Primary" className="flex items-center gap-4 text-sm text-muted">
                        {auth.user ? (
                            <>
                                <Link className="hover:text-cyan" href="/academy">Academy</Link>
                                <Link className="hover:text-cyan" href="/certificates">Certificates</Link>
                                <Link className="hover:text-cyan" href="/dashboard">Dashboard</Link>
                                <Link className="hover:text-cyan" href="/profile">Profile</Link>
                                <button type="button" onClick={() => router.post('/logout')} className="hover:text-cyan">Sign out</button>
                            </>
                        ) : (
                            <>
                                <Link className="hover:text-cyan" href="/login">Sign in</Link>
                                <Link className="rounded-md border border-cyan/50 px-3 py-1.5 text-cyan hover:bg-cyan/10" href="/register">Create account</Link>
                            </>
                        )}
                    </nav>
                </div>
            </header>
            <main id="main">{children}</main>
            <footer className="border-t border-line">
                <p className="mx-auto max-w-5xl px-4 py-6 text-xs text-muted">
                    ZERO//DAY is a fictional-simulation learning platform. All game characters, organisations and incidents are fictional.
                </p>
            </footer>
        </>
    );
}
