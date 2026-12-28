import { Head, Link, useForm, usePage } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import { ErrorNotice, ReviewNotice } from '../../Components/Notice';

export default function Assessment({ assessment, course, attempts_used: used, passed_before: passedBefore }) {
    const { errors, flash } = usePage().props;
    const { data, setData, post, processing } = useForm({ answers: {} });
    const result = flash.result;
    const setAnswer = (id, value) => setData('answers', { ...data.answers, [id]: value });
    const toggle = (id, idx) => {
        const cur = data.answers[id] ?? [];
        setAnswer(id, cur.includes(idx) ? cur.filter((v) => v !== idx) : [...cur, idx]);
    };
    const answered = assessment.questions.filter((q) => data.answers[q.id] !== undefined && data.answers[q.id] !== '' && !(Array.isArray(data.answers[q.id]) && data.answers[q.id].length === 0)).length;
    const unlimited = assessment.max_attempts === 0;
    const out = !unlimited && used >= assessment.max_attempts;

    const submit = (e) => { e.preventDefault(); post(`/academy/assessments/${assessment.key}`, { preserveScroll: true, onSuccess: () => window.scrollTo({ top: 0 }) }); };

    return (
        <SiteLayout>
            <Head title={assessment.title} />
            <section className="mx-auto max-w-2xl px-4 py-12">
                <Link href={`/academy/${course.key}`} className="text-sm text-muted hover:text-cyan">← {course.title}</Link>
                <h1 className="mt-3 text-2xl font-semibold">{assessment.title}</h1>
                <p className="mt-2 text-sm text-muted">Pass mark {assessment.pass_percent} percent. {unlimited ? 'Unlimited attempts.' : `Attempt ${Math.min(used + 1, assessment.max_attempts)} of ${assessment.max_attempts} (${used} used).`} Answers are checked by the platform; correct answers are not shown.</p>
                <div className="mt-4 space-y-3"><ReviewNotice /><ErrorNotice message={errors.assessment} />
                    {passedBefore && <p role="status" className="text-sm text-ok">You have already passed this assessment.</p>}</div>

                {result && (
                    <div role="status" className={`mt-6 rounded-lg border p-4 ${result.passed ? 'border-ok/40' : 'border-warn/40'}`}>
                        <p className={`font-semibold ${result.passed ? 'text-ok' : 'text-warn'}`}>{result.passed ? 'Passed' : 'Not passed yet'}: {result.score_percent} percent</p>
                        <p className="mt-1 text-sm text-muted">{result.passed ? 'Well done.' : `You need ${result.pass_percent} percent. Review the lessons and try again.`}</p>
                        {result.certificate && <p className="mt-2 text-sm">Certificate issued: <span className="font-mono">{result.certificate.id}</span>. <Link className="text-cyan underline" href="/certificates">View certificates</Link></p>}
                        {result.passed && !result.certificate && <p className="mt-2 text-sm"><Link className="text-cyan underline" href={`/academy/${course.key}`}>Back to the course</Link></p>}
                    </div>
                )}

                {!out && (
                    <form onSubmit={submit} className="mt-8 space-y-6">
                        {assessment.questions.map((q, n) => (
                            <fieldset key={q.id} className="rounded-lg border border-line bg-panel p-4">
                                <legend className="px-1 text-sm font-medium">{n + 1}. {q.prompt}</legend>
                                <div className="mt-2 space-y-2 text-sm">
                                    {q.type === 'single' && q.options.map((o, i) => (
                                        <label key={i} className="flex items-start gap-2"><input type="radio" name={`q${q.id}`} checked={data.answers[q.id] === String(i)} onChange={() => setAnswer(q.id, String(i))} /><span>{o}</span></label>
                                    ))}
                                    {q.type === 'multi' && <p className="text-xs text-muted">Select all that apply.</p>}
                                    {q.type === 'multi' && q.options.map((o, i) => (
                                        <label key={i} className="flex items-start gap-2"><input type="checkbox" checked={(data.answers[q.id] ?? []).includes(String(i))} onChange={() => toggle(q.id, String(i))} /><span>{o}</span></label>
                                    ))}
                                    {q.type === 'truefalse' && ['true', 'false'].map((v) => (
                                        <label key={v} className="flex items-start gap-2"><input type="radio" name={`q${q.id}`} checked={data.answers[q.id] === v} onChange={() => setAnswer(q.id, v)} /><span>{v === 'true' ? 'True' : 'False'}</span></label>
                                    ))}
                                    {q.type === 'short' && <input type="text" aria-label={`Answer to question ${n + 1}`} maxLength={200} value={data.answers[q.id] ?? ''} onChange={(e) => setAnswer(q.id, e.target.value)} className="w-full rounded-md border border-line bg-ink px-3 py-2" />}
                                </div>
                            </fieldset>
                        ))}
                        <div className="flex items-center gap-4">
                            <button type="submit" disabled={processing} className="rounded-md bg-cyan px-5 py-2 text-sm font-semibold text-ink hover:bg-cyan/90 disabled:opacity-50">{processing ? 'Submitting…' : 'Submit answers'}</button>
                            <p className="text-xs text-muted">{answered} of {assessment.questions.length} answered. Unanswered questions score zero.</p>
                        </div>
                    </form>
                )}
                {out && <p className="mt-8 text-sm text-warn">You have used all attempts for this assessment.</p>}
            </section>
        </SiteLayout>
    );
}
