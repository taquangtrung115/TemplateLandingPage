import '../../packages/portal-ready.js';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import '@fontsource-variable/inter';
import '@fontsource-variable/jetbrains-mono';
import '@oneportal/uiverse-ui/styles.css';
import App from './App';
import { workspaceBasename } from './utils/tenantScope';
import './index.css';
import './studio.css';

createRoot(document.getElementById('root')).render(<StrictMode><BrowserRouter basename={workspaceBasename()}><App /></BrowserRouter></StrictMode>);
