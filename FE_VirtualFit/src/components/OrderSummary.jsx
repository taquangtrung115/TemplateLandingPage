import { Check } from 'lucide-react';
import { at, deliveries, methods, money, orderStates, paymentStates } from '../utils/format';
import { Table } from './Common';

const trajectory = ['Pending', 'Confirmed', 'Packing', 'Shipping', 'Delivered'];

export default function OrderSummary({ order }) {
  const cancelled = order.orderStatus === 'Cancelled';
  const lastReached = cancelled ? order.shipmentLogs.slice().reverse().find(log => log.toStatus !== 'Cancelled')?.toStatus : order.orderStatus;
  const active = trajectory.indexOf(lastReached);
  return <div className="stack">
    <div className="section-heading"><strong className="mono">{order.orderCode}</strong><strong>{paymentStates[order.paymentStatus]}</strong></div>
    {cancelled && order.canConfirmPayment && <p className="notice">Đã hết thời gian giữ hàng. Không chuyển tiền thêm. Nếu đã trả, hãy báo giao dịch để cửa hàng đối soát hoàn tiền.</p>}
    {!cancelled && order.canConfirmPayment && order.holdUntilUtc && <p className="notice">Giữ hàng đến {at(order.holdUntilUtc)}. Hãy gửi xác nhận ngay sau khi chuyển tiền.</p>}
    <ol className="order-steps" aria-label="Trạng thái giao hàng">
      {trajectory.map((state, index) => <li key={state} className={index <= active ? 'reached' : ''} aria-current={!cancelled && index === active ? 'step' : undefined}>
        <span aria-hidden="true">{index < active ? <Check size={14} /> : index + 1}</span>{orderStates[state]}
      </li>)}
      {cancelled && <li className="cancelled" aria-current="step"><span>×</span>{orderStates.Cancelled}</li>}
    </ol>
    <dl className="info-grid">
      <div><dt>Giao hàng</dt><dd>{deliveries[order.deliveryMethod]?.label}</dd></div>
      <div><dt>Đơn vị vận chuyển</dt><dd>{order.shippingCarrier || '—'} {order.trackingNumber && <span className="mono">· {order.trackingNumber}</span>}</dd></div>
      <div><dt>Thanh toán</dt><dd>{methods[order.paymentMethod]}</dd></div>
      <div><dt>Tổng đơn</dt><dd className="mono">{money(order.grandTotal)}</dd></div>
    </dl>
    <Table headers={['SKU', 'Sản phẩm', 'Size / màu', 'SL', 'Thành tiền']}>
      {order.items.map(row => <tr key={row.id}><td className="mono">{row.skuCode}</td><td>{row.productName}</td><td>{row.size} / {row.colorName}</td>
        <td className="mono">{row.quantity}</td><td className="mono">{money(row.lineTotal)}</td></tr>)}
    </Table>
    {order.shipmentLogs.length > 0 && <section className="stack">
      <h3>Lịch sử đơn hàng</h3>
      <ul className="shipment-logs">{order.shipmentLogs.slice().reverse().map((row, index) =>
        <li key={row.createdAtUtc + ':' + index}><time className="mono">{at(row.createdAtUtc)}</time>
          <div><strong>{orderStates[row.toStatus]}</strong>{row.locationOrNote && <p>{row.locationOrNote}</p>}</div></li>)}</ul>
    </section>}
  </div>;
}
