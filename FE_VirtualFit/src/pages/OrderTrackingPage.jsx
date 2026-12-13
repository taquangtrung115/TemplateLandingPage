import { useEffect, useState } from 'react';
import { Link, useLocation, useSearchParams } from 'react-router-dom';
import { orderApi } from '../api/virtualFitApi';
import { ErrorNotice, Field, PageHeader } from '../components/Common';
import PaymentCheckoutModal from '../components/payment/PaymentCheckoutModal';
import OrderSummary from '../components/OrderSummary';
import useAction from '../hooks/useAction';
import { billPath, paths } from '../routes/paths';
import { methods } from '../utils/format';

export default function OrderTrackingPage() {
  const action = useAction();
  const [params] = useSearchParams();
  const { state } = useLocation();
  const code = params.get('orderCode');
  const phone = state?.phone;
  const [order, setOrder] = useState(null);
  const [payOpen, setPayOpen] = useState(false);

  useEffect(() => {
    if (!code || !phone) return;
    const controller = new AbortController();
    orderApi.track(code, phone, controller.signal).then(setOrder).catch(() => {});
    return () => controller.abort();
  }, [code, phone]);

  return <main className="page">
    <PageHeader title="Theo dõi đơn hàng"><Link className="button subtle" to={paths.bills}>Tra cứu hóa đơn</Link></PageHeader>
    <form className="surface filters" onSubmit={event => {
      event.preventDefault();
      const form = new FormData(event.currentTarget);
      setOrder(null);
      void action.run(async signal => setOrder(await orderApi.track(form.get('orderCode').trim(), form.get('phone'), signal)));
    }}>
      <Field label="Mã đơn"><input name="orderCode" defaultValue={code} required maxLength={32} placeholder="VF-…" /></Field>
      <Field label="Số điện thoại đặt hàng"><input name="phone" defaultValue={phone} required type="tel" maxLength={28} /></Field>
      <button className="button primary" disabled={action.busy}>Tìm đơn</button><ErrorNotice message={action.error} />
    </form>
    {order && <section className="surface stack"><OrderSummary order={order} />
      <div className="button-row">
        {order.canConfirmPayment && <button className="button primary" onClick={() => setPayOpen(true)}>{order.orderStatus === 'Cancelled' ? 'Báo đã chuyển tiền' : methods[order.paymentMethod]}</button>}
        {order.billNumber && <Link className="button subtle" to={billPath(order.billNumber)} state={{ phone: order.customerPhone }}>Xem hóa đơn</Link>}
      </div>
    </section>}
    {order && payOpen && <PaymentCheckoutModal order={order} onClose={() => setPayOpen(false)}
      onRecorded={receipt => setOrder(current => ({ ...current, paymentStatus: receipt.paymentStatus, canConfirmPayment: false, billNumber: receipt.billNumber }))} />}
  </main>;
}
