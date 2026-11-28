import { useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft, Check, PackageCheck } from 'lucide-react';
import { orderApi, paymentApi } from '../api/virtualFitApi';
import { cartLines, useCart } from '../contexts/CartContext';
import { billPath, paths, trackingPath } from '../routes/paths';
import { deliveries, methods, money, paymentStates } from '../utils/format';
import useAction from '../hooks/useAction';
import useRequest from '../hooks/useRequest';
import { ErrorNotice, Field, PageHeader, RequestState } from '../components/Common';
import PaymentCheckoutModal from '../components/payment/PaymentCheckoutModal';

export default function CheckoutPage() {
  const config = useRequest(paymentApi.config);
  const cart = useCart();
  const action = useAction();
  const [details, setDetails] = useState(null);
  const [editing, setEditing] = useState(true);
  const [delivery, setDelivery] = useState('StandardShipping');
  const [placed, setPlaced] = useState(null);
  const [payOpen, setPayOpen] = useState(false);
  const retry = useRef(null);
  const shipping = deliveries[delivery];
  const total = cart.subtotal + shipping.fee;

  function capture(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    setDetails({
      customerName: form.get('customerName'), customerPhone: form.get('customerPhone'), customerEmail: form.get('customerEmail'),
      shippingAddress: form.get('shippingAddress') || null, deliveryMethod: delivery, shippingCarrier: form.get('shippingCarrier'),
      notes: form.get('notes'),
    });
    setEditing(false);
  }

  function place(event) {
    event.preventDefault();
    const paymentMethod = new FormData(event.currentTarget).get('paymentMethod');
    void action.run(async () => {
      const payload = { ...details, paymentMethod, items: cartLines(cart.items), expectedGrandTotal: total };
      const key = JSON.stringify(payload);
      if (retry.current?.key !== key) {
        const check = await cart.validate(cart.items);
        if (check.unavailable.length) throw new Error('Kho vừa thay đổi. Về giỏ hàng để điều chỉnh số lượng.');
        if (check.priceChanged) throw new Error('Giá vừa thay đổi. Xem lại tổng thanh toán rồi xác nhận lại.');
        retry.current = { key, id: crypto.randomUUID() };
      }
      const order = await orderApi.checkout({ ...payload, checkoutRequestId: retry.current.id });
      setPlaced(order);
      setPayOpen(order.canConfirmPayment);
      cart.clear();
    });
  }

  if (placed) return <main className="page narrow">
    <PageHeader title="Đã tiếp nhận đơn hàng" />
    <section className="surface stack">
      <PackageCheck size={32} aria-hidden="true" /><strong className="mono">{placed.orderCode}</strong>
      <p>{paymentStates[placed.paymentStatus]} · <strong className="mono">{money(placed.grandTotal)}</strong></p>
      <div className="button-row">
        {placed.canConfirmPayment && <button className="button primary" onClick={() => setPayOpen(true)}>Mở thanh toán</button>}
        <Link className="button subtle" to={trackingPath(placed.orderCode)} state={{ phone: placed.customerPhone }}>Theo dõi đơn</Link>
        {placed.billNumber && <Link className="button subtle" to={billPath(placed.billNumber)} state={{ phone: placed.customerPhone }}>Xem hóa đơn</Link>}
      </div>
    </section>
    {payOpen && <PaymentCheckoutModal order={placed} onClose={() => setPayOpen(false)}
      onRecorded={receipt => setPlaced(current => ({ ...current, paymentStatus: receipt.paymentStatus, billNumber: receipt.billNumber, canConfirmPayment: false }))} />}
  </main>;

  if (!cart.items.length) return <main className="page narrow"><PageHeader title="Đặt hàng" />
    <p className="surface">Giỏ hàng đang trống. <Link to={paths.shop}>Chọn sản phẩm</Link></p>
  </main>;

  return <main className="page">
    <PageHeader title="Đặt hàng"><Link className="button subtle" to={paths.cart}><ArrowLeft size={17} /> Giỏ hàng</Link></PageHeader>
    <div className="checkout-grid">
      <section className="surface">
        {!editing && details ? <>
          <div className="section-heading"><h2>Thanh toán</h2><button className="button subtle" disabled={action.busy} onClick={() => setEditing(true)}>Sửa thông tin nhận</button></div>
          <p className="muted">{details.customerName} · {details.customerPhone} · {shipping.label}</p>
          <RequestState result={config}>
            {config.data && <form className="stack" onSubmit={place}>
              <fieldset><legend>Phương thức thanh toán</legend>
                {['MoMo', 'BankVietQr', 'Cod'].filter(method => method === 'Cod' || (method === 'MoMo' ? config.data.momoEnabled : config.data.bankEnabled)).map(method =>
                  <label key={method} className="radio-choice"><input type="radio" name="paymentMethod" value={method} defaultChecked={method === 'Cod'} required />
                    {methods[method]}{config.data.isDemo && method !== 'Cod' ? ' · mẫu' : ''}</label>)}
              </fieldset>
              <ErrorNotice message={action.error} />
              <button className="button primary" disabled={action.busy}><Check size={18} /> Xác nhận đặt hàng</button>
            </form>}
          </RequestState>
        </> : <form className="stack" onSubmit={capture}>
          <h2>Thông tin nhận hàng</h2>
          <div className="form-grid"><Field label="Họ tên"><input name="customerName" autoComplete="name" required maxLength={140} defaultValue={details?.customerName} /></Field>
            <Field label="Số điện thoại"><input name="customerPhone" type="tel" autoComplete="tel" required maxLength={28} defaultValue={details?.customerPhone} /></Field></div>
          <Field label="Email"><input name="customerEmail" type="email" autoComplete="email" maxLength={254} defaultValue={details?.customerEmail} /></Field>
          <div className="form-grid">
            <Field label="Phương thức giao"><select value={delivery} onChange={event => setDelivery(event.target.value)}>
              {Object.entries(deliveries).map(([key, item]) => <option key={key} value={key}>{item.label} · {money(item.fee)}</option>)}
            </select></Field>
            <Field label="Đơn vị vận chuyển"><select key={delivery} name="shippingCarrier" defaultValue={details?.deliveryMethod === delivery ? details.shippingCarrier : undefined}>
              {shipping.carriers.map(carrier => <option key={carrier}>{carrier}</option>)}
            </select></Field>
          </div>
          {delivery !== 'StorePickup' && <Field label="Địa chỉ giao"><input name="shippingAddress" autoComplete="street-address" required maxLength={500} defaultValue={details?.shippingAddress} /></Field>}
          <Field label="Ghi chú đơn hàng"><textarea name="notes" maxLength={1000} defaultValue={details?.notes} /></Field>
          <button className="button primary">Chọn thanh toán</button>
        </form>}
      </section>
      <aside className="surface stack checkout-summary"><h2>Đơn hàng</h2>
        {cart.items.map(row => <div className="total-line" key={row.id}><span>{row.productName} × {row.quantity}</span><span className="mono">{money(row.unitPrice * row.quantity)}</span></div>)}
        <div className="total-line"><span>Phí giao</span><span className="mono">{money(shipping.fee)}</span></div>
        <div className="total-line grand-total"><strong>Tổng thanh toán</strong><strong className="mono">{money(total)}</strong></div>
      </aside>
    </div>
  </main>;
}
