# cohort-10-dotnet-16931-muhammad
Cohort 10 — .NET Fullstack (.NET+ReactJS) assignment for Muhammad Omerullah Ansari

## SonarQube analysis

The backend and frontend use separate SonarQube projects because .NET and JavaScript
require different scanners. Start a SonarQube server and create projects with these
keys:

- Backend: `cohort-task-management-backend`
- Frontend: `cohort-task-management-frontend`

Install the .NET scanner once:

```powershell
dotnet tool install --global dotnet-sonarscanner
```

Install the SonarScanner CLI and make `sonar-scanner` available on your `PATH` for
the frontend scan. Set the server URL and a project analysis token in your shell;
do not commit the token:

```powershell
$env:SONAR_HOST_URL = "http://localhost:9000"
$env:SONAR_TOKEN = "<your-project-analysis-token>"
```

Run the backend analysis from the repository root:

```powershell
dotnet sonarscanner begin /k:"cohort-task-management-backend"
dotnet test .\Backend\Backend.slnx
dotnet sonarscanner end
```

Run the frontend analysis from `Frontend`:

```powershell
sonar-scanner
```

The frontend scanner reads [Frontend/sonar-project.properties](Frontend/sonar-project.properties),
which limits analysis to application source under `src`.
