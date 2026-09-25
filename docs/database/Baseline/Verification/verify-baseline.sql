\set ON_ERROR_STOP on
\pset pager off

BEGIN TRANSACTION READ ONLY;

SELECT count(*) AS public_table_count
FROM information_schema.tables
WHERE table_schema = 'public'
  AND table_type = 'BASE TABLE';

SELECT table_name
FROM information_schema.tables
WHERE table_schema = 'public'
  AND table_name IN (
      'catalog_outbox_events',
      'promotions',
      'promotion_products',
      'promotion_categories')
ORDER BY table_name;

SELECT
    child.relname AS child_table,
    con.conname,
    pg_get_constraintdef(con.oid, true) AS definition,
    con.convalidated
FROM pg_constraint AS con
JOIN pg_class AS child ON child.oid = con.conrelid
JOIN pg_namespace AS n ON n.oid = child.relnamespace
WHERE n.nspname = 'public'
  AND con.conname IN ('fk_user_cart', 'fk_user_order', 'fk_user_logs')
ORDER BY con.conname;

SELECT
    tbl.relname AS table_name,
    con.conname,
    pg_get_constraintdef(con.oid, true) AS definition,
    con.convalidated
FROM pg_constraint AS con
JOIN pg_class AS tbl ON tbl.oid = con.conrelid
JOIN pg_namespace AS n ON n.oid = tbl.relnamespace
WHERE n.nspname = 'public'
  AND con.conname IN (
      'ck_local_site_state_site_id',
      'ck_site_state_event_receipts_site_id',
      'ck_site_state_sync_checkpoints_site_id')
ORDER BY con.conname;

SELECT
    tbl.relname AS table_name,
    att.attname AS column_name,
    pg_get_expr(def.adbin, def.adrelid) AS default_expression,
    dep.deptype AS sequence_dependency,
    seq.relname AS sequence_name
FROM pg_class AS tbl
JOIN pg_namespace AS n ON n.oid = tbl.relnamespace
JOIN pg_attribute AS att
    ON att.attrelid = tbl.oid
   AND att.attnum > 0
   AND NOT att.attisdropped
JOIN pg_attrdef AS def
    ON def.adrelid = tbl.oid
   AND def.adnum = att.attnum
JOIN pg_depend AS dep
    ON dep.refclassid = 'pg_class'::regclass
   AND dep.refobjid = tbl.oid
   AND dep.refobjsubid = att.attnum
   AND dep.classid = 'pg_class'::regclass
   AND dep.deptype = 'a'
JOIN pg_class AS seq ON seq.oid = dep.objid
WHERE n.nspname = 'public'
  AND (tbl.relname, att.attname) IN (
      ('deliveryorders', 'orderid'),
      ('paymentmethods', 'id'),
      ('securitylogs', 'id'),
      ('storesettings', 'id'),
      ('users', 'id'),
      ('visits', 'id'))
ORDER BY tbl.relname;

SELECT
    seq.relname AS sequence_name,
    coalesce(tbl.relname, '') AS owned_table,
    coalesce(att.attname, '') AS owned_column,
    coalesce(dep.deptype::text, '') AS dependency_type
FROM pg_class AS seq
JOIN pg_namespace AS n ON n.oid = seq.relnamespace
LEFT JOIN pg_depend AS dep
    ON dep.classid = 'pg_class'::regclass
   AND dep.objid = seq.oid
   AND dep.refclassid = 'pg_class'::regclass
   AND dep.deptype IN ('a', 'i')
LEFT JOIN pg_class AS tbl ON tbl.oid = dep.refobjid
LEFT JOIN pg_attribute AS att
    ON att.attrelid = dep.refobjid
   AND att.attnum = dep.refobjsubid
WHERE n.nspname = 'public'
  AND seq.relname IN (
      'cartitems_id_identity_seq', 'carts_id_identity_seq',
      'categories_id_identity_seq', 'orderitems_id_identity_seq',
      'orders_id_identity_seq', 'products_id_identity_seq',
      'cartitems_id_seq', 'carts_id_seq', 'categories_id_seq',
      'orderitems_id_seq', 'orders_id_seq', 'products_id_seq')
ORDER BY seq.relname;

SELECT indexname, indexdef
FROM pg_indexes
WHERE schemaname = 'public'
  AND indexname IN (
      'ux_cartitems_cart_product_retail',
      'ix_sales_completed_effective_date')
ORDER BY indexname;

SELECT extname, extversion
FROM pg_extension
WHERE extname = 'pg_trgm';

SELECT "MigrationId", "ProductVersion"
FROM public."__EFMigrationsHistory"
ORDER BY "MigrationId";

SELECT count(*) AS forbidden_v1_table_count
FROM information_schema.tables
WHERE table_schema = 'public'
  AND table_name IN ('product_images', 'product_deletion_snapshots', 'audit_entries');

SELECT count(*) AS forbidden_v1_column_count
FROM information_schema.columns
WHERE table_schema = 'public'
  AND column_name IN ('normalized_name', 'yemeni_price', 'saudi_price');

SELECT table_name, column_name
FROM information_schema.columns
WHERE table_schema = 'public'
  AND column_name = 'is_active'
ORDER BY table_name;

ROLLBACK;
