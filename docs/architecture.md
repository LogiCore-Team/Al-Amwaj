# ARCHITECTURE.md — Al-Amwaj Clean Layered Architecture

> **Last updated:** September 2026 · **Branch:** `refactor/clean-architecture-folders`

---

## 1. Overview

Al-Amwaj follows a **Clean Layered Folder Architecture** within a single ASP.NET Core 9 project. Code is organized into four logical layers with strict dependency rules, while Razor views and static assets remain at the project root per ASP.NET Core conventions.

```
AlAmwaj/                         ← Project root (.csproj, Program.cs, GlobalUsings.cs)
├── Core/                        ← Domain layer (entities, interfaces, capabilities)
├── Infrastructure/              ← Data access, external providers, integrations
├── Application/                 ← Business logic services, helpers, shared models
├── Presentation/                ← Controllers, filters, view components, view models
├── Views/                       ← Razor views (root — ASP.NET convention)
├── Areas/Admin/Views/           ← Admin area Razor views (root — ASP.NET convention)
├── wwwroot/                     ← Static assets (CSS, JS, images)
├── tests/                       ← xUnit test projects
└── docs/                        ← Documentation and reports
```

---

## 2. Dependency Rules

```mermaid
graph TD
    Presentation --> Application
    Presentation --> Core
    Application --> Core
    Application --> Infrastructure
    Infrastructure --> Core
    Core -.->|"no dependencies"| Core
```

| Layer            | May reference                          | Must NOT reference         |
|------------------|----------------------------------------|----------------------------|
| **Core**         | Nothing (self-contained)               | Any other layer            |
| **Infrastructure** | Core                                 | Application, Presentation  |
| **Application**  | Core, Infrastructure                   | Presentation               |
| **Presentation** | Core, Application, Infrastructure*     | —                          |

> \* Presentation may reference Infrastructure for DI registration in `Program.cs`.

---

## 3. Layer Details

### 3.1 Core (`Core/`)

The innermost layer — pure domain logic with **zero external dependencies**.

```
Core/
├── Entities/              ← EF Core entity classes (POCOs)
│   ├── Integration/       ← Integration-specific entities (CapabilitySnapshot, etc.)
│   └── Users/             ← Users DB entities (separate from Store DB User)
├── Interfaces/            ← Contracts (IVisitService, IStorageService, etc.)
└── Capabilities/          ← Capability system constants and evaluator interface
```

> **⚠️ Two `User` entities exist:**
> - `AlAmwaj.Core.Entities.User` — Store database user (mapped in `NeondbContext`)
> - `AlAmwaj.Core.Entities.Users.User` — Users/auth database user (mapped in `UsersDbContext`)
>
> Never add `global using AlAmwaj.Core.Entities.Users;` to avoid CS0104 ambiguity. Use explicit fully-qualified references or a `using` alias when both are needed in the same file.

---

### 3.2 Infrastructure (`Infrastructure/`)

Implements persistence, external integrations, and anything that touches I/O.

```
Infrastructure/
├── Persistence/           ← DbContexts (NeondbContext, UsersDbContext), factories, coordinator
├── Migrations/
│   ├── Store/             ← Store DB migrations (namespace: AlAmwaj.Migrations)
│   └── Users/             ← Users DB migrations (namespace: AlAmwaj.Data.Migrations)
├── Integration/
│   ├── Capabilities/      ← Capability evaluator, snapshot client, reconciliation
│   ├── Services/          ← Site access decision service
│   └── SiteState/         ← Site status enums and decision models
├── External/
│   ├── Email/             ← SMTP email sender
│   ├── GeoIP/             ← IP geolocation service
│   ├── Storage/           ← Cloud file storage (Supabase)
│   └── Http/              ← HTTP client wrappers (DealingAPI)
└── BackgroundJobs/        ← Hosted services (visit logging, capability reconciliation)
```

> **⚠️ Migration namespaces are frozen** to match `__EFMigrationsHistory` in PostgreSQL:
> - `namespace AlAmwaj.Migrations` for Store migrations
> - `namespace AlAmwaj.Data.Migrations` for Users migrations
>
> Do NOT change these namespaces or EF Core will attempt to re-run all migrations.

---

### 3.3 Application (`Application/`)

Business logic and orchestration services. No direct HTTP or UI concerns.

```
Application/
├── Services/              ← Business services (OrderService, CartService, ProductService, etc.)
│   ├── Promotions/        ← Promotion engine and calculation services
│   └── Caching/           ← Storefront cache service and DTOs
├── Helpers/               ← Utility classes (CurrencyHelper)
└── Common/
    ├── Models/            ← Shared DTOs and value objects
    ├── Constants/         ← Application-wide constants
    └── NamespaceCompat.cs ← Type-forwarding aliases for backward compatibility
```

---

### 3.4 Presentation (`Presentation/`)

HTTP-facing C# code. Controllers, action filters, view components, and view models.

```
Presentation/
├── Controllers/           ← Storefront MVC controllers + API controllers
│   └── Api/               ← REST API controllers
├── Areas/
│   └── Admin/
│       └── Controllers/   ← Admin panel controllers
├── Filters/               ← MVC action filters (SiteStatusFilter, etc.)
├── ViewComponents/        ← Razor view components
└── ViewModels/
    ├── Storefront/        ← Storefront view models
    └── Admin/             ← Admin panel view models
```

---

### 3.5 Views & Static Assets (Project Root)

Razor views and `wwwroot/` live at the project root — this is **required by ASP.NET Core conventions** for view discovery, `~/` paths, and precompilation.

```
Views/                     ← Storefront Razor views
├── Shared/                ← Layouts, partials (_Layout.cshtml, _Header.cshtml, etc.)
├── Home/
├── Products/
├── Cart/
├── Offers/
└── ...

Areas/Admin/Views/         ← Admin area Razor views
├── Shared/                ← Admin layouts and partials
├── Dashboard/
├── Products/
├── Orders/
└── ...

wwwroot/
├── css/
│   ├── pages/             ← Page-specific CSS
│   └── components/        ← Shared component CSS
├── js/
│   ├── pages/             ← Page-specific JS
│   └── shared/            ← Shared JS utilities
└── images/
```

---

## 4. Key Files at Root

| File                 | Purpose                                                  |
|----------------------|----------------------------------------------------------|
| `Program.cs`         | Application entry point, DI registration, middleware     |
| `GlobalUsings.cs`    | Centralized `global using` directives                    |
| `AlAmwaj.csproj`     | Project file (target: `net9.0`)                          |
| `AlAmwaj.sln`        | Solution file (clean reference to AlAmwaj.csproj)        |
| `Dockerfile`         | Container build (output: `AlAmwaj.dll`)                  |
| `.dockerignore`      | Docker build context exclusions                          |
| `render.yaml`        | Render Cloud PaaS infrastructure configuration           |
| `AGENTS.md`          | AI agent behavioral rules and repository guardrails      |
| `README.md`          | Main project documentation and overview                  |

---

## 5. Fail-Closed Capability Architecture & Enforcement

Al-Amwaj operates under a strict **Fail-Closed Capability Model** synchronized with ControlPanel (`SiteId: 3`):

### 5.1 Capability Catalog & Modules
- `M01_CATALOG`: Product browsing, category tree, search, and details.
- `M02_CART`: Local storage cart management and item modifications.
- `M03_CHECKOUT`: Order finalization and WhatsApp message dispatch.
- `M04_PAYMENTS`: Direct payment channels (if enabled).
- `M05_OFFERS`: Promotions, banners, discount calculations, and offers page.
- `M06_NOTIFICATIONS`: Customer alerts and system broadcasts.
- `M07_REVIEWS`: Customer ratings and feedback collection.
- `M08_ANALYTICS`: Visit tracking and sales reporting.

### 5.2 Fail-Closed Cascading Rules
- If the store lifecycle transitions to `Expired` or `Disabled`, the capability engine cascades to inactive state for commercial modules.
- When `M05_OFFERS` is disabled, the `/offers` endpoint returns `404 Not Found` or clean fallback, discount calculation engines bypass discounts, and banner components are omitted from Razor rendering.
- In-memory caching ensures sub-millisecond capability lookups with automatic invalidation upon Webhook event arrival or periodic background reconciliation.

---

## 6. Tests (Local Only)

The automated test suite resides in `tests/` and is strictly **local-only** (excluded from remote Git repository):
```
tests/
└── AlAmwaj.Capabilities.Tests/   ← 121 xUnit tests covering capabilities,
                                     promotions, reconciliation, and views
```

Run tests locally via the project file:
```bash
dotnet test tests/AlAmwaj.Capabilities.Tests/AlAmwaj.Capabilities.Tests.csproj
```

---

## 7. Developer Guide: Adding a New Feature

1. **Entity / interface** → `Core/Entities/` or `Core/Interfaces/`
2. **Database access** → `Infrastructure/Persistence/` or `Infrastructure/External/`
3. **Business logic** → `Application/Services/`
4. **Controller + ViewModel** → `Presentation/Controllers/` + `Presentation/ViewModels/`
5. **Razor view** → `Views/{ControllerName}/` or `Areas/Admin/Views/{ControllerName}/`
6. **CSS / JS** → `wwwroot/css/pages/` + `wwwroot/js/pages/` (one file per page)

### Naming Conventions

- **Namespaces mirror folder paths:** `AlAmwaj.Core.Entities`, `AlAmwaj.Application.Services`, etc.
- **View models:** suffixed with `ViewModel` or `VM` (e.g., `ProductDetailsViewModel`)
- **Services:** suffixed with `Service` (e.g., `CartService`)
- **Filters:** suffixed with `Filter` (e.g., `SiteStatusFilter`)

---

## 8. Deployment & Cloud Architecture

The project deploys via Docker on Render. The `Dockerfile` builds from the project root and produces `AlAmwaj.dll`:

```dockerfile
ENTRYPOINT ["dotnet", "AlAmwaj.dll"]
```

For complete deployment specifications, environment variable mappings, and Render IaC details, see [`docs/deployment.md`](deployment.md).
