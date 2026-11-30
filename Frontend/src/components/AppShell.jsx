import { useEffect, useRef, useState } from 'react';
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext.jsx';
import { useTheme } from '../ThemeContext.jsx';
import UserAvatar from './UserAvatar.jsx';

function ThemeToggle() {
  const { resolvedTheme, setTheme } = useTheme();
  const isDark = resolvedTheme === 'dark';

  return (
    <button
      className={`theme-toggle${isDark ? ' is-dark' : ''}`}
      type="button"
      role="switch"
      aria-checked={isDark}
      aria-label="Dark theme"
      title={`Switch to ${isDark ? 'light' : 'dark'} theme`}
      onClick={() => setTheme(isDark ? 'light' : 'dark')}
    >
      <span className="theme-toggle-knob">
        {isDark ? (
          <svg viewBox="0 0 20 20" aria-hidden="true"><path d="M16.5 12.8A7 7 0 017.2 3.5a7.5 7.5 0 109.3 9.3z" /></svg>
        ) : (
          <svg viewBox="0 0 20 20" aria-hidden="true"><circle cx="10" cy="10" r="3.5" /><path d="M10 1.5v2m0 13v2m8.5-8.5h-2m-13 0h-2M4 4l1.4 1.4m9.2 9.2L16 16M16 4l-1.4 1.4m-9.2 9.2L4 16" /></svg>
        )}
      </span>
    </button>
  );
}

function AccountMenu({ user, onLogout }) {
  const [isOpen, setIsOpen] = useState(false);
  const menuRef = useRef(null);
  const buttonRef = useRef(null);

  useEffect(() => {
    if (!isOpen) return undefined;

    const closeOnOutsideClick = (event) => {
      if (!menuRef.current?.contains(event.target)) setIsOpen(false);
    };
    const closeOnEscape = (event) => {
      if (event.key === 'Escape') {
        setIsOpen(false);
        buttonRef.current?.focus();
      }
    };

    document.addEventListener('pointerdown', closeOnOutsideClick);
    document.addEventListener('keydown', closeOnEscape);
    return () => {
      document.removeEventListener('pointerdown', closeOnOutsideClick);
      document.removeEventListener('keydown', closeOnEscape);
    };
  }, [isOpen]);

  return (
    <div className="account-menu-container" ref={menuRef}>
      <button
        ref={buttonRef}
        className="account-avatar-button"
        type="button"
        aria-label={`Account options for ${user.fullName}`}
        aria-expanded={isOpen}
        aria-controls="account-options"
        onClick={() => setIsOpen((open) => !open)}
      >
        <UserAvatar name={user.fullName} />
      </button>
      {isOpen && (
        <div className="account-menu" id="account-options" role="group" aria-label="Account options">
          <span className="account-menu-name">{user.fullName}</span>
          <Link className="account-menu-option" to="/profile" onClick={() => setIsOpen(false)}>Profile</Link>
          <button
            className="account-menu-option"
            type="button"
            onClick={() => {
              setIsOpen(false);
              onLogout();
            }}
          >
            Log out
          </button>
        </div>
      )}
    </div>
  );
}

export default function AppShell() {
  const { user, logout, isAdmin } = useAuth();
  const navigate = useNavigate();
  const shellRef = useRef(null);
  const [isDesktop, setIsDesktop] = useState(() => (
    typeof window !== 'undefined' && window.matchMedia('(min-width: 901px)').matches
  ));
  const [isMenuOpen, setIsMenuOpen] = useState(() => (
    typeof window !== 'undefined' && window.matchMedia('(min-width: 901px)').matches
  ));
  const [isFullscreen, setIsFullscreen] = useState(false);
  const [fullscreenError, setFullscreenError] = useState('');

  useEffect(() => {
    const desktopViewport = window.matchMedia('(min-width: 901px)');
    const syncMenuToViewport = (event) => {
      setIsDesktop(event.matches);
      setIsMenuOpen(event.matches);
    };

    desktopViewport.addEventListener('change', syncMenuToViewport);
    return () => desktopViewport.removeEventListener('change', syncMenuToViewport);
  }, []);

  useEffect(() => {
    if (isDesktop || !isMenuOpen) return undefined;

    const closeOnEscape = (event) => {
      if (event.key === 'Escape') setIsMenuOpen(false);
    };
    document.addEventListener('keydown', closeOnEscape);
    return () => document.removeEventListener('keydown', closeOnEscape);
  }, [isDesktop, isMenuOpen]);

  useEffect(() => {
    const updateFullscreenState = () => {
      setIsFullscreen(document.fullscreenElement === shellRef.current);
    };

    document.addEventListener('fullscreenchange', updateFullscreenState);
    return () => document.removeEventListener('fullscreenchange', updateFullscreenState);
  }, []);

  const onLogout = async () => {
    await logout();
    navigate('/login', { replace: true });
  };

  const toggleFullscreen = async () => {
    setFullscreenError('');

    try {
      if (document.fullscreenElement) {
        await document.exitFullscreen();
      } else if (shellRef.current?.requestFullscreen) {
        await shellRef.current.requestFullscreen();
      } else {
        throw new Error('Full screen mode is not supported by this browser.');
      }
    } catch (err) {
      setFullscreenError(err instanceof Error ? err.message : 'Unable to change full screen mode.');
    }
  };

  const closeMenuOnMobileNavigation = () => {
    if (!isDesktop) setIsMenuOpen(false);
  };

  return (
    <div className={`shell${isMenuOpen ? '' : ' menu-closed'}`} ref={shellRef}>
      <header className="topbar">
        <div className="topbar-brand">
          <button
            className="menu-toggle"
            type="button"
            aria-label={isMenuOpen ? 'Close navigation menu' : 'Open navigation menu'}
            aria-expanded={isMenuOpen}
            aria-controls="main-sidebar"
            title={isMenuOpen ? 'Close navigation menu' : 'Open navigation menu'}
            onClick={() => setIsMenuOpen((open) => !open)}
          >
            <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" fill="currentColor" viewBox="0 0 16 16" aria-hidden="true">
              <path d="M14 2a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H2a1 1 0 0 1-1-1V3a1 1 0 0 1 1-1zM2 1a2 2 0 0 0-2 2v10a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V3a2 2 0 0 0-2-2z" />
              <path d="M3 4a1 1 0 0 1 1-1h2a1 1 0 0 1 1 1v8a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1z" />
            </svg>
          </button>
          <div className="brand">
            <span className="brand-mark" aria-hidden="true">
              <svg viewBox="0 0 16 16" focusable="false">
                <path d="M2 4a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v11.5a.5.5 0 0 1-.777.416L7 13.101l-4.223 2.815A.5.5 0 0 1 2 15.5z" />
                <path d="M4.268 1A2 2 0 0 1 6 0h6a2 2 0 0 1 2 2v11.5a.5.5 0 0 1-.777.416L13 13.768V2a1 1 0 0 0-1-1z" />
              </svg>
            </span>
            <span className="brand-name">TaskManager</span>
          </div>
          {isAdmin && <span className="role-lozenge admin-badge">Admin</span>}
        </div>
        <div className="topbar-actions">
          <ThemeToggle />
          <button
            className="fullscreen-toggle"
            type="button"
            aria-label={isFullscreen ? 'Exit full screen' : 'Enter full screen'}
            title={fullscreenError || (isFullscreen ? 'Exit full screen' : 'Enter full screen')}
            onClick={toggleFullscreen}
          >
            <svg viewBox="0 0 20 20" aria-hidden="true">
              {isFullscreen
                ? <path d="M7 3v4H3m14 0h-4V3M3 13h4v4m10-4h-4v4" />
                : <path d="M3 7V3h4m10 4V3h-4M3 13v4h4m10-4v4h-4" />}
            </svg>
          </button>
          {fullscreenError && <span className="fullscreen-error" role="alert">{fullscreenError}</span>}
          <AccountMenu user={user} onLogout={onLogout} />
        </div>
      </header>
      {!isDesktop && isMenuOpen && (
        <button
          className="sidebar-backdrop"
          type="button"
          tabIndex={-1}
          aria-label="Close navigation menu"
          onClick={() => setIsMenuOpen(false)}
        />
      )}
      <aside
        className={`sidebar${isMenuOpen ? ' is-open' : ''}`}
        id="main-sidebar"
        aria-hidden={!isMenuOpen}
      >
        <nav aria-label="Main">
          <NavLink to="/" end onClick={closeMenuOnMobileNavigation}>
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <rect x="3" y="3" width="7" height="7" rx="1" />
              <rect x="14" y="3" width="7" height="7" rx="1" />
              <rect x="3" y="14" width="7" height="7" rx="1" />
              <rect x="14" y="14" width="7" height="7" rx="1" />
            </svg>
            Dashboard
          </NavLink>
          <NavLink to="/tasks" onClick={closeMenuOnMobileNavigation}>
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <path d="M9 6h11M9 12h11M9 18h11" />
              <path d="m3.5 6 1.2 1.2L7 5m-3.5 7 1.2 1.2L7 11m-3.5 7 1.2 1.2L7 17" />
            </svg>
            Tasks
          </NavLink>
          <NavLink to="/profile" onClick={closeMenuOnMobileNavigation}>
            <svg viewBox="0 0 24 24" aria-hidden="true">
              <circle cx="12" cy="8" r="4" />
              <path d="M4 21a8 8 0 0116 0" />
            </svg>
            Profile
          </NavLink>
        </nav>
      </aside>
      <main className="content"><Outlet /></main>
    </div>
  );
}
