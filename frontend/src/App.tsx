import { Navigate, Route, Routes } from 'react-router-dom';
import { useAuth } from './context/AuthContext';
import Layout from './components/Layout';
import Login from './pages/Login';
import Signup from './pages/Signup';
import AdminDashboard from './pages/admin/Dashboard';
import AdminCustomers from './pages/admin/Customers';
import AdminPacks from './pages/admin/Packs';
import AdminSubscriptions from './pages/admin/Subscriptions';
import CustomerSubscription from './pages/customer/Subscription';
import CustomerHistory from './pages/customer/History';

function Protected({ children, role }: { children: React.ReactNode; role: 'admin' | 'customer' }) {
  const { token, user, loading } = useAuth();
  const hasValidToken = token != null && String(token).trim() !== '';
  if (loading) {
    return (
      <div className="container" style={{ padding: '2rem', textAlign: 'center', color: '#e4e4e7', background: '#0f0f12', minHeight: '100vh' }}>
        Loading...
      </div>
    );
  }
  if (!hasValidToken || !user) return <Navigate to="/login" replace />;
  if (user.role !== role) return <Navigate to={user.role === 'admin' ? '/admin' : '/customer'} replace />;
  return <>{children}</>;
}

export default function App() {
  return (
    <div style={{ minHeight: '100vh', background: 'var(--bg)', color: 'var(--text)' }}>
      <Routes>
        <Route path="/login" element={<Login />} />
        <Route path="/signup" element={<Signup />} />
        <Route path="/admin" element={<Protected role="admin"><Layout role="admin" /></Protected>}>
          <Route index element={<AdminDashboard />} />
          <Route path="customers" element={<AdminCustomers />} />
          <Route path="packs" element={<AdminPacks />} />
          <Route path="subscriptions" element={<AdminSubscriptions />} />
        </Route>
        <Route path="/customer" element={<Protected role="customer"><Layout role="customer" /></Protected>}>
          <Route index element={<CustomerSubscription />} />
          <Route path="history" element={<CustomerHistory />} />
        </Route>
        <Route path="/" element={<Navigate to="/login" replace />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </div>
  );
}
