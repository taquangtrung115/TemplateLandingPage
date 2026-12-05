import { ButtonLink } from "../components/Shared.jsx";
import { usePageMeta } from "../hooks/usePageMeta.js";
import { routes } from "../utilities/routes.js";

export default function AboutPage() {
  usePageMeta("Về Tân Việt Sin Foods");
  return (
    <section className="page-intro" data-enter>
      <h1>Về Tân Việt Sin Foods</h1>
      <p>
        Tân Việt Sin phát triển thực phẩm chế biến từ năm 2002. Xem sản phẩm và quy cách hiện có,
        hoặc kết nối TVS Fast Food để tìm hiểu mô hình nhượng quyền.
      </p>
      <div className="intro-actions">
        <ButtonLink to={routes.products}>Xem danh mục sản phẩm</ButtonLink>
        <ButtonLink to={routes.partners} variant="outline">Tìm hiểu nhượng quyền</ButtonLink>
      </div>
    </section>
  );
}
