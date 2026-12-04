using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Migrations;

/// <inheritdoc />
public partial class AddPlainTextSortingFunction : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // A cell value is stored with its formatting: inline tags (b, i, u, s), <br> line breaks, and the cell
        // background as a wrapping <div style="background-color: #rrggbb"> (formerly a leading <!--bg:#rrggbb-->).
        // The function returns the text a person sees, so records sort by it and not by the markup.
        migrationBuilder.Sql(
            """
            CREATE OR REPLACE FUNCTION crm_plain_text(val text)
            RETURNS text
            LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE AS $$
                SELECT CASE
                    WHEN strpos(val, '<') = 0 AND strpos(val, '&') = 0 THEN val
                    ELSE replace(replace(replace(replace(replace(replace(
                        regexp_replace(
                            regexp_replace(val, '<br\s*/?>', E'\n', 'gi'),
                            '<(/?[a-z]|!--)[^>]*>', '', 'gi'),
                        '&nbsp;', chr(160)), '&lt;', '<'), '&gt;', '>'), '&quot;', '"'), '&#39;', ''''), '&amp;', '&')
                END;
            $$;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP FUNCTION IF EXISTS crm_plain_text(text);");
    }
}
