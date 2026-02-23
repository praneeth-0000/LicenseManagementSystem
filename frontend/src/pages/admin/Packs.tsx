import { useEffect, useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import * as adminApi from '../../api/admin';
import { formatINR } from '../../utils/format';

export default function AdminPacks() {
  const { token } = useAuth();
  const [list, setList] = useState<adminApi.SubscriptionPack[]>([]);
  const [pagination, setPagination] = useState({ page: 1, limit: 10, total: 0 });
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [modal, setModal] = useState<'create' | 'edit' | null>(null);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [form, setForm] = useState({ name: '', description: '', sku: '', price: 0, validityMonths: 12 });

  const load = (page = 1) => {
    if (!token) return;
    setLoading(true);
    adminApi.listPacks(token, page, 10)
      .then((res) => {
        setList(res.packs);
        setPagination(res.pagination);
      })
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  };

  useEffect(() => { load(pagination.page); }, [token]);

  const handleCreate = () => {
    if (!token) return;
    const validityMonths = Math.min(12, Math.max(1, form.validityMonths || 1));
    adminApi.createPack(token, { name: form.name, description: form.description, sku: form.sku.trim().toLowerCase(), price: form.price, validityMonths })
      .then(() => { setModal(null); setForm({ name: '', description: '', sku: '', price: 0, validityMonths: 12 }); load(1); })
      .catch((err) => setError(err.message));
  };

  const handleUpdate = () => {
    if (!token || editingId == null) return;
    const validityMonths = Math.min(12, Math.max(1, form.validityMonths || 1));
    adminApi.updatePack(token, editingId, { name: form.name, description: form.description, sku: form.sku, price: form.price, validityMonths })
      .then(() => { setModal(null); setEditingId(null); load(pagination.page); })
      .catch((err) => setError(err.message));
  };

  const handleDelete = (id: number) => {
    if (!token || !confirm('Soft delete this pack?')) return;
    adminApi.deletePack(token, id).then(() => load(pagination.page)).catch((err) => setError(err.message));
  };

  const openEdit = (p: adminApi.SubscriptionPack) => {
    setForm({ name: p.name, description: p.description ?? '', sku: p.sku, price: p.price, validityMonths: p.validityMonths ?? 12 });
    setEditingId(p.id);
    setModal('edit');
  };

  return (
    <>
      <h1 className="page-title">Subscription Packs</h1>
      {error && <p className="error-msg">{error}</p>}
      <div style={{ marginBottom: '1rem' }}>
        <button type="button" className="btn btn-primary" onClick={() => { setModal('create'); setForm({ name: '', description: '', sku: '', price: 0, validityMonths: 12 }); }}>
          Add pack
        </button>
      </div>
      <div className="card">
        {loading ? (
          <p className="empty">Loading...</p>
        ) : list.length === 0 ? (
          <p className="empty">No packs</p>
        ) : (
          <>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Name</th>
                    <th>SKU</th>
                    <th>Price (₹)</th>
                    <th>Validity (months)</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {list.map((p) => (
                    <tr key={p.id}>
                      <td>{p.name}</td>
                      <td><code style={{ fontFamily: 'var(--font-mono)', fontSize: '0.85rem' }}>{p.sku}</code></td>
                      <td>{formatINR(p.price)}</td>
                      <td>{p.validityMonths ?? '–'}</td>
                      <td>
                        <button type="button" className="btn btn-ghost" onClick={() => openEdit(p)}>Edit</button>
                        <button type="button" className="btn btn-ghost btn-danger" style={{ marginLeft: '0.5rem' }} onClick={() => handleDelete(p.id)}>Delete</button>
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
            <h3 style={{ marginTop: 0 }}>New pack</h3>
            <div className="form-group">
              <label className="label">Name</label>
              <input className="input" value={form.name} onChange={(e) => setForm((f) => ({ ...f, name: e.target.value }))} />
            </div>
            <div className="form-group">
              <label className="label">Description</label>
              <textarea className="input" rows={2} value={form.description} onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))} />
            </div>
            <div className="form-group">
              <label className="label">SKU</label>
              <input className="input" value={form.sku} onChange={(e) => setForm((f) => ({ ...f, sku: e.target.value }))} placeholder="e.g. premium-plan" />
            </div>
            <div className="form-group">
              <label className="label">Price (₹)</label>
              <input type="number" step="0.01" min={0} className="input" placeholder="0" value={form.price || ''} onChange={(e) => setForm((f) => ({ ...f, price: Number(e.target.value) || 0 }))} />
            </div>
            <div className="form-group">
              <label className="label">Validity (months, 1-12)</label>
              <input type="number" min={1} max={12} className="input" value={form.validityMonths} onChange={(e) => setForm((f) => ({ ...f, validityMonths: Math.min(12, Math.max(1, Number(e.target.value) || 1)) }))} />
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
            <h3 style={{ marginTop: 0 }}>Edit pack</h3>
            <div className="form-group">
              <label className="label">Name</label>
              <input className="input" value={form.name} onChange={(e) => setForm((f) => ({ ...f, name: e.target.value }))} />
            </div>
            <div className="form-group">
              <label className="label">Description</label>
              <textarea className="input" rows={2} value={form.description} onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))} />
            </div>
            <div className="form-group">
              <label className="label">SKU</label>
              <input className="input" value={form.sku} onChange={(e) => setForm((f) => ({ ...f, sku: e.target.value }))} />
            </div>
            <div className="form-group">
              <label className="label">Price (₹)</label>
              <input type="number" step="0.01" min={0} className="input" value={form.price || ''} onChange={(e) => setForm((f) => ({ ...f, price: Number(e.target.value) || 0 }))} />
            </div>
            <div className="form-group">
              <label className="label">Validity (months)</label>
              <input type="number" min={1} max={12} className="input" value={form.validityMonths} onChange={(e) => setForm((f) => ({ ...f, validityMonths: Math.min(12, Math.max(1, Number(e.target.value) || 1)) }))} />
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
