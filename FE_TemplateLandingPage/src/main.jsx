import '../../packages/portal-ready.js';
import { workspaceBasename } from './utils/tenantScope';
import React from 'react';
import ReactDOM from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import App from './App';
import './index.css';

ReactDOM.createRoot(document.getElementById('root')).render(
  <React.StrictMode>
    <BrowserRouter basename={workspaceBasename()}>
      <App />
    </BrowserRouter>
  </React.StrictMode>,
);
