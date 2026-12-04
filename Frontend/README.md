# Task Manager Web (React + Vite)

    npm install
    npm run dev        # http://localhost:5173

API URL is set in `.env` (VITE_API_URL, default https://localhost:7123/api).
The API's CORS policy must allow http://localhost:5173.
Authenticated clients connect to `/hubs/tasks` for `TaskChanged` SignalR events;
`status-updated` events refresh task lists and update open task details.

Auth endpoints used (src/api/client.js):
  POST /auth/register, POST /auth/login, POST /auth/logout
