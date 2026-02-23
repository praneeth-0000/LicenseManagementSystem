import { useEffect, useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import * as adminApi from '../../api/admin';
import { formatINR, formatDateTime } from '../../utils/format';

export default function AdminDashboard() {
  const { token } = useAuth();
  const [data, setData] = useState<adminApi.DashboardData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!token) return;
    adminApi.getDashboard(token)
      .then((res) => setData(res.data))
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  }, [token]);

  if (loading) return <div className="page-title">Loading dashboard...</div>;
  if (error) return <div><h1 className="page-title">Dashboard</h1><p className="error-msg">{error}</p></div>;
  if (!data) return <div><h1 className="page-title">Dashboard</h1><p className="empty">No data yet.</p></div>;

  const cards = [
    { label: 'Total customers', value: data.totalCustomers ?? 0 },
    { label: 'Active subscriptions', value: data.activeSubscriptions ?? 0 },
    { label: 'Pending requests', value: data.pendingRequests ?? 0 },
    { label: 'Total revenue (₹)', value: formatINR(Number(data.totalRevenue ?? 0)) },
  ];

  return (
    <>
      <h1 className="page-title">Dashboard</h1>
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(200px, 1fr))', gap: '1rem', marginBottom: '2rem' }}>
        {cards.map((c) => (
          <div key={c.label} className="card" style={{ padding: '1.25rem' }}>
            <div style={{ color: 'var(--text-muted)', fontSize: '0.875rem', marginBottom: '0.25rem' }}>{c.label}</div>
            <div style={{ fontSize: '1.5rem', fontWeight: 700 }}>{c.value}</div>
          </div>
        ))}
      </div>
      <h2 style={{ fontSize: '1.1rem', marginBottom: '0.75rem' }}>Recent activity</h2>
      <div className="card">
        {!(data.recentActivities?.length) ? (
          <p className="empty">No recent activity</p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Type</th>
                  <th>Customer</th>
                  <th>Pack</th>
                  <th>Time</th>
                </tr>
              </thead>
              <tbody>
                {(data.recentActivities ?? []).map((a, i) => (
                  <tr key={i}>
                    <td>{a.type}</td>
                    <td>{a.customer}</td>
                    <td>{a.pack}</td>
                    <td>{a.timestamp ? formatDateTime(a.timestamp) : '–'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </>
  );
}
