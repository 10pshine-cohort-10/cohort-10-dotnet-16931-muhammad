import { priorityLabel, statusLabel } from '../constants.js';

export const StatusLozenge = ({ value }) => (
  <span className={`lozenge status-${value}`}>{statusLabel(value)}</span>
);

function PriorityIcon({ value }) {
  if (value === 'Low') {
    return (
      <svg viewBox="0 0 16 16" aria-hidden="true">
        <path fillRule="evenodd" d="M1.646 6.646a.5.5 0 0 1 .708 0L8 12.293l5.646-5.647a.5.5 0 0 1 .708.708l-6 6a.5.5 0 0 1-.708 0l-6-6a.5.5 0 0 1 0-.708" />
        <path fillRule="evenodd" d="M1.646 2.646a.5.5 0 0 1 .708 0L8 8.293l5.646-5.647a.5.5 0 0 1 .708.708l-6 6a.5.5 0 0 1-.708 0l-6-6a.5.5 0 0 1 0-.708" />
      </svg>
    );
  }
  if (value === 'Medium') {
    return (
      <svg viewBox="0 0 16 16" aria-hidden="true">
        <path fillRule="evenodd" d="M2.5 12a.5.5 0 0 1 .5-.5h10a.5.5 0 0 1 0 1H3a.5.5 0 0 1-.5-.5m0-4a.5.5 0 0 1 .5-.5h10a.5.5 0 0 1 0 1H3a.5.5 0 0 1-.5-.5m0-4a.5.5 0 0 1 .5-.5h10a.5.5 0 0 1 0 1H3a.5.5 0 0 1-.5-.5" />
      </svg>
    );
  }
  if (value === 'High') {
    return (
      <svg viewBox="0 0 16 16" aria-hidden="true">
        <path fillRule="evenodd" d="M7.646 2.646a.5.5 0 0 1 .708 0l6 6a.5.5 0 0 1-.708.708L8 3.707 2.354 9.354a.5.5 0 1 1-.708-.708z" />
        <path fillRule="evenodd" d="M7.646 6.646a.5.5 0 0 1 .708 0l6 6a.5.5 0 0 1-.708.708L8 7.707l-5.646 5.647a.5.5 0 0 1-.708-.708z" />
      </svg>
    );
  }
  return (
    <svg viewBox="0 0 16 16" aria-hidden="true">
      <path d="M7.938 2.016a.13.13 0 0 1 .124 0l6.857 11.856c.05.087-.012.195-.112.195H1.193c-.1 0-.162-.108-.112-.195L7.938 2.016zM8 5a.75.75 0 0 0-.75.75v3.5a.75.75 0 0 0 1.5 0v-3.5A.75.75 0 0 0 8 5m0 7a1 1 0 1 0 0-2 1 1 0 0 0 0 2" />
    </svg>
  );
}

export const PriorityTag = ({ value }) => (
  <span className={`priority priority-${value}`}>
    <PriorityIcon value={value} />
    {priorityLabel(value)}
  </span>
);
