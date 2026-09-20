\set ON_ERROR_STOP on
\pset pager off
\pset tuples_only on
\pset format unaligned
\pset fieldsep '|'

BEGIN TRANSACTION READ ONLY;

SELECT 'migration_history', count(*)
FROM public."__EFMigrationsHistory";

SELECT 'v1_migration', count(*)
FROM public."__EFMigrationsHistory"
WHERE "MigrationId" = '20260919153913_AddV1ProductCatalogDataModel';

SELECT table_name, column_name, data_type, is_nullable,
       coalesce(numeric_precision::text, ''), coalesce(numeric_scale::text, ''),
       coalesce(is_generated, ''), coalesce(generation_expression, ''),
       coalesce(column_default, '')
FROM information_schema.columns
WHERE table_schema = 'public'
  AND (
      table_name IN ('product_images', 'product_deletion_snapshots', 'audit_entries')
      OR (table_name = 'products' AND column_name IN
          ('normalized_name', 'company', 'yemeni_price', 'saudi_price', 'is_active', 'price'))
      OR (table_name = 'categories' AND column_name = 'normalized_name'))
ORDER BY table_name, ordinal_position;

SELECT c.relname, con.conname, con.contype,
       pg_get_constraintdef(con.oid, true), con.convalidated,
       con.condeferrable, con.condeferred
FROM pg_constraint AS con
JOIN pg_class AS c ON c.oid = con.conrelid
JOIN pg_namespace AS n ON n.oid = c.relnamespace
WHERE n.nspname = 'public'
  AND (
      c.relname IN ('product_images', 'product_deletion_snapshots', 'audit_entries')
      OR con.conname IN (
          'fk_category',
          'fk_product_order',
          'fk_sale_items_product',
          'ck_products_yemeni_price_positive',
          'ck_products_saudi_price_positive'))
ORDER BY c.relname, con.conname;

SELECT indexname, indexdef
FROM pg_indexes
WHERE schemaname = 'public'
  AND indexname IN (
      'ux_products_normalized_name',
      'ux_categories_normalized_name',
      'ux_product_images_product_display_order',
      'ux_product_images_one_primary',
      'ix_product_deletion_snapshots_expiry',
      'ux_product_deletion_snapshots_recoverable_product',
      'ix_audit_entries_actor_user_id',
      'ix_audit_entries_entity',
      'ix_audit_entries_occurred_at_utc',
      'ix_audit_entries_snapshot_correlation_id')
ORDER BY indexname;

SELECT p.proname, p.provolatile, p.proisstrict,
       pg_get_function_identity_arguments(p.oid)
FROM pg_proc AS p
JOIN pg_namespace AS n ON n.oid = p.pronamespace
WHERE n.nspname = 'public'
  AND p.proname IN (
      'normalize_catalog_name',
      'sync_product_legacy_price',
      'prevent_category_delete',
      'assert_product_image_invariants',
      'enforce_product_image_invariants')
ORDER BY p.proname;

SELECT c.relname, t.tgname, t.tgdeferrable, t.tginitdeferred,
       pg_get_triggerdef(t.oid, true)
FROM pg_trigger AS t
JOIN pg_class AS c ON c.oid = t.tgrelid
JOIN pg_namespace AS n ON n.oid = c.relnamespace
WHERE n.nspname = 'public'
  AND NOT t.tgisinternal
  AND t.tgname IN (
      'tr_products_sync_legacy_price',
      'tr_categories_prevent_delete',
      'ct_products_require_image_set',
      'ct_product_images_validate_set')
ORDER BY c.relname, t.tgname;

SELECT 'normalization_exact',
       public.normalize_catalog_name(E'  ABC   أ إ آ ى  '),
       public.normalize_catalog_name(E'سَلَام');

SELECT 'forbidden_unapproved_order_sale_changes', count(*)
FROM information_schema.columns
WHERE table_schema = 'public'
  AND table_name IN ('orders', 'orderitems', 'sales', 'sale_items')
  AND column_name IN ('normalized_name', 'yemeni_price', 'saudi_price');

ROLLBACK;
