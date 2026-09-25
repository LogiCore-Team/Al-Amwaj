# V1 Live Database Deployment Report

## Final status

**DEPLOYMENT COMPLETE**

- Deployment commit time (UTC): `2026-09-19T16:07:39Z`
- Target migration: `20260919153913_AddV1ProductCatalogDataModel`
- Approved script: `Database/Design/V1-live-deployment.sql`
- Script SHA-256: `5d67343b8732f79f05fa306af590d9c163e61c69b6e0479f002af18b993965dd`
- Transaction result: every approved block completed and the script ended with `COMMIT`.
- No other migration, application deployment, cleanup, or business-data operation was run.

## Target database identification

- Database: `neondb`
- PostgreSQL system identifier: `7684269261579517216`
- Host: `ep-spring-bonus-b1d8g280-pooler.c-5.eu-central-1.aws.neon.tech`
- The target was positively distinguished from the identity database, whose system identifier is `7662324939291805405` and whose host is in the separate `us-west-2` Neon cluster.

## Backup

- Completion timestamp (UTC): `2026-09-19T16:02:23.4573691Z`
- Path: `D:\GitHub Repo\LogiCore-Team\Al-Amwaj-Backups\alamwaj-live-pre-v1-deployment-20260919T160157Z.dump`
- Size: `102,564` bytes
- SHA-256: `c34cb885307d86e8824ae110149499718f4696f2d135a59a9ebcdf012d3f160c`
- Verification: `pg_dump` exited `0`; `pg_restore --list` exited `0`; 228 TOC entries were readable. The archive contains schema, data, migration history, Products data, and `pg_trgm` objects.

## Preflight

- Store migration history contained exactly 38 rows.
- `20260919112909_StoreSchemaBaseline` existed exactly once.
- The target V1 migration did not exist.
- The freshly captured live schema matched the validated baseline: 701/701 objects, zero normalized differences.
- Pre-deployment schema SHA-256: `cf4f1a82a758f30ea96c6e8585c4c8f7ac3e9aa511ad48fd29cba967da2d59bf`.
- All three target tables and all checked V1 columns, functions, triggers, indexes, and constraints were absent.
- Products and Categories were empty, satisfying the migration's existing-data preconditions.
- The same checks were repeated after acquiring the advisory lock and remained unchanged.

## Advisory lock

- Session-level PostgreSQL advisory lock key: `4705513123603106119`.
- The lock was acquired before the under-lock preflight and retained through the deployment transaction and immediate database verification.
- After the read-only EF and build checks, the same lock was acquired again for a final live history, schema, and 30-table row-count gate. Those results exactly matched the immediate post-deployment captures.
- Final unlock returned `true`.

## Migration history

| Check | Before | After |
|---|---:|---:|
| Total Store migration rows | 38 | 39 |
| StoreSchemaBaseline rows | 1 | 1 |
| AddV1ProductCatalogDataModel rows | 0 | 1 |

All prior 38 history rows compared equal before and after. The target marker exists exactly once with EF product version `9.0.0`.

## V1 schema verification

- Tables: `product_images`, `product_deletion_snapshots`, and `audit_entries` exist.
- Products: `normalized_name`, `company`, `is_active`, `yemeni_price`, and `saudi_price` exist; the compatibility `price` column remains `numeric(18,2)`. No unrelated Product column was removed.
- Categories: generated `normalized_name`, its unique index, restrictive Product FK, and category deletion trigger exist.
- Prices: YER and SAR are each `numeric(18,2)`, each has a positive-value check, and no third V1 price column was introduced.
- Product images: Product cascade FK, display-order check 1..3, unique Product/display-order constraint, one-primary partial unique index, and deferred aggregate-cardinality triggers exist.
- Deletion snapshots: UUID primary key, deleted Product identity, positive snapshot version, JSONB captured state, UTC timestamps, restoration state, recoverable uniqueness, and expiry index exist. The expiry constraint is exactly 24 hours after creation.
- Audit: the approved columns and four indexes exist; actor deletion uses `SET NULL`; there is no Product or Category lifecycle FK.
- Normalization: `normalize_catalog_name(text)` is immutable and strict. The representative result is `abc ا ا ا ي`; Arabic diacritics remain in `سَلَام`. The function source performs only trim, whitespace collapse, lowercase, and the four approved Arabic mappings.
- Order/Sale protection remains: `fk_product_order` and `fk_sale_items_product` both use `ON DELETE RESTRICT`.
- The existing Category/Product relationship now uses `ON DELETE RESTRICT`.
- No V1 price or normalization columns were added to Orders, OrderItems, Sales, or SaleItems.

The post-deployment schema manifest SHA-256 is `0695a25a38d79efc61b7d459a2716f0e4da2531c5bd2f7fbc5e2f98b6819d337`. It matches the final under-lock capture exactly. Comparison against the validated isolated V1 manifest found no substantive normalized difference. Baseline preservation reported all 701 baseline objects present and zero unexpected missing objects.

## Baseline integrity

- The three repaired UserSite FKs remain intact: carts and orders use `ON DELETE CASCADE`; securitylogs uses `ON DELETE SET NULL`.
- All three approved site-state checks remain `siteid >= 1`.
- All 30 public sequences are present, including the new `audit_entries_id_seq` and `product_images_id_seq`; the baseline sequence set was preserved.
- `pg_trgm` remains installed at version `1.6`.
- Legacy tables `catalog_outbox_events`, `product_retail_prices`, `promotions`, `promotion_categories`, and `promotion_products` remain present.
- The baseline preservation comparison reported `BASELINE_PRESERVED` with zero unexpected missing objects.

## Business-data comparison

All 30 tracked tables have identical before and after counts.

| Table | Before | After | Difference |
|---|---:|---:|---:|
| DataProtectionKeys | 1 | 1 | 0 |
| UserSite | 14 | 14 | 0 |
| capability_event_receipts | 91 | 91 | 0 |
| capability_sync_checkpoints | 1 | 1 | 0 |
| cartitems | 0 | 0 | 0 |
| carts | 0 | 0 | 0 |
| catalog_outbox_events | 0 | 0 | 0 |
| categories | 0 | 0 | 0 |
| deliveryorders | 0 | 0 | 0 |
| local_capability_snapshots | 1 | 1 | 0 |
| local_site_state_snapshots | 1 | 1 | 0 |
| orderdetails | 0 | 0 | 0 |
| orderitems | 0 | 0 | 0 |
| orders | 0 | 0 | 0 |
| paymentmethods | 0 | 0 | 0 |
| product_retail_prices | 0 | 0 | 0 |
| products | 0 | 0 | 0 |
| promotion_categories | 0 | 0 | 0 |
| promotion_products | 0 | 0 | 0 |
| promotions | 0 | 0 | 0 |
| sale_items | 0 | 0 | 0 |
| sale_payments | 0 | 0 | 0 |
| sales | 0 | 0 | 0 |
| sales_days | 0 | 0 | 0 |
| securitylogs | 0 | 0 | 0 |
| site_state_event_receipts | 4 | 4 | 0 |
| site_state_sync_checkpoints | 1 | 1 | 0 |
| storesettings | 1 | 1 | 0 |
| users | 0 | 0 | 0 |
| visits | 0 | 0 | 0 |

## EF and build verification

- `dotnet ef migrations has-pending-model-changes --context NeondbContext --no-build`: no model changes pending; exit code `0`.
- `dotnet ef migrations list --context NeondbContext --no-build`: lists StoreSchemaBaseline and AddV1ProductCatalogDataModel with neither marked pending; exit code `0`.
- `dotnet build --no-restore`: succeeded with 0 errors and 0 warnings; exit code `0`.

## Identity boundary

- The identity database was queried only in a read-only transaction.
- Its system identifier remains `7662324939291805405`.
- Its two migration rows are unchanged: `20260808154040_Group3UserUniqueness` and `20260909055139_Phase7UsersTrigramIndex`.
- It still has no `products` table.
- No UsersDbContext or identity schema/data mutation was performed.

## Conclusion

Only the approved V1 Store schema deployment and its single migration-history marker were applied. Business-data counts are unchanged, the prior Store schema is preserved, the identity database is unchanged, EF is synchronized, and the application builds successfully.
