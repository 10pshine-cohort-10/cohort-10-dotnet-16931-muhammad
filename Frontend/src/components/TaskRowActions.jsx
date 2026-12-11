export default function TaskRowActions({ task, onView, onEdit, onDelete }) {
  const handleAction = (action) => (event) => {
    event.preventDefault();
    event.stopPropagation();
    action();
  };

  return (
    <div className="task-row-actions">
      <button
        className="task-row-action"
        type="button"
        aria-label={`View ${task.title}`}
        title="View task"
        onClick={handleAction(onView)}
      >
        <svg viewBox="0 0 24 24" aria-hidden="true">
          <path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6-10-6-10-6z" />
          <circle cx="12" cy="12" r="2.5" />
        </svg>
      </button>
      <button
        className="task-row-action"
        type="button"
        aria-label={`Edit ${task.title}`}
        title="Edit task"
        onClick={handleAction(onEdit)}
      >
        <svg viewBox="0 0 24 24" aria-hidden="true">
          <path d="M12 20h9" />
          <path d="M16.5 3.5a2.1 2.1 0 013 3L8 18l-4 1 1-4z" />
        </svg>
      </button>
      <button
        className="task-row-action task-row-delete"
        type="button"
        aria-label={`Delete ${task.title}`}
        title="Delete task"
        onClick={handleAction(onDelete)}
      >
        <svg viewBox="0 0 24 24" aria-hidden="true">
          <path d="M3 6h18M8 6V4h8v2m3 0-1 14H6L5 6m4 4v6m6-6v6" />
        </svg>
      </button>
    </div>
  );
}
