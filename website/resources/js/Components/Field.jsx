export default function Field({ id, label, error, hint, ...props }) {
    return (
        <div>
            <label htmlFor={id} className="block text-sm font-medium">{label}</label>
            <input id={id} name={id} aria-invalid={error ? 'true' : undefined} aria-describedby={error ? `${id}-err` : hint ? `${id}-hint` : undefined}
                className="mt-1 w-full rounded-md border border-line bg-ink px-3 py-2 text-sm placeholder:text-muted/60" {...props} />
            {hint && !error && <p id={`${id}-hint`} className="mt-1 text-xs text-muted">{hint}</p>}
            {error && <p id={`${id}-err`} role="alert" className="mt-1 text-xs text-bad">{error}</p>}
        </div>
    );
}
