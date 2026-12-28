import { Head, useForm, usePage } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';
import Field from '../Components/Field';
import Flash from '../Components/Flash';
import { router } from '@inertiajs/react';

export default function Profile({ profile, social = { available: [], linked: [] } }) {
    const { auth, flash } = usePage().props;
    const { data, setData, patch, processing, errors, recentlySuccessful } = useForm({
        name: auth.user.name,
        bio: profile.bio ?? '',
        country_code: profile.country_code ?? '',
        portfolio_visibility: profile.portfolio_visibility,
    });
    const submit = (e) => {
        e.preventDefault();
        patch('/profile', { preserveScroll: true });
    };
    // Empty strings clear optional fields on the server.
    const normalised = (key, value) => setData(key, key === 'country_code' ? value.toUpperCase() : value);

    return (
        <SiteLayout>
            <Head title="Profile" />
            <section className="mx-auto max-w-xl px-4 py-12">
                <h1 className="text-2xl font-semibold">Your profile</h1>
                <p className="mt-2 text-sm text-muted">Everything except your display name is optional. Nothing is shown publicly unless you choose to.</p>
                <Flash />
                {!auth.user.email_verified && <p role="note" className="mt-4 rounded-md border border-warn/40 px-3 py-2 text-sm text-warn">Your email is not verified yet. <button type="button" className="underline" onClick={() => router.post('/email/verification-notification')}>Send the verification email again</button></p>}
                <form onSubmit={submit} className="mt-6 space-y-5 rounded-lg border border-line bg-panel p-5" noValidate>
                    <Field id="name" label="Display name" value={data.name} onChange={(e) => normalised('name', e.target.value)} error={errors.name} required />
                    <div>
                        <label htmlFor="bio" className="block text-sm font-medium">Short bio <span className="text-muted">(optional)</span></label>
                        <textarea id="bio" rows={4} maxLength={500} value={data.bio} onChange={(e) => normalised('bio', e.target.value)}
                            aria-describedby="bio-count" className="mt-1 w-full rounded-md border border-line bg-ink px-3 py-2 text-sm" />
                        <p id="bio-count" className="mt-1 text-xs text-muted">{data.bio.length}/500</p>
                        {errors.bio && <p role="alert" className="text-xs text-bad">{errors.bio}</p>}
                    </div>
                    <Field id="country_code" label="Country code (optional)" hint="Two letters, for example NG or GB." maxLength={2} value={data.country_code} onChange={(e) => normalised('country_code', e.target.value)} error={errors.country_code} />
                    <fieldset>
                        <legend className="text-sm font-medium">Who can see your portfolio?</legend>
                        <div className="mt-2 space-y-2 text-sm">
                            <label className="flex items-start gap-2"><input type="radio" name="vis" checked={data.portfolio_visibility === 'private'} onChange={() => setData('portfolio_visibility', 'private')} /><span>Only me <span className="text-muted">(default)</span></span></label>
                            <label className="flex items-start gap-2"><input type="radio" name="vis" checked={data.portfolio_visibility === 'public'} onChange={() => setData('portfolio_visibility', 'public')} /><span>Anyone with the link <span className="text-muted">(your portfolio shows your name, bio, valid certificates, completed programmes and achievements; never your email)</span></span></label>
                        </div>
                        {errors.portfolio_visibility && <p role="alert" className="mt-1 text-xs text-bad">{errors.portfolio_visibility}</p>}
                    </fieldset>
                    {profile.portfolio_path && data.portfolio_visibility === 'public' && <p className="text-sm">Your public portfolio: <a className="text-cyan underline" href={profile.portfolio_path}>{profile.portfolio_path}</a></p>}
                    <div className="flex items-center gap-4">
                        <button type="submit" disabled={processing} className="rounded-md bg-cyan px-5 py-2 text-sm font-semibold text-ink hover:bg-cyan/90 disabled:opacity-50">{processing ? 'Saving…' : 'Save profile'}</button>
                        <p role="status" className="text-sm text-ok">{recentlySuccessful ? flash.status ?? 'Saved.' : ''}</p>
                    </div>
                </form>
                {social.available.length > 0 && (
                    <div className="mt-8 rounded-lg border border-line bg-panel p-5">
                        <h2 className="text-lg font-semibold">Linked sign-in</h2>
                        <ul className="mt-3 space-y-2 text-sm">
                            {social.available.map((p) => (
                                <li key={p} className="flex items-center justify-between">
                                    <span className="capitalize">{p}</span>
                                    {social.linked.includes(p)
                                        ? <button type="button" className="text-bad underline" onClick={() => router.delete(`/profile/social/${p}`)}>Unlink</button>
                                        : <a className="text-cyan underline" href={`/profile/social/${p}/redirect`}>Link</a>}
                                </li>
                            ))}
                        </ul>
                    </div>
                )}
            </section>
        </SiteLayout>
    );
}
