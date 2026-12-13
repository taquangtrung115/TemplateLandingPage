const tenantPattern = /^[a-z0-9][a-z0-9-]{1,62}$/;
const configuredApi = (import.meta.env.VITE_API_BASE_URL || "").trim();

export function workspaceBase(pathname = window.location.pathname) {
  return pathname.match(/^\/t\/([a-z0-9][a-z0-9-]{1,62})(?:\/|$)/)?.[0].replace(/\/$/, "") || "";
}

export function workspaceKey() {
  const key = workspaceBase().slice(3) || (import.meta.env.VITE_REELMARK_TENANT_KEY || "").trim();
  return tenantPattern.test(key) ? key : "";
}

const apiOrigin = () => new URL(configuredApi || window.location.origin, window.location.origin).origin;

export function scopeRequest(path, key = workspaceKey()) {
  if (!key) throw new Error("Trang chưa được cấu hình workspace.");
  return apiOrigin() + (path === "/auth/login" ? "/api/v1/auth/login" : `/t/${key}/api/v1/reelmark${path}`);
}

export function assertCurrentScope(key) {
  if (workspaceKey() !== key) throw new DOMException("Workspace đã thay đổi.", "AbortError");
}

export function productImageUrl(input, key = workspaceKey()) {
  if (!input || typeof input !== "string" || /[\\\u0000-\u001f]/.test(input) || input.trim().startsWith("//")) return "";
  try {
    const origin = apiOrigin();
    const url = new URL(input.trim(), origin + "/");
    const local = ["localhost", "127.0.0.1", "[::1]"].includes(url.hostname);
    if (url.username || url.password || (url.protocol !== "https:" && !(url.protocol === "http:" && (local || url.origin === origin)))) return "";
    if (url.origin === origin) {
      if (url.pathname.startsWith("/api/v1/quoting/product-images/")) {
        if (!tenantPattern.test(key)) return "";
        url.pathname = `/t/${key}${url.pathname}`;
      }
      if (url.pathname.startsWith("/t/") && !url.pathname.startsWith(`/t/${key}/api/v1/quoting/`)) return "";
    }
    return url.href;
  } catch { return ""; }
}

async function request(path, { data, signal, token, method = data === undefined ? "GET" : "POST" } = {}) {
  const tenant = workspaceKey();
  const response = await fetch(scopeRequest(path, tenant), {
    method, signal, cache: "no-store", credentials: "omit",
    headers: { Accept: "application/json", ...(data === undefined ? {} : { "Content-Type": "application/json" }),
      ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: data === undefined ? undefined : JSON.stringify(data),
  });
  const payload = await response.json().catch(() => null);
  assertCurrentScope(tenant);
  if (!response.ok || !payload || payload.isSuccess === false) {
    const errors = payload?.errors?.map?.(error => error.message).filter(Boolean).join(" ");
    const message = payload?.error?.message || errors || (response.status === 429
      ? "Bạn gửi quá nhiều yêu cầu. Vui lòng thử lại sau ít phút."
      : "TVS chưa thể xử lý yêu cầu lúc này. Vui lòng thử lại.");
    throw Object.assign(new Error(message), { status: response.status });
  }
  return payload.value;
}

export const reelmarkService = {
  products: (page, signal) => request(`/products?page=${page}`, { signal }),
  sendInquiry: (data, signal) => request("/inquiries", { data, signal }),
  login: (data, signal) => request("/auth/login", { data, signal }),
  inquiries: (page, token, signal, status = "") => request(`/admin/inquiries?page=${page}${status ? "&status=" + encodeURIComponent(status) : ""}`, { signal, token }),
  setInquiryStatus: (item, status, token) => request(`/admin/inquiries/${item.id}`, {
    method: "PUT", token, data: { status, expectedRevision: item.revision },
  }),
  content: signal => request("/content", { signal }),
  adminContent: (token, signal) => request("/admin/content", { signal, token }),
  saveContent: (data, token, signal) => request("/admin/content", { data, token, signal, method: "PUT" }),
};
