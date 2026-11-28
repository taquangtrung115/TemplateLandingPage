import { Link } from 'react-router-dom';
import { orderApi } from '../../api/virtualFitApi';
import { PageHeader, RequestState } from '../../components/Common';
import useRequest from '../../hooks/useRequest';
import { paths } from '../../routes/paths';
import { money } from '../../utils/format';

export default function AdminDashboardPage() {
  const dashboard = useRequest(orderApi.dashboard);
  return <><PageHeader title="Tổng quan cửa hàng" />
    <RequestState result={dashboard}>{dashboard.data && <div className="kpi-grid">
      <article className="surface kpi"><p>Đã thu hôm nay</p><strong className="mono">{money(dashboard.data.paidToday)}</strong>
        {dashboard.data.demoPaidToday > 0 && <p>Doanh thu mẫu · {money(dashboard.data.demoPaidToday)}</p>}</article>
      <Link className="surface kpi" to={paths.adminOrders}><p>Đơn chờ xác nhận</p><strong className="mono">{dashboard.data.pendingOrders}</strong></Link>
      <Link className="surface kpi" to={paths.adminOrders + '?status=Shipping'}><p>Đơn đang giao</p><strong className="mono">{dashboard.data.shippingOrders}</strong></Link>
      <Link className="surface kpi" to={paths.adminInventory + '?lowStockOnly=true'}><p>SKU sắp hết</p><strong className="mono">{dashboard.data.lowStockSkus}</strong></Link>
      <Link className="surface kpi" to={paths.adminPayments + '?status=PendingVerify'}><p>Giao dịch chờ đối soát</p><strong className="mono">{dashboard.data.pendingPayments}</strong></Link>
    </div>}</RequestState></>;
}
