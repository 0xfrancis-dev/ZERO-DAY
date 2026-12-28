import { router } from '@inertiajs/react';
import AdminLayout from '../../Components/AdminLayout';
import Pager from '../../Components/Pager';

export default function Community({ reports }) {
    const resolve = (id, outcome) => router.post(`/admin/community/reports/${id}/resolve`, { outcome }, { preserveScroll: true });
    return (
        <AdminLayout title="Moderation">
            {reports.data.length === 0 ? <p className="mt-6 text-muted">No open reports.</p> : (
                <ul className="mt-6 space-y-3">
                    {reports.data.map((r) => (
                        <li key={r.id} className="rounded-lg border border-line bg-panel p-4">
                            <p className="text-xs text-muted">Post by {r.post.author} · currently {r.post.status}</p>
                            {r.post.title && <p className="mt-1 font-medium">{r.post.title}</p>}
                            <p className="mt-1 whitespace-pre-wrap break-words text-sm">{r.post.body}</p>
                            <p className="mt-2 text-sm text-warn">Reported: {r.reason}</p>
                            <div className="mt-3 flex gap-3 text-xs">
                                <button type="button" className="text-bad underline" onClick={() => resolve(r.id, 'actioned')}>Hide post</button>
                                <button type="button" className="text-cyan underline" onClick={() => resolve(r.id, 'dismissed')}>Dismiss report</button>
                            </div>
                        </li>
                    ))}
                </ul>
            )}
            <Pager meta={reports.meta} />
        </AdminLayout>
    );
}
