# PROJECT-PLAN.md — Al-Amwaj (محلات الأمواج)

Sequential build plan for the AI coding agent. Follow the phases in order. Do not start a phase until the previous one is confirmed by the user. Each phase lists an acceptance criterion — stop and report when it's met, don't silently continue to the next phase.

Read `AGENTS.md` and `DESIGN-SYSTEM.md` before starting Phase 0.

---

## Phase 0 — Audit & Cleanup (destructive — confirm before deleting)

**Goal:** remove the old, unwanted Views/Layout implementation before building the new one.

1. List every file currently under `Views/Shared/_Layout.cshtml` and any other existing layout/partial files, plus any page-specific `<style>`/`<script>` blocks found inline in existing `.cshtml` files.
2. Present this list to the user and wait for explicit confirmation before deleting anything.
3. After confirmation, delete the confirmed old files only. Do not touch `Models/`, `Migrations/`, `Data/`, or `Controllers/` during this cleanup (per `AGENTS.md` boundaries).

**Acceptance:** old Views/Layout files are removed; project builds (even with a blank layout) without runtime errors.

---

## Phase 1 — Base Layout

**Goal:** a new `_Layout.cshtml` that sets the non-negotiable page shell.

- `<html lang="ar" dir="rtl">`
- Loads Tailwind CSS build output + Cairo font (`font-display: swap`)
- `@RenderBody()` placeholder, plus `@RenderSection("PageStyles", required: false)` and `@RenderSection("PageScripts", required: false)` so each page can attach its own separate CSS/JS files (per `AGENTS.md` §4 — no inline styles/scripts)

**Acceptance:** a blank page using this layout renders correctly in RTL with Cairo loading.

---

## Phase 2 — Header (shared partial)

**Goal:** `_Header.cshtml` partial per `DESIGN-SYSTEM.md` §12 — sticky, logo + search + cart icon with counter, RTL logical positioning (`start`/`end`).

**Acceptance:** header renders identically and correctly on mobile and desktop; touch targets ≥ 44×44px; keyboard focus visible on search input and cart button.

---

## Phase 3 — Homepage: Hero + Category Chips

**Goal:** build the Hero section and the 4-item category chip row, per `DESIGN-SYSTEM.md` §12 items 2-3.

**Acceptance:** Hero badge, heading, and both CTAs render; chips scroll horizontally on mobile; all colors/type match `DESIGN-SYSTEM.md` §2-3 exactly (no substituted colors).

---

## Phase 4 — Homepage: Product Grid

**Goal:** repeatable Product Card component + responsive grid (1 → 2 → 3-4 columns).

**Acceptance:** grid reflows correctly at each breakpoint; each card has all 4 interactive states (default/hover/active/disabled) on its "Add to Order" button; images use the WebP + lazy-loading spec from `DESIGN-SYSTEM.md` §9.

---

## Phase 5 — Homepage: Trust Banner + Features + Footer

**Goal:** remaining homepage sections per `DESIGN-SYSTEM.md` §12 items 5-7.

**Acceptance:** full homepage assembled top to bottom matches the Phase 1-5 sections in the correct order; page passes a basic Lighthouse accessibility check.

---

## Phase 6 — Cart Interactions (Vanilla JS)

**Goal:** localStorage-based cart logic, Add-to-Cart micro-interaction (button morph + Toast), cart Drawer/Bottom Sheet, WhatsApp payload generation.

**Acceptance:** adding a product updates the counter and shows the Toast (per `DESIGN-SYSTEM.md` §7) without opening the Drawer; the Drawer/Bottom Sheet opens correctly per breakpoint; clicking checkout builds a correctly formatted `wa.me` link with the itemized order.

---

## Phase 7 — Category & Product Detail Pages

**Goal:** category listing page and single product detail page, reusing the Header/Footer/Product Card components from earlier phases (no duplication).

**Acceptance:** both pages use the same shared components; no new inline styles/scripts introduced.

---

## Phase 8 — Admin Pages

**Goal:** admin login, product CRUD, category CRUD, per `DESIGN-SYSTEM.md` §13.

**Acceptance:** admin routes require login; delete actions show the confirmation modal (focus trap + Escape key work); save actions show the success banner.

---

## Phase 9 — Accessibility & Performance Pass

**Goal:** final check against `DESIGN-SYSTEM.md` §10 (accessibility) and the media/font rules in §2 and §9.

**Acceptance:** contrast check passes on all CTA buttons; all images within size budget; only one font family loaded; no unused Tailwind classes shipped (purge config verified).
