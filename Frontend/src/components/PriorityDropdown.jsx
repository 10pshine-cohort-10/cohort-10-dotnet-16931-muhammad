import { useRef } from 'react';
import { PRIORITIES, priorityLabel } from '../constants.js';
import { PriorityTag } from './Lozenge.jsx';

export default function PriorityDropdown({
  id,
  label = 'Priority',
  value,
  onChange,
  includeAll = false,
  allLabel = 'All priorities',
}) {
  const dropdownRef = useRef(null);
  const options = includeAll ? [{ value: '', label: allLabel }, ...PRIORITIES] : PRIORITIES;

  const closeDropdown = () => {
    if (dropdownRef.current) dropdownRef.current.open = false;
  };

  return (
    <details
      className="priority-dropdown"
      ref={dropdownRef}
      onBlur={(event) => {
        if (!event.currentTarget.contains(event.relatedTarget)) closeDropdown();
      }}
      onKeyDown={(event) => {
        if (event.key === 'Escape' && dropdownRef.current?.open) {
          event.preventDefault();
          event.stopPropagation();
          closeDropdown();
          dropdownRef.current.querySelector('summary')?.focus();
        }
      }}
    >
      <summary id={id} aria-label={`${label}: ${value ? priorityLabel(value) : allLabel}`}>
        {value
          ? <PriorityTag value={value} />
          : <span className="priority-dropdown-placeholder">{allLabel}</span>}
        <svg viewBox="0 0 16 16" aria-hidden="true">
          <path d="m3 6 5 5 5-5" />
        </svg>
      </summary>
      <div className="priority-dropdown-menu" id={`${id}-options`} role="group" aria-label={`${label} options`}>
        {options.map((option) => (
          <button
            className={`priority-dropdown-option${option.value === value ? ' selected' : ''}`}
            key={option.value || 'all'}
            type="button"
            aria-pressed={option.value === value}
            onClick={() => {
              onChange(option.value);
              closeDropdown();
            }}
          >
            {option.value
              ? <PriorityTag value={option.value} />
              : <span className="priority-dropdown-placeholder">{option.label}</span>}
          </button>
        ))}
      </div>
    </details>
  );
}
