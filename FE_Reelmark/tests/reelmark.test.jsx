import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, expect, test, vi } from "vitest";
import { MemoryRouter } from "react-router-dom";
import App from "../src/App.jsx";
import { CatalogContext, CatalogProvider } from "../src/components/CatalogProvider.jsx";
import ContactForm from "../src/components/ContactForm.jsx";
import AdminContentEditor from "../src/components/AdminContentEditor.jsx";
import { productImageUrl, reelmarkService, scopeRequest, workspaceBase } from "../src/services/reelmark-service.js";
import { catalog } from "./fixtures/catalog.js";
import { editorial } from "./fixtures/editorial.js";

afterEach(() => vi.restoreAllMocks());

test("product API collects both pages and displays the image from Quoting", async () => {
  const products = vi.spyOn(reelmarkService, "products");
  products.mockResolvedValueOnce({ items: [], hasMore: true }).mockResolvedValueOnce({ hasMore: false, items: [{
    id: "product-live", code: "TVS-A", name: "Sản phẩm lấy từ Quoting", description: "Quoting", unit: "Gói",
    imageUrl: "https://example.test/new-product.png", groupId: "tvs", categoryName: "Từ Quoting", usesCustomImage: false,
  }] });
  render(<MemoryRouter initialEntries={["/products"]}><CatalogProvider><App /></CatalogProvider></MemoryRouter>);
  const image = await screen.findByRole("img", { name: "Sản phẩm lấy từ Quoting" });
  expect(image).toHaveAttribute("src", "https://example.test/new-product.png");
  expect(image.parentElement).toHaveClass("quoting-catalog-media");
  expect(products.mock.calls.map(([page]) => page)).toEqual([1, 2]);
});

test("the contact form keeps the same request id on retry and waits for backend confirmation", async () => {
  const send = vi.spyOn(reelmarkService, "sendInquiry")
    .mockRejectedValueOnce(new Error("Chưa gửi được, vui lòng thử lại"))
    .mockResolvedValueOnce({ id: "saved-id" });
  const user = userEvent.setup();
  render(<CatalogContext.Provider value={catalog}><ContactForm context={{ need: "products", product: "beef-balls" }} /></CatalogContext.Provider>);
  await user.type(screen.getByLabelText("Họ và tên *"), "Khách kiểm thử");
  await user.type(screen.getByLabelText("Email *"), "reelmark@example.test");
  await user.click(screen.getByRole("button", { name: "Gửi yêu cầu tư vấn" }));
  expect(await screen.findByRole("alert")).toHaveTextContent("Chưa gửi được");
  expect(screen.getByLabelText("Họ và tên *")).toHaveValue("Khách kiểm thử");
  await user.click(screen.getByRole("button", { name: "Gửi yêu cầu tư vấn" }));
  await waitFor(() => expect(screen.getByRole("status")).toHaveTextContent("TVS đã nhận được yêu cầu"));
  expect(send.mock.calls[0][0]).toEqual(send.mock.calls[1][0]);
  expect(send.mock.calls[1][0]).toMatchObject({ productId: "beef-balls", email: "reelmark@example.test", need: "products" });
});

test("scoped routes and uploaded images are bound to the selected tenant", () => {
  expect(workspaceBase("/t/private-workspace/products")).toBe("/t/private-workspace");
  expect(new URL(scopeRequest("/inquiries", "private-workspace")).pathname).toBe("/t/private-workspace/api/v1/reelmark/inquiries");
  expect(new URL(productImageUrl("/api/v1/quoting/product-images/CB-01.png", "private-workspace")).pathname)
    .toBe("/t/private-workspace/api/v1/quoting/product-images/CB-01.png");
  expect(new URL(productImageUrl("/t/private-workspace/api/v1/quoting/product-images/uploads/a.png", "private-workspace")).pathname)
    .toBe("/t/private-workspace/api/v1/quoting/product-images/uploads/a.png");
  expect(productImageUrl("/t/another-workspace/api/v1/quoting/product-images/uploads/a.png", "private-workspace")).toBe("");
  expect(productImageUrl("javascript:alert(1)", "private-workspace")).toBe("");
});

test("admin defaults a product to Quoting and can save and clear a Reelmark image", async () => {
  vi.spyOn(reelmarkService, "adminContent").mockResolvedValue({ ...editorial, revision: 1, productImages: {} });
  const save = vi.spyOn(reelmarkService, "saveContent").mockImplementation(async ({ expectedRevision, ...payload }) => ({ ...payload, revision: expectedRevision + 1 }));
  render(<CatalogContext.Provider value={catalog}><AdminContentEditor token="test-admin" section="images" /></CatalogContext.Provider>);
  fireEvent.change(await screen.findByLabelText("Sản phẩm"), { target: { value: "beef-balls" } });
  expect(screen.getByLabelText("Nguồn ảnh")).toHaveValue("quoting");
  fireEvent.change(screen.getByLabelText("Nguồn ảnh"), { target: { value: "custom" } });
  fireEvent.change(screen.getByLabelText("URL ảnh riêng"), { target: { value: "https://example.test/override.png" } });
  fireEvent.click(screen.getByRole("button", { name: "Lưu nội dung" }));
  await waitFor(() => expect(save.mock.calls[0]?.[0].productImages).toEqual({ "beef-balls": "https://example.test/override.png" }));
  await waitFor(() => expect(screen.getByRole("status")).toHaveTextContent("Đã lưu"));
  fireEvent.change(screen.getByLabelText("Nguồn ảnh"), { target: { value: "quoting" } });
  fireEvent.click(screen.getByRole("button", { name: "Lưu nội dung" }));
  await waitFor(() => expect(save.mock.calls[1]?.[0]).toMatchObject({ productImages: {}, expectedRevision: 2 }));
});
