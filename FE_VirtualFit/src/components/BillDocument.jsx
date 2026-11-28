import { Printer } from 'lucide-react';
import { at, billStates, methods, money, paymentStates } from '../utils/format';
import { Table } from './Common';

export default function BillDocument({ bill }) {
  return <article className="surface bill-document stack">
    <header className="receipt-head">
      <div><p className="wordmark">VirtualFit<span> Studio</span></p><h2>Hóa đơn bán hàng</h2><p className="mono">{bill.billNumber}</p></div>
      <button type="button" onClick={() => window.print()} className="button subtle no-print"><Printer size={17} /> In hóa đơn</button>
    </header>
    <div className="form-grid">
      <div><strong>{bill.customerName}</strong><p>{bill.customerPhone}</p>{bill.shippingAddress && <p>{bill.shippingAddress}</p>}</div>
      <div><strong>{billStates[bill.billingStatus]} · {paymentStates[bill.paymentStatus]}</strong>
        <p>{at(bill.issuedAtUtc)}</p><p className="mono">{bill.orderCode}</p></div>
    </div>
    {bill.voidReason && <p className="notice">Lý do hủy · {bill.voidReason}</p>}
    <Table headers={['SKU', 'Sản phẩm', 'Size / màu', 'SL', 'Đơn giá', 'Chiết khấu', 'Thành tiền']}>
      {bill.details.map(row => <tr key={row.id}><td className="mono">{row.skuCode}</td><td>{row.itemName}</td><td>{row.size} / {row.colorName}</td>
        <td className="mono">{row.quantity}</td><td className="mono">{money(row.unitPrice)}</td>
        <td className="mono">{money(row.discountAmount)}</td><td className="mono">{money(row.lineTotal)}</td></tr>)}
    </Table>
    <dl className="bill-totals">
      <div><dt>Tạm tính</dt><dd>{money(bill.subTotal)}</dd></div><div><dt>Phí giao</dt><dd>{money(bill.shippingFee)}</dd></div>
      <div><dt>Chiết khấu</dt><dd>{money(bill.discountAmount)}</dd></div><div><dt>VAT ({bill.vatRate}%)</dt><dd>{money(bill.vatAmount)}</dd></div>
      <div className="grand-total"><dt>Tổng thanh toán</dt><dd>{money(bill.grandTotal)}</dd></div><div><dt>Đã thu</dt><dd>{money(bill.paidAmount)}</dd></div>
    </dl>
    <div><strong>{methods[bill.paymentMethod]}</strong>
      {bill.payments.map(row => <p className="mono" key={row.transactionCode}>{row.providerTransId || row.transactionCode} · {money(row.amount)}</p>)}
    </div>
  </article>;
}
