import { Head, Link, usePage } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';
import { ProgressBar } from '../Components/Notice';

const STATUS_TONE = { active: 'text-ok', revoked: 'text-bad', superseded: 'text-warn' };

export default function Dashboard({ certificates, courses, enrollments, achievements }) {
    const { auth, app } = usePage().props;
    return (
        <SiteLayout>
            <Head title="Dashboard" />
            <section className="mx-auto max-w-5xl px-4 py-12">
                <h1 className="text-2xl font-semibold">Welcome, {auth.user.name}</h1>
                <p className="mt-1 text-sm text-muted">{auth.user.email}</p>

                <section aria-labelledby="learning" className="mt-8 rounded-lg border border-line bg-panel p-5">
                    <h2 id="learning" className="font-semibold">Continue learning</h2>
                    {enrollments.length === 0 ? (
                        <p className="mt-3 text-sm text-muted">You are not enrolled in a programme yet. <Link className="text-cyan underline" href="/academy">Browse the Academy</Link></p>
                    ) : (
                        <ul className="mt-3 space-y-4">
                            {enrollments.map((e) => (
                                <li key={e.course_key}>
                                    <div className="flex items-center justify-between text-sm"><Link className="hover:text-cyan" href={`/academy/${e.course_key}`}>{e.title}</Link><span className="font-mono text-xs text-muted">{e.progress.percent}%</span></div>
                                    <div className="mt-1"><ProgressBar percent={e.progress.percent} label={`${e.title} progress`} /></div>
                                </li>
                            ))}
                        </ul>
                    )}
                </section>

                <section aria-labelledby="ach" className="mt-6 rounded-lg border border-line bg-panel p-5">
                    <h2 id="ach" className="font-semibold">Achievements</h2>
                    <ul className="mt-3 grid gap-2 sm:grid-cols-2">
                        {achievements.map((a) => (
                            <li key={a.key} className={`rounded-md border px-3 py-2 text-sm ${a.awarded_at ? 'border-ok/40' : 'border-line text-muted'}`}>
                                <p className="font-medium">{a.title} {a.awarded_at && <span className="ml-1 text-xs text-ok">earned</span>}</p>
                                <p className="text-xs text-muted">{a.description}</p>
                            </li>
                        ))}
                    </ul>
                </section>

                <div className="mt-6 grid gap-6 md:grid-cols-2">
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
                                    <li key={c.key} className="flex items-center justify-between py-2"><Link className="hover:text-cyan" href={`/academy/${c.key}`}>{c.title}</Link><span className="font-mono text-xs uppercase text-muted">{c.difficulty}</span></li>
                                ))}
                            </ul>
                        )}
                        <p className="mt-4 text-xs text-muted">Open a programme from the Academy to enrol and start learning.</p>
                    </section>
                </div>
            </section>
        </SiteLayout>
    );
}
