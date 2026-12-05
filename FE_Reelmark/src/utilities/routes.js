
export const routes = Object.freeze({
  home: "/",
  about: "/about",
  products: "/products",
  legacyRecipes: "/recipes/*",
  partners: "/partners",
  contact: "/contact",
  admin: "/admin",
  product: (slug) => `/products/${encodeURIComponent(slug)}`,
  inquiry: (product, purpose = "products") =>
    `/contact?${new URLSearchParams({ ...(product ? { product } : {}), purpose })}`,
});
export const navigation = [
  { path: routes.about, label: "Về TVS" },
  { path: routes.products, label: "Sản phẩm" },
  { path: routes.partners, label: "Nhượng quyền" },
  { path: routes.contact, label: "Liên hệ" },
];
export const publicRoutes = [
  routes.home,
  ...navigation.map((item) => item.path),
];
export const franchisePurpose = "franchise";
export const purposes = [
  ["products", "Tư vấn sản phẩm"],
  [franchisePurpose, "Tư vấn nhượng quyền"],
];
