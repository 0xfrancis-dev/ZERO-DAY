import { Head, Link, router, usePage } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import { ErrorNotice, ProgressBar, ReviewNotice } from '../../Components/Notice';

const KIND = { reading: 'Reading', guided_exercise: 'Exercise', knowledge_check: 'Quiz' };
const DOT = { completed: 'bg-ok', in_progress: 'bg-warn', not_started: 'bg-line' };
const LABEL = { completed: 'Completed', in_progress: 'In progress', not_started: 'Not started' };

export default function Course({ outline }) {
    const { errors, flash } = usePage().props;
    const { course, enrollment, progress, modules, final_assessment: final } = outline;
    const learning = enrollment && enrollment.status !== 'withdrawn';

    return (
        <SiteLayout>
            <Head title={course.title} />
            <section className="mx-auto max-w-3xl px-4 py-12">
                <Link href="/academy" className="text-sm text-muted hover:text-cyan">← All programmes</Link>
                <h1 className="mt-3 text-2xl font-semibold">{course.title}</h1>
                <p className="mt-2 text-sm text-muted">{course.description}</p>
                <div className="mt-4 space-y-3"><ReviewNotice /><ErrorNotice message={errors.academy} />{flash.status && <p role="status" className="text-sm text-ok">{flash.status}</p>}</div>

                <div className="mt-6 rounded-lg border border-line bg-panel p-5">
                    {learning ? (
                        <>
                            <ProgressBar percent={progress.percent} label="Course progress" />
                            <p className="mt-2 text-sm text-muted">{progress.required_done} of {progress.required_total} required lessons complete{enrollment.status === 'completed' ? ' · you have completed this course' : ''}.</p>
                            <div className="mt-4 flex flex-wrap items-center gap-3">
                                {progress.next_lesson_key && <Link href={`/academy/lessons/${progress.next_lesson_key}`} className="rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink hover:bg-cyan/90">{progress.required_done === 0 ? 'Start learning' : 'Continue'}</Link>}
                                {enrollment.status === 'active' && <button type="button" onClick={() => { if (confirm('Leave this course? Your progress is kept if you rejoin.')) router.delete(`/academy/${course.key}/enroll`); }} className="text-sm text-muted hover:text-bad">Leave course</button>}
                            </div>
                        </>
                    ) : (
                        <>
                            <p className="text-sm">{enrollment?.status === 'withdrawn' ? 'You left this course. Rejoin to continue where you stopped.' : 'Enrol to open the lessons and track your progress.'}</p>
                            <button type="button" onClick={() => router.post(`/academy/${course.key}/enroll`)} className="mt-4 rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink hover:bg-cyan/90">{enrollment?.status === 'withdrawn' ? 'Rejoin course' : 'Enrol'}</button>
                        </>
                    )}
                </div>

                <ol className="mt-8 space-y-6">
                    {modules.map((m, mi) => (
                        <li key={m.key}>
                            <h2 className="text-lg font-semibold">{mi + 1}. {m.title}</h2>
                            <p className="text-sm text-muted">{m.summary}</p>
                            <ul className="mt-3 divide-y divide-line rounded-lg border border-line bg-panel">
                                {m.lessons.map((l) => {
                                    const href = l.kind === 'knowledge_check' ? `/academy/assessments/${l.assessment_key}` : `/academy/lessons/${l.key}`;
                                    return (
                                        <li key={l.key} className="flex items-center gap-3 px-4 py-3 text-sm">
                                            <span className={`h-2.5 w-2.5 shrink-0 rounded-full ${DOT[l.status]}`} aria-hidden="true" />
                                            <span className="sr-only">{LABEL[l.status]}</span>
                                            {learning ? <Link href={href} className="flex-1 hover:text-cyan">{l.title}</Link> : <span className="flex-1 text-muted">{l.title}</span>}
                                            <span className="shrink-0 font-mono text-xs text-muted">{KIND[l.kind]} · {l.estimated_minutes} min</span>
                                        </li>
                                    );
                                })}
                            </ul>
                        </li>
                    ))}
                </ol>

                {final && (
                    <div className="mt-8 rounded-lg border border-line bg-panel p-5">
                        <h2 className="font-semibold">Final assessment</h2>
                        <p className="mt-1 text-sm text-muted">Pass mark {final.pass_percent} percent, up to {final.max_attempts} attempts. Passing it earns the ZERO//DAY platform certificate for this programme.</p>
                        {final.passed ? <p className="mt-3 text-sm text-ok">You have passed this assessment. See your <Link className="underline" href="/certificates">certificates</Link>.</p>
                            : final.unlocked ? <Link href={`/academy/assessments/${final.key}`} className="mt-3 inline-block rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink hover:bg-cyan/90">Take the final assessment</Link>
                            : <p className="mt-3 text-sm text-warn">{learning ? 'Complete all required lessons to unlock it.' : 'Enrol and complete all required lessons to unlock it.'}</p>}
                    </div>
                )}
            </section>
        </SiteLayout>
    );
}
