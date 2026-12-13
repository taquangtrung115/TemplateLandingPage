import '../../packages/portal-ready.js';
import React from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import App from "./App.jsx";
import { CatalogProvider } from "./components/CatalogProvider.jsx";
import { ContentProvider } from "./components/ContentProvider.jsx";
import { workspaceBase } from "./services/reelmark-service.js";
import "./styles/tokens.css";
import "./styles/site.css";
import "./styles/hero.css";

createRoot(document.getElementById("root")).render(
  <React.StrictMode>
    <BrowserRouter basename={workspaceBase()}>
      <CatalogProvider><ContentProvider><App /></ContentProvider></CatalogProvider>
    </BrowserRouter>
  </React.StrictMode>,
);
