import { useEffect, useState } from 'react';
import { Link, useLocation, useParams } from 'react-router-dom';
import { billApi } from '../api/virtualFitApi';
import { ErrorNotice, Field, PageHeader } from '../components/Common';
import BillDocument from '../components/BillDocument';
import useAction from '../hooks/useAction';
import { paths } from '../routes/paths';

export default function BillDetailPage() {
  const { billNumber } = useParams();
  const { state } = useLocation();
  const [bill, setBill] = useState(null);
  const action = useAction();

  function lookup(code, phone, signal) {
    const query = code.toUpperCase().startsWith('VF-') ? { orderCode: code, phone } : { billNumber: code, phone };
    return billApi.track(query, signal);
  }

  useEffect(() => {
    if (!billNumber || !state?.phone) return;
    const controller = new AbortController();
    lookup(billNumber, state.phone, controller.signal).then(setBill).catch(() => {});
    return () => controller.abort();
  }, [billNumber, state?.phone]);

  return <main className="page receipt-page">
    <div className="no-print"><PageHeader title="Tra cứu hóa đơn"><Link to={paths.track} className="button subtle">Theo dõi đơn</Link></PageHeader></div>
    <form className="surface filters no-print" onSubmit={event => {
      event.preventDefault();
      const form = new FormData(event.currentTarget);
      setBill(null);
      void action.run(async signal => setBill(await lookup(form.get('code').trim(), form.get('phone'), signal)));
    }}>
      <Field label="Mã hóa đơn hoặc mã đơn"><input name="code" defaultValue={billNumber} placeholder="HD-… hoặc VF-…" required maxLength={32} /></Field>
      <Field label="Số điện thoại đặt hàng"><input name="phone" type="tel" defaultValue={state?.phone} required maxLength={28} /></Field>
      <button className="button primary" disabled={action.busy}>Tra cứu</button>
      <ErrorNotice message={action.error} />
    </form>
    {bill && <BillDocument bill={bill} />}
  </main>;
}
