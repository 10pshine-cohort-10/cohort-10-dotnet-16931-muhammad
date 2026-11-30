import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import AuthLayout from '../components/AuthLayout.jsx';
import { useAuth } from '../auth/AuthContext.jsx';

export default function Signup() {
  const { register } = useAuth();
  const navigate = useNavigate();
  const [form, setForm] = useState({ fullName: '', email: '', password: '' });
  const [error, setError] = useState('');
  const [fieldErrors, setFieldErrors] = useState({});
  const [busy, setBusy] = useState(false);
  const [showPassword, setShowPassword] = useState(false);

  const set = (k) => (e) => setForm({ ...form, [k]: e.target.value });

  const onSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setFieldErrors({});
    if (form.password.length < 6) {
      setFieldErrors({ password: ['Use at least 6 characters.'] });
      return;
    }
    setBusy(true);
    try {
      await register(form);
      navigate('/', { replace: true });
    } catch (err) {
      setError(err.message);
      setFieldErrors(err.errors || {});
    } finally {
      setBusy(false);
    }
  };

  // Validation errors from the API arrive keyed by field name in any casing.
  const messagesFor = (field) =>
    Object.entries(fieldErrors)
      .filter(([k]) => k.toLowerCase() === field)
      .flatMap(([, v]) => v);

  return (
    <AuthLayout
      title="Create your account"
      footer={<>Already have an account? <Link to="/login">Log in</Link></>}
    >
      <form onSubmit={onSubmit} noValidate>
        {error && <div className="alert" role="alert">{error}</div>}
        <div className="auth-field">
          <label htmlFor="fullName">Full name</label>
          <input id="fullName" maxLength={100} placeholder="Your name" autoComplete="name" value={form.fullName} onChange={set('fullName')} required />
          {messagesFor('fullname').map((m) => <p className="field-error" key={m}>{m}</p>)}
        </div>
        <div className="auth-field">
          <label htmlFor="email">Work email</label>
          <input id="email" type="email" maxLength={150} placeholder="you@example.com" autoComplete="email" value={form.email} onChange={set('email')} required />
          {messagesFor('email').map((m) => <p className="field-error" key={m}>{m}</p>)}
        </div>
        <div className="auth-field">
          <label htmlFor="password">Password</label>
          <div className="password-field">
            <input
              id="password"
              type={showPassword ? 'text' : 'password'}
              placeholder="At least 6 characters"
              autoComplete="new-password"
              value={form.password}
              onChange={set('password')}
              required
            />
            <button
              className="password-toggle"
              type="button"
              onClick={() => setShowPassword((visible) => !visible)}
              aria-label={showPassword ? 'Hide password' : 'Show password'}
              aria-pressed={showPassword}
            >
              {showPassword ? (
                <svg viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M3 3l18 18M10.6 10.7a2 2 0 002.7 2.7M9.9 4.2A10.8 10.8 0 0112 4c5.5 0 9 5.2 9 8a10.2 10.2 0 01-2.1 3.5M6.6 6.6A10.7 10.7 0 003 12c0 2.8 3.5 8 9 8a9.7 9.7 0 004-.9" />
                </svg>
              ) : (
                <svg viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M3 12c0-2.8 3.5-8 9-8s9 5.2 9 8-3.5 8-9 8-9-5.2-9-8z" />
                  <circle cx="12" cy="12" r="3" />
                </svg>
              )}
            </button>
          </div>
          {messagesFor('password').map((m) => <p className="field-error" key={m}>{m}</p>)}
        </div>
        <button className="btn-primary" disabled={busy}>{busy ? 'Creating account…' : 'Sign up'}</button>
      </form>
    </AuthLayout>
  );
}
