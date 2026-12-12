// Cliente de la API. La sesión viaja en una cookie HttpOnly (el JS nunca ve el token de sesión).
// Para POST/PUT/DELETE se envía el token anti-CSRF en el header X-XSRF-TOKEN.

export class ApiError extends Error {
  constructor(status, data) {
    super(data?.detail || data?.title || 'Ocurrió un error. Intenta de nuevo.');
    this.status = status;
    this.errors = normalizeErrors(data?.errors);
  }
}

// "Dni" -> "dni", "Telefonos[0]" -> "telefonos", "" -> "" (errores generales)
function normalizeErrors(errors) {
  const out = {};
  for (const [k, v] of Object.entries(errors || {})) {
    const key = k.replace(/\[.*\]$/, '');
    const name = key ? key.charAt(0).toLowerCase() + key.slice(1) : '';
    out[name] = [...(out[name] || []), ...v];
  }
  return out;
}

let csrf = null;
let onUnauthorized = () => {};
export const setUnauthorizedHandler = (fn) => { onUnauthorized = fn; };
export const resetCsrf = () => { csrf = null; };

async function getCsrf() {
  if (!csrf) {
    const res = await fetch('/api/auth/csrf', { credentials: 'same-origin' });
    csrf = (await res.json()).token;
  }
  return csrf;
}

async function request(method, url, body) {
  const headers = {};
  const opts = { method, headers, credentials: 'same-origin' };
  if (method !== 'GET') headers['X-XSRF-TOKEN'] = await getCsrf();
  if (body instanceof FormData) opts.body = body; // el navegador pone el boundary
  else if (body !== undefined) {
    headers['Content-Type'] = 'application/json';
    opts.body = JSON.stringify(body);
  }

  const res = await fetch(url, opts);
  if (res.status === 204) return null;
  let data = null;
  try { data = await res.json(); } catch { /* sin cuerpo */ }

  if (!res.ok) {
    if (res.status === 401) onUnauthorized();
    throw new ApiError(res.status, data);
  }
  return data;
}

export const api = {
  get: (url) => request('GET', url),
  post: (url, body) => request('POST', url, body),
  put: (url, body) => request('PUT', url, body),
  del: (url) => request('DELETE', url),
};
