import { Outlet, NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

type LayoutProps = { role: 'admin' | 'customer' };

export default function Layout({ role }: LayoutProps) {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  const adminLinks = [
    { to: '/admin', end: true, label: 'Dashboard' },
    { to: '/admin/customers', end: false, label: 'Customers' },
    { to: '/admin/packs', end: false, label: 'Subscription Packs' },
    { to: '/admin/subscriptions', end: false, label: 'Subscriptions' },
  ];

  const customerLinks = [
    { to: '/customer', end: true, label: 'My Subscription' },
    { to: '/customer/history', end: false, label: 'History' },
  ];

  const links = role === 'admin' ? adminLinks : customerLinks;

  return (
    <div>
      <header className="nav container">
        <NavLink to={role === 'admin' ? '/admin' : '/customer'} style={{ fontWeight: 700, color: 'var(--text)' }}>
          License Manager
        </NavLink>
        {links.map(({ to, end, label }) => (
          <NavLink key={to} to={to} end={end} className={({ isActive }) => (isActive ? 'active' : '')}>
            {label}
          </NavLink>
        ))}
        <span style={{ marginLeft: 'auto', color: 'var(--text-muted)', fontSize: '0.9rem' }}>
          {user?.name || user?.email}
        </span>
        <button type="button" className="btn btn-ghost" onClick={handleLogout}>
          Logout
        </button>
      </header>
      <main className="container" style={{ paddingTop: '1.5rem', paddingBottom: '2rem' }}>
        <Outlet />
      </main>
    </div>
  );
}
