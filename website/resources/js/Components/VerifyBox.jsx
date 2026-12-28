import { useEffect, useState } from 'react';

const STATUS = {
    valid: { label: 'Valid', tone: 'text-ok border-ok/40' },
    revoked: { label: 'Revoked', tone: 'text-bad border-bad/40' },
    superseded: { label: 'Superseded by a newer version', tone: 'text-warn border-warn/40' },
    tampered: { label: 'Record failed its integrity check', tone: 'text-bad border-bad/40' },
    unknown: { label: 'No certificate found with that ID', tone: 'text-warn border-warn/40' },
};

/** Public certificate check against GET /api/v1/certificates/verify/{publicId}. Handles idle, loading, result, not-found, rate-limit and network failure. */
export default function VerifyBox({ initialId = '', autoRun = false }) {
    const [id, setId] = useState(initialId);
    const [state, setState] = useState({ phase: 'idle' });

    async function check(raw) {
        const value = raw.trim().toUpperCase();
        if (!value) return;
        setState({ phase: 'loading' });
        try {
            const res = await fetch(`/api/v1/certificates/verify/${encodeURIComponent(value)}`, { headers: { Accept: 'application/json' } });
            if (res.status === 429) return setState({ phase: 'error', message: 'Too many checks. Please wait a minute and try again.' });
            if (res.status !== 200 && res.status !== 404) return setState({ phase: 'error', message: 'The verification service had a problem. Please try again later.' });
            setState({ phase: 'result', body: await res.json() });
        } catch {
            setState({ phase: 'error', message: 'Could not reach the verification service. Check your connection and try again.' });
        }
    }

    const submit = (e) => { e.preventDefault(); check(id); };
    useEffect(() => { if (autoRun && initialId) check(initialId); }, []); // eslint-disable-line react-hooks/exhaustive-deps

    const body = state.phase === 'result' ? state.body : null;
    const status = body ? STATUS[body.status] ?? STATUS.unknown : null;
    const cert = body?.certificate;

    return (
        <form onSubmit={submit} className="space-y-4" aria-describedby="verify-help">
            <label htmlFor="cert-id" className="block text-sm font-medium">Certificate ID</label>
            <div className="flex flex-col gap-3 sm:flex-row">
                <input
                    id="cert-id" value={id} onChange={(e) => setId(e.target.value)} placeholder="ZD-XXXX-XXXX-XXXX-XXXX"
                    autoComplete="off" spellCheck="false" maxLength={40}
                    className="min-w-0 flex-1 rounded-md border border-line bg-ink px-3 py-2 font-mono text-sm tracking-wide placeholder:text-muted/60"
                />
                <button type="submit" disabled={state.phase === 'loading' || !id.trim()}
                    className="rounded-md bg-cyan px-5 py-2 text-sm font-semibold text-ink transition hover:bg-cyan/90 disabled:cursor-not-allowed disabled:opacity-50">
                    {state.phase === 'loading' ? 'Checking…' : 'Verify'}
                </button>
            </div>
            <p id="verify-help" className="text-xs text-muted">Only the minimum information needed to confirm authenticity is shown.</p>

            <div aria-live="polite">
                {state.phase === 'error' && <p role="alert" className="rounded-md border border-bad/40 p-3 text-sm text-bad">{state.message}</p>}
                {status && (
                    <div className={`rounded-md border p-4 text-sm ${status.tone}`}>
                        <p className="font-mono text-xs uppercase tracking-widest">{status.label}</p>
                        {cert && (
                            <dl className="mt-3 grid grid-cols-[auto_1fr] gap-x-4 gap-y-1 text-text">
                                <dt className="text-muted">Programme</dt><dd>{cert.programme}</dd>
                                <dt className="text-muted">Holder</dt><dd>{cert.holder}</dd>
                                <dt className="text-muted">Issued</dt><dd>{cert.issued_at}</dd>
                                <dt className="text-muted">Issuer</dt><dd>{cert.issuer}</dd>
                            </dl>
                        )}
                        <p className="mt-3 text-xs text-muted">{body.disclaimer}</p>
                    </div>
                )}
            </div>
        </form>
    );
}
