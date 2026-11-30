const API_URL = (import.meta.env.VITE_API_URL || 'https://localhost:7123/api').replace(/\/$/, '');
export const TASK_HUB_URL = `${API_URL.replace(/\/api$/i, '')}/hubs/tasks`;

const TOKEN_KEY = 'tm_token';
const USER_KEY = 'tm_user';
export const SESSION_STORAGE_EVENT = 'session:storage-changed';

function getStorage() {
  try {
    return window.localStorage;
  } catch {
    return null;
  }
}

function readStorage(key) {
  const storage = getStorage();
  if (!storage) return { available: false, value: null };
  try {
    return { available: true, value: storage.getItem(key) };
  } catch {
    return { available: false, value: null };
  }
}

function parseUser(value) {
  if (value === null) return { valid: true, user: null };
  try {
    return { valid: true, user: JSON.parse(value) };
  } catch {
    return { valid: false, user: null };
  }
}

const storedToken = readStorage(TOKEN_KEY);
const storedUser = parseUser(readStorage(USER_KEY).value);
let memoryToken = storedToken.available ? storedToken.value : null;
let memoryUser = storedUser.valid ? storedUser.user : null;

if (typeof window !== 'undefined') {
  window.addEventListener('storage', (event) => {
    if (event.key === null || event.key === TOKEN_KEY) {
      memoryToken = event.key === null ? null : event.newValue;
    }
    if (event.key === null || event.key === USER_KEY) {
      const { valid, user } = parseUser(event.key === null ? null : event.newValue);
      memoryUser = valid ? user : null;
    }
    if (event.key === null || event.key === TOKEN_KEY || event.key === USER_KEY) {
      window.dispatchEvent(new Event(SESSION_STORAGE_EVENT));
    }
  });
}

export const session = {
  token: () => {
    const stored = readStorage(TOKEN_KEY);
    if (stored.available) memoryToken = stored.value;
    return memoryToken;
  },
  user: () => {
    const stored = readStorage(USER_KEY);
    if (stored.available) {
      const parsed = parseUser(stored.value);
      memoryUser = parsed.valid ? parsed.user : null;
    }
    return memoryUser;
  },
  save: (token, user) => {
    memoryToken = token;
    memoryUser = user;
    const storage = getStorage();
    if (!storage) return;
    try {
      storage.setItem(USER_KEY, JSON.stringify(user));
      storage.setItem(TOKEN_KEY, token);
    } catch {
      try {
        storage.removeItem(TOKEN_KEY);
        storage.removeItem(USER_KEY);
      } catch {
        // The in-memory session remains available for this tab.
      }
    }
  },
  clear: (expectedToken) => {
    if (expectedToken !== undefined && session.token() !== expectedToken) return false;
    memoryToken = null;
    memoryUser = null;
    const storage = getStorage();
    if (storage) {
      try {
        storage.removeItem(TOKEN_KEY);
        storage.removeItem(USER_KEY);
      } catch {
        // The in-memory session is still cleared for this tab.
      }
    }
    return true;
  },
};

export class ApiError extends Error {
  constructor(message, status, errors) {
    super(message);
    this.status = status;
    this.errors = errors; // { field: [messages] } when the API sends validation details
  }
}

export function decodeJwt(token) {
  try {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    return JSON.parse(atob(payload));
  } catch {
    return {};
  }
}

// Accepts either a user object or the full auth response and returns a consistent shape.
// If your backend uses different field names, adjust them here only.
export function normalizeUser(raw = {}, token) {
  const u = raw.user ?? raw;
  const claims = token ? decodeJwt(token) : {};
  const roleClaim =
    claims.role ?? claims['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];
  let roles = u.roles ?? (u.role ? [u.role] : roleClaim ?? []);
  roles = Array.isArray(roles) ? roles : [roles];
  return {
    id: u.id ?? u.userId ?? claims.sub,
    fullName: u.fullName ?? u.name ?? u.userName ?? claims.name ?? u.email ?? 'User',
    email: u.email ?? claims.email ?? '',
    roles,
  };
}

async function request(path, { method = 'GET', body, multipart = false, responseType = 'json' } = {}) {
  const token = session.token();
  let res;
  try {
    res = await fetch(`${API_URL}${path}`, {
      method,
      headers: {
        ...(!multipart ? { 'Content-Type': 'application/json' } : {}),
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
      body: body ? (multipart ? body : JSON.stringify(body)) : undefined,
    });
  } catch {
    throw new ApiError('Cannot reach the server. Check that the API is running.', 0);
  }

  if (res.ok) {
    if (responseType === 'blob') return res.blob();
    const text = await res.text();
    if (responseType === 'text') return text;
    return text ? JSON.parse(text) : null;
  }

  let problem = {};
  try { problem = await res.json(); } catch { /* non-JSON error body */ }

  const errors = problem.errors && !Array.isArray(problem.errors) ? problem.errors : undefined;
  const firstFieldError = errors ? Object.values(errors).flat()[0] : undefined;
  const message =
    problem.message || problem.detail ||
    (errors ? firstFieldError : problem.title) ||
    (res.status === 401 ? 'Please log in again.' : 'Request failed.');

  if (res.status === 401 && token && !path.startsWith('/auth/login')) {
    window.dispatchEvent(new CustomEvent('auth:expired', { detail: { token } }));
  }
  throw new ApiError(message, res.status, errors);
}

// ---- Auth module endpoints (matches AuthController: register, login, logout) ----
export const authApi = {
  // POST /api/auth/register
  register: ({ fullName, email, password }) =>
    request('/auth/register', { method: 'POST', body: { fullName, email, password } }),
  // POST /api/auth/login
  login: ({ email, password }) =>
    request('/auth/login', { method: 'POST', body: { email, password } }),
  // POST /api/auth/logout (requires the JWT)
  logout: () => request('/auth/logout', { method: 'POST' }),
};

// ---- Tasks module endpoints ----
const qs = (obj = {}) => {
  const p = new URLSearchParams();
  Object.entries(obj).forEach(([k, v]) => { if (v !== '' && v != null) p.set(k, v); });
  const s = p.toString();
  return s ? `?${s}` : '';
};

export const tasksApi = {
  list: (filters) => request(`/tasks${qs(filters)}`),              // GET    /api/tasks
  get: (id) => request(`/tasks/${id}`),                            // GET    /api/tasks/{id}
  create: (data) => request('/tasks', { method: 'POST', body: data }),
  update: (id, data) => request(`/tasks/${id}`, { method: 'PUT', body: data }),
  setStatus: (id, status) => request(`/tasks/${id}/status`, { method: 'PATCH', body: { status } }),
  remove: (id) => request(`/tasks/${id}`, { method: 'DELETE' }),
  exportCsv: () => request('/tasks/export', { responseType: 'blob' }),
  importCsv: (file) => {
    const formData = new FormData();
    formData.append('file', file);
    return request('/tasks/import', {
      method: 'POST',
      body: formData,
      multipart: true,
      responseType: 'text',
    });
  },
};
export const categoriesApi = { list: () => request('/categories') };
export const usersApi = {
  list: () => request('/users'),
  me: () => request('/users/me'),
};
export const dashboardApi = { summary: () => request('/dashboard/summary') };
