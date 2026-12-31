import { router, useForm } from '@inertiajs/react';
import { useState } from 'react';
import AdminLayout from '../../Components/AdminLayout';

const SOURCE = { database: 'saved here', env: 'from .env file', none: 'not set' };

function Row({ s, draft, setDraft }) {
    const changed = Object.prototype.hasOwnProperty.call(draft, s.key);
    const value = changed ? draft[s.key] : (s.secret ? '' : s.value ?? '');
    return (
        <div className="grid gap-1 sm:grid-cols-[14rem_1fr] sm:items-start sm:gap-4">
            <div>
                <label htmlFor={s.key} className="text-sm font-medium">{s.label}</label>
                <p className={`text-xs ${s.configured ? 'text-ok' : 'text-muted'}`}>{s.configured ? `● ${SOURCE[s.source]}` : '○ not set'}</p>
            </div>
            <div>
                <input id={s.key} type={s.secret ? 'password' : 'text'} autoComplete="off" spellCheck={false} value={value}
                    placeholder={s.secret && s.configured ? `${s.hint} (leave blank to keep)` : ''}
                    onChange={(e) => setDraft((d) => ({ ...d, [s.key]: e.target.value }))}
                    className="w-full rounded-md border border-line bg-ink px-3 py-2 font-mono text-sm" />
                <p className="mt-1 text-xs text-muted">{s.help}</p>
                {s.source === 'database' && (
                    <button type="button" className="mt-1 text-xs text-bad underline" onClick={() => router.put('/admin/integrations', { values: { [s.key]: '' } }, { preserveScroll: true })}>Remove saved value</button>
                )}
            </div>
        </div>
    );
}

export default function Integrations({ settings, redirect_uris, mail_driver }) {
    const [draft, setDraft] = useState({});
    const mail = useForm({ to: '' });
    const groups = settings.reduce((m, s) => ({ ...m, [s.group]: [...(m[s.group] ?? []), s] }), {});
    const dirty = Object.keys(draft).length > 0;
    const save = (e) => {
        e.preventDefault();
        router.put('/admin/integrations', { values: draft }, { preserveScroll: true, onSuccess: () => setDraft({}) });
    };
    return (
        <AdminLayout title="Integrations and keys">
            <p className="mt-2 max-w-2xl text-sm text-muted">Keys saved here are encrypted in the database and are never shown again (only whether they are set). A saved value overrides the same value in the <code>.env</code> file. The certificate signing keys, <code>APP_KEY</code> and database settings stay in <code>.env</code> on purpose.</p>
            <form onSubmit={save} className="mt-6 space-y-8">
                {Object.entries(groups).map(([group, rows]) => (
                    <fieldset key={group} className="rounded-lg border border-line bg-panel p-5">
                        <legend className="px-2 text-sm font-semibold text-cyan">{group}</legend>
                        {group === 'Google sign-in' && <p className="mb-4 text-xs text-muted">Authorised redirect URI to enter at Google: <code className="text-text">{redirect_uris.google}</code></p>}
                        {group === 'Facebook sign-in' && <p className="mb-4 text-xs text-muted">Valid OAuth redirect URI to enter at Facebook: <code className="text-text">{redirect_uris.facebook}</code></p>}
                        {group.startsWith('Email') && <p className="mb-4 text-xs text-muted">Email is currently sent via: <strong className="text-text">{mail_driver}</strong>{mail_driver === 'log' ? ' (messages are only written to a log file, nobody receives them)' : ''}.</p>}
                        <div className="space-y-5">{rows.map((s) => <Row key={s.key} s={s} draft={draft} setDraft={setDraft} />)}</div>
                    </fieldset>
                ))}
                <button type="submit" disabled={!dirty} className="rounded-md bg-cyan px-5 py-2 text-sm font-semibold text-ink disabled:opacity-40">Save changes</button>
            </form>
            <form onSubmit={(e) => { e.preventDefault(); mail.post('/admin/integrations/test-mail', { preserveScroll: true }); }} className="mt-10 rounded-lg border border-line bg-panel p-5">
                <h2 className="font-semibold">Send a test email</h2>
                <p className="mt-1 text-xs text-muted">Save your email settings first. This sends a real message so you know verification emails will arrive.</p>
                <div className="mt-3 flex gap-2">
                    <label htmlFor="to" className="sr-only">Send test to</label>
                    <input id="to" type="email" value={mail.data.to} onChange={(e) => mail.setData('to', e.target.value)} placeholder="you@example.com" className="w-full max-w-sm rounded-md border border-line bg-ink px-3 py-2 text-sm" />
                    <button type="submit" disabled={mail.processing} className="rounded-md border border-cyan/50 px-4 text-sm text-cyan">Send test</button>
                </div>
            </form>
        </AdminLayout>
    );
}
