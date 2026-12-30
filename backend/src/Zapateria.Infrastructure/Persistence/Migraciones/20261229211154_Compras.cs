using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Zapateria.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class Compras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "compras_numero");

            migrationBuilder.AddColumn<long>(
                name: "compra_id",
                table: "movimientos_inventario",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "compras",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    numero = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "nextval('compras_numero')"),
                    proveedor_id = table.Column<long>(type: "bigint", nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    numero_documento = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    estado = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    confirmada_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    anulada_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_compras", x => x.id);
                    table.CheckConstraint("ck_compras_anulada_en", "estado <> 'anulada' OR anulada_en IS NOT NULL");
                    table.CheckConstraint("ck_compras_confirmada_en", "estado <> 'confirmada' OR confirmada_en IS NOT NULL");
                    table.CheckConstraint("ck_compras_estado", "estado IN ('borrador', 'confirmada', 'anulada')");
                    table.CheckConstraint("ck_compras_total", "total >= 0");
                    table.ForeignKey(
                        name: "fk_compras_proveedores_proveedor_id",
                        column: x => x.proveedor_id,
                        principalTable: "proveedores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compra_detalles",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    compra_id = table.Column<long>(type: "bigint", nullable: false),
                    producto_variante_id = table.Column<long>(type: "bigint", nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false),
                    costo_unitario = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_compra_detalles", x => x.id);
                    table.CheckConstraint("ck_compra_detalles_cantidad", "cantidad BETWEEN 1 AND 9999");
                    table.CheckConstraint("ck_compra_detalles_costo_unitario", "costo_unitario > 0");
                    table.CheckConstraint("ck_compra_detalles_subtotal", "subtotal = cantidad * costo_unitario");
                    table.ForeignKey(
                        name: "fk_compra_detalles_compras_compra_id",
                        column: x => x.compra_id,
                        principalTable: "compras",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_compra_detalles_producto_variantes_producto_variante_id",
                        column: x => x.producto_variante_id,
                        principalTable: "producto_variantes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_movimientos_inventario_compra_id",
                table: "movimientos_inventario",
                column: "compra_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_movimientos_inventario_compra_id",
                table: "movimientos_inventario",
                sql: "tipo NOT IN ('compra', 'anulacion') OR compra_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_compra_detalles_compra_id_producto_variante_id",
                table: "compra_detalles",
                columns: new[] { "compra_id", "producto_variante_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_compra_detalles_producto_variante_id",
                table: "compra_detalles",
                column: "producto_variante_id");

            migrationBuilder.CreateIndex(
                name: "ix_compras_fecha",
                table: "compras",
                column: "fecha");

            migrationBuilder.CreateIndex(
                name: "ix_compras_numero",
                table: "compras",
                column: "numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_compras_proveedor_id",
                table: "compras",
                column: "proveedor_id");

            migrationBuilder.AddForeignKey(
                name: "fk_movimientos_inventario_compras_compra_id",
                table: "movimientos_inventario",
                column: "compra_id",
                principalTable: "compras",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_movimientos_inventario_compras_compra_id",
                table: "movimientos_inventario");

            migrationBuilder.DropTable(
                name: "compra_detalles");

            migrationBuilder.DropTable(
                name: "compras");

            migrationBuilder.DropIndex(
                name: "ix_movimientos_inventario_compra_id",
                table: "movimientos_inventario");

            migrationBuilder.DropCheckConstraint(
                name: "ck_movimientos_inventario_compra_id",
                table: "movimientos_inventario");

            migrationBuilder.DropColumn(
                name: "compra_id",
                table: "movimientos_inventario");

            migrationBuilder.DropSequence(
                name: "compras_numero");
        }
    }
}
