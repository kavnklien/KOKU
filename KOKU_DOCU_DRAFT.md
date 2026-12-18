# KOKU — Class Bulletin & Academic Hub
## COMP 019 Final Project Technical Documentation Draft

> **Draft Notice:** This Markdown draft (`KOKU_DOCU_DRAFT.md`) is an untracked helper document compiled directly from the `ANQS.COMP019.Web` and `ANQS.COMP019.Tests` codebase for pasting into the official COMP 019 Final Project Documentation Google Doc. **Delete or move this file outside the repository before final submission.**

---

## Section I — Project Overview & SDLC Approach

### 1.1 Project Description
**KOKU** is a web-based Class Bulletin, Course Management, and Academic Task Hub built with **ASP.NET Core MVC (.NET 11)**, **Entity Framework Core**, **ASP.NET Core Identity**, and **SQL Server** for university sections (configured for **BSCS 2-5**). It centralizes class announcements, term-organized course enrollments, deadline calendars, personal progress checklists, and role-governed section administration in one responsive, accessible web application styled with KOKU's **Teal & Mist** design system.

Instead of scattering critical academic advisories across fast-moving Messenger or Discord chats where deadlines get buried, KOKU enforces **subject-scoped visibility** so both Regular and Irregular students only see bulletins, deadlines, and tasks relevant to their enrolled courses (plus section-wide `General` posts).

### 1.2 Project Objectives
1. **Centralize Official Class Communication:** Provide a pinned, urgency-tagged, auto-expiring Announcements Board synchronized with the main Dashboard so urgent notices stay visible and expired announcements soft-hide cleanly.
2. **Support Both Regular and Irregular Enrollment Workflows:** Allow the Class President (`Admin`) to organize courses into Section + Academic Year + Semester folders (`CourseFolders`) with soft-archiving and unique shareable enrollment links (`/join/{slug}/{token}`), while letting students manage their enrolled subjects cleanly.
3. **Track Deadlines & Personal Progress:** Deliver a unified Calendar & To-Do workspace backed by `Calendars` and `ToDos` where Admins/Officers publish class deadlines and each student independently tracks their own `Pending`, `Missing`, and `Completed` checklist progress.
4. **Enforce Role-Based Access Control (RBAC) & Data Minimization:** Separate privileges across `Admin` (Class President), `Officer` (Class Officers with customizable titles), and `Student` roles—including Admin approval queues for new registrations, Student Number change requests, voluntary password change requests, temporary password resets with forced reset (`MustChangePassword`), and RA 10173 data minimization (redacting Student Numbers and approval queues from non-Admin Officers).
5. **Ensure Code Quality & Cloud Readiness:** Apply MVC, OOP, and SOLID principles, verify core business rules with automated NUnit unit tests, and deploy to Microsoft Azure App Service (Linux) + Azure SQL Database with a reliable local Windows (`LocalDB`) fallback.

### 1.3 Implemented Features (V1 Scope — Codebase Verified)
- **Authentication & Account Lifecycle:**
  - Student Number (`YYYY-NNNNN-XX-N`, e.g., `2025-00001-MN-0`) login and self-registration with Regular/Irregular subject selection, 5-rule password complexity enforcement, lockout protection (5 failed attempts → 5-minute lockout), and mandatory `PENDING` Admin approval before sign-in.
  - Forced password reset (`MustChangePasswordFilter`) after Admin-issued temporary password resets.
  - Admin-approved **Student Number change requests** (`PendingStudentNumber`) and Admin-approved voluntary **Password change requests** (`PendingPasswordHash`, storing only the ASP.NET Core Identity hash; `Admin` and `MustChangePassword` flows apply immediately to prevent lockout deadlocks).
  - Accessible Log Out confirmation modal in the shared shell.
- **Dashboard (`HomeController` / `Views/Home/Index.cshtml`):**
  - Role-aware hero banner, live KPI cards (`Section Bulletins`, `Tasks & Deadlines`, and Admin `Pending Approvals` or Student `Enrolled Courses`), subject-filtered active announcements feed sharing identical modals (`_AnnouncementModals.cshtml`) with `/Announcements`, and live `Upcoming Deadlines` personal checklist synced to `ToDoApiController`.
- **Announcements Board (`AnnouncementsController` / `AnnouncementService`):**
  - Full CRUD with Pin/Unpin, Priority (`Normal` / `Urgent`), Subject tagging (`General` + active `Subjects`), optional auto-expiry (`AnnouncementExpiration`, soft-hidden from active feeds and reviewable by Admin/Officer in an `Expired` tab), live search/filtering, and ownership RBAC (Admins manage any post; Officers manage only their own non-Admin posts).
- **Course Catalog, Term Folders & Shareable Enrollment Links (`SubjectsController` / `SubjectService`):**
  - Admin management of `CourseFolders` (`SectionName`, `AcademicYear`, `Semester`), soft-archiving & restoration of folders and courses (preserving historical announcements/tasks), optional `InstructorName` per course (hidden from signed-out visitors for faculty privacy), guarded deletion of in-use records, and short readable share links (`/join/{slug}/{token}` + backwards-compatible `/Courses/Join/{token}`) with Enable/Disable and cryptographic 12-character token regeneration.
  - Streamlined 1-click Regular enrollment (`Enroll in All N Courses`) and selective Irregular enrollment on the Join page (idempotent, never silently deleting other active enrollments).
  - Read-only **My Courses** view (`/Subjects`) for Students and Officers grouped by active term folder.
- **Calendar & Personal To-Do Checklist (`CalendarController`, `CalendarApiController`, `ToDoApiController`):**
  - Month, Week, and Agenda views with static Philippine national holidays, subject/layer filtering synced to live `Subjects`, and a docked `To-Do List` rail (`Pending` / `Missing` / `Done`) backed by `/api/calendar` and `/api/todos` with idempotent task assignment, personal completion/reopen toggles, and overdue `Missing` status derivation (`ToDoStatusRules`).
- **Section Roster & Admin Governance (`RosterController`, `AdminController`, `AdminService`):**
  - Admin-only approval queues for pending registrations, pending Student Number changes, and pending password change requests; approved member directory with live Search, live Subject masterlist filter (with enrolled counts), Role/Standing filter, and Sort; Officer assignment with preset titles (including `Class Officer`, `Vice President`, `Secretary`, `Treasurer`, `Auditor`, `Project Manager`, `Creatives Head`, `Social Media Manager`, `KOKU Developer`); one-time temporary password reset modal; and soft-removal (`AccountStatus = "REMOVED"` + security stamp invalidation).
- **Account & Enrollment Settings (`SettingsController`, `SettingsService`) & Live Notification Bell (`UserShellService`):**
  - Read-only verified Student Number, Student Number change request + cancel flow, pending password change status + cancel button, Regular/Irregular enrolled course editor (preserving archived course history), and live topbar Notification Bell popover surfacing Admin approval alerts, recent announcements, and upcoming/missing tasks.

### 1.4 Deferred / Future Enhancements (V2 Scope)
To maintain a stable, well-tested V1 delivery within the semester timeline, the following stretch items were intentionally deferred to V2:
- **Resource Repository / File Uploads:** Dedicated lecture slides and file storage (e.g., Azure Blob Storage) per course.
- **Database-Backed Recurring Weekly Class Timetable & Per-Date Overrides:** Persisting weekly recurring class schedules and `ScheduleExceptions` directly in SQL Server (hardcoded sample timetable data was intentionally removed from V1 so Dashboard and Calendar display honest live DB data only).
- **Calendar-to-Announcement Auto-Sync:** Automatically generating an announcement post when a new exam or deadline is published on the calendar.
- **Multi-Section / Multi-Tenant Isolation & Custom Domain:** Full `SectionId` partitioning across all tables and provisioning a custom domain (`koku.app` / university subdomain) with TLS certificate.

### 1.5 Team Roles (4-Member Structure)
| Member | Primary Role | Key Ownership Areas |
| :--- | :--- | :--- |
| **Kavin** | Lead Developer, UI/UX & DevOps | Overall MVC architecture, Teal & Mist design system, Dashboard, Announcements Board, Calendar UI, Section Roster UI, Course Folders & Share Links, NUnit test suite, Azure App Service & Azure SQL deployment |
| **EJ** | Frontend & Integration Developer | Auth views (`Login`, `Register`, `ChangePassword`), interactive client-side validation/modals, responsive layout testing, UI polish & cross-browser verification |
| **Josiah** | Backend & Database Developer | `ApplicationDbContext` schema design, EF Core migrations, ASP.NET Core Identity configuration, `IdentitySeeder`, `AccountService`, `AdminService`, `SettingsService`, `SubjectService` |
| **PJ** | Backend Services & QA Developer | `CalendarService`, `ToDoService`, `CalendarApiController`, `ToDoApiController`, `ToDoStatusRules`, concurrency/SQL verification tests, QA & bug triage |

*(Update individual bullet items above if your team prefers slightly different attribution before pasting into the Google Doc.)*

### 1.6 SDLC Approach & Sprint Timeline
The team followed an **Iterative Agile (Scrum-inspired) SDLC** using GitHub Issues, short feature branches, pull request reviews, and incremental EF Core migrations:

| Phase / Sprint | Target Window | Key Deliverables |
| :--- | :--- | :--- |
| **Sprint 1 — Foundation & Auth** | Dec 1–6, 2026 | Solution setup (`ANQS.COMP019`), `ApplicationDbContext` & initial Identity/KOKU schema migrations, Login/Register UI, `IdentitySeeder`, `ActiveUser` policy |
| **Sprint 2 — Core Modules** | Dec 7–14, 2026 | Dashboard, Announcements Board (pin/urgent/expiry + RBAC), Section Roster (approvals, officer titles, temp password resets, RA 10173 redaction), Settings & Course Catalog |
| **Sprint 3 — Calendar, Tasks & QA** | Dec 15–17, 2026 | Live `CalendarApiController` & `ToDoApiController`, `MustChangePassword` forced-reset filter, `ANQS.COMP019.Tests` NUnit test suite (35 automated unit tests + 2 SQL tests) |
| **Sprint 4 — Polish, Folders & Cloud Deployment** | Dec 18–19, 2026 | Admin-approved Student Number & Password change flows, Course Folders with Soft-Archiving, Instructor field, short `/join/{slug}/{token}` links, `UseForwardedHeaders`, Azure App Service + Azure SQL (`koku-db`) deployment & final QA |

---

## Section II — Version Control & Collaboration

### 2.1 Repository & Branching Strategy
- **GitHub Repository:** `https://github.com/kavnklien/KOKU`
- **Branching Model (GitFlow-lite):**
  - `master` — Production-ready release branch deployed to Azure App Service.
  - `develop` — Active integration branch where reviewed feature branches merge and are verified with `dotnet build` and `dotnet test`.
  - Feature / Fix Branches — Short-lived branches created per GitHub Issue or deliverable (e.g., `feat/calendar-tasks-ui`, `feat/calendar-task-crud`, `fix/pre-deploy-polish`, `fix/final-ux-polish`, `feat/course-catalog-folders`).
- **Pull Request & Code Hygiene Practices:**
  - All changes are integrated via Pull Requests into `develop` (and `develop` → `master` for releases) after verifying zero compiler errors (`dotnet build`), passing NUnit tests (`dotnet test`), and clean diff checks (`git diff --check`).
  - Secrets (`SeedAdmin:*`, SQL connection strings) are excluded from Git via `.gitignore` and stored locally in ASP.NET Core User Secrets (`dotnet user-secrets`) or Azure App Service Environment Variables.

### 2.2 Collaboration Evidence Placeholders
- `[INSERT SCREENSHOT: GitHub Repository Overview & Commit History on develop/master]`
- `[INSERT SCREENSHOT: GitHub Insights -> Network Graph showing feature branches merging into develop]`
- `[INSERT SCREENSHOT: Closed / Merged Pull Requests list showing team collaboration and review history]`

---

## Section III — Database Schema & Data Dictionary

### 3.1 Database Engine & EF Core Migration History
- **DbContext:** `ANQS.COMP019.Web.Data.ApplicationDbContext` (inherits from `IdentityDbContext<ApplicationUser>`).
- **Database Provider:** SQL Server (`Microsoft.EntityFrameworkCore.SqlServer` 11.0.0) — Azure SQL (`koku-db`) in production, SQL Server LocalDB (`KokuDb`) in local development.
- **Ordered EF Core Migrations (8 total):**
  1. `00000000000000_CreateIdentitySchema` — ASP.NET Core Identity base tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`).
  2. `20261205162248_AddKokuSchema` — Core KOKU tables (`Subjects`, `StudentSubjects`, `Announcements`, `Calendars`, `ToDos`) and initial `ApplicationUser` extensions.
  3. `20261205202418_AddEnrollmentAndOfficerFields` — `EnrollmentStatus` and `OfficerPosition` on `AspNetUsers`.
  4. `20261217021500_AddMustChangePassword` — `MustChangePassword` flag on `AspNetUsers`.
  5. `20261218125715_AddPendingStudentNumber` — `PendingStudentNumber` and `PendingStudentNumberRequestedAt` on `AspNetUsers`.
  6. `20261218131859_AddPendingPasswordChange` — `PendingPasswordHash` and `PendingPasswordRequestedAt` on `AspNetUsers`.
  7. `20261218133825_AddCourseFoldersAndShareLinks` — `CourseFolders` table and `CourseFolderId`, `IsArchived`, `ArchivedAt` on `Subjects`.
  8. `20261218141017_AddSubjectInstructorName` — Optional `InstructorName` on `Subjects`.

### 3.2 Entity-Relationship Diagram (Mermaid)
```mermaid
erDiagram
    AspNetUsers ||--o{ StudentSubjects : "enrolls in"
    AspNetUsers ||--o{ Announcements : "authors"
    AspNetUsers ||--o{ Calendars : "creates"
    AspNetUsers ||--o{ ToDos : "tracks"
    CourseFolders ||--o{ Subjects : "organizes"
    Subjects ||--o{ StudentSubjects : "has enrollments"
    Subjects ||--o{ Announcements : "scopes"
    Subjects ||--o{ Calendars : "scopes"
    Calendars ||--o{ ToDos : "assigns"

    AspNetUsers {
        nvarchar_450 Id PK
        nvarchar_30 StudentID UK
        nvarchar_100 FirstName
        nvarchar_100 LastName
        bit IsApproved
        bit MustChangePassword
        nvarchar_20 AccountStatus
        nvarchar_20 EnrollmentStatus
        nvarchar_50 OfficerPosition
        nvarchar_32 PendingStudentNumber
        datetimeoffset PendingStudentNumberRequestedAt
        nvarchar_max PendingPasswordHash
        datetimeoffset PendingPasswordRequestedAt
    }

    CourseFolders {
        int Id PK
        nvarchar_40 SectionName
        nvarchar_20 AcademicYear
        nvarchar_30 Semester
        nvarchar_64 ShareToken UK
        bit IsShareLinkEnabled
        bit IsArchived
        datetimeoffset ArchivedAt
        datetimeoffset CreatedAt
    }

    Subjects {
        nvarchar_20 CourseCode PK
        nvarchar_150 CourseTitle
        nvarchar_120 InstructorName
        int CourseFolderId FK
        bit IsArchived
        datetimeoffset ArchivedAt
    }

    StudentSubjects {
        int StudentSubjectID PK
        nvarchar_450 UserId FK
        nvarchar_20 CourseCode FK
    }

    Announcements {
        int AnnouncementID PK
        nvarchar_450 UserId FK
        nvarchar_20 CourseCode FK
        nvarchar_200 Title
        nvarchar_max Body
        bit IsPinned
        nvarchar_20 UrgencyLevel
        datetime2 CreatedAt
        datetime2 UpdatedAt
        nvarchar_255 Link
        datetime2 AnnouncementExpiration
    }

    Calendars {
        int CalendarID PK
        nvarchar_450 UserId FK
        nvarchar_20 CourseCode FK
        datetime2 Deadline
        datetime2 StartTime
        datetime2 EndTime
        nvarchar_200 Title
        nvarchar_max Body
        nvarchar_255 Link
        bit IsArchived
        datetime2 ArchivedAt
    }

    ToDos {
        int ToDoID PK
        nvarchar_450 UserId FK
        int CalendarID FK
        nvarchar_200 CustomTitle
        nvarchar_20 Status
    }
```

### 3.3 Table-by-Table Data Dictionary

#### 1. `AspNetUsers` (`ApplicationUser : IdentityUser`)
*Extends ASP.NET Core Identity's standard user table (`Id`, `UserName`, hashed credentials, lockout, and concurrency metadata) with KOKU-specific attributes:*

| Column | SQL Type | Null? | Key / Constraint | Description |
| :--- | :--- | :--- | :--- | :--- |
| `Id` | `nvarchar(450)` | NO | PK | Unique Identity user identifier (GUID string) |
| `StudentID` | `nvarchar(30)` | NO | UNIQUE (`IX_AspNetUsers_StudentID`) | Verified Student Number (e.g., `2025-00001-MN-0`), used for login |
| `FirstName` | `nvarchar(100)` | NO | Required | Member given name(s) |
| `LastName` | `nvarchar(100)` | NO | Required | Member surname |
| `IsApproved` | `bit` | NO | Default `0` | `true` once approved by Class President (`Admin`) |
| `MustChangePassword` | `bit` | NO | Default `0` | `true` after Admin temporary password reset; triggers `MustChangePasswordFilter` |
| `AccountStatus` | `nvarchar(20)` | NO | Default `'ACTIVE'` | Account lifecycle state (`PENDING`, `ACTIVE`, `REMOVED`, `REJECTED`) |
| `EnrollmentStatus` | `nvarchar(20)` | NO | Default `'Regular'` | Academic standing (`Regular` or `Irregular`) |
| `OfficerPosition` | `nvarchar(50)` | YES | Nullable | Optional officer title (e.g., `Vice President`, `KOKU Developer`) |
| `PendingStudentNumber` | `nvarchar(32)` | YES | Nullable | Requested replacement Student Number awaiting Admin approval |
| `PendingStudentNumberRequestedAt` | `datetimeoffset` | YES | Nullable | UTC timestamp of the pending Student Number request |
| `PendingPasswordHash` | `nvarchar(max)` | YES | Nullable | ASP.NET Core Identity hash of a requested new password awaiting Admin approval (never plaintext) |
| `PendingPasswordRequestedAt` | `datetimeoffset` | YES | Nullable | UTC timestamp of the pending password change request |

#### 2. `CourseFolders` (`CourseFolder`)
| Column | SQL Type | Null? | Key / Constraint | Description |
| :--- | :--- | :--- | :--- | :--- |
| `Id` | `int` | NO | PK, Identity | Auto-incrementing folder identifier |
| `SectionName` | `nvarchar(40)` | NO | Composite UNIQUE (`SectionName`, `AcademicYear`, `Semester`) | Section label (e.g., `BSCS 2-5`) |
| `AcademicYear` | `nvarchar(20)` | NO | Part of composite UNIQUE | Academic year span (e.g., `2026-2027`) |
| `Semester` | `nvarchar(30)` | NO | Part of composite UNIQUE | Term (`1st Semester`, `2nd Semester`, or `Summer`) |
| `ShareToken` | `nvarchar(64)` | NO | UNIQUE (`IX_CourseFolders_ShareToken`) | Cryptographically random token powering `/join/{slug}/{token}` |
| `IsShareLinkEnabled` | `bit` | NO | Default `1` | Admin toggle to enable/disable enrollment via link |
| `IsArchived` | `bit` | NO | Default `0` | Soft-archive flag hiding term from active pickers |
| `ArchivedAt` | `datetimeoffset` | YES | Nullable | UTC timestamp when folder was archived |
| `CreatedAt` | `datetimeoffset` | NO | Default UTC now | UTC creation timestamp |

#### 3. `Subjects` (`Subject`)
| Column | SQL Type | Null? | Key / Constraint | Description |
| :--- | :--- | :--- | :--- | :--- |
| `CourseCode` | `nvarchar(20)` | NO | PK; Filtered Composite UNIQUE (`CourseFolderId`, `CourseCode`) `WHERE [CourseFolderId] IS NOT NULL` | Uppercase course code (e.g., `COMP 019`) |
| `CourseTitle` | `nvarchar(150)` | NO | Required | Full descriptive course name |
| `InstructorName` | `nvarchar(120)` | YES | Nullable | Optional assigned instructor/professor (hidden on public signed-out Join page) |
| `CourseFolderId` | `int` | YES | FK → `CourseFolders.Id` (`ON DELETE RESTRICT`) | Optional parent term folder (nullable for legacy courses) |
| `IsArchived` | `bit` | NO | Default `0` | Soft-archive flag preserving historical announcements/tasks |
| `ArchivedAt` | `datetimeoffset` | YES | Nullable | UTC timestamp when course was archived |

#### 4. `StudentSubjects` (`StudentSubject`)
| Column | SQL Type | Null? | Key / Constraint | Description |
| :--- | :--- | :--- | :--- | :--- |
| `StudentSubjectID` | `int` | NO | PK, Identity | Auto-incrementing enrollment identifier |
| `UserId` | `nvarchar(450)` | NO | FK → `AspNetUsers.Id` (`NO ACTION`); Composite UNIQUE (`UserId`, `CourseCode`) | Enrolled member ID |
| `CourseCode` | `nvarchar(20)` | NO | FK → `Subjects.CourseCode` (`NO ACTION`); Part of composite UNIQUE | Enrolled course code |

#### 5. `Announcements` (`Announcement`)
| Column | SQL Type | Null? | Key / Constraint | Description |
| :--- | :--- | :--- | :--- | :--- |
| `AnnouncementID` | `int` | NO | PK, Identity | Auto-incrementing announcement identifier |
| `UserId` | `nvarchar(450)` | NO | FK → `AspNetUsers.Id` (`NO ACTION`) | Author user ID |
| `CourseCode` | `nvarchar(20)` | YES | FK → `Subjects.CourseCode` (`NO ACTION`), Nullable | Target course code, or `NULL` for section-wide `General` posts |
| `Title` | `nvarchar(200)` | NO | Required | Announcement headline |
| `Body` | `nvarchar(max)` | NO | Required | Full announcement text |
| `IsPinned` | `bit` | NO | Default `0` | Pins post to top of Announcements Board & Dashboard |
| `UrgencyLevel` | `nvarchar(20)` | NO | Enum string (`Low`, `Normal`, `High`, `Urgent`) | Priority level stored as string |
| `CreatedAt` | `datetime2` | NO | Default UTC now | UTC creation timestamp |
| `UpdatedAt` | `datetime2` | NO | Default UTC now | UTC last-modified timestamp |
| `Link` | `nvarchar(255)` | YES | Nullable | Optional external reference link |
| `AnnouncementExpiration` | `datetime2` | YES | Nullable | Optional UTC expiry timestamp (soft-hides past expiry) |

#### 6. `Calendars` (`Calendar`)
| Column | SQL Type | Null? | Key / Constraint | Description |
| :--- | :--- | :--- | :--- | :--- |
| `CalendarID` | `int` | NO | PK, Identity | Auto-incrementing calendar entry identifier |
| `UserId` | `nvarchar(450)` | NO | FK → `AspNetUsers.Id` (`NO ACTION`) | Creator user ID |
| `CourseCode` | `nvarchar(20)` | YES | FK → `Subjects.CourseCode` (`NO ACTION`), Nullable | Target course code, or `NULL` for general class entries |
| `Deadline` | `datetime2` | YES | Nullable | Optional UTC submission deadline |
| `StartTime` | `datetime2` | YES | Nullable | Optional UTC event start time |
| `EndTime` | `datetime2` | YES | Nullable | Optional UTC event end time |
| `Title` | `nvarchar(200)` | NO | Required | Event or deadline title |
| `Body` | `nvarchar(max)` | YES | Nullable | Optional detailed notes |
| `Link` | `nvarchar(255)` | YES | Nullable | Optional meeting or submission link |
| `IsArchived` | `bit` | NO | Default `0` | Soft-archive flag for calendar entries |
| `ArchivedAt` | `datetime2` | YES | Nullable | UTC archive timestamp |

#### 7. `ToDos` (`ToDo`)
| Column | SQL Type | Null? | Key / Constraint | Description |
| :--- | :--- | :--- | :--- | :--- |
| `ToDoID` | `int` | NO | PK, Identity | Auto-incrementing task identifier |
| `UserId` | `nvarchar(450)` | NO | FK → `AspNetUsers.Id` (`NO ACTION`); Filtered UNIQUE (`UserId`, `CalendarID`) `WHERE [CalendarID] IS NOT NULL` | Owner student/member ID |
| `CalendarID` | `int` | YES | FK → `Calendars.CalendarID` (`ClientNoAction`), Nullable | Linked class deadline (`NULL` for standalone personal tasks) |
| `CustomTitle` | `nvarchar(200)` | YES | Nullable | Title for standalone personal tasks |
| `Status` | `nvarchar(20)` | NO | Enum string (`Pending`, `Completed`, `Missing`) | Persisted progress state (combined with `ToDoStatusRules` for live overdue detection) |

---

## Section IV — MVC Architecture, OOP & SOLID Mapping

### 4.1 Layered ASP.NET Core MVC Architecture
KOKU separates concerns cleanly across four layers inside `ANQS.COMP019.Web`:
1. **Presentation Layer (`Views/` & `wwwroot/`):** Strongly typed Razor views (`Home/Index.cshtml`, `Announcements/Index.cshtml`, `Calendar/Index.cshtml`, `Roster/Index.cshtml`, `Subjects/Index.cshtml`, `Subjects/Join.cshtml`, `Settings/Index.cshtml`, `Account/*.cshtml`) sharing `_Layout.cshtml` and `_AnnouncementModals.cshtml`, paired with modular CSS (`koku-app.css`, `koku-manage.css`, `koku-auth.css`) and vanilla JS (`announcements.js`, `calendar.js`).
2. **Controller / API Layer (`Controllers/`):** Thin HTTP orchestration controllers (`HomeController`, `AccountController`, `AdminController`, `AnnouncementsController`, `CalendarController`, `CalendarApiController`, `ToDoApiController`, `RosterController`, `SettingsController`, `SubjectsController`) responsible strictly for routing, authorization attributes, model validation, and returning Views/Redirects/JSON.
3. **Application Service Layer (`Services/`):** Interface-driven business logic services (`AccountService`, `AdminService`, `AnnouncementService`, `CalendarService`, `ToDoService`, `SettingsService`, `SubjectService`, `UserShellService`) plus pure domain helpers (`KokuTime`, `ToDoStatusRules`, `CourseFolderSlug`).
4. **Data Access & Security Layer (`Data/`, `Filters/`, `Models/Entities/`):** `ApplicationDbContext`, `ApplicationUserClaimsPrincipalFactory`, `IdentitySeeder`, and `MustChangePasswordFilter`.

### 4.2 Object-Oriented Programming (OOP) Principles
- **Encapsulation:** ViewModels and domain models encapsulate normalization and computed state rather than scattering formatting logic across views. For example, `RegisterViewModel.StudentNumber` and `CreateSubjectViewModel.CourseCode` normalize input on assignment (`.Trim().ToUpperInvariant()`), and `RosterMember` encapsulates `RoleLabel`, `FullName`, `Initials`, and `SearchKey` as read-only computed properties (`ANQS.COMP019.Web/Models/RosterViewModel.cs`).
- **Inheritance:**
  - `ApplicationUser : IdentityUser` (`Models/Entities/ApplicationUser.cs`) extends ASP.NET Core Identity's user base class with academic and approval workflow properties.
  - `ApplicationDbContext : IdentityDbContext<ApplicationUser>` (`Data/ApplicationDbContext.cs`) inherits Identity schema configuration while adding KOKU's academic `DbSet`s and constraints.
  - `ApplicationUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>` (`Data/ApplicationUserClaimsPrincipalFactory.cs`) overrides `GenerateClaimsAsync` to emit `AccountStatus`, `IsApproved`, and `MustChangePassword` claims at sign-in.
- **Abstraction & Polymorphism:** Controllers depend on service abstractions (`IUserShellService`, `IAdminService`, `IAnnouncementService`, `ISubjectService`, `ICalendarService`, `IToDoService`, `ISettingsService`, `IAccountService`). In `ANQS.COMP019.Tests/CalendarPageTests.cs`, a lightweight `Fixture` class implements both `IToDoService` and `IUserShellService` to unit-test `CalendarController` without touching SQL Server.

### 4.3 SOLID Principles Mapping
| Principle | Application in KOKU | Concrete Codebase Evidence |
| :--- | :--- | :--- |
| **S — Single Responsibility** | Each service owns one cohesive domain boundary; global cross-cutting concerns live in dedicated filters/helpers. | `UserShellService` builds shared sidebar/bell state; `MustChangePasswordFilter` solely enforces forced password resets; `KokuTime` handles UTC ↔ Asia/Manila conversions; `ToDoStatusRules` evaluates effective `Pending`/`Missing`/`Completed` status. |
| **O — Open/Closed** | Behavior extends via new policies, claims, or slug/route additions without rewriting existing consumers. | Adding `/join/{slug}/{token}` (`SubjectsController.Join`) alongside `/Courses/Join/{token}` and extending `ApplicationUserClaimsPrincipalFactory.GenerateClaimsAsync` keep existing routes and Identity infrastructure untouched. |
| **L — Liskov Substitution** | Any `IUserShellService` or `IToDoService` implementation can substitute for the production EF Core service transparently. | `CalendarPageTests.Fixture` substitutes for both `IUserShellService` and `IToDoService` when instantiating `CalendarController` in NUnit tests. |
| **I — Interface Segregation** | Interfaces are split cleanly by workflow instead of one monolithic `IKokuService`. | Separate focused contracts: `IAccountService`, `IAdminService`, `IAnnouncementService`, `ICalendarService`, `IToDoService`, `ISettingsService`, `ISubjectService`, `IUserShellService`. |
| **D — Dependency Inversion** | Controllers depend on abstractions registered via ASP.NET Core DI (`Program.cs`) and injected `TimeProvider` rather than `new`ing services or calling `DateTime.Now` directly. | `Program.cs` registers `AddScoped<IAdminService, AdminService>()`, `AddSingleton(TimeProvider.System)`, etc., injected via C# primary constructors across all controllers and services. |

### 4.4 Representative Code Excerpts
**1. Claims-Based Authorization Policy & DI Registration (`ANQS.COMP019.Web/Program.cs`):**
```csharp
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("ActiveUser", policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("AccountStatus", "ACTIVE")
              .RequireClaim("IsApproved", bool.TrueString));

builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<ISubjectService, SubjectService>();
builder.Services.AddSingleton(TimeProvider.System);
```

**2. Global Forced Password Reset Guard (`ANQS.COMP019.Web/Filters/MustChangePasswordFilter.cs`):**
```csharp
if (user.Identity?.IsAuthenticated == true &&
    user.HasClaim("MustChangePassword", bool.TrueString))
{
    if (!isAllowed)
    {
        context.Result = new RedirectToActionResult("ChangePassword", "Account", null);
        return;
    }
}
```

**3. Atomic Admin Approval with Security Stamp Invalidation (`ANQS.COMP019.Web/Services/AdminService.cs`):**
```csharp
user.PasswordHash = user.PendingPasswordHash;
user.PendingPasswordHash = null;
user.PendingPasswordRequestedAt = null;
user.MustChangePassword = false;

var updateResult = await userManager.UpdateAsync(user);
if (!updateResult.Succeeded)
    return new AdminActionResult(false, string.Join(" ", updateResult.Errors.Select(e => e.Description)));

await userManager.UpdateSecurityStampAsync(user);
return new AdminActionResult(true);
```

### 4.5 Security & ASP.NET Core Best Practices
- **CSRF Protection:** Every state-changing MVC POST action carries `[ValidateAntiForgeryToken]`, and both JSON API controllers (`CalendarApiController`, `ToDoApiController`) apply `[AutoValidateAntiforgeryToken]` paired with `/api/calendar/antiforgery`.
- **Least-Privilege RBAC:** Admin-only endpoints (`AdminController`, write actions in `SubjectsController`) require `[Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]`. Class Officers can only edit/delete their own non-Admin announcements and calendar entries.
- **RA 10173 Data Minimization & Faculty Privacy:** `AdminService.GetRosterAsync` strips Student Numbers and pending queues before sending data to non-Admin Officers; `SubjectService.GetJoinFolderAsync` strips `InstructorName` and never exposes student counts/names on signed-out `/join/{slug}/{token}` pages.
- **Password & Token Hygiene:** Pending password changes store only `UserManager.PasswordHasher.HashPassword(...)` and never expose hashes in ViewModels, Views, JSON, or logs; folder share tokens use unbiased cryptographic sampling via `RandomNumberGenerator.GetInt32`.
- **Async EF Core Performance:** Read queries across services use `async`/`await` with `.AsNoTracking()` to reduce change-tracker overhead, and `Program.cs` configures `UseForwardedHeaders()` (`X-Forwarded-For` / `X-Forwarded-Proto`) for accurate HTTPS link generation behind Azure App Service Linux.

---

## Section V — QA & Unit Testing (NUnit)

### 5.1 Test Suite Overview
- **Test Project:** `ANQS.COMP019.Tests` (`.NET 11`, `NUnit 4.3.2`, `NUnit3TestAdapter 5.0.0`, `NUnit.Analyzers 4.7.0`, `Microsoft.NET.Test.Sdk 17.14.0`).
- **Execution Summary (`dotnet test`):**
  - **35 Automated Unit Tests — 35 Passed, 0 Failed** (isolated, zero database dependency, executed in < 150 ms).
  - **2 `[Explicit]` SQL Server Integration Tests** (`CalendarAssignmentSqlTests` and `CalendarSqlTests`) reserved for opt-in local SQL Server concurrency and end-to-end visibility verification (skipped by default during offline unit runs).
- **Methodology:** Tests follow the **Arrange–Act–Assert (AAA)** pattern using NUnit 4 constraint assertions (`Assert.That(..., Is.EqualTo(...))`) covering both happy paths and boundary/error edge cases.

### 5.2 Automated Unit Test Inventory (35 Test Cases)
| Test Class (`ANQS.COMP019.Tests`) | Test Cases | Coverage & Edge Cases Verified |
| :--- | :---: | :--- |
| **`AnnouncementModelTests`** | 8 | `AnnouncementBoardItem.IsExpired` (`null` expiry, past, exact boundary `ExpiresAt == now`, future); `AnnouncementInputModel` Data Annotations validation (valid payload, empty `Title`, `Title` > 150 chars, empty `Body`) |
| **`RosterMemberTests`** | 8 | `RosterMember.RoleLabel` for `Admin`, `Student`, `Officer` with `null` / `""` / whitespace position defaulting to `"Class Officer"`, `Officer` with custom positions (`"KOKU Developer"`, `"Vice President"`), and `RosterViewModel.OfficerPositions` preset membership |
| **`RegistrationAndTimeTests`** | 5 | `RegisterViewModel.StudentNumber` trimming/uppercasing & PUP format regex validation (valid vs. malformed `YYYY-NNNN-XX-N`); `PasswordRulesAttribute` complexity check; `KokuTime.ToManila` (UTC → UTC+8) and `KokuTime.ConvertManilaLocalToUtc` |
| **`CalendarTaskTests`** | 11 | `ToDoStatusRules.GetEffectiveStatus` across 5 boundary ticks (`Pending` before/at/after due, `Missing` before due, `Completed` preserved); undated task preservation; reflection guard verifying `CalendarApiController` `Create`/`Update`/`Archive`/`AssignTasks` require `[HttpPost]` + `[Authorize(Roles = "Admin,Officer")]`; `ToDoSummaryResponse` & `DashboardViewModel` separation of `Missing` vs. `Pending` |
| **`CalendarPageTests`** | 3 | Verifies `CalendarController` enforces `ActiveUser` policy and returns `ChallengeResult` without a `NameIdentifier` claim; empty accounts receive zero sample tasks; UTC deadline preservation and undated personal task mapping via `Fixture` stubs |

### 5.3 Opt-In SQL Integration Tests (2 `[Explicit]` Tests)
| Test Class | Method | Verification Scope |
| :--- | :--- | :--- |
| **`CalendarAssignmentSqlTests`** | `ConcurrentAssignmentCreatesExactlyOneTaskPerEligibleUser` | Uses two concurrent `ApplicationDbContext` sessions against temporary SQL tables in `tempdb` to confirm duplicate tasks are never created during overlapping `AssignCalendarTasksAsync` calls |
| **`CalendarSqlTests`** | `StudentVisibilityAndCompletion` | Verifies Regular vs. Irregular vs. Pending visibility, task completion/reopen isolation across users, and archiving cascade in a rolled-back SQL transaction |

### 5.4 Test Execution Evidence Placeholder
- `[INSERT SCREENSHOT: Visual Studio Test Explorer showing 35/35 green Passed NUnit unit tests in ANQS.COMP019.Tests]`

---

## Section VI — Deployment & Live Environment

### 6.1 Cloud Hosting Architecture
- **Web Application Host:** Microsoft Azure App Service (Linux, .NET 11 runtime).
- **Database:** Azure SQL Database (`koku-db`), schema provisioned and updated via EF Core migrations (`ApplicationDbContext`).
- **Live Production URL:** `https://koku-g2bfh8hsdsetd6ed.eastasia-01.azurewebsites.net`
- **Reverse Proxy & HTTPS Configuration:** `Program.cs` configures `ForwardedHeadersOptions` (`X-Forwarded-For` + `X-Forwarded-Proto`) and executes `app.UseForwardedHeaders()` ahead of `UseHttpsRedirection()` so Azure's TLS-terminating reverse proxy preserves `https://` for redirects, cookies, and generated `/join/{slug}/{token}` enrollment links.
- **Configuration & Secrets Management:** Production connection strings and initial `SeedAdmin:*` configuration keys are injected exclusively through Azure App Service Environment Variables (never committed to Git). Local development uses ASP.NET Core User Secrets (`dotnet user-secrets`).

### 6.2 Browser Compatibility & Local Backup Plan
- **Browser Note:** The live Azure deployment loads cleanly in **Microsoft Edge**; a Google Safe Browsing false-positive review on the free `*.azurewebsites.net` subdomain is currently pending in Google Chrome.
- **Local Demo Backup (Windows):** The full application also runs seamlessly on Windows `localhost` backed by SQL Server LocalDB (`(localdb)\MSSQLLocalDB`, database `KokuDb`), providing an offline-capable backup environment for the live defense if needed.

---

## Section VII — Project Conclusion & Outcomes

### 7.1 Goal Achievement Summary
KOKU successfully fulfills its primary COMP 019 objective: delivering a secure, role-governed, database-backed class bulletin and academic hub tailored to real university section workflows (both Regular and Irregular students). All core V1 features—from authenticated registration approvals and pinned auto-expiring announcements to term-organized course folders with unique share links and personal deadline tracking—are implemented, unit-tested, and deployed live on Azure.

### 7.2 Feature Completion Alignment Table (Section I vs. Implemented Build)
| Planned Feature / Requirement | Status | Notes / Codebase Verification |
| :--- | :--- | :--- |
| Student Number Login, Registration & Admin Approval | **Completed** | `AccountController`, `AccountService`, `IdentitySeeder`, `ActiveUser` policy |
| RBAC (`Admin`, `Officer`, `Student`) & RA 10173 Redaction | **Completed** | Policy + Role attributes across controllers; Officer roster redaction in `AdminService` |
| Dashboard + Live Announcements Board (Pin, Urgent, Expiry) | **Completed** | `HomeController`, `AnnouncementsController`, `AnnouncementService`, `_AnnouncementModals.cshtml` |
| Section Roster (Approvals, Officer Titles, Password Reset, Soft-Remove) | **Completed** | `RosterController`, `AdminController`, `AdminService`, `MustChangePasswordFilter` |
| Admin-Approved Student Number & Password Change Requests | **Completed** | `SettingsController`, `AccountController`, `AdminController`, migrations `AddPendingStudentNumber` & `AddPendingPasswordChange` |
| Course Catalog, Term Folders, Soft-Archive, Instructor & Share Links (`/join/{slug}/{token}`) | **Completed** | `SubjectsController`, `SubjectService`, `CourseFolder`, `CourseFolderSlug`, `Join.cshtml` |
| Calendar & Personal To-Do Checklist (DB-Backed Tasks) | **Completed** | `CalendarController`, `CalendarApiController`, `ToDoApiController`, `CalendarService`, `ToDoService` |
| Live Notification Bell Popover & Log Out Confirmation | **Completed** | `UserShellService`, `_Layout.cshtml` |
| Automated NUnit Unit Tests | **Completed** | `ANQS.COMP019.Tests` — 35/35 automated unit tests passing (+ 2 `[Explicit]` SQL tests) |
| Azure App Service + Azure SQL Deployment | **Completed** | Deployed to Azure East Asia with `UseForwardedHeaders()` + `koku-db` |
| Resource Repository (File Uploads) | **Deferred (V2)** | Documented under Future Enhancements |
| DB-Backed Recurring Weekly Timetable & Overrides | **Deferred (V2)** | Sample timetable removed to keep V1 honest and DB-driven |
| Calendar-to-Announcement Auto-Sync & Custom Domain | **Deferred (V2)** | Documented under Future Enhancements |

### 7.3 Key Lessons Learned
1. **Honest Scope & Schema Discipline:** Introducing soft-archiving (`IsArchived`, `ArchivedAt`) and nullable foreign keys (`CourseFolderId`) preserved existing `Announcements`, `Calendars`, and `StudentSubjects` history without destructive schema rewrites.
2. **Preventing Security Deadlocks Early:** Requiring Admin approval for voluntary student/officer password changes while explicitly exempting `Admin` accounts and `MustChangePassword == true` resets avoided lockout loops while keeping hashed credentials strictly server-side.
3. **Cloud Proxy & Environment Parity:** Testing behind Azure App Service Linux highlighted the importance of `UseForwardedHeaders()` for `https://` link generation and `TimeProvider` + `KokuTime.ManilaZone` so UTC cloud servers display accurate Asia/Manila (`UTC+8`) deadlines.
4. **Automated Testing Enables Safe Iteration:** Maintaining 35 fast, isolated NUnit tests caught regression risks immediately across multiple feature merges without needing a live SQL Server during every build.

---

## Section VIII — Screenshot Checklist for Google Doc

Capture all live application screenshots in **Microsoft Edge** using **dummy / synthetic student accounts only** (e.g., `2025-00001-MN-0`, `Sample Student` — never real personal Student Numbers, passwords, or private emails):

### Architecture & Version Control
- [ ] **ERD Diagram:** Clean exported ERD matching the 7 tables in Section III (`AspNetUsers`, `CourseFolders`, `Subjects`, `StudentSubjects`, `Announcements`, `Calendars`, `ToDos`).
- [ ] **GitHub Commit History:** Main/develop commit log showing consistent team contributions.
- [ ] **GitHub Network Graph:** Branching & merge history (`feat/*` → `develop` → `master`).
- [ ] **Merged Pull Requests:** Closed PR list on `https://github.com/kavnklien/KOKU/pulls?q=is%3Apr+is%3Aclosed`.

### Live Application Screens (Microsoft Edge — Dummy Data Only)
- [ ] **Login & Registration Pages:** Show Student Number login and Regular/Irregular registration form.
- [ ] **Admin Dashboard (`/Home/Index`):** Showing hero banner, live KPI cards, synced Announcements, Upcoming Deadlines, and open Notification Bell popover.
- [ ] **Announcements Board (`/Announcements`):** Showing pinned/urgent cards, subject filter pills, and Create/Edit modal with expiry presets.
- [ ] **Admin Courses & Term Folders (`/Subjects`):** Showing expanded folder card with `Link On`, short `/join/{slug}/{token}` Folder Enrollment Link strip, courses with optional Instructor line, and `Active` / `Archived` tabs.
- [ ] **Public & Signed-In Folder Join Page (`/join/{slug}/{token}`):** (a) Signed-out mobile/desktop view showing `Courses Included` + `Sign in to Enroll` / `Create Account` (zero instructor/student counts exposed); (b) Signed-in 1-click Regular vs. Irregular enrollment view.
- [ ] **Student / Officer My Courses (`/Subjects`):** Read-only enrolled courses grouped by term folder.
- [ ] **Calendar & Tasks (`/Calendar`):** Month or Week view + docked To-Do List rail (`Pending` / `Missing` / `Done`).
- [ ] **Section Roster (`/Roster`):** Admin view showing approval queues (registrations, Student Number changes, password change requests), consolidated Subject masterlist filter, and single-row actions.
- [ ] **Settings (`/Settings`) & Change Password (`/Account/ChangePassword`):** Showing read-only Student Number, Student Number change request box, pending password approval banner, and Enrolled Courses selector.

### QA & Deployment Evidence
- [ ] **Visual Studio Test Explorer:** All **35/35** NUnit unit tests green (`Passed`).
- [ ] **Azure Portal / Live App Proof:** Live `https://koku-g2bfh8hsdsetd6ed.eastasia-01.azurewebsites.net` running cleanly in Microsoft Edge (blur/hide any Azure subscription IDs or connection strings).
