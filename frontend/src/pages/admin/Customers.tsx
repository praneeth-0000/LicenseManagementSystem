import { useEffect, useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import * as adminApi from '../../api/admin';

export default function AdminCustomers() {
  const { token } = useAuth();
  const [list, setList] = useState<adminApi.Customer[]>([]);
  const [pagination, setPagination] = useState({ page: 1, limit: 10, total: 0 });
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [modal, setModal] = useState<'create' | 'edit' | null>(null);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [form, setForm] = useState({ name: '', email: '', phone: '' });

  const load = (page = 1) => {
    if (!token) return;
    setLoading(true);
    adminApi.listCustomers(token, page, 10, search || undefined)
      .then((res) => {
        setList(res.customers);
        setPagination(res.pagination);
      })
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  };

  useEffect(() => { load(1); }, [token, search]);

  const handleCreate = () => {
    if (!token) return;
    adminApi.createCustomer(token, form)
      .then(() => { setModal(null); setForm({ name: '', email: '', phone: '' }); load(1); })
      .catch((err) => setError(err.message));
  };

  const handleUpdate = () => {
    if (!token || editingId == null) return;
    adminApi.updateCustomer(token, editingId, { name: form.name, phone: form.phone })
      .then(() => { setModal(null); setEditingId(null); load(pagination.page); })
      .catch((err) => setError(err.message));
  };

  const handleDelete = (id: number) => {
    if (!token || !confirm('Soft delete this customer?')) return;
    adminApi.deleteCustomer(token, id).then(() => load(pagination.page)).catch((err) => setError(err.message));
  };

  const openEdit = (c: adminApi.Customer) => {
    setForm({ name: c.name, email: c.email, phone: c.phone ?? '' });
    setEditingId(c.id);
    setModal('edit');
  };

  return (
    <>
      <h1 className="page-title">Customers</h1>
      {error && <p className="error-msg">{error}</p>}
      <div style={{ display: 'flex', gap: '1rem', marginBottom: '1rem', flexWrap: 'wrap' }}>
        <input
          type="search"
          className="input"
          placeholder="Search by name or email"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          style={{ maxWidth: 280 }}
        />
        <button type="button" className="btn btn-primary" onClick={() => { setModal('create'); setForm({ name: '', email: '', phone: '' }); }}>
          Add customer
        </button>
      </div>
      <div className="card">
        {loading ? (
          <p className="empty">Loading...</p>
        ) : list.length === 0 ? (
          <p className="empty">No customers</p>
        ) : (
          <>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Name</th>
                    <th>Email</th>
                    <th>Phone</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {list.map((c) => (
                    <tr key={c.id}>
                      <td>{c.name}</td>
                      <td>{c.email}</td>
                      <td>{c.phone ?? '-'}</td>
                      <td>
                        <button type="button" className="btn btn-ghost" onClick={() => openEdit(c)}>Edit</button>
                        <button type="button" className="btn btn-ghost btn-danger" style={{ marginLeft: '0.5rem' }} onClick={() => handleDelete(c.id)}>Delete</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div style={{ marginTop: '1rem', color: 'var(--text-muted)', fontSize: '0.875rem' }}>
              Page {pagination.page} of {Math.ceil(pagination.total / pagination.limit) || 1} ({pagination.total} total)
            </div>
            <div style={{ marginTop: '0.5rem' }}>
              <button type="button" className="btn btn-ghost" disabled={pagination.page <= 1} onClick={() => load(pagination.page - 1)}>Previous</button>
              <button type="button" className="btn btn-ghost" disabled={pagination.page >= Math.ceil(pagination.total / pagination.limit)} onClick={() => load(pagination.page + 1)}>Next</button>
            </div>
          </>
        )}
      </div>

      {modal === 'create' && (
        <div style={{ position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.6)', display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 10 }}>
          <div className="card" style={{ minWidth: 320 }}>
            <h3 style={{ marginTop: 0 }}>New customer</h3>
            <div className="form-group">
              <label className="label">Name</label>
              <input className="input" value={form.name} onChange={(e) => setForm((f) => ({ ...f, name: e.target.value }))} />
            </div>
            <div className="form-group">
              <label className="label">Email</label>
              <input type="email" className="input" value={form.email} onChange={(e) => setForm((f) => ({ ...f, email: e.target.value }))} />
            </div>
            <div className="form-group">
              <label className="label">Phone (digits, +, spaces, hyphens only; max 20)</label>
              <input
                type="tel"
                className="input"
                placeholder="+91 98765 43210"
                value={form.phone}
                onChange={(e) => setForm((f) => ({ ...f, phone: e.target.value }))}
                maxLength={20}
                pattern="[0-9+\s\-\(\)]*"
                title="Only digits, +, spaces, hyphens and parentheses allowed"
              />
            </div>
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '1rem' }}>
              <button type="button" className="btn btn-primary" onClick={handleCreate}>Create</button>
              <button type="button" className="btn btn-ghost" onClick={() => setModal(null)}>Cancel</button>
            </div>
          </div>
        </div>
      )}

      {modal === 'edit' && (
        <div style={{ position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.6)', display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 10 }}>
          <div className="card" style={{ minWidth: 320 }}>
            <h3 style={{ marginTop: 0 }}>Edit customer</h3>
            <div className="form-group">
              <label className="label">Name</label>
              <input className="input" value={form.name} onChange={(e) => setForm((f) => ({ ...f, name: e.target.value }))} />
            </div>
            <div className="form-group">
              <label className="label">Email</label>
              <input type="email" className="input" value={form.email} disabled />
            </div>
            <div className="form-group">
              <label className="label">Phone (digits, +, spaces, hyphens only; max 20)</label>
              <input
                type="tel"
                className="input"
                placeholder="+91 98765 43210"
                value={form.phone}
                onChange={(e) => setForm((f) => ({ ...f, phone: e.target.value }))}
                maxLength={20}
                pattern="[0-9+\s\-\(\)]*"
                title="Only digits, +, spaces, hyphens and parentheses allowed"
              />
            </div>
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '1rem' }}>
              <button type="button" className="btn btn-primary" onClick={handleUpdate}>Save</button>
              <button type="button" className="btn btn-ghost" onClick={() => { setModal(null); setEditingId(null); }}>Cancel</button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
