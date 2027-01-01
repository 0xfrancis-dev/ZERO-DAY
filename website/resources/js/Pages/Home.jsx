import { Head, Link, usePage } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';
import VerifyBox from '../Components/VerifyBox';
import HeroNetwork from '../Components/HeroNetwork';
import TerminalDemo from '../Components/TerminalDemo';
import Reveal from '../Components/Reveal';
import Monogram from '../Components/Monogram';
import { ACTS, CHARACTERS, MISSIONS, RANKS } from '../lib/story';

const ENTRIES = [
    { tag: 'Play', name: 'The game', text: 'First-person NEXUS Security thriller. Investigate real-feeling incidents in a simulated terminal where nothing can touch your computer.', href: '/game', cta: 'Meet the story' },
    { tag: 'Learn', name: 'The Academy', text: 'Structured programmes with lessons, knowledge checks and assessments. Progress and results are recorded by the platform.', href: '/academy', cta: 'Browse programmes' },
    { tag: 'Carry', name: 'The apps', text: 'The same account on your phone, as an installable web app today and an Android build when published.', href: '/download', cta: 'Get the apps' },
];

export default function Home({ stats }) {
    const { app, auth } = usePage().props;
    const figures = [
        [stats?.programmes ?? 2, 'open programmes'], [stats?.lessons ?? 56, 'lessons'], [6, 'story missions'], [6, 'career ranks'],
    ];
    return (
        <>
            <Head title="Learn cybersecurity by doing" />
            <SiteLayout>
                {/* HERO */}
                <section className="bg-mesh scanlines relative isolate -mt-[58px] overflow-hidden pt-[58px]">
                    <div className="bg-grid absolute inset-0 -z-10" aria-hidden="true" />
                    <HeroNetwork className="-z-10 opacity-80" />
                    <div className="mx-auto grid max-w-6xl items-center gap-10 px-4 pb-20 pt-16 lg:grid-cols-[1.1fr_.9fr] lg:pt-24">
                        <div>
                            <p className="inline-flex items-center gap-2 rounded-full border border-cyan/30 bg-cyan/5 px-3 py-1 font-mono text-[11px] uppercase tracking-[0.28em] text-cyan"><span className="pulse-ring h-2 w-2 rounded-full bg-cyan" />NEXUS Security · Academy</p>
                            <h1 className="mt-6 text-5xl font-extrabold leading-[1.02] tracking-tight sm:text-6xl lg:text-6xl xl:text-7xl">
                                <span className="glitch block" data-text="Learn. Investigate.">Learn. Investigate.</span>
                                <span className="text-gradient block">Defend. Advance.</span>
                            </h1>
                            <p className="mt-6 max-w-xl text-lg leading-relaxed text-muted">
                                A trainee, a breach, and someone on the inside. ZERO//DAY teaches real security skills through a connected Academy, safe simulated investigations and a game where your evidence decides the ending.
                            </p>
                            <div className="mt-8 flex flex-wrap gap-3">
                                {auth.user
                                    ? <Link href="/dashboard" className="rounded-md bg-cyan px-6 py-3 text-sm font-semibold text-ink shadow-lg shadow-cyan/25 transition hover:bg-cyan/90">Continue learning</Link>
                                    : <Link href="/register" className="rounded-md bg-cyan px-6 py-3 text-sm font-semibold text-ink shadow-lg shadow-cyan/25 transition hover:bg-cyan/90">Start free</Link>}
                                <Link href="/download" className="rounded-md border border-line px-6 py-3 text-sm font-semibold transition hover:border-cyan hover:text-cyan">Get the apps</Link>
                                <Link href="/game" className="rounded-md px-4 py-3 text-sm text-muted underline-offset-4 transition hover:text-cyan hover:underline">See the story →</Link>
                            </div>
                            {!app.content_reviewed && <p className="mt-6 max-w-md text-xs text-warn" role="status">Early access: lesson content is in draft while a qualified reviewer checks it.</p>}
                        </div>
                        <Reveal delay={150}><TerminalDemo /></Reveal>
                    </div>
                    <dl className="mx-auto grid max-w-6xl grid-cols-2 gap-px border-y border-line bg-line sm:grid-cols-4">
                        {figures.map(([n, label]) => <div key={label} className="bg-ink/90 px-4 py-5 text-center"><dd className="font-mono text-3xl font-bold text-cyan">{n}</dd><dt className="mt-1 text-xs uppercase tracking-widest text-muted">{label}</dt></div>)}
                    </dl>
                </section>

                {/* THREE WAYS IN */}
                <section className="mx-auto max-w-6xl px-4 py-20">
                    <Reveal><h2 className="text-3xl font-bold sm:text-4xl">One account. <span className="text-gradient">Three ways in.</span></h2></Reveal>
                    <div className="mt-10 grid gap-5 md:grid-cols-3">
                        {ENTRIES.map((e, i) => (
                            <Reveal key={e.name} delay={i * 90}>
                                <Link href={e.href} className="card-glow group block h-full rounded-xl border border-line bg-panel p-6">
                                    <p className="font-mono text-xs uppercase tracking-[0.3em] text-cyan-dim">{e.tag}</p>
                                    <h3 className="mt-3 text-xl font-semibold">{e.name}</h3>
                                    <p className="mt-2 text-sm leading-relaxed text-muted">{e.text}</p>
                                    <p className="mt-5 text-sm text-cyan">{e.cta} <span className="inline-block transition group-hover:translate-x-1">→</span></p>
                                </Link>
                            </Reveal>
                        ))}
                    </div>
                </section>

                {/* STORY */}
                <section className="border-y border-line bg-panel/50">
                    <div className="mx-auto max-w-6xl px-4 py-20">
                        <Reveal><p className="font-mono text-xs uppercase tracking-[0.3em] text-bad">The story</p><h2 className="mt-2 text-3xl font-bold sm:text-4xl">Three acts. One question: <span className="text-gradient">who can you trust?</span></h2></Reveal>
                        <ol className="mt-10 grid gap-5 md:grid-cols-3">
                            {ACTS.map((a, i) => (
                                <Reveal as="li" key={a.n} delay={i * 110} className="relative overflow-hidden rounded-xl border border-line bg-ink p-6">
                                    <span className="absolute -right-2 -top-6 select-none font-mono text-[7rem] font-black leading-none text-cyan/[0.07]" aria-hidden="true">{a.n}</span>
                                    <p className="font-mono text-xs uppercase tracking-widest text-muted">Act {a.n}</p>
                                    <h3 className="mt-2 text-xl font-semibold">{a.title}</h3>
                                    <p className="mt-3 text-sm leading-relaxed text-muted">{a.text}</p>
                                </Reveal>
                            ))}
                        </ol>
                    </div>
                </section>

                {/* CHARACTERS */}
                <section className="mx-auto max-w-6xl px-4 py-20">
                    <Reveal><h2 className="text-3xl font-bold sm:text-4xl">The people <span className="text-gradient">at NEXUS</span></h2></Reveal>
                    <ul className="mt-10 grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
                        {CHARACTERS.map((c, i) => (
                            <Reveal as="li" key={c.name} delay={i * 70} className="card-glow rounded-xl border border-line bg-panel p-5 text-center">
                                <div className="flex justify-center"><Monogram name={c.name} hue={c.hue} /></div>
                                <h3 className="mt-3 font-semibold">{c.name}</h3>
                                <p className="text-xs uppercase tracking-wider" style={{ color: c.hue }}>{c.role}</p>
                                <p className="mt-2 text-sm text-muted">{c.note}</p>
                            </Reveal>
                        ))}
                    </ul>
                </section>

                {/* CAREER + MISSIONS */}
                <section className="border-y border-line bg-panel/50">
                    <div className="mx-auto grid max-w-6xl gap-12 px-4 py-20 md:grid-cols-2">
                        <Reveal>
                            <h2 className="text-2xl font-bold sm:text-3xl">Six incidents to solve</h2>
                            <ol className="mt-6 space-y-2">
                                {MISSIONS.map((m, i) => <li key={m} className="flex items-center gap-4 rounded-lg border border-line bg-ink px-4 py-3"><span className="font-mono text-sm text-cyan">M0{i + 1}</span><span>{m}</span></li>)}
                            </ol>
                        </Reveal>
                        <Reveal delay={120}>
                            <h2 className="text-2xl font-bold sm:text-3xl">A career you earn</h2>
                            <p className="mt-3 text-sm text-muted">Promotions combine Academy certificates, mission performance and your professional decisions. The platform decides; nothing can be bought or skipped.</p>
                            <ol className="mt-6 space-y-0">
                                {RANKS.map((r, i) => (
                                    <li key={r} className="relative flex items-center gap-4 py-2.5 pl-8">
                                        <span className="absolute left-[7px] top-0 h-full w-px bg-line" aria-hidden="true" />
                                        <span className="absolute left-0 h-4 w-4 rounded-full border-2 border-cyan bg-ink" style={{ opacity: 0.45 + i * 0.11 }} aria-hidden="true" />
                                        <span className={i === 0 ? 'font-semibold' : 'text-muted'}>{r}</span>
                                    </li>
                                ))}
                            </ol>
                        </Reveal>
                    </div>
                </section>

                {/* TRUST */}
                <section className="mx-auto max-w-6xl px-4 py-20">
                    <div className="grid gap-5 md:grid-cols-3">
                        {[
                            ['Server-validated', 'Scores, certificates and promotions are decided by the platform. Clients can display them but never award them.'],
                            ['Safe by design', 'All practice runs against fictional data in a sandbox. Nothing executes on your machine or reaches a real system.'],
                            ['Honest credentials', app.disclaimer],
                        ].map(([t, d], i) => <Reveal key={t} delay={i * 90} className="rounded-xl border border-line bg-panel p-6"><h3 className="font-semibold text-cyan">{t}</h3><p className="mt-2 text-sm leading-relaxed text-muted">{d}</p></Reveal>)}
                    </div>
                </section>

                {/* VERIFY */}
                <section id="verify" className="border-t border-line bg-panel/50">
                    <div className="mx-auto max-w-2xl px-4 py-16">
                        <Reveal><h2 className="text-2xl font-semibold">Verify a certificate</h2><p className="mt-2 text-sm text-muted">Every certificate is digitally signed and has a unique ID. Paste one to check that it is genuine and still valid.</p></Reveal>
                        <div className="mt-6 rounded-xl border border-line bg-panel p-5"><VerifyBox /></div>
                    </div>
                </section>
            </SiteLayout>
        </>
    );
}
