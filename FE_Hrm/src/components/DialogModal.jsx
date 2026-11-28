import { useEffect, useId, useRef } from 'react';
import { X } from 'lucide-react';

export default function DialogModal({ title, children, onClose, drawer = false }) {
  const ref = useRef(null);
  const pointerOutside = useRef(false);
  const titleId = useId();

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog.open) dialog.showModal();
    return () => {
      if (dialog.open) dialog.close();
    };
  }, []);

  function outside(event) {
    const { left, right, top, bottom } = event.currentTarget.getBoundingClientRect();
    return event.target === event.currentTarget && (event.clientX < left || event.clientX > right || event.clientY < top || event.clientY > bottom);
  }

  return <dialog ref={ref} aria-labelledby={titleId} closedby="any" className={drawer ? 'dialog drawer' : 'dialog'}
    onCancel={event => { event.preventDefault(); onClose(); }}
    onClose={event => { event.currentTarget.returnValue = ''; if (!event.currentTarget.open) onClose(); }}
    onPointerDown={event => { pointerOutside.current = !('closedBy' in HTMLDialogElement.prototype) && outside(event); }}
    onPointerUp={event => { if (pointerOutside.current && outside(event)) onClose(); pointerOutside.current = false; }}>
    <header className="dialog-head"><h2 id={titleId}>{title}</h2>
      <button type="button" className="icon-button" onClick={onClose} aria-label="Đóng"><X /></button>
    </header>
    <div className="dialog-body">{children}</div>
  </dialog>;
}
