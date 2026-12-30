using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Zapateria.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class RevisionesInventario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "revisiones_inventario",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    automatica = table.Column<bool>(type: "boolean", nullable: false),
                    tallas_revisadas = table.Column<int>(type: "integer", nullable: false),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_revisiones_inventario", x => x.id);
                    table.CheckConstraint("ck_revisiones_inventario_quien", "automatica = (creado_por IS NULL)");
                    table.CheckConstraint("ck_revisiones_inventario_tallas_revisadas", "tallas_revisadas >= 0");
                });

            migrationBuilder.CreateTable(
                name: "diferencias_inventario",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    revision_inventario_id = table.Column<long>(type: "bigint", nullable: false),
                    producto_variante_id = table.Column<long>(type: "bigint", nullable: false),
                    existencia = table.Column<int>(type: "integer", nullable: false),
                    suma_movimientos = table.Column<int>(type: "integer", nullable: false),
                    ultima_existencia_despues = table.Column<int>(type: "integer", nullable: true),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_diferencias_inventario", x => x.id);
                    table.ForeignKey(
                        name: "fk_diferencias_inventario_producto_variantes_producto_variante",
                        column: x => x.producto_variante_id,
                        principalTable: "producto_variantes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_diferencias_inventario_revisiones_inventario_revision_inven",
                        column: x => x.revision_inventario_id,
                        principalTable: "revisiones_inventario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_diferencias_inventario_producto_variante_id",
                table: "diferencias_inventario",
                column: "producto_variante_id");

            migrationBuilder.CreateIndex(
                name: "ix_diferencias_inventario_revision_inventario_id_producto_vari",
                table: "diferencias_inventario",
                columns: new[] { "revision_inventario_id", "producto_variante_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "diferencias_inventario");

            migrationBuilder.DropTable(
                name: "revisiones_inventario");
        }
    }
}
