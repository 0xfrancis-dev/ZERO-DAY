import { Head, Link } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';
import HeroNetwork from '../Components/HeroNetwork';
import TerminalDemo from '../Components/TerminalDemo';
import Reveal from '../Components/Reveal';
import Monogram from '../Components/Monogram';
import { ACTS, CHARACTERS, ENDINGS, MISSIONS } from '../lib/story';

const FEATURES = [
    ['First-person NEXUS SOC', 'Walk the operations centre, talk to colleagues and work at a real-feeling analyst desk.'],
    ['A terminal that teaches', 'A simulated shell with history, tab completion, beginner hints and advanced workflows. Linux, PowerShell, networking and Python are taught inside it.'],
    ['Evidence over guesses', 'Collect evidence, build a timeline and decide who to accuse. Wrong accusations have consequences.'],
    ['A career, not a score', 'Ranks and fictional salary rise as you complete Academy programmes and perform in missions.'],
];

export default function Game() {
    return (
        <>
            <Head title="The game: Ghost Protocol" />
            <SiteLayout>
                <section className="bg-mesh scanlines relative isolate -mt-[58px] overflow-hidden pt-[58px]">
                    <HeroNetwork className="-z-10 opacity-60" />
                    <div className="mx-auto max-w-6xl px-4 py-24 text-center">
                        <p className="font-mono text-xs uppercase tracking-[0.4em] text-bad">NEXUS Security</p>
                        <h1 className="mt-4 text-5xl font-black leading-none tracking-tight sm:text-7xl"><span className="text-gradient">GHOST</span> PROTOCOL</h1>
                        <p className="mx-auto mt-5 max-w-2xl text-lg text-muted">A first-person cybersecurity thriller. Learn the craft, hunt the intruder, and live with what you prove.</p>
                        <div className="mt-8 flex justify-center gap-3"><Link href="/download" className="rounded-md bg-cyan px-6 py-3 text-sm font-semibold text-ink shadow-lg shadow-cyan/25">Get the game</Link><Link href="/academy" className="rounded-md border border-line px-6 py-3 text-sm font-semibold hover:border-cyan hover:text-cyan">Start in the Academy</Link></div>
                    </div>
                </section>

                <section className="mx-auto grid max-w-6xl gap-5 px-4 py-20 sm:grid-cols-2">
                    {FEATURES.map(([t, d], i) => <Reveal key={t} delay={i * 80} className="card-glow rounded-xl border border-line bg-panel p-6"><h2 className="text-lg font-semibold">{t}</h2><p className="mt-2 text-sm leading-relaxed text-muted">{d}</p></Reveal>)}
                </section>

                <section className="border-y border-line bg-panel/50">
                    <div className="mx-auto grid max-w-6xl items-center gap-10 px-4 py-20 lg:grid-cols-2">
                        <Reveal><h2 className="text-3xl font-bold">Safe by design</h2><p className="mt-3 leading-relaxed text-muted">Every command runs against a fictional, simulated filesystem inside the game. There is no real shell, nothing touches your computer, and no real system is ever targeted. That is what lets beginners experiment without fear.</p></Reveal>
                        <Reveal delay={120}><TerminalDemo /></Reveal>
                    </div>
                </section>

                <section className="mx-auto max-w-6xl px-4 py-20">
                    <Reveal><h2 className="text-3xl font-bold">Three acts</h2></Reveal>
                    <ol className="mt-8 space-y-4">
                        {ACTS.map((a, i) => <Reveal as="li" key={a.n} delay={i * 90} className="flex gap-5 rounded-xl border border-line bg-panel p-6"><span className="font-mono text-4xl font-black text-cyan/40">{a.n}</span><div><h3 className="text-xl font-semibold">{a.title}</h3><p className="mt-1 text-muted">{a.text}</p></div></Reveal>)}
                    </ol>
                </section>

                <section className="border-y border-line bg-panel/50">
                    <div className="mx-auto max-w-6xl px-4 py-20">
                        <Reveal><h2 className="text-3xl font-bold">Who you will meet</h2></Reveal>
                        <ul className="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
                            {CHARACTERS.map((c, i) => <Reveal as="li" key={c.name} delay={i * 70} className="card-glow rounded-xl border border-line bg-ink p-5 text-center"><div className="flex justify-center"><Monogram name={c.name} hue={c.hue} /></div><h3 className="mt-3 font-semibold">{c.name}</h3><p className="text-xs uppercase tracking-wider" style={{ color: c.hue }}>{c.role}</p><p className="mt-2 text-sm text-muted">{c.note}</p></Reveal>)}
                        </ul>
                    </div>
                </section>

                <section className="mx-auto grid max-w-6xl gap-12 px-4 py-20 md:grid-cols-2">
                    <Reveal><h2 className="text-2xl font-bold">Incidents</h2><ol className="mt-5 space-y-2">{MISSIONS.map((m, i) => <li key={m} className="flex gap-4 rounded-lg border border-line bg-panel px-4 py-3"><span className="font-mono text-cyan">M0{i + 1}</span>{m}</li>)}</ol></Reveal>
                    <Reveal delay={120}><h2 className="text-2xl font-bold">Five endings</h2><p className="mt-2 text-sm text-muted">What you prove, who you accuse and how you treat colleagues decide which one you get.</p><ul className="mt-5 space-y-2">{ENDINGS.map((m) => <li key={m} className="rounded-lg border border-line bg-panel px-4 py-3 font-mono text-sm uppercase tracking-wider">{m}</li>)}</ul></Reveal>
                </section>
            </SiteLayout>
        </>
    );
}
