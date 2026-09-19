# Admin Authentication Audit — Analysis Only

Date: 2026-09-19

Scope: current repository source only; no database inspection, mutation, build, deployment, or runtime execution

Required final status: **ADMIN AUTHENTICATION AUDIT COMPLETE**

## 1. Executive summary

The current application has a custom cookie-authentication system, not ASP.NET Core Identity. Credentials are read from the separate `UsersDbContext`/`User` connection and roles/block state are read from `NeondbContext.UserSites` on the primary `MYDB` connection. `Admin` and `Developer` are string role values emitted as `ClaimTypes.Role`. Both roles are admitted to `/Admin`; Developer additionally bypasses site-state restrictions.

The core credential verification is recognizable and reasonably bounded: phone plus password, PBKDF2-SHA256 with a 16-byte random salt, 100,000 iterations, a 32-byte derived key, and fixed-time hash comparison. Login failures use one generic credential message, POST login has antiforgery validation, and the login policy is a five-attempt sliding window per apparent IP per minute.

The current implementation does **not** meet the approved Phase 9 behavior. The major confirmed findings are:

- `Views/Account/` is empty in the current checkout. There is no `Auth.cshtml` or other login view, so the login UI is not currently renderable or auditable as an existing page.
- Every issued application cookie is persistent for seven days. There is no Remember Me field in `LoginModel`, no POST parameter, and no dynamic `IsPersistent`/expiry behavior. Because sliding expiration is enabled, this is a rolling seven-day ticket, not a clearly bounded seven-day absolute lifetime.
- The GET entry point is `/Account/Auth`, but credentials are posted to `/Account/Login` by convention. Admin sign-in is inferred only from a local `returnUrl` beginning with `/Admin`.
- Default post-login routing is role-dependent: Admin goes to the Dashboard, but Developer goes to `/Home/Index`. The previous statement that the default destination is Dashboard is therefore only partially true.
- Most Admin controllers apply `SiteStatusFilterAdmin`, which denies Admin during Offline/expired state and redirects to the generic maintenance page. This contradicts the approved requirement that Admin retain Admin-area access during maintenance and see an Admin-specific subscription-expiration reason. `OrdersController` omits this filter, producing inconsistent Admin-area behavior. Developer bypass is present.
- Role/block revalidation runs on authorized endpoints and `/Admin` paths, but is deliberately skipped on unprotected storefront endpoints. A Developer cookie whose database role is later revoked or blocked can therefore retain Developer storefront bypass until a protected/Admin request forces validation or the rolling cookie expires.
- Browser 401 and 403 handling both point to `/Account/Auth`; Admin-specific middleware also redirects a forbidden browser request to that same route without preserving a return URL or explaining denial. JSON/AJAX responses correctly distinguish 401 from 403.
- Logout supports safe POST plus unsafe GET. GET logout permits cross-site forced logout. Logout deletes the current browser cookie but there is no server-side ticket store/security stamp, so it cannot revoke a copied cookie.
- No account lockout exists. The IP limiter can be bypassed if clients can supply trusted forwarded headers directly, because all proxy/network trust lists are cleared. Whether the production edge reliably strips untrusted forwarded headers **Cannot determine from current source.**
- Plaintext database credentials are present in tracked configuration and a connection-string fallback is embedded in `UsersDbContext.OnConfiguring`. Values are intentionally not reproduced here. This is a confirmed secret-management defect requiring rotation and external configuration; it does not justify replacing the existing context or identity schema.

No source file, database, migration, user, role, password, capability state, commit, deployment, or Git state was changed. The only created artifact is this report.

## 2. Current authentication architecture

| Concern | Current implementation | Evidence | Classification |
|---|---|---|---|
| Authentication framework | ASP.NET Core cookie handler with custom controller/database logic | `Program.cs:120-212`; `Controllers/AccountController.cs` | Confirmed |
| Application scheme | `CookieAuthenticationDefaults.AuthenticationScheme` (`Cookies`) | `Program.cs:120-121`; `AccountController.SignInUserAsync` at `1033-1043` | Confirmed |
| Login entry | GET `/Account/Auth` | `Program.cs:123`; `AccountController.Auth` at `98-123` | Confirmed |
| Credential submit | POST `/Account/Login` under conventional routing | `AccountController.Login` at `140-213`; route pattern `Program.cs:505-508` | Confirmed |
| Credential store | `UsersDbContext.Users`, table `users`, configured by connection `User` | `Program.cs:263-272`; `Data/UsersDbContext.cs:17-60` | Confirmed |
| Role/block store | `NeondbContext.UserSites`, table `UserSite`, configured by `MYDB` | `Program.cs:248-257`; `Models/NeondbContext.cs:48,593-613` | Confirmed |
| Role form | Case-sensitive string values `Customer`, `Admin`, `Developer`; emitted as role claim | `UsersController.ChangeRole` at `144-153`; `AccountController.cs:1018-1025` | Confirmed |
| Disabled form | `UserSite.SearchNameSyncVersion == 1` is used as the blocked flag | `AccountController.cs:183-187,1013-1016`; `Models/UserSite.Extensions.cs:22` | Confirmed |
| Authorization | Controller attributes plus custom `/Admin` path middleware; no named authorization policies | `Program.cs:435-490`; Admin controller declarations | Confirmed |
| Module availability | Existing `ICapabilityEvaluator` checks; no second module-toggle system | Admin controllers and `_AdminLayout.cshtml:5-16` | Confirmed |

`NeondbContext` also maps a primary-database `users` table (`Models/NeondbContext.cs:46,565-590`), but the current login path explicitly queries `_dbUser.Users`; it does not use that primary legacy entity for credentials.

## 3. Authentication flow

### Phone/password flow

1. A browser requests `/Account/Auth`, usually after `/Admin/...` middleware redirects it with an escaped local return URL (`Program.cs:453-468`).
2. `AccountController.Auth` sanitizes the return URL with `GetRedirectUrl`, infers Admin intent from the `/Admin` prefix, checks capability availability, and redirects an already-authenticated caller (`AccountController.cs:98-123,901-925`).
3. The form is expected to POST to `/Account/Login`; the POST is protected by antiforgery and the `Auth` rate-limit policy (`AccountController.cs:140-143`). The current checkout has no view that supplies this form.
4. `Login` trims the phone, validates nonempty phone/password, deterministically encrypts the phone with `HashPhone`, and looks up the credential row in `UsersDbContext.Users` (`154-169`).
5. `VerifyHashedPassword` parses `salt:hash`, derives PBKDF2-SHA256 with 100,000 iterations, and compares with `CryptographicOperations.FixedTimeEquals` (`1073-1085`).
6. The primary database is queried for the matching `UserSite`. A blocked row is refused. A missing row may be created as `Customer` (`176-200`).
7. `SignInUserAsync` re-reads/creates `UserSite`, refuses blocked state, creates identifier/name/mobile/role/block-version claims (and email when available), and issues the application cookie (`993-1043`).
8. Admin with the default/home return URL is redirected to `/Admin/Dashboard/Index`; Developer is not included in that special case and follows the sanitized return URL, normally `/Home/Index` (`207-212`).
9. Requests under `/Admin` are checked by custom middleware for authentication and Admin/Developer role, then by endpoint authorization, capability checks, and—except Orders—`SiteStatusFilterAdmin` (`Program.cs:435-490`).

### Google path affecting Admin/Developer

The shared Account controller also permits a verified Google email to sign in any matching credential row, including a row whose `UserSite` role is Admin or Developer. It is gated by the **customer** Google-login capability, not an Admin-specific decision (`AccountController.cs:217-348`). This means the statement “authentication currently uses phone/password” is incomplete for Admin/Developer accounts with a matching verified email. Whether Google authentication should remain valid for privileged roles requires an explicit product/security decision.

## 4. User and role model

- Credential identity: `Models.UsersDatabase.User` contains `Id`, `Name`, deterministically encrypted `Phone`, `Passwordhash`, creation time, and optional email (`Models/UsersDatabase/User.cs`). Admin and Developer are not separate credential tables.
- Authorization identity: `Models.UserSite` links by `UserId` and stores nullable `Role` plus `SearchNameSyncVersion` (`Models/UserSite.cs`). There is no database foreign key across the two separately configured databases in the inspected model.
- Admin/Developer representation: database role strings in `UserSite.Role`, copied into `ClaimTypes.Role`. They are not ASP.NET Identity roles and not boolean flags.
- Allowed role-management values: `Customer`, `Admin`, and `Developer`; only an existing Developer may grant or alter Developer status. Logic also attempts to preserve the last privileged account (`Areas/Admin/Controllers/UsersController.cs:128-220`).
- Disabled users: `SearchNameSyncVersion == 1` is treated as blocked during password login, Google login, cookie issuance, and protected/Admin principal validation.
- Deleted credential row: login fails because credential lookup returns null. For an already-issued cookie, `OnValidatePrincipal` checks `UserSite` but does not check `UsersDbContext.Users`; deleting only the credential row does not immediately invalidate an existing cookie. This is **Partially implemented** lifecycle invalidation.
- Missing `UserSite`: phone login can create a default Customer row. A privileged login cannot arise from a missing role row. Existing cookies are rejected on protected/Admin requests when the row is absent.
- Role claim freshness: Admin requests re-query `UserSite` and reject role mismatches. Unprotected storefront requests skip validation, so Developer bypass can use a stale role/block claim. This is a confirmed privilege-staleness gap.

No live user rows, live role values, or live disabled/deleted account states were inspected. Their current production contents **Cannot determine from current source.**

## 5. Cookie and session behavior

| Property | Application cookie | Finding |
|---|---|---|
| Name | `AlAmwaj.Auth` | Confirmed (`Program.cs:125`) |
| HttpOnly | `true` | PASS (`Program.cs:126`) |
| Secure | `SameAsRequest` | PARTIAL: secure on HTTPS, but not forced `Always` (`Program.cs:127`) |
| SameSite | `Lax` | Confirmed (`Program.cs:128`) |
| Global expiry option | 60 minutes | Present but superseded for issued login tickets by explicit `ExpiresUtc` (`Program.cs:129`) |
| Issued ticket | Persistent, `ExpiresUtc = now + 7 days`, refresh allowed | Confirmed (`AccountController.cs:1035-1041`) |
| Sliding | `true` | Confirmed; makes the seven-day ticket renewable (`Program.cs:132`) |
| Server-side ticket store | None configured | Not present |
| Authentication session fixation | No server session identifier is promoted into the auth ticket; successful sign-in issues a new protected cookie | No direct fixation path found from source |
| Registration session | Separate `AlAmwaj.RegSession`, 30-minute idle timeout, HttpOnly and essential | Outside privileged auth, but shared Account flow uses it (`Program.cs:83-90`) |

An absolute seven-day ceiling is not enforced while sliding renewal remains enabled. Exact browser behavior after clock changes, key loss, or a multi-instance data-protection deployment **Cannot determine from current source/runtime evidence.** Data-protection keys are configured to persist in the primary database (`Program.cs:259-261`).

## 6. Remember Me analysis

| Question | Answer | Evidence | Status |
|---|---|---|---|
| Does current login UI expose Remember Me? | No current login UI file exists, so no control exists in current source | Empty `Views/Account/`; no repository match for `RememberMe`/Arabic equivalent | GAP |
| Does POST receive it? | No | `LoginModel` has only `Phone` and `Password`, `AccountController.cs:1087-1091` | GAP |
| Does authentication honor it? | No | `Login` passes no persistence choice to `SignInUserAsync` | GAP |
| Is `IsPersistent` dynamic? | No; always `true` | `AccountController.cs:1035-1039` | GAP |
| Is lifetime dynamic? | No; explicit seven days for every sign-in | Same evidence | GAP |
| Does unchecked login become browser-session-only? | No | Same evidence | GAP |
| Does logout remove the current cookie? | Yes, both logout actions call `SignOutAsync` | `AccountController.cs:655-676` | PASS with limitations |
| Is seven-day persistence incorrectly applied to every login? | Yes, including Google and profile re-sign-in | All paths call the same `SignInUserAsync` | GAP |

Exact required future behavior: pass a bound boolean from the login form into credential POST and then cookie issuance. Checked should set `IsPersistent = true` with a seven-day expiry. Unchecked should set `IsPersistent = false` and omit a persistent `ExpiresUtc` so the browser treats it as a session cookie. A decision is still needed on whether the checked seven days are absolute or sliding; the safest literal reading is an absolute seven-day maximum.

## 7. Password and security analysis

| Finding | Classification | Evidence / impact |
|---|---|---|
| PBKDF2-SHA256, 100,000 iterations, 16-byte random salt, 32-byte hash | Confirmed | `HashPassword`, `AccountController.cs:1046-1052` |
| Constant-time derived-key comparison | Confirmed | `VerifyHashedPassword`, `1081-1084` |
| Hash format carries algorithm/version/iteration metadata | Not present | Stored format is only Base64 salt plus Base64 hash; algorithm parameters are hard-coded |
| Malformed stored hash handled safely | Not present | Base64/length errors are not caught in `VerifyHashedPassword` and can produce a 500 |
| Generic invalid-credential response | Confirmed | Same message for absent user and wrong password, `169-173` |
| Comparable work for absent user and wrong password | Not present | Absent-user branch skips PBKDF2, leaving a timing-enumeration signal |
| Account lockout | Not present | No per-account failure counter, lock timestamp, or lockout service found |
| Blocked account enforcement | Partially implemented | Strong on login/protected/Admin requests; stale Developer cookie can bypass on public unprotected endpoints |
| Phone lookup protection | Partially implemented | Deterministic AES enables lookup, but uses a fixed IV and insecure built-in fallback key/IV when configuration is missing (`1055-1070`) |
| Secret management | Confirmed defect | Plaintext DB credentials exist in tracked appsettings files and `UsersDbContext.OnConfiguring`; values omitted |
| Privileged Google login | Partially implemented / needs decision | Verified matching email can issue the same privileged cookie; governed by customer Google capability |
| Password-change cookie revocation | Not present | Principal validation does not compare password/security version; old cookies survive password reset until other invalidation/expiry |

The approved instruction is to retain the existing password hashing unless a concrete issue requires change. The audit does not require replacing PBKDF2. Future hardening can version new hashes and rehash opportunistically after a successful login without changing the identity database shape, provided compatibility is retained. Whether 100,000 iterations meets the deployment's target latency/security budget requires measurement and policy; **Cannot determine from current source.**

## 8. Rate limiting analysis

- Policy: sliding window, five permits per one minute, six segments, no queue, automatic replenishment (`Program.cs:67-80`).
- Key: `HttpContext.Connection.RemoteIpAddress?.ToString()`, falling back to the shared key `unknown` (`Program.cs:71-72`).
- Applied to password Login, Google challenge, recovery, reset, and registration endpoints. It is not an account lockout.
- Rejection: global status is 429. There is no custom `OnRejected`, response body, or explicit `Retry-After`; precise generated headers/body **Cannot determine from current source.**
- Proxy risk: forwarded headers run before rate limiting, while `KnownNetworks` and `KnownProxies` are cleared (`Program.cs:358-366,428-433`). Unless the production edge removes client-supplied forwarded headers, a client can rotate the apparent address and evade the limiter. Production edge behavior **Cannot determine from current source.**
- Distributed risk: limiter state is process-local. Multiple application instances multiply the effective allowance unless traffic is sticky or an external limiter exists. Deployment topology **Cannot determine from current source.**

## 9. Logout analysis

- POST `/Account/Logout` has antiforgery validation and signs out the application scheme. This is the correct browser workflow (`AccountController.cs:655-665`).
- GET `/Account/Logout` performs the same state-changing operation without antiforgery (`667-676`). With SameSite Lax, top-level cross-site navigation can force a logout. This legacy action should be removed.
- The Admin layout uses a POST form with antiforgery (`Areas/Admin/Views/Shared/_AdminLayout.cshtml:296-301`), so the current Admin shell does not need GET logout.
- `SignOutAsync` invalidates the cookie held by the responding browser. No server-side ticket store or revocation identifier exists, so copied cookies and other browser sessions are not centrally revoked. Role/block changes do invalidate privileged cookies when protected/Admin validation runs; password changes do not.

## 10. Authorization boundary

Authorization is layered:

1. `UseAuthentication` reconstructs the cookie principal and conditionally revalidates `UserSite` (`Program.cs:165-202,433`).
2. Custom middleware intercepts every path segment `/Admin`, requiring authentication and either Admin or Developer role (`Program.cs:435-488`).
3. `UseAuthorization` applies controller/action attributes (`Program.cs:490`).
4. Controllers check existing Control Panel capabilities and return 403 when disabled.
5. Most controllers then execute `SiteStatusFilterAdmin` as an action filter.

There are no named authorization policies. Six Admin controllers declare `[Authorize(Roles = "Admin,Developer")]`. `QuickSalesController` declares only `[Authorize]` and depends on the custom path middleware for the role restriction. No Admin controller/action has `[AllowAnonymous]`. Direct unauthenticated access to `/Admin/...` is blocked and redirected for HTML or returned as 401 JSON for AJAX/JSON.

This boundary works for current conventional area routes, but `QuickSalesController` lacks defense-in-depth role metadata. It should use the same explicit Admin/Developer authorization mechanism as the other Admin controllers in the implementation phase.

## 11. Maintenance and site-status interaction

The decision service evaluates local durable site state. Developer is allowed before all mode/failure restrictions. Online allows everyone. Development mode allows Admin on the Admin surface but redirects Admin storefront access to Dashboard. Offline mode denies Admin on both surfaces and sends it to the generic close page (`Services/Integration/SiteAccessDecisionService.cs:20-131`).

| Scenario | Current result | Approved result | Status |
|---|---|---|---|
| Unauthenticated request to `/Admin/...` during maintenance | Custom middleware redirects to `/Account/Auth?returnUrl=...`; login route itself has no site-status filter | Login must remain reachable, then enforce role | PASS |
| Authenticated Admin, Development mode, filtered Admin controller | Allowed | Admin area allowed | PASS |
| Authenticated Admin, Offline/expired mode, filtered Admin controller | Redirected to generic `/DirectiveDevClose/close` | Admin area remains accessible / Admin-specific expiry reason when expired | GAP |
| Authenticated Admin, Offline/expired mode, Orders controller | Allowed because `OrdersController` lacks `SiteStatusFilterAdmin` | Admin area accessible | Behavior matches access requirement accidentally, but boundary is inconsistent |
| Authenticated Developer, any mode/provider failure | Allowed | Full site and Admin access | PASS |
| Normal Customer, public Development/Offline | Redirected to status page (or 503 on state failure) | Restricted | PASS, subject to stale privileged-cookie issue |
| Normal Customer, `/Admin/...` | Browser redirect to Auth; JSON 403 | Must not enter Admin | PASS, handling quality is LEGACY |
| Missing/invalid/unavailable site state | Non-Developer fails closed; Developer bypasses | No contrary requirement supplied | PASS |

`/Account/Auth` can return 404 when called directly without an Admin return URL and all customer login/Google capabilities are disabled (`AccountController.cs:101-110`). Following a protected Admin link supplies an Admin return URL and keeps it reachable. A canonical Admin entry route would remove that fragile dependency.

## 12. Subscription-expiration interaction

Expiration is not a distinct access-state enum. When current UTC reaches `snapshot.ExpiresAtUtc`, the decision service forces `effectiveMode` to Offline (`SiteAccessDecisionService.cs:60-62`). The same generic Offline branch and maintenance model are then used.

- Customer: receives the generic maintenance/close presentation, not a clearly identified subscription-expiration page.
- Admin on filtered Admin endpoints: receives the same generic close page; there is no branded Admin-specific expiration reason.
- Developer: bypasses and receives full access.
- Orders: Admin remains able to access it because the controller does not run the Admin site-status filter.

The approved Admin-specific expiration experience is therefore **not present**. The existing snapshot has enough timing data to distinguish “expired by time” from “explicitly Offline before expiry” in the decision layer, but the present decision record does not expose that distinction as a dedicated reason. Any additional business wording or recovery CTA **Cannot determine from current source.**

## 13. 401 and 403 handling

| Request | Current behavior | Status |
|---|---|---|
| `/Admin/...`, unauthenticated, HTML | 302 to `/Account/Auth?returnUrl=<path+query>` | PARTIAL: target view is absent |
| `/Admin/...`, unauthenticated, AJAX/JSON | JSON 401, `session_expired`, `Cache-Control: no-store` | PASS |
| `/Admin/...`, authenticated wrong role, HTML | 302 to `/Account/Auth` without return URL or explicit denial | LEGACY |
| `/Admin/...`, authenticated wrong role, AJAX/JSON | JSON 403, `forbidden`, `Cache-Control: no-store` | PASS |
| Other `[Authorize]` endpoint, unauthenticated HTML | Cookie handler redirects to `/Account/Auth` with return URL | PARTIAL: target view absent |
| Other forbidden endpoint, HTML | Cookie handler uses the same `/Account/Auth` as AccessDeniedPath | LEGACY / confusing |

401 and 403 are distinguished for JSON but conflated for browsers. A dedicated forbidden result/page or role-aware redirect is required. The current login page cannot render because its view is absent.

## 14. ReturnUrl and open-redirect analysis

- `GetRedirectUrl` requires `Url.IsLocalUrl`, rejects blank input and `/Account/Logout...`, and falls back to `/Home/Index` (`AccountController.cs:901-910`).
- Final navigation uses `LocalRedirect`, adding a second local-URL enforcement (`AccountController.cs:212,348`).
- Admin middleware percent-encodes the current path and query when building the login URL (`Program.cs:467`).
- No external open redirect was found in the audited sign-in flow. Status: **PASS**.
- `IsAdminReturnUrl` uses a string prefix rather than `PathString.StartsWithSegments`; `/Administrator` is classified as Admin intent. Credential logic still prevents a non-Admin/non-Developer from using this to bypass a disabled customer-login capability, but exact segment matching should replace it for correctness.
- Already-authenticated callers to GET `/Account/Auth` are redirected immediately to the sanitized return URL. An authenticated Customer sent to Auth by Admin forbidden handling is sent to Home; an explicitly supplied `/Admin/...` return URL can cause a redirect back into denial. This is a UX/control-flow defect, not an open redirect.

## 15. Admin route inventory

All routes below are conventional `/Admin/{Controller}/{Action}/{id?}` routes (`Program.cs:494-496`). Actions without an HTTP attribute accept conventional requests of any verb; they are marked `ANY`. Capability checks are additional to authentication and are summarized in the final column.

### Dashboard, settings, users, and orders

| Controller | Action | Verb and route | Authorization mechanism | Required role / capability |
|---|---|---|---|---|
| Dashboard | Index | ANY `/Admin/Dashboard/Index` (also `/Admin`) | Role attribute + path middleware + Admin site filter | Admin or Developer; `STORE_DASHBOARD` |
| Dashboard | TriggerManualSync | POST `/Admin/Dashboard/TriggerManualSync` | Same + antiforgery | Admin or Developer; `STORE_DASHBOARD` |
| Settings | Index (read) | GET `/Admin/Settings/Index` | Role attribute + path middleware + Admin site filter | Admin or Developer; `STORE_SETTINGS` |
| Settings | Index (save) | POST `/Admin/Settings/Index` | Same + antiforgery | Admin or Developer; `STORE_SETTINGS` |
| Users | Index | ANY `/Admin/Users/Index` | Role attribute + path middleware + Admin site filter | Admin or Developer; `STORE_USER_EMPLOYEE_MANAGEMENT` |
| Users | Details | ANY `/Admin/Users/Details/{id?}` | Same | Admin or Developer; `STORE_USER_EMPLOYEE_MANAGEMENT` |
| Users | ChangeRole | POST `/Admin/Users/ChangeRole` | Same + action role attribute + antiforgery | Admin or Developer; `STORE_ROLES_PERMISSIONS`; Developer-only protections apply |
| Users | ToggleBlock | POST `/Admin/Users/ToggleBlock` | Same + action role attribute + antiforgery | Admin or Developer; `STORE_USER_EMPLOYEE_MANAGEMENT`; Developer protections apply |
| Orders | Index | ANY `/Admin/Orders/Index` | Role attribute + path middleware; **no Admin site filter** | Admin or Developer; `ORDER_MANAGEMENT` |
| Orders | Details | ANY `/Admin/Orders/Details/{id?}` | Same | Admin or Developer; `ORDER_MANAGEMENT` |
| Orders | Receipt | GET `/Admin/Orders/Receipt/{id?}` | Same + action role attribute | Admin or Developer; `ORDER_MANAGEMENT` + `ORDER_PAYMENT_PROOF` |
| Orders | UpdateStatus | POST `/Admin/Orders/UpdateStatus` | Role attribute + path middleware + antiforgery | Admin or Developer; `ORDER_MANAGEMENT` |
| Orders | UpdateAdminNote | POST `/Admin/Orders/UpdateAdminNote` | Same + antiforgery | Admin or Developer; `ORDER_MANAGEMENT` |
| Orders | VerifyPayment | POST `/Admin/Orders/VerifyPayment` | Same + antiforgery | Admin or Developer; `ORDER_MANAGEMENT` + `ORDER_PAYMENT_PROOF` |

### Catalog

| Controller | Action | Verb and route | Authorization mechanism | Required role / capability |
|---|---|---|---|---|
| Categories | Index | ANY `/Admin/Categories/Index` | Role attribute + path middleware + Admin site filter | Admin or Developer; `CATEGORY_VIEW` |
| Categories | Create (form) | ANY `/Admin/Categories/Create` | Same | Admin or Developer; `CATEGORY_CREATE` |
| Categories | Create (save) | POST `/Admin/Categories/Create` | Same + antiforgery | Admin or Developer; create/image capabilities as applicable |
| Categories | Edit (form) | ANY `/Admin/Categories/Edit/{id?}` | Same | Admin or Developer; `CATEGORY_EDIT` |
| Categories | Edit (save) | POST `/Admin/Categories/Edit` | Same + antiforgery | Admin or Developer; edit/image capabilities as applicable |
| Categories | Delete | POST `/Admin/Categories/Delete/{id?}` | Same + antiforgery | Admin or Developer; `CATEGORY_DELETE` |
| Products | Index | ANY `/Admin/Products/Index` | Role attribute + path middleware + Admin site filter | Admin or Developer; `PRODUCT_VIEW` |
| Products | RefreshBestSellers | POST `/Admin/Products/RefreshBestSellers` | Same + action role attribute + antiforgery | Admin or Developer; `PRODUCT_EDIT` |
| Products | trash | ANY `/Admin/Products/trash` | Same + action role attribute | Admin or Developer; `PRODUCT_VIEW` |
| Products | Create (form) | GET `/Admin/Products/Create` | Same | Admin or Developer; `PRODUCT_CREATE` |
| Products | Create (save) | POST `/Admin/Products/Create` | Same + antiforgery | Admin or Developer; create/retail capabilities as applicable |
| Products | Edit (form) | ANY `/Admin/Products/Edit/{id?}` | Same | Admin or Developer; `PRODUCT_EDIT` |
| Products | Edit (save) | POST `/Admin/Products/Edit` | Same + antiforgery | Admin or Developer; edit/brand/retail capabilities as applicable |
| Products | AdjustStock | POST `/Admin/Products/AdjustStock` | Same + antiforgery | Admin or Developer; `INVENTORY_MANAGEMENT` |
| Products | Delete | POST `/Admin/Products/Delete/{id?}` | Same + antiforgery | Admin or Developer; `PRODUCT_DELETE` |

### Quick Sales

`QuickSalesController` has `[Authorize]`, `SiteStatusFilterAdmin`, and relies on `/Admin` path middleware—not endpoint role metadata—for Admin/Developer restriction.

| Action | Verb and route | Authorization mechanism | Required capability |
|---|---|---|---|
| Index | ANY `/Admin/QuickSales/Index` | Authenticated attribute + path role middleware + Admin site filter | `POS_CASHIER` |
| OpenDay (form/save) | GET/POST `/Admin/QuickSales/OpenDay` | Same; POST antiforgery | `POS_SALES_DAY` |
| NewSale | GET `/Admin/QuickSales/NewSale` | Same | `POS_CASHIER`, `POS_DRAFTS`; invoice capability for new invoice |
| SearchProducts | GET `/Admin/QuickSales/SearchProducts` | Same | `POS_CASHIER` |
| SearchCustomers | GET `/Admin/QuickSales/SearchCustomers` | Same | `POS_CASHIER` |
| SaveDraft | POST `/Admin/QuickSales/SaveDraft` | Same + antiforgery | `POS_CASHIER`, `POS_DRAFTS`, dependent discount/retail capabilities |
| AcquireDraftEditSession | POST `/Admin/QuickSales/AcquireDraftEditSession` | Same + antiforgery | `POS_DRAFTS` |
| RenewDraftEditSession | POST `/Admin/QuickSales/RenewDraftEditSession` | Same + antiforgery | `POS_DRAFTS` |
| ReleaseDraftEditSession | POST `/Admin/QuickSales/ReleaseDraftEditSession` | Same + antiforgery | `POS_DRAFTS` |
| DraftState | GET `/Admin/QuickSales/DraftState` | Same | `POS_DRAFTS` |
| Drafts | ANY `/Admin/QuickSales/Drafts` | Same | `POS_DRAFTS` |
| DeleteDraft | POST `/Admin/QuickSales/DeleteDraft` | Same + antiforgery | `POS_DRAFTS` |
| GetPaymentMethods | GET `/Admin/QuickSales/GetPaymentMethods` | Same | `POS_CASHIER`, `POS_MULTIPLE_PAYMENTS` |
| CompleteSale | POST `/Admin/QuickSales/CompleteSale` | Same + antiforgery | POS invoice/payment and dependent discount/retail capabilities |
| Ledger | GET `/Admin/QuickSales/Ledger/{id?}` | Same | `POS_SALES_LEDGER` |
| SaleDetails | GET `/Admin/QuickSales/SaleDetails/{id?}` | Same | `POS_SALES_LEDGER` |
| CloseDay | POST `/Admin/QuickSales/CloseDay` | Same + antiforgery | `POS_SALES_DAY` |
| History | GET `/Admin/QuickSales/History` | Same | `POS_SALES_LEDGER` |
| Reports | GET `/Admin/QuickSales/Reports` | Same | `POS_REPORTS` |

No accidentally anonymous Admin action was found. All state-changing Admin POST actions in the inventory have `[ValidateAntiForgeryToken]`. The main consistency defects are `QuickSalesController`'s weaker endpoint role declaration and `OrdersController`'s missing site-status filter.

## 16. Admin login UI dependency audit

### Current login page

`Views/Account/` is empty and Git history shows the legacy Account views were removed in the Phase 0 cleanup. Therefore:

- Bootstrap dependency: **Cannot determine from current source** for the absent login view.
- jQuery/jQuery Validation dependency: **Cannot determine from current source** for the absent login view.
- Inline JavaScript/CSS: not present because the view itself is not present.
- Branding, layout, fonts, modal dependencies, accessibility, and Remember Me control: **Cannot determine from current source** for the absent view.
- Runtime result: calls to `View()`/`View("Auth")` are expected to fail Razor view discovery unless an external/precompiled artifact supplies a view. No such source artifact was found.

If a replacement `Views/Account/Auth.cshtml` follows root `Views/_ViewStart.cshtml`, it will inherit `Views/Shared/_Layout.cshtml`, which provides Arabic RTL and the Tailwind build; Tailwind maps `font-sans` to Cairo (`tailwind.config.js`, `wwwroot/css/tailwind.input.css`). It still needs dedicated `wwwroot/css/pages/admin-auth.css` and `wwwroot/js/pages/admin-auth.js` only if page-specific behavior is genuinely needed.

### Existing Admin shell dependencies relevant to future consistency

The existing Admin layout is legacy and does not comply with the binding design system:

- loads Bootstrap RTL CSS and Bootstrap bundle (`_AdminLayout.cshtml:44,339`);
- contains inline JavaScript (`28-42`) and inline style (`318`);
- uses Yaqut title, logo, classes, theme storage, and wording throughout (`23-47,74-93` and later markup);
- loads legacy Yaqut CSS/JS and uses Bootstrap modals;
- Admin CSS uses Tajawal and Cormorant Garamond fallbacks (`wwwroot/css/admin/layout.css:45,222`), conflicting with Cairo-only;
- several Admin pages load jQuery validation through `_ValidationScriptsPartial`, and Admin JavaScript has jQuery/Bootstrap dependencies;
- other Admin pages also contain inline CSS/scripts. These are broader Admin modernization issues, not justification to put legacy dependencies into the new login page.

## 17. Phase 9 gap table

| Requirement | Current implementation | Evidence | Status | Required future change | Risk |
|---|---|---|---|---|---|
| Existing Admin/Developer roles | Database string role copied to role claim | `UserSite.Role`; `SignInUserAsync` | PASS | Retain | Low |
| Developer same Admin permissions | `/Admin` middleware accepts both; most controllers list both | `Program.cs:470`; controller attributes | PASS | Normalize QuickSales endpoint metadata | Medium |
| Developer full-site bypass | Decision service allows Developer before restrictions/failures | `SiteAccessDecisionService.cs:20-66` | PASS | Retain, but fix stale-claim validation | High |
| Admin area during maintenance/offline | Filtered Admin controllers deny Offline; Orders behaves differently | Decision service `99-126`; controller attributes | GAP | Allow Admin on Admin surface for Offline; apply one consistent boundary | High |
| Admin-specific expiration reason | Generic Offline close page | decision/response mapping | GAP | Add explicit expired reason/result and branded Admin view | Medium |
| Customer maintenance/expiration page | Generic development/close/unavailable pages | `SiteAccessFilterResponse` and views | PARTIAL | Preserve restriction; distinguish expiration if product requires it | Medium |
| Existing Control Panel capabilities remain source | Controllers/layout use `ICapabilityEvaluator` | Admin controllers/layout | PASS | Retain; no second toggle system | Low |
| Remember Me checked = persistent 7 days | Every sign-in persistent 7 days | `SignInUserAsync` | GAP | Bind checkbox and issue persistent cookie only when checked | High |
| Remember Me unchecked = browser session | Not supported | `LoginModel`; auth properties | GAP | Nonpersistent ticket without persistent expiry | High |
| Login entry exists | GET `/Account/Auth`, POST `/Account/Login` | Controller/routing | PARTIAL | Provide canonical Admin entry and actual view | High |
| Login view renders | View file absent | Empty `Views/Account/` | BLOCKED / NEEDS DECISION | Create approved Al-Amwaj Tailwind/Cairo page in implementation phase | High |
| Phone/password verification | Deterministic phone lookup + PBKDF2 verify | `Login`/helpers | PASS | Retain compatibility; harden error/timing handling | Medium |
| Generic failure message | Same message for missing/wrong secret | `AccountController.cs:169-173` | PASS | Retain | Low |
| Timing resistance | Missing user skips PBKDF2 | same flow | GAP | Run equivalent dummy PBKDF2 for missing users | Medium |
| Rate limit | 5/minute/apparent IP, process-local | `Program.cs:67-80` | PARTIAL | Lock proxy trust; consider distributed/account dimension | High |
| Account lockout | None | No implementation found | BLOCKED / NEEDS DECISION | Decide whether rate limiting alone is approved or define lockout rules | Medium |
| Blocked users cannot authenticate | Checked at password/Google/sign-in | Account controller | PASS | Retain | Low |
| Role/block changes invalidate access promptly | Revalidated only on authorized/Admin endpoints | `OnValidatePrincipal` early return | PARTIAL | Revalidate any request where privileged claims affect site access | High |
| Deleted users lose existing sessions | Credential table not checked during principal validation | `Program.cs:187-194` | GAP | Validate credential existence or add revocation version | High |
| Cookie HttpOnly/SameSite | HttpOnly, Lax | `Program.cs:126-128` | PASS | Retain | Low |
| Cookie Secure | `SameAsRequest` | `Program.cs:127` | PARTIAL | Use `Always` in deployed HTTPS configuration | High |
| Seven-day maximum | Sliding seven-day ticket | cookie/auth properties | GAP | Decide and implement absolute vs rolling; literal requirement favors absolute | Medium |
| POST login CSRF | Antiforgery present | `AccountController.cs:140-142` | PASS | Retain | Low |
| Logout CSRF | POST safe; GET unsafe | logout actions | PARTIAL | Remove GET logout | Medium |
| ReturnUrl safety | Local-only and `LocalRedirect` | redirect helpers/callers | PASS | Use segment-aware Admin classification | Low |
| Browser 401/403 clarity | Both target missing `/Account/Auth` view | cookie events/custom middleware | LEGACY | Separate unauthenticated login from forbidden handling | Medium |
| Direct Admin protection | Path middleware plus attributes; no anonymous Admin actions | `Program.cs`; route inventory | PASS | Consolidate/normalize for defense in depth | Medium |
| Tailwind/Cairo login UI | No login view | current tree | GAP | New design-system-compliant view and separate assets | High |
| No Bootstrap/jQuery/inline UI | Admin shell violates; login absent | `_AdminLayout.cshtml`, Admin assets | LEGACY | Do not inherit legacy Admin shell for auth; phase broader Admin replacement | Medium |
| Secret configuration | Credentials tracked and context fallback embedded | appsettings; `UsersDbContext.OnConfiguring` | GAP | Rotate and externalize; retain schema/context role | Critical |

## 18. Minimal future design

### A. Must change

1. Add a real Arabic RTL Al-Amwaj Admin sign-in view using the shared Tailwind/Cairo design system. It should contain phone, password, Remember Me, generic validation, return URL, and a POST antiforgery token. No Bootstrap, jQuery, inline CSS, or inline JavaScript.
2. Add `RememberMe` to the login input and pass it to cookie issuance. Checked: persistent seven-day ticket. Unchecked: browser-session cookie. Make the chosen seven-day ceiling explicit rather than relying on conflicting 60-minute options and always-persistent properties.
3. Correct the site-access decision so Admin is allowed on the Admin surface during maintenance/offline. When the snapshot is expired, return an Admin-specific reason/presentation. Retain unconditional Developer bypass and public-customer restriction.
4. Apply one Admin site-status boundary consistently, including Orders, while making that boundary implement the approved behavior. Do not perpetuate the current accidental Orders exception.
5. Revalidate privileged role/block state on storefront requests whenever the Developer claim can bypass site restrictions. Also invalidate cookies when the credential user no longer exists or establish an equivalent revocation/security version.
6. Remove GET logout; keep the POST antiforgery flow.
7. Separate browser unauthenticated and forbidden handling. Preserve local return URLs for login and show a proper forbidden outcome for authenticated wrong-role users.
8. Make forwarded-header trust explicit and bounded before treating remote IP as a security key. Add an intentional 429 response. Decide whether privileged login also needs an account-dimension limiter/lockout.
9. Remove tracked plaintext secrets and hard-coded connection-string fallback, rotate exposed credentials, and load them from approved external configuration. Preserve the existing database and EF context mappings.
10. Handle malformed stored hashes as authentication failure plus safe logging, and equalize missing-user password-verification cost.

### B. Can remain unchanged

- Separate `UsersDbContext` credential lookup and `NeondbContext.UserSites` authorization data.
- Existing identity database and schema.
- PBKDF2-SHA256 compatibility and existing stored hashes.
- `Admin`/`Developer` role names and Developer's superset semantics.
- Cookie authentication framework and current application scheme.
- Existing `ISiteAccessDecisionService` architecture and local site-state provider.
- Existing Control Panel capability evaluator and per-feature checks.
- Generic invalid phone/password message.
- Local-only ReturnUrl validation and `LocalRedirect`.
- POST antiforgery on login, logout, and Admin mutations.
- HttpOnly and SameSite Lax cookie settings.
- Persisted data-protection keys.

### C. Must be removed or replaced

- Always-persistent authentication properties.
- GET logout.
- Same login route as browser AccessDenied destination.
- Prefix-only `/Admin` return URL classification.
- Unbounded forwarded-header trust in front of an IP-keyed authentication limiter.
- Plaintext/hard-coded credential material.
- For the new authentication UI: all Yaqut branding, Bootstrap, jQuery/jQuery Validation, old fonts, inline scripts/styles, and legacy modal dependencies.
- In the broader Admin phase, the existing Bootstrap/Yaqut Admin shell must be replaced rather than copied into authentication.

### D. Requires a business/product decision

1. Should privileged Admin/Developer accounts be allowed to authenticate through verified Google email, or only phone/password?
2. Is Remember Me's seven-day lifetime absolute (recommended literal interpretation) or rolling? Unchecked remains a browser session either way.
3. Is rate limiting alone sufficient, or should privileged accounts have lockout/backoff? If lockout is required, define threshold, duration, reset, recovery, audit logging, and anti-denial-of-service rules.
4. What exact Admin-specific subscription-expiration copy and recovery/contact action are approved?
5. Should `/Account/Auth?returnUrl=/Admin...` remain the canonical Admin URL, or should a dedicated friendly Admin sign-in route map to the same controller logic?
6. What is the planned disposition of legacy customer account/registration/recovery flows in the shared Account controller? They were not audited except where they directly affect Admin authentication.

## 19. Files that would need modification in the implementation phase

Minimum expected set, subject to the open decisions:

- `Controllers/AccountController.cs` — Remember Me binding/issuance, logout GET removal, validation hardening, privileged Google decision, redirect behavior.
- `Program.cs` — cookie lifetime/security, 401/403 behavior, principal revalidation, forwarded-header/rate-limit hardening, and possibly normalized Admin authorization policy.
- `Views/Account/Auth.cshtml` — new design-system-compliant sign-in page (currently absent).
- `wwwroot/css/pages/admin-auth.css` — only page-specific styles not expressible/reusable through the approved Tailwind/shared components.
- `wwwroot/js/pages/admin-auth.js` — only necessary Vanilla JS behavior; omit if native HTML suffices.
- `Services/Integration/SiteAccessDecisionService.cs` and `Integration/SiteState/SiteAccessDecision.cs` — approved Admin Offline/expiration decision semantics and explicit reason.
- `Filters/SiteAccessFilterResponse.cs` — Admin-specific expiration response mapping.
- `Areas/Admin/Controllers/OrdersController.cs` — normalize the site-status boundary.
- `Areas/Admin/Controllers/QuickSalesController.cs` — normalize explicit Admin/Developer endpoint authorization.
- A new approved Admin expiration view and its separate page assets under `Views/` and `wwwroot/`.
- `Data/UsersDbContext.cs`, `appsettings.json`, and `appsettings.Development.json` — secret externalization only, without schema/model redesign; credential rotation also requires an external operational action.

The legacy `_AdminLayout.cshtml` and related Admin assets require broader Phase 9/Admin UI replacement for Tailwind/Cairo compliance, but that is separable from the minimum authentication change.

## 20. Files that must remain untouched

Unless a later explicit implementation request changes scope:

- all database migration files and model snapshots;
- the live identity database, its users, passwords, roles, and block state;
- `Models/UsersDatabase/User.cs`, `Models/UserSite.cs`, and identity schema shape;
- `Data/UsersDbContext.cs` mappings and role as the credential context (secret fallback removal may alter configuration code only, not mappings/schema);
- `Models/NeondbContext.cs` and other domain/database mappings;
- Control Panel capability contracts, snapshots, state, evaluator catalog/codes, and webhook/reconciliation protocol;
- the existing role names `Admin` and `Developer`;
- the existing PBKDF2 hash compatibility contract;
- unrelated public storefront, cart, catalog, order, and database work;
- existing unrelated dirty-worktree changes.

No ASP.NET Identity migration, new authentication framework, new role system, new permissions database, or second module-toggle system is warranted.

## 21. Open decisions and evidence limits

Open product/security decisions are listed in section 18.D. In addition:

- Live database contents, production users/roles, current capability values, current site-state snapshot, and actual database constraints were not queried. **Cannot determine from current source.**
- Production TLS termination, proxy header sanitation, instance count, deployment revision, cookie behavior at the edge, and external WAF/rate limiting were not available. **Cannot determine from current source.**
- Runtime login rendering was not executed because this was a no-mutation source audit and the required view is absent. **Cannot determine from current source.**
- The supplied `PROJECT-PLAN.md` labels Admin Pages as Phase 8 and Accessibility/Performance as Phase 9, while the task calls this work Phase 9: ADMIN. This report follows the task's authoritative current-phase designation; the plan numbering should be reconciled before implementation.

## Verification of previous audit statements

| Previous statement | Current verdict |
|---|---|
| Login route is `/Account/Auth` | **Confirmed for GET entry; POST is `/Account/Login`.** |
| Authentication uses phone/password | **Confirmed but incomplete:** verified Google email can also sign in matching Admin/Developer accounts when the customer Google capability is enabled. |
| PBKDF2-SHA256, 100,000 iterations | **Confirmed.** |
| Rate limiting is 5 attempts/minute/IP | **Confirmed**, with proxy-trust and multi-instance limitations. |
| Authentication cookie is persistent for 7 days | **Confirmed for every issued application cookie**, with sliding renewal. |
| No explicit Remember Me workflow | **Confirmed.** |
| Default post-login destination is Dashboard | **Partially confirmed:** Admin defaults to Dashboard; Developer defaults to Home. |
| Browser 401/403 handling points to old account route | **Confirmed.** Both point to `/Account/Auth`, whose view is now absent. |
| Logout supports GET + POST | **Confirmed.** GET is unsafe legacy behavior. |

---

**ADMIN AUTHENTICATION AUDIT COMPLETE**
