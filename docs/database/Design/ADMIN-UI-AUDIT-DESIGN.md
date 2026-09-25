# Admin UI Audit / Design Analysis

**Mode:** design and source audit only. No implementation is included in this document.  
**Source baseline inspected:** current working tree on 2026-09-19.  
**Binding references:** `AGENTS.md`, `DESIGN-SYSTEM.md`, the current MVC/Admin source, and the completed authentication-boundary documents in `Database/Design/`.  
**Approved live UI scope:** Admin authentication, Products, Categories, Audit Log, and Logout. Orders, Quick Sales/POS, Settings, and Users remain in the codebase but are capability-controlled and must not be removed.

## 1. Executive Summary

The current Admin UI is a functional, capability-aware Yaqut-era administration surface. It has a shared sidebar/top bar, product and category CRUD views, responsive table-to-card rules, paging, antiforgery-protected mutations, and several reusable interaction scripts. It is not visually or technically aligned with the binding Al-Amwaj design system: the Admin layout loads Bootstrap, Bootstrap Icons, the broad Yaqut theme, Tajawal/Cormorant font assets, Yaqut branding, and an inline theme bootstrap script. Several Admin views also contain inline styles or scripts.

The authentication boundary is materially stronger than the old UI: `/Admin` is protected for Admin/Developer users, unauthorized users are directed to a dedicated forbidden page, Remember Me is present, and logout is a POST with antiforgery. The login and forbidden views already use Tailwind and Al-Amwaj colors, but they inherit the public storefront shell rather than an isolated Admin-auth shell.

Products and Categories are the only existing Admin catalog screens that directly fit the approved live scope. Their controllers and views already apply fine-grained capability checks. However, the checked-out product contract has only one image, one decimal price, no product active flag, and no deletion snapshot/undo model. Product deletion currently masks a product by replacing its image and setting stock to zero; it neither blocks Order/Sale references nor supports a 24-hour undo. Category deletion currently remains possible when no product references exist, which conflicts with the target rule that category deletion is prohibited.

No Audit Log controller, view, navigation item, capability code, UI model, or client asset exists in the current source. The desired data source, filters, columns, paging contract, and retention semantics therefore cannot be wired from UI source alone.

**Design decision:** replace the shared Admin shell and only the approved live screens with an Al-Amwaj/Tailwind/Cairo component set, retain existing routes where contracts remain valid, hide disabled modules through the existing capability mechanism, and sequence all Product deletion, multi-image, dual-currency, active-status, and Audit Log UI work after their missing server contracts are present.

## 2. Current Admin UI Inventory

### 2.1 Views and partials

| File | Purpose | Important dependencies | Future action |
|---|---|---|---|
| `Areas/Admin/Views/_ViewStart.cshtml` | Assigns `_AdminLayout` to all Area views | `_AdminLayout.cshtml` | Keep; continue as the Admin layout boundary |
| `Areas/Admin/Views/_ViewImports.cshtml` | Imports models, extensions, tag helpers | MVC tag helpers, Al-Amwaj extensions | Keep; review imports after migration |
| `Areas/Admin/Views/Shared/_AdminLayout.cshtml` | Admin document, capability-aware navigation, responsive sidebar, top bar, user menu, logout, storefront restriction modal | Bootstrap RTL/JS, Yaqut theme, font delivery, `yaqut-main.js`, `admin/layout.js`, capability evaluator, site decision service | Replace markup/dependencies with Al-Amwaj Tailwind shell; preserve capability and auth behavior |
| `Areas/Admin/Views/Shared/_AdminPager.cshtml` | Shared numbered pagination with previous/next links and result summary | Bootstrap Icons, `PagedResult<T>`-shaped dynamic model | Restyle/retype if practical; preserve query values and RTL order |
| `Views/Shared/_YaqutOperationDialog.cshtml` | Generic success/error/confirm/prompt dialog | Yaqut dialog CSS/JS and Bootstrap Icons | Do not carry as-is; replace with scoped Admin dialog/banner components |
| `Views/Shared/_ValidationScriptsPartial.cshtml` | Client validation bundle | jQuery, jquery.validate, jquery.validate.unobtrusive | Remove from redesigned Admin forms; use native HTML plus Vanilla JS and server validation |
| `Views/Account/Auth.cshtml` | Phone/password login, Remember Me | Public `_Layout`, compiled Tailwind | Retain behavior; redesign into isolated Admin-auth presentation if approved |
| `Views/Account/Forbidden.cshtml` | 403 explanation and storefront return | Public `_Layout`, compiled Tailwind | Retain behavior; align with Admin-auth presentation |
| `Areas/Admin/Views/Dashboard/Index.cshtml` | KPIs, charts/list summaries, quick actions, database-sync action | `dashboard.css`, inline styles | Preserve file while Dashboard capability is disabled; do not expose in approved live nav |
| `Areas/Admin/Views/Products/Index.cshtml` | Active-product summary, search, table, actions, pager | `products.css`, `_AdminPager`, `_YaqutOperationDialog`, capability evaluator | Redesign for target table/search/actions |
| `Areas/Admin/Views/Products/Create.cshtml` | Product create form, single image, one base price, inventory/retail fields | `products.css`, jQuery validation partial, `products/edit.js` | Redesign after new product input contract exists |
| `Areas/Admin/Views/Products/Edit.cshtml` | Product edit plus separate stock adjustment | Same dependencies as Create | Redesign; preserve independent stock operation and server validation |
| `Areas/Admin/Views/Products/trash.cshtml` | Lists products identified as archived through the deleted-image sentinel | `products.css`, pager, generic dialog | Replace only if snapshot/undo contract defines a recovery list; current semantics must not be relabeled as compliant undo |
| `Areas/Admin/Views/Categories/Index.cshtml` | Category summary/table, edit/delete actions, bespoke delete dialog | `categories.css`, pager, generic dialog, `category-delete.js` | Redesign; remove every delete affordance |
| `Areas/Admin/Views/Categories/Create.cshtml` | Category name/description/image form | `categories.css`, `form-action-state.js` | Redesign in Tailwind; keep optional media/description |
| `Areas/Admin/Views/Categories/Edit.cshtml` | Category edit with existing image preview | Same as Create | Redesign in Tailwind; no delete affordance |
| `Areas/Admin/Views/Orders/Index.cshtml` | Search/filter/order list and operations | `orders.css`, Bootstrap modal/popover, order JS, pager/dialog | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/Orders/Details.cshtml` | Order detail, status, notes, payment proof | `orders.css`, order JS, dialog | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/QuickSales/Index.cshtml` | POS landing/day status | Bootstrap classes and alerts | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/QuickSales/OpenDay.cshtml` | Opens a sales day | Bootstrap plus inline style/script | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/QuickSales/NewSale.cshtml` | Full POS sale/draft editor | Bootstrap, 2,165-line view, inline style/script, Quick Sales JS | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/QuickSales/Drafts.cshtml` | POS drafts | Bootstrap | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/QuickSales/Ledger.cshtml` | Sales ledger/detail/close-day modal | Bootstrap plus inline script | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/QuickSales/History.cshtml` | Historical sales days | Bootstrap, pager | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/QuickSales/Reports.cshtml` | POS reports | Bootstrap and generated inline styles | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/Settings/Index.cshtml` | Store/contact/payment settings | Bootstrap, `settings.css`, inline script, form-state JS, dialog | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/Users/Index.cshtml` | User list, roles/blocking | `users.css`, user JS, pager/dialog | Preserve untouched and capability-hidden |
| `Areas/Admin/Views/Users/Details.cshtml` | User detail, order history, role/block actions | `users.css`, user JS, dialog | Preserve untouched and capability-hidden |

There is no Admin-specific ViewComponent. The shared Admin reuse units are Razor partials and the layout.

### 2.2 Stylesheets and font assets

| File | Current role | Audit disposition |
|---|---|---|
| `wwwroot/css/admin/layout.css` | 1,909-line Admin shell, navigation, generic Admin components, responsive rules | Replace with Tailwind markup and a small component/page layer only where Tailwind cannot express the behavior |
| `wwwroot/css/admin/products.css` | 1,662-line product list/form/trash styling with repeated media-query blocks | Replace for approved Product screens; do not extend |
| `wwwroot/css/admin/categories.css` | 1,537-line category list/form/dialog styling with repeated responsive rules | Replace for approved Category screens; do not extend |
| `wwwroot/css/admin/dashboard.css` | Dashboard-only styling | Preserve while disabled |
| `wwwroot/css/admin/orders.css` | Orders-only styling | Preserve while disabled |
| `wwwroot/css/admin/settings.css` | Settings-only styling | Preserve while disabled |
| `wwwroot/css/admin/users.css` | Users-only styling | Preserve while disabled |
| `wwwroot/css/yaqut-theme.css` | 3,526-line global Yaqut variables/components/theme | Remove from the redesigned live Admin dependency graph; keep file for untouched legacy screens until their later migration |
| `wwwroot/css/yaqut-operation-dialog.css` | Generic Yaqut dialog styling | Replace for approved screens |
| `wwwroot/fonts/font-delivery.css` | Tajawal, Cormorant Garamond, Cairo, and Bootstrap Icon font declarations | Do not load in redesigned live Admin shell; load Cairo only |
| `wwwroot/css/tailwind.css` | Compiled Tailwind used by the public layout/auth screen | Reuse as the approved Admin styling engine |
| `wwwroot/css/tailwind.input.css` and `tailwind.config.js` | Tailwind source/config; scans all `**/*.cshtml`; `font-sans` is Cairo | Reuse; verify every new class survives the production build |

### 2.3 JavaScript

| File | Current role | Audit disposition |
|---|---|---|
| `wwwroot/js/admin/layout.js` | Sidebar open/collapse state and user dropdown | Rewrite/trim for the new shell; add complete keyboard/focus behavior |
| `wwwroot/js/admin/ajax-response.js` | Global AJAX response handling | Confirm consumers before retaining; it should not be a blanket dependency without a live-scope use |
| `wwwroot/js/admin/category-delete.js` | Category delete modal and submission | Remove from approved Category UI because deletion is prohibited |
| `wwwroot/js/admin/categories/form-action-state.js` | Submit-button pending state; optionally hooks jQuery validator | Replace jQuery branch with native/Vanilla behavior |
| `wwwroot/js/admin/products/edit.js` | Stock unit/retail rows/adjustment preview and jQuery-validation hooks | Split by responsibility when product contract is redesigned |
| `wwwroot/js/admin/orders/index.js` | Order list filters/modal/popover behavior | Preserve while hidden |
| `wwwroot/js/admin/orders/details.js` | Order detail operations | Preserve while hidden |
| `wwwroot/js/admin/settings/form-action-state.js` | Settings pending state | Preserve while hidden |
| `wwwroot/js/admin/users/block.js` | User block confirmation | Preserve while hidden |
| `wwwroot/js/admin/users/details.js` | User detail behavior | Preserve while hidden |
| `wwwroot/js/quick-sales/draft-save-coordinator.js` | Draft save coordination | Preserve while hidden |
| `wwwroot/js/quick-sales/draft-edit-session.js` | Draft concurrency/session lifecycle | Preserve while hidden |
| `wwwroot/js/yaqut-main.js` | Broad Yaqut theme, image fallback, confirmation, and shared behaviors | Remove from redesigned live Admin shell; retain for legacy consumers until migrated |
| `wwwroot/js/yaqut-operation-dialog.js` | Generic native-dialog API | Replace with a scoped accessible Admin modal controller |
| `wwwroot/js/checkout-draft-storage.js` | Public checkout storage behavior loaded globally by Admin layout | Remove from Admin shell; it is unrelated to Admin work |

### 2.4 Current third-party/legacy UI dependencies

- Local Bootstrap RTL CSS and Bootstrap bundle are loaded on every Admin page.
- Bootstrap Icons are delivered through `font-delivery.css` and used throughout all Admin views.
- jQuery validation is loaded on Product create/edit; some Admin scripts explicitly probe `window.jQuery`.
- Yaqut branding, favicon, logo, colors, class namespace, theme switching, and product wording remain throughout Admin.
- No Lucide dependency or Lucide asset usage was found.
- Tailwind 3.4.17 already exists and its content configuration includes all Razor views.

## 3. Current Route and Screen Map

Conventional Area routing produces `/Admin/{controller}/{action}/{id?}`. `/Admin` defaults to Dashboard/Index. All Area controllers are protected; six use `[Authorize(Roles = "Admin,Developer")]`, while Quick Sales uses `[Authorize]` and relies on the common `/Admin` middleware for the Admin/Developer role boundary.

| Screen/API surface | Routes/actions | Capability behavior | Approved status |
|---|---|---|---|
| Admin authentication | `GET /Account/Auth?returnUrl=/Admin`, `POST /Account/Login`, `GET /Account/Forbidden`, `POST /Account/Logout` | Role boundary is enforced before Admin entry; logout uses antiforgery | Live |
| Dashboard | `GET /Admin` or `/Admin/Dashboard/Index`; `POST TriggerManualSync` | `STORE_DASHBOARD` | Hidden unless enabled; not in approved live scope |
| Products | `Index`, `Create` GET/POST, `Edit` GET/POST, `AdjustStock` POST, `Delete` POST, `trash`, `RefreshBestSellers` POST | Product view/create/edit/delete/search/brand/inventory/retail capabilities | Live, but redesign only after required contracts exist |
| Categories | `Index`, `Create` GET/POST, `Edit` GET/POST, `Delete` POST | Category view/create/edit/delete/images capabilities | Live; target UI must omit delete |
| Orders | `Index`, `Details`, `Receipt`, `UpdateStatus`, `UpdateAdminNote`, `VerifyPayment` | Order-management/payment-proof capabilities | Retain, hidden when disabled |
| Quick Sales/POS | `Index`, `OpenDay`, `NewSale`, product/customer search, draft/session APIs, `Drafts`, `CompleteSale`, `Ledger`, `SaleDetails`, `CloseDay`, `History`, `Reports` | POS cashier/day/invoice/draft/discount/payment/ledger/report capabilities | Retain, hidden when disabled |
| Settings | `Index` GET/POST | `STORE_SETTINGS` | Retain, hidden when disabled |
| Users | `Index`, `Details`, `ChangeRole`, `ToggleBlock` | user/employee and role/permission capabilities | Retain, hidden when disabled |
| Audit Log | None | No capability code was found | Required target screen; source contract absent |

The live capability values come from runtime state. **Cannot determine from current source.** The target shell must therefore compute navigation visibility on every request exactly as the current shell does, not hard-code assumed enablement.

## 4. Current Legacy / Dependency Audit

The approved Admin redesign cannot be described as complete while the shared shell loads Bootstrap and the global Yaqut layer. Current violations and coupling points are:

- `_AdminLayout.cshtml` loads Bootstrap RTL, Bootstrap JS, `yaqut-theme.css`, `font-delivery.css`, and `yaqut-main.js` on every Admin screen.
- The shell contains an inline theme-initialization `<script>` and an inline `style` on the storefront-restriction modal.
- Products/Index contains an inline `onsubmit` handler.
- Dashboard contains multiple inline style attributes.
- Settings, QuickSales/Ledger, QuickSales/NewSale, and QuickSales/OpenDay contain inline scripts; QuickSales/NewSale/OpenDay/Reports also contain inline styles.
- The generic operation dialog partial emits a stylesheet and script from inside the body, causing repeated/late asset ownership.
- The Yaqut global theme is large and overlaps page CSS; Product and Category CSS each contain multiple generations of responsive rules, increasing specificity and regression risk.
- `checkout-draft-storage.js` is unrelated to Admin yet loaded in the Admin shell.
- Bootstrap utility classes (`d-*`, `text-*`, `btn`, `modal`, spacing helpers) appear throughout the Area, so removing Bootstrap from the shared shell before isolating legacy screens would break disabled-but-retained modules.
- Cairo is available, but the Admin shell declares Tajawal for body and Cormorant/Tajawal for display text. This violates the one-font rule.

Migration consequence: the safe boundary is a new Al-Amwaj Admin shell plus approved live page assets, with an explicit compatibility strategy for disabled legacy screens. A single big-bang removal of Bootstrap from `_AdminLayout` would break Orders/POS/Settings/Users even if their navigation links are hidden.

## 5. Admin Visual Design Direction

Use the storefront’s visual language without turning Admin into a marketing page:

- White `#FFFFFF` page background; `#F6F9FC` for subdued surfaces and table headers.
- Navy `#0A2A50` for shell, headings, and primary actions; blue `#1B5FA8` for links, focus, and selected navigation.
- Primary text `#1A1A1A`, secondary text `#6B7280`, borders `#E3E9EF`.
- Success `#1E8E3E`; danger `#D93025`. Do not introduce gold/Yaqut tokens or Bootstrap semantic colors.
- Cairo only, with hierarchy by weight rather than a display font.
- `rounded-lg` for cards, inputs, and buttons; `rounded-xl` only for modal/banner containers; pills only for badges.
- Use the defined 4/8/12/16/24/32/48/64 spacing scale. Avoid oversized hero sections inside task-focused Admin screens.
- Use light row dividers, not boxed cells. Use the public-site shadow (`0 2px 8px rgba(10,42,80,.08)`) sparingly on shell/cards.
- Use Lucide icons consistently. Edit/delete actions are icon-only with Arabic accessible names and tooltips.

## 6. Navigation and Shell Design

### Desktop

- Fixed logical-start sidebar, 256px expanded and 72px collapsed, with Al-Amwaj logo/wordmark and “لوحة الإدارة”.
- Approved navigation order: Products, Categories, Audit Log. Each item is rendered only when its capability is enabled. Authentication is not a nav item. Logout remains in the user menu and can also appear at sidebar foot.
- Disabled modules remain in source. Their links are absent—not shown disabled—unless a future product requirement explicitly asks for discoverability.
- Top bar contains mobile menu trigger, breadcrumb, page title, signed-in identity/role, and user menu. Remove the Yaqut light/dark theme switch because the binding design defines one light visual system and no dark-mode contract.
- No Dashboard redirect assumption: after login, route to the validated return URL; if the return URL is `/Admin`, server routing must choose an enabled landing screen or preserve the existing default until a routing decision is implemented.

### Mobile/tablet

- Sidebar becomes a modal drawer from the logical start side with a backdrop.
- Opening moves focus into the drawer; `Escape`, backdrop click, or close button closes it; close returns focus to the menu trigger.
- Body scroll is locked while open. The currently active link is exposed with `aria-current="page"`.
- User identity can collapse to an avatar/short label, but Logout remains a labeled action and at least 44px high.

### Shared shell rules

- Retain `<html lang="ar" dir="rtl">`, skip link, one `<main>`, and semantic `nav`/`header`/`aside` regions.
- Use logical layout utilities (`start`, `end`, `ps`, `pe`) and rotate directional icons for RTL.
- Do not load public cart or checkout scripts in Admin.

## 7. Product List Design

### Information architecture

Header row: title “المنتجات”, compact result count, primary “إضافة منتج” action. Beneath it, a search control and optional status/category filters only if supported by the server contract. Avoid current summary KPI cards unless evidence shows they improve the daily catalog task.

### Table

Desktop columns:

1. Product: primary thumbnail, name, and ID.
2. Category.
3. Company, when the company/brand capability is enabled.
4. YER price.
5. SAR price.
6. Stock quantity.
7. Active status badge.
8. Icon-only actions: Edit, Delete.

Rows use light bottom dividers. Product images are square, lazy-loaded, asynchronously decoded, and fall back to the approved placeholder. The primary image supplies the list thumbnail.

### Search and pagination

- Search is a GET form so state is shareable and survives refresh. Preserve `search`, filters, `page`, and `pageSize` in links.
- Submit on Enter and via a labeled search button; provide a clear button only when a query exists.
- Show a no-results state that distinguishes “no products exist” from “no products match this search.”
- Current server paging clamps page size to 5–10 and defaults to 10. The target should use 10 on desktop, 5 on narrow mobile, and suppress the pager when all results fit. A user-selectable page size is not required unless server/API policy is expanded.
- Viewport-derived page size must not silently change a bookmarked query during hydration. Prefer an explicit query value set by the first request/device hint or retain 10 and let the mobile card layout handle it. The definitive server-side adaptation mechanism is not specified. **Cannot determine from current source.**

### Mobile

Convert rows into compact cards using the same semantic table data or a deliberate list layout. Each card shows image/name, category, both prices, stock, status, and 44px action buttons. Do not require horizontal scrolling for the primary task.

## 8. Product Add / Edit Design

Use one shared editor partial/view model for Create and Edit presentation, but preserve distinct controller actions. Organize the form into:

1. Basic information: required name and category; optional company and description.
2. Pricing: independent YER and SAR numeric inputs. Each currency must have its own validation and neither value is derived client-side from the other.
3. Availability: active toggle independent from stock; stock is displayed/managed separately. Zero stock must not automatically clear Active, and changing Active must not mutate stock.
4. Media: up to three images, with explicit primary selection and drag/buttons for ordering.
5. Preview: fixed preview panel that uses the same stable template on Create and Edit.
6. Actions: Save primary, Cancel secondary. Stock adjustment remains a separate operation on Edit rather than being conflated with metadata save.

The current retail-size pricing feature is capability-controlled and not the same as independent YER/SAR pricing. It must not be repurposed to fake dual currency. If Retail Selling remains disabled, preserve its stored values server-side as the current controller does.

## 9. Multi-image Upload / Primary Image / Ordering Design

The checked-out model accepts one `IFormFile` and stores one `Imageurl`; no `ProductImage` source type was found. The UI below is therefore a target contract, not implementable against the current source:

- Maximum three persisted product images.
- Upload zone accepts image input and lists selected/existing items immediately.
- Each item shows thumbnail, filename or stable image identifier, validation state, “تعيين كصورة رئيسية”, move earlier/later controls, and remove control.
- Exactly one image is primary whenever one or more images exist. The first valid image becomes primary by default; removing the primary promotes the first remaining image and announces the change.
- Order is explicit and submitted as stable IDs/client tokens plus integer positions, not inferred from multipart ordering.
- New files, retained existing IDs, removed IDs, primary ID/token, and final order must be represented independently to avoid accidental deletion on validation failure.
- Enforce the design-system media contract: WebP only, maximum 600×600, maximum 80KB. Validate client-side for immediacy and server-side authoritatively.
- Error messages identify the affected image and failure (format, size, dimensions, count). File inputs retain no false claim that a rejected file was saved.
- Preview/list use the primary image; fallback is mandatory when none exists.

The persistence type, upload endpoint, ID format, and transactional replacement semantics are absent. **Cannot determine from current source.**

## 10. Fixed Product Preview Design

The editor uses a fixed desktop preview column and an in-flow mobile preview below fields. “Fixed template” means the structure never changes between Create/Edit or based on optional data:

- 1:1 media frame using the selected primary image or placeholder.
- Product name line; fallback “اسم المنتج”.
- Company line always occupies its slot; visually muted placeholder when absent.
- Category line; fallback “اختر التصنيف”.
- Two fixed price rows labeled YER and SAR; empty values render an em dash, never a copied/conversion value.
- Availability row combines an Active/Inactive badge with a separate stock quantity label.
- Description occupies a capped area with a neutral placeholder when omitted.

Preview updates are presentational only and never treated as persisted state. Use `aria-live="polite"` only for concise status changes, not for every keystroke. The exact public product-card composition to mirror is not specified. **Cannot determine from current source.**

## 11. Independent YER / SAR Pricing Design

- Render two adjacent labeled currency fields on desktop and stack them on mobile.
- Use decimal inputs with server-defined range/precision, `inputmode="decimal"`, and currency suffix text outside the editable value.
- Never auto-convert and never require one currency to calculate the other.
- Validation is per field and summarized at the top. Preserve valid sibling input when one fails.
- Lists and preview display both amounts with explicit currency labels rather than color alone.

The present model exposes only `Price`; no YER/SAR pair or currency precision policy exists. Database/property names, nullable rules, and whether both prices are mandatory are not available. **Cannot determine from current source.**

## 12. Active Status vs Stock Design

- Active is a deliberate catalog-visibility control with its own switch/checkbox and status text.
- Stock is a quantity and, on Edit, remains managed by the independent stock-adjustment workflow.
- Four combinations must render without ambiguity: Active/In stock, Active/Out of stock, Inactive/In stock, Inactive/Out of stock.
- Save metadata never edits stock unless the explicit stock operation is submitted.
- Product list supports a status badge; optional filtering requires server support.

The current `Product` has no active flag; “active” is inferred by not matching a deleted-image sentinel. That inference cannot satisfy this design and must not be retained as the final status contract.

## 13. Product Deletion and Undo Design

### Eligibility rule

Before confirmation, the server must authoritatively determine whether any OrderItem or SaleItem references the product.

- If either reference exists: deletion is blocked. Show a non-destructive explanation with the reference categories/counts available from the server, and offer only Cancel/Close plus Edit or Deactivate if permitted.
- If neither reference exists: show the destructive confirmation modal. On confirm, the server creates an immutable deletion snapshot, performs the approved deletion/archive mutation, and returns the snapshot/undo expiry.
- After success: show the top success banner with “تم حذف المنتج” and an Undo action until the server-provided expiry, no longer than 24 hours.
- Undo is a server mutation with antiforgery and must be idempotent. Client time only controls presentation; server time controls eligibility.
- Expired, already-undone, conflicting-name/ID, or missing snapshot responses receive explicit messages and refresh the list state.

### Current gap

Current `Delete(int id)` replaces the image with a sentinel, sets stock to zero, deletes the prior image file, and returns success. It does not inspect OrderItems or SaleItems, create a snapshot, retain the image for recovery, or provide Undo. The current trash page has no deletion timestamp and can only open Edit. This behavior is incompatible with the target and should not be cosmetically redesigned as if it were compliant.

No deletion snapshot type or undo route was found. **Cannot determine from current source.**

## 14. Category List / Add / Edit Design

### List

- Header with title, count, and “إضافة تصنيف”.
- Table/list fields: optional image, name/ID, optional description, product count, and icon-only Edit.
- No Delete action, delete form, delete modal, keyboard shortcut, or hidden menu entry.
- Light row dividers; mobile cards without horizontal scrolling.
- Existing paging may remain at 10 with pager suppression for small lists.

### Create/Edit

- Required name.
- Optional description.
- Optional category image with current-image preview on Edit, fallback treatment, replace/remove semantics only if supported by the controller.
- Save/Cancel action pair and server validation summary.
- Image validation follows WebP/600×600/80KB when the media service is aligned with the binding system.

Current source already supports optional description and one optional category image. It also exposes a CategoryDelete capability and performs physical deletion when no products exist. Target implementation must remove the UI affordance and should separately retire/deny the endpoint in an authorized backend phase; hiding a button alone is not a prohibition.

## 15. Audit Log Screen Design

The Audit Log is a read-only Admin screen. Proposed stable layout:

- Page header and short explanation.
- Filters: date range, actor, action/event type, entity type, entity ID/search; only include filters supported by the eventual query contract.
- Results with timestamp, actor, action, entity, entity identifier/display name, concise outcome, and a Details disclosure.
- Details show before/after or metadata in a safe structured format; secrets, password hashes, authentication cookies, tokens, and connection data must never render.
- Server-side pagination and deterministic newest-first ordering with a unique tie-breaker.
- Empty state for no events and distinct filtered-no-results state.
- Mobile presentation uses stacked event cards or a compact list; timestamps remain machine-readable via `<time datetime>`.

No Audit Log model, store, service, controller, route, capability code, view, or retention policy exists in current source. Exact columns, event schema, query bounds, details authorization, and export behavior: **Cannot determine from current source.** The UI must not be implemented until that read contract and authorization capability are defined.

## 16. Reusable Delete Confirmation Modal Design

One Admin-only native `<dialog>` component should serve eligible Product deletion and future approved destructive actions. It is not used for Categories under the current target.

- Centered `rounded-xl` panel with `backdrop-blur-sm` and `bg-slate-900/40` backdrop.
- Header: danger icon, clear action-specific title, close button.
- Body: affected entity thumbnail/name/ID and plain-language consequence. Never use a vague “Are you sure?” alone.
- Footer actions are visually separated: Cancel is neutral; Delete is `#D93025`, placed away from Cancel and not auto-focused.
- Delete button shows pending state, becomes disabled, and prevents duplicate submission.
- `aria-labelledby` and `aria-describedby`; initial focus on Cancel; Tab/Shift+Tab focus trap; Escape close; outside-click behavior may close only before submission; focus returns to the trigger.
- For blocked Product deletion, use the same information shell without a destructive button.
- Progressive fallback should navigate to a server confirmation page or preserve a basic confirmation path; no silent immediate deletion.

The current category dialog returns focus and handles Escape but leaves the confirm action enabled even when product references are known. The generic Yaqut helper focuses the `<dialog>` itself; it does not encode an explicit Tab/Shift+Tab trap or triggering-element focus return. It must be replaced or completed and independently verified.

## 17. Save-success Banner Design

Use one shared Admin top banner for create, edit, stock adjustment, delete, and undo outcomes:

- Positioned at the top of the content region, not over the global navigation.
- White surface, Success `#1E8E3E` accent/icon, `rounded-xl`, border, and approved shadow.
- Enters with transform/opacity only; respects `prefers-reduced-motion`.
- `role="status" aria-live="polite"` for success; errors use `role="alert"`.
- Contains concise Arabic text, optional Undo action, and a close button.
- Auto-dismiss may be used for ordinary saves; pause timer while hovered or focused. Do not auto-dismiss an Undo banner before its clearly communicated client window, while server eligibility remains authoritative.
- TempData can carry post-redirect messages, but use one consistent key/model rather than the current mixture of `Success`, `Error`, `SuccessMessage`, `WarningMessage`, and `MigrationNotice`.

## 18. Validation and Error-state Design

- Server validation is authoritative and always renders a summary linked to invalid fields.
- Invalid controls receive `aria-invalid="true"` and `aria-describedby` references to their message/help.
- On failed submit, focus the summary; preserve all non-sensitive values and existing media state.
- Native constraints/Vanilla JS may provide early feedback, but no jQuery dependency is introduced.
- Separate validation states from operation failures: field errors beside fields; repository/network/concurrency errors in the top alert.
- Provide explicit loading/pending states and prevent double submit.
- Empty Product/Category/Audit states give one relevant next action; search-empty states preserve query and offer Clear.
- Authorization/capability loss after page render must handle 403 without presenting success.
- File validation identifies count/type/dimensions/size errors without uploading unsupported content.
- Undo failures distinguish expired window, already restored, and general failure.

## 19. Accessibility Design

- Preserve Arabic `lang` and RTL direction at document level.
- Cairo only; normal body text 16px and small/badge text 13px minimum per design system.
- Every interactive element has visible `focus-visible` ring, default/hover/active/disabled states, and a minimum 44×44px mobile target.
- Icon-only actions require Arabic `aria-label` containing the entity name and a visible-on-hover/focus tooltip; icon shape/color alone is insufficient.
- Directional icons are mirrored for RTL; semantic icons such as edit/trash are not mirrored.
- Table headers use `scope="col"`; responsive cards preserve equivalent labels.
- Form labels remain visible. Placeholders are examples, never labels.
- Modal/drawer focus is trapped; Escape and focus return are mandatory.
- Status announcements use polite live regions; blocking/destructive errors use alerts. Avoid announcing live preview on every keystroke.
- Maintain WCAG AA contrast. Never use light WhatsApp green as a text-button background.
- Honor reduced motion and restrict transitions to opacity/transform.
- Authentication error text must not disclose whether an account exists.

## 20. Responsive Behavior

| Width/context | Shell | Lists | Forms/modal |
|---|---|---|---|
| Mobile | Off-canvas logical-start navigation; compact top bar | Product/Category/Audit cards; no primary horizontal scroll; actions 44px | Single column; preview in flow; modal uses near-full width with safe margins |
| Tablet | Drawer or compact sidebar according to available width | Table may retain selected columns; secondary data can stack inside cells | Two-column groups where labels remain readable |
| Desktop | Persistent collapsible sidebar and top bar | Full table columns, fixed action column, max content width | Main editor plus fixed/sticky preview column |

Current Product and Category styles already convert tables into cards at approximately 768px and include `data-label` content. That useful behavior should be preserved semantically, but the duplicated breakpoint blocks should not be copied. Test at 320, 375, 768, 1024, and wide desktop widths, plus 200% zoom.

## 21. Shared Component / Partial Strategy

Recommended presentation units:

- `_AdminLayout.cshtml`: document/shell only.
- `_AdminSidebar.cshtml`: capability-filtered approved navigation.
- `_AdminTopbar.cshtml`: breadcrumb, title, identity/menu.
- `_AdminFeedback.cshtml`: normalized TempData/status banner.
- `_AdminPager.cshtml`: typed or interface-backed pager.
- `_AdminDeleteDialog.cshtml`: markup only; JS/CSS loaded by the owning page/layout asset entry.
- `_ProductEditor.cshtml`: shared Create/Edit field layout.
- `_ProductImageManager.cshtml`: media list/input contract.
- `_ProductPreview.cshtml`: fixed stable preview.
- `_EmptyState.cshtml`: optional only if at least Products, Categories, and Audit use the same real structure.

Avoid wrappers for one-off fragments. Partials must not inject `<link>` or `<script>` tags into body content. Capability checks remain server-side; client hiding is never authorization.

## 22. CSS / JS Architecture

### CSS

- Tailwind is the only framework. Load compiled `tailwind.css` once in the Admin layout.
- Prefer Tailwind classes in Razor. If a behavior cannot be expressed cleanly, keep small focused files under `wwwroot/css/components/` or the required page paths, not a new global theme.
- Per project convention, approved pages retain focused page CSS files such as `wwwroot/css/pages/admin-products.css`, `admin-categories.css`, `admin-audit-log.css`, and `admin-auth.css` only when necessary.
- Do not mix Bootstrap compatibility selectors into new Al-Amwaj components.

### JavaScript

- Vanilla JS only, organized by page/component responsibility.
- Proposed files: `wwwroot/js/components/admin-shell.js`, `admin-dialog.js`, `admin-feedback.js`; and `wwwroot/js/pages/admin-products.js`, `admin-product-editor.js`, `admin-categories.js`, `admin-audit-log.js` as needed.
- Each module initializes from `data-*` hooks and tolerates the component being absent.
- No inline handlers/scripts. Data required by JS should be encoded in `data-*` attributes or safe JSON script data with an approved CSP approach; do not build executable strings.
- Keep destructive requests as normal antiforgery POST forms unless a documented JSON antiforgery contract exists.

### Legacy coexistence

Because disabled retained modules still depend on Bootstrap, implementation must choose one of two explicit boundaries: a new Al-Amwaj layout for approved live screens and the legacy layout for disabled screens, or migrate every retained screen before removing Bootstrap from the shared layout. The first is the smaller authorized UI phase. The final desired single-shell migration for every legacy module is outside this audit’s implementation scope.

## 23. Exact Screen Hierarchy

```text
Admin
├── Authentication
│   ├── Sign in
│   └── Forbidden
├── Shell (authenticated Admin/Developer)
│   ├── Sidebar
│   │   ├── Products [capability]
│   │   ├── Categories [capability]
│   │   └── Audit Log [new capability required]
│   ├── Top bar
│   │   ├── Breadcrumb/page title
│   │   └── Identity menu
│   │       └── Logout (POST)
│   └── Content
│       ├── Products
│       │   ├── List/search/page
│       │   ├── Add
│       │   ├── Edit
│       │   │   └── Independent stock adjustment
│       │   ├── Delete eligibility/confirmation
│       │   └── Undo feedback/recovery
│       ├── Categories
│       │   ├── List/page
│       │   ├── Add
│       │   └── Edit
│       └── Audit Log
│           ├── Filtered list/page
│           └── Read-only event details
└── Retained capability-controlled modules (not deleted)
    ├── Dashboard
    ├── Orders
    ├── Quick Sales/POS
    ├── Settings
    └── Users
```

## 24. Exact Admin Flows

### Authentication and logout

1. Unauthenticated request to `/Admin/...` redirects to `/Account/Auth` with a local return URL.
2. User submits phone, password, and optional Remember Me.
3. Invalid credentials return the same generic error and preserve only non-sensitive input.
4. Authenticated Admin/Developer returns to the validated local URL; insufficient role reaches Forbidden.
5. User invokes Logout from the identity menu; POST plus antiforgery signs out and redirects according to the existing boundary.

### Product list/add/edit

1. Enter Products from capability-filtered nav.
2. Search/filter through GET; page links preserve current query.
3. Add opens editor with empty stable preview; Edit loads current metadata/images/prices/status.
4. User sets required data, independent currencies, Active, optional company/description, and up to three ordered images with one primary.
5. Save performs client convenience checks then authoritative server validation.
6. Failure returns the editor with state/errors and summary focus; success redirects to list/edit and shows the success banner.
7. Stock adjustment, when enabled, is submitted separately and never piggybacks on metadata save.

### Product delete/undo

1. Delete trigger requests/uses authoritative eligibility.
2. Referenced by Order/Sale: show blocked explanation; no destructive action.
3. Unreferenced: open accessible confirmation with entity details.
4. Confirm POST creates snapshot and deletes/archives atomically.
5. Redirect/list refresh shows success banner and Undo with expiry.
6. Undo POST restores from snapshot if server permits, then announces success; any conflict/expiry is explicit.

### Category

1. Enter Categories, page through results, choose Add or icon-only Edit.
2. Submit required name plus optional description/image.
3. Failure returns fields/errors; success redirects with banner.
4. No deletion path is exposed.

### Audit Log

1. Enter Audit Log if capability permits.
2. Apply GET filters; server returns deterministic paged results.
3. Open a read-only detail disclosure/dialog for a selected event.
4. Close returns focus to the originating row control.

## 25. Recommended Implementation Sequence

1. **Contract gate:** confirm Product image, dual-currency, Active, delete-eligibility/snapshot/undo, and Audit Log contracts. Do not start their dependent UI against invented fields.
2. **Shell boundary:** introduce Al-Amwaj/Tailwind/Cairo Admin shell for approved screens while isolating retained Bootstrap-dependent screens.
3. **Shared primitives:** navigation, top bar, feedback banner, pager, accessible dialog, field/error patterns.
4. **Authentication presentation:** isolate and align login/forbidden screens without changing the completed auth behavior.
5. **Categories:** list/add/edit and remove deletion affordances; keep capability checks.
6. **Products list:** target search/table/mobile/paging and icon actions after read model exposes both prices/status/primary image/deletion eligibility as appropriate.
7. **Product editor:** shared form, independent prices/status/stock, image manager, fixed preview.
8. **Deletion and Undo:** only after transactional server endpoints and snapshot semantics exist.
9. **Audit Log:** only after read model, authorization, sanitization, and paging/filter contracts exist.
10. **Accessibility/responsive verification:** keyboard-only, screen-reader announcements, focus order/traps, RTL icons, zoom, touch sizes, reduced motion.
11. **Legacy isolation audit:** verify hidden modules remain reachable only when capabilities enable them and remain functional under their preserved legacy asset shell.
12. **Dependency cleanup:** remove Bootstrap/Yaqut/jQuery from the approved live shell once no approved screen consumes them; do not delete assets still used by retained modules.

## 26. Files Expected to Change in a Later Implementation

### Expected presentation files in a later authorized implementation

- `Areas/Admin/Views/Shared/_AdminLayout.cshtml` or a new approved-scope Admin layout with an explicit legacy layout split.
- `Areas/Admin/Views/Shared/_AdminPager.cshtml`.
- New shared Admin partials described in section 21.
- `Views/Account/Auth.cshtml` and `Views/Account/Forbidden.cshtml` for presentation only.
- `Areas/Admin/Views/Products/Index.cshtml`, `Create.cshtml`, `Edit.cshtml`, and potentially `trash.cshtml` depending on the final snapshot contract.
- `Areas/Admin/Views/Categories/Index.cshtml`, `Create.cshtml`, `Edit.cshtml`.
- New `Areas/Admin/Views/AuditLog/Index.cshtml` and optional detail partial after the server contract exists.
- Focused new/replacement assets under `wwwroot/css/pages/`, `wwwroot/css/components/`, `wwwroot/js/pages/`, and `wwwroot/js/components/`.
- Tailwind source/output only through the existing build workflow.

### Backend files that would require a separate, explicit implementation phase

- Product/Admin view models and controller projections for three ordered images, primary image, YER/SAR, Active, and delete eligibility.
- Product deletion/undo service and routes, snapshot persistence, authorization, concurrency, and audit emission.
- Category endpoint hard prohibition if “deletion prohibited” is a security/business rule rather than UI policy.
- Audit Log model/query/service/controller/capability contract.
- Landing-route logic if `/Admin` must no longer resolve to a disabled Dashboard.

These are identified dependencies, not authorized changes in this audit.

## 27. Files That Must Remain Untouched Now

- All application source, views, styles, scripts, models, controllers, services, migrations, data, configuration, and tests except this report.
- In particular, Orders, Quick Sales/POS, Settings, Users, Dashboard, their routes, and their persisted behavior must not be deleted merely because they are disabled.
- Existing user-owned untracked files (`AGENTS.md`, `DESIGN-SYSTEM.md`, project plan/handoff files) must remain unchanged.

### Current audit mutation manifest

Only `Database/Design/ADMIN-UI-AUDIT-DESIGN.md` is created by this audit. No application code, dependency, configuration, database object, or Git state is modified.

## 28. Critical Risks / Blockers / Unknowns

| Risk | Impact | Mitigation/gate |
|---|---|---|
| Removing Bootstrap from the only Admin layout breaks retained disabled screens | High | Use explicit approved/legacy layout boundary or migrate all consumers in a separately authorized phase |
| UI built before Product/Audit contracts invents fields and semantics | High | Contract gate first; use the exact unknown markers in this report |
| Current product “delete” destroys image and has no undo | Critical | Do not expose target delete UX until snapshot/eligibility endpoint is transactional and tested |
| Category delete hidden only in UI but endpoint remains callable | High | Separate backend phase must deny/remove mutation if prohibition is authoritative |
| Capability state changes between render and submit | Medium | Server rechecks every action and UI handles 403 cleanly |
| Dual currency confused with current retail-size pricing | High | Separate domain fields and labels; no client conversion |
| Product Active remains coupled to deleted-image sentinel or stock | High | Introduce explicit Active contract and test all four combinations |
| Multi-image validation failure loses selection/order | High | Stable token/ID contract and server round-trip model before UI implementation |
| Audit details leak secrets/personal data | Critical | Server-side allowlist/redaction, least-privilege capability, no raw object dumping |
| Native dialog accessibility varies or focus behavior regresses | Medium | Explicit trap/Escape/return tests and progressive fallback |
| Tailwind purge omits dynamic classes | Medium | Keep complete class literals/safelist where necessary and test production CSS build |
| Duplicate global/page CSS causes precedence regressions | Medium | New namespace/layout boundary; remove dependencies only after consumer inventory |
| `/Admin` still lands on disabled Dashboard | Medium | Define enabled landing-route behavior before shell cutover |
| “Live enabled” modules differ from source assumptions | Medium | Runtime capability evidence required; never hard-code the stated environment state |

## Readiness Conclusion

The current UI is ready for a scoped visual migration of the Admin shell, authentication presentation, and Category list/add/edit once a legacy-layout coexistence decision is made. The Product list can be restyled around current data, but the full requested Product editor, three-image workflow, independent YER/SAR, explicit Active status, reference-aware deletion, snapshot, and 24-hour Undo are **not UI-ready** against the checked-out source. The Audit Log is also **not UI-ready** because its entire server/read contract is absent.

Implementation should therefore begin only after the section 25 contract gate, and should preserve capability-controlled legacy modules rather than delete or accidentally break them.
