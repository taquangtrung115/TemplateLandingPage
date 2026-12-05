import { useContent } from "../components/ContentProvider.jsx";
import { ButtonLink } from "../components/Shared.jsx";
import Icon from "../components/Icon.jsx";
import { usePageMeta } from "../hooks/usePageMeta.js";
import { franchisePurpose, routes } from "../utilities/routes.js";

export default function PartnersPage() {
  usePageMeta("Nhượng quyền TVS Fast Food");
  const { partners, error } = useContent();
  const chain = partners.find(item => item.key === "chain-operations");

  return (
    <>
      <section className="page-intro" data-enter>
        <h1>Nhượng quyền <span className="display-accent">TVS Fast Food</span></h1>
        <p>
          Trao đổi với TVS về khu vực, mặt bằng dự kiến và mô hình cửa hàng bạn quan tâm.
        </p>
        <div className="intro-actions">
          <ButtonLink to={routes.inquiry("", franchisePurpose)}>Nhận tư vấn nhượng quyền</ButtonLink>
          <ButtonLink to={routes.products} variant="outline">Xem danh mục sản phẩm</ButtonLink>
        </div>
      </section>
      {error && <p role="status">{error}</p>}
      {chain && (
        <section className="franchise-details" aria-labelledby="franchise-details-title" data-reveal>
          <h2 id="franchise-details-title">Nội dung trao đổi</h2>
          <p>{chain.description}</p>
          {chain.items.length > 0 && <ul className="check-list">
            {chain.items.map(item => <li key={item}><Icon name="check" />{item}</li>)}
          </ul>}
        </section>
      )}
    </>
  );
}
