import AdminLayout from '../../Components/AdminLayout';
import Pager from '../../Components/Pager';

export default function Audit({ entries }) {
    return (
        <AdminLayout title="Audit log">
            <div className="mt-6 overflow-x-auto">
                <table className="w-full text-left text-xs">
                    <thead className="text-muted"><tr><th className="pr-3">When</th><th className="pr-3">Actor</th><th className="pr-3">Action</th><th>Subject</th></tr></thead>
                    <tbody>
                        {entries.data.map((e) => (
                            <tr key={e.id} className="border-t border-line"><td className="py-2 pr-3 font-mono">{e.created_at?.replace('T', ' ').slice(0, 19)}</td><td className="pr-3">{e.actor_id ?? 'system'}</td><td className="pr-3 font-mono">{e.action}</td><td className="font-mono">{e.subject_type} {e.subject_id}</td></tr>
                        ))}
                    </tbody>
                </table>
            </div>
            <Pager meta={entries.meta} />
        </AdminLayout>
    );
}
