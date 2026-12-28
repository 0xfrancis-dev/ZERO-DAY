import { usePage } from '@inertiajs/react';

/** Honest banner shown while Academy content has not been reviewed by a qualified person. */
export function ReviewNotice() {
    const { app } = usePage().props;
    if (app.content_reviewed) return null;
    return (
        <p role="note" className="rounded-md border border-warn/40 px-3 py-2 text-sm text-warn">
            Draft content: these lessons and questions are still waiting for review by a qualified person and may change.
        </p>
    );
}

export function ErrorNotice({ message }) {
    if (!message) return null;
    return <p role="alert" className="rounded-md border border-bad/40 px-3 py-2 text-sm text-bad">{message}</p>;
}

export function ProgressBar({ percent, label }) {
    return (
        <div>
            <div className="h-2 overflow-hidden rounded-full bg-panel-2" role="progressbar" aria-valuenow={percent} aria-valuemin={0} aria-valuemax={100} aria-label={label}>
                <div className="h-full bg-cyan" style={{ width: `${percent}%` }} />
            </div>
        </div>
    );
}
