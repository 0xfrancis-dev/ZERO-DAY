import { Head, Link, usePage } from '@inertiajs/react';
import SiteLayout from '../Layouts/SiteLayout';
import Flash from './Flash';

const LINKS = [
    ['/admin', 'Overview', null], ['/admin/users', 'Users', 'users.manage'], ['/admin/courses', 'Courses', 'content.manage'],
    ['/admin/certificates', 'Certificates', 'certificates.manage'], ['/admin/community', 'Moderation', 'community.moderate'], ['/admin/integrations', 'Integrations', 'settings.manage'], ['/admin/audit', 'Audit log', 'audit.view'],
];

/** Staff shell. The server enforces every permission; links are simply not hidden by role here, so a 403 is the honest answer. */
export default function AdminLayout({ title, children }) {
    const { url } = usePage();
    return (
        <SiteLayout>
            <Head title={`Admin: ${title}`} />
            <section className="mx-auto max-w-5xl px-4 py-10">
                <nav aria-label="Admin" className="flex flex-wrap gap-4 border-b border-line pb-3 text-sm">
                    {LINKS.map(([href, label]) => (
                        <Link key={href} href={href} className={url.split('?')[0] === href ? 'text-cyan' : 'text-muted hover:text-cyan'}>{label}</Link>
                    ))}
                </nav>
                <h1 className="mt-6 text-2xl font-semibold">{title}</h1>
                <Flash />
                {children}
            </section>
        </SiteLayout>
    );
}
