# Architecture, data model, and API plan

## Requirements and execution flow

The backend is one deployable monolith, organized into API, Application, Business, CoreModels, DataAccess, and Tests projects. Requests follow **Controller → Service → Repository → Database**. Controllers handle transport and authorization; services own use-case rules; repositories encapsulate persistence; `IUnitOfWork` groups repository access and commits/transactions. Business and API code do not use `DbContext` directly. CRUD uses EF Core; reporting uses parameterized Dapper queries in DataAccess.

Cross-cutting concerns planned at API/composition boundaries: JWT authentication and role authorization, refresh-token rotation, global exception/validation handling, Serilog request logging, Swagger, SignalR, RabbitMQ publisher/consumer. Keep credentials in environment variables or user secrets.

## Solution layout

```text
TaskFlow/
├── TaskFlow.sln
├── TaskFlow.API/              # HTTP controllers, middleware, SignalR, composition root
├── TaskFlow.Application/      # service/repository/UoW contracts
├── TaskFlow.Business/         # use-case services and business rules
├── TaskFlow.CoreModels/       # entities, enums, DTOs, constants
├── TaskFlow.DataAccess/       # EF Core, mappings, repositories, UoW, Dapper
├── TaskFlow.Tests/            # NUnit + Moq unit tests
├── frontend/                  # Angular standalone application
└── docs/
```

## Entity relationship diagram

```mermaid
erDiagram
  Users ||--o{ UserRoles : assigned
  Roles ||--o{ UserRoles : grants
  Roles ||--o{ RolePermissions : contains
  Permissions ||--o{ RolePermissions : assigned
  Users ||--o{ RefreshTokens : owns
  Users ||--o{ Projects : manages
  Projects ||--o{ ProjectMembers : includes
  Users ||--o{ ProjectMembers : joins
  Projects ||--o{ Tasks : contains
  Tasks ||--o{ TaskComments : has
  Users ||--o{ TaskComments : writes
  Tasks ||--o{ TaskAttachments : has
  Tasks ||--o{ TaskHistory : records
  Users ||--o{ Tasks : assigned
  Users ||--o{ Notifications : receives
  Users ||--o{ AuditLogs : acts
```

Users and Roles are many-to-many through UserRoles; there is deliberately no RoleId column on Users. A project has one manager and many project members. Tasks belong to a project; assignee is optional and task history/comments/attachments refer to the task and actor. Refresh tokens store only a hash and rotation/revocation lineage. Notifications and AuditLogs remain user-linked records; actor/user deletion should be restricted or soft-deactivated to preserve audit history.

## Table and constraint plan

| Table | Key relationships and notable constraints |
|---|---|
| Users | Unique normalized email; password hash; lockout counters/timestamps; soft deactivation |
| Roles | Unique name; seeded Admin, Project Manager, Team Member |
| UserRoles | Composite PK (UserId, RoleId); unique assignment |
| Permissions | Unique code |
| RolePermissions | Composite PK (RoleId, PermissionId) |
| RefreshTokens | User FK; unique token hash; expires/revoked/replaced fields; index by user and expiry |
| Projects | Manager FK to Users; deadline, state, progress; manager/deadline indexes |
| ProjectMembers | Composite PK; project/user membership and membership role |
| Tasks | Project FK; nullable assignee FK; priority/status; estimates/actual hours; due date; row version |
| TaskComments | Task and author FKs; body and timestamp |
| TaskAttachments | Task and uploader FKs; metadata + storage key (binary content stays outside SQL) |
| TaskHistory | Task and actor FKs; old/new status and timestamp |
| Notifications | Recipient FK; type, payload, read time; recipient/read/time index |
| AuditLogs | Optional actor FK; action/entity metadata and timestamp; append-only policy |

All timestamps are UTC. Deletion rules are explicit in Fluent API: cascade only for owned join/detail records where appropriate; restrict user/project/task deletion when it would erase business or audit history. Add pagination-friendly indexes on task project/status/due date, assignee/status, and notification recipient/read/created date.

## API plan (versioned under `/api/v1`)

| Area | Planned routes | Access |
|---|---|---|
| Auth | `POST /auth/login`, `/auth/refresh`, `/auth/logout`, `/auth/forgot-password`, `/auth/reset-password` | Public except logout (authenticated) |
| Users | `GET/POST /users`, `GET/PUT /users/{id}`, `PATCH /users/{id}/deactivate`, `PUT /users/{id}/roles` | Admin; profile self-service constrained |
| Projects | `GET/POST /projects`, `GET/PUT/DELETE /projects/{id}`, `PUT /projects/{id}/members`, `GET /projects/{id}/progress` | Admin/manager; member reads scoped |
| Tasks | `GET/POST /tasks`, `GET/PUT/DELETE /tasks/{id}`, `PATCH /tasks/{id}/status`, `GET /tasks/{id}/history` | Project permissions; member can update allowed fields/status |
| Collaboration | `GET/POST /tasks/{id}/comments`, `POST /tasks/{id}/attachments`, `DELETE /attachments/{id}` | Project members |
| Notifications | `GET /notifications`, `PATCH /notifications/{id}/read`, `POST /notifications/read-all` | Authenticated recipient |
| Dashboards | `GET /reports/admin`, `/reports/projects/{id}`, `/reports/my-work`, `/reports/overdue` | Role/project scoped; Dapper-backed summaries |
| Realtime | SignalR `/hubs/notifications` | Authenticated connection; recipient groups server-controlled |

List routes accept `page`, `pageSize`, `sort`, and feature-specific filters; responses use a common paged DTO. Mutations validate DTOs and return stable problem details. Authorization is enforced on the server at both role and resource level.

## Delivery sequence

1. Solution/bootstrap and SQL Server model/configuration.
2. Authentication and authorization (hashing, lockout, JWT, rotation, reset flow).
3. User and role administration.
4. Projects and memberships.
5. Tasks, board transitions, history, comments, and attachments.
6. Notifications, RabbitMQ, and SignalR.
7. Dashboards/reports, frontend features, Docker hardening, and test coverage.
