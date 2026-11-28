import { PageHeader } from '../components/Common';
import CartContents from '../components/cart/CartContents';

export default function CartPage() {
  return <main className="page narrow"><PageHeader title="Giỏ hàng" /><section className="surface"><CartContents /></section></main>;
}
