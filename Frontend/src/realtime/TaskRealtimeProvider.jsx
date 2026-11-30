import { createContext, useContext, useEffect } from 'react';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { session, TASK_HUB_URL } from '../api/client.js';
import { useAuth } from '../auth/AuthContext.jsx';

const TASK_CHANGED_EVENT = 'task:changed';
const TaskRealtimeContext = createContext(undefined);

export const useTaskChanges = () => useContext(TaskRealtimeContext);

function normalizeTaskChange(change) {
  const action = change?.action ?? change?.Action;
  const taskId = change?.taskId ?? change?.TaskId ?? change?.taskID ?? change?.TaskID ?? change?.id ?? change?.Id;
  const status = change?.status ?? change?.Status;
  const normalizedAction = String(action).toLowerCase();

  if (!['created', 'updated', 'deleted', 'status-updated'].includes(normalizedAction) || taskId == null) {
    return null;
  }
  if (normalizedAction === 'status-updated' && typeof status !== 'string') {
    return null;
  }

  return {
    action: normalizedAction,
    taskId,
    status,
    title: change.title ?? change.Title ?? '',
    updatedAt: change.updatedAt ?? change.UpdatedAt ?? change.updatedTimestamp ?? change.UpdatedTimestamp ?? change.updated ?? change.Updated ?? '',
  };
}

export function TaskRealtimeProvider({ children }) {
  const { user } = useAuth();

  useEffect(() => {
    if (!user) return undefined;

    let active = true;
    let retryTimer;
    const scheduleRetry = () => {
      if (!active || retryTimer) return;
      retryTimer = window.setTimeout(() => {
        retryTimer = undefined;
        void start();
      }, 5000);
    };
    const connection = new HubConnectionBuilder()
      .withUrl(TASK_HUB_URL, {
        accessTokenFactory: () => session.token() || '',
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    const handleTaskChanged = (change) => {
      const update = normalizeTaskChange(change);
      if (!update) return;

      window.dispatchEvent(new CustomEvent(TASK_CHANGED_EVENT, { detail: update }));
    };

    connection.on('TaskChanged', handleTaskChanged);
    connection.onreconnecting((error) => {
      if (error) console.warn('Task updates disconnected; attempting to reconnect.', error);
    });
    connection.onclose((error) => {
      if (!error) return;
      console.error('Task updates connection closed; retrying.', error);
      scheduleRetry();
    });

    const start = async () => {
      try {
        await connection.start();
      } catch (error) {
        if (!active) return;
        console.error('Unable to connect to task updates; retrying.', error);
        scheduleRetry();
      }
    };

    void start();

    return () => {
      active = false;
      window.clearTimeout(retryTimer);
      connection.off('TaskChanged', handleTaskChanged);
      void connection.stop().catch((error) => {
        console.warn('Unable to stop task updates connection cleanly.', error);
      });
    };
  }, [user]);

  return (
    <TaskRealtimeContext.Provider value={TASK_CHANGED_EVENT}>
      {children}
    </TaskRealtimeContext.Provider>
  );
}
