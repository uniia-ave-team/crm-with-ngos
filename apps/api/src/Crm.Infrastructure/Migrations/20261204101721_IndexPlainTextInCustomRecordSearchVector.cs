using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace Crm.Infrastructure.Migrations;

/// <inheritdoc />
public partial class IndexPlainTextInCustomRecordSearchVector : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // The search vector indexed the stored values with their formatting markup, so a word formatted in part
        // (<b>Ос</b>тап) was indexed as two words. It now indexes the plain text of every string value.
        // The function has an SQL-standard body (RETURN): its reference to crm_plain_text is bound when the function
        // is created, so pg_restore, which loads rows with an empty search_path, can still compute the column.
        migrationBuilder.Sql(
            """
            CREATE OR REPLACE FUNCTION crm_plain_text_values(doc jsonb)
            RETURNS jsonb
            LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE
            RETURN CASE
                WHEN jsonb_typeof(doc) <> 'object' OR (strpos(doc::text, '<') = 0 AND strpos(doc::text, '&') = 0) THEN doc
                ELSE (
                    SELECT COALESCE(
                        jsonb_object_agg(
                            e.key,
                            CASE WHEN jsonb_typeof(e.value) = 'string' THEN to_jsonb(crm_plain_text(e.value #>> '{}')) ELSE e.value END),
                        '{}'::jsonb)
                    FROM jsonb_each(doc) AS e)
            END;
            """);

        migrationBuilder.DropIndex(
            name: "IX_CustomRecord_SearchVector",
            table: "CustomRecord");

        migrationBuilder.AlterColumn<NpgsqlTsVector>(
            name: "SearchVector",
            table: "CustomRecord",
            type: "tsvector",
            nullable: true,
            computedColumnSql: "jsonb_to_tsvector('simple', crm_plain_text_values(\"Data\"), '[\"string\"]')",
            stored: true,
            oldClrType: typeof(NpgsqlTsVector),
            oldType: "tsvector",
            oldNullable: true,
            oldComputedColumnSql: "jsonb_to_tsvector('simple', \"Data\", '[\"string\"]')",
            oldStored: true);

        migrationBuilder.CreateIndex(
            name: "IX_CustomRecord_SearchVector",
            table: "CustomRecord",
            column: "SearchVector")
            .Annotation("Npgsql:IndexMethod", "gin");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_CustomRecord_SearchVector",
            table: "CustomRecord");

        migrationBuilder.AlterColumn<NpgsqlTsVector>(
            name: "SearchVector",
            table: "CustomRecord",
            type: "tsvector",
            nullable: true,
            computedColumnSql: "jsonb_to_tsvector('simple', \"Data\", '[\"string\"]')",
            stored: true,
            oldClrType: typeof(NpgsqlTsVector),
            oldType: "tsvector",
            oldNullable: true,
            oldComputedColumnSql: "jsonb_to_tsvector('simple', crm_plain_text_values(\"Data\"), '[\"string\"]')",
            oldStored: true);

        migrationBuilder.CreateIndex(
            name: "IX_CustomRecord_SearchVector",
            table: "CustomRecord",
            column: "SearchVector")
            .Annotation("Npgsql:IndexMethod", "gin");

        migrationBuilder.Sql("DROP FUNCTION IF EXISTS crm_plain_text_values(jsonb);");
    }
}
