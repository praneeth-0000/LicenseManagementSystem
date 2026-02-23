import { useEffect, useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import * as adminApi from '../../api/admin';
import { formatINR, formatDate } from '../../utils/format';

export default function AdminSubscriptions() {
  const { token } = useAuth();
  const [list, setList] = useState<adminApi.Subscription[]>([]);
  const [pagination, setPagination] = useState({ page: 1, limit: 10, total: 0 });
  const [statusFilter, setStatusFilter] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [assignModal, setAssignModal] = useState(false);
  const [assignCustomerId, setAssignCustomerId] = useState<number | null>(null);
  const [packs, setPacks] = useState<adminApi.SubscriptionPack[]>([]);
  const [selectedPackId, setSelectedPackId] = useState<number | null>(null);

  const load = (page = 1) => {
    if (!token) return;
    setLoading(true);
    adminApi.listSubscriptions(token, page, 10, statusFilter || undefined)
      .then((res) => {
        setList(res.subscriptions);
        setPagination(res.pagination);
      })
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  };

  useEffect(() => { load(pagination.page); }, [token, statusFilter]);

  useEffect(() => {
    if (!token) return;
    adminApi.listPacks(token, 1, 100).then((res) => setPacks(res.packs)).catch(() => {});
  }, [token]);

  const handleApprove = (subscriptionId: number) => {
    if (!token) return;
    adminApi.approveSubscription(token, subscriptionId).then(() => load(pagination.page)).catch((err) => setError(err.message));
  };

  const openAssign = (customerId: number) => {
    setAssignCustomerId(customerId);
    setSelectedPackId(packs[0]?.id ?? null);
    setAssignModal(true);
  };

  const handleAssign = () => {
    if (!token || !assignCustomerId || assignCustomerId < 1 || selectedPackId == null) return;
    adminApi.assignSubscription(token, assignCustomerId, selectedPackId)
      .then(() => { setAssignModal(false); setAssignCustomerId(null); load(pagination.page); })
      .catch((err) => setError(err.message));
  };

  const handleAssignRow = (customerId: number, packId: number) => {
    if (!token) return;
    adminApi.assignSubscription(token, customerId, packId)
      .then(() => load(pagination.page))
      .catch((err) => setError(err.message));
  };

  const handleReject = (subscriptionId: number) => {
    if (!token || !confirm('Reject this subscription request?')) return;
    adminApi.rejectSubscription(token, subscriptionId).then(() => load(pagination.page)).catch((err) => setError(err.message));
  };

  const handleUnassign = (customerId: number, subscriptionId: number) => {
    if (!token || !confirm('Unassign this subscription?')) return;
    adminApi.unassignSubscription(token, customerId, subscriptionId).then(() => load(pagination.page)).catch((err) => setError(err.message));
  };

  const statusBadge = (s: string) => <span className={`badge badge-${s}`}>{s}</span>;

  return (
    <>
      <h1 className="page-title">Subscriptions</h1>
      {error && <p className="error-msg">{error}</p>}
      <div style={{ display: 'flex', gap: '1rem', marginBottom: '1rem', flexWrap: 'wrap' }}>
        <select
          className="input"
          style={{ width: 'auto' }}
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value)}
        >
          <option value="">All statuses</option>
          <option value="requested">Requested</option>
          <option value="approved">Approved</option>
          <option value="active">Active</option>
          <option value="inactive">Inactive</option>
          <option value="expired">Expired</option>
          <option value="rejected">Rejected</option>
        </select>
        <button type="button" className="btn btn-primary" onClick={() => { setAssignCustomerId(0); setSelectedPackId(packs[0]?.id ?? null); setAssignModal(true); }}>Assign to customer</button>
      </div>
      <div className="card">
        {loading ? (
          <p className="empty">Loading...</p>
        ) : list.length === 0 ? (
          <p className="empty">No subscriptions</p>
        ) : (
          <>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>ID</th>
                    <th>Customer ID</th>
                    <th>Pack</th>
                    <th>Status</th>
                    <th>Assigned</th>
                    <th>Expires</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {list.map((s) => (
                    <tr key={s.id}>
                      <td>{s.id}</td>
                      <td>{s.customerId}</td>
                      <td>{s.packName ? `${s.packName} (${s.packSku ?? ''})` : '–'}</td>
                      <td>{statusBadge(s.status)}</td>
                      <td>{formatDate(s.assignedAt)}</td>
                      <td>{formatDate(s.expiresAt)}</td>
                      <td>
                        {s.status === 'requested' && (
                          <>
                            <button type="button" className="btn btn-primary" onClick={() => handleApprove(s.id)}>Approve</button>
                            <button type="button" className="btn btn-ghost btn-danger" style={{ marginLeft: '0.5rem' }} onClick={() => handleReject(s.id)}>Reject</button>
                          </>
                        )}
                        {s.status === 'approved' && (
                          <button type="button" className="btn btn-primary" onClick={() => handleAssignRow(s.customerId, s.packId)}>Assign</button>
                        )}
                        {s.status === 'active' && (
                          <button type="button" className="btn btn-ghost btn-danger" onClick={() => handleUnassign(s.customerId, s.id)}>Unassign</button>
                        )}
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

      {assignModal && (
        <div style={{ position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.6)', display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 10 }}>
          <div className="card" style={{ minWidth: 320 }}>
            <h3 style={{ marginTop: 0 }}>Assign subscription</h3>
            <div className="form-group">
              <label className="label">Customer ID</label>
              <input type="number" className="input" value={assignCustomerId ?? ''} onChange={(e) => setAssignCustomerId(Number(e.target.value) || null)} min={1} />
            </div>
            <div className="form-group">
              <label className="label">Pack</label>
              <select className="input" value={selectedPackId ?? ''} onChange={(e) => setSelectedPackId(Number(e.target.value))}>
                {packs.map((p) => (
                  <option key={p.id} value={p.id}>{p.name} ({p.sku}) – {formatINR(p.price)}</option>
                ))}
              </select>
            </div>
            <div style={{ display: 'flex', gap: '0.5rem', marginTop: '1rem' }}>
              <button type="button" className="btn btn-primary" onClick={handleAssign}>Assign</button>
              <button type="button" className="btn btn-ghost" onClick={() => { setAssignModal(false); setAssignCustomerId(null); }}>Cancel</button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
