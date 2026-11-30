import { useRef } from 'react';
import UserAvatar from './UserAvatar.jsx';

const userName = (user) => user.fullName || user.name || user.email || 'User';

export default function AssigneeDropdown({ id, value, users, onChange }) {
  const dropdownRef = useRef(null);
  const selectedUser = users.find((user) => String(user.id) === String(value));

  const closeDropdown = () => {
    if (dropdownRef.current) dropdownRef.current.open = false;
  };

  return (
    <details
      className="assignee-dropdown"
      ref={dropdownRef}
      onBlur={(event) => {
        if (!event.currentTarget.contains(event.relatedTarget)) closeDropdown();
      }}
      onKeyDown={(event) => {
        if (event.key === 'Escape' && dropdownRef.current?.open) {
          event.preventDefault();
          closeDropdown();
          dropdownRef.current.querySelector('summary')?.focus();
        }
      }}
    >
      <summary id={id} aria-label={`Assignee: ${selectedUser ? userName(selectedUser) : 'Unassigned'}`}>
        {selectedUser
          ? <span className="assignee-dropdown-selected"><UserAvatar name={userName(selectedUser)} /><span>{userName(selectedUser)}</span></span>
          : <span className="assignee-dropdown-placeholder">Unassigned</span>}
        <svg viewBox="0 0 16 16" aria-hidden="true">
          <path d="m3 6 5 5 5-5" />
        </svg>
      </summary>
      <div className="assignee-dropdown-menu" role="group" aria-label="Assignee options">
        <button
          className={`assignee-dropdown-option${!value ? ' selected' : ''}`}
          type="button"
          aria-pressed={!value}
          onClick={() => {
            onChange('');
            closeDropdown();
          }}
        >
          <span className="assignee-dropdown-placeholder">Unassigned</span>
        </button>
        {users.map((user) => {
          const name = userName(user);
          const isSelected = String(user.id) === String(value);
          return (
            <button
              className={`assignee-dropdown-option${isSelected ? ' selected' : ''}`}
              key={user.id}
              type="button"
              aria-pressed={isSelected}
              onClick={() => {
                onChange(String(user.id));
                closeDropdown();
              }}
            >
              <UserAvatar name={name} />
              <span>{name}</span>
            </button>
          );
        })}
      </div>
    </details>
  );
}
