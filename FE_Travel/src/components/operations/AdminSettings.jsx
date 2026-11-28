import { useCallback, useState } from 'react';
import { travelApi } from '../../api/travel-api.js';
import { useSave } from '../../hooks/use-operations.js';
import { useResource } from '../../hooks/use-resource.js';
import { providerLabel } from '../../utils/presentation.js';
import { QueueState } from './QueueState.jsx';

const fields = [
  ['brand', 'Tên hãng tour', 'text', 100], ['phone', 'Hotline', 'tel', 40], ['email', 'Email', 'email', 254], ['hours', 'Giờ hỗ trợ', 'text', 150],
  ['zaloUrl', 'Liên kết Zalo OA', 'url', 500], ['facebookUrl', 'Liên kết Facebook Page', 'url', 500], ['messengerUrl', 'Liên kết Messenger', 'url', 500],
];

export default function AdminSettings() {
  const [saved, setSaved] = useState(false);
  const load = useCallback(signal => travelApi.settings(signal), []);
  const settings = useResource(load, 'settings');
  const form = useSave(() => setSaved(true));
  function handleSubmit(event) {
    event.preventDefault();
    const data = Object.fromEntries(new FormData(event.currentTarget));
    for (const [key] of fields) if (key !== 'brand' && !data[key].trim()) data[key] = null;
    data.guideBufferMinutes = Number(data.guideBufferMinutes);
    setSaved(false);
    form.save(() => travelApi.save('settings', null, data));
  }
  return <div className="section-flow">
    <QueueState state={settings} />
    {settings.data && <form className="surface form-stack" onSubmit={handleSubmit} onChange={() => setSaved(false)}>
      <h2>Liên hệ và lịch hướng dẫn viên</h2>
      <div className="form-grid">
        {fields.map(([key, label, type, max]) => <label key={key}>{label}<input name={key} type={type}
          maxLength={max} required={key === 'brand'} defaultValue={settings.data[key] || ''} /></label>)}
        <label>Thời gian đệm giữa hai chuyến (phút)<input type="number" name="guideBufferMinutes" min="0" max="1440"
          defaultValue={settings.data.guideBufferMinutes} required /></label>
      </div>
      {form.error && <p className="notice" role="alert">{form.error}</p>}
      {saved && <p role="status">Đã lưu cài đặt.</p>}
      <button className="action" disabled={form.busy}>Lưu cài đặt</button>
    </form>}
    {settings.data && <div className="surface"><h2>Thanh toán</h2>
      <p>{settings.data.providers.length ? settings.data.providers.map(provider => providerLabel[provider]).join(' · ') : 'Chưa cấu hình cổng thanh toán cho tenant.'}</p>
    </div>}
  </div>;
}
