# 📌 KOKU

*A Centralized Academic Bulletin and Class Coordination Platform.*

KOKU is an ASP.NET Core MVC (.NET 11) web application built to bring clarity to classroom communication and day-to-day section coordination. Developed for **COMP 019 — Application Development and Emerging Technologies** and configured for **BSCS 2-5**, it gathers official bulletins, term-organized course enrollments, class schedules, academic deadlines, and personal task tracking into one quiet, structured workspace.

Important academic notices tend to disappear in fast-moving group chats, and irregular students often have to sift through updates that do not apply to their enrolled subjects. KOKU replaces that noise with subject-scoped visibility, explicit approval workflows, and role-aware governance.

---

## Core Capabilities

- **Dashboard & Live Notifications** — Role-aware overview surfacing active announcements, upcoming and overdue deadlines, today's schedule, live KPI counters, and a topbar notification bell with per-user read-state tracking (`/api/notifications`).
- **Section Announcements** — Pinned and urgency-tagged bulletins (`Normal`, `Urgent`), subject filtering (`General` plus active courses), optional auto-expiry that soft-hides expired items from students while keeping them reviewable for officers, and author-scoped RBAC.
- **Course Catalog, Term Folders & Join Links** — Admin-managed `CourseFolders` grouped by section, academic year, and semester; soft-archiving for folders and subjects without breaking historical records; optional course instructors (hidden from unauthenticated visitors); and shareable folder enrollment links (`/join/{slug}/{token}` and `/Courses/Join/{token}`) with toggleable, cryptographically generated tokens.
- **Calendar & Personal To-Do Checklist** — Pure HTML/CSS/vanilla JS Month, Week, and Agenda planner backed by SQL Server (`Calendars` and `ToDos`) via `/api/calendar` and `/api/todos`. Supports class schedules with per-date overrides, class deadlines assigned idempotently to enrolled members, personal tasks, and server-derived `Pending` / `Missing` / `Completed` states synced with the Dashboard.
- **Section Roster & Account Lifecycle** — Approval-gated registration using PUP Student Numbers (`YYYY-NNNNN-XX-N`), safe re-registration for previously `REMOVED` or `REJECTED` accounts (still requiring fresh Admin approval), Admin-approved Student Number and voluntary password change requests, temporary password resets with forced reset (`MustChangePasswordFilter`), customizable officer titles, and RA 10173 data minimization that hides pending queues and Student Numbers from non-Admin officers.

---

## Architecture Notes

| Layer | Implementation |
| --- | --- |
| **Runtime & Framework** | .NET 11 (`net11.0`), ASP.NET Core MVC + JSON API controllers |
| **Persistence** | Entity Framework Core 11 + SQL Server (`ApplicationDbContext : IdentityDbContext<ApplicationUser>`), using LocalDB (`KokuDb`) locally and Azure SQL in production |
| **Authentication & Policy** | ASP.NET Core Identity (`Roles`: `Admin`, `Officer`, `Student`), custom claims via `ApplicationUserClaimsPrincipalFactory`, `ActiveUser` authorization policy (`IsApproved` + `AccountStatus == "ACTIVE"`), zero-interval security stamp validation, and anti-forgery protection across state-changing endpoints |
| **Time & Localization** | UTC stored in SQL Server; `KokuTime` and `TimeProvider` normalize `Asia/Manila` (UTC+8) display and deadline comparisons |
| **Deployment** | GitHub Actions workflow (`.github/workflows/master_koku.yml`) builds and publishes `ANQS.COMP019.Web` in `Release` mode on pushes to `master` (or manual dispatch) and deploys to Azure Web App (`koku`) with `UseForwardedHeaders` enabled |

The solution (`ANQS.COMP019.slnx`) is organized into two projects:
- `ANQS.COMP019.Web` — MVC controllers, API controllers, domain services (`AccountService`, `AdminService`, `AnnouncementService`, `CalendarService`, `ToDoService`, `SettingsService`, `SubjectService`, `UserShellService`), EF Core migrations, Razor views, and static assets.
- `ANQS.COMP019.Tests` — NUnit 4 test suite covering domain models, validation rules, authorization attributes, status transitions, notification read state, and controller synchronization.

---

## Local Setup & Verification

### Prerequisites
- .NET 11 SDK
- SQL Server LocalDB (`(localdb)\mssqllocaldb`, configured as `DefaultConnection` in `ANQS.COMP019.Web/appsettings.json`)

### 1. Configure Local Secrets
Set the initial administrator credentials via User Secrets (`IdentitySeeder` skips seeding if absent or an Admin already exists):

```bash
dotnet user-secrets set "SeedAdmin:StudentID" "2025-00001-MN-0" --project ANQS.COMP019.Web
dotnet user-secrets set "SeedAdmin:FirstName" "Admin" --project ANQS.COMP019.Web
dotnet user-secrets set "SeedAdmin:LastName" "Account" --project ANQS.COMP019.Web
dotnet user-secrets set "SeedAdmin:Password" "YourStrongPass1!" --project ANQS.COMP019.Web
```

### 2. Apply Migrations & Run
```bash
dotnet ef database update --project ANQS.COMP019.Web
dotnet run --project ANQS.COMP019.Web
```

### 3. Build & Test
```bash
dotnet build ANQS.COMP019.slnx
dotnet test ANQS.COMP019.Tests/ANQS.COMP019.Tests.csproj
```

Standard test runs execute **48 automated NUnit unit test cases** across 6 test fixtures (`AnnouncementModelTests`, `CalendarPageTests`, `CalendarTaskTests`, `DashboardSyncAndNotificationTests`, `RegistrationAndTimeTests`, and `RosterMemberTests`) with no external database dependency.

Two additional SQL Server integration tests (`CalendarSqlTests` and `CalendarAssignmentSqlTests`, verifying row-level visibility and `sp_getapplock` concurrent task assignment) are marked `[Explicit]` and remain opt-in so local and CI unit runs stay fast and deterministic.

---

## Engineering Reflections

- **Thin Controllers, Clear OOP Boundaries** — Keeping controllers focused on HTTP orchestration, anti-forgery, and claim extraction while isolating query rules, validation, and RBAC inside scoped service interfaces (`IAnnouncementService`, `ICalendarService`, `IToDoService`, `IAdminService`, `ISubjectService`, `ISettingsService`, `IAccountService`, `IUserShellService`) made behavior easier to reason about and verify in unit tests without spinning up the full web host.
- **Identity Keys vs. Institutional Identifiers** — Relying on ASP.NET Core Identity's GUID `Id` as the primary key while keeping `StudentID` as a unique business identifier turned out to be essential. It allowed Admin-approved Student Number corrections, soft-removal (`REMOVED`), and safe re-registration without cascading primary-key rewrites or breaking historical `Announcements`, `Calendars`, and `ToDos` foreign keys (`DeleteBehavior.NoAction`).
- **Discipline Over Feature Sprawl** — Soft-archiving courses and folders, avoiding unapproved self-service credential mutations, stripping hardcoded sample data from live views, and shipping small, tested iterations via feature branches and pull requests kept the codebase calm and deployable through final release.

---

## Contributors

- **Josiah Joab Aguirre** — Backend & Database Developer
- **Edgar John Notario** — Frontend & Integration Developer
- **Kavin Klien Quinto** — Lead Developer, UI/UX Designer & DevOps
- **Peter James Shulick** — Backend Services & QA Developer

<sub>Developed as a final project for COMP 019 — Application Development and Emerging Technologies.</sub>
