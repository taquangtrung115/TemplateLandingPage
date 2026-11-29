import { useEffect, useState } from "react";
import { tenantApi } from "../api/tenantApi";
import Field from "./Field";
import { getApplicationName } from "../applications";
import "./TenantAudit.css";

const labels = {
  WorkspaceCreated: "Tạo workspace", WorkspaceLocked: "Khóa workspace", WorkspaceUnlocked: "Mở khóa workspace",
  WorkspaceRenamed: "Đổi tên workspace", WorkspaceDeleted: "Xóa workspace", ApplicationConfigured: "Cấu hình ứng dụng",
  ApplicationDisabled: "Tắt ứng dụng", ApplicationPurged: "Gỡ app kèm xóa dữ liệu",
  WorkspaceRoleChanged: "Đổi quyền workspace", ApplicationRoleChanged: "Đổi quyền ứng dụng",
  ApplicationRoleRemoved: "Gỡ quyền ứng dụng", MemberPasswordReset: "Đặt lại mật khẩu",
};

const formatDate = new Intl.DateTimeFormat("vi-VN", {
  dateStyle: "medium", timeStyle: "medium", timeZone: "Asia/Ho_Chi_Minh",
});

export default function TenantAudit() {
  const [filters, setFilters] = useState({ tenantKey: "", action: "", page: 1 });
  const [revision, setRevision] = useState(0);
  const [result, setResult] = useState(null);
  const [error, setError] = useState("");

  useEffect(() => {
    const controller = new AbortController();
    setResult(null);
    setError("");
    tenantApi.audit(filters, controller.signal).then(data => {
      if (!controller.signal.aborted) setResult(data);
    }).catch(failure => {
      if (!controller.signal.aborted) setError(failure.message);
    });
    return () => controller.abort();
  }, [filters, revision]);

  function search(event) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    setFilters({ tenantKey: String(fields.get("tenantKey")).trim().toLowerCase(), action: String(fields.get("action")), page: 1 });
  }

  return <section className="bento-box tenant-audit">
    <form className="tenant-audit-filters" onSubmit={search}>
      <Field label="Mã workspace" name="tenantKey" maxLength={63} placeholder="Tất cả workspace" />
      <label className="tenant-audit-select">Thao tác<select name="action"><option value="">Tất cả thao tác</option>
        {Object.entries(labels).map(([code, label]) => <option key={code} value={code}>{label}</option>)}
      </select></label>
      <button className="portal-primary" type="submit">Lọc nhật ký</button>
    </form>
    {error && <div role="alert" className="portal-notice portal-error">{error}{" "}
      <button type="button" className="portal-secondary" onClick={() => setRevision(value => value + 1)}>Thử lại</button></div>}
    {!result && !error && <p role="status">Đang tải nhật ký…</p>}
    {result?.items.length === 0 && <p>Chưa có thao tác khớp bộ lọc.</p>}
    {result?.items.length > 0 && <ol className="tenant-audit-list">
      {result.items.map(item => <li key={item.id}>
        <div><strong>{labels[item.action] || item.action}</strong>
          <p><code>{item.tenantKey}</code>{item.appKey && " · " + getApplicationName(item.appKey)}</p></div>
        <div><time dateTime={item.occurredAtUtc}>{formatDate.format(new Date(item.occurredAtUtc))}</time>
          <p>Người thực hiện · {item.actorName || item.actorUserId || "Hệ thống"}</p>
          {item.subjectUserId && <p>Tài khoản · {item.subjectName || item.subjectUserId}</p>}</div>
        {(item.previousValue || item.newValue) && <dl>
          {item.previousValue && <div><dt>Trước</dt><dd>{item.previousValue}</dd></div>}
          {item.newValue && <div><dt>Sau</dt><dd>{item.newValue}</dd></div>}
        </dl>}
      </li>)}
    </ol>}
    {(filters.page > 1 || result?.hasMore) && <div className="tenant-audit-filters">
      <button className="portal-secondary" type="button" disabled={filters.page === 1 || !result}
        onClick={() => setFilters(current => ({ ...current, page: current.page - 1 }))}>Trang trước</button>
      <span>Trang {filters.page}</span>
      <button className="portal-secondary" type="button" disabled={!result?.hasMore}
        onClick={() => setFilters(current => ({ ...current, page: current.page + 1 }))}>Trang sau</button>
    </div>}
  </section>;
}
