import { useRef } from "react";
import { useContent } from "./ContentProvider.jsx";
import Icon from "./Icon.jsx";
import ZaloQrImage from "./ZaloQrImage.jsx";
import { publicContactUrl } from "../utilities/core.js";

export default function ContactWidget() {
  const { contactChannels } = useContent();
  const dialog = useRef(null);
  const zaloUrl = publicContactUrl(contactChannels?.zaloUrl);
  const zaloQr = publicContactUrl(contactChannels?.zaloQrImageUrl);
  const facebookUrl = publicContactUrl(contactChannels?.facebookUrl);
  if (!zaloUrl && !zaloQr && !facebookUrl) return null;

  return <aside className="contact-widget" aria-label="Liên hệ nhanh">
    {zaloUrl ? <a className="contact-widget-button contact-widget-zalo" href={zaloUrl} target="_blank" rel="noopener noreferrer"
      aria-label="Mở Zalo" title="Mở Zalo"><span>Zalo</span></a> : zaloQr && <>
      <button className="contact-widget-button contact-widget-zalo" type="button" aria-label="Xem mã QR Zalo" title="Xem mã QR Zalo"
        aria-haspopup="dialog" onClick={() => dialog.current?.showModal()}><span>Zalo</span></button>
      <dialog ref={dialog} key={zaloQr} className="photo-dialog contact-widget-dialog" aria-label="Mã QR Zalo">
        <button className="dialog-close" type="button" aria-label="Đóng mã QR Zalo" onClick={() => dialog.current?.close()}>
          <Icon name="close" />
        </button>
        <ZaloQrImage src={zaloQr} />
      </dialog>
    </>}
    {facebookUrl && <a className="contact-widget-button contact-widget-facebook" href={facebookUrl} target="_blank" rel="noopener noreferrer"
      aria-label="Mở Facebook" title="Mở Facebook"><Icon name="facebook" /></a>}
  </aside>;
}
