import { useState } from "react";

export default function ZaloQrImage({ src, preview = false }) {
  const [failed, setFailed] = useState(false);

  if (failed) {
    return <p className="form-error" role="status">
      {preview ? "Không tải được ảnh. Kiểm tra URL ảnh QR công khai." : "Mã QR Zalo hiện chưa tải được."}
    </p>;
  }

  return <figure className="zalo-qr">
    <img src={src} alt="Mã QR Zalo" width="176" height="176" referrerPolicy="no-referrer" onError={() => setFailed(true)} />
    <figcaption>{preview ? "Xem trước ảnh QR" : "Quét mã bằng ứng dụng Zalo"}</figcaption>
  </figure>;
}
