import { Link } from 'react-router-dom';
import Modal from '../Modal';
import CartContents from './CartContents';
import { paths } from '../../routes/paths';

export default function CartDrawer({ onClose }) {
  return <Modal title="Giỏ hàng" onClose={onClose} drawer>
    <CartContents onNavigate={onClose} />
    <Link className="button subtle" to={paths.cart} onClick={onClose}>Mở trang giỏ hàng</Link>
  </Modal>;
}
