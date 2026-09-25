# Al-Amwaj Store Database Baseline Provenance

## Boundary

- Source repository commit: `3b93762d59d1b5db320c679d4c063e26efd3ccc1`
- Reconciled `Models/NeondbContext.cs` SHA-256: `91e8d6a971e82e887b3aa5b8da0de7fcf7e1664a06591442ceb5137ee178c8c7`
- Reconciled pre-baseline snapshot SHA-256: `dd0d0babb62953e767d04b41a7c91046e46e3fbb1aa26cdd605eff3361cdba89`
- New active baseline: `20260919112909_StoreSchemaBaseline`
- EF Core product version: `9.0.0`

The authoritative store schema is the live PostgreSQL schema captured after the
approved cleanup, EF reconciliation, and repair of the three `UserSite` foreign
keys. The baseline represents that physical schema. It does not reconstruct the
unavailable historical migration sources.

## Captured live artifacts

| SHA-256 | Artifact |
|---|---|
| `614cc1b19fc9c501c4b0e3b63bd7af96ed460ba137d8f4296c66220041f582e4` | `Artifacts/live-schema.pgsql` |
| `cf4f1a82a758f30ea96c6e8585c4c8f7ac3e9aa511ad48fd29cba967da2d59bf` | `Artifacts/live-schema.manifest` |
| `cedcdc1e86555836d59c284d5f2ae88c985993bd82ab76f473f6b610ce3436ef` | `Artifacts/live-migration-history.manifest` |

The schema dump is schema-only and excludes ownership and privileges. The
normalized manifest excludes data and sequence current values.

## Existing live history retained for adoption

The following 37 migration-history rows existed when the baseline artifacts
were captured. They must remain unchanged on the existing live database.

```text
20260728100505_AddPaymentMethodsAndStoreSettings
20260728102108_RemoveShippingColumnsFromStoreSettings
20260729073816_AddOrderDetailsTable
20260731220152_BaselineAndUpdates
20260731221007_BaselineAndUpdates2
20260802192155_StoreSettingsDatabaseSync
20260803105052_UpdateModels
20260803210356_SyncDatabaseChanges
20260804090000_RestoreStorefrontSettingsColumns
20260808154038_Group3StructuralIntegrity
20260808155546_Group3IdentityColumns
20260808160820_OrderStockDeductionState
20260808184947_Group4CartStability
20260809164627_AddQuickSalesSystem
20260810081715_UpdateModels_Anas
20260810212637_AddRetailSalesSupport
20260813192933_SyncModelChanges
20260816082757_AddDataProtectionKeys
20260816135606_AddStockAndPriceCheckConstraints
20260817072334_AddPartialUniqueIndexToSalesDays
20260818225847_AddPosDraftConcurrency
20260825072413_UpdateUserSiteIdentityAndRole
20260826061646_NormalizeEventTimeDefaults
20260826083642_DH03InventoryConflictWorkflow
20260826170129_AddSearchNameToUserSite
20260828124144_DH03CorrectOrderWorkflow
20260828195019_DH03CustomerConflictOwnership
20260901070000_AddProductBestSellerTracking
20260901122213_AddAdminNoteToOrders
20260903164333_Phase1StoreDatabaseIndexes
20260903205328_AddCatalogOutboxEvents
20260907071920_YAGOT01LocalStateFoundation
20260907180257_YAGOT03SiteStateSyncCheckpoint
20260909054954_Phase7StoreDatabaseOptimizations
20260912074114_Phase3ACapabilitySnapshotFoundation
20260915201932_AddOffersAndCurrencySystem
20260917071735_AddTargetTypeToPromotions
```

## Unrecoverable historical migration sources

Original source is unavailable for these six applied IDs:

```text
20260728100505_AddPaymentMethodsAndStoreSettings
20260728102108_RemoveShippingColumnsFromStoreSettings
20260729073816_AddOrderDetailsTable
20260903205328_AddCatalogOutboxEvents
20260915201932_AddOffersAndCurrencySystem
20260917071735_AddTargetTypeToPromotions
```

No synthetic historical migration classes are created for these IDs. Their
physical effects are represented by the new forward baseline.

## Archived repository migrations

The 31 recoverable store migrations, their designer files, and the reconciled
pre-baseline snapshot are preserved under
`Archive/StoreMigrationsPreBaseline`. Their exact hashes are recorded in
`Archive/StoreMigrationsPreBaseline/SHA256SUMS`.

The archive is excluded from compilation. It is provenance evidence only and
must not be returned to the active `NeondbContext` migration assembly.

`Data/Migrations`, the `UsersDbContext` migration classes, and its snapshot are
outside this baseline and remain unchanged.

## Existing-live adoption rule

The baseline `Up()` and `Down()` are for fresh/disposable databases only. The
existing live database may adopt this baseline only by a separately approved,
single-row history operation after its schema manifest is revalidated. No live
adoption has been performed as part of baseline implementation.
