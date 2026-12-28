import { Head, Link } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import { ProgressBar, ReviewNotice } from '../../Components/Notice';

export default function Index({ courses }) {
    return (
        <SiteLayout>
            <Head title="Academy" />
            <section className="mx-auto max-w-5xl px-4 py-12">
                <h1 className="text-2xl font-semibold">ZERO//DAY Academy</h1>
                <p className="mt-2 max-w-2xl text-sm text-muted">Programmes you can study at your own pace. Progress is recorded by the platform and follows your account into the mobile app.</p>
                <div className="mt-4"><ReviewNotice /></div>
                {courses.length === 0 ? (
                    <p className="mt-8 text-muted">No programmes are published yet.</p>
                ) : (
                    <div className="mt-8 grid gap-4 md:grid-cols-2">
                        {courses.map((c) => (
                            <article key={c.key} className="flex flex-col rounded-lg border border-line bg-panel p-5">
                                <p className="font-mono text-xs uppercase tracking-widest text-cyan-dim">{c.difficulty}</p>
                                <h2 className="mt-1 text-lg font-semibold">{c.title}</h2>
                                <p className="mt-2 text-sm text-muted">{c.description}</p>
                                <p className="mt-3 text-xs text-muted">{c.lesson_count} lessons · about {Math.round(c.minutes / 60 * 10) / 10} hours</p>
                                {c.progress && (
                                    <div className="mt-3">
                                        <ProgressBar percent={c.progress.percent} label={`${c.title} progress`} />
                                        <p className="mt-1 text-xs text-muted">{c.progress.required_done} of {c.progress.required_total} required lessons{c.enrollment_status === 'completed' ? ' · course completed' : ''}</p>
                                    </div>
                                )}
                                <Link href={`/academy/${c.key}`} className="mt-4 self-start rounded-md border border-cyan/50 px-4 py-2 text-sm text-cyan hover:bg-cyan/10">
                                    {c.enrollment_status === 'active' || c.enrollment_status === 'completed' ? 'Continue' : 'View programme'}
                                </Link>
                            </article>
                        ))}
                    </div>
                )}
            </section>
        </SiteLayout>
    );
}
