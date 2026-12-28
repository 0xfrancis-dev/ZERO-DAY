import { Head, Link, usePage } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';

const TONE = { active: 'text-ok', revoked: 'text-bad', superseded: 'text-warn' };

export default function Certificates({ certificates }) {
    const { app } = usePage().props;
    return (
        <SiteLayout>
            <Head title="Certificates" />
            <section className="mx-auto max-w-3xl px-4 py-12">
                <h1 className="text-2xl font-semibold">Your certificates</h1>
                <p className="mt-2 text-sm text-muted">{app.disclaimer}</p>
                {certificates.length === 0 ? (
                    <p className="mt-8 text-muted">You have not earned a certificate yet. Finish a programme and pass its final assessment to earn one. <Link className="text-cyan underline" href="/academy">Browse programmes</Link></p>
                ) : (
                    <ul className="mt-8 space-y-4">
                        {certificates.map((c) => (
                            <li key={c.id} className="rounded-lg border border-line bg-panel p-5">
                                <p className="font-semibold">{c.programme} <span className={`ml-2 font-mono text-xs uppercase ${TONE[c.status] ?? 'text-muted'}`}>{c.status === 'active' ? 'valid' : c.status}</span></p>
                                <p className="mt-1 font-mono text-xs text-muted">{c.id} · issued {c.issued_at} · version {c.version}</p>
                                <p className="mt-2 text-sm text-muted">Skills: {c.skills.join(', ')}</p>
                                <div className="mt-3 flex gap-4 text-sm">
                                    <Link href={`/verify/${c.id}`} className="text-cyan underline">Public verification page</Link>
                                    {c.status === 'active' && <a href={`/certificates/${c.id}/pdf`} className="text-cyan underline">Download PDF</a>}
                                </div>
                            </li>
                        ))}
                    </ul>
                )}
            </section>
        </SiteLayout>
    );
}
