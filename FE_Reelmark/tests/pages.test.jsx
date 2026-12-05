import { CatalogContext } from "../src/components/CatalogProvider.jsx";
import { ContentContext } from "../src/components/ContentProvider.jsx";
import { catalog } from "./fixtures/catalog.js";
import { editorial } from "./fixtures/editorial.js";
import { test, expect } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import App from "../src/App.jsx";
import { publicRoutes, routes } from "../src/utilities/routes.js";

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const show = (route) =>
  render(
    <MemoryRouter initialEntries={[route]}>
      <CatalogContext.Provider value={catalog}><ContentContext.Provider value={editorial}><App /></ContentContext.Provider></CatalogContext.Provider>
    </MemoryRouter>,
  );
const allowed = /^\/(?:about|products|partners|contact)(?:\/|\?|$)/;

test("exposes only the public product and franchise website routes", () => {
  expect(publicRoutes).toEqual(["/", "/about", "/products", "/partners", "/contact"]);
});

for (const route of [...publicRoutes, "/this-page-does-not-exist"]) {
  test(`React page renders local images and English links: ${route}`, () => {
    const { container } = show(route);
    expect(screen.getAllByRole("heading", { level: 1 })).toHaveLength(1);
    expect(
      screen.getByRole("navigation", { name: "Điều hướng chính" }),
    ).toBeInTheDocument();
    expect(container.querySelector("#main")).toBeInTheDocument();
    expect(container.querySelector("footer")).toBeInTheDocument();
    for (const image of container.querySelectorAll("img")) {
      expect(image.alt).not.toBe("");
      if (image.getAttribute("src").startsWith("https://example.test/quoting/")) continue;
      expect(image.getAttribute("src")).toBe("/assets/images/brand/tvs-logo.png");
      expect(
        fs.existsSync(path.join(root, "public", image.getAttribute("src"))),
      ).toBe(true);
    }
    for (const anchor of container.querySelectorAll("a[href]")) {
      const href = anchor.getAttribute("href");
      if (href.startsWith("/") && href !== "/") expect(href).toMatch(allowed);
    }
    expect(document.title).not.toBe("");
  });
}

test("every product links to contact with its English product context", () => {
  show(routes.product("beef-balls"));
  expect(screen.getByRole("link", { name: "Tư vấn món này" })).toHaveAttribute(
    "href",
    "/contact?product=beef-balls&purpose=products",
  );
});

test("Vercel rewrites support loading and refreshing nested React routes", () => {
  const config = JSON.parse(
    fs.readFileSync(path.join(root, "vercel.json"), "utf8"),
  );
  expect(config.framework).toBe("vite");
  expect(config.outputDirectory).toBe("dist");
  expect(config.rewrites).toContainEqual({
    source: "/((?!assets/|api/|t/[^/]+/api/).*)",
    destination: "/index.html",
  });
});
