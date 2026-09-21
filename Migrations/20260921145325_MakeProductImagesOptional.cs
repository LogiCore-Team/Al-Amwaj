using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlAmwaj.Migrations
{
    /// <inheritdoc />
    public partial class MakeProductImagesOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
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

                    IF image_count > 3 THEN
                        RAISE EXCEPTION
                            'Product % must not have more than 3 images; found %',
                            product_to_check,
                            image_count;
                    END IF;

                    IF (image_count = 0 AND primary_count <> 0) OR
                       (image_count > 0 AND primary_count <> 1) THEN
                        RAISE EXCEPTION
                            'Product % must have no primary image when empty and exactly one otherwise; found % images and % primaries',
                            product_to_check,
                            image_count,
                            primary_count;
                    END IF;
                END
                $function$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $block$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM public.products AS product
                        WHERE NOT EXISTS (
                            SELECT 1
                            FROM public.product_images AS image
                            WHERE image.product_id = product.id))
                    THEN
                        RAISE EXCEPTION
                            'Cannot restore the required-image invariant while products without images exist.';
                    END IF;
                END
                $block$;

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
                """);
        }
    }
}
