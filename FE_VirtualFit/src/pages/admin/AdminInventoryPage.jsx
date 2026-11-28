import { useCallback, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Plus } from 'lucide-react';
import { catalogApi, inventoryApi } from '../../api/virtualFitApi';
import { Field, FilterSelect, PageHeader, Pagination, RequestState, Table } from '../../components/Common';
import { SearchFilters, StateBadge, Tabs, useAdminList } from '../../components/admin/AdminControls';
import { AdjustmentEditor, ReceiptDetail, ReceiptEditor } from '../../components/admin/InventoryEditors';
import useRequest from '../../hooks/useRequest';
import { at, money, receiptStates } from '../../utils/format';

const movement = { Import: 'Nhập', SaleOut: 'Xuất giao', ReserveHold: 'Giữ đơn', ReserveRelease: 'Giải phóng kho', CustomerReturn: 'Hoàn kho', Adjustment: 'Kiểm kê' };

function StockPanel({ showLow, edit }) {
  const list = useAdminList(inventoryApi.skus, { lowStockOnly: showLow });
  const categories = useRequest(catalogApi.categories);
  return <>
    <SearchFilters list={list} searchLabel="SKU hoặc tên sản phẩm" extra={<>
      <FilterSelect label="Danh mục" value={list.filters.categorySlug} onChange={value => list.filter('categorySlug', value)}
        options={Object.fromEntries((categories.data ?? []).map(row => [row.slug, row.name]))} />
      <label className="check"><input type="checkbox" checked={list.filters.lowStockOnly} onChange={event => list.filter('lowStockOnly', event.target.checked)} /> Sắp hết</label>
    </>} />
    <section className="surface"><RequestState result={list.result}>
      <Table headers={['SKU', 'Sản phẩm', 'Tồn thực tế', 'Đang giữ', 'Khả dụng', 'Giá vốn', 'Thao tác']}>
        {(list.result.data?.items ?? []).map(row => <tr key={row.id}><td className="mono">{row.skuCode}</td>
          <td>{row.productName}<p className="muted">{row.size} · {row.colorName}</p></td>
          <td className="mono">{row.stockQty}</td><td className="mono">{row.reservedQty}</td>
          <td><span className="mono">{row.availableQty}</span>{row.isActive && row.availableQty <= row.reorderPoint && <p className="stock-warning">Sắp hết</p>}</td>
          <td className="mono">{money(row.averageCost)}</td><td><button className="button subtle" onClick={() => edit(row, list.result.reload)}>Kiểm kê</button></td></tr>)}
      </Table><Pagination result={list.result.data} onChange={list.setPage} />
    </RequestState></section>
  </>;
}

function ReceiptsPanel({ openRow, revision }) {
  const load = useCallback((params, signal) => { void revision; return inventoryApi.receipts(params, signal); }, [revision]);
  const list = useAdminList(load);
  return <><SearchFilters list={list} searchLabel="Mã phiếu hoặc nhà cung cấp" statuses={receiptStates} />
    <section className="surface"><RequestState result={list.result}>
      <Table headers={['Phiếu nhập', 'Nhà cung cấp', 'Số lượng', 'Giá trị', 'Trạng thái', 'Thao tác']}>
        {(list.result.data?.items ?? []).map(row => <tr key={row.id}><td><strong className="mono">{row.receiptCode}</strong><p className="muted">{at(row.createdAtUtc)}</p></td>
          <td>{row.supplierName}</td><td className="mono">{row.totalQuantity}</td><td className="mono">{money(row.totalCost)}</td>
          <td><StateBadge value={row.status} labels={receiptStates} /></td>
          <td><button className="button subtle" onClick={() => openRow(row)}>Chi tiết</button></td></tr>)}
      </Table><Pagination result={list.result.data} onChange={list.setPage} />
    </RequestState></section></>;
}

function LedgerPanel() {
  const [filter, setFilter] = useState({});
  const load = useCallback((params, signal) => inventoryApi.ledger({ ...filter, ...params }, signal), [filter]);
  const list = useAdminList(load);
  return <>
    <form className="surface filters" onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      setFilter(Object.fromEntries([...data].filter(([, value]) => value !== '')));
      list.setPage(1);
    }}>
      <Field label="Mã SKU"><input name="skuCode" maxLength={48} /></Field>
      <Field label="Từ ngày"><input name="from" type="date" /></Field><Field label="Đến ngày"><input name="to" type="date" /></Field>
      <button className="button subtle">Lọc</button>
    </form>
    <section className="surface"><RequestState result={list.result}>
      <Table headers={['Thời điểm', 'SKU', 'Biến động', 'Tồn trước → sau', 'Giữ trước → sau', 'Chứng từ', 'Ghi chú']}>
        {(list.result.data?.items ?? []).map(row => <tr key={row.id}>
          <td className="mono">{at(row.createdAtUtc)}</td><td className="mono">{row.skuCode}</td><td>{movement[row.movementType]}</td>
          <td className="mono">{row.beforeStockQty} → {row.afterStockQty}</td><td className="mono">{row.beforeReservedQty} → {row.afterReservedQty}</td>
          <td className="mono">{row.referenceCode}</td><td>{row.note}</td></tr>)}
      </Table><Pagination result={list.result.data} onChange={list.setPage} />
    </RequestState></section>
  </>;
}

export default function AdminInventoryPage() {
  const [params] = useSearchParams();
  const showLow = params.get('lowStockOnly') === 'true';
  const [tab, setTab] = useState('stock');
  const [modal, setModal] = useState(null);
  const [revision, setRevision] = useState(0);
  const close = () => setModal(null);
  const refreshReceipts = () => setRevision(value => value + 1);
  return <><PageHeader title="Tồn kho">
    {tab === 'receipts' && <button className="button primary" onClick={() => setModal({ kind: 'newReceipt' })}><Plus size={18} /> Tạo phiếu nhập</button>}
  </PageHeader>
    <Tabs label="Quản lý tồn kho" options={{ stock: 'Tồn hiện tại', receipts: 'Nhập hàng', ledger: 'Thẻ kho' }} value={tab} setValue={setTab} />
    {tab === 'stock' && <StockPanel key={String(showLow)} showLow={showLow} edit={(sku, reload) => setModal({ kind: 'adjust', sku, reload })} />}
    {tab === 'receipts' && <ReceiptsPanel revision={revision} openRow={row => setModal({ kind: 'receipt', row })} />}
    {tab === 'ledger' && <LedgerPanel />}
    {modal?.kind === 'newReceipt' && <ReceiptEditor close={close} saved={() => { close(); refreshReceipts(); }} />}
    {modal?.kind === 'receipt' && <ReceiptDetail row={modal.row} close={close} saved={refreshReceipts} />}
    {modal?.kind === 'adjust' && <AdjustmentEditor sku={modal.sku} close={close} saved={() => { modal.reload(); close(); }} />}
  </>;
}
