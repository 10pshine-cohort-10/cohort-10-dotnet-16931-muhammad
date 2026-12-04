export default function UserAvatar({ name = '', className = '' }) {
  const initials = name
    .split(' ')
    .filter(Boolean)
    .map((part) => part[0])
    .slice(0, 2)
    .join('')
    .toUpperCase();

  return <span className={`avatar${className ? ` ${className}` : ''}`} aria-hidden="true">{initials}</span>;
}
