import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { usersApi } from '../api/client.js';
import { useAuth } from '../auth/AuthContext.jsx';
import UserAvatar from '../components/UserAvatar.jsx';

export default function Profile() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [profile, setProfile] = useState(null);
  const [error, setError] = useState('');

  useEffect(() => {
    usersApi.me().then(setProfile).catch((e) => setError(e.message));
  }, []);

  const shown = profile ?? { fullName: user.fullName, email: user.email, roles: user.roles };

  const onLogout = async () => {
    await logout();
    navigate('/login', { replace: true });
  };

  return (
    <>
      <div className="profile-heading">
        <UserAvatar name={shown.fullName || ''} className="profile-avatar" />
        <div>
          <h1>Profile</h1>
          <p className="muted">{shown.fullName}</p>
        </div>
      </div>
      {error && <div className="alert" role="alert">{error}</div>}
      <dl className="detail">
        <dt>Name</dt><dd>{shown.fullName}</dd>
        <dt>Email</dt><dd>{shown.email}</dd>
        <dt>Roles</dt><dd>{shown.roles?.join(', ') || 'None'}</dd>
      </dl>
      <div className="actions">
        <button className="btn-secondary" onClick={onLogout}>Log out</button>
      </div>
    </>
  );
}
