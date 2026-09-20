# Live Baseline Adoption Report

UTC report timestamp: `2026-09-19T15:28:45.9929802Z`

Final status: `BASELINE ADOPTED`

## Authorized operation

- Adopted migration: `20260919112909_StoreSchemaBaseline`
- EF Core product version recorded: `9.0.0`
- Executed adoption file, without modification: `Database/Baseline/ProposedLiveAdoption.sql`
- Adoption-file SHA-256: `eaa2e1eda4b21423ba1f5279518e80b96c04fe6f6cd69665fab9b86a5157403d`
- The migration `Up()` method was not executed.
- `dotnet ef database update` was not run against the live database.
- The sole mutation was one `INSERT` into `public."__EFMigrationsHistory"`; execution evidence reports `INSERT 0 1` followed by `COMMIT`.

## Final live backup

- Location: `D:\GitHub Repo\LogiCore-Team\Al-Amwaj-Backups\alamwaj-live-pre-baseline-adoption-20260919T152216Z.dump`
- Backup completion timestamp: `2026-09-19T15:22:51.3991716Z`
- Size: `101788` bytes
- SHA-256: `b89eea305390405ca0cdc34d4723d82fa95baf79ceeb8686aabd7a2d3444f616`
- Format: PostgreSQL custom archive, full live store database, no owner/privilege statements
- `pg_dump` exit code: `0`
- `pg_restore --list` exit code: `0`
- Table-of-contents entries: `226`
- Verification result: successful and non-empty

## Concurrency protection

- The live session acquired advisory lock key `4705513123603106119`, the key used by the approved migration coordinator/adoption plan.
- The same session retained a session-level form of this lock across schema capture, comparison, adoption, and immediate post-adoption verification.
- All 31 public tables were temporarily locked in `SHARE` mode during the adoption transaction and again during the post-adoption business-row snapshot. These locks prevented concurrent business writes while the marker was inserted.
- The adoption SQL also acquired its approved transaction-level advisory lock.
- The session-level lock was explicitly released after verification: `ADVISORY_UNLOCKED=true`.

## Pre-adoption checks

- Live schema objects: `701`
- Validated baseline objects: `701`
- Normalized differences: `0`
- Comparison result: `SCHEMA_MATCH`
- Pre-adoption schema-manifest SHA-256: `cf4f1a82a758f30ea96c6e8585c4c8f7ac3e9aa511ad48fd29cba967da2d59bf`
- Store migration-history count: `37`
- Existing-history fingerprint: `166f14b7461be495299169082193dd23`
- Target baseline marker count: `0`
- Required `pg_trgm`, three repaired UserSite FKs, and three `siteid >= 1` constraints passed the approved SQL preflight.

## Adoption result

The unchanged approved SQL executed transactionally and reported:

```text
DO
INSERT 0 1
DO
COMMIT
```

No schema DDL, application migration, business-data statement, repair, or UsersDbContext operation was executed.

## Post-adoption migration history

- Store migration-history count: `38`
- `20260919112909_StoreSchemaBaseline` count: `1`
- The marker product version is `9.0.0`.
- Fingerprint of the original 37 rows after excluding the new marker: `166f14b7461be495299169082193dd23`
- Therefore no prior history row was deleted or modified.
- The only active EF store migration is reported as applied: `20260919112909_StoreSchemaBaseline`.

## Post-adoption schema fingerprint

- Post-adoption objects: `701`
- Validated baseline vs post-adoption normalized differences: `0`
- Pre-adoption vs post-adoption normalized differences: `0`
- Post-adoption schema-manifest SHA-256: `cf4f1a82a758f30ea96c6e8585c4c8f7ac3e9aa511ad48fd29cba967da2d59bf`
- The pre- and post-adoption manifests are byte-for-byte identical.

## Business-data comparison

- Public non-history tables checked before adoption: `30`
- Public non-history tables checked after adoption: `30`
- Row-count differences: `0`
- Pre-adoption row-count artifact SHA-256: `44612cd9861e8c8b8535278c55e0272e2d9c783453851592c817eda2b347377f`
- Post-adoption row-count artifact SHA-256: `44612cd9861e8c8b8535278c55e0272e2d9c783453851592c817eda2b347377f`
- All business-data row counts are unchanged.

## Structural verification

- V1 forbidden table count: `0` for `product_images`, `product_deletion_snapshots`, and `audit_entries`.
- V1 forbidden column count: `0` for `normalized_name`, `yemeni_price`, and `saudi_price`.
- Existing `is_active` remains only on `product_retail_prices` and legacy `promotions`.
- UserSite foreign keys remain validated with exact delete behavior:
  - `carts.userid -> UserSite.UserID ON DELETE CASCADE`
  - `orders.userid -> UserSite.UserID ON DELETE CASCADE`
  - `securitylogs.userid -> UserSite.UserID ON DELETE SET NULL`
- All three site-state checks remain validated as exactly `CHECK (siteid >= 1)`.
- Six serial-style sequences and their automatic dependencies remain intact.
- Six owned `_identity_seq` sequences remain intact.
- Six unowned legacy duplicate sequences remain intact.
- Both expression indexes remain intact:
  - `ix_sales_completed_effective_date`
  - `ux_cartitems_cart_product_retail`
- `pg_trgm` remains installed at version `1.6`.
- Legacy/unmapped tables remain intact:
  - `catalog_outbox_events`
  - `promotions`
  - `promotion_products`
  - `promotion_categories`

## EF and UsersDbContext verification

- `dotnet ef migrations list --context NeondbContext --no-build` returned only `20260919112909_StoreSchemaBaseline` with no pending marker.
- `dotnet ef migrations has-pending-model-changes --context NeondbContext --no-build` returned: `No changes have been made to the model since the last migration.`
- No command connected to or mutated the UsersDbContext/identity database.
- `Data/Migrations` and `Data/UsersDbContext.cs` remain unchanged in the isolated worktree.

## Evidence artifacts

- `Artifacts/live-pre-adoption-schema.manifest`
- `Artifacts/live-post-adoption-schema.manifest`
- `Artifacts/live-pre-adoption-history.txt`
- `Artifacts/live-post-adoption-history.txt`
- `Artifacts/live-pre-adoption-row-counts.txt`
- `Artifacts/live-post-adoption-row-counts.txt`
- `Artifacts/live-adoption-execution.txt`
- `Artifacts/live-post-adoption-verification.txt`
- `Artifacts/live-post-adoption-ef-migrations.txt`
- `Artifacts/live-post-adoption-pending-model.txt`

No commit, push, deployment, application-code change, or V1 Database Design implementation was performed.
