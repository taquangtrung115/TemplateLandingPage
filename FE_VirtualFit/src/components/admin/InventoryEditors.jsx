import { useCallback, useState } from 'react';
import { Plus, X } from 'lucide-react';
import { inventoryApi } from '../../api/virtualFitApi';
import { ErrorNotice, Field, RequestState, Table } from '../Common';
import Modal from '../Modal';
import useAction from '../../hooks/useAction';
import useRequest from '../../hooks/useRequest';
import { at, money, receiptStates } from '../../utils/format';

export function AdjustmentEditor({ sku, close, saved }) {
  const action = useAction();
  return <Modal title={'Kiểm kê · ' + sku.skuCode} onClose={close} locked={action.busy}>
    <form className="stack" onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      void action.run(async () => {
        await inventoryApi.adjust({ variantSkuId: sku.id, expectedRevision: sku.revision, deltaQty: Number(data.get('delta')), note: data.get('note') });
        saved();
      });
    }}>
      <p>{sku.productName} · Tồn {sku.stockQty} · Đang giữ {sku.reservedQty}</p>
      <Field label="Số lượng tăng hoặc giảm"><input name="delta" type="number" required min={sku.reservedQty - sku.stockQty} max={1000000 - sku.stockQty} /></Field>
      <Field label="Lý do"><textarea name="note" maxLength={500} required /></Field>
      <ErrorNotice message={action.error} /><button className="button primary" disabled={action.busy}>Lưu điều chỉnh</button>
    </form>
  </Modal>;
}

export function ReceiptEditor({ close, saved }) {
  const action = useAction();
  const [search, setSearch] = useState('');
  const [query, setQuery] = useState('');
  const [skuId, setSkuId] = useState('');
  const [items, setItems] = useState([]);
  const options = useRequest(useCallback(signal => inventoryApi.skus({ search: query, pageSize: 100 }, signal), [query]));
  const choices = options.data?.items.filter(row => row.isActive && !items.some(item => item.sku.id === row.id)) ?? [];
  const total = items.reduce((sum, row) => sum + Number(row.quantity) * Number(row.unitCost), 0);
  const change = (id, key, value) => setItems(current => current.map(row => row.sku.id === id ? { ...row, [key]: value } : row));
  return <Modal title="Tạo phiếu nhập hàng" onClose={close} locked={action.busy} wide>
    <form className="stack" onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      void action.run(async () => {
        await inventoryApi.createReceipt({ supplierName: data.get('supplier'), supplierPhone: data.get('phone'),
          warehouseLocation: data.get('warehouse'), note: data.get('note'),
          items: items.map(row => ({ variantSkuId: row.sku.id, quantity: Number(row.quantity), unitCost: Number(row.unitCost) })) });
        saved();
      });
    }}>
      <div className="form-grid">
        <Field label="Nhà cung cấp"><input name="supplier" required maxLength={140} /></Field>
        <Field label="Điện thoại"><input name="phone" type="tel" maxLength={28} /></Field>
      </div>
      <Field label="Vị trí kho"><input name="warehouse" maxLength={250} /></Field>
      <Field label="Ghi chú"><textarea name="note" maxLength={1000} /></Field>
      <fieldset className="stack"><legend>SKU nhập hàng</legend>
        <div className="filters">
          <Field label="Tìm theo SKU hoặc sản phẩm"><input value={search} maxLength={120} onChange={event => setSearch(event.target.value)}
            onKeyDown={event => { if (event.key === 'Enter') { event.preventDefault(); setQuery(search); setSkuId(''); } }} /></Field>
          <button type="button" className="button subtle" onClick={() => { setQuery(search); setSkuId(''); }}>Tìm</button>
        </div>
        <RequestState result={options}>
          <div className="filters">
            <Field label="Chọn SKU"><select value={skuId} onChange={event => setSkuId(event.target.value)}>
              <option value="">Chọn biến thể</option>{choices.map(row => <option key={row.id} value={row.id}>{row.skuCode} · {row.productName}</option>)}
            </select></Field>
            <button type="button" className="button subtle" disabled={!skuId || items.length >= 50} onClick={() => {
              const sku = choices.find(row => row.id === skuId);
              if (!sku) return;
              setItems(current => [...current, { sku, quantity: 1, unitCost: sku.averageCost }]);
              setSkuId('');
            }}><Plus size={17} /> Thêm dòng</button>
          </div>
        </RequestState>
        {items.map(({ sku, quantity, unitCost }) => <div className="receipt-editor-line" key={sku.id}>
          <div><strong className="mono">{sku.skuCode}</strong><p>{sku.productName} · {sku.size} / {sku.colorName}</p></div>
          <Field label="Số lượng"><input type="number" required min="1" max="1000000" value={quantity} onChange={event => change(sku.id, 'quantity', event.target.value)} /></Field>
          <Field label="Giá nhập"><input type="number" required min="0" max="1000000000" step=".01" value={unitCost} onChange={event => change(sku.id, 'unitCost', event.target.value)} /></Field>
          <button className="icon-button" type="button" aria-label={'Bỏ ' + sku.skuCode} onClick={() => setItems(current => current.filter(row => row.sku.id !== sku.id))}><X size={18} /></button>
        </div>)}
      </fieldset>
      <div className="total-line grand-total"><span>Tổng phiếu nhập</span><strong className="mono">{money(total)}</strong></div>
      <ErrorNotice message={action.error} /><button className="button primary" disabled={!items.length || action.busy}>Lưu phiếu nháp</button>
    </form>
  </Modal>;
}

export function ReceiptDetail({ row, close, saved }) {
  const action = useAction();
  const [decision, setDecision] = useState(null);
  const [receipt, setReceipt] = useState(row);
  return <Modal title={receipt.receiptCode} onClose={close} locked={action.busy} wide>
    <div className="stack">
      <div><p><strong>{receipt.supplierName}</strong>{receipt.supplierPhone && ' · ' + receipt.supplierPhone}</p>
        <p>{receiptStates[receipt.status]} · {at(receipt.createdAtUtc)} {receipt.warehouseLocation && ' · ' + receipt.warehouseLocation}</p>
        {receipt.note && <p>{receipt.note}</p>}</div>
      <Table headers={['SKU', 'Sản phẩm', 'Số lượng', 'Giá nhập', 'Thành tiền']}>
        {receipt.items.map(item => <tr key={item.id}><td className="mono">{item.skuCode}</td><td>{item.productName} · {item.size} / {item.colorName}</td>
          <td className="mono">{item.quantity}</td><td className="mono">{money(item.unitCost)}</td><td className="mono">{money(item.lineTotal)}</td></tr>)}
      </Table>
      <div className="total-line grand-total"><span>Tổng · {receipt.totalQuantity} sản phẩm</span><strong className="mono">{money(receipt.totalCost)}</strong></div>
      <ErrorNotice message={action.error} />
      {receipt.status === 'Draft' && (decision ? <div className="stack">
        <p>{decision === 'complete' ? 'Xác nhận nhập số lượng trên phiếu vào kho?' : 'Xác nhận hủy phiếu nhập nháp?'}</p>
        <div className="button-row">
          <button className={'button ' + (decision === 'complete' ? 'primary' : 'danger')} disabled={action.busy} onClick={() => action.run(async () => {
            setReceipt(await inventoryApi.setReceiptStatus(receipt, decision)); setDecision(null); saved();
          })}>Xác nhận</button><button className="button subtle" disabled={action.busy} onClick={() => setDecision(null)}>Quay lại</button>
        </div>
      </div> : <div className="button-row">
        <button className="button primary" onClick={() => setDecision('complete')}>Hoàn tất nhập kho</button>
        <button className="button subtle" onClick={() => setDecision('cancel')}>Hủy phiếu</button>
      </div>)}
    </div>
  </Modal>;
}
