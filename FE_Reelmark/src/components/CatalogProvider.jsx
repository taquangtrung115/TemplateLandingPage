import { createContext, useContext, useEffect, useState } from "react";
import { productImageUrl, reelmarkService } from "../services/reelmark-service.js";

export const CatalogContext = createContext({ products: [], loading: false, error: "" });
export const useCatalog = () => useContext(CatalogContext);

export function CatalogProvider({ children }) {
  const [catalog, setCatalog] = useState({ products: [], loading: true, error: "" });
  const [revision, setRevision] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    async function load() {
      try {
        const products = new Map();
        for (let page = 1; ; page++) {
          const batch = await reelmarkService.products(page, controller.signal);
          batch.items.forEach(row => {
            const image = row.usesCustomImage && row.imageUrl?.startsWith("/assets/images/") ? row.imageUrl : productImageUrl(row.imageUrl);
            products.set(row.id, {
              ...row, slug: row.id, category: row.groupId || row.categoryName || "other",
              categoryName: row.categoryName || "Món khác", images: image ? [image] : [],
            });
          });
          if (!batch.hasMore) break;
        }
        if (!controller.signal.aborted) setCatalog({ products: [...products.values()], loading: false, error: "" });
      } catch {
        if (!controller.signal.aborted) setCatalog({ products: [], loading: false, error: "Chưa tải được danh mục sản phẩm. Vui lòng tải lại trang." });
      }
    }
    void load();
    return () => controller.abort();
  }, [revision]);

  return <CatalogContext.Provider value={{ ...catalog, refresh: () => setRevision(value => value + 1) }}>{children}</CatalogContext.Provider>;
}
