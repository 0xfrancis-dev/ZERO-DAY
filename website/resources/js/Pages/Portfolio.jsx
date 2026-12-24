import { Head, Link } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';

export default function Portfolio({ portfolio: p }) {
    return (
        <SiteLayout>
            <Head title={`${p.name} - portfolio`} />
            <section className="mx-auto max-w-3xl px-4 py-12">
                <p className="font-mono text-xs uppercase tracking-widest text-cyan-dim">ZERO//DAY learner portfolio</p>
                <h1 className="mt-1 text-2xl font-semibold">{p.name}</h1>
                {p.country_code && <p className="text-sm text-muted">{p.country_code}</p>}
                {p.bio && <p className="mt-3 max-w-2xl whitespace-pre-line text-sm">{p.bio}</p>}

                <h2 className="mt-8 text-lg font-semibold">Certificates</h2>
                {p.certificates.length === 0 ? <p className="mt-2 text-sm text-muted">No certificates yet.</p> : (
                    <ul className="mt-3 space-y-3">
                        {p.certificates.map((c) => (
                            <li key={c.id} className="rounded-lg border border-line bg-panel p-4">
                                <p className="font-medium">{c.programme}</p>
                                <p className="mt-1 text-xs text-muted">Issued {c.issued_at} · {c.skills.join(', ')}</p>
                                <Link href={`/verify/${c.id}`} className="mt-2 inline-block text-sm text-cyan underline">Verify this certificate</Link>
                            </li>
                        ))}
                    </ul>
                )}

                {p.completed_programmes.length > 0 && (<><h2 className="mt-8 text-lg font-semibold">Completed programmes</h2>
                    <ul className="mt-2 list-disc space-y-1 pl-6 text-sm">{p.completed_programmes.map((t) => <li key={t}>{t}</li>)}</ul></>)}

                {p.achievements.length > 0 && (<><h2 className="mt-8 text-lg font-semibold">Achievements</h2>
                    <ul className="mt-2 grid gap-2 sm:grid-cols-2">{p.achievements.map((a) => <li key={a.key} className="rounded-md border border-line px-3 py-2 text-sm">{a.title} <span className="text-xs text-muted">· {a.awarded_at}</span></li>)}</ul></>)}

                <p className="mt-10 text-xs text-muted">{p.disclaimer}</p>
            </section>
        </SiteLayout>
    );
}
