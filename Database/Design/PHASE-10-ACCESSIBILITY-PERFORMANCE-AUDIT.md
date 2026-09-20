# Phase 10 — Accessibility / Performance Audit

**Status:** Ready for a separately approved implementation phase, subject to the P0 decisions in section 17.
**Audit mode:** Read-only source and repository inspection. No browser, Lighthouse, database, network, or production measurements were performed.
**Audited worktree:** `D:\GitHub Repo\LogiCore-Team\Al-Amwaj-Admin-Products`
**Branch / HEAD at audit start:** `admin-products-development` / `168e3de98cc13e67fa275ecf6771d989ff540a6e`

## 1. Executive summary

The current public storefront and the new Phase 9 Admin surface have a strong accessibility foundation: Arabic RTL documents, one Cairo family, semantic landmarks, labeled forms, visible focus treatments, 44px controls, responsive server-rendered layouts, lazy product images with intrinsic dimensions, accessible empty/error states, and complete focus management in the cart and Admin delete dialog. The new surfaces have no Bootstrap, jQuery, CDN, or inline-script dependency.

Two P0 gaps require an explicit decision before implementation:

1. The approved success color `#1E8E3E` produces only **4.21:1 against white** and **3.98:1 against `#F6F9FC`**. Current success-button text and availability text therefore fail the 4.5:1 WCAG AA threshold for ordinary text.
2. Category uploads are converted to WebP and bounded to 600×600, but the general category path accepts input up to 5MB and does not enforce an 80KB encoded-output ceiling. This does not satisfy the binding site-wide media budget.

The largest verified first-load opportunity is Cairo: `cairo-variable.ttf` is 599,548 bytes (181,398 bytes under a local Brotli estimate), is not preloaded, and is served under a one-year immutable font rule using an unversioned URL. The public shell otherwise has a compact live payload: Tailwind is 24,766 raw bytes / about 4,736 Brotli bytes, and the required cart script is 43,725 raw / about 6,831 Brotli bytes.

There are 24 proven zero-consumer legacy public CSS/JS files totaling 518,011 bytes and at least three proven zero-consumer raster images totaling about 2.55MB. They do not affect current page transfer because no active view requests them, but they increase deployment size and confusion. They are safe cleanup candidates only after repeating the reference scan immediately before deletion.

No confirmed N+1 query was found in the current storefront or migrated Admin screens. Storefront catalog queries project data, paginate product lists, use `AsNoTracking`, and cache shared metadata/showcase data. Dashboard queries are capability-gated. Search queries using leading-wildcard `ILIKE`/`Contains` remain a scale-sensitive risk requiring measurement before any database change.

## 2. Scope

Audited:

- Public header, search, hero, category chips, product cards/grid, catalog list, product detail, cart drawer, quantity controls, toast, WhatsApp fallback, footer, 404/error/unavailable screens.
- Admin authentication, Dashboard, Products, Product forms/image manager, Categories, Audit Log, delete/Undo feedback, sidebar, topbar, shared pager/validation/dialog components.
- Phase 9 legacy isolation for Orders, Quick Sales, Settings, Users, and Product trash, without proposing their redesign inside this phase.
- Active CSS/JavaScript/font/image requests, repository asset inventory, static caching/compression configuration, and UI-facing EF queries.

Not performed:

- Browser rendering, assistive-technology testing, Lighthouse, axe, network throttling, Core Web Vitals, production header inspection, production image inventory, or database query plans.
- Source, configuration, schema, dependency, Git, or database mutation.

## 3. Source-of-truth documents

- `AGENTS.md`
- `DESIGN-SYSTEM.md`
- `PROJECT-PLAN.md`
- `PROJECT-PLAN (1).md`
- `Database/Design/ADMIN-UI-AUDIT-DESIGN.md`
- `Database/Design/ADMIN-UI-IMPLEMENTATION-PLAN.md`
- Current Phase 6–9 implementation in the audited worktree.

Where the older project plans number Accessibility/Performance differently, the user's current instruction establishes this work as Phase 10. Existing Phase 9 decisions, including the adaptive 5/10 Admin pager and legacy-shell isolation, remain authoritative.

## 4. Accessibility findings

### Requirements already satisfied

- All active layouts declare `<html lang="ar" dir="rtl">`.
- New public/Admin/auth surfaces use Cairo and visible `focus-visible` treatments.
- Public and Admin controls generally meet the 44px minimum through `min-h-11` or `min-block-size: 2.75rem`.
- The public cart implements modal semantics, background `inert`, focus trapping, Escape close, focus restoration, body-scroll locking, meaningful dynamic quantity labels, and a polite live region.
- The add-to-order toast is `role="status"`, `aria-live="polite"`, atomic, and pauses dismissal on hover/focus.
- Product cards and catalog grids use list/article/heading structure; product images have alternate text, fallback behavior, width/height, lazy loading, and async decoding.
- Forms reviewed have visible or screen-reader labels; Admin native-validation summaries and errors are associated with fields.
- The Admin delete dialog has native `<dialog>` semantics, an accessible name/description, focus trap, Escape handling, trigger-focus restoration, and double-submit protection.
- Admin feedback distinguishes polite success from assertive error and protects Undo submission from repeats.
- Audit Log uses a semantic table and `<time datetime="...">`.
- Admin desktop tables retain table semantics and become labeled records at the approved mobile breakpoint.
- Decorative icons are consistently hidden from assistive technology in the new surfaces.
- Reduced-motion rules exist for public interactions and new Admin components.

### Violations and risks

| ID | Priority | Location | Issue and evidence | Impact | Minimal proposed fix | Verification | Safe without business change? |
|---|---|---|---|---|---|---|---|
| A11Y-01 | P0 | `Views/Shared/_ProductCard.cshtml`, `Views/Products/Details.cshtml`, `wwwroot/css/components/admin-components.css` | `#1E8E3E` is used for normal-size success text and white-on-success button feedback. Calculated contrast is 4.21:1 on white and 3.98:1 on `#F6F9FC`. | WCAG AA failure for ordinary text and explicit final contrast acceptance failure. | Approve a darker success token or restrict the existing color to non-text accents and use an AA text/background pairing. | Browser contrast audit plus automated axe/Lighthouse checks for every success state. | **Requires approval** because it changes a binding Design System color/use. |
| A11Y-02 | P1 | `Views/Shared/_Layout.cshtml`, `Views/Shared/_StatusLayout.cshtml` | Public and status layouts have no skip link, unlike the new Admin/auth shell. | Keyboard users must traverse sticky header controls on every public navigation. | Add a visible-on-focus skip link targeting `#main-content`; give status main the same stable target/focus treatment. | Keyboard-only traversal at all target widths. | Yes. |
| A11Y-03 | P1 | `Views/Shared/_Header.cshtml` | Desktop CSS reorders DOM children: DOM order is cart → logo → search, while desktop visual order is cart → search → logo. | Tab order can diverge from visual reading order. | Align DOM order with the final visual order and avoid breakpoint reordering that changes focus sequence. | Keyboard tab-order inspection at 390, 768, 1024, and desktop. | Yes, if visual placement remains unchanged. |
| A11Y-04 | P1 | `Areas/Admin/Views/Products/_ProductImageManager.cshtml`, `wwwroot/js/components/admin-product-images.js` | Every repeated image exposes identical names such as “تعيين كصورة رئيسية” and “إزالة الصورة”; no position/name distinguishes which image each control affects. | Screen-reader users cannot reliably identify the target image in a 2–3 image set. | Generate and maintain numbered accessible labels/descriptions (`الصورة 1 من 3`) as order changes. | NVDA/VoiceOver pass while setting primary, reordering, and removing images. | Yes. |
| A11Y-05 | P2 | `Areas/Admin/Views/Products/_ProductEditor.cshtml` and dynamic retail-row JS | Repeated retail-row remove buttons have identical labels and row inputs have no persistent row grouping/name after dynamic insertion. | Repeated controls are harder to distinguish non-visually. | Add a row group label/legend or numbered `aria-label` values and reindex them with model names. | Screen-reader form navigation with multiple rows. | Yes. |
| A11Y-06 | P2 | `Views/Shared/_Cart.cshtml` | The WhatsApp action opens a new tab but its accessible name does not announce that behavior. | Context change can surprise screen-reader/keyboard users. | Add visually hidden “يفتح في نافذة جديدة” text or include it in the accessible name. | Screen-reader link-list inspection. | Yes. |
| A11Y-07 | P2 | New Admin sidebar initial HTML | Sidebar starts with `aria-hidden="false"`; deferred JS corrects mobile state after parsing. | Before JS initialization, off-canvas navigation may briefly remain in the accessibility tree/focus order. | Render a no-flash initial state or initialize the mobile hidden/inert state before it becomes focusable without adding inline script. | Slow-CPU keyboard/AT test at 390px. | Yes, but implementation must preserve progressive enhancement. |

## 5. Performance findings

### Verified strengths

- Tailwind production output is minified and small: 24,766 bytes raw, about 5,450 gzip / 4,736 Brotli in local compression estimates.
- `cart.js` is deferred and uses delegated events for add-to-order actions rather than attaching one listener per product card.
- Public catalog pages are server-paginated at eight products.
- Admin Products, Categories, and Audit are paginated and project only required list fields.
- Response compression registers Brotli and Gzip and is enabled before static-file serving.
- Static assets rendered with `asp-append-version` receive one-year immutable caching through the `v` query check.
- Dynamic `/images/{type}/{file}` responses include 30-day caching, stale-while-revalidate, ETag/last-modified validation, and range support.

### Risks

| ID | Priority | Location | Issue and evidence | Impact | Minimal proposed fix | Verification | Safe? |
|---|---|---|---|---|---|---|---|
| PERF-01 | P1 | `wwwroot/fonts/cairo-variable.ttf`, `wwwroot/css/tailwind.input.css`, public/Admin layouts | Cairo is 599,548 bytes (about 181KB Brotli locally), not preloaded, and the CSS URL is unversioned while fonts receive one-year immutable caching. | Delayed text rendering/font swap and stale font risk after replacement. | Prefer a locally hosted WOFF2 variable subset with verified Arabic/Latin coverage, a content-versioned filename, and a carefully measured preload on layouts that use it. | Browser network waterfall, glyph regression set, LCP, FOIT/FOUT, cache-header test. | WOFF2/preload is safe if existing tooling can produce it; installing tooling or narrowing glyph coverage requires approval. |
| PERF-02 | P1 | `Views/Products/Details.cshtml` | The main detail image is above the fold but has `loading="lazy"`. It is a likely LCP candidate. | Browser may defer the principal image and worsen LCP. | After measurement, exempt only this above-fold primary image from lazy loading and consider `fetchpriority="high"`. | Lighthouse/WebPageTest at mobile throttling; confirm LCP element. | **Requires approval** because the binding media rule currently mandates lazy loading on all product images. |
| PERF-03 | P1 | `_AdminPager.cshtml`, `admin-shell.js` | First request defaults to 10. A mobile viewport replaces the URL with `pageSize=5`, causing a second navigation and second server query; crossing the breakpoint reloads again. | Avoidable latency, flash, bandwidth, and server work on mobile. | Preserve OD-01 for now; any cookie/client-hint/server negotiation must be separately approved and privacy/caching reviewed. | Mobile network trace and navigation timing. | **Requires approval** because OD-01 explicitly mandates the controlled query reload. |
| PERF-04 | P1 | Retained `_LegacyAdminLayout.cshtml` and Quick Sales/Orders/Settings/Users | Enabled legacy routes still load Bootstrap/Yaqut/font-delivery/layout assets; Quick Sales contains large inline presentation/behavior. | High route-specific CSS/JS/font parse and execution cost. | Keep isolation; schedule a separate retained-module migration rather than changing these screens during Phase 10. | Route-level Lighthouse/network profiles per retained module. | **Requires approval** as a new migration scope. |
| PERF-05 | P2 | Public legacy asset set listed in section 7/8 | 24 exact-path zero-consumer CSS/JS files total 518,011 bytes. | Deployment/cache inventory bloat and maintenance ambiguity, though no current transfer cost. | Repeat exact reference/build scan, then remove only confirmed zero-consumer files. | Build, route matrix, 404/network console, repository reference scan. | Yes. |
| PERF-06 | P2 | New `_AdminLayout.cshtml` | All four shared Admin scripts load on every migrated page even when a page has no dialog, feedback, or validation form. Combined raw size is about 19KB and Brotli estimate about 4KB. | Extra requests and parse/init work, modest because scripts are cached/deferred. | Measure first; conditionally load page-relevant components or create one dependency-free minified shared entry while preserving separation of responsibilities. | Network request count and coverage profile per Admin route. | Yes if no new dependency and behavior is unchanged. |
| PERF-07 | P2 | Local Lucide sprite and unversioned static logos | Sprite references use a plain `/images/icons/lucide-admin.svg`; several `<img>` logo references omit `asp-append-version`. Images have 30-day fallback caching. | Updated files can remain stale for up to 30 days. | Add deterministic file versioning or content-hashed filenames. | Cache-header and redeploy invalidation test. | Yes. |
| PERF-08 | P3 | Product cards/detail | Each product visual includes a second decorative logo `<img>` watermark in addition to the actual product image. | More DOM/image decode/compositing work; network bytes are mostly shared-cache hits. | Measure rendering cost; replace with a CSS decoration or remove only if visual approval permits. | Performance profile and visual regression. | Requires visual approval if appearance changes. |

## 6. Image audit

### Compliant behavior

- New Product uploads validate actual JPG/PNG/WebP content, limit input to 80KB, convert to WebP, cap dimensions at 600×600, and retry lower WebP quality until the 80KB output limit is met.
- Product lists/cards/detail and new Admin product images have fallbacks, alternate text, width/height, lazy loading, and async decoding.
- Primary image selection/order is deterministic and used by the Admin list.
- Dynamic image responses have ETag/last-modified and long browser caching.

### Findings

| ID | Priority | Location | Finding |
|---|---|---|---|
| IMG-01 | P0 | `Services/Image.cs`, `Areas/Admin/Controllers/CategoriesController.cs`, Category Create/Edit | Category images are resized to at most 600×600 and encoded WebP, but output is not constrained to 80KB. UI explicitly advertises a 5MB input limit. Approving the processing/UX change is required before enforcement. |
| IMG-02 | P1 | `Views/Products/Details.cshtml` | Main above-fold product image is lazy; see PERF-02. |
| IMG-03 | P2 | `Views/Shared/_RecentlyViewedCard.cshtml`, legacy Product trash | Legacy/unreferenced recently-viewed markup and retained trash images lack intrinsic width/height; current public detail does not request the old recently-viewed JS/partial. Preserve trash unless its legacy module is migrated. |
| IMG-04 | P3 | Category Create/Edit previews, Admin sidebar logos | Width/height is present, but `decoding="async"` is absent. These are small/local or user-selected previews, so impact is minor. |

Repository-only assets with no active runtime reference include `wwwroot/images/home/perfume-hero-golden-v1.png` (2,347,274-byte PNG, 1672×941), `wwwroot/images/yagot.png` (136,701-byte PNG, 1125×1824), and the legacy WhatsApp JPEG (65,282 bytes, 720×1280). `yaqut-logo.png` must be retained because legacy Admin and Quick Sales consume it. Deletion must be separately executed only after a fresh exact-reference scan.

The repository audit cannot prove compliance for existing live/uploaded files under external or `App_Data` storage. That requires a non-mutating inventory of actual served product/category images in an approved environment.

## 7. CSS audit

- Live public/status pages request only `tailwind.css`; no page-specific legacy stylesheet is loaded.
- New Admin requests Tailwind plus `admin-shell.css`, `admin-components.css`, and one page stylesheet. Authentication requests Tailwind, Admin components, and its page stylesheet.
- Tailwind's `content: ['./**/*.cshtml']` is correct and the output is minified. It also sees retained legacy markup, so a small amount of utility output may exist solely because of legacy views; the total remains modest.
- `admin-shell.css` and `admin-components.css` repeat some token declarations. This is a P3 maintainability/byte opportunity, not a second component system.
- The following current files have no exact `~/...` consumer in any Razor view and are proposed for zero-use cleanup: public `layout`, `home`, `categories`, `products`, `cart`, `account/profile`, and public `orders` CSS files listed in section 16. They are not shipped to current pages.
- Retained `yaqut-theme.css`, `admin/layout.css`, and module-specific Admin CSS are runtime dependencies of isolated legacy modules and must not be removed.
- No physical directional CSS was found in the new Admin/auth scope during Phase 9 verification. Public Tailwind markup uses logical `start/end/ms/me` for directional positioning.

## 8. JavaScript audit

- `cart.js` is the only JavaScript loaded by the public shell. It is deferred, guards absent elements, sanitizes stored cart state, delegates add-button clicks, and implements accessibility lifecycle correctly.
- Current public Home/Catalog/Detail Razor views do not reference the old `home/index.js`, `products/index.js`, `products/details.js`, `cart-drawer.js`, or `cart/index.js`. Their complex listeners/fetch paths are dormant and safe cleanup candidates after a repeat scan.
- New Admin scripts are dependency-free, deferred, and scoped by data attributes. Syntax was verified at Phase 9 completion.
- No duplicate hashes exist among current new Admin CSS/JS assets after Phase 9 cleanup.
- The approved adaptive pager intentionally calls `window.location.replace`; this is a measurable performance cost, not accidental duplicate logic.
- Retained legacy scripts and inline Quick Sales behavior remain isolated. Their migration is not a safe Phase 10 cleanup.

## 9. Font audit

- New public/Admin/auth/status surfaces declare only Cairo and use `font-display: swap`.
- The single live new-surface file is a local Cairo variable TTF supporting weights 200–1000.
- No new-surface Google Fonts/CDN request exists.
- The live font file is large and unversioned; PERF-01 applies.
- Tajawal, Cormorant Garamond, and Bootstrap Icons remain present only for retained legacy Admin presentation. They are not loaded by the new public/Admin/auth shells and cannot be deleted until those consumers migrate.

## 10. Responsive audit

Source-level checks found:

- Public header wraps search on mobile, product grids progress 1→2→3/4 columns, category chips intentionally scroll horizontally, and the cart becomes a 90dvh bottom sheet then a start-side desktop drawer.
- Public product detail becomes two columns at `lg`; intrinsic image aspect ratio and dimensions limit layout shift.
- Admin shell switches to an off-canvas sidebar below 1024px; tables become labeled mobile records below 768px; forms/image manager collapse to one column; dialogs constrain height to `100dvh - 2rem`.
- Dashboard has an explicit sub-400px rule, covering approximately 390px.
- Audit filters transition 3→2→1 columns and Audit/Product/Category records use the shared mobile table pattern.

No browser was run, so horizontal-overflow, zoom/reflow at 200%/400%, virtual-keyboard interaction, and actual focus visibility at 390/768/1024/desktop remain verification gaps. Retained legacy modules need separate responsive checks because their Bootstrap/Yaqut behavior is intentionally different.

## 11. Loading and perceived-performance audit

- Server-rendered public pages expose meaningful content without JavaScript; cart enhancement initializes from localStorage after deferred script execution.
- Empty, no-results, unavailable, forbidden, and error states are immediate server-rendered content.
- Product/catalog navigation uses normal GET navigation in the active markup; dormant AJAX catalog scripts are not loaded.
- Admin forms disable submissions and communicate pending state. Delete and Undo paths prevent repeated submits.
- The largest avoidable perceived delay candidates are the Cairo first load, product-detail lazy LCP candidate, and approved Admin adaptive-pager second navigation.
- No artificial loading screens are recommended.

## 12. Network and static-asset audit

Verified repository behavior:

- Brotli and Gzip response compression are registered and enabled for HTTPS.
- Query-versioned assets receive `public,max-age=31536000,immutable`.
- Fonts receive one-year immutable caching even without a versioned URL.
- Images receive 30-day caching with one-day stale-while-revalidate.
- CSS/JS fallback caching is one day with one-hour stale-while-revalidate.
- Dynamic product/category images provide cache-control, ETag, last-modified, and range support.
- Current new surfaces use local resources only; the only intentional external navigation is user-triggered WhatsApp.

Requires runtime verification:

- Actual production compression (`Content-Encoding`) and cache headers through the reverse proxy/CDN.
- HTTP/2 or HTTP/3 multiplexing.
- Cold/warm request counts and transferred sizes.
- Whether platform/CDN rules override application cache headers.
- Actual image response dimensions and byte sizes.

The CSP still permits several external script/style/font origins inherited from older infrastructure, although the new surfaces do not request them. Tightening CSP is a security-architecture task, not a Phase 10 performance cleanup.

## 13. Caching analysis

Current server-side caching:

- Home showcase uses `IMemoryCache`, a stampede lock, version-aware invalidation, and bounded queries.
- Catalog categories/brands/retail sizes share metadata caching and invalidation.
- Store settings use the existing memory-cache path.
- Dynamic images use validator-based browser caching.

Findings:

- `appsettings.json` uses `ProductDetailsMinutes` and `CategoryProductsMinutes`, while `BackendCacheOptions` exposes `CatalogMinutes`, `CategoriesMinutes`, and `SettingsMinutes`. Unmatched keys are ignored and defaults are used. This is P2 configuration drift; changing it can alter cache behavior and requires explicit configuration approval.
- Dynamic HTML has no response/output caching. Because capability/site state and Admin authentication affect responses, blanket caching is unsafe. Any output-cache proposal needs route-specific variation/invalidation design and approval.
- In-memory caches are process-local. Multi-instance production coherence cannot be inferred from source; invalidation/version behavior across instances must be verified before proposing distributed caching.

## 14. UI-query/backend performance audit

### Satisfactory patterns

- Storefront product lists use `Count`, `Skip`, `Take`, deterministic ordering, projections, `AsNoTracking`, and a fixed page size.
- Product details project one product rather than loading a full table; footer metadata is cached.
- Home queries use bounded `Take` values and cached DTO projections.
- Admin Product list projects only displayed values, including a scalar primary-image subquery.
- Admin Category product counts are expressed as a correlated projection, not an application-side N+1 loop; pagination remains server-side.
- Audit performs count + one page query + one batched actor-name query, not one actor query per row.
- Dashboard does not query Product or Category summaries when their capabilities are disabled.

### Findings

| ID | Priority | Location | Finding / minimal proposal |
|---|---|---|---|
| QUERY-01 | P2 | `ProductCatalogService.GetCatalogAsync`, Admin Product search | Leading-wildcard `ILIKE`/`Contains` across name/description/brand/category can become expensive as data grows and often cannot use ordinary B-tree indexes. Capture `EXPLAIN (ANALYZE, BUFFERS)` on a disposable production-shaped database before proposing trigram/full-text indexes. Any index/migration requires approval. |
| QUERY-02 | P3 | Admin Categories Index | Page/count plus a separate total-Products count is reasonable at current scope but adds one aggregate query. Keep until profiling shows it matters; do not remove approved summary data for optimization. |
| QUERY-03 | P3 | Home cold-cache path | New arrivals, hero, and best sellers are separate bounded queries, then metadata/settings caches are consulted. This is acceptable; do not parallelize them on one EF `DbContext`. Measure cold-cache TTFB before refactoring. |

No database schema or index change is justified from static inspection alone.

## 15. Consolidated priority list

### P0 — Critical

- **A11Y-01:** Success color use fails WCAG AA for normal text.
- **IMG-01:** Category output lacks the binding 80KB guarantee.

### P1 — High

- **A11Y-02:** Missing public/status skip links.
- **A11Y-03:** Desktop header visual and keyboard order diverge.
- **A11Y-04:** Product image-manager controls do not identify their image.
- **PERF-01:** 599KB unversioned Cairo TTF and no measured preload/WOFF2 strategy.
- **PERF-02:** Likely LCP product-detail image is lazy-loaded.
- **PERF-03:** Approved mobile pager causes a second navigation/query.
- **PERF-04:** Retained legacy Admin routes remain asset-heavy.

### P2 — Medium

- Repeated retail-row accessible names/grouping.
- New-tab announcement for WhatsApp.
- Mobile Admin sidebar pre-initialization accessibility state.
- Proven zero-consumer CSS/JS and large images.
- All shared Admin scripts loaded globally.
- Unversioned Lucide/logo cache invalidation.
- Category preview async decoding and legacy intrinsic-size gaps.
- Cache-option key drift.
- Scale-sensitive substring search, pending measured query plans.

### P3 — Low

- Duplicate decorative product watermark elements.
- Small shared Admin token repetition.
- Extra Admin Category aggregate query, pending measurement.
- Home cold-cache query sequence, pending measurement.

## 16. Safe implementation candidates

These can be implemented without changing business rules, after explicit approval to start implementation:

1. Add public/status skip links and verify focus targets.
2. Align public header DOM and visual focus order without visual redesign.
3. Add image-specific/position-specific accessible names in the Admin image manager and dynamic retail rows.
4. Announce the WhatsApp new-tab behavior.
5. Add safe async decoding to non-critical Admin previews/logos where useful.
6. Add versioning for the Lucide sprite and static logos.
7. Remove only the following proven zero-consumer public assets after repeating the scan:
   - CSS: `css/layout.css`, `css/home/index.css`, `css/categories/index.css`, `css/products/index.css`, `css/products/details.css`, `css/cart/index.css`, `css/account/profile.css`, and six `css/orders/*.css` files.
   - JS: `js/layout.js`, `js/home/index.js`, `js/products/index.js`, `js/products/details.js`, `js/cart-drawer.js`, `js/cart/index.js`, and six `js/orders/*.js` files.
   - Images: the unused perfume hero PNG, `yagot.png`, legacy WhatsApp JPEG, and standalone `logo.png` only after confirming it is not a deployment alias. Do not remove `yaqut-logo.png`.
8. Measure and then conditionally trim/bundle existing dependency-free new Admin scripts without introducing a library.
9. Add repeatable asset-budget checks for CSS/JS/image/font files.

## 17. Approval-required changes

1. Changing the binding success color or its documented usage to resolve A11Y-01.
2. Changing category upload/output limits and processing semantics, or converting existing stored category images.
3. Exempting the product-detail LCP image from the mandatory lazy-loading rule.
4. Changing OD-01 adaptive pager behavior.
5. Installing font-subsetting/conversion tooling or restricting Cairo glyph coverage.
6. Migrating retained Orders, Quick Sales, Settings, Users, or Product trash away from the legacy shell.
7. Adding output/distributed caching or changing cache durations/configuration.
8. Database indexes, migrations, full-text/trigram search, query-semantic changes, or schema work.
9. CDN/external image/font services or image-storage architecture changes.
10. Authentication, security middleware, CSP, or authorization architecture changes.

## 18. Proposed implementation sequence

1. **Decision gate:** approve an AA-compliant success treatment and the category 80KB enforcement/migration boundary.
2. **Accessibility markup pass:** skip links, header order, image-manager/retail-row names, new-tab announcement, and sidebar initial state.
3. **Image pass:** implement the approved category rule; inventory current served images read-only; decide the measured LCP exception.
4. **Font/cache pass:** create and verify versioned WOFF2/preload behavior without external delivery.
5. **Zero-consumer cleanup:** repeat scans, remove only approved orphan assets, build, and run the complete route matrix.
6. **Measured optimization:** Lighthouse/network/coverage/query-plan evidence before changing pager, shared Admin asset loading, HTML caching, or database search.
7. **Final acceptance:** browser/AT/responsive/performance regression matrix and static dependency scans.

## 19. Verification plan

### Automated/static

- Production Tailwind build, .NET build, JS syntax checks, `git diff --check`.
- axe-core or equivalent WCAG scan on every listed public/new Admin route.
- Contrast calculation for all token/background combinations and transient success states.
- Asset budget script: raw + gzip/Brotli sizes; fail on agreed thresholds.
- Image inventory: format, decoded dimensions, bytes, width/height attributes, lazy/async policy, broken/fallback URLs.
- Exact reference scan before each asset deletion.
- EF pending-model check with a safe non-live configuration; no migration generation.

### Browser/manual

- Lighthouse-style runs on mobile and desktop for Home, Catalog, Product Detail, Admin Login, Dashboard, Product list/form, Categories, Audit, Error, and Unavailable pages.
- Cold/warm cache network traces, request count, transferred bytes, TTFB, FCP, LCP, CLS, INP/TBT.
- Keyboard-only flow: skip link, header/search, cards, cart open/trap/Escape/restore, quantity/clear/WhatsApp fallback, every Admin form/menu/dialog/pager.
- NVDA or VoiceOver pass for live regions, validation, image manager, mobile table records, and Audit timestamps.
- Responsive viewport matrix: 390, 768, 1024, and desktop; also 200% and 400% zoom/reflow.
- Reduced-motion test at operating-system preference level.
- Slow CPU/network test for Admin sidebar initialization, adaptive pager, font swap, and cart initialization.

### Backend/runtime

- Use a disposable production-shaped database for route/query counts and query plans; never the live database.
- Confirm no N+1 through EF command logging for Home, Catalog, Product Detail, Admin Products, Categories, Dashboard, and Audit.
- Verify production-equivalent compression and cache headers through the actual reverse proxy separately; repository inspection alone cannot establish them.

## 20. Explicit out-of-scope items

- New features, redesigns, new analytics, new loading screens, or changes to ordering/business rules.
- Product/Category/Audit/Auth business behavior changes.
- Retained legacy module redesign.
- Database schema/index/migration work without separate approval.
- External CDN/font/image services or a new frontend/caching framework.
- Live database mutation, capability-state changes, stored-image conversion, or production deployment.
- Phase 9 commit/push/rebase/merge work.
- Security hardening unrelated to accessibility/performance; any observed configuration/security concerns require their own authorized audit.

## 21. Final readiness status

**PHASE 10 IMPLEMENTATION READINESS: READY WITH TWO P0 APPROVAL GATES.**

The safe markup and zero-consumer cleanup work can begin after this report is approved. The success-color correction and category 80KB enforcement must be decided explicitly first because one changes a binding Design System token/use and the other changes accepted media-processing behavior. Runtime performance claims remain intentionally unmade until the browser, production-header, stored-image, and disposable-database verification plan is executed.
