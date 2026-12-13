import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { reelmarkService, workspaceKey } from "../services/reelmark-service.js";
import { purposes, routes } from "../utilities/routes.js";
import { usePageMeta } from "../hooks/usePageMeta.js";
import AdminContentEditor from "../components/AdminContentEditor.jsx";
import { useContent } from "../components/ContentProvider.jsx";

const statuses = { New: "Mới", InProgress: "Đang xử lý", Closed: "Đã đóng" };
const formatTime = new Intl.DateTimeFormat("vi-VN", { dateStyle: "short", timeStyle: "short", timeZone: "Asia/Ho_Chi_Minh" });
const purposeLabels = new Map([
  ...purposes,
  ["distribution", "Hợp tác phân phối thực phẩm"],
  ["market-development", "Phát triển thị trường"],
  ["chain-operations", "Vận hành chuỗi"],
  ["other", "Nội dung khác"],
]);
function storedToken(key, value) {
  try {
    if (value === undefined) return sessionStorage.getItem(key) || "";
    if (value) sessionStorage.setItem(key, value);
    else sessionStorage.removeItem(key);
  } catch { /* Embedded browsers can restrict session storage. */ }
  return "";
}

export default function AdminInquiriesPage() {
  // #region State and data
  usePageMeta("Yêu cầu liên hệ Reelmark");
  const storageKey = `reelmark:admin:${workspaceKey()}`;
  const { partners } = useContent();
  const [token, setToken] = useState(() => storedToken(storageKey));
  const [page, setPage] = useState(1);
  const [status, setStatus] = useState("");
  const [busy, setBusy] = useState(false);
  const [revision, refresh] = useState(0);
  const [section, setSection] = useState("inquiries");
  const [data, setData] = useState(null);
  const [error, setError] = useState("");
  const [signingIn, setSigningIn] = useState(false);
  const loginController = useRef(null);

  useEffect(() => () => loginController.current?.abort(), []);
  useEffect(() => {
    if (!token) return;
    const controller = new AbortController();
    setData(null);
    setError("");
    reelmarkService.inquiries(page, token, controller.signal, status).then(value => {
      if (!controller.signal.aborted) setData(value);
    }).catch(failure => {
      if (controller.signal.aborted) return;
      if (failure.status === 401 || failure.status === 403) {
        storedToken(storageKey, "");
        setToken("");
      }
      setError(failure.message);
    });
    return () => controller.abort();
  }, [page, storageKey, token, status, revision]);

  async function updateStatus(item, next) {
    setBusy(true);
    try {
      await reelmarkService.setInquiryStatus(item, next, token);
      if (status && data.items.length === 1 && page > 1) setPage(page - 1);
      refresh(value => value + 1);
    } catch (failure) {
      setError(failure.message);
    } finally {
      setBusy(false);
    }
  }
  // #endregion

  // #region Session
  async function login(event) {
    event.preventDefault();
    if (loginController.current) return;
    const controller = new AbortController();
    loginController.current = controller;
    const values = Object.fromEntries(new FormData(event.currentTarget));
    setSigningIn(true);
    setError("");
    try {
      const result = await reelmarkService.login(values, controller.signal);
      if (!result?.token) throw new Error("Chưa nhận được phiên đăng nhập.");
      if (controller.signal.aborted) return;
      storedToken(storageKey, result.token);
      setToken(result.token);
    } catch (failure) {
      if (!controller.signal.aborted) setError(failure.message);
    } finally {
      loginController.current = null;
      if (!controller.signal.aborted) setSigningIn(false);
    }
  }

  function logout() {
    storedToken(storageKey, "");
    setData(null);
    setPage(1);
    setError("");
    setToken("");
  }
  // #endregion

  return <section className="section reelmark-inbox">
    <div className="section-head"><h1>Quản trị Reelmark</h1><Link className="text-link" to={routes.home}>Trang khách</Link></div>
    {error && <p className="form-error" role="alert">{error}</p>}
    {!token ? <form className="contact-form" onSubmit={login}>
      <h2>Đăng nhập quản trị</h2>
      <label className="field">Email <input name="email" type="email" autoComplete="username" required /></label>
      <label className="field">Mật khẩu <input name="password" type="password" autoComplete="current-password" required /></label>
      <button className="pill pill--green" disabled={signingIn}>{signingIn ? "Đang đăng nhập…" : "Đăng nhập"}</button>
    </form> : <>
      <button className="pill pill--outline" type="button" disabled={busy} onClick={logout}>Đăng xuất</button>
      <div className="category-tabs" aria-label="Quản trị Reelmark">
        {[["inquiries", "Yêu cầu"], ["recipes", "Bài viết"], ["partners", "Hợp tác"], ["images", "Ảnh sản phẩm"], ["contactChannels", "Kênh liên hệ"]].map(([key, label]) =>
          <button key={key} type="button" aria-pressed={section === key} onClick={() => setSection(key)}>{label}</button>)}
      </div>
      {section !== "inquiries" && <AdminContentEditor token={token} section={section} />}
      {section === "inquiries" && <div className="category-tabs">
        <select aria-label="Trạng thái yêu cầu" disabled={busy} value={status} onChange={event => { setStatus(event.target.value); setPage(1); }}>
          <option value="">Tất cả trạng thái</option>
          {Object.entries(statuses).map(([key, label]) => <option key={key} value={key}>{label}</option>)}
        </select>
        <button type="button" disabled={busy} onClick={() => refresh(value => value + 1)}>Tải lại</button>
      </div>}
      {section === "inquiries" && !data && !error && <p role="status">Đang tải yêu cầu…</p>}
      {section === "inquiries" && data && <>
        <h2>Yêu cầu liên hệ</h2>
        {!data.items.length && <p>Chưa có yêu cầu liên hệ</p>}
        {data.items.map(item => <article className="contact-form" key={item.id}>
          <h2>{item.name}</h2><p><time dateTime={item.createdAtUtc}>{formatTime.format(new Date(item.createdAtUtc))}</time></p>
          <p>{item.email}{item.phone && ` · ${item.phone}`}{item.company && ` · ${item.company}`}</p>
          <p>{purposeLabels.get(item.need) || partners.find(partner => partner.key === item.need)?.label || item.need}{item.productName && ` · ${item.productName}`}</p>
          {item.message && <p className="inquiry-message">{item.message}</p>}
          <p>{statuses[item.status]}{item.assignee && " · " + item.assignee}</p>
          <div className="category-tabs">
            {item.status === "New" && <button disabled={busy} onClick={() => updateStatus(item, "InProgress")}>Nhận xử lý</button>}
            {item.status === "InProgress" && item.isMine && <>
              <button disabled={busy} onClick={() => updateStatus(item, "Closed")}>Đóng yêu cầu</button>
              <button disabled={busy} onClick={() => updateStatus(item, "New")}>Trả lại</button>
            </>}
            {item.status === "Closed" && <button disabled={busy} onClick={() => updateStatus(item, "New")}>Mở lại</button>}
          </div>
        </article>)}
        <div className="load-more">
          <button className="pill pill--outline" type="button" disabled={page === 1} onClick={() => setPage(page - 1)}>Trang trước</button>
          <button className="pill pill--outline" type="button" disabled={!data.hasMore} onClick={() => setPage(page + 1)}>Trang sau</button>
        </div>
      </>}
    </>}
  </section>;
}
