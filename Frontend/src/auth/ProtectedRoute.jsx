import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from './AuthContext.jsx';

export default function ProtectedRoute({ roles }) {
  const { user, loading } = useAuth();
  const location = useLocation();

  if (loading) return <div className="center-screen">Loading…</div>;
  if (!user) return <Navigate to="/login" state={{ from: location }} replace />;
  if (roles && !roles.some((r) => user.roles.map((x) => String(x).toLowerCase()).includes(r.toLowerCase())))
    return <Navigate to="/" replace />;
  return <Outlet />;
}
