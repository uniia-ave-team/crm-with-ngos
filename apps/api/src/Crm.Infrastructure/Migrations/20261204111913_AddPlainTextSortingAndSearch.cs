using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace Crm.Infrastructure.Migrations;

/// <inheritdoc />
public partial class AddPlainTextSortingAndSearch : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // A cell value is stored with its formatting: inline tags (b, i, u, s), <br> line breaks, and the cell
        // background as a wrapping <div style="background-color: #rrggbb"> (formerly a leading <!--bg:#rrggbb-->).
        // crm_plain_text returns the text a person sees, so records sort by it and not by the markup:
        // line breaks and block boundaries become newlines (trimmed at both ends), every other tag is removed,
        // and HTML entities are decoded.
        //
        // crm_plain_text_values applies it to every string value of a record for the search vector, which indexed
        // the stored markup and so split a word formatted in part (<b>Ос</b>тап) into two words.
        // It has an SQL-standard body (RETURN): its reference to crm_plain_text is bound when the function
        // is created, so pg_restore, which loads rows with an empty search_path, can still compute the column.
        migrationBuilder.Sql(
            """
            CREATE OR REPLACE FUNCTION crm_plain_text(val text)
            RETURNS text
            LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE AS $$
                SELECT CASE
                    WHEN strpos(val, '<') = 0 AND strpos(val, '&') = 0 THEN val
                    ELSE replace(replace(replace(replace(replace(replace(
                        btrim(
                            regexp_replace(
                                regexp_replace(val, '<br\s*/?>|</?(div|p|li)(\s[^>]*)?>', E'\n', 'gi'),
                                '<(/?[a-z]|!--)[^>]*>', '', 'gi'),
                            E'\n'),
                        '&nbsp;', chr(160)), '&lt;', '<'), '&gt;', '>'), '&quot;', '"'), '&#39;', ''''), '&amp;', '&')
                END;
            $$;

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

        migrationBuilder.Sql(
            """
            DROP FUNCTION IF EXISTS crm_plain_text_values(jsonb);
            DROP FUNCTION IF EXISTS crm_plain_text(text);
            """);
    }
}
