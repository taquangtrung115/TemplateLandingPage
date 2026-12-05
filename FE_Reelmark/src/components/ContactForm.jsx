import { useEffect, useRef, useState } from "react";
import { purposes } from "../utilities/routes.js";
import { reelmarkService } from "../services/reelmark-service.js";
import { useCatalog } from "./CatalogProvider.jsx";
import { useContent } from "./ContentProvider.jsx";
import Icon from "./Icon.jsx";

const ContactForm = ({ context }) => {
  // #region Form state and lifecycle
  const { products } = useCatalog();
  const { partners } = useContent();
  const options = [...purposes, ...partners.filter(partner => !purposes.some(([key]) => key === partner.key)).map(partner => [partner.key, partner.label])];
  const [need, setNeed] = useState(context.need);
  const [productId, setProductId] = useState(context.product);
  const [pending, setPending] = useState(false);
  const [invalid, setInvalid] = useState(false);
  const [receipt, setReceipt] = useState("");
  const [error, setError] = useState("");
  const operation = useRef(null);
  const requestId = useRef(null);
  useEffect(() => setNeed(context.need), [context.need]);
  useEffect(() => setProductId(context.product), [context.product]);
  useEffect(() => () => operation.current?.abort(), []);
  // #endregion

  // #region Submit
  function clearFeedback() {
    requestId.current = null;
    setError("");
    setInvalid(false);
    setReceipt("");
  }

  async function submit(event) {
    event.preventDefault();
    const form = event.currentTarget;
    if (operation.current || !form.reportValidity()) return;
    const values = new FormData(form);
    const controller = new AbortController();
    operation.current = controller;
    requestId.current ??= crypto.randomUUID();
    setPending(true);
    setError("");
    setReceipt("");
    try {
      const result = await reelmarkService.sendInquiry({ ...Object.fromEntries(values), requestId: requestId.current,
        productId: values.get("productId") || null }, controller.signal);
      if (!result?.id) throw new Error("Chưa nhận được mã xác nhận từ TVS. Vui lòng thử lại.");
      if (controller.signal.aborted) return;
      form.reset();
      requestId.current = null;
      setReceipt(result.id);
    } catch (failure) {
      if (!controller.signal.aborted) setError(failure.message || "Chưa gửi được yêu cầu. Vui lòng thử lại.");
    } finally {
      operation.current = null;
      if (!controller.signal.aborted) setPending(false);
    }
  }
  // #endregion

  return <form className="contact-form" id="contact-form" onSubmit={submit} onChange={clearFeedback} onInvalid={() => setInvalid(true)}>
    <h2>TVS có thể giúp gì cho bạn?</h2>
    <p>Chia sẻ nhu cầu của bạn để TVS có thông tin tư vấn và kết nối.</p>
    <div className="field">
      <label htmlFor="contact-need">Bạn quan tâm đến</label>
      <select id="contact-need" name="need" value={need} disabled={pending} onChange={event => setNeed(event.target.value)}>
        {options.map(([key, label]) => <option key={key} value={key}>{label}</option>)}
      </select>
    </div>
    <div className="field-row">
      <ContactInput name="name" label="Họ và tên *" required maxLength={100} autoComplete="name" placeholder="Tên của bạn" readOnly={pending} />
      <ContactInput name="phone" label={<>Số điện thoại <span>(không bắt buộc)</span></>} type="tel" autoComplete="tel"
        pattern={String.raw`[+0-9\(\) .\-]{8,20}`} maxLength={20} placeholder="Số điện thoại liên hệ" readOnly={pending} />
    </div>
    <ContactInput name="email" label="Email *" type="email" required maxLength={150} autoComplete="email" placeholder="Email của bạn" readOnly={pending} />
    <ContactInput name="company" label={<>Đơn vị / khu vực <span>(không bắt buộc)</span></>} maxLength={150} autoComplete="organization"
      placeholder="Ví dụ: Cửa hàng của bạn, TP. Hồ Chí Minh" readOnly={pending} />
    <div className="field">
      <label htmlFor="contact-product">Món ngon bạn quan tâm</label>
      <select id="contact-product" name="productId" value={productId} disabled={pending} onChange={event => setProductId(event.target.value)}>
        <option value="">Mong TVS gợi ý thêm</option>
        {products.map(product => <option key={product.id} value={product.id}>{product.name}</option>)}
      </select>
    </div>
    <div className="field">
      <label htmlFor="contact-message">Lời nhắn của bạn</label>
      <textarea id="contact-message" name="message" maxLength={1500} readOnly={pending}
        placeholder="Chia sẻ nhu cầu, số lượng dự kiến hoặc điều bạn muốn hỏi..." />
    </div>
    {(invalid || error) && <p className="form-error" role="alert">{error || "Vui lòng kiểm tra họ tên, email và số điện thoại (nếu có)."}</p>}
    <button className="pill pill--green" type="submit" disabled={pending}>
      {pending ? "Đang gửi…" : "Gửi yêu cầu tư vấn"}<Icon name="arrow" />
    </button>
    <p className="form-note">TVS sẽ tiếp nhận yêu cầu và liên hệ qua thông tin bạn cung cấp.</p>
    <p className="contact-status" role="status" aria-live="polite">{receipt && "TVS đã nhận được yêu cầu của bạn."}</p>
  </form>;
};

function ContactInput({ name, label, ...props }) {
  return <div className="field">
    <label htmlFor={`contact-${name}`}>{label}</label>
    <input id={`contact-${name}`} name={name} {...props} />
  </div>;
}

export default ContactForm;
