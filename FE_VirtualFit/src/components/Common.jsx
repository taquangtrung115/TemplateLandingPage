import { UiverseLoader } from '@oneportal/uiverse-ui';

export function RequestState({ result, children }) {
  if (result.loading) return <div className="loading"><UiverseLoader label="Đang tải" /></div>;
  if (result.error) return <div className="notice error" role="alert">{result.error}
    {result.reload && <button className="button subtle" onClick={result.reload}>Tải lại</button>}
  </div>;
  return children;
}

export function PageHeader({ title, children }) {
  return <header className="page-header"><h1>{title}</h1>{children}</header>;
}

export function Field({ label, children }) {
  return <label className="field"><span>{label}</span>{children}</label>;
}

export function ErrorNotice({ message }) {
  return message && <p className="notice error" role="alert">{message}</p>;
}

export function FilterSelect({ label, value, onChange, options, empty = 'Tất cả' }) {
  return <Field label={label}><select value={value || ''} onChange={event => onChange(event.target.value)}>
    {empty && <option value="">{empty}</option>}
    {Object.entries(options).map(([key, name]) => <option key={key} value={key}>{name}</option>)}
  </select></Field>;
}

export function Pagination({ result, onChange }) {
  if (!result || result.total <= result.pageSize) return null;
  const pages = Math.ceil(result.total / result.pageSize);
  return <nav className="pagination" aria-label="Phân trang">
    <button className="button subtle" disabled={result.page <= 1} onClick={() => onChange(result.page - 1)}>Trước</button>
    <span>{result.page} / {pages}</span>
    <button className="button subtle" disabled={result.page >= pages} onClick={() => onChange(result.page + 1)}>Sau</button>
  </nav>;
}

export function Table({ headers, children, empty = 'Chưa có dữ liệu' }) {
  return <div className="table-scroll"><table><thead><tr>{headers.map(header => <th key={header} scope="col">{header}</th>)}</tr></thead>
    <tbody>{Array.isArray(children) && !children.length ? <tr><td colSpan={headers.length}>{empty}</td></tr> : children}</tbody>
  </table></div>;
}
