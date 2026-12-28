import { useForm } from '@inertiajs/react';
import AdminLayout from '../../Components/AdminLayout';
import Field from '../../Components/Field';

const LABELS = {
    users: 'Accounts', verified_users: 'Verified emails', certificates_active: 'Active certificates', certificates_revoked: 'Revoked certificates',
    open_reports: 'Open reports', published_courses: 'Published courses',
};

export default function Index({ stats }) {
    const { data, setData, post, processing, errors, reset } = useForm({ title: '', body: '' });
    return (
        <AdminLayout title="Overview">
            <dl className="mt-6 grid grid-cols-2 gap-3 sm:grid-cols-3">
                {Object.entries(stats).map(([k, v]) => (
                    <div key={k} className="rounded-lg border border-line bg-panel p-4"><dt className="text-xs text-muted">{LABELS[k] ?? k}</dt><dd className="mt-1 font-mono text-2xl">{v}</dd></div>
                ))}
            </dl>
            <form onSubmit={(e) => { e.preventDefault(); if (window.confirm('Send this notice to every account?')) post('/admin/broadcast', { onSuccess: () => reset() }); }} className="mt-10 space-y-3 rounded-lg border border-line bg-panel p-5">
                <h2 className="font-semibold">Send a notice to everyone</h2>
                <Field id="title" label="Title" value={data.title} onChange={(e) => setData('title', e.target.value)} error={errors.title} maxLength={160} />
                <Field id="body" label="Message" value={data.body} onChange={(e) => setData('body', e.target.value)} error={errors.body} maxLength={500} />
                <button type="submit" disabled={processing} className="rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink disabled:opacity-50">Send</button>
            </form>
        </AdminLayout>
    );
}
