
import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { tasksApi } from '../api/client.js';
import { STATUSES, fmtDate } from '../constants.js';
import { PriorityTag, StatusLozenge } from '../components/Lozenge.jsx';
import ConfirmModal from '../components/ConfirmModal.jsx';
import TaskModal from '../components/TaskModal.jsx';
import TaskForm from './TaskForm.jsx';
import { useTaskChanges } from '../realtime/TaskRealtimeProvider.jsx';

export default function TaskDetail({
  id: modalId,
  modal = false,
  startEditing = false,
  onClose,
  onDeleted,
  onUpdated,
}) {
  const params = useParams();
  const id = modalId || params.id;
  const taskChangedEvent = useTaskChanges();
  const navigate = useNavigate();

  const [task, setTask] = useState(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const [editing, setEditing] = useState(startEditing);
  const [confirmDeleteOpen, setConfirmDeleteOpen] = useState(false);
  const [deleteBusy, setDeleteBusy] = useState(false);
  const [statusUpdate, setStatusUpdate] = useState(null);
  const taskRequestId = useRef(0);

  // Load task data
  useEffect(() => {
    let cancelled = false;
    const requestId = ++taskRequestId.current;

    setLoading(true);
    setTask(null);
    setError('');

    tasksApi
      .get(id)
      .then((data) => {
        if (!cancelled && requestId === taskRequestId.current) {
          setTask(data);
        }
      })
      .catch((err) => {
        if (!cancelled && requestId === taskRequestId.current) {
          setError(err.message);
        }
      })
      .finally(() => {
        if (!cancelled && requestId === taskRequestId.current) {
          setLoading(false);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [id]);

  useEffect(() => {
    let cancelled = false;
    const handleTaskChanged = (event) => {
      const update = event.detail;
      if (update.action !== 'status-updated' && update.action !== 'updated') return;
      if (String(update.taskId) !== String(id)) return;

      if (update.action === 'status-updated') {
        setStatusUpdate({ taskId: update.taskId, status: update.status });
      }

      const requestId = ++taskRequestId.current;
      tasksApi.get(id)
        .then((data) => {
          if (!cancelled && requestId === taskRequestId.current) {
            setTask(data);
            setError('');
          }
        })
        .catch((err) => {
          if (!cancelled && requestId === taskRequestId.current) setError(err.message);
        })
        .finally(() => {
          if (!cancelled && requestId === taskRequestId.current) setLoading(false);
        });
    };

    window.addEventListener(taskChangedEvent, handleTaskChanged);
    return () => {
      cancelled = true;
      window.removeEventListener(taskChangedEvent, handleTaskChanged);
    };
  }, [id, taskChangedEvent]);

  // Sync editing mode
  useEffect(() => {
    setEditing(startEditing);
  }, [startEditing]);

  // Close
  const closeModal = () => {
    if (modal) {
      onClose?.();
    } else {
      navigate('/tasks');
    }
  };

  // Change status
  const changeStatus = async (event) => {
    const status = event.target.value;

    setError('');

    try {
      const updated = await tasksApi.setStatus(id, status);

      setTask((current) => ({
        ...current,
        ...updated,
      }));

      onUpdated?.(updated);
    } catch (err) {
      setError(err.message);
    }
  };

  // Delete
  const remove = async () => {
    setError('');
    setDeleteBusy(true);

    try {
      await tasksApi.remove(id);

      if (modal) {
        onDeleted?.();
      } else {
        navigate('/tasks', { replace: true });
      }
    } catch (err) {
      setError(err.message);
    } finally {
      setDeleteBusy(false);
    }
  };

  // Loading and error content
  const loadingContent = (
    <div className="modal-loading">
      <p className="muted">
        Loading task...
      </p>
    </div>
  );

  const errorContent = (
    <div>
      <div className="alert" role="alert">
        {error}
      </div>

      <button
        className="btn-secondary"
        type="button"
        onClick={closeModal}
      >
        Close
      </button>
    </div>
  );

  // Edit content
  const editContent = task && (
    <TaskForm
      key={task.id}
      taskId={id}
      initialTask={task}
      statusUpdate={statusUpdate}
      modalContent
      onCancel={closeModal}
      onSaved={(saved) => {
        setTask(saved);
        onUpdated?.(saved);

        if (modal) {
          closeModal();
        } else {
          setEditing(false);
        }
      }}
    />
  );

  // Details content
  const detailContent = task && (
    <>
      {modal ? (
        <div className="modal-task-heading">
          <p className="crumbs">TASK-{task.id}</p>

          <h2>{task.title}</h2>

          <div className="modal-task-meta">
            <StatusLozenge value={task.status} />
            <PriorityTag value={task.priority} />
          </div>

          <div className="actions">
            <button
              className="btn-secondary"
              type="button"
              onClick={() => setEditing(true)}
            >
              Edit
            </button>

            <button
              className="btn-danger"
              type="button"
              onClick={() => setConfirmDeleteOpen(true)}
            >
              Delete
            </button>
          </div>
        </div>
      ) : (
        <>
          <p className="crumbs">
            <Link to="/tasks">Tasks</Link> / TASK-{task.id}
          </p>

          <div className="page-head">
            <h1>{task.title}</h1>

            <div className="actions">
              <button
                className="btn-secondary"
                type="button"
                onClick={() => setEditing(true)}
              >
                Edit
              </button>

              <button
                className="btn-danger"
                type="button"
                onClick={() => setConfirmDeleteOpen(true)}
              >
                Delete
              </button>
            </div>
          </div>
        </>
      )}

      {error && (
        <div className="alert" role="alert">
          {error}
        </div>
      )}

      <div className="detail-layout">
        <section className="card">
          <h2>Description</h2>

          <p className="desc">
            {task.description || (
              <span className="muted">No description.</span>
            )}
          </p>
        </section>

        <aside className="card">
          <dl className="detail">
            <dt>Status</dt>

            <dd>
              <select
                aria-label="Change status"
                value={task.status}
                onChange={changeStatus}
              >
                {STATUSES.map((status) => (
                  <option
                    key={status.value}
                    value={status.value}
                  >
                    {status.label}
                  </option>
                ))}
              </select>

              {!modal && (
                <StatusLozenge value={task.status} />
              )}
            </dd>

            {!modal && (
              <>
                <dt>Priority</dt>
                <dd>
                  <PriorityTag value={task.priority} />
                </dd>
              </>
            )}

            <dt>Category</dt>
            <dd>{task.categoryName || '–'}</dd>

            <dt>Assignee</dt>
            <dd>{task.assignedToName || 'Unassigned'}</dd>

            <dt>Reporter</dt>
            <dd>{task.createdByName}</dd>

            <dt>Due date</dt>
            <dd>{fmtDate(task.dueDate)}</dd>

            <dt>Created</dt>
            <dd>{fmtDate(task.createdAt)}</dd>

            <dt>Updated</dt>
            <dd>{fmtDate(task.updatedAt)}</dd>
          </dl>
        </aside>
      </div>
    </>
  );

  // Standalone page
  if (!modal) {
    if (loading) return <p className="muted">Loading task...</p>;
    if (error && !task) return errorContent;

    if (editing) return editContent;

    if (confirmDeleteOpen) {
      return (
        <ConfirmModal
          title="Delete task"
          message={`Delete "${task.title}"? This cannot be undone.`}
          confirmLabel="Delete"
          busy={deleteBusy}
          error={error}
          onCancel={() => setConfirmDeleteOpen(false)}
          onConfirm={remove}
        />
      );
    }

    return detailContent;
  }

  // Modal: Always render the modal first.
  // Then render loading, error, edit, or details inside it.
  if (confirmDeleteOpen && !loading && task) {
    return (
      <>
        <TaskModal
          onClose={closeModal}
          title={editing ? 'Edit task' : 'Task details'}
        >
          {editing ? editContent : detailContent}
        </TaskModal>

        <ConfirmModal
          title="Delete task"
          message={`Delete "${task.title}"? This cannot be undone.`}
          confirmLabel="Delete"
          busy={deleteBusy}
          error={error}
          onCancel={() => setConfirmDeleteOpen(false)}
          onConfirm={remove}
        />
      </>
    );
  }

  return (
    <TaskModal
      onClose={closeModal}
      title={
        editing
          ? 'Edit task'
          : 'Task details'
      }
    >
      {loading
        ? loadingContent
        : error && !task
          ? errorContent
          : editing
            ? editContent
            : detailContent}
    </TaskModal>
  );
}
