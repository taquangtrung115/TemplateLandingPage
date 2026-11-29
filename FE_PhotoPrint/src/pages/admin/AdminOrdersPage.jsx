import { useCallback, useState } from 'react';
import { Clock3, Eye, Search } from 'lucide-react';
import { UiverseBadge, UiverseButton, UiverseInput } from '@oneportal/uiverse-ui';
import { photoOrderApi } from '../../api/photoOrderApi';
import { photoAssetUrl } from '../../api/photoUploadApi';
import { OrderStates, parseArray } from '../../models/photoPrint';
import { formatMoney } from '../../utils/photoPricing';
import { evaluatePhotoPrintQuality } from '../../utils/photoQuality';
import { paymentStatuses } from '../../utils/vietQr';
import useRequest from '../../hooks/useRequest';
import useDebounce from '../../hooks/useDebounce';
import useAction from '../../hooks/useAction';
import PageHeading from '../../components/common/PageHeading';
import ProtectedPhoto from '../../components/common/ProtectedPhoto';
import RequestState from '../../components/common/RequestState';
import Pagination from '../../components/common/Pagination';
import Modal from '../../components/common/Modal';
import StateEditor from './StateEditor';

const pageSize = 20;
const offlinePaymentName = { Cash: 'Thanh toán tiền mặt', Deposit: 'Tất toán đơn đặt cọc' };
const qualityLabels = { Review: 'Chờ kiểm file', NeedsFiles: 'Cần bổ sung file', Approved: 'File đã duyệt' };
const qualityLabel = order => qualityLabels[order.fileQualityState] ||
  (order.requiresFileReview && ['Pending', 'FileChecking'].includes(order.status) ? qualityLabels.Review : '');

function OrderItem({ item }) {
  return <section className="panel form-stack"><div><h3>{item.productName}</h3>
    <p>{item.sizeLabel || item.widthCm + ' × ' + item.heightCm + ' cm'} · {item.surfaceName} · {item.quantity} bản</p>
    {item.finishingSummary && <p>{item.finishingSummary}</p>}
    {item.productOptions?.coverType && <p>{item.productOptions.coverType} · {item.productOptions.pageCount} trang</p>}
    {item.sendAlbumLater && <p>Khách gửi album gốc sau khi đặt. {photoAssetUrl(item.albumUrl) && <a className="text-link" href={photoAssetUrl(item.albumUrl)} target="_blank" rel="noreferrer">Mở album</a>}</p>}
  </div>
    {parseArray(item.photoFiles ?? item.photoFilesJson).map((photo, index) => {
      const { dpi, level } = evaluatePhotoPrintQuality(photo.widthPx, photo.heightPx, item.widthCm, item.heightCm, photo.fitMode);
      return <div className="order-photo" key={index}>
        <ProtectedPhoto src={photo.fileUrl ?? photo.originalFileUrl} className="admin-row-image"
          alt="Ảnh khách tải lên" fileName={photo.originalFileName} />
        <div><strong>{photo.originalFileName || 'Ảnh gốc'}</strong>
          <p>{photo.widthPx} × {photo.heightPx} px · {photo.printQty} bản · {photo.fitMode}</p>
          <p>Lấy nét {Math.round((photo.focalX ?? 0.5) * 100)}% ngang, {Math.round((photo.focalY ?? 0.5) * 100)}% dọc</p>
          {photo.caption && <p>Caption: {photo.caption} · {photo.captionFont} · {photo.borderTone}</p>}
          {photo.note && <p>Retouch: {photo.note}</p>}
          <UiverseBadge tone={level}>{dpi} DPI hiệu dụng</UiverseBadge>
        </div>
      </div>;
    })}
  </section>;
}

function FileReviewDialog({ order, onClose, onChanged }) {
  const action = useAction();
  const [decision, setDecision] = useState(order.fileQualityState === 'NeedsFiles' ? 'NeedsFiles' : 'Approved');
  return <Modal title={'Kiểm tra file · ' + order.orderCode} locked={action.busy} onClose={onClose}>
    <form className="form-stack" onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      void action.run(async signal => {
        await photoOrderApi.reviewFiles(order.id, { decision, note: data.get('note'), expectedRevision: order.revision }, signal);
        onChanged();
      });
    }}>
      {order.requiresFileReview && <p className="notice">Đơn có ảnh dưới 150 DPI hoặc album gửi ngoài. Kiểm tra file và ghi cách xử lý trước khi duyệt in.</p>}
      {order.items?.map((item, index) => <OrderItem item={item} key={item.id || index} />)}
      <UiverseInput as="select" label="Kết quả kiểm file" value={decision} onChange={event => setDecision(event.target.value)}>
        <option value="Approved">Duyệt file để in</option><option value="NeedsFiles">Yêu cầu bổ sung file</option>
      </UiverseInput>
      <UiverseInput as="textarea" label="Ghi chú nội bộ" name="note" rows={3} maxLength={1000}
        required={order.requiresFileReview || decision === 'NeedsFiles'} defaultValue={order.fileQualityNote ?? ''} />
      {action.error && <p className="notice notice-error" role="alert">{action.error}</p>}
      <UiverseButton type="submit" isLoading={action.busy}>Lưu kết quả kiểm file</UiverseButton>
    </form>
  </Modal>;
}

function OfflinePaymentDialog({ order, onClose, onChanged }) {
  const action = useAction();
  return <Modal title={offlinePaymentName[order.paymentMethod]} locked={action.busy} onClose={onClose}>
    <form className="form-stack" onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      void action.run(async signal => {
        await photoOrderApi.confirmOfflinePayment(order.id, {
          amount: order.grandTotal, staffNote: data.get('staffNote'), expectedRevision: order.revision,
        }, signal);
        onChanged();
      });
    }}>
      <p>Đã nhận đủ <strong>{formatMoney(order.grandTotal)}</strong> cho đơn <strong>{order.orderCode}</strong>?</p>
      <UiverseInput as="textarea" label="Ghi chú nội bộ" name="staffNote" rows={3} maxLength={500} />
      {action.error && <p className="notice notice-error" role="alert">{action.error}</p>}
      <UiverseButton type="submit" isLoading={action.busy}>Xác nhận đã nhận đủ</UiverseButton>
    </form>
  </Modal>;
}

export default function AdminOrdersPage() {
  const [status, setStatus] = useState(''), [query, setQuery] = useState(''), [page, setPage] = useState(1);
  const [quality, setQuality] = useState('');
  const [selected, setSelected] = useState(null);
  const [reviewOrder, setReviewOrder] = useState(null);
  const [paymentOrder, setPaymentOrder] = useState(null);
  const search = useDebounce(query);
  const load = useCallback(signal => photoOrderApi.list({ status, search, quality: quality || undefined, page, pageSize }, signal), [status, search, quality, page]);
  const orders = useRequest(load);
  return <>
    <PageHeading title="Đơn in ảnh" description="Kiểm tra file gốc, quy cách cắt và tiến độ từng đơn." />
    <div className="admin-toolbar">
      <UiverseInput type="search" labelIcon={Search} label="Tìm mã đơn, tên hoặc SĐT" value={query} onChange={event => { setQuery(event.target.value); setPage(1); }} />
      <UiverseInput labelIcon={Clock3} label="Trạng thái" as="select" value={status} onChange={event => { setStatus(event.target.value); setPage(1); }}>
        <option value="">Tất cả</option>{Object.entries(OrderStates).map(([key, label]) => <option value={key} key={key}>{label}</option>)}
      </UiverseInput>
      <UiverseInput label="Kiểm tra file" as="select" value={quality} onChange={event => { setQuality(event.target.value); setPage(1); }}>
        <option value="">Tất cả kết quả</option>{Object.entries(qualityLabels).map(([key, label]) => <option key={key} value={key}>{label}</option>)}
      </UiverseInput>
    </div>
    <RequestState result={orders}>
      {orders.data?.items.length ? <ul className="admin-list panel">{orders.data.items.map(order => <li key={order.id}>
        <div><strong className="mono">{order.orderCode}</strong><p>{order.customerName} · {order.totalPhotoCount} bản</p></div>
        <div className="action-row"><UiverseBadge>{OrderStates[order.status] || order.status}</UiverseBadge>
          {qualityLabel(order) && <UiverseBadge tone={order.fileQualityState === 'Approved' ? 'emerald' : 'amber'}>{qualityLabel(order)}</UiverseBadge>}
          {order.paymentStatus && <UiverseBadge tone={order.paymentStatus === 'Paid' ? 'emerald' : 'neutral'}>{paymentStatuses[order.paymentStatus]}</UiverseBadge>}</div>
        <strong className="mono">{formatMoney(order.grandTotal)}</strong>
        <UiverseButton icon={<Eye className="control-icon" aria-hidden="true" />} variant="outline" size="small" onClick={() => setSelected(order)}>Chi tiết</UiverseButton>
      </li>)}</ul> : <p className="notice">Chưa có đơn phù hợp.</p>}
      <Pagination page={page} pageSize={pageSize} totalCount={orders.data?.totalCount} onPage={setPage} />
    </RequestState>
    {selected && <StateEditor title={selected.orderCode} record={selected}
      states={selected.nextStatuses ? Object.fromEntries([selected.status, ...selected.nextStatuses].map(status => [status, OrderStates[status] || status])) : OrderStates}
      update={photoOrderApi.setStatus}
      onClose={() => setSelected(null)} onChanged={() => { setSelected(null); orders.reload(); }} onConflict={orders.reload}>
      <div><strong>{selected.customerName}</strong><p>{selected.customerPhone}{selected.customerEmail ? ' · ' + selected.customerEmail : ''}</p>
        {selected.deliveryAddress && <p>{selected.deliveryAddress}</p>}{selected.notes && <p>{selected.notes}</p>}</div>
      {(qualityLabel(selected) || ['Pending', 'FileChecking'].includes(selected.status)) && <section className="panel form-stack">
        <h3>Chất lượng file</h3><p>{qualityLabel(selected) || 'Chưa ghi nhận kiểm file'}</p>
        {selected.fileQualityNote && <p>{selected.fileQualityNote}</p>}
        {selected.fileQualityReviewedAtUtc && <time dateTime={selected.fileQualityReviewedAtUtc}>
          {new Date(selected.fileQualityReviewedAtUtc).toLocaleString('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh' })}
        </time>}
        {['Pending', 'FileChecking'].includes(selected.status) && <UiverseButton type="button" variant="outline" onClick={() => {
          setReviewOrder(selected); setSelected(null);
        }}>Kiểm tra file in</UiverseButton>}
      </section>}
      {offlinePaymentName[selected.paymentMethod] && selected.paymentStatus === 'Unpaid' && selected.status !== 'Cancelled' && selected.grandTotal > 0 &&
        <UiverseButton type="button" variant="outline" onClick={() => { setPaymentOrder(selected); setSelected(null); }}>{offlinePaymentName[selected.paymentMethod]}</UiverseButton>}
      {selected.paymentReceipt && <section className="panel"><h3>{offlinePaymentName[selected.paymentMethod] || 'Biên lai VietQR'}</h3><dl className="price-summary">
        <div><dt>Mã giao dịch</dt><dd>{selected.paymentReceipt.transactionCode}</dd></div>
        <div><dt>Trạng thái</dt><dd>{paymentStatuses[selected.paymentReceipt.status]}</dd></div>
        <div><dt>Số tiền</dt><dd>{formatMoney(selected.paymentReceipt.amount)}</dd></div>
      </dl></section>}
      {selected.items?.map((item, index) => <OrderItem key={item.id || index} item={item} />)}
    </StateEditor>}
    {reviewOrder && <FileReviewDialog order={reviewOrder} onClose={() => setReviewOrder(null)}
      onChanged={() => { setReviewOrder(null); orders.reload(); }} />}
    {paymentOrder && <OfflinePaymentDialog order={paymentOrder} onClose={() => { setPaymentOrder(null); orders.reload(); }}
      onChanged={() => { setPaymentOrder(null); orders.reload(); }} />}
  </>;
}
