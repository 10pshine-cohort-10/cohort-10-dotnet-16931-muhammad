import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { dashboardApi, tasksApi } from '../api/client.js';
import { useAuth } from '../auth/AuthContext.jsx';
import { fmtDate, isOverdue } from '../constants.js';
import { PriorityTag, StatusLozenge } from '../components/Lozenge.jsx';
import TaskModal from '../components/TaskModal.jsx';
import UserAvatar from '../components/UserAvatar.jsx';
import TaskForm from './TaskForm.jsx';
import { useTaskChanges } from '../realtime/TaskRealtimeProvider.jsx';

const cards = [
  { key: 'pending', label: 'Pending', status: 'Pending' },
  { key: 'inProgress', label: 'In progress', status: 'InProgress' },
  { key: 'completed', label: 'Completed', status: 'Completed' },
];

export default function Dashboard() {
  const { user, isAdmin } = useAuth();
  const taskChangedEvent = useTaskChanges();
  const navigate = useNavigate();
  const [data, setData] = useState(null);
  const [error, setError] = useState('');
  const [tasks, setTasks] = useState(null);
  const [tasksError, setTasksError] = useState('');
  const [createModalOpen, setCreateModalOpen] = useState(false);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    let cancelled = false;

    dashboardApi.summary()
      .then((result) => {
        if (!cancelled) {
          setData(result);
          setError('');
        }
      })
      .catch((e) => {
        if (!cancelled) setError(e.message);
      });

    return () => {
      cancelled = true;
    };
  }, [refreshKey]);

  useEffect(() => {
    let cancelled = false;

    tasksApi.list({ page: 1, pageSize: 5 })
      .then((result) => {
        if (!cancelled) {
          setTasks(result.items);
          setTasksError('');
        }
      })
      .catch((e) => {
        if (!cancelled) setTasksError(e.message);
      });

    return () => {
      cancelled = true;
    };
  }, [refreshKey]);

  useEffect(() => {
    const refreshDashboard = () => setRefreshKey((key) => key + 1);
    window.addEventListener(taskChangedEvent, refreshDashboard);
    return () => window.removeEventListener(taskChangedEvent, refreshDashboard);
  }, [taskChangedEvent]);

  return (
    <>
      <div className="dashboard-page">
        <div className="page-head dashboard-header">
          <div>
            <h1>Welcome back, {user.fullName.split(' ')[0]}</h1>
            <p className="muted">{isAdmin ? 'Counts for all tasks.' : 'Counts for tasks you created or are assigned to.'}</p>
          </div>
          <button className="btn-link-primary" type="button" onClick={() => setCreateModalOpen(true)}>Create task</button>
        </div>
        {error && <div className="alert" role="alert">{error}</div>}
        <div className="stat-grid">
          {cards.map((c) => (
            <Link className="stat" key={c.key} to={`/tasks?status=${c.status}`}>
              <span className="stat-label">{c.label}</span>
              <span className="stat-value">{data ? data[c.key] : '–'}</span>
            </Link>
          ))}
        </div>
        {data && <p className="muted">{data.total} task{data.total === 1 ? '' : 's'} in total.</p>}
        <section className="dashboard-task-section" aria-labelledby="dashboard-tasks-heading">
          <div className="dashboard-task-heading">
            <h2 id="dashboard-tasks-heading">Tasks</h2>
            <Link to="/tasks">View all tasks</Link>
          </div>
          {tasksError && <div className="alert" role="alert">{tasksError}</div>}
          <div className="table-wrap">
            <table className="table dashboard-task-table">
              <thead>
                <tr>
                  <th>Title</th>
                  <th>Status</th>
                  <th>Priority</th>
                  <th>Assignee</th>
                  <th>Due</th>
                </tr>
              </thead>
              <tbody>
                {tasks?.map((task) => (
                  <tr key={task.id}>
                    <td><Link className="task-row-title" to={`/tasks/${task.id}`}>{task.title}</Link></td>
                    <td><StatusLozenge value={task.status} /></td>
                    <td><PriorityTag value={task.priority} /></td>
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
                    <td className={isOverdue(task) ? 'overdue' : ''}>{fmtDate(task.dueDate)}</td>
                  </tr>
                ))}
                {tasks && tasks.length === 0 && (
                  <tr><td className="empty" colSpan="5">No tasks yet.</td></tr>
                )}
                {!tasks && !tasksError && (
                  <tr><td className="empty" colSpan="5">Loading tasks…</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </section>
      </div>
      {createModalOpen && (
        <TaskModal onClose={() => setCreateModalOpen(false)} title="Create task">
          <TaskForm
            modalContent
            onCancel={() => setCreateModalOpen(false)}
            onSaved={() => {
              setCreateModalOpen(false);
              navigate('/tasks');
            }}
          />
        </TaskModal>
      )}
    </>
  );
}
