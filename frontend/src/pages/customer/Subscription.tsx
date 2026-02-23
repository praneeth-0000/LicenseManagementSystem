import { useEffect, useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import * as customerApi from '../../api/customer';
import { formatINR, formatDateTime } from '../../utils/format';

export default function CustomerSubscription() {
  const { token } = useAuth();
  const [subscription, setSubscription] = useState<customerApi.CustomerSubscription | null | undefined>(undefined);
  const [packs, setPacks] = useState<customerApi.SubscriptionPack[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [selectedPackId, setSelectedPackId] = useState<number | ''>('');
  const [requesting, setRequesting] = useState(false);
  const [deactivating, setDeactivating] = useState(false);
  const [reactivating, setReactivating] = useState(false);
  const [canReactivate, setCanReactivate] = useState(false);

  const load = () => {
    if (!token) return;
    setLoading(true);
    setError('');
    Promise.all([
      customerApi.getCurrentSubscription(token).catch((err) => {
        if (err.message?.includes('active subscription') || err.message?.includes('404')) return { success: true as const, subscription: null };
        throw err;
      }),
      customerApi.listPacks(token, 1, 100),
    ])
      .then(([subRes, packsRes]) => {
        setSubscription(subRes.subscription ?? null);
        setPacks(packsRes.packs ?? []);
        if ((packsRes.packs?.length ?? 0) > 0 && selectedPackId === '') {
          setSelectedPackId(packsRes.packs![0].id);
        }
        if (!subRes.subscription) {
          customerApi.getSubscriptionHistory(token!, 1, 5).then((h) => {
            const now = new Date().toISOString();
            setCanReactivate(h.history?.some((x) => x.status === 'inactive' && x.expiresAt && x.expiresAt > now) ?? false);
          }).catch(() => setCanReactivate(false));
        } else {
          setCanReactivate(false);
        }
      })
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  };

  useEffect(() => { load(); }, [token]);

  const selectedPack = packs.find((p) => p.id === selectedPackId);
  const handleRequest = () => {
    if (!token || !selectedPack) return;
    setRequesting(true);
    customerApi.requestSubscription(token, selectedPack.sku)
      .then(() => { setSelectedPackId(packs[0]?.id ?? ''); load(); })
      .catch((err) => setError(err.message))
      .finally(() => setRequesting(false));
  };

  const handleDeactivate = () => {
    if (!token || !confirm('Deactivate your current subscription?')) return;
    setDeactivating(true);
    customerApi.deactivateSubscription(token)
      .then(() => load())
      .catch((err) => setError(err.message))
      .finally(() => setDeactivating(false));
  };

  const handleReactivate = () => {
    if (!token) return;
    setReactivating(true);
    setError('');
    customerApi.reactivateSubscription(token)
      .then(() => load())
      .catch((err) => setError(err.message))
      .finally(() => setReactivating(false));
  };

  if (loading) return <div className="page-title">Loading...</div>;

  return (
    <>
      <h1 className="page-title">My Subscription</h1>
      {error && <p className="error-msg">{error}</p>}

      {subscription ? (
        <div className="card" style={{ marginBottom: '1.5rem' }}>
          <h3 style={{ marginTop: 0 }}>{subscription.pack.name}</h3>
          <p style={{ color: 'var(--text-muted)' }}>SKU: {subscription.pack.sku} · {formatINR(subscription.pack.price)} · {subscription.pack.validityMonths} months</p>
          <p>
            <span className={`badge badge-${subscription.status}`}>{subscription.status}</span>
            {subscription.isValid && <span style={{ marginLeft: '0.5rem', color: 'var(--accent)' }}>Valid</span>}
          </p>
          {subscription.assignedAt && <p>Assigned: {formatDateTime(subscription.assignedAt)}</p>}
          {subscription.expiresAt && <p>Expires: {formatDateTime(subscription.expiresAt)}</p>}
          {subscription.status === 'active' && (
            <button type="button" className="btn btn-danger" onClick={handleDeactivate} disabled={deactivating}>
              {deactivating ? 'Deactivating...' : 'Deactivate subscription'}
            </button>
          )}
        </div>
      ) : (
        <div className="card" style={{ marginBottom: '1.5rem' }}>
          <p className="empty">You have no active subscription.</p>
          {canReactivate && (
            <button type="button" className="btn btn-primary" style={{ marginTop: '0.75rem' }} onClick={handleReactivate} disabled={reactivating}>
              {reactivating ? 'Reactivating...' : 'Reactivate subscription'}
            </button>
          )}
        </div>
      )}

      <div className="card">
        <h3 style={{ marginTop: 0 }}>Request new subscription</h3>
        <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem' }}>Choose a subscription pack below. Your request will need admin approval.</p>
        {packs.length === 0 ? (
          <p className="empty" style={{ marginTop: '1rem' }}>No subscription packs available.</p>
        ) : (
          <>
            <div style={{ marginTop: '1rem' }}>
              <label htmlFor="pack-select" style={{ display: 'block', marginBottom: '0.5rem', fontWeight: 500 }}>Select a pack</label>
              <select
                id="pack-select"
                className="input"
                value={selectedPackId}
                onChange={(e) => setSelectedPackId(e.target.value ? Number(e.target.value) : '')}
                style={{ minWidth: 280 }}
              >
                <option value="">-- Choose a pack --</option>
                {packs.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.name} ({p.sku}) – {formatINR(p.price)} / {p.validityMonths} months
                  </option>
                ))}
              </select>
              {selectedPack?.description && (
                <p style={{ marginTop: '0.5rem', color: 'var(--text-muted)', fontSize: '0.9rem' }}>{selectedPack.description}</p>
              )}
            </div>
            <div style={{ marginTop: '1rem' }}>
              <button type="button" className="btn btn-primary" onClick={handleRequest} disabled={requesting || !selectedPack}>
                {requesting ? 'Requesting...' : 'Request subscription'}
              </button>
            </div>
          </>
        )}
      </div>
    </>
  );
}
