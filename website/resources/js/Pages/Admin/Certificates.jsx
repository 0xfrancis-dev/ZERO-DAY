import { router, useForm } from '@inertiajs/react';
import AdminLayout from '../../Components/AdminLayout';
import Pager from '../../Components/Pager';

export default function Certificates({ certificates, q }) {
    const { data, setData } = useForm({ q });
    const revoke = (id) => {
        const reason = window.prompt('Reason for revoking (recorded in the audit log):');
        if (reason && reason.trim().length >= 3) router.post(`/admin/certificates/${id}/revoke`, { reason: reason.trim() }, { preserveScroll: true });
    };
    const reissue = (id) => window.confirm('Reissue? The old certificate becomes superseded.') && router.post(`/admin/certificates/${id}/reissue`, {}, { preserveScroll: true });
    return (
        <AdminLayout title="Certificates">
            <form onSubmit={(e) => { e.preventDefault(); router.get('/admin/certificates', { q: data.q }); }} className="mt-4 flex gap-2">
                <label htmlFor="q" className="sr-only">Search</label>
                <input id="q" value={data.q} onChange={(e) => setData('q', e.target.value)} placeholder="Certificate id, holder or programme" className="w-full max-w-sm rounded-md border border-line bg-ink px-3 py-2 text-sm" />
                <button type="submit" className="rounded-md border border-line px-3 text-sm">Search</button>
            </form>
            <ul className="mt-6 space-y-2">
                {certificates.data.map((c) => (
                    <li key={c.id} className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-line bg-panel p-4">
                        <div><p className="font-medium">{c.programme} <span className="ml-2 font-mono text-xs uppercase text-muted">{c.status}</span></p><p className="font-mono text-xs text-muted">{c.id} · {c.holder} · {c.issued_at} · v{c.version}</p></div>
                        <div className="flex gap-3 text-xs">
                            {c.status === 'active' && <button type="button" className="text-bad underline" onClick={() => revoke(c.id)}>Revoke</button>}
                            {c.status !== 'revoked' && <button type="button" className="text-cyan underline" onClick={() => reissue(c.id)}>Reissue</button>}
                        </div>
                    </li>
                ))}
            </ul>
            <Pager meta={certificates.meta} />
        </AdminLayout>
    );
}
