import TaskModal from './TaskModal.jsx';

export default function ConfirmModal({
  title,
  message,
  confirmLabel = 'Confirm',
  busy = false,
  error = '',
  onCancel,
  onConfirm,
}) {
  const cancel = () => {
    if (!busy) onCancel?.();
  };

  return (
    <TaskModal onClose={cancel} title={title} className="task-confirm-modal">
      <h2 className="confirm-modal-title">{title}</h2>
      <p className="confirm-modal-message">{message}</p>
      {error && <div className="alert" role="alert">{error}</div>}
      <div className="confirm-modal-actions">
        <button className="btn-secondary" type="button" onClick={cancel} disabled={busy}>Cancel</button>
        <button className="btn-danger" type="button" onClick={onConfirm} disabled={busy}>
          {busy ? 'Deleting…' : confirmLabel}
        </button>
      </div>
    </TaskModal>
  );
}
