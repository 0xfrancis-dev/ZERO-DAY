import { Head, Link } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';
import Reveal from '../Components/Reveal';
import InstallApp, { useDevice } from '../Components/InstallApp';

/** A button appears only when its link exists. Otherwise the card says plainly that the build is not published yet. */
function Card({ title, badge, recommended, children }) {
    return (
        <Reveal as="article" className={`card-glow rounded-xl border bg-panel p-6 ${recommended ? 'border-cyan/60 shadow-[0_0_40px_-12px_rgb(34_211_238/.5)]' : 'border-line'}`}>
            <div className="flex items-center justify-between"><h2 className="text-xl font-semibold">{title}</h2>{recommended && <span className="rounded-full bg-cyan/15 px-2.5 py-0.5 text-xs font-medium text-cyan">Best for this device</span>}</div>
            <p className="mt-1 font-mono text-xs uppercase tracking-widest text-muted">{badge}</p>
            <div className="mt-4 space-y-3">{children}</div>
        </Reveal>
    );
}

function Get({ href, label, version }) {
    if (!href) return <p className="rounded-md border border-line px-3 py-2 text-sm text-muted">Not published yet. This will become a download button as soon as the build is released.</p>;
    return <a href={href} rel="noopener" className="inline-block rounded-md bg-cyan px-5 py-2.5 text-sm font-semibold text-ink shadow-lg shadow-cyan/20 hover:bg-cyan/90">{label}{version ? ` (v${version})` : ''}</a>;
}

export default function Download({ downloads }) {
    const { os, standalone } = useDevice();
    return (
        <>
            <Head title="Get the apps" />
            <SiteLayout>
                <section className="bg-mesh relative -mt-[58px] pt-[58px]">
                    <div className="mx-auto max-w-4xl px-4 py-20 text-center">
                        <h1 className="text-4xl font-extrabold sm:text-5xl">Take ZERO//DAY <span className="text-gradient">with you</span></h1>
                        <p className="mx-auto mt-4 max-w-2xl text-muted">One account everywhere. Choose what suits your device. Nothing here needs an app store account.</p>
                    </div>
                </section>
                <section className="mx-auto grid max-w-5xl gap-5 px-4 pb-10 md:grid-cols-2">
                    <Card title="Web app" badge="Android · iPhone · iPad · computer" recommended={os === 'ios' || (os === 'android' && !downloads.android_apk) || os === 'other'}>
                        <p className="text-sm text-muted">Installs like an app, opens full-screen from your home screen, and your progress lives in your account. Works on every phone, including iPhone.</p>
                        <InstallApp os={os} standalone={standalone} />
                    </Card>
                    <Card title="Android app" badge="Android 8 or newer · APK" recommended={os === 'android' && !!downloads.android_apk}>
                        <p className="text-sm text-muted">The native app with offline lessons, quizzes, certificates and your career status.</p>
                        <Get href={downloads.android_apk} label="Download APK" version={downloads.android_version} />
                        {downloads.android_apk && (
                            <ol className="list-decimal space-y-1 pl-5 text-xs text-muted">
                                <li>Open the downloaded file. If Android asks, allow your browser to <strong className="text-text">install unknown apps</strong> (a one-time setting for apps outside Google Play).</li>
                                <li>Tap <strong className="text-text">Install</strong>, then <strong className="text-text">Open</strong> and sign in.</li>
                            </ol>
                        )}
                    </Card>
                    <Card title="The game" badge="Windows 10 or 11 · ZIP" recommended={os === 'windows' && !!downloads.windows_game}>
                        <p className="text-sm text-muted">ZERO//DAY: Ghost Protocol, the first-person thriller. Unzip the folder and run the game.</p>
                        <Get href={downloads.windows_game} label="Download for Windows" version={downloads.windows_version} />
                    </Card>
                    <Card title="iPhone and iPad app" badge="App Store / TestFlight">
                        {downloads.ios_url
                            ? <Get href={downloads.ios_url} label="Open on iPhone" />
                            : <p className="text-sm text-muted">A native iPhone app needs Apple's paid developer programme, which this project does not have yet. Use the web app instead: it installs from Safari in three taps.</p>}
                    </Card>
                </section>
                <section className="mx-auto max-w-5xl px-4 pb-6">
                    <p className="rounded-lg border border-line bg-panel/60 p-4 text-sm text-muted">Downloads are scanned by your device before installing. Only install from this page or links on it. Sign in with the same account in the web app, the Android app and the game, and your progress follows you. <Link href="/register" className="text-cyan underline">Create an account</Link></p>
                </section>
            </SiteLayout>
        </>
    );
}
