import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { categoriesApi, tasksApi, usersApi } from '../api/client.js';
import { STATUSES } from '../constants.js';
import PriorityDropdown from '../components/PriorityDropdown.jsx';
import AssigneeDropdown from '../components/AssigneeDropdown.jsx';

const empty = { title: '', description: '', status: 'Pending', priority: 'Medium', dueDate: '', categoryId: '', assignedToId: '' };

const formFromTask = (task) => ({
  title: task.title,
  description: task.description || '',
  status: task.status,
  priority: task.priority,
  dueDate: task.dueDate ? task.dueDate.slice(0, 10) : '',
  categoryId: task.categoryId ?? '',
  assignedToId: task.assignedToId ?? '',
});

export default function TaskForm({ taskId, initialTask, statusUpdate, modalContent = false, onCancel, onSaved }) {
  const params = useParams();
  const id = taskId || params.id; // present when editing
  const navigate = useNavigate();
  const [form, setForm] = useState(() => initialTask ? formFromTask(initialTask) : empty);
  const [categories, setCategories] = useState([]);
  const [users, setUsers] = useState([]);
  const [error, setError] = useState('');
  const [fieldErrors, setFieldErrors] = useState({});
  const [busy, setBusy] = useState(false);
  const [loadError, setLoadError] = useState('');
  const [loadAttempt, setLoadAttempt] = useState(0);
  const [loadedTaskId, setLoadedTaskId] = useState(() =>
    initialTask?.id == null ? null : String(initialTask.id)
  );
  const hasInitialTask = Boolean(initialTask && String(initialTask.id) === String(id));
  const taskReady = !id || hasInitialTask || loadedTaskId === String(id);

  useEffect(() => {
    categoriesApi.list().then(setCategories).catch(() => {});
    usersApi.list().then(setUsers).catch(() => {});
  }, []);

  useEffect(() => {
    if (hasInitialTask) {
      setLoadError('');
      if (loadedTaskId !== String(id)) {
        setForm(formFromTask(initialTask));
        setLoadedTaskId(String(id));
      }
      return undefined;
    }
    if (!id || loadedTaskId === String(id)) return undefined;
    let cancelled = false;
    setLoadError('');
    tasksApi.get(id)
      .then((task) => {
        if (cancelled) return;
        setForm(formFromTask(task));
        setLoadedTaskId(String(id));
      })
      .catch((e) => {
        if (!cancelled) setLoadError(e.message);
      });
    return () => {
      cancelled = true;
    };
  }, [id, initialTask?.id, loadAttempt, loadedTaskId]);

  useEffect(() => {
    if (!statusUpdate || String(statusUpdate.taskId) !== String(id)) return;
    setForm((current) => ({ ...current, status: statusUpdate.status }));
  }, [id, statusUpdate]);

  const set = (k) => (e) => setForm((current) => ({ ...current, [k]: e.target.value }));
  const errorsFor = (f) =>
    Object.entries(fieldErrors).filter(([k]) => k.toLowerCase() === f).flatMap(([, v]) => v);

  const onSubmit = async (e) => {
    e.preventDefault();
    setError(''); setFieldErrors({});
    if (!form.title.trim()) { setFieldErrors({ title: ['Title is required.'] }); return; }

    const body = {
      title: form.title.trim(),
      description: form.description.trim() || null,
      status: form.status,
      priority: form.priority,
      dueDate: form.dueDate || null,
      categoryId: form.categoryId ? Number(form.categoryId) : null,
      assignedToId: form.assignedToId ? Number(form.assignedToId) : null,
    };

    setBusy(true);
    try {
      const saved = id ? await tasksApi.update(id, body) : await tasksApi.create(body);
      if (onSaved) onSaved(saved);
      else navigate(`/tasks/${saved.id}`, { replace: true });
    } catch (err) {
      setError(err.message);
      setFieldErrors(err.errors || {});
    } finally { setBusy(false); }
  };

  return (
    <>
      {!modalContent && (
        <>
          <p className="crumbs"><Link to="/tasks">Tasks</Link> / {id ? `Edit TASK-${id}` : 'Create'}</p>
          <h1>{id ? 'Edit task' : 'Create task'}</h1>
        </>
      )}
      {modalContent && <h2 className="task-form-modal-title">{id ? 'Edit task' : 'Create task'}</h2>}
      <form className={`card form-card${modalContent ? ' task-form-modal' : ''}`} onSubmit={onSubmit} noValidate>
        {error && <div className="alert" role="alert">{error}</div>}
        {!taskReady && !loadError && <p className="muted" role="status">Loading task...</p>}
        {loadError && (
          <div className="alert" role="alert">
            {loadError}
            <button className="btn-secondary" type="button" onClick={() => setLoadAttempt((attempt) => attempt + 1)}>Retry</button>
          </div>
        )}

        {taskReady && (
        <fieldset className="task-form-fields" disabled={busy}>
          <label htmlFor="title">Title *</label>
          <input id="title" maxLength={200} value={form.title} onChange={set('title')} required />
          {errorsFor('title').map((m) => <p className="field-error" key={m}>{m}</p>)}

          <label htmlFor="description">Description</label>
          <textarea id="description" rows={5} maxLength={2000} value={form.description} onChange={set('description')} />

          <div className="form-grid">
            <div>
              <label htmlFor="status">Status</label>
              <select id="status" value={form.status} onChange={set('status')}>
                {STATUSES.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
              </select>
            </div>
            <div>
              <label htmlFor="priority">Priority</label>
              <PriorityDropdown
                id="priority"
                value={form.priority}
                onChange={(priority) => setForm((current) => ({ ...current, priority }))}
              />
            </div>
            <div>
              <label htmlFor="categoryId">Category</label>
              <select id="categoryId" value={form.categoryId} onChange={set('categoryId')}>
                <option value="">None</option>
                {categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </div>
            <div>
              <label htmlFor="assignedToId">Assignee</label>
              <AssigneeDropdown
                id="assignedToId"
                value={form.assignedToId}
                users={users}
                onChange={(assignedToId) => setForm((current) => ({ ...current, assignedToId }))}
              />
            </div>
            <div>
              <label htmlFor="dueDate">Due date</label>
              <input id="dueDate" type="date" value={form.dueDate} onChange={set('dueDate')} />
            </div>
          </div>
        </fieldset>
        )}

        <div className="actions form-actions">
          <button className="btn-primary inline" disabled={busy || !taskReady}>{busy ? 'Saving…' : id ? 'Save changes' : 'Create task'}</button>
          {onCancel
            ? <button className="btn-secondary" type="button" onClick={onCancel}>Cancel</button>
            : <Link className="btn-secondary as-link" to={id ? `/tasks/${id}` : '/tasks'}>Cancel</Link>}
        </div>
      </form>
    </>
  );
}
