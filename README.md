# Task Management Tool

**Cohort 10 --- .NET Fullstack (ASP.NET Core + React.js)**\
**Assignment:** Muhammad Omerullah Ansari\
**Repository:** `cohort-10-dotnet-16931-muhammad`

## Project Overview

The Task Management Tool is a web-based application that helps users
create, organize, assign, and track tasks. It provides secure user
authentication and role-based authorization, task management,
application logging, centralized exception handling, automated testing,
and code-quality analysis.

The application uses an ASP.NET Core backend and a React.js frontend.
Entity Framework Core manages database access to SQL Server, while
Serilog provides structured application logging. xUnit is used for
automated tests, and SonarQube analyzes backend and frontend code
quality.

## Technology Stack

  -----------------------------------------------------------------------
  Technology                          Purpose
  ----------------------------------- -----------------------------------
  ASP.NET Core                        Backend APIs and application
                                      services

  React.js                            Interactive and responsive frontend

  Entity Framework Core               Object-relational mapping and
                                      database access

  SQL Server                          Persistent application database

  Serilog                             Structured application logging

  xUnit                               Unit and automated testing

  SonarQube                           Static code analysis and
                                      code-quality reporting

  Git                                 Version control and collaborative
                                      development

  SignalR *(optional)*                Real-time task updates
  -----------------------------------------------------------------------

## Key Features

### 1. User Authentication and Authorization

-   User registration and login.
-   Secure authentication and authorization.
-   Role-based access for administrators and regular users.
-   Restrict access to features and records according to the
    authenticated user's role.

### 2. Task Management

-   Create, view, update, and delete tasks.
-   Assign tasks to users.
-   Set task priorities.
-   Organize tasks by category.
-   Add due dates and track task status.
-   Search and filter tasks.

### 3. Dashboard and Task Tracking

-   Display task counts by status: Completed, In Progress, and Pending.
-   Show user-specific task statistics for regular users.
-   Allow administrators or super users to view task statistics across
    all users.
-   Provide access to task lists and task details.

### 4. Application Logging with Serilog

-   Configure Serilog for application-wide structured logging.
-   Record important application events and errors.
-   Log relevant user activities.
-   Capture exceptions with useful diagnostic information.

### 5. Entity Framework Core and SQL Server

-   Use Entity Framework Core for database operations.
-   Store user accounts, roles, tasks, categories, assignments, and
    related information in SQL Server.
-   Use migrations to manage database schema changes.
-   Keep database access organized through the application's data-access
    layer.

### 6. Global Exception Handling

-   Implement centralized exception handling.
-   Return consistent and meaningful error responses to the frontend.
-   Avoid exposing sensitive technical details to users.
-   Record exception details through Serilog.

### 7. Unit Testing with xUnit

-   Write automated tests for critical application functionality.
-   Test controllers, services, and data-access logic where appropriate.
-   Verify expected behavior and error-handling scenarios.
-   Run tests as part of the backend validation workflow.

### 8. SonarQube Integration

-   Maintain separate SonarQube projects for the backend and frontend.
-   Analyze C# backend code and JavaScript/React frontend code.
-   Identify bugs, vulnerabilities, code smells, and maintainability
    issues.
-   Review analysis results and address reported issues.

### 9. React.js Frontend

-   Build an interactive, responsive user interface.
-   Provide authentication screens, dashboard, task list, task details,
    task creation/editing, and user profile.
-   Connect frontend components to backend APIs.
-   Display task information and status clearly.

### 10. Git Version Control

-   Track source-code changes with Git.
-   Use branches for feature development and fixes.
-   Commit changes with clear, descriptive messages.
-   Merge completed work through an agreed branching workflow.

## Application Screens and Operations

### 1. Sign Up / Log In

**Components** - Signup form. - Login form.

**Operations** - Register a new user. - Authenticate an existing user. -
Redirect the user to the main dashboard after successful login. -
Display appropriate validation and authentication errors.

### 2. Dashboard

**Components** - Completed task count. - In Progress task count. -
Pending task count.

**Operations** - Retrieve task statistics from the backend. - Show
statistics for the authenticated user. - For administrators or super
users, show task counts across all users, subject to authorization
rules.

### 3. Task List

**Components** - List of tasks. - Search and filter controls. - Task
detail links. - Button or link to create a new task.

**Operations** - Fetch the task list from the backend. - Display tasks
with relevant information, such as title, status, priority, assignee,
and due date. - Apply supported search and filter criteria. - Navigate
to the task detail screen. - Navigate to the new-task screen when the
create button is selected.

### 4. Task Detail

**Components** - Task detail view.

**Operations** - Fetch a task by its ID from the backend. - Display the
task's description, category, priority, status, due date, and assignment
details. - Allow authorized users to access permitted task actions.

### 5. New Task / Edit Task

**Components** - Task form with the required input controls.

**Operations** - Collect task information from the form. - Submit the
information to the backend to create a task. - Load existing task
information and submit updates when editing. - Validate required fields
and display API validation errors.

### 6. User Profile

**Components** - User information. - Logout button.

**Operations** - Retrieve and display the authenticated user's profile
information. - Allow the user to log out. - Clear the local
authentication state and return the user to the login screen.

## Optional Features

-   **Real-time updates:** Use SignalR to notify connected clients when
    task details or statuses change.
-   **Export and import:** Allow users to export task data to a file and
    import supported task files.
-   **Advanced search and filtering:** Filter tasks by status, priority,
    category, assignee, and due date.

## Project Structure

The repository separates the backend and frontend applications:

``` text
cohort-10-dotnet-16931-muhammad/
├── Backend/
│   └── Backend.slnx
├── Frontend/
│   ├── sonar-project.properties
│   └── src/
└── README.md
```

The exact internal folders may vary as the application develops. Keep
backend and frontend responsibilities separate and update this overview
when the repository structure changes.

## API Endpoint Reference

The backend exposes the following REST API endpoints. All routes are relative to the API base URL (for example, `https://localhost:<port>`). Replace the base URL with the environment-specific backend URL.

### Authentication — `/api/Auth`

| Method | Endpoint | Description |
|---|---|---|
| `POST` | `/api/Auth/register` | Register a new user account. |
| `POST` | `/api/Auth/login` | Authenticate a user and establish an authenticated session. |
| `POST` | `/api/Auth/logout` | Log out the authenticated user and end the session. |

### Categories — `/api/categories`

| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/api/categories` | Retrieve the available task categories. |

### Dashboard — `/api/dashboard`

| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/api/dashboard/summary` | Retrieve dashboard summary statistics, including task counts. |

### Tasks — `/api/Tasks`

| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/api/Tasks` | Retrieve the task list. |
| `POST` | `/api/Tasks` | Create a new task. |
| `GET` | `/api/Tasks/{id}` | Retrieve a task by its ID. |
| `PUT` | `/api/Tasks/{id}` | Update an existing task. |
| `DELETE` | `/api/Tasks/{id}` | Delete a task. |
| `GET` | `/api/Tasks/export` | Export task data. |
| `POST` | `/api/Tasks/import` | Import task data. |
| `PATCH` | `/api/Tasks/{id}/status` | Update the status of a task. |

### Users — `/api/users`

| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/api/users` | Retrieve the user list (subject to authorization). |
| `GET` | `/api/users/me` | Retrieve the profile of the currently authenticated user. |

### API Integration Notes

- Send request bodies using the format expected by each endpoint, typically JSON with `Content-Type: application/json`.
- Include the authentication credential required by the backend on protected endpoints (for example, a bearer token if JWT authentication is configured).
- Replace `{id}` with the target task's ID.
- Confirm request/response schemas, validation rules, pagination options, and authorization requirements against the API implementation or generated OpenAPI/Swagger documentation.

## SonarQube Analysis

The backend and frontend use separate SonarQube projects because .NET
and JavaScript require different scanners.

### SonarQube Project Keys

  Application   Project Key
  ------------- -----------------------------------
  Backend       `cohort-task-management-backend`
  Frontend      `cohort-task-management-frontend`

### Prerequisites

1.  Start a SonarQube server. The commands below assume it is available
    at `http://localhost:9000`.
2.  Create the two projects in SonarQube using the project keys above.
3.  Generate a project analysis token with permission to analyze the
    projects.
4.  Install the .NET SonarScanner tool.
5.  Install the SonarScanner CLI and make `sonar-scanner` available on
    your system `PATH`.

Install the .NET scanner once:

``` powershell
dotnet tool install --global dotnet-sonarscanner
```

Set the SonarQube server URL and token in the current PowerShell
session. Replace the placeholder with your actual token. Do not commit
the token to Git:

``` powershell
$env:SONAR_HOST_URL = "http://localhost:9000"
$env:SONAR_TOKEN = "<your-project-analysis-token>"
```

### Backend Analysis

Run these commands from the repository root:

``` powershell
dotnet sonarscanner begin /k:"cohort-task-management-backend"
dotnet test .\Backend\Backend.slnx
dotnet sonarscanner end
```

The `begin` command starts the analysis context, `dotnet test` builds
and tests the solution while collecting analysis data, and `end` submits
the analysis to the SonarQube server.

### Frontend Analysis

Run the frontend scan from the `Frontend` directory:

``` powershell
cd Frontend
sonar-scanner
```

The frontend scanner reads `Frontend/sonar-project.properties`.
Configure that file to analyze the application source under `src` and to
use the frontend project key.

Example configuration:

``` properties
sonar.projectKey=cohort-task-management-frontend
sonar.projectName=Cohort Task Management Frontend
sonar.sources=src
sonar.host.url=http://localhost:9000
```

If your SonarQube setup requires authentication through a scanner
property, use the supported environment-variable configuration for your
installed scanner version. Do not place analysis tokens in a committed
properties file.

### Reviewing Results

After each scan:

1.  Open the SonarQube dashboard.
2.  Select the backend or frontend project.
3.  Review bugs, vulnerabilities, code smells, coverage (when
    configured), and quality-gate status.
4.  Fix relevant findings and run the analysis again.
