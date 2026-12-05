
export const routes = Object.freeze({
  home: "/",
  about: "/about",
  products: "/products",
  recipes: "/recipes",
  partners: "/partners",
  contact: "/contact",
  admin: "/admin",
  product: (slug) => `/products/${encodeURIComponent(slug)}`,
  recipe: (slug) => `/recipes/${encodeURIComponent(slug)}`,
  inquiry: (product, purpose = "products") =>
    `/contact?${new URLSearchParams({ ...(product ? { product } : {}), purpose })}`,
});
export const navigation = [
  { path: routes.about, label: "Về TVS" },
  { path: routes.products, label: "Sản phẩm" },
  { path: routes.recipes, label: "Món ngon mỗi ngày" },
  { path: routes.partners, label: "Hợp tác" },
  { path: routes.contact, label: "Liên hệ" },
];
export const publicRoutes = [
  routes.home,
  ...navigation.map((item) => item.path),
];
export const purposes = [
  ["products", "Tư vấn sản phẩm & nơi mua"],
  ["distribution", "Hợp tác phân phối thực phẩm"],
  ["market-development", "Phát triển thị trường"],
  ["chain-operations", "Vận hành chuỗi"],
  ["other", "Nội dung khác"],
];
