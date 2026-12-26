import { usePage } from '@inertiajs/react';

/** Shows the success message and any rule refusal (errors.message) returned by the server. */
export default function Flash() {
    const { flash, errors } = usePage().props;
    return (
        <>
            {flash?.status && <p role="status" className="mt-4 rounded-md border border-ok/40 px-3 py-2 text-sm text-ok">{flash.status}</p>}
            {errors?.message && <p role="alert" className="mt-4 rounded-md border border-bad/40 px-3 py-2 text-sm text-bad">{errors.message}</p>}
        </>
    );
}
