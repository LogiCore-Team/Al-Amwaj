# V1 Application Domain / Infrastructure Alignment Report

## Final status

**APPLICATION DOMAIN ALIGNMENT VALIDATED**

The approved isolated worktree already contained the application-domain models, `NeondbContext` mappings, migration metadata, and model snapshot used to produce the deployed V1 migration. No additional application source change was required. This validation added only this report.

## Files changed in this step

- `Database/Design/V1-APPLICATION-DOMAIN-ALIGNMENT-REPORT.md` — records the alignment evidence and validation results.

No model, context, snapshot, migration, controller, view, frontend, configuration, or application-workflow file was modified in this step.

## Authoritative aligned source inspected

- `Models/Product.cs`
- `Models/Category.cs`
- `Models/ProductImage.cs`
- `Models/ProductDeletionSnapshot.cs`
- `Models/AuditEntry.cs`
- `Models/NeondbContext.cs`
- `Migrations/NeondbContextModelSnapshot.cs`
- `Migrations/20260919153913_AddV1ProductCatalogDataModel.cs`
- `Migrations/20260919153913_AddV1ProductCatalogDataModel.Designer.cs`
- `Database/Design/V1-live-deployment.sql`
- `Database/Design/V1-LIVE-DEPLOYMENT-REPORT.md`

## Product alignment

`Product` represents the deployed V1 fields `Id`, `Name`, `NormalizedName`, `Categoryid`, nullable `Company`, nullable `Description`, `YemeniPrice`, `SaudiPrice`, and `IsActive`.

Legacy compatibility properties remain intact, including `Price`, stock, retail, image URL, creation, brand, and sales-tracking fields and the existing Cart, Order, Retail Price, and Sale relationships. `Price` remains mapped as the compatibility column; YER and SAR remain the only real V1 prices. No conversion logic or third V1 currency was introduced.

## Category alignment

`Category` represents `Id`, `Name`, database-generated `NormalizedName`, nullable `Description`, and the existing nullable `Imageurl`. Its Product navigation remains intact. Category-to-Product deletion is mapped as `Restrict`, and the deployed database trigger provides the approved absolute category-deletion prohibition.

## ProductImage alignment

`ProductImage` represents:

- `Id` as `long` / PostgreSQL `bigint`
- `ProductId` as `integer`
- `ImageReference` as required `text`
- `DisplayOrder` as `short` / PostgreSQL `smallint`
- `IsPrimary` as `boolean`

EF maps the Product relationship with `ON DELETE CASCADE`, the 1..3 display-order check, Product/display-order uniqueness, and the filtered unique primary-image index. Migration `20260921145325_MakeProductImagesOptional` updates the deferred aggregate rule to allow zero images with zero primaries, or one-to-three images with exactly one primary.

The “first uploaded image becomes primary” rule belongs to the later upload/workflow implementation. It was intentionally not implemented here because this phase prohibits upload, CRUD, and service behavior. The domain model exposes `IsPrimary` and `DisplayOrder` so that the approved later workflow can implement primary selection and reordering without a schema change.

## ProductDeletionSnapshot alignment

`ProductDeletionSnapshot` represents the UUID identifier, deleted Product identity, `smallint` version, JSONB captured state, UTC creation/expiry timestamps, restoration state, and nullable restored timestamp.

`DeletedProductId` is deliberately a scalar value with no Product relationship or FK. The 24-hour Undo window is represented by the deployed expiry constraint. Thirty-day retention after terminal state remains a later cleanup-policy concern; no deletion or Undo service was added.

## AuditEntry alignment

`AuditEntry` represents its `bigint` identifier, nullable actor user identifier, action, entity type and identifier, outcome, UTC occurrence timestamp, nullable JSONB context, and nullable UUID snapshot correlation identifier.

The optional actor relationship uses `ON DELETE SET NULL`. There is no hard Product or Category lifecycle FK. No audit service or workflow was added.

## EF Core configuration

`NeondbContext` contains DbSets and explicit entity mappings for all five V1 entities. The mappings agree with the V1 migration, its designer metadata, the current model snapshot, and the verified live-schema manifest.

Configured V1 indexes and constraints include:

- unique normalized Product and Category names;
- positive YER and SAR prices;
- Product image display-order range;
- unique Product/display-order pairing;
- filtered one-primary-image index;
- snapshot expiry and recoverable-snapshot indexes;
- all four approved Audit indexes;
- restrictive Category, Order, and Sale Product deletion behavior.

Database trigger/function objects that EF cannot model directly remain owned by the approved migration and live schema. No duplicate application implementation was introduced.

## PostgreSQL type mappings

| Domain value | CLR type | PostgreSQL mapping |
|---|---|---|
| YER, SAR, compatibility price | `decimal` | `numeric(18,2)` |
| ProductImage and Audit IDs | `long` | `bigint` |
| Display order and snapshot version | `short` | `smallint` |
| Active/primary flags | `bool` | `boolean` |
| Snapshot ID/correlation ID | `Guid` / `Guid?` | `uuid` |
| Captured state/audit context | `string` | `jsonb` |
| UTC snapshot/audit timestamps | `DateTimeOffset` | `timestamp with time zone` |

The migration and snapshot confirm the provider-generated mappings for `bigint`, `smallint`, `uuid`, and `timestamp with time zone`; JSONB and monetary precision are configured explicitly where required.

## Normalized-name mapping

Both normalized-name properties are configured as stored computed columns using `public.normalize_catalog_name(name)`. EF therefore treats their values as database-generated and does not need a second write-time normalization algorithm.

The authoritative PostgreSQL function performs only:

- leading/trailing whitespace trimming;
- repeated-whitespace collapse;
- Latin lowercasing;
- `أ`, `إ`, and `آ` to `ا`;
- `ى` to `ي`.

It does not remove diacritics or apply additional mappings. Displayed/stored `Name` values are not silently rewritten by the application model.

## Legacy compatibility

- Compatibility `Product.Price` remains mapped at `numeric(18,2)` and synchronized by the approved database trigger.
- Existing Product fields and Cart, Order, Sale, and retail-price navigations remain present.
- `fk_product_order` and `fk_sale_items_product` remain restrictive.
- No Orders, Sales, Quick Sales, authentication, Control Panel, capability, or site-state source was changed.
- Existing image URL and Category image reference properties remain available for compatibility.

## Validation results

### Build

`dotnet build --no-restore` completed successfully:

- Errors: `0`
- Warnings: `0`

### EF model consistency

`dotnet ef migrations has-pending-model-changes --context NeondbContext` completed with exit code `0` and reported:

> No changes have been made to the model since the last migration.

This proves the runtime EF model and `NeondbContextModelSnapshot` remain consistent. The command performs model comparison and did not apply or execute a migration.

### Repository migration history

The active Store migration inventory is:

1. `20260919112909_StoreSchemaBaseline`
2. `20260919153913_AddV1ProductCatalogDataModel`

The active history therefore ends with the already-deployed V1 migration. No migration was created, regenerated, or edited.

### Database safety

- No SQL was executed against the live Store database.
- No live or identity database connection was used for this alignment.
- Live migration history, schema, and data were not modified.
- `UsersDbContext` and identity models were not modified.
- No commit, push, or deployment was performed.

## Conclusion

The existing application Domain and EF infrastructure in the approved V1 worktree already represent the deployed schema accurately. The model, snapshot, and active migration history are consistent, so no corrective migration or additional source mutation is necessary.
