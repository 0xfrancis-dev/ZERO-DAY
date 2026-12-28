import { router } from '@inertiajs/react';
import AdminLayout from '../../Components/AdminLayout';

export default function Courses({ courses, content_reviewed }) {
    const set = (key, published) => router.put(`/admin/courses/${key}/published`, { published }, { preserveScroll: true });
    return (
        <AdminLayout title="Courses">
            {!content_reviewed && <p role="note" className="mt-4 rounded-md border border-warn/40 px-3 py-2 text-sm text-warn">Content is still marked as draft (ZERODAY_CONTENT_REVIEWED is off). Publish only what a qualified reviewer has approved.</p>}
            <ul className="mt-6 space-y-2">
                {courses.map((c) => (
                    <li key={c.key} className="flex items-center justify-between rounded-lg border border-line bg-panel p-4">
                        <div><p className="font-medium">{c.title}</p><p className="font-mono text-xs text-muted">{c.key} · {c.difficulty}</p></div>
                        <button type="button" onClick={() => set(c.key, !c.published)} className={`rounded border px-3 py-1 text-xs ${c.published ? 'border-warn/50 text-warn' : 'border-ok/50 text-ok'}`}>{c.published ? 'Unpublish' : 'Publish'}</button>
                    </li>
                ))}
            </ul>
        </AdminLayout>
    );
}
