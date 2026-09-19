# Admin Authentication Boundary Implementation

Date: 2026-09-19

Result: **AUTHENTICATION BOUNDARY VALIDATED**

Scope: authentication/authorization boundary only. No Admin CRUD, public storefront, database, migration, identity data, role data, or Control Panel state changes were made.

## 1. Audit findings implemented

The following confirmed findings from `ADMIN-AUTHENTICATION-AUDIT.md` were implemented:

- request-driven Remember Me instead of persistent authentication for every sign-in;
- an absolute seven-day maximum for remembered cookies and a nonpersistent browser-session cookie when unchecked;
- a minimal, renderable Arabic RTL login view containing the Remember Me control;
- POST-only logout with antiforgery protection;
- distinct unauthenticated (401/login) and authenticated-forbidden (403) handling;
- Admin and Developer access to the Admin surface while public maintenance/offline/subscription restrictions remain active;
- revalidation of privileged Admin/Developer claims on storefront requests where those claims affect site-access decisions;
- rejection of existing authentication when the credential user no longer exists;
- generic, equal-cost missing-user password verification and safe rejection of malformed stored hashes;
- Developer default login routing to the Admin dashboard, matching the approved Admin permission boundary;
- production application cookies now require HTTPS while Development retains the existing `SameAsRequest` behavior.

The existing custom cookie authentication, `UsersDbContext`, identity database, `UserSite` roles, PBKDF2 hashes, capability evaluator, and `ISiteAccessDecisionService` architecture were preserved.

## 2. Files changed

Implementation files:

- `Program.cs`
- `Controllers/AccountController.cs`
- `Services/Integration/SiteAccessDecisionService.cs`
- `Views/Account/Auth.cshtml` (new)
- `Views/Account/Forbidden.cshtml` (new)
- `Database/Design/ADMIN-AUTHENTICATION-BOUNDARY-IMPLEMENTATION.md` (this report)

`Program.cs` already contained unrelated uncommitted environment-loading work before this task. That work was preserved. No Admin controller, Admin layout, CSS, JavaScript, model, data-context, migration, or configuration file was edited for this implementation.

## 3. Authorization boundary

The existing `/Admin` path middleware remains the single common route boundary. It requires an authenticated principal whose role claim is exactly `Admin` or `Developer` (`Program.cs:461-495`). Existing controller attributes remain in place as defense in depth; no second policy, permission store, or controller-specific bypass was added.

The boundary behavior is now:

| Principal | `/Admin/...` result |
|---|---|
| Anonymous | HTML redirects to `/Account/Auth` with a local return URL; AJAX/JSON receives 401 |
| Customer/other role | HTML redirects to `/Account/Forbidden`; AJAX/JSON receives 403 |
| Admin | Allowed to endpoint authorization and existing capability checks |
| Developer | Same Admin access as Admin, then existing capability checks |

No `[AllowAnonymous]` action exists under `Areas/Admin/Controllers`. Quick Sales remains protected by its existing `[Authorize]` plus the common `/Admin` role middleware; its controller was not changed because the task explicitly prohibited Quick Sales edits.

## 4. Admin role behavior

- `Admin` continues to come from `UserSite.Role` and `ClaimTypes.Role`; no user or role record was changed.
- Admin can enter the Admin surface in Online, Development, Offline, and time-expired site states.
- Public storefront restrictions still apply to Admin according to the existing storefront decision logic. In Development, the existing behavior redirects Admin storefront access to the Admin dashboard.
- Existing Control Panel capability checks continue to determine which Admin modules/actions are available.

## 5. Developer role behavior

- `Developer` continues to use the same role claim source as Admin.
- Developer satisfies the common Admin boundary and receives the same Admin permissions.
- Existing centralized Developer bypass remains in `SiteAccessDecisionService` for storefront Development, Offline, expired, missing-state, and provider-failure cases.
- A Developer cookie is now revalidated on public requests, so a revoked or blocked Developer claim cannot continue bypassing public restrictions merely because the target endpoint is anonymous.

## 6. Remember Me behavior

`AccountController.LoginModel` now contains `RememberMe`, and `Views/Account/Auth.cshtml` submits it.

| Request value | Authentication properties | Browser behavior |
|---|---|---|
| Checked / `true` | `IsPersistent = true`; `ExpiresUtc = issuedUtc + 7 days`; no refresh | Persistent cookie with an absolute maximum of seven days |
| Unchecked, missing, or `false` | `IsPersistent = false`; no explicit persistent expiry; no refresh | Session cookie; not retained as a seven-day cookie |

Google/registration sign-in paths explicitly request nonpersistent cookies because they do not submit Remember Me. Profile re-sign-in preserves whether the current authentication was persistent.

## 7. Cookie behavior

Final application-cookie configuration:

- name: `AlAmwaj.Auth`;
- HttpOnly: enabled;
- SameSite: Lax, unchanged;
- Secure: `Always` outside Development; `SameAsRequest` in Development;
- default ticket lifetime: existing 60 minutes for a nonpersistent session;
- sliding expiration: disabled;
- remembered ticket: explicit absolute seven-day expiry;
- session ticket: nonpersistent browser cookie.

No ticket store, new cookie scheme, or authentication framework was added.

## 8. Login security

- Existing phone lookup, PBKDF2-SHA256, 100,000 iterations, salt format, and fixed-time comparison were preserved.
- A missing user now runs the same PBKDF2 verification work against a fixed dummy hash before returning the generic error.
- Malformed stored hash data is treated as failed authentication rather than escaping as a format/cryptographic exception.
- The existing generic message remains: it does not disclose whether the phone or password was incorrect.
- Existing blocked-user checks remain in password login, Google login, cookie issuance, and principal validation.
- Privileged-cookie validation now confirms both the credential user and `UserSite` still exist and still agree with the cookie role.
- No account lockout was added because its rules remain an explicit business/security decision.

## 9. ReturnUrl handling

The audit found no open redirect, so the existing implementation was intentionally retained:

- blank, external, nonlocal, and logout return URLs fall back to `/Home/Index`;
- accepted return URLs must pass `Url.IsLocalUrl`;
- final navigation uses `LocalRedirect`;
- the Admin middleware percent-encodes the path and query when constructing the login URL.

No arbitrary redirect logic was introduced.

## 10. Logout behavior

- POST `/Account/Logout` remains the only logout action.
- It retains `[ValidateAntiForgeryToken]`.
- It clears registration session state, calls `SignOutAsync` for the application cookie, and returns to Home.
- Legacy GET logout was removed.
- The existing Admin layout already uses a POST form with antiforgery, so navigation was not broken.

As before, sign-out expires the current browser's cookie. No server-side ticket store was introduced.

## 11. 401 and 403 behavior

| Case | HTML | AJAX/JSON |
|---|---|---|
| Unauthenticated Admin request | Login redirect with local ReturnUrl | 401 `session_expired` JSON |
| Authenticated non-Admin/non-Developer | Redirect to `/Account/Forbidden`, whose final response status is 403 | 403 `forbidden` JSON |
| Other cookie-handler access denied | `/Account/Forbidden` instead of login | 403 path remains distinct |

`Views/Account/Forbidden.cshtml` is a minimal Arabic RTL status view. It has no inline CSS, inline JavaScript, Bootstrap, jQuery, or new dependency.

## 12. Maintenance and site-status interaction

The existing decision service architecture was preserved. One centralized rule was added: when the requested surface is `Admin` and the authenticated role is Admin or Developer, the Admin surface is allowed before public-site state evaluation.

Consequences:

- Customer/public users remain subject to storefront restrictions and cannot pass the Admin authorization boundary.
- Admin retains Admin-area access during Development, Offline, and subscription-expired state.
- Developer retains Admin access plus the existing full-storefront bypass.
- Site maintenance was not bypassed globally; the change is scoped to the Admin surface and privileged roles.
- Existing filtered and unfiltered Admin controllers now have consistent effective maintenance behavior without modifying Orders or Quick Sales.

An Admin-specific subscription-expiration banner/page was not added because this task explicitly excluded Admin UI implementation. The authentication boundary now permits Admin access; presentation of an expiration reason remains a later authorized UI concern.

## 13. Rate-limit preservation

The existing `Auth` rate-limit policy remains active and unchanged:

- five permits;
- one-minute sliding window;
- six segments;
- keyed by the apparent remote IP;
- no queue;
- rejection status 429.

No threshold, partition, external limiter, or account lockout behavior was added. Proxy trust and multi-instance rate-limit behavior remain deployment limitations because authoritative production topology was unavailable.

## 14. Antiforgery handling

- Login POST retains `[ValidateAntiForgeryToken]`.
- The new login form explicitly enables the Razor form antiforgery token.
- Logout POST retains `[ValidateAntiForgeryToken]`.
- GET logout no longer exists.
- Existing Admin state-changing POST actions were not changed.

No redundant custom antiforgery mechanism was added.

## 15. Tests performed

### Automated tests

No authentication/authorization test project or relevant existing automated authentication tests were found. No broad new testing framework was created.

### Targeted static verification

A 17-assertion source verification passed. It confirmed:

1. common `/Admin` route interception exists;
2. Admin and Developer roles are accepted;
3. 401 behavior remains present;
4. 403 behavior remains present and distinct;
5. browser forbidden handling targets `/Account/Forbidden`;
6. sliding cookie renewal is disabled;
7. the five-attempt rate-limit threshold is unchanged;
8. Remember Me is present in the login model;
9. cookie persistence is dynamic;
10. persistent expiry is seven days;
11. external ReturnUrl rejection remains present;
12. authentication antiforgery remains present;
13. Remember Me exists in the login view;
14. the login form explicitly emits antiforgery protection;
15. the Admin site-access rule accepts only Admin/Developer;
16. no anonymous Admin controller action exists;
17. GET logout and inline login/status scripts/styles are absent.

Live browser/database authentication was not attempted because it would require external database services and credentials. No credentials were invented and production was not contacted.

## 16. Build result

Command:

```text
dotnet build .\AlAmwaj.sln --no-restore
```

Result:

- Build succeeded.
- Errors: 0.
- Warnings: 3.

Warnings were reported but not changed:

- `Program.cs(479,14)` — CS8602, an existing nullable warning on the pre-existing Admin role check (confirmed by Git blame).
- `Areas/Admin/Controllers/QuickSalesController.cs(1607,31)` — CS8601.
- `Services/SmtpPasswordResetEmailSender.cs(251,17)` — CA2017.

The build used an installed preview .NET SDK and emitted informational `NETSDK1057`; the project still targets `net9.0` and no project/package setting was changed.

## 17. Database verification

- No database command was run.
- No connection was opened for testing.
- No migration was created or applied.
- No schema, migration history, seed, capability state, or application data was changed.
- No `Data/` file was modified by this task.
- The repository already had unrelated dirty changes in `Models/NeondbContext.cs` and `Migrations/NeondbContextModelSnapshot.cs`; they were preserved and not edited.

No database migration is required for this implementation.

## 18. Identity database verification

- `Data/UsersDbContext.cs` is unchanged.
- `Models/UsersDatabase/User.cs` and `Models/UserSite.cs` are unchanged.
- No identity database connection or mutation was performed.
- No user, password, role, or blocked-state record was read or changed during verification.
- Existing role strings and password hash compatibility are unchanged.

## 19. Known limitations

- Runtime login, cookie header, and database-backed role behavior were not exercised because external database access was not authorized or required for the build/static scope.
- There is no server-side authentication-ticket revocation store; logout invalidates the responding browser cookie.
- Account lockout was not added because policy details were not approved.
- Existing Google/customer account flows were preserved and now issue session cookies when no Remember Me value exists; deciding whether privileged Google login remains allowed is still a product/security decision.
- Forwarded-header trust and process-local rate limiting were not changed without authoritative proxy/deployment information.
- Admin-specific subscription-expiration presentation remains outside this non-UI task.
- The broader legacy Bootstrap/Yaqut Admin shell was intentionally not modified.
- The login and forbidden views use the existing Tailwind output. No CSS build was run or existing dirty `wwwroot/css/tailwind.css` file changed by this task.

## 20. No migration or database changes

Confirmed: this implementation changes only application authentication-boundary code, two minimal Razor views, and this report. It does not require or include a migration, schema change, database write, identity-data change, role change, password change, seed operation, commit, push, deployment, or pull request.

---

**AUTHENTICATION BOUNDARY VALIDATED**
