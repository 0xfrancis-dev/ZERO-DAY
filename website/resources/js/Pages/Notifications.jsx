import { Head, router } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';
import Pager from '../Components/Pager';

export default function Notifications({ notifications }) {
    return (
        <SiteLayout>
            <Head title="Notifications" />
            <section className="mx-auto max-w-2xl px-4 py-12">
                <div className="flex items-center justify-between">
                    <h1 className="text-2xl font-semibold">Notifications</h1>
                    <button type="button" className="text-sm text-cyan underline" onClick={() => router.post('/notifications/read-all', {}, { preserveScroll: true })}>Mark all read</button>
                </div>
                {notifications.data.length === 0 ? <p className="mt-8 text-muted">Nothing yet. Certificates, achievements and promotions will appear here.</p> : (
                    <ul className="mt-6 space-y-3">
                        {notifications.data.map((n) => (
                            <li key={n.id} className={`rounded-lg border p-4 ${n.read ? 'border-line bg-panel' : 'border-cyan/40 bg-panel-2'}`}>
                                <p className="font-medium">{n.title}</p>
                                {n.body && <p className="mt-1 text-sm text-muted">{n.body}</p>}
                                <div className="mt-2 flex items-center justify-between text-xs text-muted">
                                    <time dateTime={n.created_at}>{new Date(n.created_at).toLocaleString()}</time>
                                    {!n.read && <button type="button" className="text-cyan underline" onClick={() => router.post(`/notifications/${n.id}/read`, {}, { preserveScroll: true })}>Mark read</button>}
                                </div>
                            </li>
                        ))}
                    </ul>
                )}
                <Pager meta={notifications.meta} />
            </section>
        </SiteLayout>
    );
}
