import { Head, Link, useForm } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import Field from '../../Components/Field';
import Flash from '../../Components/Flash';
import Pager from '../../Components/Pager';

export default function Index({ topics, can_post }) {
    const { data, setData, post, processing, errors, reset } = useForm({ title: '', body: '' });
    return (
        <SiteLayout>
            <Head title="Community" />
            <section className="mx-auto max-w-3xl px-4 py-12">
                <h1 className="text-2xl font-semibold">Community</h1>
                <p className="mt-2 text-sm text-muted">Plain-text discussion. Be kind, keep it legal, and never share real credentials or attack real systems. Moderators can hide posts.</p>
                <Flash />
                {can_post ? (
                    <form onSubmit={(e) => { e.preventDefault(); post('/community', { onSuccess: () => reset() }); }} className="mt-6 space-y-3 rounded-lg border border-line bg-panel p-5">
                        <Field id="title" label="New topic" value={data.title} onChange={(e) => setData('title', e.target.value)} error={errors.title} maxLength={120} />
                        <div>
                            <label htmlFor="body" className="block text-sm font-medium">Message</label>
                            <textarea id="body" rows={4} maxLength={2000} value={data.body} onChange={(e) => setData('body', e.target.value)} className="mt-1 w-full rounded-md border border-line bg-ink px-3 py-2 text-sm" />
                            {errors.body && <p role="alert" className="text-xs text-bad">{errors.body}</p>}
                        </div>
                        <button type="submit" disabled={processing} className="rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink disabled:opacity-50">Post topic</button>
                    </form>
                ) : <p className="mt-6 rounded-md border border-warn/40 px-3 py-2 text-sm text-warn">Verify your email address to post. You can read everything.</p>}
                <ul className="mt-8 space-y-3">
                    {topics.data.map((t) => (
                        <li key={t.id} className="rounded-lg border border-line bg-panel p-4">
                            <Link href={`/community/${t.id}`} className="font-medium text-cyan hover:underline">{t.title}</Link>
                            <p className="mt-1 text-xs text-muted">{t.author} · {new Date(t.created_at).toLocaleDateString()} · {t.reply_count} replies</p>
                        </li>
                    ))}
                    {topics.data.length === 0 && <li className="text-muted">No topics yet. Start the first one.</li>}
                </ul>
                <Pager meta={topics.meta} />
            </section>
        </SiteLayout>
    );
}
