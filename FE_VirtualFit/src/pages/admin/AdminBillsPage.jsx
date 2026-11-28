import { useCallback, useState } from 'react';
import { billApi } from '../../api/virtualFitApi';
import { ErrorNotice, Field, PageHeader, Pagination, RequestState, Table } from '../../components/Common';
import { SearchFilters, StateBadge, useAdminList } from '../../components/admin/AdminControls';
import BillDocument from '../../components/BillDocument';
import Modal from '../../components/Modal';
import useAction from '../../hooks/useAction';
import useRequest from '../../hooks/useRequest';
import { at, billStates, money, paymentStates } from '../../utils/format';

function AdminBillDetail({ id, close, saved }) {
  const result = useRequest(useCallback(signal => billApi.detail(id, signal), [id]));
  const action = useAction();
  const [voiding, setVoiding] = useState(false);
  const [updated, setUpdated] = useState(null);
  const bill = updated || result.data;
  return <Modal title="Chi tiết hóa đơn" wide onClose={close} locked={action.busy}>
    <RequestState result={result}>{bill && <>
      <BillDocument bill={bill} />
      {bill.billingStatus === 'Issued' && (voiding ? <form className="stack no-print" onSubmit={event => {
        event.preventDefault();
        const form = new FormData(event.currentTarget);
        void action.run(async () => {
          setUpdated(await billApi.void(id, { reason: form.get('reason'), expectedRevision: bill.revision }));
          setVoiding(false);
          saved();
        });
      }}>
        <Field label="Lý do hủy"><textarea name="reason" required maxLength={500} /></Field>
        <ErrorNotice message={action.error} />
        <div className="button-row"><button className="button danger" disabled={action.busy}>Xác nhận hủy</button>
          <button type="button" className="button subtle" onClick={() => setVoiding(false)} disabled={action.busy}>Quay lại</button></div>
      </form> : <button className="button subtle no-print" onClick={() => setVoiding(true)}>Hủy hóa đơn</button>)}
    </>}</RequestState>
  </Modal>;
}

export default function AdminBillsPage() {
  const list = useAdminList(billApi.list);
  const [id, setId] = useState(null);
  return <><PageHeader title="Hóa đơn" />
    <SearchFilters list={list} searchLabel="Mã hóa đơn, mã đơn, khách hàng" statuses={billStates} />
    <section className="surface"><RequestState result={list.result}>
      <Table headers={['Hóa đơn', 'Khách hàng', 'Trạng thái', 'Thanh toán', 'Tổng', 'Đã thu', 'Thao tác']}>
        {(list.result.data?.items ?? []).map(row => <tr key={row.id}>
          <td><strong className="mono">{row.billNumber}</strong><p className="mono muted">{row.orderCode} · {at(row.issuedAtUtc)}</p></td>
          <td>{row.customerName}</td><td><StateBadge value={row.billingStatus} labels={billStates} /></td>
          <td><StateBadge value={row.paymentStatus} labels={paymentStates} /></td><td className="mono">{money(row.grandTotal)}</td>
          <td className="mono">{money(row.paidAmount)}</td><td><button className="button subtle" onClick={() => setId(row.id)}>Xem & in</button></td></tr>)}
      </Table><Pagination result={list.result.data} onChange={list.setPage} />
    </RequestState></section>
    {id && <AdminBillDetail id={id} close={() => setId(null)} saved={list.result.reload} />}
  </>;
}
