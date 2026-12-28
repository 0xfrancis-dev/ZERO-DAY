import { router, useForm } from '@inertiajs/react';
import { useState } from 'react';
import AdminLayout from '../../Components/AdminLayout';
import Pager from '../../Components/Pager';

function Row({ user, roles }) {
    const [selected, setSelected] = useState(user.roles);
    const toggle = (k) => setSelected((s) => (s.includes(k) ? s.filter((x) => x !== k) : [...s, k]));
    const save = () => router.put(`/admin/users/${user.id}/roles`, { roles: selected }, { preserveScroll: true });
    return (
        <tr className="border-t border-line align-top">
            <td className="py-3 pr-3"><p className="font-medium">{user.name}</p><p className="text-xs text-muted">{user.email}{user.email_verified ? '' : ' (unverified)'}</p></td>
            <td className="py-3 pr-3">
                {roles.map((r) => (
                    <label key={r.key} className="mr-3 inline-flex items-center gap-1 text-xs"><input type="checkbox" checked={selected.includes(r.key)} onChange={() => toggle(r.key)} />{r.title}</label>
                ))}
            </td>
            <td className="py-3"><button type="button" onClick={save} className="rounded border border-cyan/50 px-3 py-1 text-xs text-cyan">Save roles</button></td>
        </tr>
    );
}

export default function Users({ users, roles, q }) {
    const { data, setData } = useForm({ q });
    return (
        <AdminLayout title="Users">
            <form onSubmit={(e) => { e.preventDefault(); router.get('/admin/users', { q: data.q }); }} className="mt-4 flex gap-2">
                <label htmlFor="q" className="sr-only">Search name or email</label>
                <input id="q" value={data.q} onChange={(e) => setData('q', e.target.value)} placeholder="Search name or email" className="w-full max-w-sm rounded-md border border-line bg-ink px-3 py-2 text-sm" />
                <button type="submit" className="rounded-md border border-line px-3 text-sm">Search</button>
            </form>
            <table className="mt-6 w-full text-sm"><thead className="text-left text-xs text-muted"><tr><th>Account</th><th>Roles</th><th /></tr></thead>
                <tbody>{users.data.map((u) => <Row key={`${u.id}-${u.roles.join()}`} user={u} roles={roles} />)}</tbody></table>
            <Pager meta={users.meta} />
        </AdminLayout>
    );
}
