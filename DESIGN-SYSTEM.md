# Design System — Al-Amwaj (محلات الأمواج) — v1.0 FINAL
Fishing & marine equipment storefront — fully Arabic (RTL) — Razor Views + Tailwind CSS + Vanilla JS

> This file is the single, final reference. Every point below is one decisive decision — no open options.

---

## 0. Business Rules (fixed, non-negotiable)

- Catalog/ordering only — no customer login, no online payment gateway
- **Admin panel is the exception:** requires mandatory admin login (fully separate from the "no login" rule that applies to customers)
- Orders are finalized exclusively via WhatsApp at: `967777050905` (no `+`, no spaces — this is the only format used anywhere in the code)
- No personal owner name appears anywhere — the official label is "Sales & Customer Support"
- The phrase "Wholesale & Retail" appears only in: (1) the hero badge, (2) the mid-page trust banner — never inside individual product cards

---

## 1. Stack & Generation Rules

- ASP.NET Core MVC (.cshtml) + Tailwind CSS only (no Bootstrap) + Vanilla JS
- Tailwind `content` config must include `**/*.cshtml`, otherwise the build purges every class actually in use
- **When generating with any AI tool (v0, Antigravity, Codex, etc.):** explicitly request plain HTML + Tailwind classes only — **no** React/JSX/Next.js/useState/useEffect. Interactions must be described as Vanilla JS behavior (event listeners, class toggling, setTimeout) that can be dropped directly into `.cshtml`

---

## 2. Typography — Final decision: one font family only

- **Cairo (Variable Font)** — used for both headings and body text, differentiated only by weight (Regular/Medium/SemiBold/Bold/ExtraBold)
- The second font (Tajawal) has been dropped permanently to reduce the number of font files loaded and speed up LCP
- `font-display: swap` is mandatory on the font declaration

| Element | Size | Weight |
|---|---|---|
| H1 (Hero) | 56px (36px mobile) | ExtraBold |
| H2 (Section headings) | 36px (28px mobile) | Bold |
| H3 (Card headings) | 24px | SemiBold |
| Body | 16px | Regular |
| Price | 20px | ExtraBold |
| Small/Badges | 13px | Medium |

---

## 3. Colors — 60-30-10 (final decision, no alternatives)

| Ratio | Role | Hex |
|---|---|---|
| 60% | Background | `#FFFFFF` |
| 60% | Surface (cards / alternate sections) | `#F6F9FC` |
| 30% | Navy Primary (headings/header/footer) | `#0A2A50` |
| 30% | Text Secondary | `#6B7280` |
| 10% | Accent (links / active state) | `#1B5FA8` |
| 10% | **WhatsApp CTA** | `#15803D` (white text — WCAG AA contrast guaranteed) |
| — | Border | `#E3E9EF` |
| — | Text Primary | `#1A1A1A` |
| — | Success | `#1E8E3E` |
| — | Danger | `#D93025` |

**Critical note:** the light WhatsApp green (`#25D366`) is **forbidden as a button background** — it fails the contrast standard. It may only be used as a small icon accent, never as a background behind text.

---

## 4. Spacing / Radius / Shadow — Final decision

- Spacing scale: `4 / 8 / 12 / 16 / 24 / 32 / 48 / 64` px
- Radius for cards and input fields: `rounded-lg` (8px)
- Radius for Drawer/Toast/Modal: `rounded-xl` (12px)
- **No full pill/rounded shape** except for Badges only (`rounded-full`)
- Default shadow: `0 2px 8px rgba(10,42,80,0.08)`
- Hover shadow: `shadow-md` with `transition-shadow duration-200`

---

## 5. Form Elements — Final decision

- White background + `border border-slate-200` (explicit border, **not** a filled grey background)
- Focus: `focus-visible:ring-2 focus-visible:ring-[#1B5FA8] focus-visible:ring-offset-2`
- Minimum height `44px` for all input elements and buttons on mobile

---

## 6. Interactive States — Mandatory for every interactive element

Every button/link must define 4 states:
1. **Default**
2. **Hover** — slight color shift + `shadow-md`
3. **Active (Pressed)** — simple `scale-95`
4. **Disabled** — `opacity-50 cursor-not-allowed` (e.g., out-of-stock product)

All animations are restricted to `transform` and `opacity` only (GPU-accelerated) — **never** animate `width/height/background-color` directly, to avoid reflow.

---

## 7. Micro-Interactions — Final decision

### Adding a product to cart
1. The "Add to Order" button morphs for **1200ms** into: a `✓` icon + "Added" in `Success (#1E8E3E)` color — the state transition itself (fade) takes `200ms`
2. Header cart counter: a light `scale` (subtle bounce), `200ms` duration, on increment
3. **The Drawer does not auto-open** — a Toast appears instead

### Toast Component (final decision — no alternatives)
- **Background: white** (`bg-white shadow-xl rounded-xl border border-slate-100`) — not navy, to avoid a "warning" connotation
- **Position:** use logical `start/end`, not `left/right` — appears on the same side as the header's cart icon to create a logical visual link; on mobile: bottom-center
- Content: product thumbnail + "Added [name] to your list" + a "View Cart" button
- Timing: auto-dismisses after 4 seconds, **but the countdown pauses on hover/focus** (accessibility requirement)
- **Mandatory:** `role="status" aria-live="polite"` so screen readers announce the content automatically

### Admin: delete confirmation
- Centered modal + `backdrop-blur-sm bg-slate-900/40`
- Confirm button colored `Danger (#D93025)` — not an undocumented name like "status-danger"
- **Mandatory:** Focus Trap inside the modal + closable via `Escape` + focus returns to the triggering element after close

### Admin: save success
- A sliding top banner: "Changes saved successfully" in `Success` color

---

## 8. Adaptive Cart Drawer

- **Desktop:** Slide-over from the logical start side — `max-w-md`
- **Mobile:** Bottom Sheet covering 90% of viewport height
- Optional checkout fields: customer name, city — no other required fields

---

## 9. Media Spec

- Format: WebP only, max dimensions `600×600px`, max file size `80KB` per image
- `loading="lazy" decoding="async"` mandatory on all product images
- A fallback/placeholder image is mandatory for any product without an uploaded image

---

## 10. Accessibility Baseline (mandatory site-wide)

- `<html lang="ar" dir="rtl">` on every page
- Directional icons (arrows, back) mirrored for RTL (`rtl:rotate-180` or equivalent)
- Visible focus ring mandatory on every keyboard-interactive element
- Touch targets ≥ `44×44px` on all mobile touch elements

---

## 11. Empty / Error States (previously missing)

- Empty cart: simple illustration + guiding text + "Browse Products" button
- No search results: same pattern with different text
- WhatsApp redirect failure (user has no WhatsApp installed on mobile): fallback message showing the number as text with a "Copy Number" button

---

## 12. Page Blueprint — Homepage

1. **Header (Sticky):** logo + search + cart icon (with counter) — icons on the `start` side in RTL layout
2. **Hero:** "Wholesale & Retail" badge + heading + "Browse Equipment" button + secondary WhatsApp button
3. **Quick category chips:** 4 items (Navigation & Fish Finders, Boat Equipment, Rods & Reels, Nets & Bait)
4. **Product grid:** 1:1 cards, 1 column mobile → 2 tablet → 3-4 desktop
5. **Trust banner:** "Wholesale & Retail" + "Request Wholesale Quote" button
6. **Store features:** 4 icons (authenticity, pricing, delivery, consultation)
7. **Footer:** summary + category links + "Sales & Customer Support: +967777050905" (displayed with `+` for readability, but the `wa.me` link uses no `+`)

---

## 13. Admin Components

- Product/category table: light bottom dividers between rows (not full borders around every cell)
- Edit/delete buttons: Lucide icons only, no text, to save space
- Same radius/shadow as the public storefront — no separate design system for admin

---

## Development Plan

1. Structure — core pages
2. Components — Navbar, Product Card, Button, Footer, Toast
3. Responsive UI — all breakpoints
4. Interactions — Vanilla JS: cart (localStorage) + Toast + WhatsApp payload
5. Admin Pages — CRUD + Auth + Modals
6. Accessibility pass — aria-live, focus trap, contrast check
7. Performance pass — check image and font weights
8. Polish & Deploy
