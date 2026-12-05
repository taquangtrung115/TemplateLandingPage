import { useParams } from "react-router-dom";
import { useContent } from "../components/ContentProvider.jsx";
import { useCatalog } from "../components/CatalogProvider.jsx";
import {
  Badge,
  Breadcrumbs,
  ButtonLink,
  ProductGrid,
} from "../components/Shared.jsx";
import { routes } from "../utilities/routes.js";
import { usePageMeta } from "../hooks/usePageMeta.js";
import { filterProducts } from "../utilities/core.js";
import NotFoundPage from "./NotFoundPage.jsx";

const RecipeDetailPage = () => {
  const { slug } = useParams();
  const { products } = useCatalog();
  const { recipes, loading, error } = useContent();
  const recipe = recipes.find((item) => item.slug === slug);
  usePageMeta(recipe?.title || "Không tìm thấy bài viết", recipe?.description);
  if (loading || error) return <p role="status">{error || "Đang tải bài viết…"}</p>;
  if (!recipe) return <NotFoundPage />;
  const query = slug.includes("spring-roll") ? "chả giò" : "viên";
  const references = new Set((recipe.products || []).map(value => value.toLowerCase()));
  const matched = products.filter(product => references.has(product.id.toLowerCase()) || references.has(product.code.toLowerCase()));
  const related = (matched.length ? matched : filterProducts(products, { query })).slice(0, 4);
  return (
    <>
      <Breadcrumbs
        items={[
          { label: "Món ngon", to: routes.recipes },
          { label: recipe.category },
        ]}
      />
      <article>
        <header className="article-head" data-enter>
          <Badge>{recipe.category}</Badge>
          <h1>{recipe.title}</h1>
          <p>{recipe.description}</p>
        </header>
        {recipe.hero && <img
          className="article-hero"
          src={recipe.hero}
          alt={recipe.title}
          width="960"
          height="560"
          fetchPriority="high"
          data-enter
        />}
        <div className="article-body" data-reveal>
          {recipe.content.map((block, index) => {
            const Tag = ["h2", "h3", "p", "ul", "ol"].includes(block.tag) ? block.tag : "p";
            return (
              <Tag key={`${block.tag}-${index}`}>
                {block.items
                  ? block.items.map((item) => <li key={item}>{item}</li>)
                  : block.text}
              </Tag>
            );
          })}
          <aside className="article-note">
            <p>
              Gợi ý thực đơn để bạn tham khảo. Hãy ưu tiên hướng dẫn chế biến và
              bảo quản trên bao bì sản phẩm đang sử dụng.
            </p>
          </aside>
          <div className="article-actions">
            <ButtonLink
              to={`${routes.products}?${new URLSearchParams({ q: query })}`}
            >
              Chọn món cho bữa ăn này
            </ButtonLink>
            <ButtonLink to={routes.recipes} variant="outline">
              Thêm cảm hứng vào bếp
            </ButtonLink>
          </div>
        </div>
      </article>
      {related.length > 0 && <section className="section">
        <div className="section-head" data-reveal>
          <h2>Món ngon cho câu chuyện này.</h2>
        </div>
        <ProductGrid products={related} />
      </section>}
    </>
  );
};
export default RecipeDetailPage;
