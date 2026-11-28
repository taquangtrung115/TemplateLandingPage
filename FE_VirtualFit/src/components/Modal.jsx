import { useEffect, useRef } from 'react';
import { X } from 'lucide-react';

export default function Modal({ title, onClose, children, drawer = false, locked = false, wide = false }) {
  const dialog = useRef(null);
  useEffect(() => {
    const element = dialog.current;
    const opener = document.activeElement;
    element.showModal();
    return () => {
      element.close();
      if (opener instanceof HTMLElement && opener.isConnected) opener.focus({ preventScroll: true });
    };
  }, []);
  return <dialog ref={dialog} className={drawer ? 'modal drawer' : wide ? 'modal wide' : 'modal'} aria-label={title}
    onCancel={event => { event.preventDefault(); if (!locked) onClose(); }}>
    <header className="modal-head"><h2>{title}</h2>
      <button className="icon-button" aria-label="Đóng" type="button" disabled={locked} onClick={onClose}><X size={20} /></button>
    </header>
    {children}
  </dialog>;
}
