# Task #6 — Website Performance Audit and Mobile Optimization

Audit date: 2026-09-29  
Production URL: `https://al-amwaj.onrender.com`

## A. Baseline

### Supplied production baseline

| Metric | Mobile | Desktop |
|---|---:|---:|
| Performance | Failed / very poor | 99 |
| FCP | 4.1 s | 0.3 s |
| LCP | `NO_LCP` | 0.5 s |
| TBT | `NO_LCP` | 0 ms |
| CLS | 0.008 | 0.003 |

### Independent live measurement during this audit

The mobile run detected a valid LCP and recorded: performance 71, FCP 4.009 s, LCP 4.168 s, TBT 0 ms, CLS 0.011, Speed Index 7.332 s, 27 requests, 1,676,661 transferred bytes, 1.081 s main-thread work, and 2.218 s document response time.

The desktop run was contaminated by locally injected Kaspersky browser code (about 163–175 KB and a render-blocking request), so its score is not a reliable production comparison. The supplied desktop baseline remains the authoritative desktop baseline.

Direct production requests showed:

- Initial sampled TTFB: 1.48 s.
- Five subsequent samples: 1.25 s, 0.68 s, 0.75 s, 0.69 s, and 0.73 s.
- Uncompressed HTML size: 181,721 bytes.
- Gzip response size: 21,132 bytes.
- Production returns `Content-Encoding: gzip` or `br` when the client advertises support.
- Versioned static files return `Cache-Control: public,max-age=31536000,immutable`.

## B. Root Causes

### 1. Mobile network throttling amplifies document latency

- File/component: Render-hosted ASP.NET Core response path.
- Cause: the measured document response was 2.218 s in the mobile Lighthouse run; warm direct requests were still 0.68–0.75 s from the audit location.
- Evidence: Lighthouse `server-response-time`; repeated production `curl` timing.
- Estimated impact: Lighthouse estimated 2.218 s potential FCP/LCP savings if initial response latency were eliminated. No individual application query was proven responsible.

### 2. A 599,548-byte TTF font sat on the critical rendering chain

- File: `AlAmwaj/wwwroot/css/tailwind.input.css` and generated `tailwind.css`.
- Resource: `fonts/cairo-variable.ttf`.
- Cause: the single full TrueType variable font included all glyphs and was discovered from render-blocking CSS.
- Evidence: the live dependency chain ended at the 600,980-byte transferred font around 5.035 s. `font-display: swap` was already correct, but the download still competed for constrained mobile bandwidth.
- Estimated impact: raw font payload reduced by 534,832 bytes (89.2%) by serving Arabic and Latin WOFF2 subsets totaling 64,716 bytes.

### 3. The mobile LCP hero was larger than its rendered requirement

- File: `AlAmwaj/Views/Home/Index.cshtml`.
- Resource: `images/hero-banner.webp` (84,036 bytes, 1376×768).
- Cause: mobile downloaded the desktop hero even though the measured rendered requirement was about 609×340.
- Evidence: Lighthouse image-delivery audit estimated 56,586 bytes of waste for this resource.
- Estimated impact: mobile hero payload reduced to 26,180 bytes (640×357), a 57,856-byte reduction (68.8%).

### 4. Storefront logo downloads were oversized

- Files: `_Layout.cshtml`, `_Header.cshtml`, `_Footer.cshtml`, and homepage category fallback markup.
- Resource: `al-amwaj-logo.webp` (40,154 bytes, 600×600).
- Cause: the same full-size logo was used for 32–122 px rendered slots.
- Evidence: Lighthouse estimated 38–40 KB waste per logo URL variant.
- Estimated impact: header/favicon payload is now 2,296 bytes (64×64); footer/touch/fallback payload is 11,892 bytes (192×192).

### 5. The original `NO_LCP` result was not caused by a missing or JavaScript-inserted element

- File/component: first homepage hero image.
- Evidence: deployed HTML contains the image in the initial response with `loading="eager"` and `fetchpriority="high"`; the independent live run detected it as LCP at 4.168 s. JavaScript main-thread blocking was 0 ms.
- Diagnosis: `NO_LCP` was a transient/incomplete audit capture under the slow mobile path, most plausibly when the run ended or errored before the hero produced a reportable paint. This is an inference from the valid current markup and successful repeated LCP detection, not a reproducible application defect.

### Investigated and not confirmed as root causes

- JavaScript: storefront scripts are at the end of `<body>`; dependency-sensitive cart scripts use `defer`; TBT was 0 ms and boot-up scripting was about 0.1 s.
- CSS volume: `tailwind.css` is already purged/minified at about 56 KB raw (about 15 KB transferred in the live run); homepage CSS is about 5 KB raw (2.6 KB transferred). Both are necessary render styles.
- Fonts: `font-display: swap` was already present; the problem was payload/format, not invisible text.
- Compression/caching: both are configured and verified in production.
- Third parties: the application did not request analytics/tracking resources. Kaspersky URLs in local Lighthouse reports were machine-injected audit contamination, not site code.
- Database: homepage/catalog/settings/promotion data already use memory caches and no exact slow query was proven. No database or schema change was made.

## C. Changes Made

| File | Exact change | Reason / expected benefit |
|---|---|---|
| `wwwroot/css/tailwind.input.css` | Replaced one full Cairo TTF face with Arabic and Latin variable WOFF2 faces and precise Unicode ranges. | Preserve Cairo and all weights while cutting critical font bytes by 89.2%. |
| `wwwroot/css/tailwind.css` | Regenerated minified Tailwind output. | Ship the new font declarations in production CSS. |
| `wwwroot/fonts/cairo-v31-arabic-variable.woff2` | Added official Cairo v31 Arabic subset. | 30,896-byte self-hosted Arabic font. |
| `wwwroot/fonts/cairo-v31-latin-variable.woff2` | Added official Cairo v31 Latin subset. | 33,820-byte self-hosted Latin/punctuation font. |
| `Views/Shared/_Layout.cshtml` | Preloaded the Arabic WOFF2 font; added a page-specific `ResourceHints` section; switched favicon/touch icon to sized variants. | Start the primary Arabic font early and avoid 600×600 logo downloads. |
| `Views/Home/Index.cshtml` | Added responsive hero preloads, a mobile `<source>`, accurate intrinsic dimensions, and sized category fallbacks. | Make the LCP resource discoverable in `<head>` and cut mobile hero bytes by 68.8% without lazy-loading it. |
| `Views/Shared/_Header.cshtml` | Uses the 64×64 logo. | Remove about 37.9 KB from the header logo request. |
| `Views/Shared/_Footer.cshtml` | Uses the 192×192 logo. | Preserve footer quality with a smaller payload. |
| `wwwroot/images/hero-banner-mobile-v1.webp` | Added 640×357 WebP variant at quality 82. | Mobile-specific LCP resource, visually checked against the original. |
| `wwwroot/images/al-amwaj-logo-64-v1.webp` | Added 64×64 WebP at quality 88. | Header/favicon-sized variant. |
| `wwwroot/images/al-amwaj-logo-192-v1.webp` | Added 192×192 WebP at quality 88. | Footer/touch/fallback-sized variant. |

No cart, wishlist, filters, pricing, WhatsApp, authentication, admin, database, or Control Panel logic was rewritten.

## D. Performance Results After Changes

The code is not deployed from this workspace, so a genuine post-change production Lighthouse result is not available. The following database-free localhost replay is useful for payload/LCP-element verification only. It is not directly comparable to production because its static server did not compress responses and the audit browser injected Kaspersky code.

| Metric | Mobile replay 390×844 | Desktop replay 1280×720 |
|---|---:|---:|
| Performance | 72 | 58 |
| FCP | 3.459 s | 3.345 s |
| LCP | 5.727 s | 5.907 s |
| TBT | 0 ms | 0 ms |
| CLS | 0.000 | 0.005 |
| Speed Index | 3.459 s | 3.345 s |
| Requests | 28 | 28 |
| Transferred bytes | 1,116,655 | 1,174,586 |
| Main-thread work | 624 ms | 602 ms |

The replay successfully detected LCP as the hero image. Its inflated LCP/score is dominated by the non-production replay environment and must not be presented as a production regression or improvement.

Measured deterministic payload changes:

- Cairo font: 599,548 bytes → 64,716 bytes total available subsets.
- Mobile hero: 84,036 bytes → 26,180 bytes.
- Header logo: 40,154 bytes → 2,296 bytes.
- Footer/touch logo: 40,154 bytes → 11,892 bytes.

## E. LCP Diagnosis

1. **LCP element:** the first hero `<img>` (`hero-banner.webp` on desktop and `hero-banner-mobile-v1.webp` on mobile).
2. **Why `NO_LCP` occurred:** the element exists in initial HTML and is not lazy or JavaScript-inserted. The current audit repeatedly detects it, so the earlier result was an incomplete/transient Lighthouse capture on the slow mobile path rather than missing page content.
3. **What changed:** the exact LCP URL is preloaded from `<head>`, mobile receives a 640×357 WebP, desktop retains the original, and intrinsic dimensions match the assets.
4. **Is LCP detected now:** yes in both the independent live audit and the final local replay. Production-after-deploy confirmation is still required.

## F. Regression Results

### Passed

- Release build: passed, zero errors (one pre-existing `OrderService.cs` CS1998 warning).
- Homepage at 390×844 and 1280×720: rendered correctly.
- RTL: `dir="rtl"` retained.
- Horizontal overflow: none at either tested viewport.
- Hero: correct visible image; next-slide control and indicator state passed.
- Cart: open, close, badge update, and add-product feedback passed in the browser replay.
- Wishlist: badge update and persisted selected state passed in the browser replay.
- Responsive navigation: mobile bottom navigation visible; desktop navigation/search visible; desktop bottom navigation hidden.
- Footer/map and WhatsApp links: present with their existing destinations/templates.
- Final rendered images: no broken final images after fallback handling.
- Browser console: no errors or warnings in the final UI pass.

### Source/build verified but not database-backed end-to-end locally

- Products page and filters (category, selected state, price range).
- Product details and recently viewed.
- Cart quantity/removal and WhatsApp checkout payload.
- Wholesale/developer WhatsApp launches.
- Authentication/admin/Control Panel integration.

These systems were not modified. Full local execution was blocked because the configured app requires database access; elevated execution with workspace database credentials was intentionally denied to avoid connecting to private/shared databases. The live deployment still demonstrates the existing routes, but it does not contain these local asset changes yet.

## G. Remaining Issues

1. **Post-deployment production measurement is pending.** Deploy this revision, warm the Render service, then run clean Lighthouse mobile and desktop tests without browser-security injection. Record FCP, LCP, TBT, CLS, Speed Index, request count, transferred bytes, and main-thread work.
2. **Render/network latency remains the largest measured factor.** Warm TTFB was 0.68–0.75 s and the mobile trace saw 2.218 s. This is partly hosting/network-side. Application caches are already present; query/schema changes are not justified without server-side timing or APM evidence.
3. **Secondary image opportunities remain.** The shared 1024×1024 product placeholder and some below-the-fold images can be given context-specific variants later. They were not changed because they are not the homepage LCP and doing so safely requires page-context-aware markup.
4. **The original 599,548-byte Cairo TTF remains in the repository but is no longer referenced by storefront CSS.** It can be removed in a later asset-cleanup change after checking any out-of-tree consumers; it does not affect runtime transfer now.
5. **SEO 82 and the best-practices 96 baseline were outside the measured mobile performance bottleneck.** No score-gaming changes were made.

## Recommended production verification command

Run Lighthouse from a clean browser/CI host after deployment, then compare three warmed runs rather than a single cold sample. A cold-start run should be recorded separately because the service is on Render's free plan.
