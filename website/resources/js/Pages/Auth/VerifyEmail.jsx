import { Head, router } from '@inertiajs/react';
import SiteLayout from '../../Layouts/SiteLayout';
import Flash from '../../Components/Flash';

export default function VerifyEmail() {
    return (
        <SiteLayout>
            <Head title="Verify your email" />
            <section className="mx-auto max-w-md px-4 py-14">
                <h1 className="text-2xl font-semibold">Verify your email</h1>
                <p className="mt-2 text-sm text-muted">We sent a link to your email address. Open it to confirm the address. You need this to take final assessments, post in the community and share a public portfolio.</p>
                <Flash />
                <button type="button" onClick={() => router.post('/email/verification-notification')} className="mt-6 rounded-md bg-cyan px-4 py-2 text-sm font-semibold text-ink">Send the email again</button>
            </section>
        </SiteLayout>
    );
}
