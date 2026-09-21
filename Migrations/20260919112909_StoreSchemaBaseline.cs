using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AlAmwaj.Migrations
{
    /// <inheritdoc />
    public partial class StoreSchemaBaseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateTable(
                name: "capability_event_receipts",
                columns: table => new
                {
                    deliveryid = table.Column<Guid>(type: "uuid", nullable: false),
                    siteid = table.Column<int>(type: "integer", nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    payloadsha256 = table.Column<byte[]>(type: "bytea", nullable: false),
                    decision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    recordedatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("capability_event_receipts_pkey", x => x.deliveryid);
                    table.CheckConstraint("ck_capability_receipts_decision", "decision IN ('Applied', 'Equal', 'Stale', 'EqualConflict')");
                    table.CheckConstraint("ck_capability_receipts_hash_length", "octet_length(payloadsha256) = 32");
                    table.CheckConstraint("ck_capability_receipts_revision", "revision >= 1");
                    table.CheckConstraint("ck_capability_receipts_site_id", "siteid >= 1");
                });

            migrationBuilder.CreateTable(
                name: "capability_sync_checkpoints",
                columns: table => new
                {
                    siteid = table.Column<int>(type: "integer", nullable: false),
                    lastattemptedrevision = table.Column<long>(type: "bigint", nullable: true),
                    lastobservedremoterevision = table.Column<long>(type: "bigint", nullable: true),
                    lastsuccessfullyappliedrevision = table.Column<long>(type: "bigint", nullable: true),
                    lastattemptatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    lastsuccessatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    health = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    lastfailurecategory = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    updatedatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("capability_sync_checkpoints_pkey", x => x.siteid);
                    table.CheckConstraint("ck_capability_checkpoint_applied_revision", "lastsuccessfullyappliedrevision IS NULL OR lastsuccessfullyappliedrevision >= 1");
                    table.CheckConstraint("ck_capability_checkpoint_attempted_revision", "lastattemptedrevision IS NULL OR lastattemptedrevision >= 1");
                    table.CheckConstraint("ck_capability_checkpoint_observed_revision", "lastobservedremoterevision IS NULL OR lastobservedremoterevision >= 1");
                    table.CheckConstraint("ck_capability_checkpoint_site_id", "siteid >= 1");
                });

            migrationBuilder.CreateTable(
                name: "categories",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    imageurl = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("categories_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "DataProtectionKeys",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FriendlyName = table.Column<string>(type: "text", nullable: true),
                    Xml = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataProtectionKeys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "local_capability_snapshots",
                columns: table => new
                {
                    siteid = table.Column<int>(type: "integer", nullable: false),
                    contractversion = table.Column<int>(type: "integer", nullable: false),
                    catalogversion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    snapshotjson = table.Column<string>(type: "jsonb", nullable: false),
                    payloadsha256 = table.Column<byte[]>(type: "bytea", nullable: false),
                    generatedatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    effectiveatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    appliedatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("local_capability_snapshots_pkey", x => x.siteid);
                    table.CheckConstraint("ck_local_capability_contract_version", "contractversion = 1");
                    table.CheckConstraint("ck_local_capability_hash_length", "octet_length(payloadsha256) = 32");
                    table.CheckConstraint("ck_local_capability_revision", "revision >= 1");
                    table.CheckConstraint("ck_local_capability_site_id", "siteid >= 1");
                });

            migrationBuilder.CreateTable(
                name: "local_site_state_snapshots",
                columns: table => new
                {
                    siteid = table.Column<int>(type: "integer", nullable: false),
                    contractversion = table.Column<int>(type: "integer", nullable: false),
                    mode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    effectiveatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expiresatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    sitename = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    siteurl = table.Column<string>(type: "text", nullable: false),
                    startdate = table.Column<DateOnly>(type: "date", nullable: false),
                    originaldurationdays = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("local_site_state_snapshots_pkey", x => x.siteid);
                    table.CheckConstraint("ck_local_site_state_contract_version", "contractversion = 1");
                    table.CheckConstraint("ck_local_site_state_duration", "originaldurationdays > 0");
                    table.CheckConstraint("ck_local_site_state_mode", "mode IN ('Online', 'Development', 'Offline')");
                    table.CheckConstraint("ck_local_site_state_revision", "revision >= 1");
                    table.CheckConstraint("ck_local_site_state_site_id", "siteid >= 1");
                });

            migrationBuilder.CreateTable(
                name: "sales_days",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    date = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValueSql: "'Open'::character varying"),
                    opening_balance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    total_sales = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    total_cash = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    total_transfer = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    total_wallet = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    total_returns = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    net_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_by = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    closed_by = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "(CURRENT_TIMESTAMP + '03:00:00'::interval)"),
                    closed_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("sales_days_pkey", x => x.id);
                    table.CheckConstraint("ck_sales_days_opening_balance_nonnegative", "opening_balance >= 0");
                    table.CheckConstraint("ck_sales_days_totals_nonnegative", "total_sales >= 0 AND total_cash >= 0 AND total_transfer >= 0 AND total_wallet >= 0 AND total_returns >= 0 AND net_total >= 0");
                });

            migrationBuilder.CreateTable(
                name: "site_state_event_receipts",
                columns: table => new
                {
                    deliveryid = table.Column<Guid>(type: "uuid", nullable: false),
                    siteid = table.Column<int>(type: "integer", nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    payloadsha256 = table.Column<byte[]>(type: "bytea", nullable: false),
                    decision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    recordedatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("site_state_event_receipts_pkey", x => x.deliveryid);
                    table.CheckConstraint("ck_site_state_event_receipts_decision", "decision IN ('Applied', 'Equal', 'EqualConflict', 'Stale')");
                    table.CheckConstraint("ck_site_state_event_receipts_hash_length", "octet_length(payloadsha256) = 32");
                    table.CheckConstraint("ck_site_state_event_receipts_revision", "revision >= 1");
                    table.CheckConstraint("ck_site_state_event_receipts_site_id", "siteid >= 1");
                });

            migrationBuilder.CreateTable(
                name: "site_state_sync_checkpoints",
                columns: table => new
                {
                    siteid = table.Column<int>(type: "integer", nullable: false),
                    lastattemptatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    lastsuccessatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lastobservedremoterevision = table.Column<long>(type: "bigint", nullable: true),
                    consecutivefailures = table.Column<int>(type: "integer", nullable: false),
                    lastfailurecode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    updatedatutc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("site_state_sync_checkpoints_pkey", x => x.siteid);
                    table.CheckConstraint("ck_site_state_sync_checkpoints_failures", "consecutivefailures >= 0");
                    table.CheckConstraint("ck_site_state_sync_checkpoints_remote_revision", "lastobservedremoterevision IS NULL OR lastobservedremoterevision >= 1");
                    table.CheckConstraint("ck_site_state_sync_checkpoints_site_id", "siteid >= 1");
                });

            migrationBuilder.CreateTable(
                name: "storesettings",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    whatsappnumber = table.Column<string>(type: "text", nullable: true, defaultValueSql: "''::text"),
                    contactemail = table.Column<string>(type: "text", nullable: true, defaultValueSql: "''::text"),
                    instagramlink = table.Column<string>(type: "text", nullable: true, defaultValueSql: "''::text"),
                    twitterlink = table.Column<string>(type: "text", nullable: true, defaultValueSql: "''::text"),
                    tiktoklink = table.Column<string>(type: "text", nullable: true, defaultValueSql: "''::text"),
                    featuredcategoryid = table.Column<int>(type: "integer", nullable: true),
                    heromarketingtext = table.Column<string>(type: "text", nullable: true, defaultValueSql: "''::text"),
                    heromarketingdesc = table.Column<string>(type: "text", nullable: true, defaultValueSql: "''::text")
                },
                constraints: table =>
                {
                    table.PrimaryKey("storesettings_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    phone = table.Column<string>(type: "text", nullable: false),
                    passwordhash = table.Column<string>(type: "text", nullable: false),
                    role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValueSql: "'Customer'::character varying"),
                    createdat = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    email = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("users_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "UserSite",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    UserID = table.Column<int>(type: "integer", nullable: false),
                    Role = table.Column<string>(type: "character varying", nullable: true, defaultValueSql: "'Customer'::character varying"),
                    SearchNameSyncVersion = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("UserSite_pkey", x => x.id);
                    table.UniqueConstraint("AK_UserSite_UserID", x => x.UserID);
                });

            migrationBuilder.CreateTable(
                name: "visits",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    visitdate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "(CURRENT_TIMESTAMP + '03:00:00'::interval)"),
                    visitorname = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    country = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    governorate = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    device = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    browser = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("visits_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "products",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    categoryid = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    stockquantity = table.Column<int>(type: "integer", nullable: false),
                    stock_unit = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "Piece"),
                    volume_ml = table.Column<int>(type: "integer", nullable: true),
                    is_retail_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    imageurl = table.Column<string>(type: "text", nullable: true),
                    createdat = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "(CURRENT_TIMESTAMP + '03:00:00'::interval)"),
                    brand = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    total_sold = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    sales_last_updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("products_pkey", x => x.id);
                    table.CheckConstraint("ck_products_price_nonnegative", "price >= 0");
                    table.CheckConstraint("ck_products_retail_requires_ml", "(is_retail_enabled = false) OR (stock_unit = 'Ml' AND volume_ml IS NOT NULL AND volume_ml > 0)");
                    table.CheckConstraint("ck_products_stock_unit", "stock_unit IN ('Piece', 'Ml')");
                    table.CheckConstraint("ck_products_stockquantity_nonnegative", "stockquantity >= 0");
                    table.CheckConstraint("ck_products_volume_for_ml", "(stock_unit = 'Piece' AND volume_ml IS NULL) OR (stock_unit = 'Ml' AND volume_ml IS NOT NULL AND volume_ml > 0)");
                    table.ForeignKey(
                        name: "fk_category",
                        column: x => x.categoryid,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sales",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sales_day_id = table.Column<int>(type: "integer", nullable: false),
                    invoice_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    customer_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    customer_phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    total_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    discount_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    final_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValueSql: "'Draft'::character varying"),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_by = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "(CURRENT_TIMESTAMP + '03:00:00'::interval)"),
                    completed_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    draft_revision = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    edit_session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    edit_locked_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    edit_lock_expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("sales_pkey", x => x.id);
                    table.CheckConstraint("ck_sales_amounts_nonnegative", "total_amount >= 0 AND discount_total >= 0 AND final_amount >= 0");
                    table.ForeignKey(
                        name: "fk_sales_sales_day",
                        column: x => x.sales_day_id,
                        principalTable: "sales_days",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "paymentmethods",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    accountholdername = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    accountnumber = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    instructions = table.Column<string>(type: "text", nullable: true),
                    cardcolor = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    isactive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    storesettingsid = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("paymentmethods_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_paymentmethods_storesettings",
                        column: x => x.storesettingsid,
                        principalTable: "storesettings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "carts",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    userid = table.Column<int>(type: "integer", nullable: false),
                    createdat = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "(CURRENT_TIMESTAMP + '03:00:00'::interval)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("carts_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_cart",
                        column: x => x.userid,
                        principalTable: "UserSite",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "orders",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    userid = table.Column<int>(type: "integer", nullable: false),
                    orderdate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    totalamount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    stockdeducted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    trackingnumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TimeState = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "(CURRENT_TIMESTAMP + '03:00:00'::interval)"),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    admin_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    paymentmethod = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    paymentstatus = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValueSql: "'Unpaid'::character varying"),
                    receipturl = table.Column<string>(type: "text", nullable: true),
                    paymentverifiedat = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    paymentverifiedbyuserid = table.Column<int>(type: "integer", nullable: true),
                    paymentreviewedat = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    paymentreviewedbyuserid = table.Column<int>(type: "integer", nullable: true),
                    workflowstate = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    finalfulfilledamount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    cancelledat = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("orders_pkey", x => x.id);
                    table.CheckConstraint("ck_orders_dh03_cancelledat", "(status = 'Cancelled') = (cancelledat IS NOT NULL)");
                    table.CheckConstraint("ck_orders_dh03_conflict", "workflowstate <> 'ConflictAwaitingDecision' OR (status = 'Pending' AND NOT stockdeducted AND paymentstatus <> 'Paid' AND paymentverifiedat IS NULL AND paymentverifiedbyuserid IS NULL AND finalfulfilledamount IS NULL)");
                    table.CheckConstraint("ck_orders_dh03_paid", "status <> 'Paid' OR (stockdeducted AND paymentstatus = 'Paid' AND paymentverifiedat IS NOT NULL AND paymentverifiedbyuserid IS NOT NULL AND paymentreviewedat IS NOT NULL AND paymentreviewedbyuserid = paymentverifiedbyuserid AND finalfulfilledamount IS NOT NULL)");
                    table.CheckConstraint("ck_orders_dh03_status", "status IN ('Pending', 'Paid', 'Processed', 'Shipped', 'Delivered', 'Cancelled', 'Refunded')");
                    table.CheckConstraint("ck_orders_dh03_stock_owner", "NOT stockdeducted OR status IN ('Paid', 'Processed', 'Shipped', 'Delivered')");
                    table.CheckConstraint("ck_orders_finalfulfilledamount_range", "finalfulfilledamount IS NULL OR (finalfulfilledamount >= 0 AND finalfulfilledamount <= totalamount)");
                    table.CheckConstraint("ck_orders_payment_review_pair", "(paymentreviewedat IS NULL) = (paymentreviewedbyuserid IS NULL)");
                    table.CheckConstraint("ck_orders_payment_verification_pair", "(paymentverifiedat IS NULL) = (paymentverifiedbyuserid IS NULL)");
                    table.CheckConstraint("ck_orders_totalamount_nonnegative", "totalamount >= 0");
                    table.CheckConstraint("ck_orders_workflowstate", "workflowstate IS NULL OR workflowstate IN ('ConflictAwaitingDecision', 'ConflictResolvedContinue', 'ConflictResolvedCancel')");
                    table.ForeignKey(
                        name: "fk_user_order",
                        column: x => x.userid,
                        principalTable: "UserSite",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "securitylogs",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    userid = table.Column<int>(type: "integer", nullable: true),
                    action = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ipaddress = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: false),
                    deviceinfo = table.Column<string>(type: "text", nullable: true),
                    riskscore = table.Column<int>(type: "integer", nullable: true, defaultValue: 0),
                    createdat = table.Column<DateTime>(type: "timestamp without time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("securitylogs_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_logs",
                        column: x => x.userid,
                        principalTable: "UserSite",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "product_retail_prices",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    size_ml = table.Column<int>(type: "integer", nullable: false),
                    price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("product_retail_prices_pkey", x => x.id);
                    table.CheckConstraint("ck_product_retail_prices_price_positive", "price > 0");
                    table.CheckConstraint("ck_product_retail_prices_size_positive", "size_ml > 0");
                    table.ForeignKey(
                        name: "fk_product_retail_prices_product",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sale_payments",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<int>(type: "integer", nullable: false),
                    payment_method_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    transaction_reference = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false, defaultValueSql: "(CURRENT_TIMESTAMP + '03:00:00'::interval)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("sale_payments_pkey", x => x.id);
                    table.CheckConstraint("CK_SalePayment_Amount_Positive", "amount > 0");
                    table.ForeignKey(
                        name: "fk_sale_payments_payment_method",
                        column: x => x.payment_method_id,
                        principalTable: "paymentmethods",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_payments_sale",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "deliveryorders",
                columns: table => new
                {
                    orderid = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    fullname = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    phonenumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    secondphonenumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    governorate = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    district = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("deliveryorders_pkey", x => x.orderid);
                    table.ForeignKey(
                        name: "FK_deliveryorders_orders_orderid",
                        column: x => x.orderid,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "orderdetails",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    orderid = table.Column<int>(type: "integer", nullable: false),
                    recipientname = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    recipientphone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    governorate = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    region = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    district = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    fulladdress = table.Column<string>(type: "text", nullable: true),
                    paymentmethod = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    accountname = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    accountnumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    transferreferencenumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    paymentimagepath = table.Column<string>(type: "text", nullable: true),
                    paymentnotes = table.Column<string>(type: "text", nullable: true),
                    createdat = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    updatedat = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("orderdetails_pkey", x => x.id);
                    table.ForeignKey(
                        name: "fk_orderdetails_order",
                        column: x => x.orderid,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cartitems",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cartid = table.Column<int>(type: "integer", nullable: false),
                    productid = table.Column<int>(type: "integer", nullable: false),
                    retail_price_id = table.Column<int>(type: "integer", nullable: true),
                    quantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("cartitems_pkey", x => x.id);
                    table.CheckConstraint("ck_cartitems_quantity_nonnegative", "quantity >= 0");
                    table.ForeignKey(
                        name: "fk_cart",
                        column: x => x.cartid,
                        principalTable: "carts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_cartitems_retail_price",
                        column: x => x.retail_price_id,
                        principalTable: "product_retail_prices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_product_cart",
                        column: x => x.productid,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "orderitems",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    orderid = table.Column<int>(type: "integer", nullable: false),
                    productid = table.Column<int>(type: "integer", nullable: false),
                    retail_price_id = table.Column<int>(type: "integer", nullable: true),
                    retail_size_ml = table.Column<int>(type: "integer", nullable: true),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    unitprice = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    fulfilled_quantity = table.Column<int>(type: "integer", nullable: true),
                    unavailable_quantity = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("orderitems_pkey", x => x.id);
                    table.CheckConstraint("ck_orderitems_fulfilled_quantity_range", "fulfilled_quantity IS NULL OR (fulfilled_quantity >= 0 AND fulfilled_quantity <= quantity)");
                    table.CheckConstraint("ck_orderitems_quantity_positive", "quantity > 0");
                    table.CheckConstraint("ck_orderitems_unavailable_quantity_range", "unavailable_quantity IS NULL OR (unavailable_quantity >= 0 AND unavailable_quantity <= quantity)");
                    table.CheckConstraint("ck_orderitems_unitprice_nonnegative", "unitprice >= 0");
                    table.ForeignKey(
                        name: "fk_order",
                        column: x => x.orderid,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_orderitems_retail_price",
                        column: x => x.retail_price_id,
                        principalTable: "product_retail_prices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_product_order",
                        column: x => x.productid,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    retail_price_id = table.Column<int>(type: "integer", nullable: true),
                    retail_size_ml = table.Column<int>(type: "integer", nullable: true),
                    product_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    quantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    unit_price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    discount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("sale_items_pkey", x => x.id);
                    table.CheckConstraint("ck_sale_items_amounts_nonnegative", "unit_price >= 0 AND discount >= 0 AND total >= 0");
                    table.CheckConstraint("CK_SaleItem_Quantity_Positive", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_sale_items_product",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_items_retail_price",
                        column: x => x.retail_price_id,
                        principalTable: "product_retail_prices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_sale_items_sale",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_capability_event_receipts_site_revision",
                table: "capability_event_receipts",
                columns: new[] { "siteid", "revision" });

            migrationBuilder.CreateIndex(
                name: "IX_cartitems_retail_price_id",
                table: "cartitems",
                column: "retail_price_id");

            migrationBuilder.CreateIndex(
                name: "ux_carts_userid",
                table: "carts",
                column: "userid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_orderdetails_orderid",
                table: "orderdetails",
                column: "orderid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_orderitems_retail_price_id",
                table: "orderitems",
                column: "retail_price_id");

            migrationBuilder.CreateIndex(
                name: "ix_orders_cancelledat",
                table: "orders",
                column: "cancelledat");

            migrationBuilder.CreateIndex(
                name: "ix_orders_orderdate",
                table: "orders",
                column: "orderdate",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_orders_status_orderdate",
                table: "orders",
                columns: new[] { "status", "orderdate" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_orders_userid",
                table: "orders",
                column: "userid");

            migrationBuilder.CreateIndex(
                name: "ix_paymentmethods_storesettingsid",
                table: "paymentmethods",
                column: "storesettingsid");

            migrationBuilder.CreateIndex(
                name: "ix_product_retail_prices_active_size",
                table: "product_retail_prices",
                column: "size_ml",
                filter: "is_active AND size_ml > 0 AND price > 0");

            migrationBuilder.CreateIndex(
                name: "ux_product_retail_prices_product_size",
                table: "product_retail_prices",
                columns: new[] { "product_id", "size_ml" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_products_brand_trgm",
                table: "products",
                column: "brand")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_products_categoryid_createdat",
                table: "products",
                columns: new[] { "categoryid", "createdat" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_products_createdat",
                table: "products",
                column: "createdat",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_products_description_trgm",
                table: "products",
                column: "description")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_products_name_trgm",
                table: "products",
                column: "name")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_products_total_sold",
                table: "products",
                column: "total_sold");

            migrationBuilder.CreateIndex(
                name: "ix_sale_items_product_id",
                table: "sale_items",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_items_retail_price_id",
                table: "sale_items",
                column: "retail_price_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_items_sale_id",
                table: "sale_items",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_payments_payment_method_id",
                table: "sale_payments",
                column: "payment_method_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_payments_sale_id",
                table: "sale_payments",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_invoice_number",
                table: "sales",
                column: "invoice_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sales_sales_day_status",
                table: "sales",
                columns: new[] { "sales_day_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_sales_days_created_by_open",
                table: "sales_days",
                columns: new[] { "created_by", "status" },
                unique: true,
                filter: "status = 'Open'");

            migrationBuilder.CreateIndex(
                name: "IX_securitylogs_userid",
                table: "securitylogs",
                column: "userid");

            migrationBuilder.CreateIndex(
                name: "ix_site_state_event_receipts_site_revision",
                table: "site_state_event_receipts",
                columns: new[] { "siteid", "revision" });

            migrationBuilder.CreateIndex(
                name: "ux_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_users_phone",
                table: "users",
                column: "phone",
                unique: true);

            migrationBuilder.Sql(
                """
                ALTER SEQUENCE public.cartitems_id_seq RENAME TO cartitems_id_identity_seq;
                ALTER SEQUENCE public.carts_id_seq RENAME TO carts_id_identity_seq;
                ALTER SEQUENCE public.categories_id_seq RENAME TO categories_id_identity_seq;
                ALTER SEQUENCE public.orderitems_id_seq RENAME TO orderitems_id_identity_seq;
                ALTER SEQUENCE public.orders_id_seq RENAME TO orders_id_identity_seq;
                ALTER SEQUENCE public.products_id_seq RENAME TO products_id_identity_seq;

                CREATE SEQUENCE public.cartitems_id_seq AS integer START WITH 1 INCREMENT BY 1 NO MINVALUE NO MAXVALUE CACHE 1 NO CYCLE;
                CREATE SEQUENCE public.carts_id_seq AS integer START WITH 1 INCREMENT BY 1 NO MINVALUE NO MAXVALUE CACHE 1 NO CYCLE;
                CREATE SEQUENCE public.categories_id_seq AS integer START WITH 1 INCREMENT BY 1 NO MINVALUE NO MAXVALUE CACHE 1 NO CYCLE;
                CREATE SEQUENCE public.orderitems_id_seq AS integer START WITH 1 INCREMENT BY 1 NO MINVALUE NO MAXVALUE CACHE 1 NO CYCLE;
                CREATE SEQUENCE public.orders_id_seq AS integer START WITH 1 INCREMENT BY 1 NO MINVALUE NO MAXVALUE CACHE 1 NO CYCLE;
                CREATE SEQUENCE public.products_id_seq AS integer START WITH 1 INCREMENT BY 1 NO MINVALUE NO MAXVALUE CACHE 1 NO CYCLE;

                ALTER TABLE public.carts ALTER COLUMN createdat SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
                ALTER TABLE public.orders ALTER COLUMN "TimeState" SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
                ALTER TABLE public.products ALTER COLUMN createdat SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
                ALTER TABLE public.sale_payments ALTER COLUMN created_at SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
                ALTER TABLE public.sales ALTER COLUMN created_at SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
                ALTER TABLE public.sales_days ALTER COLUMN created_at SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
                ALTER TABLE public.visits ALTER COLUMN visitdate SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');

                ALTER TABLE public."UserSite"
                    ALTER COLUMN "UserID" SET DEFAULT 0,
                    ADD COLUMN "SearchName" text NULL;

                ALTER TABLE public.orders
                    ADD COLUMN currency_code character varying(3) DEFAULT 'YER'::character varying NOT NULL,
                    ADD COLUMN discount_total numeric(10,2) DEFAULT 0.0 NOT NULL,
                    ADD COLUMN promotion_snapshot_json jsonb NULL,
                    ADD COLUMN spend_amount_discount numeric(10,2) DEFAULT 0.0 NOT NULL;

                ALTER TABLE public.orderitems
                    ADD COLUMN applied_promotion_id integer NULL,
                    ADD COLUMN applied_promotion_title character varying(255) NULL,
                    ADD COLUMN applied_promotions_json jsonb NULL,
                    ADD COLUMN discount_amount numeric(10,2) DEFAULT 0.0 NOT NULL,
                    ADD COLUMN final_unit_price numeric(10,2) DEFAULT 0.0 NOT NULL,
                    ADD COLUMN free_quantity integer DEFAULT 0 NOT NULL,
                    ADD COLUMN original_unit_price numeric(10,2) DEFAULT 0.0 NOT NULL;

                ALTER TABLE public.sales
                    ADD COLUMN currency_code character varying(3) DEFAULT 'YER'::character varying NOT NULL,
                    ADD COLUMN manual_discount_total numeric(18,2) DEFAULT 0.0 NOT NULL,
                    ADD COLUMN promotion_discount_total numeric(18,2) DEFAULT 0.0 NOT NULL,
                    ADD COLUMN promotion_snapshot_json jsonb NULL;

                ALTER TABLE public.sale_items
                    ADD COLUMN applied_promotion_id integer NULL,
                    ADD COLUMN applied_promotion_title character varying(255) NULL,
                    ADD COLUMN final_unit_price numeric(18,2) DEFAULT 0.0 NOT NULL,
                    ADD COLUMN manual_discount_amount numeric(18,2) DEFAULT 0.0 NOT NULL,
                    ADD COLUMN original_unit_price numeric(18,2) DEFAULT 0.0 NOT NULL,
                    ADD COLUMN promotion_discount_amount numeric(18,2) DEFAULT 0.0 NOT NULL;

                ALTER TABLE public.storesettings
                    ADD COLUMN brandsmarquee text DEFAULT ''::text NULL,
                    ADD COLUMN currency_code character varying(3) DEFAULT 'YER'::character varying NOT NULL;

                CREATE TABLE public.catalog_outbox_events (
                    id bigint GENERATED BY DEFAULT AS IDENTITY
                        (SEQUENCE NAME public.catalog_outbox_events_id_seq START WITH 1 INCREMENT BY 1 NO MINVALUE NO MAXVALUE CACHE 1),
                    entity_type character varying(50) NOT NULL,
                    entity_id integer NOT NULL,
                    operation_type character varying(20) NOT NULL,
                    payload text NULL,
                    created_at timestamp without time zone NOT NULL,
                    processed_at timestamp without time zone NULL,
                    attempt_count integer DEFAULT 0 NOT NULL,
                    last_attempt_at timestamp without time zone NULL,
                    next_attempt_at timestamp without time zone NULL,
                    error_message text NULL,
                    status character varying(20) DEFAULT 'Pending'::character varying NOT NULL,
                    CONSTRAINT catalog_outbox_events_pkey PRIMARY KEY (id)
                );

                CREATE INDEX ix_catalog_outbox_events_entity
                    ON public.catalog_outbox_events USING btree (entity_type, entity_id);
                CREATE INDEX ix_catalog_outbox_events_status_next_attempt_at
                    ON public.catalog_outbox_events USING btree (status, next_attempt_at);

                CREATE TABLE public.promotions (
                    id integer GENERATED BY DEFAULT AS IDENTITY
                        (SEQUENCE NAME public.promotions_id_seq START WITH 1 INCREMENT BY 1 NO MINVALUE NO MAXVALUE CACHE 1),
                    title character varying(255) NOT NULL,
                    description text NULL,
                    promotion_type character varying(50) NOT NULL,
                    discount_value numeric(12,2) NOT NULL,
                    spend_discount_type integer NOT NULL,
                    minimum_amount numeric(12,2) NULL,
                    buy_quantity integer NULL,
                    free_quantity integer NULL,
                    offer_price numeric(12,2) NULL,
                    start_date timestamp with time zone NOT NULL,
                    end_date timestamp with time zone NOT NULL,
                    is_active boolean DEFAULT true NOT NULL,
                    priority integer DEFAULT 10 NOT NULL,
                    can_be_combined boolean DEFAULT false NOT NULL,
                    banner_image character varying(1000) NULL,
                    created_at timestamp with time zone NOT NULL,
                    updated_at timestamp with time zone NULL,
                    target_type character varying(50) DEFAULT 'All'::character varying NOT NULL,
                    CONSTRAINT promotions_pkey PRIMARY KEY (id)
                );

                CREATE INDEX idx_promotions_active_dates
                    ON public.promotions USING btree (is_active, start_date, end_date);
                CREATE INDEX idx_promotions_priority
                    ON public.promotions USING btree (priority, created_at);

                CREATE TABLE public.promotion_products (
                    promotion_id integer NOT NULL,
                    product_id integer NOT NULL,
                    created_at timestamp with time zone NOT NULL,
                    CONSTRAINT pk_promotion_products PRIMARY KEY (promotion_id, product_id),
                    CONSTRAINT fk_promotion_products_promotions
                        FOREIGN KEY (promotion_id) REFERENCES public.promotions (id) ON DELETE CASCADE,
                    CONSTRAINT fk_promotion_products_products
                        FOREIGN KEY (product_id) REFERENCES public.products (id) ON DELETE CASCADE
                );

                CREATE INDEX idx_promotion_products_product
                    ON public.promotion_products USING btree (product_id);

                CREATE TABLE public.promotion_categories (
                    promotion_id integer NOT NULL,
                    category_id integer NOT NULL,
                    created_at timestamp with time zone NOT NULL,
                    CONSTRAINT pk_promotion_categories PRIMARY KEY (promotion_id, category_id),
                    CONSTRAINT fk_promotion_categories_promotions
                        FOREIGN KEY (promotion_id) REFERENCES public.promotions (id) ON DELETE CASCADE,
                    CONSTRAINT fk_promotion_categories_categories
                        FOREIGN KEY (category_id) REFERENCES public.categories (id) ON DELETE CASCADE
                );

                CREATE INDEX idx_promotion_categories_category
                    ON public.promotion_categories USING btree (category_id);

                CREATE UNIQUE INDEX ux_cartitems_cart_product_retail
                    ON public.cartitems USING btree (cartid, productid, COALESCE(retail_price_id, 0));

                CREATE INDEX ix_sales_completed_effective_date
                    ON public.sales USING btree (status, COALESCE(completed_at, created_at));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TABLE IF EXISTS public.promotion_categories;
                DROP TABLE IF EXISTS public.promotion_products;
                DROP TABLE IF EXISTS public.promotions;
                DROP TABLE IF EXISTS public.catalog_outbox_events;

                DROP INDEX IF EXISTS public.ux_cartitems_cart_product_retail;
                DROP INDEX IF EXISTS public.ix_sales_completed_effective_date;

                DROP SEQUENCE IF EXISTS public.cartitems_id_seq;
                DROP SEQUENCE IF EXISTS public.carts_id_seq;
                DROP SEQUENCE IF EXISTS public.categories_id_seq;
                DROP SEQUENCE IF EXISTS public.orderitems_id_seq;
                DROP SEQUENCE IF EXISTS public.orders_id_seq;
                DROP SEQUENCE IF EXISTS public.products_id_seq;
                """);

            migrationBuilder.DropTable(
                name: "capability_event_receipts");

            migrationBuilder.DropTable(
                name: "capability_sync_checkpoints");

            migrationBuilder.DropTable(
                name: "cartitems");

            migrationBuilder.DropTable(
                name: "DataProtectionKeys");

            migrationBuilder.DropTable(
                name: "deliveryorders");

            migrationBuilder.DropTable(
                name: "local_capability_snapshots");

            migrationBuilder.DropTable(
                name: "local_site_state_snapshots");

            migrationBuilder.DropTable(
                name: "orderdetails");

            migrationBuilder.DropTable(
                name: "orderitems");

            migrationBuilder.DropTable(
                name: "sale_items");

            migrationBuilder.DropTable(
                name: "sale_payments");

            migrationBuilder.DropTable(
                name: "securitylogs");

            migrationBuilder.DropTable(
                name: "site_state_event_receipts");

            migrationBuilder.DropTable(
                name: "site_state_sync_checkpoints");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "visits");

            migrationBuilder.DropTable(
                name: "carts");

            migrationBuilder.DropTable(
                name: "orders");

            migrationBuilder.DropTable(
                name: "product_retail_prices");

            migrationBuilder.DropTable(
                name: "paymentmethods");

            migrationBuilder.DropTable(
                name: "sales");

            migrationBuilder.DropTable(
                name: "UserSite");

            migrationBuilder.DropTable(
                name: "products");

            migrationBuilder.DropTable(
                name: "storesettings");

            migrationBuilder.DropTable(
                name: "sales_days");

            migrationBuilder.DropTable(
                name: "categories");

            migrationBuilder.Sql("DROP EXTENSION IF EXISTS pg_trgm;");
        }
    }
}
