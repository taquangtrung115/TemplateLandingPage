import React from 'react';

export default function WorkspaceApplicationLinks({ appName, links }) {
  if (!links) return null;

  return (
    <div className="workspace-app-actions" role="group" aria-label={`Liên kết ${appName}`}>
      <a href={links.admin} target="_blank" rel="noopener noreferrer">Quản trị <span aria-hidden="true">↗</span></a>
      <a href={links.user} target="_blank" rel="noopener noreferrer">Trang người dùng <span aria-hidden="true">↗</span></a>
    </div>
  );
}
