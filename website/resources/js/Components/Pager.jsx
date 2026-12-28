import { router } from '@inertiajs/react';

/** Previous/next for the {data, meta} pagination envelope. */
export default function Pager({ meta, only }) {
    if (!meta || meta.last_page <= 1) return null;
    const go = (page) => router.get(window.location.pathname, { ...Object.fromEntries(new URLSearchParams(window.location.search)), page }, { preserveScroll: true, only });
    return (
        <nav aria-label="Pages" className="mt-6 flex items-center justify-between text-sm">
            <button type="button" disabled={meta.page <= 1} onClick={() => go(meta.page - 1)} className="rounded border border-line px-3 py-1 disabled:opacity-40">Previous</button>
            <span className="text-muted">Page {meta.page} of {meta.last_page}</span>
            <button type="button" disabled={meta.page >= meta.last_page} onClick={() => go(meta.page + 1)} className="rounded border border-line px-3 py-1 disabled:opacity-40">Next</button>
        </nav>
    );
}
