# AGENTS.md — Al-Amwaj (محلات الأمواج)

This file is the AI agent's "README." Read it at the start of every work session on this project, before making any change.

---

## 1. Project Overview

An e-commerce website for fishing and marine equipment — catalog-only ordering (no customer accounts, no online payment). Orders are finalized via WhatsApp. A simple admin panel (CRUD for products and categories) with admin-only login. The site is fully Arabic (RTL).

## 2. Stack (fixed — do not change without an explicit request)

- ASP.NET Core MVC (.cshtml / Razor Views)
- Tailwind CSS **only** — no Bootstrap, no other CSS framework
- Vanilla JavaScript — no React/Vue/jQuery or any additional framework
- PostgreSQL

Binding visual reference: **`DESIGN-SYSTEM.md`** — read it before any UI-related work (colors, fonts, spacing, components). Do not duplicate its decisions here; in case of conflict, `DESIGN-SYSTEM.md` is the tiebreaker.

## 3. Boundaries — Scope of Authority

**Default:** you work on the presentation layer only: `Views/`, `wwwroot/css/`, `wwwroot/js/`.

**Do NOT touch without an explicit user request:**
- `Models/`
- `Migrations/`
- `Data/` (DbContext and anything database-related)
- `Controllers/` business logic (the actions and rules inside them)

**One allowed exception:** if a View-level task is impossible to complete without a small Controller change (e.g., the View needs data the Controller currently doesn't pass), the change is allowed — **on the condition that:**
1. The change is the minimum necessary (passing missing data, not refactoring).
2. You explicitly and clearly report it after the fact: which Controller file was changed, exactly what changed, and why it was necessary. Never a silent edit.

## 4. Separation of Concerns — Mandatory

- **No** inline `<style>` or `<script>` inside any `.cshtml` file.
- Every page has its own separate CSS file and its own separate JS file:
  - `wwwroot/css/pages/{page-name}.css`
  - `wwwroot/js/pages/{page-name}.js`
- Shared components (Header, Footer, button styles) live in shared files separate from page files (e.g. `wwwroot/css/components/`) — never duplicated inside every page.
- Every View links its files via `<link>` / `<script src>` only — no embedded CSS/JS under any circumstance.
- Goal: every file stays small and focused on one responsibility — no giant files that mix everything together.

## 5. "Less Is Better" Principle (Ponytail Principle)

Before adding any library, framework, or dependency, first confirm:
1. Does this already exist in the project?
2. Does native HTML/CSS/JS already cover it? (e.g. `<input type="date">` instead of a full date-picker library)
3. Do not create an abstraction or wrapper for a single one-off use.

Do not add a new dependency (npm package, CDN script) without confirming it's genuinely necessary and telling the user what was added and why.

## 6. RTL / Arabic — Non-negotiable

- `<html lang="ar" dir="rtl">` on every page
- **Cairo font only** (a second font was dropped for performance reasons — see `DESIGN-SYSTEM.md`)
- Use Tailwind logical properties (`start`/`end`, `ps-`/`pe-`) — **never** explicit `left`/`right` in directional classes
- Directional icons (arrows) must be mirrored for RTL

## 7. When in Doubt

If this file conflicts with a direct request from the user in the current conversation, **the user's current request wins** — but flag the conflict first instead of silently proceeding.
