\set ON_ERROR_STOP on
\pset tuples_only on
\pset format unaligned
\pset fieldsep '|'

BEGIN TRANSACTION READ ONLY;

WITH manifest(kind, object_name, definition) AS (
    SELECT
        'TABLE',
        n.nspname || '.' || c.relname,
        'kind=' || c.relkind::text
            || ';persistence=' || c.relpersistence::text
            || ';partition=' || c.relispartition::text
            || ';options=' || coalesce(array_to_string(c.reloptions, ','), '')
    FROM pg_class AS c
    JOIN pg_namespace AS n ON n.oid = c.relnamespace
    WHERE n.nspname = 'public'
      AND c.relkind IN ('r', 'p')

    UNION ALL

    SELECT
        'COLUMN',
        n.nspname || '.' || c.relname || '.' || a.attname,
        'position=' || a.attnum::text
            || ';type=' || format_type(a.atttypid, a.atttypmod)
            || ';notnull=' || a.attnotnull::text
            || ';default=' || coalesce(pg_get_expr(d.adbin, d.adrelid), '')
            || ';identity=' || a.attidentity::text
            || ';generated=' || a.attgenerated::text
            || ';collation=' || coalesce(coll.collname, '')
    FROM pg_attribute AS a
    JOIN pg_class AS c ON c.oid = a.attrelid
    JOIN pg_namespace AS n ON n.oid = c.relnamespace
    LEFT JOIN pg_attrdef AS d
        ON d.adrelid = a.attrelid
       AND d.adnum = a.attnum
    LEFT JOIN pg_collation AS coll ON coll.oid = a.attcollation
    WHERE n.nspname = 'public'
      AND c.relkind IN ('r', 'p')
      AND a.attnum > 0
      AND NOT a.attisdropped

    UNION ALL

    SELECT
        'CONSTRAINT',
        n.nspname || '.' || c.relname || '.' || con.conname,
        'type=' || con.contype::text
            || ';definition=' || pg_get_constraintdef(con.oid, true)
            || ';validated=' || con.convalidated::text
            || ';deferrable=' || con.condeferrable::text
            || ';deferred=' || con.condeferred::text
    FROM pg_constraint AS con
    JOIN pg_class AS c ON c.oid = con.conrelid
    JOIN pg_namespace AS n ON n.oid = c.relnamespace
    WHERE n.nspname = 'public'

    UNION ALL

    SELECT
        'INDEX',
        schemaname || '.' || indexname,
        indexdef
    FROM pg_indexes
    WHERE schemaname = 'public'

    UNION ALL

    SELECT
        'SEQUENCE',
        n.nspname || '.' || seq.relname,
        'type=' || format_type(s.seqtypid, NULL)
            || ';start=' || s.seqstart::text
            || ';increment=' || s.seqincrement::text
            || ';min=' || s.seqmin::text
            || ';max=' || s.seqmax::text
            || ';cache=' || s.seqcache::text
            || ';cycle=' || s.seqcycle::text
            || ';owned_table=' || coalesce(tbl_n.nspname || '.' || tbl.relname, '')
            || ';owned_column=' || coalesce(att.attname, '')
            || ';dependency=' || coalesce(dep.deptype::text, '')
    FROM pg_sequence AS s
    JOIN pg_class AS seq ON seq.oid = s.seqrelid
    JOIN pg_namespace AS n ON n.oid = seq.relnamespace
    LEFT JOIN pg_depend AS dep
        ON dep.classid = 'pg_class'::regclass
       AND dep.objid = seq.oid
       AND dep.refclassid = 'pg_class'::regclass
       AND dep.deptype IN ('a', 'i')
    LEFT JOIN pg_class AS tbl ON tbl.oid = dep.refobjid
    LEFT JOIN pg_namespace AS tbl_n ON tbl_n.oid = tbl.relnamespace
    LEFT JOIN pg_attribute AS att
        ON att.attrelid = dep.refobjid
       AND att.attnum = dep.refobjsubid
    WHERE n.nspname = 'public'

    UNION ALL

    SELECT
        'EXTENSION',
        ext.extname,
        'version=' || ext.extversion || ';schema=' || n.nspname
    FROM pg_extension AS ext
    JOIN pg_namespace AS n ON n.oid = ext.extnamespace
    WHERE ext.extname <> 'plpgsql'

    UNION ALL

    SELECT
        'VIEW',
        schemaname || '.' || viewname,
        definition
    FROM pg_views
    WHERE schemaname = 'public'

    UNION ALL

    SELECT
        'TRIGGER',
        n.nspname || '.' || c.relname || '.' || t.tgname,
        pg_get_triggerdef(t.oid, true)
    FROM pg_trigger AS t
    JOIN pg_class AS c ON c.oid = t.tgrelid
    JOIN pg_namespace AS n ON n.oid = c.relnamespace
    WHERE n.nspname = 'public'
      AND NOT t.tgisinternal

    UNION ALL

    SELECT
        'ROUTINE',
        n.nspname || '.' || p.proname || '(' || pg_get_function_identity_arguments(p.oid) || ')',
        pg_get_functiondef(p.oid)
    FROM pg_proc AS p
    JOIN pg_namespace AS n ON n.oid = p.pronamespace
    LEFT JOIN pg_depend AS dep
        ON dep.classid = 'pg_proc'::regclass
       AND dep.objid = p.oid
       AND dep.deptype = 'e'
    WHERE n.nspname = 'public'
      AND dep.objid IS NULL
)
SELECT kind, object_name, definition
FROM manifest
ORDER BY kind, object_name, definition;

ROLLBACK;
