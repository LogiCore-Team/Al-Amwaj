using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AlAmwaj.Migrations
{
    /// <inheritdoc />
    public partial class AddV1ProductCatalogDataModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE OR REPLACE FUNCTION public.normalize_catalog_name(input_name text)
                RETURNS text
                LANGUAGE sql
                IMMUTABLE
                STRICT
                PARALLEL SAFE
                AS $function$
                    SELECT lower(
                        regexp_replace(
                            translate(btrim(input_name), 'أإآى', 'اااي'),
                            '\s+',
                            ' ',
                            'g'));
                $function$;

                DO $preflight$
                BEGIN
                    IF EXISTS (SELECT 1 FROM public.products) THEN
                        RAISE EXCEPTION
                            'V1 catalog migration requires an explicit approved price/image backfill when products exist';
                    END IF;

                    IF EXISTS (
                        SELECT public.normalize_catalog_name(name)
                        FROM public.categories
                        GROUP BY public.normalize_catalog_name(name)
                        HAVING count(*) > 1)
                    THEN
                        RAISE EXCEPTION
                            'V1 catalog migration found duplicate normalized category names';
                    END IF;
                END
                $preflight$;
                """);

            migrationBuilder.DropForeignKey(
                name: "fk_category",
                table: "products");

            migrationBuilder.AlterColumn<decimal>(
                name: "price",
                table: "products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(10,2)",
                oldPrecision: 10,
                oldScale: 2);

            migrationBuilder.AddColumn<string>(
                name: "company",
                table: "products",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "products",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "saudi_price",
                table: "products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false);

            migrationBuilder.AddColumn<decimal>(
                name: "yemeni_price",
                table: "products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false);

            migrationBuilder.AddColumn<string>(
                name: "normalized_name",
                table: "products",
                type: "text",
                nullable: false,
                computedColumnSql: "public.normalize_catalog_name(name)",
                stored: true);

            migrationBuilder.AddColumn<string>(
                name: "normalized_name",
                table: "categories",
                type: "text",
                nullable: false,
                computedColumnSql: "public.normalize_catalog_name(name)",
                stored: true);

            migrationBuilder.CreateTable(
                name: "audit_entries",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    actor_user_id = table.Column<int>(type: "integer", nullable: true),
                    action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    entity_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    entity_identifier = table.Column<string>(type: "text", nullable: false),
                    outcome = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    context = table.Column<string>(type: "jsonb", nullable: true),
                    snapshot_correlation_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("audit_entries_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_audit_entries_actor",
                        column: x => x.actor_user_id,
                        principalTable: "UserSite",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "product_deletion_snapshots",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    deleted_product_id = table.Column<int>(type: "integer", nullable: false),
                    snapshot_version = table.Column<short>(type: "smallint", nullable: false),
                    captured_state = table.Column<string>(type: "jsonb", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    restoration_state = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    restored_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("product_deletion_snapshots_pkey", x => x.id);
                    table.CheckConstraint("ck_product_deletion_snapshots_expiry", "expires_at_utc = created_at_utc + interval '24 hours'");
                    table.CheckConstraint("ck_product_deletion_snapshots_version", "snapshot_version > 0");
                });

            migrationBuilder.CreateTable(
                name: "product_images",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    image_reference = table.Column<string>(type: "text", nullable: false),
                    display_order = table.Column<short>(type: "smallint", nullable: false),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("product_images_pkey", x => x.id);
                    table.CheckConstraint("ck_product_images_display_order", "display_order BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "fk_product_images_product",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_products_normalized_name",
                table: "products",
                column: "normalized_name",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_saudi_price_positive",
                table: "products",
                sql: "saudi_price > 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_products_yemeni_price_positive",
                table: "products",
                sql: "yemeni_price > 0");

            migrationBuilder.CreateIndex(
                name: "ux_categories_normalized_name",
                table: "categories",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_actor_user_id",
                table: "audit_entries",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_entity",
                table: "audit_entries",
                columns: new[] { "entity_type", "entity_identifier" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_occurred_at_utc",
                table: "audit_entries",
                column: "occurred_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_snapshot_correlation_id",
                table: "audit_entries",
                column: "snapshot_correlation_id",
                filter: "snapshot_correlation_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_product_deletion_snapshots_expiry",
                table: "product_deletion_snapshots",
                columns: new[] { "restoration_state", "expires_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ux_product_deletion_snapshots_recoverable_product",
                table: "product_deletion_snapshots",
                column: "deleted_product_id",
                unique: true,
                filter: "restoration_state = 'Recoverable'");

            migrationBuilder.CreateIndex(
                name: "ux_product_images_one_primary",
                table: "product_images",
                column: "product_id",
                unique: true,
                filter: "is_primary");

            migrationBuilder.Sql(
                """
                ALTER TABLE public.product_images
                ADD CONSTRAINT ux_product_images_product_display_order
                UNIQUE (product_id, display_order)
                DEFERRABLE INITIALLY IMMEDIATE;
                """);

            migrationBuilder.AddForeignKey(
                name: "fk_category",
                table: "products",
                column: "categoryid",
                principalTable: "categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(
                """
                CREATE OR REPLACE FUNCTION public.sync_product_legacy_price()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $function$
                BEGIN
                    IF TG_OP = 'INSERT' THEN
                        IF NEW.yemeni_price IS NULL THEN
                            NEW.yemeni_price := NEW.price;
                        ELSE
                            NEW.price := NEW.yemeni_price;
                        END IF;
                    ELSIF NEW.yemeni_price IS DISTINCT FROM OLD.yemeni_price THEN
                        NEW.price := NEW.yemeni_price;
                    ELSIF NEW.price IS DISTINCT FROM OLD.price THEN
                        NEW.yemeni_price := NEW.price;
                    END IF;

                    RETURN NEW;
                END
                $function$;

                CREATE TRIGGER tr_products_sync_legacy_price
                BEFORE INSERT OR UPDATE OF price, yemeni_price
                ON public.products
                FOR EACH ROW
                EXECUTE FUNCTION public.sync_product_legacy_price();

                CREATE OR REPLACE FUNCTION public.prevent_category_delete()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $function$
                BEGIN
                    RAISE EXCEPTION 'Category deletion is prohibited';
                END
                $function$;

                CREATE TRIGGER tr_categories_prevent_delete
                BEFORE DELETE ON public.categories
                FOR EACH ROW
                EXECUTE FUNCTION public.prevent_category_delete();

                CREATE OR REPLACE FUNCTION public.assert_product_image_invariants(product_to_check integer)
                RETURNS void
                LANGUAGE plpgsql
                AS $function$
                DECLARE
                    image_count integer;
                    primary_count integer;
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM public.products
                        WHERE id = product_to_check)
                    THEN
                        RETURN;
                    END IF;

                    SELECT count(*), count(*) FILTER (WHERE is_primary)
                    INTO image_count, primary_count
                    FROM public.product_images
                    WHERE product_id = product_to_check;

                    IF image_count < 1 OR image_count > 3 THEN
                        RAISE EXCEPTION
                            'Product % must have between 1 and 3 images; found %',
                            product_to_check,
                            image_count;
                    END IF;

                    IF primary_count <> 1 THEN
                        RAISE EXCEPTION
                            'Product % must have exactly one primary image; found %',
                            product_to_check,
                            primary_count;
                    END IF;
                END
                $function$;

                CREATE OR REPLACE FUNCTION public.enforce_product_image_invariants()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $function$
                BEGIN
                    IF TG_TABLE_NAME = 'products' THEN
                        PERFORM public.assert_product_image_invariants(NEW.id);
                        RETURN NULL;
                    END IF;

                    IF TG_OP = 'DELETE' THEN
                        PERFORM public.assert_product_image_invariants(OLD.product_id);
                    ELSIF TG_OP = 'UPDATE' THEN
                        PERFORM public.assert_product_image_invariants(NEW.product_id);
                        IF OLD.product_id IS DISTINCT FROM NEW.product_id THEN
                            PERFORM public.assert_product_image_invariants(OLD.product_id);
                        END IF;
                    ELSE
                        PERFORM public.assert_product_image_invariants(NEW.product_id);
                    END IF;

                    RETURN NULL;
                END
                $function$;

                CREATE CONSTRAINT TRIGGER ct_products_require_image_set
                AFTER INSERT ON public.products
                DEFERRABLE INITIALLY DEFERRED
                FOR EACH ROW
                EXECUTE FUNCTION public.enforce_product_image_invariants();

                CREATE CONSTRAINT TRIGGER ct_product_images_validate_set
                AFTER INSERT OR UPDATE OR DELETE ON public.product_images
                DEFERRABLE INITIALLY DEFERRED
                FOR EACH ROW
                EXECUTE FUNCTION public.enforce_product_image_invariants();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TRIGGER IF EXISTS ct_product_images_validate_set ON public.product_images;
                DROP TRIGGER IF EXISTS ct_products_require_image_set ON public.products;
                DROP FUNCTION IF EXISTS public.enforce_product_image_invariants();
                DROP FUNCTION IF EXISTS public.assert_product_image_invariants(integer);

                DROP TRIGGER IF EXISTS tr_categories_prevent_delete ON public.categories;
                DROP FUNCTION IF EXISTS public.prevent_category_delete();

                DROP TRIGGER IF EXISTS tr_products_sync_legacy_price ON public.products;
                DROP FUNCTION IF EXISTS public.sync_product_legacy_price();
                """);

            migrationBuilder.DropForeignKey(
                name: "fk_category",
                table: "products");

            migrationBuilder.DropTable(
                name: "audit_entries");

            migrationBuilder.DropTable(
                name: "product_deletion_snapshots");

            migrationBuilder.DropTable(
                name: "product_images");

            migrationBuilder.DropIndex(
                name: "ux_products_normalized_name",
                table: "products");

            migrationBuilder.DropCheckConstraint(
                name: "ck_products_saudi_price_positive",
                table: "products");

            migrationBuilder.DropCheckConstraint(
                name: "ck_products_yemeni_price_positive",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ux_categories_normalized_name",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "normalized_name",
                table: "products");

            migrationBuilder.DropColumn(
                name: "normalized_name",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "company",
                table: "products");

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "products");

            migrationBuilder.DropColumn(
                name: "saudi_price",
                table: "products");

            migrationBuilder.DropColumn(
                name: "yemeni_price",
                table: "products");

            migrationBuilder.AlterColumn<decimal>(
                name: "price",
                table: "products",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddForeignKey(
                name: "fk_category",
                table: "products",
                column: "categoryid",
                principalTable: "categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.Sql("DROP FUNCTION IF EXISTS public.normalize_catalog_name(text);");
        }
    }
}
