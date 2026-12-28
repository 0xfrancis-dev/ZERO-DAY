import { Head, Link, router, usePage } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import { ErrorNotice, ReviewNotice } from '../../Components/Notice';
import { renderMarkdown } from '../../lib/markdown';

export default function Lesson({ lesson, completed, module, course, previous_key: prev, next_key: next }) {
    const { errors } = usePage().props;
    return (
        <SiteLayout>
            <Head title={lesson.title} />
            <article className="mx-auto max-w-2xl px-4 py-12">
                <Link href={`/academy/${course.key}`} className="text-sm text-muted hover:text-cyan">← {course.title}</Link>
                <p className="mt-4 font-mono text-xs uppercase tracking-widest text-cyan-dim">{module.title} · {lesson.estimated_minutes} min</p>
                <h1 className="mt-1 text-2xl font-semibold">{lesson.title}</h1>
                <div className="mt-3 space-y-3"><ReviewNotice /><ErrorNotice message={errors.academy} /></div>
                <div className="mt-4 text-text">{renderMarkdown(lesson.body)}</div>

                <div className="mt-10 flex flex-wrap items-center justify-between gap-3 border-t border-line pt-6">
                    <div>{prev && <Link href={`/academy/lessons/${prev}`} className="text-sm text-muted hover:text-cyan">← Previous</Link>}</div>
                    <div className="flex items-center gap-3">
                        {completed ? <span className="text-sm text-ok">Completed</span> : null}
                        {!completed && <button type="button" onClick={() => router.post(`/academy/lessons/${lesson.key}/complete`)} className="rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink hover:bg-cyan/90">Mark complete and continue</button>}
                        {completed && next && <Link href={`/academy/lessons/${next}`} className="rounded-md border border-cyan/50 px-4 py-2 text-sm text-cyan hover:bg-cyan/10">Next lesson →</Link>}
                    </div>
                </div>
            </article>
        </SiteLayout>
    );
}
