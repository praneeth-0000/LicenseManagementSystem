import { useEffect, useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import * as customerApi from '../../api/customer';
import { formatDateTime } from '../../utils/format';

export default function CustomerHistory() {
  const { token } = useAuth();
  const [list, setList] = useState<customerApi.SubscriptionHistoryItem[]>([]);
  const [pagination, setPagination] = useState({ page: 1, limit: 10, total: 0 });
  const [sort, setSort] = useState('date_desc');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = (page = 1) => {
    if (!token) return;
    setLoading(true);
    customerApi.getSubscriptionHistory(token, page, 10, sort)
      .then((res) => {
        setList(res.history);
        setPagination(res.pagination);
      })
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  };

  useEffect(() => { load(pagination.page); }, [token]);
  useEffect(() => { if (token) load(1); }, [sort]);

  return (
    <>
      <h1 className="page-title">Subscription history</h1>
      {error && <p className="error-msg">{error}</p>}
      <div style={{ marginBottom: '1rem' }}>
        <label htmlFor="history-sort" style={{ marginRight: '0.5rem' }}>Sort by</label>
        <select id="history-sort" className="input" style={{ width: 'auto' }} value={sort} onChange={(e) => setSort(e.target.value)}>
          <option value="date_desc">Date (newest first)</option>
          <option value="date_asc">Date (oldest first)</option>
          <option value="status">Status</option>
          <option value="expires_desc">Expires (latest first)</option>
          <option value="expires_asc">Expires (soonest first)</option>
        </select>
      </div>
      <div className="card">
        {loading ? (
          <p className="empty">Loading...</p>
        ) : list.length === 0 ? (
          <p className="empty">No history</p>
        ) : (
          <>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Pack</th>
                    <th>Status</th>
                    <th>Assigned</th>
                    <th>Expires</th>
                  </tr>
                </thead>
                <tbody>
                  {list.map((h) => (
                    <tr key={h.id}>
                      <td>{h.packName ?? '–'}</td>
                      <td><span className={`badge badge-${h.status}`}>{h.status}</span></td>
                      <td>{formatDateTime(h.assignedAt)}</td>
                      <td>{formatDateTime(h.expiresAt)}</td>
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
    </>
  );
}
