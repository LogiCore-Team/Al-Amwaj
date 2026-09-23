# Al-Amwaj Project Handoff Report

## 1. Current project state

### Project purpose

Al-Amwaj (محلات الأمواج) is an Arabic, RTL e-commerce storefront for fishing and marine equipment. The intended customer experience is catalog and order-list based: customers do not create accounts and do not pay online. Orders are ultimately finalized through WhatsApp. A separate admin area provides authenticated product/category administration and other retained operational screens.

The public storefront is undergoing a full visual rebuild. The old public Views and layout were removed in Phase 0; the new public shell, Tailwind/Cairo foundation, and shared header were rebuilt in Phases 1 and 2. The redesign is not yet a complete storefront.

### Technology stack

| Area | Current/required technology |
|---|---|
| Server application | ASP.NET Core MVC, Razor `.cshtml`, target framework `net9.0` |
| Public styling | Tailwind CSS 3.4.17 |
| Public client behavior | Vanilla JavaScript only |
| Database | PostgreSQL through EF Core/Npgsql |
| Typography | Local Cairo variable font only for the redesigned public UI |
| Package/build tooling | npm scripts for Tailwind; .NET CLI for the application |

### Architectural constraints

- Default AI work is limited to `Views/`, `wwwroot/css/`, and `wwwroot/js/`.
- Do not modify `Models/`, `Migrations/`, `Data/`, or Controller business logic without an explicit request. A minimal Controller data-passing change is allowed only if a View task is otherwise impossible, and it must be reported.
- Use Razor, Tailwind, and Vanilla JavaScript only for new UI. Do not introduce Bootstrap, React, Vue, Angular, jQuery, another UI framework, a CDN, or a new dependency without explicit authorization.
- No inline `<style>` or `<script>` blocks in new `.cshtml` work. Page assets belong in separate page files; shared component assets belong in shared files.
- Every public page must remain Arabic RTL with `<html lang="ar" dir="rtl">`, Cairo, logical RTL utilities, visible keyboard focus, and at least 44×44 px mobile touch targets.
- Follow the phases in `PROJECT-PLAN.md` in order. Complete one phase, verify it, report it, and wait for approval.
- Do not commit or push unless the user explicitly requests it.

### Git state at handoff creation

| Item | Value |
|---|---|
| Current branch | `phase-1-base-layout` |
| Current HEAD | `38e56317cae1689d03fe51013822ca6e9c08876a` |
| HEAD subject | `feat: implement Phase 2 storefront header` |
| Latest completed phase | Phase 2 |
| Next planned phase | Phase 3 |

The tracked implementation is clean at HEAD. The working tree contains these intentionally untracked files:

- `AGENTS.md`
- `DESIGN-SYSTEM.md`
- `PROJECT-PLAN.md`
- `PROJECT-HANDOFF-REPORT.md` (this report)
- `wwwroot/images/WhatsApp Image 2026-09-07 at 11.13.44 AM (1).jpeg`

The first three are project reference documents. The JPEG is the preserved original Al-Amwaj logo source. None is part of the Phase 2 commit.

## 2. Source of truth

### `AGENTS.md`

The agent operating contract. It defines the fixed stack, presentation-layer boundary, separation-of-concerns rules, dependency restraint, Arabic/RTL requirements, and the narrow exception for an unavoidable minimal Controller change. Read it before every work session.

### `DESIGN-SYSTEM.md`

The binding visual and behavior specification. It defines the Al-Amwaj navy/blue palette, Cairo typography, spacing, radii, shadows, form and interaction states, accessibility requirements, image constraints, homepage blueprint, cart behavior, WhatsApp number, and admin component direction. It is the tiebreaker for UI decisions.

Material rules include:

- Public colors: white/surface `#F6F9FC`, navy `#0A2A50`, accent `#1B5FA8`, primary text `#1A1A1A`, secondary text `#6B7280`, and border `#E3E9EF`.
- WhatsApp CTA background must be `#15803D`; light `#25D366` is forbidden behind text.
- Cairo variable font is the sole new public font, with `font-display: swap`.
- Cards/inputs use 8 px radius; Drawer/Toast/Modal use 12 px; only badges may be pills.
- Interactive controls require hover, active, focus, and applicable disabled states; animation is limited to transform/opacity.
- Product media must be WebP, at most 600×600 and 80 KB, with lazy/async loading and a fallback.
- Customer orders are finalized only through WhatsApp number `967777050905` in code.

### `PROJECT-PLAN.md`

The sequential delivery plan and acceptance criteria. Phases 0–2 are complete. Phase 3 is next. No later phase should begin early, and approval is required between phases.

## 3. Completed phases overview

| Phase | Goal | Result | Commit |
|---|---|---|---|
| 0 — Audit & Cleanup | Audit and remove approved legacy public Views/layout | 30 old public View/layout files deleted; retained/uncertain and Admin files preserved | `c56b1280b7992b2b6d394d5b46f12e6727ea6eec` |
| 1 — Base Layout | Establish Arabic RTL Razor shell with Tailwind and Cairo | Tailwind pipeline, Cairo asset, base layout, ViewStart, and blank homepage created | `91fdaead0dbf78e959821c940054173993dba251` |
| 2 — Header | Add the reusable responsive public header | Sticky logo/search/cart header and optimized Al-Amwaj logo integrated | `38e56317cae1689d03fe51013822ca6e9c08876a` |

## 4. Phase 0 — Audit & Cleanup

### Goal and analysis

Phase 0 audited all public `Views/` files, old layouts/partials, and inline style/script content. Each file was classified as Delete or Keep/Unsure before any destructive work. A separate Admin-area audit was performed, but Admin deletions were not authorized.

The old customer-facing implementation represented the prior Yaqut perfume storefront, customer accounts, server-backed cart/checkout/order screens, and obsolete layout components. It conflicted with the new catalog-only Al-Amwaj design and was approved for complete removal rather than incremental restyling.

### Files removed

Exactly 30 files were deleted:

- Account: `Views/Account/Auth.cshtml`, `Blocked.cshtml`, `Profile.cshtml`, `RecoveryAccount.cshtml`, `ResetPassword.cshtml`.
- Cart/category/home: `Views/Cart/Index.cshtml`, `Views/Categories/Index.cshtml`, `Views/Home/Index.cshtml`.
- Orders: `Views/Orders/Checkout.cshtml`, `Confirmation.cshtml`, `Details.cshtml`, `Index.cshtml`, `_CheckoutAuthModal.cshtml`, `_CustomerInventoryConflict.cshtml`, `_OrderSuccessModal.cshtml`, `_PaymentMethodCard.cshtml`, `_PostOrderWhatsApp.cshtml`.
- Products: `Views/Products/Details.cshtml`, `Views/Products/Index.cshtml`.
- Shared: `Views/Shared/_AuthLayout.cshtml`, `_CartDrawer.cshtml`, `_FreeShipping.cshtml`, `_Layout.cshtml`, `_Layout.cshtml.css`, `_PageHeader.cshtml`, `_ProductCard.cshtml`, `_StorefrontFooter.cshtml`, `_StorefrontHeader.cshtml`, `_StorefrontPromise.cshtml`.
- Root View configuration: `Views/_ViewStart.cshtml`.

### Intentionally preserved

- `Views/_ViewImports.cshtml` and framework/error/support Views that were not approved for deletion.
- `Views/DirectiveDevClose/*` operational Views.
- `Views/Shared/_RecentlyViewedCard.cshtml`, `_ValidationScriptsPartial.cshtml`, `_YaqutOperationDialog.cshtml`, `Components/CartBadge/Default.cshtml`, and `Error.cshtml`, because they were still referenced or their future disposition was unclear.
- All `Areas/Admin/Views/**` files, including product/category CRUD, `_AdminLayout.cshtml`, and Admin operational views. The Admin audit was list-only.
- Legacy CSS, JavaScript, images, backend, database, models, services, and Controllers. Phase 0 authorization covered only the approved View deletions.

### Verification and checkpoint

- The expected 30 deletions were isolated from unrelated untracked reference files.
- `dotnet build AlAmwaj.sln --no-restore` was run successfully before the checkpoint.
- Branch created for this checkpoint: `phase-0-audit-cleanup`.
- Commit: `c56b1280b7992b2b6d394d5b46f12e6727ea6eec` — `chore: remove legacy Phase 0 views`.
- No push was performed.

## 5. Phase 1 — Base Layout

### Goal and prerequisite analysis

Phase 1 needed a minimal Razor page shell with Arabic RTL, compiled Tailwind output, Cairo, `RenderBody`, and optional page-style/page-script sections. A prerequisite audit found no Tailwind/package pipeline and no Cairo asset, so the user explicitly authorized the required frontend foundation.

### Implementation

- `package.json` and `package-lock.json`: local Tailwind 3.4.17 and `build:css`/`watch:css` scripts.
- `tailwind.config.js`: scans `./**/*.cshtml` and maps `font-sans` to Cairo.
- `wwwroot/css/tailwind.input.css`: Tailwind layers plus local Cairo variable `@font-face`, weights 200–1000, and `font-display: swap`.
- `wwwroot/css/tailwind.css`: generated, minified Tailwind output.
- `wwwroot/fonts/cairo-variable.ttf` and `wwwroot/fonts/LICENSE-Cairo.txt`: local font and license.
- `Views/Shared/_Layout.cshtml`: `lang="ar"`, `dir="rtl"`, responsive viewport, title, Tailwind output, Cairo body class, `@RenderBody()`, optional `PageStyles`, and optional `PageScripts`.
- `Views/_ViewStart.cshtml`: selects `_Layout` for public Views.
- `Views/Home/Index.cshtml`: deliberately blank homepage placeholder with only the Arabic page title.
- `.gitignore`: added `node_modules/`.

No Header, Hero, products, cart interaction, Footer, or Admin redesign was included.

### Verification and checkpoint

- `npm run build:css` succeeded; it emitted the known outdated `caniuse-lite` notice, which was intentionally not updated.
- `dotnet build AlAmwaj.sln --no-restore` succeeded with zero errors.
- The layout was checked for Arabic RTL, Cairo loading, Tailwind output, `RenderBody`, and optional sections.
- Commit: `91fdaead0dbf78e959821c940054173993dba251` — `feat: establish Phase 1 base layout`.
- The commit contains 11 files. No push was performed.

## 6. Phase 2 — Base Storefront Header

### Goal and analysis

Phase 2 required the first reusable public component: a sticky header containing the new Al-Amwaj logo, native product search, and a cart icon/counter. The analysis inspected current assets, the deleted historical storefront header, retained legacy CSS/JS, and the existing server CartBadge ViewComponent.

The old header and Yaqut styles were rejected because they belonged to the discarded storefront. The server CartBadge was not reused because the approved future cart architecture is browser `localStorage` in Phase 6.

### Implementation

- Created `Views/Shared/_Header.cshtml` with semantic `<header>` and native inline SVG search/cart icons.
- Inserted `<partial name="_Header" />` immediately before `<main>` in `Views/Shared/_Layout.cshtml`.
- Desktop/tablet order is logical start cart, flexible central search, logical end logo.
- Mobile uses cart and logo on the first row and full-width search on the second row.
- The search is a native GET form targeting `Products/Index` with query field `search`. The existing `ProductsController.Index(ProductsCatalogRequest, ...)` route and `Search` model property were not changed. The corresponding public Products View remains deleted and is not rebuilt yet.
- The cart is an enabled structural button only. It starts at zero, includes screen-reader count text, uses `<bdi>` for the number, and exposes a future `99+` visual-cap data value.
- Controls use navy/accent colors, 8 px radii, visible accent focus rings, hover/active/applicable disabled classes, and at least 44×44 px targets.
- No Header JavaScript was added. No server CartBadge, `CartService`, `GuestCartService`, legacy drawer, `localStorage`, Toast, persistence, or WhatsApp behavior is connected.

### Logo

- Preserved original source: `wwwroot/images/WhatsApp Image 2026-09-07 at 11.13.44 AM (1).jpeg`.
- The source remains untracked and unchanged: JPEG, 720×1280, 65,282 bytes, SHA-256 `D3E5D48F23654B3FD45CCCD7EB9EFCDD83110AF7885872F2684064CF56C624B6`.
- Created committed derivative: `wwwroot/images/al-amwaj-logo.webp`.
- Derivative properties: WebP, 600×600, 40,154 bytes. Excess white vertical padding was cropped without generative artwork changes.
- The new public header references only the WebP derivative; it does not reference a Yaqut logo.

### Legacy assets and deferrals

Legacy Yaqut assets were not deleted during Phase 2. Several are still used by `_AdminLayout`, QuickSales, Admin product/category views, the legacy manifest, retained components, or retained CSS/JS. Unreferenced files were also left in place because Phase 2 prohibited asset deletion and their cleanup requires a separate explicit audit/authorization.

### Verification and checkpoint

- `npm run build:css` succeeded and regenerated `wwwroot/css/tailwind.css`; generated output contains the header utilities.
- The known outdated `caniuse-lite` notice remained and was not changed.
- `dotnet build AlAmwaj.sln --no-restore` succeeded with zero errors and three pre-existing warnings.
- Static checks confirmed the partial is before `<main>`, no inline style/script was introduced, no dependency/CDN was added, the image is valid WebP within media limits, the source hash remained unchanged, and only presentation files changed.
- No suitable existing local browser/UI test command was found, so no new browser dependency was introduced.
- Commit: `38e56317cae1689d03fe51013822ca6e9c08876a` — `feat: implement Phase 2 storefront header`.
- The commit contains four files: new `_Header.cshtml`, modified `_Layout.cshtml`, regenerated `tailwind.css`, and new `al-amwaj-logo.webp`.
- Commit was made on `phase-1-base-layout`; no separate Phase 2 branch was created and no push was performed.

## 7. Current asset situation

| Asset path | Type | Current purpose/usage | State | Remove now? | Notes |
|---|---|---|---|---|---|
| `wwwroot/images/al-amwaj-logo.webp` | WebP, 600×600, 40,154 B | New public header logo | New, active, tracked | No | Design-system compliant Phase 2 derivative |
| `wwwroot/images/WhatsApp Image 2026-09-07 at 11.13.44 AM (1).jpeg` | JPEG, 720×1280, 65,282 B | Original source for the new logo | New source, untracked | No | Preserve unchanged; header does not load it |
| `wwwroot/images/yaqut-logo.png` | JPEG content, 1024×1024 | Admin branding, Admin/QuickSales fallback, manifest icon | Legacy, active | No | Despite `.png` extension, detected content is JPEG |
| `wwwroot/images/logo.png` | JPEG content, 1024×1024 | No current reference found | Legacy, inactive duplicate | Not in the current phase | Byte-identical to `yaqut-logo.png`; deletion needs explicit approval |
| `wwwroot/images/yagot.png` | PNG, 1125×1824 | No current reference found | Legacy, inactive | Not in the current phase | Oversized perfume-era mark; deletion deferred |
| `wwwroot/images/شعار ياقوت.svg` | SVG, declared 2500×2500 | Admin favicon | Legacy, active | No | Loaded by `_AdminLayout.cshtml` |
| `wwwroot/images/شعار ياقوت 2.svg` | SVG, declared 2500×2500 | No current reference found | Legacy, inactive duplicate | Not in the current phase | Byte-identical to `شعار ياقوت.svg`; deletion deferred |
| `wwwroot/images/favicon.svg` | SVG | No current explicit reference found | Legacy, inactive/uncertain | Not yet | Old Yaqut-era favicon; disposition not approved |
| `wwwroot/favicon.ico` | ICO, 5,430 B | Conventional favicon path; referenced by security/path handling | Legacy/uncertain | Not yet | No layout link found, but browsers may request it implicitly |
| `wwwroot/images/home/perfume-hero-golden-v1.png` | PNG, 1672×941, 2.35 MB | No current reference found | Legacy, inactive | Not in the current phase | Perfume-era hero; deletion deferred |
| `wwwroot/images/jkjhاطار_-removebg-preview2.svg` | SVG, 166×175 | No current reference found | Legacy/unclear | Not yet | Purpose remains unclear; requires confirmation |
| `wwwroot/images/placeholder-product.svg` | SVG, 800×600 | Admin product/category fallback, retained recently-viewed card, legacy CSS/JS | Legacy, active | No | Does not yet meet the new public WebP placeholder direction |
| `wwwroot/uploads/receipts/receipt_*.png` | PNG runtime receipts | Operational receipt data | Existing, active/operational | No | Data-like uploads; never treat as redesign cleanup assets |
| `wwwroot/fonts/cairo-variable.ttf` | Variable TTF | New public UI font | New, active | No | Loaded by Tailwind input with `font-display: swap` |
| `wwwroot/fonts/font-delivery.css` and Tajawal/Cormorant/Bootstrap-icon fonts | CSS/font files | Retained legacy/Admin/DirectiveDevClose presentation | Legacy, partly active | No | New public layout does not load them; Admin/operational Views still do |
| `wwwroot/site.webmanifest` | Web manifest | Loaded by Admin layout | Legacy, active | No | Still identifies Yaqoot and references `yaqut-logo.png`; not changed in Phase 2 |

## 8. Current architecture and implementation state

### Public Views

- `Views/Home/Index.cshtml` exists only as a title-setting placeholder. It has no Hero, categories, product grid, trust banner, features, or Footer.
- `Views/Products/Index.cshtml`, `Views/Products/Details.cshtml`, and `Views/Categories/Index.cshtml` were deleted in Phase 0 and have not been rebuilt.
- `Views/_ViewImports.cshtml` remains from the original project.
- Retained operational/support Views include `DirectiveDevClose/*`, `Shared/Error.cshtml`, `_RecentlyViewedCard.cshtml`, `_ValidationScriptsPartial.cshtml`, `_YaqutOperationDialog.cshtml`, and the old CartBadge component View. They were not redesigned in Phases 1–2.
- Admin Views under `Areas/Admin/Views/**` remain the pre-redesign implementation and are reserved for Phase 8 unless specifically authorized earlier.

### Shared public layout

`Views/Shared/_Layout.cshtml` is the active public shell. It declares Arabic RTL, loads only generated Tailwind CSS, renders optional `PageStyles`, includes `_Header`, renders `@RenderBody()`, and renders optional `PageScripts`. It does not load legacy public CSS or JavaScript.

### Header

`Views/Shared/_Header.cshtml` is the only completed new shared storefront component. It is sticky and responsive, and contains the active logo, search form, and structural cart control. It has no associated JavaScript and no live cart behavior.

### Tailwind and fonts

- `tailwind.config.js` scans all `.cshtml` files with `./**/*.cshtml` and sets Cairo as `font-sans`.
- `wwwroot/css/tailwind.input.css` is the source; `wwwroot/css/tailwind.css` is generated output.
- Use `npm run build:css` after changing Tailwind classes.
- There is no `.csproj` frontend-build integration; the npm command is run explicitly.
- New public UI must not load retained Tajawal, Cormorant Garamond, Bootstrap icon, or old Yaqut theme assets.

### JavaScript

No new public redesign JavaScript has been implemented. The active public layout loads no JavaScript. Numerous legacy scripts remain under `wwwroot/js/`, including `layout.js`, `cart-drawer.js`, old home/product/order/cart scripts, and `yaqut-main.js`; they are not loaded by the new public layout and must not be reused for the new cart/header. Admin layouts still load retained Admin/legacy scripts.

### Images/assets

The new header uses only `al-amwaj-logo.webp`. The original source JPEG is retained untracked. Legacy Yaqut, perfume, placeholder, font, manifest, and receipt assets remain for active Admin/operational dependencies or pending explicit cleanup decisions.

### Public Controllers

- `HomeController.Index(int? categoryId)` still prepares the existing homepage ViewModel and returns `Views/Home/Index.cshtml`; the placeholder currently does not render that data.
- `ProductsController.Index(ProductsCatalogRequest, CancellationToken)` still supports catalog filtering/search, including `ProductsCatalogRequest.Search`, and is the Header search target. Its `Index` View is currently absent pending later rebuild work.
- `ProductsController.Details(int)` and `CategoriesController.Index()` still exist, but their public Views are absent after Phase 0.
- `CartController` and the server-backed `CartBadgeViewComponent` still exist in backend code, but the redesigned Header intentionally does not invoke them. Phase 6 specifies a separate browser `localStorage` cart experience.
- No Controllers, Models, Data, Migrations, services, or Admin code were modified in Phases 0–2.

### Legacy/Admin implementation note

The repository still contains Bootstrap, jQuery, old Yaqut styles, old fonts, and some inline code in retained Admin/operational Views. These predate the new public design and are not evidence that those technologies are allowed in new work. Do not broaden a public phase into Admin or legacy cleanup; handle the Admin redesign in Phase 8 or under separate explicit authorization.

## 9. Deferred work

| Phase | Status | Required result |
|---|---|---|
| 3 — Homepage: Hero + Category Chips | Next; not started | Hero badge/heading, browse and WhatsApp CTAs, and four horizontally scrollable mobile category chips using exact design-system colors/type |
| 4 — Homepage: Product Grid | Not started | Reusable product card and responsive 1→2→3–4 column grid, full control states, compliant WebP/lazy images |
| 5 — Homepage: Trust Banner + Features + Footer | Not started | Assemble remaining homepage sections and pass a basic Lighthouse accessibility check |
| 6 — Cart Interactions | Not started | Vanilla JS `localStorage` cart, add-button morph, accessible Toast, counter update, adaptive drawer/bottom sheet, WhatsApp payload |
| 7 — Category & Product Detail Pages | Not started | Rebuild listing/detail Views while reusing shared components |
| 8 — Admin Pages | Not started | Redesign/admin auth and CRUD, accessible delete modal, save-success banner |
| 9 — Accessibility & Performance Pass | Not started | Contrast, media/font limits, focus/accessibility, and Tailwind purge verification |

Do not implement Phase 6 behavior while working on Phases 3–5. Do not clean up or redesign Admin during public storefront phases.

## 10. Known warnings and technical notes

A forced `dotnet build AlAmwaj.sln --no-restore --no-incremental` after Phase 2 succeeded with **3 warnings and 0 errors**:

1. `Program.cs:470` — `warning CS8602: Dereference of a possibly null reference.`
2. `Areas/Admin/Controllers/QuickSalesController.cs:1607` — `warning CS8601: Possible null reference assignment.`
3. `Services/SmtpPasswordResetEmailSender.cs:251` — `warning CA2017: Number of parameters supplied in the logging message template do not match the number of named placeholders.`

These warnings were **not introduced by Phase 2**. Each affected source file is byte-identical to the Phase 1 checkpoint (`91fdaead0dbf78e959821c940054173993dba251`), and Git attributes the warning lines to the earlier initial commit. Phase 2 modified no C# or build-configuration files.

Additional notes:

- The SDK prints `NETSDK1057` because the installed .NET SDK is a preview; that line is informational, not one of the three warnings.
- An ordinary incremental build may show zero warnings when compilation is already up to date; use `--no-incremental` when explicitly re-verifying compiler warnings.
- Tailwind reports an outdated `caniuse-lite` notice. It was deliberately not updated because dependency maintenance was outside the phase scope.

## 11. Next recommended step

The next step is **Phase 3 — Homepage: Hero + Category Chips**. First perform a scoped analysis against `AGENTS.md`, `DESIGN-SYSTEM.md`, and `PROJECT-PLAN.md`. The phase should then add only the homepage Hero and four quick-category chips. Its acceptance criterion is that the Hero badge, heading, both CTAs, and chips render with exact design-system colors/type, with horizontal chip scrolling on mobile. Do not begin the product grid, remaining homepage sections, cart behavior, or Admin redesign during Phase 3.

## Prompt for Claude

Read `PROJECT-HANDOFF-REPORT.md`, then read `AGENTS.md`, `DESIGN-SYSTEM.md`, and `PROJECT-PLAN.md` as the source of truth. Understand Phases 0–2 and do not repeat them. Continue only from the next unfinished phase, starting with analysis before implementation. Stay within the presentation/UI scope; do not change backend, Admin, or unrelated files unless the current phase explicitly requires it. Avoid scope creep, report every change and reason, verify the result, complete only one phase, then stop for approval. Never commit or push unless explicitly instructed.
