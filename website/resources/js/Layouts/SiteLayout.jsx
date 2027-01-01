import { Link, router, usePage } from '@inertiajs/react';
import { useEffect, useState } from 'react';

const PUBLIC_LINKS = [['/game', 'The game'], ['/academy', 'Academy'], ['/download', 'Get the apps'], ['/verify', 'Verify']];

/** Shared header/footer. Only real links: every control here goes somewhere or does something. */
export default function SiteLayout({ children }) {
    const { auth } = usePage().props;
    const [open, setOpen] = useState(false);
    const [scrolled, setScrolled] = useState(false);
    useEffect(() => {
        const on = () => setScrolled(window.scrollY > 8);
        on(); window.addEventListener('scroll', on, { passive: true });
        return () => window.removeEventListener('scroll', on);
    }, []);
    useEffect(() => router.on('navigate', () => setOpen(false)), []);

    const linkCls = 'rounded px-2 py-1 text-muted transition-colors hover:text-cyan';
    return (
        <>
            <a href="#main" className="sr-only focus:not-sr-only focus:absolute focus:left-3 focus:top-3 focus:z-50 focus:rounded focus:bg-cyan focus:px-3 focus:py-2 focus:text-ink">Skip to content</a>
            <header className={`sticky top-0 z-40 border-b transition-colors ${scrolled || open ? 'border-line bg-ink/85 backdrop-blur-md' : 'border-transparent bg-transparent'}`}>
                <div className="mx-auto flex max-w-6xl items-center justify-between px-4 py-3.5">
                    <Link href="/" className="font-mono text-lg font-bold tracking-wider">ZERO<span className="text-cyan">//</span>DAY</Link>
                    <button type="button" className="rounded-md border border-line px-3 py-1.5 text-sm md:hidden" aria-expanded={open} aria-controls="primary-nav" onClick={() => setOpen((o) => !o)}>{open ? 'Close' : 'Menu'}</button>
                    <nav id="primary-nav" aria-label="Primary" className={`${open ? 'flex' : 'hidden'} absolute left-0 right-0 top-full flex-col gap-1 border-b border-line bg-ink/95 px-4 py-4 text-sm backdrop-blur-md md:static md:flex md:flex-row md:items-center md:gap-2 md:border-0 md:bg-transparent md:p-0`}>
                        {PUBLIC_LINKS.map(([href, label]) => <Link key={href} className={linkCls} href={href}>{label}</Link>)}
                        {auth.user ? (
                            <>
                                <Link className={linkCls} href="/certificates">Certificates</Link>
                                <Link className={linkCls} href="/community">Community</Link>
                                <Link className={linkCls} href="/notifications" aria-label={`Notifications${auth.user.unread ? `, ${auth.user.unread} unread` : ''}`}>Notifications{auth.user.unread > 0 && <span className="ml-1 rounded-full bg-cyan px-1.5 text-xs font-semibold text-ink">{auth.user.unread}</span>}</Link>
                                {auth.user.is_staff && <Link className={linkCls} href="/admin">Admin</Link>}
                                <Link className={linkCls} href="/dashboard">Dashboard</Link>
                                <Link className={linkCls} href="/profile">Profile</Link>
                                <button type="button" onClick={() => router.post('/logout')} className={`${linkCls} text-left`}>Sign out</button>
                            </>
                        ) : (
                            <>
                                <Link className={linkCls} href="/login">Sign in</Link>
                                <Link className="rounded-md border border-cyan/50 px-3 py-1.5 text-cyan transition hover:bg-cyan/10 hover:shadow-[0_0_20px_-4px_rgb(34_211_238/.5)]" href="/register">Create account</Link>
                            </>
                        )}
                    </nav>
                </div>
            </header>
            {auth.user && !auth.user.email_verified && (
                <p role="note" className="border-b border-warn/30 bg-warn/5 px-4 py-2 text-center text-sm text-warn">
                    Please verify your email address (check your inbox). <button type="button" className="underline" onClick={() => router.post('/email/verification-notification')}>Resend</button>
                </p>
            )}
            <main id="main">{children}</main>
            <footer className="mt-20 border-t border-line bg-panel/40">
                <div className="mx-auto grid max-w-6xl gap-8 px-4 py-10 text-sm sm:grid-cols-4">
                    <div className="sm:col-span-2">
                        <p className="font-mono text-base font-bold tracking-wider">ZERO<span className="text-cyan">//</span>DAY</p>
                        <p className="mt-2 max-w-sm text-muted">Learn. Investigate. Defend. Advance. A cybersecurity learning ecosystem built on fictional simulations.</p>
                    </div>
                    <nav aria-label="Product"><p className="font-medium">Product</p><ul className="mt-2 space-y-1 text-muted"><li><Link className="hover:text-cyan" href="/game">The game</Link></li><li><Link className="hover:text-cyan" href="/academy">Academy</Link></li><li><Link className="hover:text-cyan" href="/download">Get the apps</Link></li></ul></nav>
                    <nav aria-label="Trust"><p className="font-medium">Trust</p><ul className="mt-2 space-y-1 text-muted"><li><Link className="hover:text-cyan" href="/verify">Verify a certificate</Link></li><li><Link className="hover:text-cyan" href="/community">Community</Link></li></ul></nav>
                </div>
                <p className="border-t border-line px-4 py-4 text-center text-xs text-muted">All game characters, organisations and incidents are fictional. Certificates are platform-issued learning records, not accredited qualifications.</p>
            </footer>
        </>
    );
}
