import { Head, Link, useForm } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import Field from '../../Components/Field';
import SocialButtons from '../../Components/Social';

export default function Register({ providers = [] }) {
    const { data, setData, post, processing, errors, reset } = useForm({ name: '', email: '', password: '', password_confirmation: '' });
    const submit = (e) => { e.preventDefault(); post('/register', { onFinish: () => reset('password', 'password_confirmation') }); };
    return (
        <SiteLayout>
            <Head title="Create account" />
            <section className="mx-auto max-w-md px-4 py-14">
                <h1 className="text-2xl font-semibold">Create your account</h1>
                <p className="mt-2 text-sm text-muted">One account for the Academy, the mobile app and the game.</p>
                <form onSubmit={submit} className="mt-6 space-y-4 rounded-lg border border-line bg-panel p-5" noValidate>
                    <Field id="name" label="Display name" autoComplete="name" value={data.name} onChange={(e) => setData('name', e.target.value)} error={errors.name} required />
                    <Field id="email" label="Email" type="email" autoComplete="email" value={data.email} onChange={(e) => setData('email', e.target.value)} error={errors.email} required />
                    <Field id="password" label="Password" type="password" autoComplete="new-password" hint="At least 10 characters, with letters and numbers." value={data.password} onChange={(e) => setData('password', e.target.value)} error={errors.password} required />
                    <Field id="password_confirmation" label="Confirm password" type="password" autoComplete="new-password" value={data.password_confirmation} onChange={(e) => setData('password_confirmation', e.target.value)} error={errors.password_confirmation} required />
                    <button type="submit" disabled={processing} className="w-full rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink hover:bg-cyan/90 disabled:opacity-50">
                        {processing ? 'Creating account…' : 'Create account'}
                    </button>
                </form>
                <SocialButtons providers={providers} />
                <p className="mt-4 text-sm text-muted">Already registered? <Link href="/login" className="text-cyan hover:underline">Sign in</Link></p>
            </section>
        </SiteLayout>
    );
}
