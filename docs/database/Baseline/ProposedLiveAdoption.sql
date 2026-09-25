-- PROPOSED ONLY. DO NOT EXECUTE WITHOUT SEPARATE LIVE-ADOPTION APPROVAL.
-- This records the already-existing schema baseline. It never executes the
-- baseline migration Up() and performs no schema DDL.
--
-- Required external gate immediately before execution:
--   capture-schema-manifest.sql + compare-schema-manifests.ps1 must report
--   SCHEMA_MATCH against Artifacts/live-schema.manifest.

BEGIN;

SET LOCAL lock_timeout = '10s';
SET LOCAL statement_timeout = '60s';

-- Same key used by DatabaseMigrationCoordinator.
SELECT pg_advisory_xact_lock(4705513123603106119);

DO $baseline_adoption_preflight$
DECLARE
    history_count integer;
    history_fingerprint text;
    table_count integer;
    column_count integer;
    constraint_count integer;
    index_count integer;
    sequence_count integer;
BEGIN
    SELECT count(*),
           md5(string_agg("MigrationId" || ':' || "ProductVersion", E'\n' ORDER BY "MigrationId"))
    INTO history_count, history_fingerprint
    FROM public."__EFMigrationsHistory";

    IF history_count <> 37 THEN
        RAISE EXCEPTION 'Expected 37 pre-baseline history rows, found %', history_count;
    END IF;

    IF history_fingerprint <> '166f14b7461be495299169082193dd23' THEN
        RAISE EXCEPTION 'Pre-baseline migration-history fingerprint does not match';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM public."__EFMigrationsHistory"
        WHERE "MigrationId" = '20260919112909_StoreSchemaBaseline'
    ) THEN
        RAISE EXCEPTION 'Baseline history marker already exists';
    END IF;

    SELECT count(*) INTO table_count
    FROM pg_class AS c
    JOIN pg_namespace AS n ON n.oid = c.relnamespace
    WHERE n.nspname = 'public' AND c.relkind IN ('r', 'p');

    SELECT count(*) INTO column_count
    FROM pg_attribute AS a
    JOIN pg_class AS c ON c.oid = a.attrelid
    JOIN pg_namespace AS n ON n.oid = c.relnamespace
    WHERE n.nspname = 'public'
      AND c.relkind IN ('r', 'p')
      AND a.attnum > 0
      AND NOT a.attisdropped;

    SELECT count(*) INTO constraint_count
    FROM pg_constraint AS con
    JOIN pg_class AS c ON c.oid = con.conrelid
    JOIN pg_namespace AS n ON n.oid = c.relnamespace
    WHERE n.nspname = 'public';

    SELECT count(*) INTO index_count
    FROM pg_indexes
    WHERE schemaname = 'public';

    SELECT count(*) INTO sequence_count
    FROM pg_sequence AS seq
    JOIN pg_class AS c ON c.oid = seq.seqrelid
    JOIN pg_namespace AS n ON n.oid = c.relnamespace
    WHERE n.nspname = 'public';

    IF (table_count, column_count, constraint_count, index_count, sequence_count)
        <> (31, 289, 282, 70, 28) THEN
        RAISE EXCEPTION
            'Schema object counts differ: tables %, columns %, constraints %, indexes %, sequences %',
            table_count, column_count, constraint_count, index_count, sequence_count;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_extension WHERE extname = 'pg_trgm') THEN
        RAISE EXCEPTION 'Required pg_trgm extension is missing';
    END IF;

    IF 3 <> (
        SELECT count(*)
        FROM pg_constraint
        WHERE conname IN ('fk_user_cart', 'fk_user_order', 'fk_user_logs')
          AND convalidated
    ) THEN
        RAISE EXCEPTION 'The three repaired UserSite foreign keys are not present and validated';
    END IF;

    IF 3 <> (
        SELECT count(*)
        FROM pg_constraint
        WHERE conname IN (
            'ck_local_site_state_site_id',
            'ck_site_state_event_receipts_site_id',
            'ck_site_state_sync_checkpoints_site_id')
          AND pg_get_constraintdef(oid, true) = 'CHECK (siteid >= 1)'
          AND convalidated
    ) THEN
        RAISE EXCEPTION 'The siteid >= 1 constraints do not match the approved definition';
    END IF;
END
$baseline_adoption_preflight$;

INSERT INTO public."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260919112909_StoreSchemaBaseline', '9.0.0');

DO $baseline_adoption_postcheck$
BEGIN
    IF (SELECT count(*) FROM public."__EFMigrationsHistory") <> 38 THEN
        RAISE EXCEPTION 'Expected 38 history rows after baseline adoption';
    END IF;

    IF (SELECT count(*)
        FROM public."__EFMigrationsHistory"
        WHERE "MigrationId" = '20260919112909_StoreSchemaBaseline'
          AND "ProductVersion" = '9.0.0') <> 1 THEN
        RAISE EXCEPTION 'Baseline marker postcondition failed';
    END IF;
END
$baseline_adoption_postcheck$;

COMMIT;
