import { Head, Link, useForm } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import Field from '../../Components/Field';

export default function ResetPassword({ token, email }) {
    const { data, setData, post, processing, errors, reset } = useForm({ token, email, password: '', password_confirmation: '' });
    const submit = (e) => { e.preventDefault(); post('/reset-password', { onFinish: () => reset('password', 'password_confirmation') }); };
    return (
        <SiteLayout>
            <Head title="Choose a new password" />
            <section className="mx-auto max-w-md px-4 py-14">
                <h1 className="text-2xl font-semibold">Choose a new password</h1>
                <form onSubmit={submit} className="mt-6 space-y-4 rounded-lg border border-line bg-panel p-5" noValidate>
                    <Field id="email" label="Email" type="email" autoComplete="email" value={data.email} onChange={(e) => setData('email', e.target.value)} error={errors.email} required />
                    <Field id="password" label="New password" type="password" autoComplete="new-password" hint="At least 10 characters, with letters and numbers." value={data.password} onChange={(e) => setData('password', e.target.value)} error={errors.password} required />
                    <Field id="password_confirmation" label="Confirm new password" type="password" autoComplete="new-password" value={data.password_confirmation} onChange={(e) => setData('password_confirmation', e.target.value)} error={errors.password_confirmation} required />
                    <button type="submit" disabled={processing} className="w-full rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink hover:bg-cyan/90 disabled:opacity-50">{processing ? 'Saving…' : 'Change password'}</button>
                </form>
                <p className="mt-4 text-sm text-muted"><Link href="/forgot-password" className="text-cyan hover:underline">Request a new link</Link></p>
            </section>
        </SiteLayout>
    );
}
