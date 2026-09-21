# V1 Database Design Implementation Report

Date: 2026-09-19

Final status: `DATABASE DESIGN VALIDATED`

## Scope and live safety

- Implementation was performed only in the isolated worktree `D:\GitHub Repo\LogiCore-Team\Al-Amwaj-Baseline`.
- The live store database was queried read-only before and after implementation.
- The live database remains at 38 store migration-history rows.
- `20260919112909_StoreSchemaBaseline` exists once on live.
- `20260919153913_AddV1ProductCatalogDataModel` exists zero times on live and EF reports it as `(Pending)`.
- Live still contains zero Products, zero Categories, zero V1 tables, and zero V1 Product/Category columns.
- No command applied a migration, DDL, DML, or business-data change to live.
- UsersDbContext and the separate identity database were not changed or targeted.

## Migration

- Migration ID: `20260919153913_AddV1ProductCatalogDataModel`
- Migration class: `AddV1ProductCatalogDataModel`
- Predecessor: `20260919112909_StoreSchemaBaseline`
- Migration SHA-256: `434c2dae43ddfd20f3145d3a677d4a75b4dc1d74962992d902bb7fba6a86acc0`
- Active store migration inventory contains exactly the baseline and this one forward migration.
- Historical/baseline migration files were not modified.

## Live pre-implementation inspection

The read-only live inspection found:

- migration history: 38;
- baseline marker: exactly one;
- Products: 0;
- Categories: 0;
- OrderItem Product references: 0;
- SaleItem Product references: 0;
- normalized-name conflict groups: 0;
- V1 objects: absent.

Because Product is empty, no price, image, active-state, or name backfill was invented. The migration includes a preflight that raises and rolls back if any Product exists at deployment time. Category normalized-name conflicts are also checked before DDL.

## Model changes

### Product

Added mapped properties:

- `NormalizedName` -> stored generated `normalized_name`;
- `Company` -> nullable `varchar(150)` while legacy `brand` remains;
- `YemeniPrice` -> required `numeric(18,2)`;
- `SaudiPrice` -> required `numeric(18,2)`;
- `IsActive` -> required, default `true`;
- `ProductImages` collection.

Legacy `price`, `brand`, `imageurl`, inventory, retail, sales, and timestamp fields remain. Legacy `price` is widened to `numeric(18,2)` and synchronized bidirectionally with `yemeni_price`; it is a compatibility alias for YER, not a third independent price. SAR remains independent, and no conversion logic or exchange-rate structure was added.

### Category

- Added stored generated `normalized_name`.
- Changed Product -> Category delete behavior from cascade to restrict.
- Added an unconditional database trigger preventing Category deletion, including empty Categories.

### New entities

- `ProductImage`
- `ProductDeletionSnapshot`
- `AuditEntry`

## Schema changes

### `product_images`

- `id bigint` identity primary key.
- `product_id integer NOT NULL`, FK to Product with cascade ownership.
- `image_reference text NOT NULL`.
- `display_order smallint NOT NULL`.
- `is_primary boolean NOT NULL`.
- Display order check: 1 through 3.
- Deferrable unique constraint on `(product_id, display_order)` permits transactional reordering of three images.
- Partial unique index permits at most one primary image.
- The original deferred constraint triggers enforced 1..3 images and exactly one primary image. Additive migration `20260921145325_MakeProductImagesOptional` supersedes that minimum: zero images require zero primaries, while one-to-three images require exactly one primary.
- Deleting the last image is valid after the additive migration; leaving a non-empty image set without exactly one primary still fails at constraint evaluation.
- Selecting the first uploaded image as primary remains the future upload/application transaction's responsibility; the database enforces the required resulting state.

### `product_deletion_snapshots`

- UUID primary key supplied by the workflow.
- Required deleted Product identity, positive snapshot version, JSONB captured state, UTC timestamps, and restoration state.
- No FK to Product.
- Expiry is constrained to exactly 24 hours after creation.
- Partial unique index permits one `Recoverable` snapshot per deleted Product identity.
- `(restoration_state, expires_at_utc)` index supports expiry and terminal-retention cleanup.
- `captured_state` can hold the immutable Product and ProductImage aggregate; no Order, Sale, Cart, or Promotion relationship was added.
- The 30-day terminal cleanup executor remains outside this schema-only task.

### `audit_entries`

- Bigint identity primary key.
- Nullable actor references `UserSite.UserID` with `ON DELETE SET NULL`.
- Required action, entity type, entity identifier, outcome, and UTC occurrence time.
- Optional JSONB context and optional UUID snapshot correlation.
- No FK to Product, Category, or ProductDeletionSnapshot.
- Indexes cover actor, occurrence time, entity lookup, and non-null snapshot correlation.
- One-month cleanup execution remains outside this structure-only task.

## Name normalization

`public.normalize_catalog_name(text)` is `IMMUTABLE`, `STRICT`, and `PARALLEL SAFE`. It performs exactly:

1. leading/trailing trim;
2. repeated-whitespace collapse;
3. lowercase comparison;
4. `أ`, `إ`, and `آ` -> `ا`;
5. `ى` -> `ي`.

It performs no additional Arabic mapping and does not remove diacritics. Runtime proof produced `abc ا ا ا ي` for the mapped test input and preserved `سَلَام` with its diacritics.

Both Product and Category use stored generated normalized columns with unique indexes.

## Functions and triggers

Functions:

- `normalize_catalog_name(text)`
- `sync_product_legacy_price()`
- `prevent_category_delete()`
- `assert_product_image_invariants(integer)`
- `enforce_product_image_invariants()`

Triggers:

- `tr_products_sync_legacy_price`
- `tr_categories_prevent_delete`
- deferred `ct_products_require_image_set`
- deferred `ct_product_images_validate_set`

All are removed by `Down()` in dependency-safe order.

## Existing-schema compatibility

- Orders, Sales, Quick Sales, Carts, Promotions, Control Panel/capability state, authentication, and security structures were not redesigned.
- Restrictive `orderitems -> products` and `sale_items -> products` foreign keys remain intact and continue blocking Product deletion with historical references.
- No Order/Sale columns or relationships were added, removed, or changed.
- Category promotion links and all four legacy unmapped tables remain intact.
- No automatic currency conversion or third Product price was introduced.
- A deployment-time Product-row preflight prevents speculative backfill if live data appears before deployment.

## Build and EF validation

- `dotnet build --no-restore`: succeeded with 0 errors and 3 pre-existing warnings.
- Active migrations:
  - `20260919112909_StoreSchemaBaseline`
  - `20260919153913_AddV1ProductCatalogDataModel`
- `dotnet ef migrations has-pending-model-changes --context NeondbContext --no-build`: no model changes pending.
- Snapshot and model are consistent.

## Disposable PostgreSQL validation

A fresh PostgreSQL 18 cluster was created on loopback only.

Validation sequence:

1. Applied baseline to an empty database: success.
2. Applied V1 migration: success.
3. Verified all columns, types, precision/scale, nullability, defaults, generated expressions, FKs, checks, indexes, functions, and triggers: success.
4. Compared V1 schema to the 701-object baseline: zero unexpected missing baseline objects.
5. Ran valid Product/image/snapshot/audit transactions: success and rollback.
6. Verified three-image transactional reorder through the deferrable order constraint: success.
7. Verified YER/legacy-price synchronization while SAR remained independent: success.
8. Verified exact 24-hour snapshot expiry: success.
9. The original migration verification rejected deleting the last image. That historical result is superseded by `20260921145325_MakeProductImagesOptional`; multiple primaries, display order outside 1..3, Category deletion, normalized duplicates, non-positive prices, duplicate recoverable snapshots, and non-24-hour expiry remain invalid.
10. Verified the existing-data preflight on a second disposable baseline database containing a Product: migration stopped before DDL, retained the Product, created no V1 tables, and inserted no V1 marker.

The resulting V1 manifest contains 877 catalog records. PostgreSQL reports both migrations applied on the successful disposable database.

## Up and Down results

- `Up()`: succeeded through EF migration application.
- Generated deployment SQL: succeeded from the baseline state and recorded exactly one V1 marker.
- `Down()`: succeeded on disposable PostgreSQL only.
- Post-Down schema comparison: baseline 701 objects, candidate 701 objects, normalized differences 0, `SCHEMA_MATCH`.
- `Down()` was never run against live.

## Live deployment SQL

- Path: `Database/Design/V1-live-deployment.sql`
- SHA-256: `5d67343b8732f79f05fa306af590d9c163e61c69b6e0479f002af18b993965dd`
- The script is idempotent and covers only the migration after the baseline marker.
- It was successfully applied to a disposable database already at the baseline.
- It has not been executed against live.

## Backup status

No new live backup was created because this task explicitly stops before live application and made no live mutation. A fresh verified backup remains a mandatory gate for any later deployment approval.

For provenance only, the prior baseline-adoption backup still exists and re-verifies at:

- `D:\GitHub Repo\LogiCore-Team\Al-Amwaj-Backups\alamwaj-live-pre-baseline-adoption-20260919T152216Z.dump`
- size `101788` bytes;
- SHA-256 `b89eea305390405ca0cdc34d4723d82fa95baf79ceeb8686aabd7a2d3444f616`.

It must not replace the required new backup immediately before a future V1 deployment.

## Files changed for V1

Model and mapping files:

- `Models/Product.cs`
- `Models/Category.cs`
- `Models/ProductImage.cs`
- `Models/ProductDeletionSnapshot.cs`
- `Models/AuditEntry.cs`
- `Models/NeondbContext.cs`

Migration files:

- `Migrations/20260919153913_AddV1ProductCatalogDataModel.cs`
- `Migrations/20260919153913_AddV1ProductCatalogDataModel.Designer.cs`
- `Migrations/NeondbContextModelSnapshot.cs`

Deployment, verification, and evidence:

- `Database/Design/V1-live-deployment.sql`
- `Database/Design/Verification/verify-v1-database-design.sql`
- `Database/Design/Verification/compare-baseline-preservation.ps1`
- files under `Database/Design/Artifacts/`
- this report.

No Controller, View, JavaScript, CSS, service, UsersDbContext, or identity migration file changed. No commit, push, deployment, or application workflow was performed.

## Deployment gate

Before separate approval to deploy V1:

1. repeat the live read-only row/conflict checks;
2. capture and verify a new full live backup;
3. acquire the approved advisory lock;
4. confirm baseline marker present and V1 marker absent;
5. require the migration preflight to pass;
6. apply only `Database/Design/V1-live-deployment.sql`;
7. repeat schema, data-count, EF, and application validation.

The live database has not been modified by this implementation task.
