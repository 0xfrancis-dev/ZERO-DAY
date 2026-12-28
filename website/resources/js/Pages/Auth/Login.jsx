import { Head, Link, useForm, usePage } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import Field from '../../Components/Field';
import SocialButtons from '../../Components/Social';

export default function Login({ providers = [] }) {
    const { flash } = usePage().props;
    const { data, setData, post, processing, errors, reset } = useForm({ email: '', password: '', remember: false });
    const submit = (e) => { e.preventDefault(); post('/login', { onFinish: () => reset('password') }); };
    return (
        <SiteLayout>
            <Head title="Sign in" />
            <section className="mx-auto max-w-md px-4 py-14">
                <h1 className="text-2xl font-semibold">Sign in</h1>
                <p className="mt-2 text-sm text-muted">Use the same account you will use in the mobile app and the game.</p>
                {flash.status && <p role="status" className="mt-4 rounded-md border border-ok/40 px-3 py-2 text-sm text-ok">{flash.status}</p>}
                <form onSubmit={submit} className="mt-6 space-y-4 rounded-lg border border-line bg-panel p-5" noValidate>
                    <Field id="email" label="Email" type="email" autoComplete="email" value={data.email} onChange={(e) => setData('email', e.target.value)} error={errors.email} required />
                    <Field id="password" label="Password" type="password" autoComplete="current-password" value={data.password} onChange={(e) => setData('password', e.target.value)} error={errors.password} required />
                    <label className="flex items-center gap-2 text-sm text-muted">
                        <input type="checkbox" checked={data.remember} onChange={(e) => setData('remember', e.target.checked)} /> Keep me signed in on this device
                    </label>
                    <button type="submit" disabled={processing} className="w-full rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink hover:bg-cyan/90 disabled:opacity-50">
                        {processing ? 'Signing in…' : 'Sign in'}
                    </button>
                </form>
                <SocialButtons providers={providers} />
                <p className="mt-4 text-sm text-muted"><Link href="/forgot-password" className="text-cyan hover:underline">Forgot your password?</Link></p>
                <p className="mt-2 text-sm text-muted">No account? <Link href="/register" className="text-cyan hover:underline">Create one</Link></p>
            </section>
        </SiteLayout>
    );
}
