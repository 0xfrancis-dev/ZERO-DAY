import { Head, usePage } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';
import VerifyBox from '../Components/VerifyBox';

const products = [
    { name: 'The game', tag: 'Unity', text: 'ZERO//DAY: GHOST PROTOCOL. A first-person NEXUS Security thriller with a simulated terminal where you investigate incidents using fictional systems only.' },
    { name: 'The Academy', tag: 'This website', text: 'Courses, lessons and assessments with server-recorded progress, and platform-issued certificates anyone can verify.' },
    { name: 'The mobile app', tag: 'Expo', text: 'The same account on Android and iOS for learning, quizzes, progress and your certificates.' },
];

const pillars = [
    ['One account', 'The same sign-in across the website, mobile app and game.'],
    ['Server-validated', 'Scores, certificates and career progress are decided by the platform, never by a client.'],
    ['Safe by design', 'All practice happens in fictional simulations. Nothing runs on your computer or touches real systems.'],
];

export default function Home() {
    const { app } = usePage().props;
    return (
        <>
            <Head title="Learn cybersecurity by doing" />
            <SiteLayout>
                <section className="mx-auto max-w-5xl px-4 pb-16 pt-16 sm:pt-24">
                    <p className="font-mono text-xs uppercase tracking-[0.3em] text-cyan">NEXUS Security · Academy</p>
                    <h1 className="mt-4 max-w-3xl text-4xl font-bold leading-tight sm:text-5xl">Learn. Investigate. Defend. <span className="text-cyan">Advance.</span></h1>
                    <p className="mt-5 max-w-2xl text-lg text-muted">
                        ZERO//DAY is a connected cybersecurity learning ecosystem: study in the Academy, practise in safe simulations,
                        and build a record of what you can demonstrate.
                    </p>
                    <p className="mt-6 inline-block rounded-md border border-warn/40 px-3 py-2 text-sm text-warn" role="status">
                        Early access: two introductory programmes are open in draft form while their content is reviewed. Create an account to try them.
                    </p>
                </section>

                <section id="ecosystem" className="border-t border-line bg-panel/60">
                    <div className="mx-auto max-w-5xl px-4 py-14">
                        <h2 className="text-2xl font-semibold">One platform, three ways in</h2>
                        <div className="mt-8 grid gap-4 md:grid-cols-3">
                            {products.map((p) => (
                                <article key={p.name} className="rounded-lg border border-line bg-panel p-5">
                                    <p className="font-mono text-xs uppercase tracking-widest text-cyan-dim">{p.tag}</p>
                                    <h3 className="mt-2 text-lg font-semibold">{p.name}</h3>
                                    <p className="mt-2 text-sm text-muted">{p.text}</p>
                                </article>
                            ))}
                        </div>
                        <ul className="mt-10 grid gap-6 md:grid-cols-3">
                            {pillars.map(([t, d]) => (
                                <li key={t}><p className="font-medium">{t}</p><p className="mt-1 text-sm text-muted">{d}</p></li>
                            ))}
                        </ul>
                    </div>
                </section>

                <section id="credentials" className="mx-auto max-w-5xl px-4 py-14">
                    <h2 className="text-2xl font-semibold">Honest credentials</h2>
                    <p className="mt-3 max-w-2xl text-muted">{app.disclaimer}</p>
                    <p className="mt-3 max-w-2xl text-muted">Each certificate is digitally signed by the platform and has a unique ID, so anyone can check that it is genuine and whether it is still valid.</p>
                </section>

                <section id="verify" className="border-t border-line bg-panel/60">
                    <div className="mx-auto max-w-2xl px-4 py-14">
                        <h2 className="text-2xl font-semibold">Verify a certificate</h2>
                        <div className="mt-6 rounded-lg border border-line bg-panel p-5"><VerifyBox /></div>
                    </div>
                </section>
            </SiteLayout>
        </>
    );
}
