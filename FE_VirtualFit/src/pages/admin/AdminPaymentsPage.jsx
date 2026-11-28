import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { paymentApi } from '../../api/virtualFitApi';
import { ErrorNotice, Field, FilterSelect, PageHeader, Pagination, RequestState, Table } from '../../components/Common';
import { SearchFilters, StateBadge, Tabs, useAdminList } from '../../components/admin/AdminControls';
import Modal from '../../components/Modal';
import useAction from '../../hooks/useAction';
import useRequest from '../../hooks/useRequest';
import { at, methods, money, paymentStates } from '../../utils/format';
import { vietQrBanks } from '../../utils/vietQr';

const channels = { MoMo: methods.MoMo, BankVietQr: 'VietQR' };
const statuses = { PendingVerify: paymentStates.PendingVerify, Verified: paymentStates.Verified, Rejected: paymentStates.Rejected };

function ReconcileDialog({ row, close, saved }) {
  const action = useAction();
  const [verify, setVerify] = useState(true);
  return <Modal title={'Đối soát · ' + row.transactionCode} onClose={close} locked={action.busy}>
    <div className="info-grid">
      <div><p className="muted">Đơn hàng</p><strong className="mono">{row.orderCode}</strong></div>
      <div><p className="muted">Số tiền</p><strong className="mono">{money(row.amount)}</strong></div>
      <div><p className="muted">Kênh nhận</p><strong>{row.providerName}</strong><p className="mono">{row.destinationAccount}</p></div>
      <div><p className="muted">Nội dung</p><strong className="mono">{row.transferMemo}</strong></div>
    </div>
    {row.note && <p>Ghi chú khách · {row.note}</p>}
    {row.status === 'PendingVerify' ? <form className="stack" onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      void action.run(async () => {
        await paymentApi.verify(row.id, { isVerified: verify, providerTransId: data.get('providerTransId'),
          staffNote: data.get('staffNote'), expectedRevision: row.revision });
        saved();
      });
    }}>
      <Field label="Kết quả"><select value={verify ? 'verify' : 'reject'} onChange={event => setVerify(event.target.value === 'verify')}>
        <option value="verify">Xác nhận đã nhận tiền</option><option value="reject">Từ chối xác nhận</option>
      </select></Field>
      {verify && <Field label="Mã giao dịch từ bên nhận"><input name="providerTransId" defaultValue={row.providerTransId || ''} maxLength={80} required /></Field>}
      <Field label={verify ? 'Ghi chú đối soát' : 'Lý do từ chối'}><textarea name="staffNote" maxLength={500} required={!verify} /></Field>
      <ErrorNotice message={action.error} />
      <button className={'button ' + (verify ? 'primary' : 'danger')} disabled={action.busy}>{verify ? 'Ghi nhận đã thu' : 'Từ chối giao dịch'}</button>
    </form> : <div className="stack"><StateBadge value={row.status} labels={statuses} />
      <p className="mono">{row.providerTransId || '—'} · {at(row.verifiedAtUtc)}</p>{row.staffNote && <p>{row.staffNote}</p>}</div>}
  </Modal>;
}

function Transactions({ status }) {
  const list = useAdminList(paymentApi.list, { status });
  const [row, setRow] = useState(null);
  return <>
    <SearchFilters list={list} statuses={statuses} searchLabel="Mã giao dịch hoặc mã đơn" extra={
      <FilterSelect label="Kênh thanh toán" value={list.filters.channel} onChange={value => list.filter('channel', value)} options={channels} />} />
    <section className="surface"><RequestState result={list.result}>
      <Table headers={['Giao dịch', 'Đơn hàng', 'Kênh', 'Số tiền', 'Trạng thái', 'Thao tác']}>
        {(list.result.data?.items ?? []).map(item => <tr key={item.id}>
          <td><strong className="mono">{item.transactionCode}</strong><p className="muted">{at(item.createdAtUtc)}</p></td>
          <td className="mono">{item.orderCode}</td><td>{channels[item.channel]}</td><td className="mono">{money(item.amount)}</td>
          <td><StateBadge value={item.status} labels={statuses} /></td><td><button className="button subtle" onClick={() => setRow(item)}>
            {item.status === 'PendingVerify' ? 'Đối soát' : 'Xem'}
          </button></td></tr>)}
      </Table><Pagination result={list.result.data} onChange={list.setPage} />
    </RequestState></section>
    {row && <ReconcileDialog row={row} close={() => setRow(null)} saved={() => { setRow(null); list.result.reload(); }} />}
  </>;
}

const momoFields = [['momoPartnerName', 'Tên ví', 'text'], ['momoPhone', 'Số điện thoại ví', 'tel'],
  ['momoQrImageUrl', 'URL ảnh QR HTTPS', 'url'], ['momoPayLinkTemplate', 'Liên kết thanh toán MoMo', 'text']];
const bankFields = [['bankName', 'Tên ngân hàng'], ['bankAccountNumber', 'Số tài khoản'], ['bankAccountName', 'Chủ tài khoản'], ['bankBranch', 'Chi nhánh']];

function PaymentSettings() {
  const result = useRequest(paymentApi.config);
  const action = useAction();
  const [updated, setUpdated] = useState(null);
  const config = updated || result.data;
  return <section className="surface">
    <RequestState result={result}>{config && <form className="stack" key={config.revision} onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      void action.run(async () => {
        setUpdated(await paymentApi.saveConfig({ ...Object.fromEntries(data), momoEnabled: data.has('momoEnabled'),
          bankEnabled: data.has('bankEnabled'), expectedRevision: config.revision }));
      });
    }}>
      {config.isDemo && <p className="notice">Đang dùng tài khoản mẫu. Nhập thông tin nhận tiền thật hoặc tắt kênh trước khi lưu.</p>}
      <div className="form-grid"><Field label="Tên cửa hàng"><input name="storeName" required maxLength={140} defaultValue={config.storeName} /></Field>
        <Field label="Hotline"><input name="hotline" type="tel" defaultValue={config.hotline || ''} /></Field></div>
      <Field label="Địa chỉ"><input name="address" maxLength={500} defaultValue={config.address || ''} /></Field>
      <fieldset className="stack"><legend>MoMo</legend>
        <label className="check"><input type="checkbox" name="momoEnabled" defaultChecked={config.momoEnabled} /> Bật MoMo</label>
        <div className="form-grid">{momoFields.map(([key, label, type]) =>
          <Field key={key} label={label}><input name={key} type={type} defaultValue={config[key] || ''} /></Field>)}</div>
        <p className="muted">Liên kết MoMo hỗ trợ biến <code>{'{amount}'}</code> và <code>{'{memo}'}</code>.</p>
      </fieldset>
      <fieldset className="stack"><legend>Ngân hàng VietQR</legend>
        <label className="check"><input type="checkbox" name="bankEnabled" defaultChecked={config.bankEnabled} /> Bật VietQR</label>
        <Field label="Ngân hàng"><select name="bankCode" defaultValue={config.bankCode || ''}><option value="">Chọn ngân hàng</option>
          {Object.entries(vietQrBanks).map(([code, bank]) => <option key={code} value={code}>{bank.name}</option>)}</select></Field>
        <div className="form-grid">{bankFields.map(([key, label]) =>
          <Field key={key} label={label}><input name={key} maxLength={key === 'bankAccountNumber' ? 19 : 140} defaultValue={config[key] || ''} /></Field>)}</div>
      </fieldset>
      <ErrorNotice message={action.error} />
      {updated && <p className="notice" role="status">Đã lưu cấu hình thanh toán.</p>}
      <button className="button primary" disabled={action.busy}>Lưu cấu hình</button>
    </form>}</RequestState>
  </section>;
}

export default function AdminPaymentsPage() {
  const [params] = useSearchParams();
  const status = params.get('status') || '';
  const [tab, setTab] = useState('transactions');
  return <><PageHeader title="Thanh toán" />
    <Tabs label="Quản lý thanh toán" options={{ transactions: 'Đối soát', config: 'Cấu hình kênh' }} value={tab} setValue={setTab} />
    {tab === 'transactions' ? <Transactions key={status} status={status} /> : <PaymentSettings />}
  </>;
}
