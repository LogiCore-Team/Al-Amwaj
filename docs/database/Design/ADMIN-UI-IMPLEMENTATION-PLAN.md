# Admin UI Implementation Plan

**Mode:** analysis and planning only. This document does not implement Admin UI, backend, domain, database, configuration, dependency, or Git changes.  
**Baseline date:** 2026-09-19.  
**Authoritative inputs:** `AGENTS.md`, `DESIGN-SYSTEM.md`, `PROJECT-PLAN.md`, `ADMIN-AUTHENTICATION-AUDIT.md`, `ADMIN-AUTHENTICATION-BOUNDARY-IMPLEMENTATION.md`, `ADMIN-UI-AUDIT-DESIGN.md`, and the current repository source.  
**Approved current client scope:** Authentication, conditional Dashboard, Products, Categories, Audit Log, and Logout. Orders, Quick Sales/POS, Settings, Users, and other capability-controlled modules are retained.

## 1. Executive Summary

The Admin rebuild must proceed through two parallel but isolated tracks:

1. A presentation track that creates a Tailwind/Cairo/RTL Al-Amwaj shell and migrates Authentication, Categories, Products, Audit Log, and the conditional Dashboard.
2. A prerequisite backend track that lands the already-approved V1 Product Contract and AuditEntry/deletion design before dependent Product and Audit UI is bound to it.

The current shared Admin layout cannot be replaced in-place as the first change. Orders, Quick Sales, Settings, Users, Product trash, and their scripts still depend on Bootstrap, Bootstrap Icons, Yaqut global styles, jQuery-adjacent behavior, or legacy dialog infrastructure. The approved low-risk boundary is therefore:

- preserve the current shell as `_LegacyAdminLayout.cshtml` for retained legacy modules;
- route retained legacy views explicitly to that layout;
- rebuild `_AdminLayout.cshtml` as the clean Al-Amwaj shell for the approved current scope;
- remove legacy dependencies only from the new shell, not from files still consumed by the legacy shell.

Implementation is divided into 16 independently verifiable steps. Categories and authentication presentation can progress after the shell/primitives are ready. Product list/editor, deletion/Undo, and Audit Log must stop at their contract gates until the approved Product/Audit artifacts exist in the checked-out source. No UI layer may invent field names, persistence semantics, event types, capability codes, or database behavior.

Three unresolved decisions remain and are listed in section 19:

- `OPEN DECISION OD-01`: exact viewport-to-server page-size behavior;
- `OPEN DECISION OD-02`: `/Admin` landing priority when Dashboard is disabled;
- `OPEN DECISION OD-03`: Control Panel capability code governing Audit Log.

These decisions block only their dependent portions; they do not justify changing the approved authentication or product/domain rules.

## 2. Current State

### 2.1 Authentication boundary

The completed boundary already provides:

- Admin/Developer-only `/Admin` access;
- distinct login and forbidden behavior;
- phone/password sign-in and request-driven Remember Me;
- session cookie when unchecked and absolute seven-day remembered cookie when checked;
- POST-only Logout with antiforgery;
- local ReturnUrl enforcement;
- privileged access to the Admin surface during public-site restriction states;
- role/block/credential revalidation.

The UI plan must preserve this behavior. Authentication is presentation-only in this workflow; `Program.cs`, authentication cookie behavior, `AccountController` security logic, role semantics, and identity persistence are not redesign targets.

### 2.2 Current Admin presentation

The Admin Area has one shared `_AdminLayout.cshtml`, one pager partial, and a global Yaqut operation-dialog partial. The layout loads:

- `font-delivery.css` with Cairo, Tajawal, Cormorant Garamond, and Bootstrap Icons;
- Bootstrap RTL CSS and Bootstrap JavaScript;
- `yaqut-theme.css` and Yaqut branding/assets;
- `admin/layout.css`, `yaqut-main.js`, `admin/ajax-response.js`, `admin/layout.js`, and unrelated `checkout-draft-storage.js`;
- inline theme initialization and one inline modal style.

Products and Categories use large legacy page stylesheets. Product Create/Edit load `_ValidationScriptsPartial.cshtml` (jQuery, jQuery Validation, and jQuery Unobtrusive Validation). Category Index has its own delete modal and `category-delete.js`. Several retained modules contain inline CSS/JavaScript or Bootstrap-specific markup.

### 2.3 Current controller/data capability

| Area | Current source capability | Gap against target |
|---|---|---|
| Product list | GET search, server paging, primary legacy `Imageurl`, one `Price`, stock, category, brand, inferred active/archive state | No YER/SAR pair, explicit Active, ordered images, approved delete eligibility, or Undo |
| Product Create/Edit | Name/category/description/brand, one image, one price, stock unit/volume, retail-size rows, separate stock adjustment | No V1 multi-image/dual-price/explicit-active input contract |
| Product deletion | POST replaces image with sentinel and sets stock to zero | Does not block Order/Sale references, snapshot, restore images, provide 24-hour Undo, retain terminal state 30 days, or emit approved audit entries |
| Categories | List, paging, product count, optional description/image, Create/Edit/Delete | Target prohibits deletion; no search contract exists |
| Audit Log | No model, context mapping, service, controller, capability, route, or view found | Approved AuditEntry prerequisite is not present in this checkout |
| Dashboard | Existing view model/controller and `STORE_DASHBOARD` capability | Legacy visual layer; fallback behavior when disabled is unresolved |

The repository contains no checked-in V1 Product Contract artifact, `ProductImage`, deletion snapshot, `AuditEntry`, Undo action, dual-currency fields, or explicit Product Active field. The current request states that those domain/database rules are approved, so implementation must consume the approved artifact when it is supplied or landed; it must not recreate it from this plan.

### 2.4 Current routes to preserve

- Authentication: `GET /Account/Auth`, `POST /Account/Login`, `GET /Account/Forbidden`, `POST /Account/Logout`.
- Products: Index, Create GET/POST, Edit GET/POST, AdjustStock POST, Delete POST, trash, RefreshBestSellers POST.
- Categories: Index, Create GET/POST, Edit GET/POST, Delete POST.
- Dashboard: Index and TriggerManualSync POST.
- Retained legacy modules keep all existing routes and capability checks.

Route names should remain stable where the approved V1 contract does not explicitly replace them. New eligibility, Undo, and Audit routes belong to the prerequisite backend phase and must use the approved contract names.

## 3. Target Admin UI Architecture

### 3.1 Layout boundary

```text
Areas/Admin/Views
├── Shared
│   ├── _AdminLayout.cshtml          clean Tailwind/Cairo shell
│   ├── _LegacyAdminLayout.cshtml    preserved current shell
│   ├── _AdminSidebar.cshtml
│   ├── _AdminTopbar.cshtml
│   ├── _AdminPageHeader.cshtml
│   ├── _AdminFeedback.cshtml
│   ├── _AdminDeleteDialog.cshtml
│   ├── _AdminEmptyState.cshtml
│   └── _AdminPager.cshtml
├── Products                         new shell except retained trash
├── Categories                       new shell
├── AuditLog                         new shell after contract gate
├── Dashboard                        new shell when enabled
├── Orders                           explicit legacy layout
├── QuickSales                       explicit legacy layout
├── Settings                         explicit legacy layout
└── Users                            explicit legacy layout
```

`_ViewStart.cshtml` continues to select `_AdminLayout` by default. Folder-level `_ViewStart.cshtml` files select `_LegacyAdminLayout` for Orders, QuickSales, Settings, and Users. `Products/trash.cshtml` explicitly selects the legacy layout until the approved deletion history/recovery UI replaces it or an authorized phase retires it.

### 3.2 New shell responsibilities

- `<html lang="ar" dir="rtl">`, Cairo through the existing Tailwind build, one skip link, and one semantic main region.
- Load only compiled Tailwind, shared Admin CSS, shared Admin JS, and page sections.
- Render capability-filtered sidebar, responsive top bar, identity display, and POST Logout.
- Do not load Bootstrap, Bootstrap Icons, Yaqut theme/assets/scripts, checkout storage, jQuery, or inline scripts/styles.
- Render shared feedback at the top of the content region.
- Preserve Admin/Developer boundary and server-side capability checks; client visibility is never authorization.

### 3.3 Navigation

Navigation items render from the existing `ICapabilityEvaluator`:

- Dashboard only with `STORE_DASHBOARD`.
- Products only with Product View.
- Categories only with Category View.
- Audit Log only with the capability selected by `OD-03` and present in the Control Panel contract.
- Future/retained modules only when enabled; they navigate to their legacy-layout screens until separately migrated.

The sidebar is persistent/collapsible on desktop and a logical-start modal drawer on smaller screens. It must trap focus while open, close on Escape/backdrop/close button, restore focus to the trigger, lock background scroll, and expose `aria-current="page"`.

### 3.4 Styling and behavior ownership

- Tailwind utility classes are primary.
- `wwwroot/css/components/admin-components.css` contains only genuinely shared Admin component rules that are impractical as repeated utility sets.
- `wwwroot/css/components/admin-shell.css` contains shell/drawer structure.
- Every migrated page links a focused file under `wwwroot/css/pages/` and `wwwroot/js/pages/` as required by `AGENTS.md`.
- Shared behaviors live under `wwwroot/js/components/` and initialize through `data-*` hooks.
- No inline CSS, inline JavaScript, jQuery, framework runtime, or generated executable strings.

## 4. Shared Components Plan

| Component | Responsibility and reuse | Razor/View structure | CSS | JS | Dependencies and accessibility |
|---|---|---|---|---|---|
| Admin layout | Document, assets, skip link, shell slots, feedback, content | `_AdminLayout.cshtml` | `components/admin-shell.css` | `components/admin-shell.js` | Tailwind/Cairo; RTL; semantic landmarks; no legacy assets |
| Sidebar/nav | Capability-filtered routes and active state | `_AdminSidebar.cshtml` | `admin-shell.css` | `admin-shell.js` | Server capability checks; `aria-current`; drawer trap/Escape/focus return |
| Top bar | Menu trigger, breadcrumb/title, identity menu, Logout | `_AdminTopbar.cshtml` | `admin-shell.css` | `admin-shell.js` | Logout POST + antiforgery; keyboard menu; 44px targets |
| Page header | Page title, supporting text, action slot | `_AdminPageHeader.cshtml` with a small typed view model or ViewData contract | `admin-components.css` | None | One page H1; action labels remain explicit |
| Buttons | Primary, secondary, danger, icon-only states | Native `<button>`/`<a>` patterns; no wrapper per button | `admin-components.css` plus Tailwind | Page/shared controller only | Default/hover/active/disabled/focus; icon-only Arabic label and tooltip |
| Inputs/selects | Label/control/help/error grouping | Native label + input/select/textarea; tag helpers retained | `admin-components.css` | Page JS only for enhancement | 44px mobile; visible labels; `aria-invalid`/`aria-describedby` |
| Validation summary/message | Server-authoritative errors and field links | Razor validation tag helpers with stable IDs | `admin-components.css` | `components/admin-validation.js` only for summary focus/pending state | `role="alert"`; focus summary after failed submit |
| Empty state | No data vs no filtered results | `_AdminEmptyState.cshtml` only after three real consumers share the structure | `admin-components.css` | None | Heading, guidance, one relevant action; status semantics when dynamically replaced |
| Loading/disabled | Prevent duplicate work and describe pending state | `data-admin-submit`, status text, disabled button | `admin-components.css` | `admin-validation.js` | Do not remove label; `aria-busy`; restore on failure |
| Success/error banner | Normalized post-redirect feedback and optional Undo | `_AdminFeedback.cshtml` | `admin-components.css` | `components/admin-feedback.js` | success `role=status`; error `role=alert`; dismissible; timer pauses on hover/focus if used |
| Delete modal | Product confirmation or blocked explanation | `_AdminDeleteDialog.cshtml`, one native `<dialog>` | `admin-components.css` | `components/admin-dialog.js` | Centered, backdrop blur, danger `#D93025`, initial Cancel focus, trap, Escape, return focus |
| Table | Light dividers and responsive labeled cards | Native table with `scope=col` and `data-label` | `admin-components.css` + page CSS | None | No cell boxes; mobile equivalent labels; logical alignment |
| Pager | Result summary, previous/next, bounded page numbers | Refactored `_AdminPager.cshtml` | `admin-components.css` | page-size behavior awaits `OD-01` | Query preservation, `aria-current`, disabled link semantics, RTL icon direction |
| Search/filter | GET form with preserved query/page-size | Native form per list page | `admin-components.css` | Page JS only if necessary | Label or accessible name; clear action only when active; submit on Enter |
| Badge/status | Active/inactive, stock, outcome | Native text span | `admin-components.css` | None | Text plus color; pills only for badges |
| Image upload | Product-only ordered files/existing images | `_ProductImageManager.cshtml` after Product contract gate | `pages/admin-product-form.css` | `components/admin-product-images.js` | Keyboard reorder, status announcements, count/type/size/dimension checks; server authoritative |
| Fixed image/product preview | Stable editor preview, not public Product Card | `_ProductPreview.cshtml` | `pages/admin-product-form.css` | `pages/admin-product-create.js` / `admin-product-edit.js` | No generated image; stable labels/slots; no keystroke live-region spam |
| Lucide icons | Edit/delete/navigation icons without runtime dependency | Same-origin SVG sprite referenced from semantic controls | shared SVG asset | None | `aria-hidden` on icon; accessible name on parent; no package/CDN |

The component layer must remain small. Buttons/inputs are styling patterns, not one partial per control. `_AdminEmptyState` is created only when Product, Category, and Audit markup proves structurally identical.

## 5. Legacy Cleanup Plan

| Legacy item | Classification | Removal/replacement order |
|---|---|---|
| Bootstrap RTL and Bootstrap bundle | **Retain temporarily** in `_LegacyAdminLayout`; **remove/replace** from new `_AdminLayout` immediately | Isolate legacy screens first; remove files only after a repo-wide consumer scan in a later full migration |
| Bootstrap Icons | **Retain temporarily** for legacy screens; **replace** with local Lucide sprite on migrated screens | Sprite lands with shared primitives; no icon font in new shell |
| jQuery, jQuery Validation, Unobtrusive Validation | **Replace** on migrated Product forms with native/server validation + Vanilla JS; library files **retain temporarily** until final consumer scan | Remove `_ValidationScriptsPartial` calls first; remove partial/library only when zero consumers are verified |
| Tajawal/Cormorant/legacy font delivery | **Retain temporarily** only in legacy shell; **replace** with Cairo-only Tailwind font in new shell | Never load `font-delivery.css` from new shell |
| Yaqut logo/favicon/branding/classes | **Replace** on migrated shell/pages; **retain temporarily** for legacy screens | Do not bulk-delete shared assets while legacy views reference them |
| `yaqut-theme.css`, `yaqut-main.js` | **Retain temporarily** in legacy shell; **replace** in new shell | Remove from new dependency graph after isolation |
| `admin/layout.css` | **Retain temporarily** for legacy shell; **replace** with `admin-shell.css` | Do not edit into a hybrid stylesheet |
| `admin/products.css` | **Retain temporarily** for `Products/trash`; **replace** for list/create/edit | Remove only after trash/recovery route is resolved and no consumer remains |
| `admin/categories.css` | **Replace**, then **remove** after all three Category screens migrate | Verify no retained consumer |
| `_ValidationScriptsPartial.cshtml` | **Replace**, then **remove** only after zero-use scan | Current use is Product Create/Edit only |
| `_YaqutOperationDialog.cshtml` and its CSS/JS | **Retain temporarily** for Orders/Users/Settings/Product trash; **replace** on migrated screens | Never modify it into the new modal while legacy consumers remain |
| `category-delete.js` and Category delete modal | **Remove** after new Category Index ships | UI deletion is prohibited; backend prohibition is a separate gate |
| `admin/products/edit.js` | **Replace** with focused Vanilla page/component scripts | Preserve legacy retail/stock behavior through server contract, not copied jQuery hooks |
| Inline Admin CSS/JS | **Replace** only on migrated current-scope pages; **retain temporarily** in disabled legacy modules | Final zero-inline acceptance applies to new shell/current scope; global removal is a later module migration |
| `checkout-draft-storage.js` in Admin shell | **Remove** from new shell; **retain permanently** for actual public checkout consumers | It has no Admin responsibility |
| CDN dependencies | **None found in current Admin shell** | Do not introduce any |

Deletion of physical Bootstrap/jQuery/Yaqut assets is not part of the current Admin scope while retained modules consume them.

## 6. Products Implementation Plan

### 6.1 Contract gate

Before Product UI binding, the checked-out source must expose the approved V1 fields and operations for:

- Name and Arabic-normalized duplicate handling;
- Category;
- optional Company and Description;
- independent YER and SAR prices;
- explicit Active state independent of stock;
- legacy field preservation;
- zero-to-three ordered Product images, with no primary when empty and exactly one primary otherwise;
- create/edit validation results;
- deletion eligibility against Order/Sale references;
- transactional snapshot/delete, 24-hour Undo, 30-day terminal-state retention;
- image restoration and Product-ID preservation;
- approved AuditEntry emission.

Exact type/property/route names are not present in current source. UI work must bind to the approved names when landed and must not substitute the current `Price`, `Imageurl`, or deleted-image sentinel as the final contract.

### 6.2 Product List

Implementation sequence within the screen:

1. Use a GET search form and preserve `search`, approved filters, page, and page size.
2. Retain only filters exposed by the approved read model. Current source supports search only; sorting and new filters are excluded unless the approved contract provides them.
3. Render image (primary image or fallback), name/ID, category, optional Company, YER, SAR, stock, explicit Active badge, Edit, and Delete.
4. Use light row dividers and icon-only Lucide Edit/Delete buttons with Arabic `aria-label` including product name.
5. Render distinct no-products and no-search-results states.
6. Disable actions while their request is pending; do not show list skeletons for ordinary server-rendered navigation unless a real asynchronous fetch is later approved.
7. Desktop uses table semantics; mobile uses labeled cards without horizontal scrolling.
8. Adaptive server page size is blocked by `OD-01`. Until resolved, retain current server default 10 and responsive presentation rather than inventing reload behavior.

### 6.3 Product Create/Edit

The shared editor owns presentation only:

- Basic section: Name, Category, optional Company, optional Description.
- Pricing: independent YER and SAR decimal fields; explicit currency labels; no conversion.
- Availability: Active control; stock shown separately. Edit stock adjustment remains its own form/action.
- Legacy compatibility: StockUnit, VolumeMl, IsRetailEnabled, RetailPrices, TotalSold, and other existing values are preserved by controller/service mapping. Fields not authorized by current capabilities are not silently reset by omitted form values.
- Media: zero to three optional images; no primary when empty and exactly one primary otherwise; explicit order.
- Fixed preview: approved stable upload preview only—no generated image and no storefront Product Card preview.
- Actions: Save and Cancel; submit pending/disabled state and duplicate-submit prevention.

Validation behavior:

- Use DataAnnotations/server errors as authoritative and native constraints as immediate assistance.
- JavaScript may validate obvious image/count and numeric constraints but never replaces server checks.
- Duplicate-name and approved Arabic normalization remain server behavior. The browser does not implement a second normalization algorithm. A duplicate result maps to Name and preserves all submitted non-sensitive fields/media tokens.
- On failure, focus the summary, retain existing-image IDs/order/primary selection, retain valid values, and show field messages.
- On success, use Post/Redirect/Get and shared success feedback.
- Dirty-form protection activates only after a meaningful change, is disabled once valid submission begins, and covers Cancel/internal navigation and `beforeunload`; it never traps the user after successful save.

### 6.4 Explicit exclusions

- No client-side currency conversion.
- No generated image.
- No Product Card preview.
- No new inventory workflow; retain the existing separate stock adjustment where enabled.
- No unapproved sorting/filtering.
- No reinterpretation of current retail-size pricing as SAR/YER.

## 7. Product Image UI Plan

### 7.1 Razor data contract

`_ProductImageManager.cshtml` must receive the approved image input model, including stable existing-image identity, preview URL, order, primary marker, and any concurrency token. The submitted form needs separate collections for:

- retained existing image IDs;
- removed existing image IDs;
- new upload client tokens/files;
- final ordered token/ID sequence;
- primary token/ID.

Exact property names wait for the approved V1 Product Contract artifact.

### 7.2 Behavior

1. Allow an empty image set and cap total retained/new images at three.
2. First valid upload becomes primary when no image exists.
3. Allow “set primary” on any retained/new image.
4. Allow keyboard-operable move earlier/later controls; drag may be a progressive enhancement but cannot be the only ordering mechanism.
5. Deleting a primary image is allowed only when another image remains; promote/select a replacement before removal.
6. Show the fixed preview template using the current primary image.
7. Validate WebP, maximum 600×600, and maximum 80KB in the browser for fast feedback and again on the server.
8. Revoke object URLs when replaced/removed and on page unload to avoid browser-memory leaks.
9. Announce add/remove/reorder/primary changes through one concise polite live region.
10. On server failure, reconcile returned stable IDs/tokens without falsely claiming unsaved files persisted.

### 7.3 Accessibility and failure cases

- File input has visible label/help and an error association.
- Each image control names the image position/product context.
- Thumbnails have meaningful alt text; decorative order/primary icons are hidden.
- Count/type/size/dimension errors identify the affected file.
- Broken preview uses the approved fallback.
- If JavaScript is unavailable, a server-rendered multipart workflow must still permit a valid primary/order submission or provide a clearly documented reduced fallback from the approved backend contract.

## 8. Product Delete/Undo UI Plan

### 8.1 Backend prerequisite

The UI may not call the current sentinel-based Delete action. The approved backend must first provide an authoritative operation that:

- checks Order and Sale references;
- returns blocked eligibility without mutation;
- for eligible products, snapshots product data/images and deletes/archives transactionally;
- preserves Product identity as Product ID;
- supports idempotent Undo for 24 hours;
- retains terminal snapshot state for 30 days;
- restores images safely;
- emits approved Product deletion and Undo AuditEntry records;
- enforces capability/role/antiforgery/concurrency server-side.

### 8.2 UI flow

1. Delete icon button carries product identity/display data and opens the shared dialog; it never submits immediately.
2. Eligibility is supplied by the approved server flow. The client never infers eligibility from list counts.
3. Blocked: dialog shows that Order/Sale references prevent deletion, omits the danger action, and offers Close plus Edit/Deactivate only if those actions are approved and enabled.
4. Eligible: dialog shows name/ID/image, consequences, Cancel, and separated danger Delete.
5. Confirmation disables itself, sets `aria-busy`, and submits one antiforgery request.
6. Success redirects/refreshes the list and displays a success banner with Undo and server expiry.
7. Undo submits an antiforgery mutation using the approved snapshot reference. It does not recreate a product client-side.
8. Expired Undo, already-restored, conflict, missing snapshot, authorization failure, and general failure receive distinct safe messages based on approved result codes.
9. Server time decides expiry; the client countdown/display is advisory.

### 8.3 Modal compliance

- Native centered `<dialog>`; `rounded-xl`; `backdrop-blur-sm bg-slate-900/40`.
- Danger action `#D93025`; Cancel and danger actions separated.
- Initial focus on Cancel, explicit Tab/Shift+Tab trap, Escape close, no outside-close once submission starts, and focus return to the triggering Delete button.
- Product identity appears in the confirmation; no generic-only “Are you sure?” copy.
- No accidental Enter submission before the dialog is open and focused.

## 9. Categories Implementation Plan

### 9.1 Category List

- Preserve current server paging and product count.
- Render optional image/fallback, Name/ID, optional Description, Product count, and icon-only Lucide Edit.
- Do not render Delete, delete form, delete modal, shortcut, or menu entry.
- Do not add Category search because it is not approved by the current audit/controller contract.
- Desktop table uses light row dividers; mobile uses labeled cards.
- Empty state includes Add only when Category Create is enabled.

The existing Delete controller action remains a backend policy defect if category deletion is truly prohibited. A separately authorized controller phase must remove or deny it; presentation hiding is not authorization.

### 9.2 Category Create/Edit

- Required Name; optional Description; one optional Category image.
- Category media remains a single-image contract and must not reuse ProductImage semantics.
- Use native constraints and server validation; preserve values and current image on failure.
- Image requirements use the approved media rules where supported by the media service.
- Edit makes current image state explicit and does not remove it merely because no replacement file is posted.
- Post/Redirect/Get success uses the shared banner.
- Submit pending state prevents double submission.
- No delete action appears in either editor.

## 10. Audit Log Implementation Plan

### 10.1 Scope

Primary V1 purpose is read-only visibility of approved Product deletion and Product Undo entries. Category deletion has no normal execution path. No additional audit event is added by this UI plan.

### 10.2 Backend prerequisites

- Approved `AuditEntry` entity/context/migration must exist.
- Approved writer is called transactionally by Product Delete/Undo operations.
- Read service/query provides deterministic newest-first ordering with a unique tie-breaker.
- Read model exposes only approved/sanitized values: timestamp, actor display/ID as approved, action, entity type, Product ID/display, outcome, and contextual metadata.
- Secrets, hashes, cookies, tokens, raw credentials, and connection data are server-side excluded.
- Controller enforces Admin/Developer boundary plus the capability selected in `OD-03`.
- Server-side filters/paging are bounded.

### 10.3 Screen

- Page header and explanation.
- GET filters limited to the approved read contract: date range, actor, action, entity/Product identifier, and outcome if supported.
- Table: Timestamp, Actor, Action, Entity, Outcome, Context/Details action.
- Human-readable Arabic labels map only approved event values; unknown values display a safe generic label plus invariant code for diagnostics.
- Context detail is read-only and allowlisted; never dump raw serialized payload.
- Empty and filtered-no-results states are distinct.
- Mobile uses labeled stacked records; `<time datetime>` preserves machine-readable timestamp.
- Pager preserves filters.

The exact filter set and display-property names wait for the approved AuditEntry artifact. Export is excluded.

## 11. Dashboard Implementation Plan

### 11.1 Capability behavior

- When `STORE_DASHBOARD` is enabled, render the Dashboard link and allow the existing controller action.
- Dashboard cards/actions render only for modules whose Control Panel capabilities are enabled.
- Products enabled: may use only metrics already present in `AdminDashboardViewModel`/controller.
- Categories enabled: may use only existing counts/actions already present.
- Future modules enabled: their existing data may appear only after their view model supplies it; do not invent or query new statistics from the view.
- When Dashboard is disabled, omit its nav item and do not render its screen. `/Admin` fallback is blocked by `OD-02`.

### 11.2 Presentation migration

- Remove inline styles and Bootstrap/Yaqut classes from Dashboard only when its page is migrated.
- Retain manual sync only if the existing capability/action permits it; do not alter its business behavior.
- Convert existing notices to shared feedback.
- If an existing metric is unavailable, omit it rather than display a fake zero.

## 12. Accessibility Plan

| Area | Required implementation and verification |
|---|---|
| Document | `lang="ar"`, `dir="rtl"`, unique title, skip link, one main landmark |
| Navigation | Semantic nav/aside, active page, drawer focus trap/Escape/return, scroll lock |
| Keyboard | Logical tab order; all actions reachable; no drag-only image ordering; Enter/Space correct |
| Focus | Visible 2px blue focus ring and offset on every interactive control |
| Touch | Minimum 44×44px on mobile for inputs/buttons/icon actions |
| Forms | Visible labels, help/error association, `aria-invalid`, summary focus, required state communicated |
| Tables/cards | Column scopes and equivalent mobile labels; reading order matches visual order |
| Icons | Lucide decorative SVG hidden; parent has Arabic accessible name; RTL rotation only for directional icons |
| Feedback | Success `role=status aria-live=polite`; errors `role=alert`; concise announcements |
| Modal | Label/description, initial Cancel focus, explicit focus trap, Escape, focus return |
| Images | Meaningful product/category alt text; decorative/fallback treatment appropriate |
| Motion | Opacity/transform only; `prefers-reduced-motion` disables nonessential motion |
| Contrast | WCAG AA for text/actions; danger/success colors and disabled state verified |
| Zoom | Usable at 200% with no clipped controls or forced primary horizontal scroll |

## 13. Responsive Plan

### Mobile (320–767px)

- Logical-start drawer navigation and compact top bar.
- Product, Category, Audit rows become labeled cards.
- Forms are one column; Product preview follows inputs; image controls wrap vertically.
- Dialog uses viewport-safe margins and internal scrolling.
- No essential horizontal scrolling.
- Page-size data behavior waits for `OD-01`; responsive presentation does not wait.

### Tablet (768–1023px)

- Drawer or compact sidebar according to final shell breakpoint.
- Tables may retain a subset of columns only when all information remains accessible; otherwise use cards.
- Two-column field groups where labels/content do not compress.

### Desktop (1024px+)

- Persistent collapsible sidebar.
- Full data tables and fixed action column.
- Product editor grid with sticky/fixed preview column, constrained within viewport.

### Test matrix

Verify 320, 375, 768, 1024, 1280, and a wide desktop viewport; portrait/landscape where applicable; 200% zoom; reduced motion; keyboard only; RTL directional behavior. Browser support must include the deployment-supported browsers; native `<dialog>` fallback behavior must be tested.

## 14. Design System Compliance Matrix

| Item | Existing state | Target state | Implementation location | Dependencies |
|---|---|---|---|---|
| Typography | Admin uses Tajawal/Cormorant/Cairo mix | Cairo Variable only; weight-based hierarchy | New layout, Tailwind font config/output | Existing Cairo font and Tailwind build |
| Colors | Yaqut gold/dark plus Bootstrap semantics | Exact white/surface/navy/blue/text/success/danger palette | Shared/page Tailwind classes and Admin component CSS | `DESIGN-SYSTEM.md` |
| Spacing | Mixed rem/Bootstrap/page rules | 4/8/12/16/24/32/48/64 scale | Shared/page styles | None |
| Radius | Mixed, including 16px inline and pills | `rounded-lg`; `rounded-xl` only drawer/banner/modal; pills badges only | Components/pages | Tailwind |
| Shadows | Mixed Bootstrap/Yaqut | Approved default shadow and `shadow-md` hover | Components/pages | Tailwind |
| Buttons | Yaqut/Bootstrap classes | Native controls with four states and 44px mobile minimum | `admin-components.css`, views | Shared patterns |
| Inputs/selects | Yaqut and Bootstrap; jQuery validation | White, slate border, blue focus ring, native/server validation | Shared CSS and form views | Contract/DataAnnotations |
| Tables | Existing responsive rules but duplicated CSS | Light bottom dividers, semantic desktop table, labeled mobile cards | Shared table CSS + page CSS | View read models |
| Badges | Yaqut/Bootstrap badges | Text + approved colors; rounded-full only here | Shared CSS | Status values |
| Modals | Multiple Bootstrap/native Yaqut implementations | One scoped native Admin dialog with required focus behavior | Partial + `admin-dialog.js` | Delete contract |
| Success banner | Mixed TempData dialogs/alerts | Sliding top content banner in success color | Feedback partial/CSS/JS | Normalized feedback model |
| Focus states | Inconsistent | Visible 2px blue ring/offset everywhere | Shared CSS/Tailwind | None |
| Disabled states | Mixed | `opacity-50 cursor-not-allowed`, native disabled/ARIA as appropriate | Shared CSS/views | Pending/capability state |
| Hover/active | Mixed; some color transitions | Slight shift/shadow; active `scale-95`; transform/opacity animation only | Components/pages | Reduced-motion rule |
| RTL | Document RTL but Bootstrap directional utilities remain | Logical properties/utilities, directional icon mirroring | Layout/views/styles | Tailwind RTL variant |
| Cairo | Available but not exclusive | Only loaded font in new shell | Tailwind CSS/Cairo face | Existing `cairo-variable.ttf` |
| Responsive | Legacy table-to-card and sidebar rules | Defined mobile/tablet/desktop plan without duplicated breakpoints | Shell/page CSS | Responsive QA |
| Accessibility | Partial semantics; modal trap incomplete | Section 12 baseline | All migrated views/scripts | Manual/automated checks |
| Animation | Mixed | Only opacity/transform; reduced-motion support | Component/page CSS | Design system |

## 15. File-Level Implementation Map

### 15.1 Shell, shared presentation, and assets

| Path | Action | Purpose | Step | Dependencies |
|---|---|---|---|---|
| `Areas/Admin/Views/Shared/_LegacyAdminLayout.cshtml` | Create from current layout | Freeze compatibility shell for retained modules | 2 | Current layout/assets |
| `Areas/Admin/Views/Orders/_ViewStart.cshtml` | Create | Select legacy layout | 2 | Legacy layout |
| `Areas/Admin/Views/QuickSales/_ViewStart.cshtml` | Create | Select legacy layout | 2 | Legacy layout |
| `Areas/Admin/Views/Settings/_ViewStart.cshtml` | Create | Select legacy layout | 2 | Legacy layout |
| `Areas/Admin/Views/Users/_ViewStart.cshtml` | Create | Select legacy layout | 2 | Legacy layout |
| `Areas/Admin/Views/Products/trash.cshtml` | Modify minimally | Select legacy layout; preserve route until deletion contract resolves it | 2 | Legacy layout |
| `Areas/Admin/Views/Shared/_AdminLayout.cshtml` | Replace | Clean Tailwind/Cairo/RTL current-scope shell | 3 | Step 2 |
| `Areas/Admin/Views/Shared/_AdminSidebar.cshtml` | Create | Capability navigation | 3 | OD-03 for Audit item |
| `Areas/Admin/Views/Shared/_AdminTopbar.cshtml` | Create | Header, identity menu, Logout | 3 | Auth boundary |
| `Areas/Admin/Views/Shared/_AdminPageHeader.cshtml` | Create | Shared title/action structure | 4 | Shared style |
| `Areas/Admin/Views/Shared/_AdminFeedback.cshtml` | Create | Success/error/Undo presentation | 4 | Feedback contract |
| `Areas/Admin/Views/Shared/_AdminDeleteDialog.cshtml` | Create | Product delete/blocked dialog | 4/13 | Delete result contract |
| `Areas/Admin/Views/Shared/_AdminPager.cshtml` | Replace/refactor | Tailwind semantic pager | 4 | Paged model; OD-01 |
| `Areas/Admin/Views/Shared/_AdminEmptyState.cshtml` | Create only after reuse is proven | Shared empty state | 6/9/14 | Three matching consumers |
| `wwwroot/css/components/admin-shell.css` | Create | Shared shell/drawer rules | 3 | Tailwind layout |
| `wwwroot/css/components/admin-components.css` | Create | Shared controls/table/badge/banner/dialog rules | 4 | Design system |
| `wwwroot/js/components/admin-shell.js` | Create | Drawer/user-menu behavior | 3 | Shell hooks |
| `wwwroot/js/components/admin-validation.js` | Create | Submit pending and validation-summary focus | 4 | Form hooks |
| `wwwroot/js/components/admin-feedback.js` | Create | Dismiss/pause feedback behavior | 4 | Feedback partial |
| `wwwroot/js/components/admin-dialog.js` | Create | Accessible modal lifecycle/focus | 4 | Dialog partial |
| `wwwroot/images/icons/lucide-admin.svg` | Create | Minimal local Lucide symbol sprite; no package/CDN | 4 | Lucide license/approved icons |
| `wwwroot/css/tailwind.css` | Regenerate, not hand-edit | Include new literal Tailwind classes | Each presentation step | Existing build script/content glob |

### 15.2 Authentication

| Path | Action | Purpose | Step | Dependencies |
|---|---|---|---|---|
| `Views/Shared/_AdminAuthLayout.cshtml` | Create | Isolated Tailwind/Cairo auth presentation without storefront cart/header | 5 | Existing Tailwind output |
| `Views/Account/Auth.cshtml` | Modify presentation only | Use Admin auth layout; preserve fields/routes/antiforgery/Remember Me | 5 | Completed auth contract |
| `Views/Account/Forbidden.cshtml` | Modify presentation only | Use Admin auth layout; preserve 403 behavior | 5 | Completed auth contract |
| `wwwroot/css/pages/admin-auth.css` | Create | Login-only presentation | 5 | Auth view |
| `wwwroot/js/pages/admin-auth.js` | Create | Submit pending/double-submit protection | 5 | Auth form |
| `wwwroot/css/pages/admin-forbidden.css` | Create | Forbidden-only presentation | 5 | Forbidden view |
| `wwwroot/js/pages/admin-forbidden.js` | Create | Page-specific initialization hook required by project convention; no business logic | 5 | Forbidden view |

### 15.3 Categories

| Path | Action | Purpose | Step | Dependencies |
|---|---|---|---|---|
| `Areas/Admin/Views/Categories/Index.cshtml` | Replace | List/cards, Edit only, no Delete | 6 | New shell/primitives |
| `Areas/Admin/Views/Categories/Create.cshtml` | Replace | Target Create form | 7 | Shared form patterns |
| `Areas/Admin/Views/Categories/Edit.cshtml` | Replace | Target Edit form/current image | 7 | Shared form patterns |
| `wwwroot/css/pages/admin-categories-index.css` | Create | Category list-specific layout | 6 | Shared CSS |
| `wwwroot/js/pages/admin-categories-index.js` | Create | Page-specific initialization; no delete behavior | 6 | List view |
| `wwwroot/css/pages/admin-category-create.css` | Create | Create-specific layout | 7 | Shared CSS |
| `wwwroot/js/pages/admin-category-create.js` | Create | Preview/pending/dirty form | 7 | Form view |
| `wwwroot/css/pages/admin-category-edit.css` | Create | Edit-specific layout | 7 | Shared CSS |
| `wwwroot/js/pages/admin-category-edit.js` | Create | Preview/pending/dirty form | 7 | Form view |
| `wwwroot/css/admin/categories.css` | Remove after zero-use verification | Retire legacy Category CSS | 7/16 | All Category screens migrated |
| `wwwroot/js/admin/category-delete.js` | Remove | Category deletion prohibited | 6/16 | New Index live |
| `Areas/Admin/Controllers/CategoriesController.cs` | Modify in separately authorized backend step | Remove/deny Delete action according to approved prohibition | Prerequisite/16 | Explicit controller authorization |

### 15.4 Products

| Path | Action | Purpose | Step | Dependencies |
|---|---|---|---|---|
| Approved Product domain/model/context/migration files | Create/Modify exactly per approved V1 artifact | Supply dual prices, Active, images, deletion snapshot/Undo | 8 | Approved artifact must be present; separate authorization |
| `Models/Admin/AdminProductsIndexViewModel.cs` | Modify | Target Product list projection/filter/page state | 8 | V1 read contract |
| `Models/Admin/AdminProductCreateViewModel.cs` | Replace/modify | Target Create contract including images/prices/status | 8 | V1 contract |
| `Models/Admin/AdminProductEditViewModel.cs` | Replace/modify | Target Edit contract plus preserved stock workflow | 8 | V1 contract |
| Additional Admin Product image/delete result view models | Create with approved names | Typed image and delete/Undo UI results | 8/12 | Approved contract names |
| `Areas/Admin/Controllers/ProductsController.cs` | Modify in authorized backend phase | Project V1 fields; preserve legacy values; eligibility/delete/Undo integration | 8/12 | Services/domain/database |
| Approved Product image/delete services | Create/Modify with approved names | Transactional media/delete/restore/audit behavior | 8/12 | Approved service design |
| `Areas/Admin/Views/Products/Index.cshtml` | Replace | Target list/search/actions | 9 | V1 list model |
| `Areas/Admin/Views/Products/Create.cshtml` | Replace | Target Create shell/editor | 10/11 | V1 input/image models |
| `Areas/Admin/Views/Products/Edit.cshtml` | Replace | Target Edit and preserved stock adjustment | 10/11 | V1 input/image models |
| `Areas/Admin/Views/Products/_ProductEditor.cshtml` | Create | Shared Create/Edit fields | 10 | V1 models |
| `Areas/Admin/Views/Products/_ProductImageManager.cshtml` | Create | Ordered/primary image UI | 11 | Image contract |
| `Areas/Admin/Views/Products/_ProductPreview.cshtml` | Create | Fixed approved preview | 10/11 | Editor model |
| `wwwroot/css/pages/admin-products-index.css` | Create | Product list-specific responsive rules | 9 | Shared CSS |
| `wwwroot/js/pages/admin-products-index.js` | Create | Search/action/page initialization | 9/13 | List/delete hooks |
| `wwwroot/css/pages/admin-product-create.css` | Create | Create-only layout | 10 | Shared/product form CSS |
| `wwwroot/js/pages/admin-product-create.js` | Create | Create preview/dirty/pending orchestration | 10/11 | Shared image controller |
| `wwwroot/css/pages/admin-product-edit.css` | Create | Edit/stock layout | 10 | Shared/product form CSS |
| `wwwroot/js/pages/admin-product-edit.js` | Create | Edit preview/dirty/pending/stock orchestration | 10/11 | Existing stock behavior + V1 contract |
| `wwwroot/css/pages/admin-product-form.css` | Create shared page-family stylesheet | Shared editor/image/preview layout used by Create/Edit | 10/11 | Shared components |
| `wwwroot/js/components/admin-product-images.js` | Create | Product media state/order/primary/preview | 11 | Approved image contract |
| `wwwroot/js/admin/products/edit.js` | Remove after migration | Retire legacy editor script | 11/16 | Create/Edit verified |
| `wwwroot/css/admin/products.css` | Retain temporarily | Still required by legacy trash | 2–16 | Trash route unresolved by V1 contract |

### 15.5 Delete/Undo and Audit Log

| Path | Action | Purpose | Step | Dependencies |
|---|---|---|---|---|
| Approved deletion snapshot/AuditEntry model/context/migration files | Create/Modify exactly per approved artifact | Persist snapshot state and audit events | 12 | Artifact + separate authorization |
| Approved Product deletion/Undo service files | Create/Modify | Eligibility, transactional delete, restore, retention state, audit writes | 12 | Domain/database |
| `Areas/Admin/Controllers/ProductsController.cs` | Modify | Expose approved delete/Undo results/routes | 12 | Service |
| `Areas/Admin/Controllers/AuditLogController.cs` | Create | Authorized read-only filtered/paged Audit Log | 14 | Audit read service, OD-03 |
| `Models/Admin/AdminAuditLogViewModel.cs` | Create | Typed filters/results/details projection | 14 | AuditEntry contract |
| `Areas/Admin/Views/AuditLog/Index.cshtml` | Create | Audit list/filter/details | 14 | Controller/model |
| `wwwroot/css/pages/admin-audit-log.css` | Create | Audit responsive presentation | 14 | Shared CSS |
| `wwwroot/js/pages/admin-audit-log.js` | Create | Details disclosure/dialog focus behavior only | 14 | Shared dialog if used |
| `Core/Capabilities/CapabilityCodes.cs` and catalog/config integration | Modify only after OD-03/Control Panel contract | Add/map Audit capability if approved | 14 | OD-03, external Control Panel agreement |

### 15.6 Dashboard

| Path | Action | Purpose | Step | Dependencies |
|---|---|---|---|---|
| `Areas/Admin/Views/Dashboard/Index.cshtml` | Replace presentation | Capability-aware existing-data dashboard | 15 | New shell and existing model |
| `wwwroot/css/pages/admin-dashboard.css` | Create | Dashboard page layout | 15 | Shared CSS |
| `wwwroot/js/pages/admin-dashboard.js` | Create | Pending state for existing manual actions | 15 | Existing controller action |
| `wwwroot/css/admin/dashboard.css` | Remove after verification | Retire legacy Dashboard CSS | 15/16 | New view verified |
| Root Admin landing controller/routing file | Modify after OD-02 | Redirect `/Admin` when Dashboard disabled | 15 | OD-02, capability evaluator |

### 15.7 Retained files

Retain without behavioral modification during current-scope implementation:

- all Orders, Quick Sales, Settings, and Users controllers/views/page assets;
- current legacy CSS/JS/Yaqut/Bootstrap/font assets while a retained view consumes them;
- Product retail/stock behavior unless the approved V1 contract explicitly changes it;
- public storefront layout, components, cart, checkout, and ordering behavior;
- authentication security/controller behavior;
- unrelated models, migrations, data, configuration, tests, and user-owned working-tree files.

## 16. Dependency Graph

```text
Approved source + clean manifest
        |
        +--> Legacy layout isolation
        |       |
        |       +--> New Admin shell/navigation
        |                 |
        |                 +--> Shared primitives
        |                         |
        |                         +--> Auth presentation
        |                         +--> Category list --> Category forms
        |                         +--> Conditional Dashboard --[OD-02]--> /Admin fallback
        |
        +--> Approved V1 Product Contract lands
        |       |
        |       +--> Product Admin projections/controllers
        |                 |
        |                 +--> Product list --[OD-01]--> adaptive server paging
        |                 +--> Product editor --> image manager/preview
        |
        +--> Approved snapshot + AuditEntry contract lands
                |
                +--> Delete eligibility/delete/Undo service
                |       |
                |       +--> Delete modal + Undo banner
                |
                +--> Audit read service/controller --[OD-03]--> Audit navigation/screen

All completed branches --> accessibility/responsive/performance verification
                       --> zero-current-scope legacy dependency scan
```

Hard gates:

- Step 2 precedes any removal from `_AdminLayout`.
- Step 4 precedes page migrations.
- Step 8 precedes Steps 9–13.
- Step 12 precedes Product destructive UI.
- AuditEntry persistence/writer precedes Audit Log UI.
- OD-01/02/03 stop only their linked behavior.

## 17. Exact Implementation Sequence

### Step 1 — Baseline and Contract Readiness Gate

**Goal**  
Establish an exact manifest and prove required approved contracts are present before implementation.

**Files**  
Read-only inspection of current source; no implementation file changes.

**Dependencies**  
Approved V1 Product Contract and AuditEntry/deletion artifacts supplied or landed.

**Implementation scope**  
Record initial Git status; inventory current consumers; map approved property/action/event names to current Product/Admin models; identify unrelated dirty files; resolve OD-01/02/03 before their branches.

**Verification**  
Source searches for Product images, YER/SAR, Active, snapshot/Undo, AuditEntry, capability mapping, and migrations; compare approved artifact version to checkout.

**Acceptance criteria**  
Every dependent field/route/event/capability has an authoritative name and owner; exact change manifest is approved; unrelated files are excluded.

**Stop condition**  
Approved contract artifact missing, schema/model drift, ambiguous capability ownership, or overlapping uncommitted user changes.

### Step 2 — Isolate the Legacy Admin Shell

**Goal**  
Preserve disabled/retained modules before rebuilding the default Admin shell.

**Files**  
Create `_LegacyAdminLayout.cshtml`; create folder `_ViewStart.cshtml` files for Orders, QuickSales, Settings, Users; minimally assign Product trash to legacy layout.

**Dependencies**  
Step 1 manifest.

**Implementation scope**  
Copy current layout behavior/dependencies without redesign; route retained views to it; keep routes/capabilities unchanged.

**Verification**  
`dotnet build`; Razor compilation; direct authorized route smoke checks for each legacy folder; asset/network/console check; compare POST Logout and capability visibility.

**Acceptance criteria**  
Every retained legacy screen renders as before through `_LegacyAdminLayout`; default Admin layout can be changed without breaking them.

**Stop condition**  
Any retained screen still implicitly depends on `_AdminLayout`, layout copy changes behavior, or authorization differs.

### Step 3 — Build the Clean Admin Shell and Navigation

**Goal**  
Establish Tailwind/Cairo/RTL shell with capability-aware navigation and Logout.

**Files**  
Replace `_AdminLayout.cshtml`; create `_AdminSidebar.cshtml`, `_AdminTopbar.cshtml`, `admin-shell.css`, `admin-shell.js`; regenerate Tailwind output.

**Dependencies**  
Step 2; OD-03 only for Audit item.

**Implementation scope**  
Semantic shell, skip link, sidebar/drawer, header, identity menu, breadcrumbs slot, POST Logout, page asset sections; remove legacy dependencies from new shell only.

**Verification**  
Build/Razor; auth/role/capability route checks; keyboard drawer/menu; RTL; 320–wide layouts; no Bootstrap/jQuery/Yaqut/font-delivery/inline assets in rendered new shell; console clean.

**Acceptance criteria**  
New shell loads Tailwind and Cairo only, navigation follows capabilities, Logout remains protected POST, retained modules still use legacy shell.

**Stop condition**  
Capability state cannot be evaluated, retained module enters new shell unintentionally, or auth behavior changes.

### Step 4 — Add Global Admin UI Primitives

**Goal**  
Create reusable feedback, controls, table, pager, validation, modal, and icon patterns.

**Files**  
Shared partials/CSS/JS and Lucide sprite listed in section 15.1; refactor `_AdminPager.cshtml`.

**Dependencies**  
Step 3; OD-01 for adaptive page-size behavior only.

**Implementation scope**  
Page header, controls, status badges, feedback, loading/disabled states, validation summary focus, table/card pattern, pager, native dialog lifecycle.

**Verification**  
Component harness or migrated sample; keyboard/focus/Escape; screen-reader names; contrast; reduced motion; no package/CDN; no inline script/style.

**Acceptance criteria**  
Components meet the matrix and expose stable `data-*` hooks without page business logic.

**Stop condition**  
Component requires invented controller data or creates one-off abstraction with no real reuse.

### Step 5 — Migrate Authentication Presentation

**Goal**  
Align Login/Forbidden visually without redesigning authentication.

**Files**  
Create `_AdminAuthLayout.cshtml`, auth/forbidden page CSS/JS; modify Auth/Forbidden views only.

**Dependencies**  
Steps 3–4; completed authentication boundary.

**Implementation scope**  
Isolated Al-Amwaj shell, current phone/password/Remember Me fields, generic errors, forbidden state, existing routes and antiforgery, pending state.

**Verification**  
Build; anonymous Admin redirect; valid/invalid login; Remember Me checked/unchecked cookie behavior; forbidden 403; POST Logout; keyboard/mobile/RTL; no storefront cart/header or legacy assets.

**Acceptance criteria**  
Presentation changes only; all prior authentication-boundary assertions still pass.

**Stop condition**  
Any controller/security/cookie change appears necessary or login behavior regresses.

### Step 6 — Migrate Category List

**Goal**  
Deliver Category list with Edit only and no deletion path in UI.

**Files**  
Replace Category Index; create its page CSS/JS; optionally create shared empty state when reuse is proven; remove `category-delete.js` only after zero use.

**Dependencies**  
Steps 3–4; existing Category Index model/controller.

**Implementation scope**  
Image/name/description/product count/Edit, paging, empty state, responsive cards, capability checks. No search or Delete.

**Verification**  
Build; route/capability; paging boundaries; empty and populated states; image fallback; mobile/RTL; source/render scan for delete forms/modal.

**Acceptance criteria**  
No Category delete affordance exists; data and paging remain correct; Edit is accessible.

**Stop condition**  
View requires new business data, Delete remains reachable through migrated UI, or legacy screen breaks.

### Step 7 — Migrate Category Create/Edit

**Goal**  
Deliver accessible Category forms with optional single image.

**Files**  
Replace Category Create/Edit; create four page assets; remove legacy Category CSS after zero-use verification.

**Dependencies**  
Steps 4 and 6; existing Category actions/media service.

**Implementation scope**  
Name, optional description/image, current-image state, server/native validation, pending/dirty form, success feedback, no Delete.

**Verification**  
Build; valid create/edit; required-name failure; invalid media; edit without replacement preserves image; double-submit; keyboard/mobile; success/error banner.

**Acceptance criteria**  
Forms preserve server behavior and pass design/accessibility requirements without jQuery/Bootstrap/Yaqut.

**Stop condition**  
Current media service cannot enforce approved category media rule without backend work; return to analysis for a separately authorized minimal change.

### Step 8 — Land/Integrate Approved V1 Product Prerequisites

**Goal**  
Make the approved Product contract available to presentation code without redesign.

**Files**  
Exact approved domain/model/context/migration/service/controller files plus Admin Product view models from section 15.4.

**Dependencies**  
Step 1 artifact gate; explicit authorization for Models/Data/Migrations/Controllers/Services.

**Implementation scope**  
Implement only approved dual currency, Active, ordered/primary images, duplicate/Arabic normalization, legacy compatibility, and typed projections. Do not implement UI here.

**Verification**  
`dotnet build`; EF pending-model check; migration/model snapshot audit; disposable PostgreSQL migration/integration tests if authorized; duplicate normalization cases; legacy product reads; media constraints; independent prices/status/stock.

**Acceptance criteria**  
Contract behavior matches approved artifact; existing products remain readable; no inferred or extra domain feature.

**Stop condition**  
Artifact absent/ambiguous, migration drift, destructive conversion, legacy data cannot map, or database verification unavailable for a required invariant.

### Step 9 — Migrate Product List

**Goal**  
Deliver the target Product list against the V1 read model.

**Files**  
Replace Product Index; create Product Index CSS/JS; adjust pager/query model as approved.

**Dependencies**  
Steps 4 and 8; OD-01 for adaptive data page size.

**Implementation scope**  
Search, approved filters only, images, identity, category, optional Company, YER/SAR, stock, Active, icon-only Edit/Delete, empty states, responsive table/cards.

**Verification**  
Build; search/query preservation; paging first/middle/last/out-of-range; primary/fallback images; four Active/stock combinations; capability-hidden actions; mobile/RTL; icon labels/tooltips.

**Acceptance criteria**  
All approved columns are correct; no current sentinel inference; no unapproved sort/filter; no legacy UI dependencies.

**Stop condition**  
Read model omits an approved field or page-size decision remains necessary for acceptance.

### Step 10 — Build Product Create/Edit Core Forms

**Goal**  
Deliver shared editor fields, fixed preview, validation, legacy preservation, and separate stock operation.

**Files**  
Replace Create/Edit; create `_ProductEditor`, `_ProductPreview`, Product form/page CSS and Create/Edit JS.

**Dependencies**  
Steps 4 and 8; image manager follows in Step 11.

**Implementation scope**  
Name/category/company/description, YER/SAR, Active, stable preview slots, native/server validation, duplicate/Arabic server errors, pending/dirty form, stock action preserved separately.

**Verification**  
Build; create/edit happy paths excluding final media submission until Step 11; duplicate Arabic variants; invalid prices; no currency conversion; Active/stock independence; omitted capability fields preserved; validation focus/state; dirty-form exit/submit behavior.

**Acceptance criteria**  
Shared editor behaves identically for Create/Edit where appropriate; no Product Card/generated preview; legacy fields are not reset.

**Stop condition**  
Controller mapping cannot preserve legacy fields or approved duplicate/normalization errors are not field-addressable.

### Step 11 — Add Product Image Management

**Goal**  
Complete Product forms with zero-to-three ordered images, with no primary when empty and exactly one primary otherwise.

**Files**  
Create `_ProductImageManager`, `admin-product-images.js`; complete Create/Edit assets; remove validation partial calls and legacy Product edit JS after zero use.

**Dependencies**  
Steps 8 and 10; approved media endpoints/storage semantics.

**Implementation scope**  
Upload/retain/remove/reorder/set-primary, fixed preview integration, WebP/600×600/80KB checks, failure round-trip state, accessible keyboard controls.

**Verification**  
Zero/one/three/four file cases; first-primary; change primary; block last-image removal; reorder; edit retained/new mix; invalid type/size/dimensions; server rejection; no-JS fallback; object URL cleanup; screen-reader announcements.

**Acceptance criteria**  
Zero images, at most three images, conditional primary, deterministic order, and server/client state agreement all pass.

**Stop condition**  
Stable ID/token round trip is absent, file restoration semantics are ambiguous, or server and client ordering disagree.

### Step 12 — Implement Approved Delete/Undo Backend

**Goal**  
Replace unsafe sentinel deletion with the approved transactional policy and audit writes.

**Files**  
Exact approved snapshot/AuditEntry model/context/migration/service files and Product controller integration.

**Dependencies**  
Steps 1 and 8; explicit backend/database authorization; approved AuditEntry contract.

**Implementation scope**  
Order/Sale reference block, snapshot/delete, image preservation, Product-ID identity, 24-hour idempotent Undo, 30-day terminal state, concurrency, antiforgery/authorization, Product delete/Undo audit entries.

**Verification**  
Build; EF pending check; disposable PostgreSQL tests; referenced/unreferenced cases; atomic rollback; image restore; Undo before/after expiry; repeated Undo; conflicts; audit row atomicity; retention state; authorization/antiforgery.

**Acceptance criteria**  
No deletion bypasses reference checks; failure is atomic; Undo and audit invariants match approved design.

**Stop condition**  
Any transaction boundary, FK behavior, image durability, time source, or retention rule is not explicit in the approved artifact.

### Step 13 — Connect Delete Modal and Undo Feedback

**Goal**  
Expose safe Product deletion/Undo through shared accessible UI.

**Files**  
Complete Product Index, shared Delete dialog/feedback, Product Index JS/CSS.

**Dependencies**  
Steps 4, 9, and 12.

**Implementation scope**  
Eligibility/blocked/eligible dialog states, pending submit, success + Undo, expired/already-restored/conflict/failure feedback, focus lifecycle.

**Verification**  
Mouse/keyboard/touch; trap/Escape/focus return; no accidental double delete; reference-blocked UI; all result codes; 24-hour server authority; 403/antiforgery failure; console clean.

**Acceptance criteria**  
The current sentinel Delete route is not used; every destructive path is confirmed and server-authoritative; Undo is accessible and correctly expires.

**Stop condition**  
Backend returns untyped/general results that cannot distinguish approved states or focus cannot be reliably restored after list refresh.

### Step 14 — Implement Audit Log Backend and Screen

**Goal**  
Provide sanitized read-only visibility for Product Delete/Undo entries.

**Files**  
Audit controller/view model/read service/capability integration and Audit view/assets from section 15.5.

**Dependencies**  
Step 12 AuditEntry persistence; OD-03.

**Implementation scope**  
Approved filters, bounded deterministic paging, actor/action/entity/outcome/timestamp/context display, safe detail, empty states, capability navigation.

**Verification**  
Build; route authorization; capability on/off; known delete/Undo entries; filter combinations; stable paging/tie-break; timezone/`time` output; redaction allowlist; mobile/keyboard; no raw payload leakage.

**Acceptance criteria**  
Only approved event scope is displayed; no secret-bearing field is queryable/rendered; disabled capability hides nav and forbids route.

**Stop condition**  
OD-03 unresolved, AuditEntry artifact absent, actor/context fields ambiguous, or sanitization cannot be enforced server-side.

### Step 15 — Migrate Conditional Dashboard and Admin Landing

**Goal**  
Align Dashboard presentation and route behavior with enabled modules.

**Files**  
Replace Dashboard view/assets; remove legacy Dashboard CSS after zero use; modify root landing logic only after OD-02.

**Dependencies**  
Steps 3–4; existing Dashboard model/controller; OD-02 for disabled fallback.

**Implementation scope**  
Render only existing metrics/actions and enabled-module cards; shared feedback; no invented statistics; omit Dashboard link/screen when disabled; implement approved fallback.

**Verification**  
Capability matrix for Dashboard/Products/Categories/future modules; `/Admin` behavior; existing sync action; no inline CSS; no fake zero data; responsive/RTL.

**Acceptance criteria**  
Dashboard visibility and content exactly follow Control Panel state and existing data; disabled Dashboard has approved deterministic landing.

**Stop condition**  
OD-02 unresolved or a desired card requires new aggregation not explicitly approved.

### Step 16 — Accessibility, Responsive, Performance, and Cleanup Gate

**Goal**  
Prove the current-scope migration is complete without breaking retained modules.

**Files**  
Only fixes within the approved manifest; remove files classified for removal only after zero-consumer proof; regenerate Tailwind output.

**Dependencies**  
All applicable prior steps and resolved open decisions.

**Implementation scope**  
Cross-screen QA, dependency scans, unused/duplicate current-scope assets, production Tailwind build, no behavior expansion.

**Verification**  
Section 18 full strategy; compare Git manifest; legacy route smoke suite; generated CSS size/class presence; image/font budgets; no new package/CDN.

**Acceptance criteria**  
Section 20 passes; current-scope screens have no Bootstrap/jQuery/Yaqut/inline dependencies; retained modules remain functional under legacy shell; only Cairo loads in new/auth shells.

**Stop condition**  
Any regression, unexpected file, failed build/test, pending EF model change, current-scope legacy reference, accessibility failure, or retained-module breakage.

## 18. Verification Strategy

### 18.1 Every implementation step

- Capture `git status --short` before and after.
- Stage nothing automatically; audit exact changed-file manifest.
- Run `dotnet build .\AlAmwaj.sln --no-restore` after C#/Razor changes.
- Run production Tailwind build after Razor class changes and verify required classes survive content scanning.
- Check browser console and failed network requests on every changed screen.
- Verify affected route as anonymous, Customer/other role, Admin, and Developer where test identities are authorized.
- Verify enabled/disabled capabilities at both navigation and direct-route levels.

### 18.2 Database/domain steps

- `dotnet ef migrations has-pending-model-changes` or the project-equivalent supported command.
- Review generated migration and model snapshot; no unrelated schema drift.
- Use disposable PostgreSQL integration evidence for FK, transaction, snapshot, Undo, audit, time, and concurrency behavior. Do not use EF InMemory as proof of PostgreSQL semantics.
- Never use production credentials/data or log connection strings.

### 18.3 Static scans

Run focused scans against migrated scope and separately against retained scope:

- Bootstrap classes/assets: `bootstrap`, `data-bs-`, `btn`, directional Bootstrap utilities.
- jQuery/validation: `jquery`, `$(`, `_ValidationScriptsPartial`.
- Yaqut: `yaqut`, `yq-`, Yaqut image/font assets.
- inline violations: `<style`, inline `<script`, `style=`, `onclick=`, `onsubmit=` and other event attributes.
- fonts: Tajawal/Cormorant/Bootstrap Icons in new/auth shell dependency graph.
- unused/duplicate assets after consumer enumeration.

Legacy matches are expected until those retained modules are migrated; they are not grounds for deleting required files.

### 18.4 Functional route matrix

- Authentication: login render, invalid/valid POST, Remember Me, forbidden, logout antiforgery.
- Categories: Index/Create/Edit, validation, images, paging, capability denial, no delete UI.
- Products: list/search/page, create/edit/stock, images, status/stock combinations, duplicate normalization, failure state.
- Delete/Undo: blocked/eligible/success/expired/already restored/conflict/unauthorized.
- Audit: filters/paging/details/redaction/capability.
- Dashboard: all relevant capability combinations and `/Admin` root.
- Retained modules: at least one render/action smoke test per legacy controller after layout isolation.

### 18.5 Accessibility/responsive/performance

- Keyboard-only traversal and visible focus.
- Drawer/modal/user-menu focus trap, Escape, and return.
- Screen-reader announcement inspection for errors, success, image changes, Undo.
- Automated accessibility scan plus manual semantics/contrast validation.
- 320/375/768/1024/1280/wide and 200% zoom.
- RTL icon direction and logical spacing.
- Reduced motion.
- Cairo-only network/font check on migrated shells.
- Product images lazy/async in lists, WebP/dimension/size constraints, fallback.
- No unexpected layout shift from images/fonts; font-display swap.

## 19. Risks / Stop Conditions

### 19.1 Open decisions

#### RESOLVED DECISION OD-01 — Adaptive pagination contract

The Product List uses external `Vanilla JS` to determine the client viewport class and select the server page size automatically:

- Mobile: `5` products per page.
- Tablet/Desktop: `10` products per page.
- The selected size is applied through a controlled `pageSize` query reload.
- There is no manual page-size selector for the Admin user.
- The server remains authoritative and continues to clamp/validate the received `pageSize`.

This decision applies to the Product List and any shared pager behavior implemented from it.

#### RESOLVED DECISION OD-02 — `/Admin` Dashboard behavior

The Dashboard is enabled and remains the Admin landing page. `/Admin` opens the Dashboard directly; no fallback routing for a disabled Dashboard is required for the current V1 scope.

The Dashboard is intentionally lightweight and shows:

- Product count.
- Category count.
- Quick, relevant information/actions without inventing unsupported statistics.
- Access to `Settings` remains present in the Admin navigation/shell according to its existing Control Panel capability state.

The Dashboard must not be removed or treated as an optional destination because of module availability.

#### RESOLVED DECISION OD-03 — Audit Log Control Panel capability and retention

Audit Log is controlled by the existing Control Panel capability system. Introduce/use the authoritative Audit capability code as `STORE_AUDIT_LOG`.

Audit Log scope is deliberately limited to deletion-related events:

- Product deletion.
- Product Undo/restoration related to deletion.
- Category deletion events only if such a deletion path is ever permitted in a future approved change. Category deletion remains prohibited in V1, so no normal category-delete event exists in the current flow.

Audit Log is read-only for Admin users. The capability controls visibility and server-side access; disabled means the Audit Log is hidden and direct access returns `403`.

Audit records are retained for `1 month`, after which they are permanently deleted from the database by the approved retention mechanism. This is separate from Product deletion Undo: the Product deletion snapshot remains recoverable for `24 hours`, while terminal snapshot state is retained for `30 days` as previously approved.

**Open decision count: 0.**

### 19.2 Prerequisite gaps (not new decisions)

- The approved V1 Product Contract artifact is not present in current source. Step 8 and dependent Product work stop until its exact schema/API/type names are available.
- The approved AuditEntry/snapshot database design is not present in current source. Steps 12–14 stop until it is available.
- Models/Migrations/Data/Controllers/Services require explicit authorization beyond the default presentation boundary in `AGENTS.md`.

### 19.3 Principal risks

| Risk | Mitigation / mandatory stop |
|---|---|
| New layout breaks retained Bootstrap modules | Complete Step 2 first; direct-route smoke tests before replacing default layout |
| UI invents absent Product/Audit contracts | Stop at Steps 8/12/14 until approved artifacts exist |
| Current sentinel deletion remains reachable | Do not connect target Delete UI; retire/deny old route in authorized backend phase |
| Category endpoint still deletes despite hidden UI | Separate controller prohibition required; do not claim full policy acceptance from view-only change |
| Legacy values reset by new Product forms | Server reload/preserve values not editable or capability-hidden; integration tests |
| Multi-image state lost on validation error | Stable ID/token/order/primary round-trip contract required |
| Snapshot cannot restore deleted media | Image preservation/restore integration test before destructive UI |
| Audit leaks secrets | Server-side allowlist/redaction; never raw JSON dump |
| Capability changes after render | Recheck server-side on every action; handle 403 without success |
| Tailwind purge removes generated/dynamic classes | Literal class names/safelist only when necessary; production CSS verification |
| Physical dependency deletion breaks public/legacy UI | Consumer scan and legacy smoke suite before removal |
| Dirty worktree overwritten | Exact manifest, no blanket staging/reset/checkout |

## 20. Final Acceptance Criteria

The Admin UI implementation is acceptable only when all applicable criteria pass:

1. Authentication security behavior matches the completed boundary; presentation alone changed.
2. New/auth Admin shells use Tailwind only, Cairo only, Arabic RTL, Vanilla JS, and no inline style/script.
3. Bootstrap, jQuery, Yaqut, legacy fonts, and checkout scripts are absent from the new/auth shell dependency graph.
4. Retained Orders, Quick Sales, Settings, Users, and other disabled modules still exist, follow Control Panel capability state, and function through the legacy shell.
5. Dashboard visibility/content is capability-driven, uses no invented statistics, and `/Admin` follows resolved OD-02 behavior.
6. Category list/create/edit satisfy target behavior; no Category delete affordance exists, and the backend prohibition is separately verified before claiming complete deletion prohibition.
7. Product list shows primary/fallback image, name, category, optional Company, independent YER/SAR, stock, explicit Active, and accessible Lucide actions with light row dividers.
8. Product Create/Edit implement only the approved V1 contract, preserve legacy fields, do no currency conversion, and use the fixed upload preview—not a Product Card/generated preview.
9. Product images allow zero-to-three images, require no primary when empty and exactly one otherwise, and preserve deterministic Admin order, primary change, and safe final-image removal.
10. Duplicate-name/Arabic normalization is server-authoritative and returns accessible Name errors without losing form/media state.
11. Product deletion blocks Order/Sale references; eligible deletion is transactional, snapshots/restores images, preserves Product ID, permits idempotent Undo for 24 hours, retains terminal snapshot state for 30 days, and emits approved AuditEntry rows.
12. Delete modal meets danger color, backdrop, focus trap, Escape, focus return, keyboard, and double-submit requirements.
13. Save/delete/Undo feedback uses the shared accessible banner and distinguishes all approved failure states.
14. Audit Log is read-only, capability-protected, deterministically paged, sanitized, and limited to approved Product Delete/Undo scope.
15. Responsive and accessibility matrices pass at required widths, 200% zoom, keyboard-only, reduced motion, and screen-reader announcement checks.
16. `dotnet build` succeeds; Razor compiles; Tailwind production output contains required classes; EF reports no unintended pending model changes after domain phases.
17. Browser console/network checks are clean on changed screens.
18. Final scans show no current-scope Bootstrap/jQuery/Yaqut/inline violations and identify expected retained legacy matches separately.
19. Final Git diff contains only the approved exact manifest; no unrelated user file, database, capability state, identity data, commit, push, deployment, or PR change occurs.
20. OD-01, OD-02, and OD-03 are explicitly resolved and their dependent acceptance criteria follow the contracts defined above.
