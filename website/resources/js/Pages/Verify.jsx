import { Head } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';
import VerifyBox from '../Components/VerifyBox';

export default function Verify({ publicId }) {
    return (
        <SiteLayout>
            <Head title="Verify a certificate" />
            <section className="mx-auto max-w-2xl px-4 py-12">
                <h1 className="text-2xl font-semibold">Verify a certificate</h1>
                <p className="mt-2 text-sm text-muted">Check that a ZERO//DAY certificate is genuine and still valid.</p>
                <div className="mt-6 rounded-lg border border-line bg-panel p-5"><VerifyBox initialId={publicId ?? ''} autoRun={Boolean(publicId)} /></div>
            </section>
        </SiteLayout>
    );
}
