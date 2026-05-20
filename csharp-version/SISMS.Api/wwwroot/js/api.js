// Shared frontend API client + helpers (used by all pages)

const API_BASE = '/api';
const TOKEN_KEY = 'sisms_token';
const USER_KEY = 'sisms_user';

const Auth = {
  get token() { return localStorage.getItem(TOKEN_KEY); },
  get user() {
    const u = localStorage.getItem(USER_KEY);
    return u ? JSON.parse(u) : null;
  },
  save(token, user) {
    localStorage.setItem(TOKEN_KEY, token);
    localStorage.setItem(USER_KEY, JSON.stringify(user));
  },
  clear() {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
  },
  requireLogin() {
    if (!this.token) {
      window.location.href = '/login.html';
      return false;
    }
    return true;
  }
};

async function api(method, path, body) {
  const opts = {
    method,
    headers: { 'Content-Type': 'application/json' }
  };
  if (Auth.token) opts.headers['Authorization'] = `Bearer ${Auth.token}`;
  if (body !== undefined) opts.body = JSON.stringify(body);

  const res = await fetch(API_BASE + path, opts);

  if (res.status === 401) {
    Auth.clear();
    window.location.href = '/login.html';
    return;
  }

  const data = await res.json().catch(() => ({}));
  if (!res.ok) {
    const msg = data.error || `Request failed (${res.status})`;
    const details = data.details ? ': ' + data.details.map(d => d.message).join(', ') : '';
    throw new Error(msg + details);
  }
  return data;
}

function showAlert(message, type = 'error', elementId = 'alert') {
  const el = document.getElementById(elementId);
  if (!el) {
    alert(message);
    return;
  }
  el.className = `alert alert-${type}`;
  el.textContent = message;
  el.style.display = 'block';
  setTimeout(() => { el.style.display = 'none'; }, 4000);
}

function formatMoney(n) {
  return Number(n || 0).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + ' SAR';
}

function formatDate(s) {
  if (!s) return '';
  const d = new Date(s.endsWith('Z') ? s : s + 'Z');
  return d.toLocaleString('en-GB');
}

function renderSidebar(activePage) {
  const user = Auth.user;
  const serverName = window.SERVER_NAME || 'SISMS';
  return `
    <aside class="sidebar">
      <h1>SISMS</h1>
      <div class="subtitle">${serverName}</div>
      <nav>
        <a href="/products.html" class="${activePage === 'products' ? 'active' : ''}">📦 Products</a>
        <a href="/sales.html" class="${activePage === 'sales' ? 'active' : ''}">💰 Sales</a>
        <a href="/reports.html" class="${activePage === 'reports' ? 'active' : ''}">📊 Reports</a>
      </nav>
      <div class="user-info">
        <div><strong>${user?.username || 'guest'}</strong></div>
        <div style="opacity:0.7;font-size:12px;">${user?.role || ''}</div>
        <button class="logout-btn" onclick="logout()">Sign out</button>
      </div>
    </aside>
  `;
}

function logout() {
  Auth.clear();
  window.location.href = '/login.html';
}
