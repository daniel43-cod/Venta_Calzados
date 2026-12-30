using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Zapateria.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class CodigoBarrasPorProducto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_producto_variantes_codigo_barras",
                table: "producto_variantes");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            // Las tallas de un mismo producto pueden compartir el código de barras de su caja; dos productos, nunca.
            // Un índice único no lo puede expresar: lo hace una restricción de exclusión (su índice GiST también sirve al escanear).
            migrationBuilder.Sql(
                """
                ALTER TABLE producto_variantes
                    ADD CONSTRAINT ex_producto_variantes_codigo_barras
                    EXCLUDE USING gist (codigo_barras WITH =, producto_id WITH <>)
                    WHERE (codigo_barras IS NOT NULL);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Si ya hay tallas que comparten código, volver al índice único falla: hay que separarlos primero.
            migrationBuilder.Sql("ALTER TABLE producto_variantes DROP CONSTRAINT ex_producto_variantes_codigo_barras;");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gist", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateIndex(
                name: "ix_producto_variantes_codigo_barras",
                table: "producto_variantes",
                column: "codigo_barras",
                unique: true);
        }
    }
}
