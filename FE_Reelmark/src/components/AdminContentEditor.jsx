import { useEffect, useRef, useState } from "react";
import { useCatalog } from "./CatalogProvider.jsx";
import { useContent } from "./ContentProvider.jsx";
import ZaloQrImage from "./ZaloQrImage.jsx";
import { reelmarkService } from "../services/reelmark-service.js";
import { publicContactUrl } from "../utilities/core.js";

const recipeFields = [["slug", "Mã đường dẫn"], ["title", "Tiêu đề"], ["category", "Chuyên mục"], ["description", "Mô tả", true], ["hero", "URL ảnh bìa"]];
const partnerFields = [["key", "Mã mục"], ["label", "Tên mục"], ["description", "Mô tả", true], ["button", "Nhãn nút liên hệ"], ["image", "URL ảnh"], ["alt", "Mô tả ảnh"]];
const lines = (value) => value.split("\n");
const cleanLines = values => values.map(value => value.trim()).filter(Boolean);
const productDefault = "quoting";
const productCustom = "custom";

export default function AdminContentEditor({ token, section }) {
  // #region State
  const { products, refresh } = useCatalog();
  const { publishPreview } = useContent();
  const [draft, setDraft] = useState(null);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [attempt, setAttempt] = useState(0);
  const [selection, setSelection] = useState({ recipes: 0, partners: 0 });
  const [productId, setProductId] = useState("");
  const [image, setImage] = useState({ mode: productDefault, url: "" });
  const saveController = useRef(null);

  useEffect(() => () => saveController.current?.abort(), []);
  useEffect(() => {
    const controller = new AbortController();
    setError("");
    reelmarkService.adminContent(token, controller.signal).then(value => {
      if (!controller.signal.aborted) setDraft(value);
    }).catch(failure => {
      if (!controller.signal.aborted) setError(failure.message);
    });
    return () => controller.abort();
  }, [token, attempt]);
  // #endregion

  // #region Commands
  function changeSection(update) {
    setNotice("");
    setDraft(current => ({ ...current, [section]: update(current[section]) }));
  }

  async function save(event) {
    event.preventDefault();
    if (!draft || saveController.current) return;
    const productImages = { ...draft.productImages };
    if (section === "images" && productId) {
      if (image.mode === productDefault) delete productImages[productId];
      else productImages[productId] = image.url.trim();
    }
    const recipes = draft.recipes.map(recipe => ({ ...recipe, products: cleanLines(recipe.products || []), content: recipe.content.map(block => ({
      ...block, items: block.items && cleanLines(block.items),
    })) }));
    const partners = draft.partners.map(partner => ({ ...partner,
      items: cleanLines(partner.items), titleLines: cleanLines(partner.titleLines),
    }));
    const controller = new AbortController();
    saveController.current = controller;
    setPending(true);
    setNotice("");
    setError("");
    try {
      const payload = { recipes, partners, productImages, expectedRevision: draft.revision };
      if (isContactChannels) {
        payload.contactChannels = {
          zaloUrl: draft.contactChannels?.zaloUrl?.trim() || null,
          zaloQrImageUrl: draft.contactChannels?.zaloQrImageUrl?.trim() || null,
          facebookUrl: draft.contactChannels?.facebookUrl?.trim() || null,
        };
      }
      const result = await reelmarkService.saveContent(payload, token, controller.signal);
      if (controller.signal.aborted) return;
      setDraft(result);
      publishPreview?.(result);
      if (!isContactChannels) refresh?.();
      setNotice("Đã lưu và cập nhật website.");
    } catch (failure) {
      if (!controller.signal.aborted) setError(failure.message);
    } finally {
      saveController.current = null;
      if (!controller.signal.aborted) setPending(false);
    }
  }
  // #endregion

  const isImages = section === "images";
  const isRecipes = section === "recipes";
  const isContactChannels = section === "contactChannels";
  const title = { images: "Nguồn ảnh sản phẩm", recipes: "Bài viết món ngon", partners: "Thông tin hợp tác", contactChannels: "Kênh liên hệ" }[section];
  const rows = isRecipes || section === "partners" ? draft?.[section] ?? [] : [];
  const index = Math.min(selection[section] ?? 0, rows.length - 1);
  const record = rows[index];
  function moveSelected(offset) {
    const target = index + offset;
    if (target < 0 || target >= rows.length) return;
    changeSection(current => {
      const reordered = [...current];
      [reordered[index], reordered[target]] = [reordered[target], reordered[index]];
      return reordered;
    });
    setSelection(current => ({ ...current, [section]: target }));
  }
  function selectProduct(id) {
    const current = draft?.productImages?.[id];
    setProductId(id);
    setImage(current ? { mode: productCustom, url: current } : { mode: productDefault, url: "" });
    setNotice("");
  }

  return <form className="contact-form" onSubmit={save}>
    <h2>{title}</h2>
    {!draft && !error && <p role="status">Đang tải nội dung…</p>}
    {error && <div><p className="form-error" role="alert">{error}</p><button className="text-link" type="button"
      onClick={() => { setDraft(null); setAttempt(value => value + 1); }}>Tải lại nội dung</button></div>}
    {draft && <fieldset disabled={pending} className="content-fields">
      {isContactChannels ? <ContactChannelsFields key={draft.revision} channels={draft.contactChannels} change={changeSection} /> : isImages ? <>
        <label className="field">Sản phẩm<select aria-label="Sản phẩm" value={productId} onChange={event => selectProduct(event.target.value)}>
          <option value="">Chọn sản phẩm Quoting</option>
          {products.map(product => <option key={product.id} value={product.id}>{product.code} · {product.name}</option>)}
        </select></label>
        {productId && <>
          <label className="field">Nguồn ảnh<select aria-label="Nguồn ảnh" value={image.mode} onChange={event => setImage(current => ({ ...current, mode: event.target.value }))}>
            <option value={productDefault}>Ảnh từ Quoting</option><option value={productCustom}>Ảnh Reelmark tự thêm</option>
          </select></label>
          {image.mode === productCustom && <EditorField label="URL ảnh riêng" value={image.url}
            change={value => setImage(current => ({ ...current, url: value }))} required />}
        </>}
      </> : <>
        <div className="field-row">
          <label className="field">{isRecipes ? "Bài viết" : "Mục hợp tác"}<select value={index} onChange={event => setSelection(current => ({ ...current, [section]: Number(event.target.value) }))}>
            {rows.map((entry, position) => <option key={position} value={position}>{entry.title || entry.label || "Mục mới"}</option>)}
          </select></label>
          <button type="button" className="pill pill--outline" onClick={() => {
            setSelection(current => ({ ...current, [section]: rows.length }));
            changeSection(current => [...current, isRecipes ? { slug: "", title: "", category: "", description: "", hero: "", content: [] }
              : { key: "", label: "", description: "", button: "", image: "", alt: "", items: [], titleLines: [] }]);
          }}>Thêm mục</button>
        </div>
        {record && <>
          <div className="category-tabs" aria-label="Thứ tự hiển thị">
            <button type="button" disabled={index === 0} onClick={() => moveSelected(-1)}>Lên trước</button>
            <button type="button" disabled={index === rows.length - 1} onClick={() => moveSelected(1)}>Xuống sau</button>
          </div>
          {(isRecipes ? recipeFields : partnerFields).map(([key, label, multiline]) => <EditorField key={key} label={label} value={record[key] || ""} multiline={multiline}
            required={!['hero', 'image', 'alt'].includes(key)} change={value => changeSection(current => current.map((entry, position) => position === index ? { ...entry, [key]: value } : entry))} />)}
          {isRecipes ? <>
            <EditorField label="Mã sản phẩm liên quan, mỗi dòng một mã" value={(record.products || []).join("\n")} multiline
              change={value => changeSection(current => current.map((entry, position) => position === index ? { ...entry, products: lines(value) } : entry))} />
            <RecipeBlocks blocks={record.content} change={content => changeSection(current => current.map((entry, position) => position === index ? { ...entry, content } : entry))} />
          </> :
            [["titleLines", "Tiêu đề theo dòng"], ["items", "Các ý chính theo dòng"]].map(([key, label]) => <EditorField key={key} label={label} value={record[key].join("\n")} multiline
              change={value => changeSection(current => current.map((entry, position) => position === index ? { ...entry, [key]: lines(value) } : entry))} />)}
          <button type="button" className="text-link" onClick={() => changeSection(current => current.filter((_, position) => index !== position))}>Xóa mục đang sửa</button>
        </>}
      </>}
      <button className="pill pill--green" type="submit" disabled={isImages && !productId}>{pending ? "Đang lưu…" : "Lưu nội dung"}</button>
    </fieldset>}
    <p className="contact-status" role="status">{notice}</p>
  </form>;
}

function ContactChannelsFields({ channels, change }) {
  const [preview, setPreview] = useState(() => publicContactUrl(channels?.zaloQrImageUrl));

  return <>
    <label className="field">
      URL Zalo
      <input type="url" maxLength={1000} value={channels?.zaloUrl ?? ""} placeholder="https://zalo.me/…"
        onChange={event => change(current => ({ ...current, zaloUrl: event.target.value }))} />
    </label>
    <label className="field">
      URL ảnh QR Zalo
      <input type="url" maxLength={1000} value={channels?.zaloQrImageUrl ?? ""}
        placeholder="https://…" onChange={event => change(current => ({ ...current, zaloQrImageUrl: event.target.value }))}
        onBlur={event => setPreview(publicContactUrl(event.target.value))} />
    </label>
    {preview && preview === publicContactUrl(channels?.zaloQrImageUrl) && <ZaloQrImage key={preview} src={preview} preview />}
    <label className="field">
      URL Facebook
      <input type="url" maxLength={1000} value={channels?.facebookUrl ?? ""} placeholder="https://www.facebook.com/…"
        onChange={event => change(current => ({ ...current, facebookUrl: event.target.value }))} />
    </label>
    <p className="form-note">Nút Zalo mở liên kết nếu có URL Zalo, hoặc mở ảnh QR nếu chỉ có URL ảnh. Để trống cả hai ô để ẩn Zalo.</p>
    <p className="form-note">Để trống URL Facebook để ẩn nút Facebook.</p>
  </>;
}

function EditorField({ label, value, change, multiline, required }) {
  return <label className="field">{label}{multiline
    ? <textarea required={required} value={value} onChange={event => change(event.target.value)} />
    : <input required={required} value={value} onChange={event => change(event.target.value)} />}</label>;
}

function RecipeBlocks({ blocks, change }) {
  function update(index, block) { change(blocks.map((entry, position) => position === index ? block : entry)); }
  return <div className="content-fields">
    {blocks.map((block, index) => <fieldset className="content-block" key={index}>
      <legend>Khối nội dung {index + 1}</legend>
      <label className="field">Kiểu khối<select value={block.tag} onChange={event => {
        const tag = event.target.value;
        const list = tag === "ul" || tag === "ol";
        const value = block.text ?? block.items?.join("\n") ?? "";
        update(index, { tag, text: list ? null : value, items: list ? lines(value) : null });
      }}><option value="h2">Tiêu đề</option><option value="h3">Tiêu đề phụ</option><option value="p">Đoạn văn</option>
        <option value="ul">Danh sách</option><option value="ol">Các bước</option></select></label>
      <EditorField label="Nội dung" value={block.text ?? block.items?.join("\n") ?? ""} multiline required
        change={value => update(index, block.items ? { ...block, items: lines(value) } : { ...block, text: value })} />
      <button type="button" className="text-link" onClick={() => change(blocks.filter((_, position) => position !== index))}>Xóa khối</button>
    </fieldset>)}
    <button type="button" className="pill pill--outline" onClick={() => change([...blocks, { tag: "p", text: "", items: null }])}>Thêm khối nội dung</button>
  </div>;
}
