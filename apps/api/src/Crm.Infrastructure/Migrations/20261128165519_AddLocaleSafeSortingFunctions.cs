using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crm.Infrastructure.Migrations;

/// <inheritdoc />
public partial class AddLocaleSafeSortingFunctions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            CREATE OR REPLACE FUNCTION crm_try_numeric(val text)
            RETURNS numeric
            LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE AS $$
                WITH trimmed AS (
                    SELECT btrim(val, E' \t\r\n\f\v' || chr(160) || chr(8239)) AS t
                )
                SELECT CASE
                    WHEN pg_input_is_valid(t, 'numeric')
                     AND NOT regexp_like(t, '^(NaN|[-+]?Infinity|[-+]?inf)$', 'i')
                    THEN t::numeric
                    WHEN regexp_like(t, '^[+-]?[0-9]{1,3}([ ' || chr(160) || chr(8239) || '][0-9]{3})+([.,][0-9]+)?$')
                     AND pg_input_is_valid(replace(regexp_replace(t, '[ ' || chr(160) || chr(8239) || ']', '', 'g'), ',', '.'), 'numeric')
                    THEN replace(regexp_replace(t, '[ ' || chr(160) || chr(8239) || ']', '', 'g'), ',', '.')::numeric
                    WHEN regexp_like(t, '^[+-]?[0-9]+,[0-9]+$')
                     AND NOT regexp_like(t, '^[+-]?[1-9][0-9]{0,2},[0-9]{3}$')
                     AND pg_input_is_valid(replace(t, ',', '.'), 'numeric')
                    THEN replace(t, ',', '.')::numeric
                    ELSE NULL
                END
                FROM trimmed;
            $$;

            CREATE OR REPLACE FUNCTION crm_try_date(val text)
            RETURNS date
            LANGUAGE sql STABLE STRICT PARALLEL SAFE AS $$
                WITH trimmed AS (
                    SELECT btrim(val, E' \t\r\n\f\v' || chr(160) || chr(8239)) AS t
                )
                SELECT CASE
                    WHEN regexp_like(t, '^[0-9]{4}-[0-9]{2}-[0-9]{2}$')
                     AND pg_input_is_valid(t, 'date')
                    THEN t::date
                    WHEN regexp_like(t, '^[0-9]{2}\.[0-9]{2}\.[0-9]{4}$')
                     AND pg_input_is_valid(substring(t from 7 for 4) || '-' || substring(t from 4 for 2) || '-' || substring(t from 1 for 2), 'date')
                    THEN (substring(t from 7 for 4) || '-' || substring(t from 4 for 2) || '-' || substring(t from 1 for 2))::date
                    WHEN regexp_like(t, '^[0-9]{4}-[0-9]{2}-[0-9]{2}')
                     AND pg_input_is_valid(t, 'timestamp with time zone')
                    THEN (timezone('UTC', t::timestamp with time zone))::date
                    ELSE NULL
                END
                FROM trimmed;
            $$;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            CREATE OR REPLACE FUNCTION crm_try_numeric(val text)
            RETURNS numeric
            LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE AS $$
                SELECT CASE
                    WHEN pg_input_is_valid(val, 'numeric')
                     AND NOT regexp_like(val, '^\s*(NaN|[-+]?Infinity|[-+]?inf)\s*$', 'i')
                    THEN val::numeric
                    ELSE NULL
                END;
            $$;

            CREATE OR REPLACE FUNCTION crm_try_date(val text)
            RETURNS date
            LANGUAGE sql STABLE STRICT PARALLEL SAFE AS $$
                SELECT CASE
                    WHEN pg_input_is_valid(val, 'timestamp with time zone')
                     AND NOT regexp_like(val, '^\s*[-+]?Infinity\s*$', 'i')
                    THEN (timezone('UTC', val::timestamp with time zone))::date
                    ELSE NULL
                END;
            $$;
            """);
    }
}
