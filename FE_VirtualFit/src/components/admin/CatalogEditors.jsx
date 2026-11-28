import { useCallback, useState } from 'react';
import { Plus, Trash2, Upload } from 'lucide-react';
import { catalogApi, inventoryApi } from '../../api/virtualFitApi';
import { ErrorNotice, Field, RequestState } from '../Common';
import Modal from '../Modal';
import useAction from '../../hooks/useAction';
import useRequest from '../../hooks/useRequest';
import { assetBase, imageUrl } from '../../utils/format';

const assets = ['top-basic-tee.png', 'top-basic-sweater.png', 'top-linen-shirt.png', 'top-grey-hoodie.png', 'top-ringer-tee.png',
  'top-navy-tee.png', 'bottoms-charcoal-trousers.png', 'bottoms-jeans.jpg', 'outerwear-cotton-jacket.jpg', 'outerwear-check-shirt.webp',
  'shoes-sneakers.webp', 'shoes-sneaker-classic.webp', 'shoes-puma-suede.webp', 'shoes-loafers.jpg',
  'acc-watch.webp', 'acc-sunglasses.webp', 'acc-leather-bag.webp', 'acc-tote.jpg', 'acc-backpack.png'];

function AssetField({ value, setValue }) {
  return <>
    <Field label="Ảnh bìa"><input value={value} onChange={event => setValue(event.target.value)} maxLength={2048} /></Field>
    <Field label="Ảnh có sẵn"><select value={value.startsWith(assetBase) ? value : ''} onChange={event => setValue(event.target.value)}>
      <option value="">Chọn ảnh từ bộ sưu tập</option>{assets.map(file => <option key={file} value={assetBase + file}>{file}</option>)}
    </select></Field>
    {imageUrl(value) && <img className="asset-preview" src={imageUrl(value)} alt="Xem trước ảnh bìa" />}
  </>;
}

export function CategoryEditor({ row, close, saved }) {
  const action = useAction();
  const [image, setImage] = useState(row?.imageUrl || '');
  return <Modal title={row ? 'Sửa danh mục' : 'Thêm danh mục'} onClose={close} locked={action.busy}>
    <form className="stack" onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      void action.run(async () => {
        await catalogApi.saveCategory(row?.id, { slug: data.get('slug'), name: data.get('name'), description: data.get('description'),
          imageUrl: image, sortOrder: Number(data.get('sortOrder')), isActive: data.has('isActive'), expectedRevision: row?.revision });
        saved();
      });
    }}>
      <div className="form-grid">
        <Field label="Tên"><input name="name" defaultValue={row?.name} required maxLength={140} /></Field>
        <Field label="Slug"><input name="slug" defaultValue={row?.slug} required pattern="[a-z0-9]+(-[a-z0-9]+)*" maxLength={100} /></Field>
      </div>
      <Field label="Mô tả"><textarea name="description" defaultValue={row?.description} maxLength={4000} /></Field>
      <AssetField value={image} setValue={setImage} />
      <Field label="Thứ tự"><input name="sortOrder" type="number" defaultValue={row?.sortOrder ?? 0} required /></Field>
      <label className="check"><input name="isActive" type="checkbox" defaultChecked={row?.isActive ?? true} /> Hiển thị danh mục</label>
      <ErrorNotice message={action.error} /><button className="button primary" disabled={action.busy}>Lưu danh mục</button>
    </form>
  </Modal>;
}

function ProductImages({ product, image, gallery, setImage, action, disabled }) {
  const images = useRequest(useCallback(signal => catalogApi.images(product.id, signal), [product.id]));
  const galleryUrls = gallery.split('\n').map(url => url.trim());
  return <fieldset className="stack" disabled={disabled || action.busy}>
    <legend>Ảnh đã tải lên</legend>
    <Field label={<><Upload size={16} /> Tải ảnh mới</>}><input type="file" accept="image/png,image/jpeg,image/webp"
      onChange={event => {
        const file = event.target.files?.[0];
        if (!file) return;
        event.target.value = '';
        void action.run(async () => {
          const result = await catalogApi.uploadImage(product.id, file);
          setImage(result.url);
          images.reload();
        });
      }} /></Field>
    <RequestState result={images}>{images.data?.length > 0 && <div className="button-row">
      {images.data.map((item, index) => {
        const used = [image, product.thumbnailUrl, ...galleryUrls, ...(product.gallery || [])].includes(item.url);
        return <div className="stack" key={item.id}>
          <button type="button" className="button subtle" aria-label={'Dùng ảnh ' + (index + 1) + ' làm bìa'}
            onClick={() => setImage(item.url)}><img className="asset-preview" src={imageUrl(item.url)} alt="" /></button>
          <button type="button" className="button subtle small" disabled={used} aria-label={'Xóa ảnh ' + (index + 1)}
            onClick={() => void action.run(async () => { await catalogApi.removeImage(product.id, item.id); images.reload(); })}>
            <Trash2 size={16} aria-hidden="true" /> Xóa</button>
        </div>;
      })}
    </div>}</RequestState>
  </fieldset>;
}

export function ProductEditor({ row, categories, close, saved }) {
  const action = useAction();
  const upload = useAction();
  const [image, setImage] = useState(row?.thumbnailUrl || assetBase + assets[0]);
  const [gallery, setGallery] = useState(row?.gallery?.join('\n') || '');
  return <Modal title={row ? 'Sửa sản phẩm' : 'Thêm sản phẩm'} onClose={close} locked={action.busy || upload.busy} wide>
    <form className="stack" onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      void action.run(async () => {
        const body = Object.fromEntries(data);
        for (const key of ['basePrice', 'sortOrder', 'tryOnGarmentX', 'tryOnGarmentY', 'tryOnModelX']) body[key] = Number(body[key]);
        for (const key of ['tryOnEnabled', 'isActive', 'isFeatured']) body[key] = data.has(key);
        body.compareAtPrice = body.compareAtPrice ? Number(body.compareAtPrice) : null;
        await catalogApi.saveProduct(row?.id, { ...body, thumbnailUrl: image, gallery: gallery.split('\n').map(url => url.trim()).filter(Boolean), expectedRevision: row?.revision });
        saved();
      });
    }}>
      <div className="form-grid">
        <Field label="Tên sản phẩm"><input name="name" required maxLength={140} defaultValue={row?.name} /></Field>
        <Field label="Danh mục"><select name="categoryId" defaultValue={row?.categoryId || ''} required>
          <option value="" disabled>Chọn danh mục</option>{categories.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
        </select></Field>
        <Field label="Mã sản phẩm"><input name="code" required maxLength={40} defaultValue={row?.code} placeholder="VF-TEE" /></Field>
        <Field label="Slug"><input name="slug" required pattern="[a-z0-9]+(-[a-z0-9]+)*" maxLength={100} defaultValue={row?.slug} /></Field>
        <Field label="Giá bán (₫)"><input name="basePrice" type="number" min="1" max="1000000000" required defaultValue={row?.basePrice} /></Field>
        <Field label="Giá trước giảm (₫)"><input name="compareAtPrice" type="number" min="1" max="1000000000" defaultValue={row?.compareAtPrice} /></Field>
      </div>
      <Field label="Mô tả ngắn"><textarea name="summary" maxLength={600} defaultValue={row?.summary} /></Field>
      <Field label="Chất liệu và mô tả"><textarea name="description" maxLength={10000} defaultValue={row?.description} /></Field>
      <AssetField value={image} setValue={setImage} />
      {row && <ProductImages product={row} image={image} gallery={gallery} setImage={setImage} action={upload} disabled={action.busy} />}
      <Field label="Ảnh thư viện, mỗi URL một dòng"><textarea rows={3} value={gallery} onChange={event => setGallery(event.target.value)} /></Field>
      <label className="check"><input name="tryOnEnabled" type="checkbox" defaultChecked={row?.tryOnEnabled} /> Hiển thị ảnh thử trên người mẫu</label>
      <div className="form-grid three">
        {[['tryOnGarmentX', 'Garment X (%)'], ['tryOnGarmentY', 'Garment Y (%)'], ['tryOnModelX', 'Model X (%)']].map(([key, label]) =>
          <Field key={key} label={label}><input type="number" name={key} min="0" max="100" step=".01" defaultValue={row?.[key] ?? 0} required /></Field>)}
      </div>
      <Field label="Thứ tự"><input name="sortOrder" type="number" defaultValue={row?.sortOrder ?? 0} required /></Field>
      <div className="button-row">
        <label className="check"><input name="isActive" type="checkbox" defaultChecked={row?.isActive ?? true} /> Đang bán</label>
        <label className="check"><input name="isFeatured" type="checkbox" defaultChecked={row?.isFeatured} /> Nổi bật</label>
      </div>
      <ErrorNotice message={action.error || upload.error} />
      <button className="button primary" disabled={action.busy || upload.busy}>Lưu sản phẩm</button>
    </form>
  </Modal>;
}

const blank = () => ({ localKey: crypto.randomUUID(), skuCode: '', size: 'M', colorName: '', colorHex: '#c9c3b7', initialStock: 0, reorderPoint: 5, initialCost: 0, isActive: true });
const sizeOptions = ['XS', 'S', 'M', 'L', 'XL', 'XXL', 'FreeSize', ...Array.from({ length: 10 }, (_, index) => String(36 + index))];

function SkuForm({ product, inventory, saved, action }) {
  const [rows, setRows] = useState(() => inventory.map(row => ({ ...row, localKey: row.id, initialStock: 0, initialCost: 0 })));
  const set = (id, key, value) => setRows(current => current.map(row => row.localKey === id ? { ...row, [key]: value } : row));
  return <form className="stack" onSubmit={event => {
    event.preventDefault();
    void action.run(async () => {
      await catalogApi.saveSkus(product.id, { expectedRevision: product.revision, skus: rows.map(row => ({
        id: row.id, skuCode: row.skuCode.trim().toUpperCase(), size: row.size, colorName: row.colorName.trim(), colorHex: row.colorHex,
        initialStock: Number(row.initialStock), reorderPoint: Number(row.reorderPoint), initialCost: Number(row.initialCost), isActive: row.isActive,
      })) });
      saved();
    });
  }}>
    {rows.map(row => <fieldset className="stack" key={row.localKey}>
      <legend>{row.skuCode || 'SKU mới'}</legend>
      <div className="form-grid three">
        <Field label="SKU"><input value={row.skuCode} readOnly={Boolean(row.id)} required maxLength={48} onChange={event => set(row.localKey, 'skuCode', event.target.value)} /></Field>
        <Field label="Size"><select value={row.size} disabled={Boolean(row.id)} onChange={event => set(row.localKey, 'size', event.target.value)}>
          {sizeOptions.map(size => <option key={size}>{size}</option>)}
        </select></Field>
        <Field label="Tên màu"><input value={row.colorName} readOnly={Boolean(row.id)} required maxLength={50} onChange={event => set(row.localKey, 'colorName', event.target.value)} /></Field>
        <Field label="Màu"><input type="color" value={row.colorHex} onChange={event => set(row.localKey, 'colorHex', event.target.value)} /></Field>
        <Field label="Ngưỡng cảnh báo"><input type="number" required min="0" max="1000000" value={row.reorderPoint} onChange={event => set(row.localKey, 'reorderPoint', event.target.value)} /></Field>
        <Field label={row.id ? 'Tồn thực tế' : 'Tồn đầu kỳ'}><input type="number" required min="0" max="1000000" value={row.id ? row.stockQty : row.initialStock}
          readOnly={Boolean(row.id)} onChange={event => set(row.localKey, 'initialStock', event.target.value)} /></Field>
        <Field label={row.id ? 'Giá vốn bình quân' : 'Giá vốn đầu kỳ'}><input type="number" required min="0" max="1000000000" step=".01"
          value={row.id ? row.averageCost : row.initialCost} readOnly={Boolean(row.id)} onChange={event => set(row.localKey, 'initialCost', event.target.value)} /></Field>
      </div>
      <label className="check"><input type="checkbox" checked={row.isActive} onChange={event => set(row.localKey, 'isActive', event.target.checked)} /> Đang bán</label>
      {!row.id && <button type="button" className="button subtle" onClick={() => setRows(current => current.filter(item => item.localKey !== row.localKey))}>Bỏ dòng</button>}
    </fieldset>)}
    <ErrorNotice message={action.error} />
    <div className="button-row"><button type="button" className="button subtle" disabled={rows.length >= 100} onClick={() => setRows(current => [...current, blank()])}><Plus size={18} /> Thêm SKU</button>
      <button className="button primary" disabled={action.busy || !rows.length}>Lưu SKU</button></div>
  </form>;
}

export function SkuEditor({ product, close, saved }) {
  const action = useAction();
  const inventory = useRequest(useCallback(signal => inventoryApi.skus({ productId: product.id, pageSize: 100 }, signal), [product.id]));
  return <Modal title={'Biến thể · ' + product.name} onClose={close} locked={action.busy} wide>
    <RequestState result={inventory}>{inventory.data && <SkuForm {...{ product, saved, action }} inventory={inventory.data.items} />}</RequestState>
  </Modal>;
}
