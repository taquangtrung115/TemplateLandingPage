import { createContext, useContext, useEffect, useState } from "react";
import { productImageUrl, reelmarkService } from "../services/reelmark-service.js";

export const CatalogContext = createContext({ products: [], loading: false, error: "" });
export const useCatalog = () => useContext(CatalogContext);

export function CatalogProvider({ children }) {
  const [catalog, setCatalog] = useState({ products: [], loading: true, error: "" });
  const [resume, setResume] = useState(null);
  const [revision, setRevision] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    async function load() {
      const products = new Map(resume?.products);
      let page = resume?.page ?? 1;
      setCatalog(current => ({ ...current, loading: true, error: "" }));
      try {
        for (; ; page++) {
          const batch = await reelmarkService.products(page, controller.signal);
          batch.items.forEach(row => {
            const image = row.usesCustomImage && row.imageUrl?.startsWith("/assets/images/") ? row.imageUrl : productImageUrl(row.imageUrl);
            products.set(row.id, {
              ...row, slug: row.id, category: row.groupId || row.categoryName || "other",
              categoryName: row.categoryName || "Món khác", images: image ? [image] : [],
            });
          });
          if (controller.signal.aborted) return;
          setCatalog({ products: [...products.values()], loading: batch.hasMore, error: "" });
          if (!batch.hasMore) break;
        }
      } catch {
        if (!controller.signal.aborted) setCatalog({
          products: [...products.values()], loading: false, error: "Chưa tải được hết danh mục sản phẩm.",
          retry: () => setResume({ page, products }),
        });
      }
    }
    void load();
    return () => controller.abort();
  }, [revision, resume]);

  return <CatalogContext.Provider value={{ ...catalog, refresh: () => { setResume(null); setRevision(value => value + 1); } }}>{children}</CatalogContext.Provider>;
}
