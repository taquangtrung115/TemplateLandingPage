import { useEffect, useState } from "react";
import { client } from "../api/client";
import { getApplicationName } from "../applications";
import "./AutomationJobs.css";

const url = "/platform/automation/jobs";
const formatDate = new Intl.DateTimeFormat("vi-VN", {
  timeZone: "Asia/Ho_Chi_Minh", dateStyle: "short", timeStyle: "short",
});
const statusText = { succeeded: "Thành công", skipped: "Bỏ qua", failed: "Lỗi", running: "Đang chạy" };

function JobForm({ job, onSaved }) {
  const [form, setForm] = useState(job);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState(null);
  const dirty = ["enabled", "localTime", "intervalDays", "monthDay", "quantity"]
    .some(key => form[key] !== job[key]);
  const cadence = job.cadence === "annual" ? "Hàng năm" : job.cadence === "monthly" ? "Hàng tháng"
    : job.cadence === "interval" ? "Theo chu kỳ" : "Hàng ngày";

  function change(field, value) {
    setForm(current => ({ ...current, [field]: value }));
    setMessage(null);
  }

  async function save(event) {
    event.preventDefault();
    setBusy(true);
    setMessage(null);
    try {
      await client.put(url + "/" + encodeURIComponent(job.key), {
        revision: job.revision,
        enabled: form.enabled,
        localTime: form.localTime,
        intervalDays: Number(form.intervalDays),
        monthDay: Number(form.monthDay),
        quantity: Number(form.quantity),
      });
      await onSaved(job.key);
    } catch (error) {
      setMessage(error.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <article className="bento-box automation-card">
      <header>
        <p className="automation-app">{getApplicationName(job.appKey)} · {cadence}</p>
        <h2>{job.title}</h2>
        <p>{job.description}</p>
      </header>
      <form onSubmit={save}>
        <fieldset disabled={busy} className="automation-fields">
          <label className="automation-toggle">
            <input type="checkbox" checked={form.enabled} onChange={event => change("enabled", event.target.checked)} />
            Bật lịch chạy
          </label>
          <label>Giờ chạy
            <input type="time" value={form.localTime} required onChange={event => change("localTime", event.target.value)} />
          </label>
          {job.cadence === "interval" && <label>Số ngày giữa các lần chạy
            <input type="number" min="1" max="30" required value={form.intervalDays}
              onChange={event => change("intervalDays", event.target.value)} />
          </label>}
          {["monthly", "annual"].includes(job.cadence) && <label>{job.cadence === "annual" ? "Ngày trong tháng Một" : "Ngày trong tháng"}
            <input type="number" min="1" max="28" required value={form.monthDay}
              onChange={event => change("monthDay", event.target.value)} />
          </label>}
          {job.adjustableQuantity && <label>{job.key === "hrm-year-start" ? "Số ngày phép năm mặc định" : "Số bản ghi mỗi lần"}
            <input type="number" min="1" max="20" required value={form.quantity}
              onChange={event => change("quantity", event.target.value)} />
          </label>}
        </fieldset>
        <div className="automation-save">
          <span>{job.nextRunAt ? "Lần tới " + formatDate.format(new Date(job.nextRunAt)) : "Lịch đang tắt"}</span>
          <button type="submit" className="portal-primary" disabled={busy || !dirty}>
            {busy ? "Đang lưu…" : "Lưu cấu hình"}
          </button>
        </div>
        {message && <p role="alert" className="portal-error">{message}</p>}
      </form>
      <details>
        <summary>Lịch sử 5 lần chạy gần nhất</summary>
        {job.runs.length === 0 ? <p>Chưa có lần chạy.</p> : <ul>
          {job.runs.map((run, index) => <li key={run.startedAt + index}>
            <time dateTime={run.startedAt}>{formatDate.format(new Date(run.startedAt))}</time>
            <strong>{statusText[run.status] || run.status}</strong>
            {run.affected !== null && <span>{run.affected} bản ghi</span>}
            {run.detail && <span>{run.detail}</span>}
          </li>)}
        </ul>}
      </details>
    </article>
  );
}

export default function AutomationJobs() {
  const [jobs, setJobs] = useState(null);
  const [filter, setFilter] = useState("");
  const [message, setMessage] = useState(null);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    const abort = new AbortController();
    client.get(url, { signal: abort.signal }).then(setJobs).catch(error => {
      if (!abort.signal.aborted) setMessage({ error: true, text: error.message });
    });
    return () => abort.abort();
  }, []);

  async function reload(savedKey) {
    setLoading(true);
    setMessage(null);
    try {
      setJobs(await client.get(url));
      if (savedKey) setMessage({ text: "Đã lưu cấu hình job." });
    } catch (error) {
      setMessage({ error: true, text: error.message });
    } finally {
      setLoading(false);
    }
  }

  const appKeys = [...new Set(jobs?.map(job => job.appKey) ?? [])];
  const visible = jobs?.filter(job => !filter || job.appKey === filter) ?? [];
  return (
    <div className="automation-page">
      <div className="automation-toolbar">
        <p>Workspace <strong>personal</strong> · Giờ Việt Nam (UTC+7)</p>
        <label>Ứng dụng
          <select value={filter} onChange={event => setFilter(event.target.value)}>
            <option value="">Tất cả ứng dụng</option>
            {appKeys.map(key => <option key={key} value={key}>{getApplicationName(key)}</option>)}
          </select>
        </label>
        <button type="button" className="portal-secondary" onClick={() => reload()} disabled={loading}>Làm mới</button>
      </div>
      {message && <p className={message.error ? "portal-notice portal-error" : "portal-notice"}
        role={message.error ? "alert" : "status"}>{message.text}</p>}
      {!jobs && !message && <p role="status">Đang tải lịch chạy…</p>}
      {jobs && visible.length === 0 && <p>Chưa có job cho ứng dụng này.</p>}
      <div className="automation-grid">
        {visible.map(job => <JobForm key={job.key + ":" + job.revision} job={job} onSaved={reload} />)}
      </div>
    </div>
  );
}
