export const STATUSES = [
  { value: 'Pending', label: 'Pending' },
  { value: 'InProgress', label: 'In progress' },
  { value: 'Completed', label: 'Completed' },
];
export const PRIORITIES = [
  { value: 'Low', label: 'Low' },
  { value: 'Medium', label: 'Medium' },
  { value: 'High', label: 'High' },
  { value: 'Critical', label: 'Critical' },
];
const label = (list, v) => list.find((x) => x.value === v)?.label ?? v;
export const statusLabel = (v) => label(STATUSES, v);
export const priorityLabel = (v) => label(PRIORITIES, v);
export const fmtDate = (d) => (d ? new Date(d).toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' }) : '–');
export const isOverdue = (t) => t.dueDate && t.status !== 'Completed' && new Date(t.dueDate) < new Date(new Date().toDateString());
