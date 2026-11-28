import { Link, useNavigate } from 'react-router-dom';
import { ArrowRight, Minus, Plus, Trash2 } from 'lucide-react';
import { useCart } from '../../contexts/CartContext';
import useAction from '../../hooks/useAction';
import { imageUrl, money } from '../../utils/format';
import { paths, productPath } from '../../routes/paths';
import { ErrorNotice } from '../Common';

export default function CartContents({ onNavigate }) {
  const cart = useCart();
  const navigate = useNavigate();
  const action = useAction();

  async function checkout() {
    await action.run(async () => {
      const { unavailable, priceChanged } = await cart.validate(cart.items);
      if (unavailable.length) throw new Error('Hãy cập nhật số lượng của SKU ' + unavailable.map(row => row.skuCode).join(', ') + '.');
      if (priceChanged) throw new Error('Giá trong giỏ vừa thay đổi. Kiểm tra tổng tiền trước khi tiếp tục.');
      onNavigate?.();
      navigate(paths.checkout);
    });
  }

  if (!cart.items.length) return <div className="empty">
    <p>Giỏ hàng của bạn đang trống.</p><Link to={paths.shop} onClick={onNavigate} className="button primary">Xem bộ sưu tập</Link>
  </div>;

  return <div className="cart-body">
    <ul className="cart-lines">{cart.items.map(row => <li key={row.id} className="cart-line">
      <img src={imageUrl(row.thumbnailUrl)} alt="" />
      <div><Link to={productPath(row.slug)} onClick={onNavigate}><strong>{row.productName}</strong></Link>
        <p>{row.size} · {row.colorName} <span className="mono">{row.skuCode}</span></p>
        {row.quantity > row.availableQty && <p className="stock-warning">Kho còn {row.availableQty} sản phẩm</p>}
        <div className="quantity">
          <button className="icon-button" aria-label={'Giảm số lượng ' + row.skuCode} disabled={row.quantity <= 1 || action.busy} onClick={() => cart.change(row.id, row.quantity - 1)}><Minus size={15} /></button>
          <span className="mono">{row.quantity}</span>
          <button className="icon-button" aria-label={'Tăng số lượng ' + row.skuCode} disabled={row.quantity >= Math.min(99, row.availableQty) || action.busy}
            onClick={() => cart.change(row.id, row.quantity + 1)}><Plus size={15} /></button>
          <button className="icon-button" aria-label={'Xóa ' + row.skuCode} disabled={action.busy} onClick={() => cart.change(row.id, 0)}><Trash2 size={15} /></button>
        </div>
      </div>
      <strong className="mono">{money(row.unitPrice * row.quantity)}</strong>
    </li>)}</ul>
    <div className="total-line"><span>Tạm tính</span><strong className="mono">{money(cart.subtotal)}</strong></div>
    <ErrorNotice message={action.error} />
    <button className="button primary" disabled={action.busy} onClick={checkout}>{action.busy ? 'Đang kiểm tra kho' : 'Tiếp tục đặt hàng'} <ArrowRight size={18} /></button>
  </div>;
}
