import { useCallback, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { billApi, orderApi } from '../../api/virtualFitApi';
import { ErrorNotice, Field, FilterSelect, PageHeader, Pagination, RequestState, Table } from '../../components/Common';
import { SearchFilters, StateBadge, useAdminList } from '../../components/admin/AdminControls';
import Modal from '../../components/Modal';
import OrderSummary from '../../components/OrderSummary';
import useAction from '../../hooks/useAction';
import useRequest from '../../hooks/useRequest';
import { at, deliveries, money, orderStates, paymentStates } from '../../utils/format';

const transitions = { Pending: 'Confirmed', Confirmed: 'Packing', Packing: 'Shipping', Shipping: 'Delivered' };
function OrderEditor({ id, close, saved }) {
  const result = useRequest(useCallback(signal => orderApi.detail(id, signal), [id]));
  const action = useAction();
  const [latest, setLatest] = useState(null);
  const order = latest || result.data;
  return <Modal title="Chi tiết đơn hàng" onClose={close} locked={action.busy} wide>
    <RequestState result={result}>
      {order && <div className="stack">
        <div><strong>{order.customerName}</strong><p>{order.customerPhone}{order.customerEmail && ' · ' + order.customerEmail}</p>
          {order.shippingAddress && <p>{order.shippingAddress}</p>}{order.notes && <p>Ghi chú khách · {order.notes}</p>}
          {order.isDemo && <p className="notice">Đơn mẫu</p>}</div>
        <OrderSummary order={order} />
        {transitions[order.orderStatus] && <form className="stack" key={order.revision} onSubmit={event => {
          event.preventDefault();
          const form = new FormData(event.currentTarget);
          void action.run(async () => {
            setLatest(await orderApi.setStatus(id, { status: form.get('status'), shippingCarrier: form.get('carrier'),
              trackingNumber: form.get('tracking'), note: form.get('note'), expectedRevision: order.revision }));
            saved();
          });
        }}>
          <div className="form-grid">
            <Field label="Chuyển trạng thái"><select name="status"><option value={transitions[order.orderStatus]}>{orderStates[transitions[order.orderStatus]]}</option>
              <option value="Cancelled">Hủy đơn</option></select></Field>
            <Field label="Đơn vị vận chuyển"><select name="carrier" defaultValue={order.shippingCarrier}>
              {deliveries[order.deliveryMethod]?.carriers.map(carrier => <option key={carrier}>{carrier}</option>)}
            </select></Field>
          </div>
          <Field label="Mã vận đơn"><input name="tracking" defaultValue={order.trackingNumber || ''} maxLength={80} /></Field>
          <Field label="Ghi chú giao hàng"><textarea name="note" maxLength={500} /></Field>
          <button className="button primary" disabled={action.busy}>Cập nhật đơn</button>
        </form>}
        {order.billNumber ? <p>Hóa đơn <strong className="mono">{order.billNumber}</strong></p> :
          order.orderStatus !== 'Cancelled' && <button className="button subtle" disabled={action.busy} onClick={() => action.run(async () => {
            const bill = await billApi.issue(id);
            setLatest({ ...order, billNumber: bill.billNumber });
            saved();
          })}>Xuất hóa đơn</button>}
        <ErrorNotice message={action.error} />
      </div>}
    </RequestState>
  </Modal>;
}

export default function AdminOrdersPage() {
  const [params] = useSearchParams();
  const status = params.get('status') || '';
  return <OrdersList key={status} initialStatus={status} />;
}

function OrdersList({ initialStatus }) {
  const list = useAdminList(orderApi.list, { status: initialStatus });
  const [id, setId] = useState(null);
  return <><PageHeader title="Đơn hàng" />
    <SearchFilters list={list} searchLabel="Mã đơn, tên hoặc số điện thoại" statuses={orderStates} extra={
      <FilterSelect label="Thanh toán" value={list.filters.paymentStatus} onChange={value => list.filter('paymentStatus', value)} options={paymentStates} />} />
    <section className="surface"><RequestState result={list.result}>
      <Table headers={['Đơn hàng', 'Người nhận', 'Giao hàng', 'Thanh toán', 'Tổng đơn', 'Thao tác']}>
        {(list.result.data?.items ?? []).map(row => <tr key={row.id}>
          <td><strong className="mono">{row.orderCode}</strong><p className="muted">{at(row.createdAtUtc)}{row.isDemo ? ' · Mẫu' : ''}</p></td>
          <td>{row.customerName}<p className="mono muted">{row.customerPhone}</p></td>
          <td><StateBadge value={row.orderStatus} labels={orderStates} /></td>
          <td><StateBadge value={row.paymentStatus} labels={paymentStates} /></td><td className="mono">{money(row.grandTotal)}</td>
          <td><button className="button subtle" onClick={() => setId(row.id)}>Chi tiết</button></td></tr>)}
      </Table><Pagination result={list.result.data} onChange={list.setPage} />
    </RequestState></section>
    {id && <OrderEditor id={id} close={() => setId(null)} saved={list.result.reload} />}
  </>;
}
