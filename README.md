# Meridian

Meridian is a small task manager for tracking client work: projects, tasks, due dates, and priorities. It is a full-stack sample with an ASP.NET Core 8 API and an Angular app, built so a reviewer can run it, click through it, and read the code.

![Tasks](docs/screenshots/tasks.png)

## Features

- Register and sign in with email and password. Passwords are hashed, and the API returns a JWT.
- Each account only sees its own projects and tasks.
- Create, update, and delete projects. Deleting a project removes its tasks.
- Create, update, and delete tasks with a status, priority, and optional due date.
- Filter tasks by project, status, priority, overdue, and free text. Results are paged and sorted.
- Validation errors and domain failures return [problem details](https://datatracker.ietf.org/doc/html/rfc9457).
- A seeded demo workspace so the app is not empty on first launch.
- Swagger UI for the HTTP API.

## Tech stack

| Area | Choice |
| --- | --- |
| API | ASP.NET Core 8, controller-based |
| Data | EF Core 8, SQLite |
| Auth | JWT bearer tokens, ASP.NET Core password hashing |
| Validation | FluentValidation |
| API docs | Swashbuckle / OpenAPI |
| Tests | xUnit, SQLite in-memory |
| UI | Angular 22, standalone components, Angular Material |
| Runtime | Docker Compose, GitHub Actions |

## Architecture

The API is split so HTTP, business rules, and persistence do not sit in the same project.

```text
Angular  -->  TaskManager.Api            controllers, JWT auth, validation filter, errors, Swagger
                 |
                 v
          TaskManager.Application       services, DTOs, validators, repository interfaces
                 |
                 v
          TaskManager.Domain            User, Project, TaskItem
                 ^
                 |
          TaskManager.Infrastructure    EF Core, SQLite, repositories, password hasher, JWT, demo seed
```

A request is authenticated, validated, then handled by an application service. Services enforce ownership: a missing record and a record owned by someone else both surface as not found. Repositories in Infrastructure run the EF Core queries, including filtering and pagination.

```mermaid
flowchart LR
  UI[Angular] --> API[Api]
  API --> APP[Application]
  APP --> DOM[Domain]
  INF[Infrastructure] --> APP
  INF --> DB[(SQLite)]
  API --> INF
```

## Screenshots

| Sign in | Task list |
| --- | --- |
| ![Sign in](docs/screenshots/login.png) | ![Task list](docs/screenshots/tasks.png) |

| Task form | Projects |
| --- | --- |
| ![Task form](docs/screenshots/task-form.png) | ![Projects](docs/screenshots/projects.png) |

The task list also works on a narrow screen.

![Tasks on a phone-sized screen](docs/screenshots/tasks-mobile.png)

## Run with Docker

Docker Compose builds the API and a nginx image that serves the Angular app and proxies `/api` to the API.

```bash
docker compose up --build
```

- App: [http://localhost:4200](http://localhost:4200)
- Swagger: [http://localhost:8080/swagger](http://localhost:8080/swagger)
- Health: [http://localhost:8080/health](http://localhost:8080/health)

SQLite is stored in the `meridian-data` volume. The compose file sets a demo JWT signing key. Replace `Jwt__Key` before using this anywhere real. The key must be at least 32 characters.

## Run locally

You need the .NET 8 SDK and Node.js 22 (Node 20 or newer is enough for the Angular build).

Start the API:

```bash
cd backend
dotnet run --project src/TaskManager.Api
```

The API listens on [http://localhost:5080](http://localhost:5080). Swagger is at [http://localhost:5080/swagger](http://localhost:5080/swagger). The SQLite file `meridian.db` is created in the API project directory.

Start the UI in another terminal:

```bash
cd frontend
npm install
npm start
```

Open [http://localhost:4200](http://localhost:4200). The dev server proxies `/api` to the API, so the browser talks to a single origin.

### Demo account

The first launch seeds a workspace you can open from the sign-in page.

| | |
| --- | --- |
| Email | `demo@meridian.app` |
| Password | `Demo12345` |

Registering creates an empty account next to that demo data. Accounts do not see each other's projects.

### Tests

```bash
dotnet test backend/TaskManager.sln
```

The suite covers registration and login, project search and pagination, task filtering, overdue detection, ownership checks, cascade delete, and the request validators.

## API overview

Authenticated routes expect `Authorization: Bearer {token}`. Register and login are anonymous. Enums are strings: `Todo`, `InProgress`, `Done`, and `Low`, `Medium`, `High`, `Urgent`.

| Method | Path | Purpose |
| --- | --- | --- |
| `POST` | `/api/auth/register` | Create an account and return a JWT |
| `POST` | `/api/auth/login` | Sign in and return a JWT |
| `GET` | `/api/auth/me` | Current user |
| `GET` | `/api/projects` | Paged projects. Query: `search`, `page`, `pageSize` |
| `GET` | `/api/projects/{id}` | One project, including task counts |
| `POST` | `/api/projects` | Create a project |
| `PUT` | `/api/projects/{id}` | Update a project |
| `DELETE` | `/api/projects/{id}` | Delete a project and its tasks |
| `GET` | `/api/tasks` | Paged tasks. Query: `projectId`, `status`, `priority`, `search`, `overdue`, `page`, `pageSize`, `sortBy`, `sortDir` |
| `GET` | `/api/tasks/summary` | Counts for to do, in progress, done, and overdue |
| `GET` | `/api/tasks/{id}` | One task |
| `POST` | `/api/tasks` | Create a task |
| `PUT` | `/api/tasks/{id}` | Update a task |
| `DELETE` | `/api/tasks/{id}` | Delete a task |

List responses look like this:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 8,
  "totalCount": 0,
  "totalPages": 0
}
```

`pageSize` is capped at 50. A task is overdue when its due date is before today and its status is not `Done`. Sort fields are `dueDate` (the default), `priority`, `title`, and `createdAt`.

Validation failures return HTTP 400 with an `errors` object. Duplicate emails return 409. A bad login returns 401 with the same message for an unknown email and a wrong password.

## Project layout

```text
backend/
  src/TaskManager.Api
  src/TaskManager.Application
  src/TaskManager.Domain
  src/TaskManager.Infrastructure
  tests/TaskManager.Tests
frontend/
  src/app/core          auth, HTTP, API clients
  src/app/pages         login, register, tasks, projects
docs/screenshots/
docker-compose.yml
.github/workflows/ci.yml
```

Continuous integration builds and tests the API, then builds the Angular app.

## License

MIT. See [LICENSE](LICENSE).
