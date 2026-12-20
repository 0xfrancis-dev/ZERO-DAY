import { Head, usePage } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';

const STATUS_TONE = { active: 'text-ok', revoked: 'text-bad', superseded: 'text-warn' };

export default function Dashboard({ certificates, courses }) {
    const { auth, app } = usePage().props;
    return (
        <SiteLayout>
            <Head title="Dashboard" />
            <section className="mx-auto max-w-5xl px-4 py-12">
                <h1 className="text-2xl font-semibold">Welcome, {auth.user.name}</h1>
                <p className="mt-1 text-sm text-muted">{auth.user.email}</p>

                <div className="mt-8 grid gap-6 md:grid-cols-2">
                    <section aria-labelledby="certs" className="rounded-lg border border-line bg-panel p-5">
                        <h2 id="certs" className="font-semibold">Your certificates</h2>
                        {certificates.length === 0 ? (
                            <p className="mt-3 text-sm text-muted">No certificates yet. They are issued by the platform when you pass a programme assessment.</p>
                        ) : (
                            <ul className="mt-3 divide-y divide-line text-sm">
                                {certificates.map((c) => (
                                    <li key={c.id} className="py-2">
                                        <p>{c.programme} <span className={`ml-1 font-mono text-xs uppercase ${STATUS_TONE[c.status] ?? 'text-muted'}`}>{c.status}</span></p>
                                        <p className="font-mono text-xs text-muted">{c.id} · issued {c.issued_at} · v{c.version}</p>
                                    </li>
                                ))}
                            </ul>
                        )}
                        <p className="mt-4 text-xs text-muted">{app.disclaimer}</p>
                    </section>

                    <section aria-labelledby="progs" className="rounded-lg border border-line bg-panel p-5">
                        <h2 id="progs" className="font-semibold">Academy programmes</h2>
                        {courses.length === 0 ? (
                            <p className="mt-3 text-sm text-muted">No programmes are published yet.</p>
                        ) : (
                            <ul className="mt-3 divide-y divide-line text-sm">
                                {courses.map((c) => (
                                    <li key={c.key} className="flex items-center justify-between py-2"><span>{c.title}</span><span className="font-mono text-xs uppercase text-muted">{c.difficulty}</span></li>
                                ))}
                            </ul>
                        )}
                        <p className="mt-4 text-xs text-muted">Lessons and assessments open in the web Academy in a later stage. The listing above is the real catalogue; content is placeholder.</p>
                    </section>
                </div>
            </section>
        </SiteLayout>
    );
}
