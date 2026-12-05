const featured = [
  ["beef-balls", "Bò viên Tân Việt Sin", "fish-balls", "Bò viên"],
  ["test-dimsum-1", "Há cảo tôm mẫu", "dimsum", "Dimsum"],
  ["test-roll-1", "Chả giò mẫu", "spring-rolls", "Chả giò"],
  ["test-cake-1", "Chả cá mẫu", "fish-cakes", "Chả quết"],
  ["test-sausage-1", "Xúc xích mẫu", "sausages", "Xúc xích"],
  ["test-other-1", "Đậu hủ mẫu", "others", "Món khác"],
];
const additional = Array.from({ length: 25 }, (_, index) => index < 8
  ? [`test-dimsum-${index + 2}`, `Dimsum mẫu ${index + 2}`, "dimsum", "Dimsum"]
  : index < 11 ? [`test-roll-${index + 2}`, `Chả giò mẫu ${index + 2}`, "spring-rolls", "Chả giò"]
    : [`test-other-${index + 2}`, `Món mẫu ${index + 2}`, "others", "Món khác"]);

export const products = [...featured, ...additional].map(([id, name, category, categoryName], index) => ({
  id, slug: id, name, category, categoryName, code: `QA-${index + 1}`, unit: "Gói", description: "Sản phẩm kiểm thử",
  images: [`https://example.test/quoting/${id}.png`],
}));
export const catalog = { products, loading: false, error: "" };
