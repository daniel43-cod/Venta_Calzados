using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Zapateria.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class BusquedaNombreProductos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_productos_nombre_trgm",
                table: "productos");

            // Índice de expresión (EF no lo modela): sirve a lower(nombre) LIKE '%texto%', la búsqueda sin
            // distinguir mayúsculas que genera la lista de productos.
            migrationBuilder.Sql("CREATE INDEX ix_productos_nombre_trgm ON productos USING gin (lower(nombre) gin_trgm_ops);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX ix_productos_nombre_trgm;");

            migrationBuilder.CreateIndex(
                name: "ix_productos_nombre_trgm",
                table: "productos",
                column: "nombre")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });
        }
    }
}
