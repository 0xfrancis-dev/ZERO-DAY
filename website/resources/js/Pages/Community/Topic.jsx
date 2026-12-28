import { Head, Link, router, useForm } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import Flash from '../../Components/Flash';

/** Post bodies are plain text: rendered as text with line breaks preserved, never as HTML. */
function Body({ text }) {
    return <p className="mt-2 whitespace-pre-wrap break-words text-sm">{text}</p>;
}

function Report({ id }) {
    const report = () => {
        const reason = window.prompt('Why are you reporting this post?');
        if (reason && reason.trim().length >= 3) router.post(`/community/${id}/report`, { reason: reason.trim() }, { preserveScroll: true });
    };
    return <button type="button" onClick={report} className="text-xs text-muted underline hover:text-bad">Report</button>;
}

export default function Topic({ post, replies, can_post }) {
    const { data, setData, post: send, processing, errors, reset } = useForm({ body: '' });
    return (
        <SiteLayout>
            <Head title={post.title} />
            <section className="mx-auto max-w-3xl px-4 py-12">
                <Link href="/community" className="text-sm text-cyan hover:underline">← All topics</Link>
                <h1 className="mt-3 text-2xl font-semibold">{post.title}</h1>
                <p className="mt-1 text-xs text-muted">{post.author} · {new Date(post.created_at).toLocaleString()}</p>
                <Body text={post.body} />
                <div className="mt-2"><Report id={post.id} /></div>
                <Flash />
                <ul className="mt-8 space-y-3">
                    {replies.map((r) => (
                        <li key={r.id} className="rounded-lg border border-line bg-panel p-4">
                            <p className="text-xs text-muted">{r.author} · {new Date(r.created_at).toLocaleString()}</p>
                            <Body text={r.body} />
                            <div className="mt-2"><Report id={r.id} /></div>
                        </li>
                    ))}
                </ul>
                {can_post ? (
                    <form onSubmit={(e) => { e.preventDefault(); send(`/community/${post.id}/replies`, { onSuccess: () => reset(), preserveScroll: true }); }} className="mt-8 space-y-3">
                        <label htmlFor="reply" className="block text-sm font-medium">Reply</label>
                        <textarea id="reply" rows={3} maxLength={2000} value={data.body} onChange={(e) => setData('body', e.target.value)} className="w-full rounded-md border border-line bg-ink px-3 py-2 text-sm" />
                        {errors.body && <p role="alert" className="text-xs text-bad">{errors.body}</p>}
                        <button type="submit" disabled={processing} className="rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink disabled:opacity-50">Post reply</button>
                    </form>
                ) : <p className="mt-8 text-sm text-warn">Verify your email address to reply.</p>}
            </section>
        </SiteLayout>
    );
}
