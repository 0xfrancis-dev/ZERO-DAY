import { Head, Link, useForm, usePage } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import Field from '../../Components/Field';

export default function ForgotPassword() {
    const { flash } = usePage().props;
    const { data, setData, post, processing, errors } = useForm({ email: '' });
    const submit = (e) => { e.preventDefault(); post('/forgot-password', { preserveScroll: true }); };
    return (
        <SiteLayout>
            <Head title="Reset your password" />
            <section className="mx-auto max-w-md px-4 py-14">
                <h1 className="text-2xl font-semibold">Reset your password</h1>
                <p className="mt-2 text-sm text-muted">Enter your account email and we will send a link to choose a new password.</p>
                {flash.status && <p role="status" className="mt-4 rounded-md border border-ok/40 px-3 py-2 text-sm text-ok">{flash.status}</p>}
                <form onSubmit={submit} className="mt-6 space-y-4 rounded-lg border border-line bg-panel p-5" noValidate>
                    <Field id="email" label="Email" type="email" autoComplete="email" value={data.email} onChange={(e) => setData('email', e.target.value)} error={errors.email} required />
                    <button type="submit" disabled={processing} className="w-full rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink hover:bg-cyan/90 disabled:opacity-50">{processing ? 'Sending…' : 'Send reset link'}</button>
                </form>
                <p className="mt-4 text-sm text-muted"><Link href="/login" className="text-cyan hover:underline">Back to sign in</Link></p>
            </section>
        </SiteLayout>
    );
}
