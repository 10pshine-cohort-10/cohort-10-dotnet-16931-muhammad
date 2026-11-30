import { useEffect, useRef } from 'react';

export default function TaskModal({ onClose, title, className = '', children }) {
  const onCloseRef = useRef(onClose);
  onCloseRef.current = onClose;

  useEffect(() => {
    const closeOnEscape = (event) => {
      if (event.key === 'Escape') onCloseRef.current?.();
    };
    const previousOverflow = document.body.style.overflow;

    document.addEventListener('keydown', closeOnEscape);
    document.body.style.overflow = 'hidden';
    return () => {
      document.removeEventListener('keydown', closeOnEscape);
      document.body.style.overflow = previousOverflow;
    };
  }, []);

  return (
    <div
      className="task-modal-backdrop"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) onClose?.();
      }}
    >
      <section className={`task-modal${className ? ` ${className}` : ''}`} role="dialog" aria-modal="true" aria-label={title}>
        <button className="task-modal-close" type="button" onClick={onClose} aria-label={`Close ${title.toLowerCase()}`}>×</button>
        {children}
      </section>
    </div>
  );
}
