import { useState } from 'react';
import { Check, Copy, ExternalLink, QrCode } from 'lucide-react';
import { paymentApi } from '../../api/virtualFitApi';
import useVietQrImage from '../../hooks/useVietQrImage';
import useAction from '../../hooks/useAction';
import { money, methods } from '../../utils/format';
import { vietQrPayload } from '../../utils/vietQr';
import Modal from '../Modal';
import { ErrorNotice, Field, RequestState } from '../Common';
import useRequest from '../../hooks/useRequest';

function CopyValue({ label, value }) {
  const [copied, setCopied] = useState(false);
  return <div className="copy-line"><span>{label}</span><strong className="mono">{value}</strong>
    {value && <button type="button" className="icon-button" aria-label={'Sao chép ' + label} onClick={async () => {
      try { await navigator.clipboard.writeText(value); setCopied(true); } catch { setCopied(false); }
    }}>{copied ? <Check size={16} /> : <Copy size={16} />}</button>}
  </div>;
}

function PaymentForm({ order, config, onRecorded, close, action }) {
  const expired = order.orderStatus === 'Cancelled' || (order.holdUntilUtc && Date.parse(order.holdUntilUtc) <= Date.now());
  const momo = order.paymentMethod === 'MoMo';
  const memo = order.transferMemo;
  const amount = order.grandTotal;
  const available = order.isDemo === config.isDemo && (momo ? config.momoEnabled : config.bankEnabled);
  const template = momo && !config.isDemo ? config.momoPayLinkTemplate : null;
  const link = template?.replaceAll('{amount}', String(amount)).replaceAll('{memo}', encodeURIComponent(memo));
  const qrPayload = expired || !available || config.isDemo ? '' : momo ? link : vietQrPayload(config, amount, memo);
  const { url, error: qrError } = useVietQrImage(qrPayload);
  const qr = available && !config.isDemo && momo && config.momoQrImageUrl ? config.momoQrImageUrl : url;
  if (!available) return <p className="notice">Kênh thanh toán của đơn này hiện không khả dụng. Liên hệ cửa hàng để được hỗ trợ.</p>;

  return <form className="stack" onSubmit={event => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const common = { orderCode: order.orderCode, customerPhone: order.customerPhone, amount,
      note: form.get('note'), expectedConfigRevision: config.revision };
    void action.run(async () => {
      const receipt = momo ? await paymentApi.confirmMomo({ ...common, momoTransId: form.get('providerId') })
        : await paymentApi.confirmBank({ ...common, bankCode: config.bankCode, transferMemo: memo });
      onRecorded(receipt);
      close();
    });
  }}>
    {expired ? <p className="notice">Đã hết thời gian giữ hàng. Chỉ báo giao dịch đã chuyển, không chuyển thêm tiền.</p> : config.isDemo ? <p className="notice">Thanh toán mẫu. Dùng luồng này để kiểm thử đối soát, không chuyển tiền.</p> :
      <div className="payment-card">
        {qr && <img className="payment-qr" src={qr} alt={momo ? 'QR Ví MoMo của cửa hàng' : 'Mã chuyển khoản VietQR'} />}
        <div>
          <strong>{momo ? config.momoPartnerName : config.bankName}</strong>
          {!momo && <p>{config.bankAccountName}</p>}
          <CopyValue label={momo ? 'Số ví' : 'Số tài khoản'} value={momo ? config.momoPhone : config.bankAccountNumber} />
          {link && <a href={link} className="button subtle" target="_blank" rel="noreferrer">Mở MoMo <ExternalLink size={16} /></a>}
        </div>
      </div>}
    {qrError && <p className="notice" role="status">{qrError}</p>}
    <CopyValue label="Số tiền" value={String(amount)} />
    <CopyValue label="Nội dung" value={memo} />
    {momo && <Field label="Mã giao dịch MoMo"><input name="providerId" required maxLength={80} placeholder={config.isDemo ? 'MOMO-DEMO-02' : undefined} /></Field>}
    <Field label="Ghi chú"><textarea name="note" maxLength={500} /></Field>
    <ErrorNotice message={action.error} />
    <button className="button primary" disabled={action.busy}><QrCode size={18} /> {config.isDemo ? 'Gửi xác nhận mẫu' : 'Xác nhận đã chuyển tiền'}</button>
  </form>;
}

export default function PaymentCheckoutModal({ order, onClose, onRecorded }) {
  const config = useRequest(paymentApi.config);
  const action = useAction();
  return <Modal title={methods[order.paymentMethod] + ' · ' + money(order.grandTotal)} locked={action.busy} onClose={onClose}>
    <RequestState result={config}>{config.data && <PaymentForm config={config.data} order={order} onRecorded={onRecorded} close={onClose} action={action} />}</RequestState>
  </Modal>;
}
