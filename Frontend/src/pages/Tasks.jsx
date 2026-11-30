
import { useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { categoriesApi, tasksApi } from '../api/client.js';
import { STATUSES, fmtDate, isOverdue } from '../constants.js';
import { PriorityTag } from '../components/Lozenge.jsx';
import PriorityDropdown from '../components/PriorityDropdown.jsx';
import UserAvatar from '../components/UserAvatar.jsx';
import ConfirmModal from '../components/ConfirmModal.jsx';
import TaskModal from '../components/TaskModal.jsx';
import TaskDetail from './TaskDetail.jsx';
import TaskForm from './TaskForm.jsx';
import { useTaskStatusUpdates } from '../realtime/TaskRealtimeProvider.jsx';

const MAX_CSV_SIZE = 5 * 1024 * 1024;

export default function Tasks() {
  const [params] = useSearchParams();
  const taskStatusUpdatedEvent = useTaskStatusUpdates();

  const [filters, setFilters] = useState({
    search: '',
    status: params.get('status') || '',
    priority: '',
    categoryId: '',
    page: 1,
  });

  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [categories, setCategories] = useState([]);
  const [result, setResult] = useState(null);
  const [error, setError] = useState('');
  const [viewMode, setViewMode] = useState('table');
  const [importing, setImporting] = useState(false);
  const [exporting, setExporting] = useState(false);
  const [notice, setNotice] = useState('');
  const fileInputRef = useRef(null);

  const [selectedTask, setSelectedTask] = useState(null);
  const [createModalOpen, setCreateModalOpen] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState(null);
  const [deleteBusy, setDeleteBusy] = useState(false);
  const [refreshKey, setRefreshKey] = useState(0);
  const [draggedTaskId, setDraggedTaskId] = useState(null);
  const [dragOverStatus, setDragOverStatus] = useState('');

  useEffect(() => {
    const refreshTasks = () => setRefreshKey((key) => key + 1);
    window.addEventListener(taskStatusUpdatedEvent, refreshTasks);
    return () => window.removeEventListener(taskStatusUpdatedEvent, refreshTasks);
  }, [taskStatusUpdatedEvent]);

  // Load categories
  useEffect(() => {
    categoriesApi
      .list()
      .then(setCategories)
      .catch(() => {});
  }, []);

  // Debounce search
  useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedSearch(filters.search);
    }, 300);

    return () => clearTimeout(timer);
  }, [filters.search]);

  // Load tasks
  useEffect(() => {
    let cancelled = false;

    setError('');

    tasksApi
      .list({
        ...filters,
        search: debouncedSearch,
        pageSize: 10,
      })
      .then((data) => {
        if (!cancelled) {
          setResult(data);
        }
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err.message);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [
    debouncedSearch,
    filters.status,
    filters.priority,
    filters.categoryId,
    filters.page,
    refreshKey,
  ]);

  // Update filters
  const set = (key) => (event) => {
    setFilters((current) => ({
      ...current,
      [key]: event.target.value,
      page: 1,
    }));
  };

  const pages = result
    ? Math.max(1, Math.ceil(result.total / result.pageSize))
    : 1;

  // Open task in view or edit mode
  const openTask = (id, editing = false) => {
    setSelectedTask({
      id,
      editing,
    });
  };

  // Close task modal
  const closeTask = () => {
    setSelectedTask(null);
  };

  // Delete task
  const removeTask = async (id) => {
    setError('');
    setDeleteBusy(true);

    try {
      await tasksApi.remove(id);

      setDeleteTarget(null);
      setRefreshKey((key) => key + 1);
    } catch (err) {
      setError(err.message);
    } finally {
      setDeleteBusy(false);
    }
  };

  const updateTaskStatus = async (id, status) => {
    setError('');

    try {
      const updated = await tasksApi.setStatus(id, status);

      setResult((current) =>
        current
          ? {
              ...current,
              items: current.items.map((task) =>
                task.id === id
                  ? { ...task, ...updated }
                  : task
              ),
            }
          : current
      );

      setRefreshKey((key) => key + 1);
    } catch (err) {
      setError(err.message);
    }
  };

  // Change task status
  const changeTaskStatus = (id, event) => {
    event.stopPropagation();
    updateTaskStatus(id, event.target.value);
  };

  const handleTaskDragStart = (event, task) => {
    event.dataTransfer.effectAllowed = 'move';
    event.dataTransfer.setData('text/plain', String(task.id));
    setDraggedTaskId(task.id);
  };

  const handleColumnDragOver = (event, status) => {
    event.preventDefault();
    event.dataTransfer.dropEffect = 'move';
    setDragOverStatus(status);
  };

  const handleTaskDrop = (event, status) => {
    event.preventDefault();
    const id = event.dataTransfer.getData('text/plain') || String(draggedTaskId ?? '');
    const task = result?.items.find((item) => String(item.id) === id);
    setDraggedTaskId(null);
    setDragOverStatus('');

    if (task && task.status !== status) {
      updateTaskStatus(task.id, status);
    }
  };

  // Update task after editing
  const handleTaskUpdated = (updated) => {
    setResult((current) =>
      current
        ? {
            ...current,
            items: current.items.map((task) =>
              task.id === updated.id
                ? { ...task, ...updated }
                : task
            ),
          }
        : current
    );

    setRefreshKey((key) => key + 1);
  };

  const importTasks = async (event) => {
    const input = event.currentTarget;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;

    setError('');
    setNotice('');

    if (!file.name.toLowerCase().endsWith('.csv')) {
      setError('Choose a .csv file to import.');
      return;
    }
    if (file.size > MAX_CSV_SIZE) {
      setError('CSV files must be 5 MB or smaller.');
      return;
    }

    setImporting(true);
    try {
      await tasksApi.importCsv(file);
      setNotice('Tasks imported successfully.');
      setFilters((current) => ({ ...current, page: 1 }));
      setRefreshKey((key) => key + 1);
    } catch (err) {
      setError(err.message);
    } finally {
      setImporting(false);
    }
  };

  const exportTasks = async () => {
    setError('');
    setNotice('');
    setExporting(true);
    let downloadUrl;

    try {
      const file = await tasksApi.exportCsv();
      downloadUrl = URL.createObjectURL(file);
      const link = document.createElement('a');
      link.href = downloadUrl;
      link.download = 'tasks.csv';
      document.body.appendChild(link);
      link.click();
      link.remove();
      window.setTimeout(() => URL.revokeObjectURL(downloadUrl), 1000);
    } catch (err) {
      if (downloadUrl) URL.revokeObjectURL(downloadUrl);
      setError(err.message);
    } finally {
      setExporting(false);
    }
  };

  const renderTaskActions = (task) => (
    <div className="task-row-actions">
      <button
        className="task-row-action"
        type="button"
        aria-label={`View ${task.title}`}
        title="View task"
        onClick={(event) => {
          event.stopPropagation();
          openTask(task.id, false);
        }}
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
        onClick={(event) => {
          event.preventDefault();
          event.stopPropagation();
          openTask(task.id, true);
        }}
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
        onClick={(event) => {
          event.preventDefault();
          event.stopPropagation();
          setError('');
          setDeleteTarget(task);
        }}
      >
        <svg viewBox="0 0 24 24" aria-hidden="true">
          <path d="M3 6h18M8 6V4h8v2m3 0-1 14H6L5 6m4 4v6m6-6v6" />
        </svg>
      </button>
    </div>
  );

  return (
    <>
      {/* Page Header */}
      <div className="page-head">
        <h1>Tasks</h1>

        <div className="tasks-page-actions">
          <div className="view-switch" role="group" aria-label="Task view">
            <button
              className={`view-switch-button${viewMode === 'table' ? ' active' : ''}`}
              type="button"
              aria-pressed={viewMode === 'table'}
              onClick={() => setViewMode('table')}
            >
              <svg viewBox="0 0 20 20" aria-hidden="true">
                <path d="M3 4h14v12H3zM3 8h14M8 4v12" />
              </svg>
              Table
            </button>
            <button
              className={`view-switch-button${viewMode === 'board' ? ' active' : ''}`}
              type="button"
              aria-pressed={viewMode === 'board'}
              onClick={() => setViewMode('board')}
            >
              <svg viewBox="0 0 20 20" aria-hidden="true">
                <path d="M3 4h4v12H3zM8 4h4v12H8zM13 4h4v12h-4z" />
              </svg>
              Board
            </button>
          </div>
          <input
            ref={fileInputRef}
            className="sr-only"
            type="file"
            accept=".csv,text/csv"
            aria-label="Choose a CSV file to import"
            onChange={importTasks}
          />
          <button
            className="btn-secondary"
            type="button"
            disabled={importing || exporting}
            onClick={() => fileInputRef.current?.click()}
          >
            {importing ? 'Importing…' : 'Import CSV'}
          </button>
          <button
            className="btn-secondary"
            type="button"
            disabled={importing || exporting}
            onClick={exportTasks}
          >
            {exporting ? 'Exporting…' : 'Export CSV'}
          </button>
          <button
            className="btn-link-primary"
            type="button"
            onClick={() => setCreateModalOpen(true)}
          >
            Create task
          </button>
        </div>
      </div>

      {/* Filters */}
      <div className="toolbar">
        <input
          aria-label="Search tasks"
          placeholder="Search tasks"
          value={filters.search}
          onChange={set('search')}
        />

        <select
          aria-label="Status"
          value={filters.status}
          onChange={set('status')}
        >
          <option value="">All statuses</option>

          {STATUSES.map((status) => (
            <option key={status.value} value={status.value}>
              {status.label}
            </option>
          ))}
        </select>

        <PriorityDropdown
          id="priority-filter"
          label="Priority filter"
          value={filters.priority}
          includeAll
          onChange={(priority) => setFilters((current) => ({ ...current, priority, page: 1 }))}
        />

        <select
          aria-label="Category"
          value={filters.categoryId}
          onChange={set('categoryId')}
        >
          <option value="">All categories</option>

          {categories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </select>
      </div>

      {/* Error */}
      {error && (
        <div className="alert" role="alert">
          {error}
        </div>
      )}
      {notice && <div className="notice" role="status">{notice}</div>}

      {/* Tasks Table */}
      {viewMode === 'table' && <div className="table-wrap">
        <table className="table">
          <thead>
            <tr>
              <th>Title</th>
              <th>Status</th>
              <th>Priority</th>
              <th>Category</th>
              <th>Assignee</th>
              <th>Due</th>
              <th>
                <span className="sr-only">Actions</span>
              </th>
            </tr>
          </thead>

          <tbody>
            {result?.items.map((task) => (
              <tr key={task.id}>
                <td>
                  <span className="task-row-title">
                    {task.title}
                  </span>
                </td>

                <td>
                  <select
                    className="table-status-select"
                    aria-label={`Change status for ${task.title}`}
                    value={task.status}
                    onClick={(event) => event.stopPropagation()}
                    onChange={(event) =>
                      changeTaskStatus(task.id, event)
                    }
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
                </td>

                <td>
                  <PriorityTag value={task.priority} />
                </td>

                <td>{task.categoryName || '–'}</td>

                <td>
                  <div className="task-assignee">
                    {task.assignedToName
                      ? <>
                          <UserAvatar name={task.assignedToName} />
                          <span>{task.assignedToName}</span>
                        </>
                      : <span className="muted">Unassigned</span>}
                  </div>
                </td>

                <td className={isOverdue(task) ? 'overdue' : ''}>
                  {fmtDate(task.dueDate)}
                </td>

                {/* Actions */}
                <td>
                  {renderTaskActions(task)}
                </td>
              </tr>
            ))}

            {result && result.items.length === 0 && (
              <tr>
                <td colSpan="7" className="empty">
                  No tasks match these filters.
                </td>
              </tr>
            )}

            {!result && !error && (
              <tr>
                <td colSpan="7" className="empty">
                  Loading…
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>}

      {viewMode === 'board' && (
        <div className="kanban-board" aria-label="Tasks by status">
          {STATUSES.map((status) => {
            const tasks = result?.items.filter((task) => task.status === status.value) ?? [];
            return (
              <section
                className={`kanban-column${dragOverStatus === status.value ? ' is-drop-target' : ''}`}
                key={status.value}
                aria-label={`${status.label} tasks`}
                onDragOver={(event) => handleColumnDragOver(event, status.value)}
                onDrop={(event) => handleTaskDrop(event, status.value)}
              >
                <header className="kanban-column-header">
                  <h2>{status.label}</h2>
                  <span className="kanban-count">{result ? tasks.length : '–'}</span>
                </header>
                <div className="kanban-column-cards">
                  {tasks.map((task) => (
                    <article
                      className={`kanban-card${String(draggedTaskId) === String(task.id) ? ' is-dragging' : ''}`}
                      key={task.id}
                      draggable
                      onDragStart={(event) => handleTaskDragStart(event, task)}
                      onDragEnd={() => {
                        setDraggedTaskId(null);
                        setDragOverStatus('');
                      }}
                    >
                      <h3>{task.title}</h3>
                      <div className="kanban-card-meta">
                        <PriorityTag value={task.priority} />
                        <span>{task.categoryName || 'Uncategorized'}</span>
                      </div>
                      <div className="kanban-assignee">
                        {task.assignedToName && <UserAvatar name={task.assignedToName} />}
                        <span>{task.assignedToName || 'Unassigned'}</span>
                      </div>
                      <p className={isOverdue(task) ? 'overdue' : 'kanban-due'}>
                        Due {fmtDate(task.dueDate)}
                      </p>
                      <div className="kanban-card-actions">
                        {renderTaskActions(task)}
                      </div>
                    </article>
                  ))}
                  {result && tasks.length === 0 && (
                    <p className="kanban-empty">No tasks</p>
                  )}
                  {!result && !error && (
                    <p className="kanban-empty">Loading…</p>
                  )}
                </div>
              </section>
            );
          })}
        </div>
      )}

      {/* Pagination */}
      {result && result.total > result.pageSize && (
        <div className="pager">
          <button
            className="btn-secondary"
            disabled={filters.page <= 1}
            onClick={() =>
              setFilters((current) => ({
                ...current,
                page: current.page - 1,
              }))
            }
          >
            Previous
          </button>

          <span className="muted">
            Page {filters.page} of {pages}
          </span>

          <button
            className="btn-secondary"
            disabled={filters.page >= pages}
            onClick={() =>
              setFilters((current) => ({
                ...current,
                page: current.page + 1,
              }))
            }
          >
            Next
          </button>
        </div>
      )}

      {/* Task Detail / Edit Modal */}
      {selectedTask && (
        <TaskDetail
          key={`${selectedTask.id}-${selectedTask.editing}`}
          id={selectedTask.id}
          modal
          startEditing={selectedTask.editing}
          onClose={closeTask}
          onDeleted={() => {
            closeTask();
            setRefreshKey((key) => key + 1);
          }}
          onUpdated={handleTaskUpdated}
        />
      )}

      {/* Delete Confirmation */}
      {deleteTarget && (
        <ConfirmModal
          title="Delete task"
          message={`Delete "${deleteTarget.title}"? This cannot be undone.`}
          confirmLabel="Delete"
          busy={deleteBusy}
          error={error}
          onCancel={() => {
            setDeleteTarget(null);
            setError('');
          }}
          onConfirm={() => removeTask(deleteTarget.id)}
        />
      )}

      {/* Create Task Modal */}
      {createModalOpen && (
        <TaskModal
          onClose={() => setCreateModalOpen(false)}
          title="Create task"
        >
          <TaskForm
            modalContent
            onCancel={() => setCreateModalOpen(false)}
            onSaved={() => {
              setCreateModalOpen(false);
              setRefreshKey((key) => key + 1);
            }}
          />
        </TaskModal>
      )}
    </>
  );
}
