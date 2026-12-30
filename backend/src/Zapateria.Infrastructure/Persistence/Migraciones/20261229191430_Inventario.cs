using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Zapateria.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class Inventario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "existencias",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    producto_variante_id = table.Column<long>(type: "bigint", nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false),
                    costo_promedio = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_existencias", x => x.id);
                    table.CheckConstraint("ck_existencias_cantidad", "cantidad >= 0");
                    table.CheckConstraint("ck_existencias_costo_promedio", "costo_promedio >= 0");
                    table.ForeignKey(
                        name: "fk_existencias_producto_variantes_producto_variante_id",
                        column: x => x.producto_variante_id,
                        principalTable: "producto_variantes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "movimientos_inventario",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    producto_variante_id = table.Column<long>(type: "bigint", nullable: false),
                    tipo = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false),
                    costo_unitario = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    existencia_despues = table.Column<int>(type: "integer", nullable: false),
                    motivo = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: false),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_movimientos_inventario", x => x.id);
                    table.CheckConstraint("ck_movimientos_inventario_cantidad", "cantidad <> 0");
                    table.CheckConstraint("ck_movimientos_inventario_compra_entra", "tipo <> 'compra' OR cantidad > 0");
                    table.CheckConstraint("ck_movimientos_inventario_costo_unitario", "costo_unitario >= 0");
                    table.CheckConstraint("ck_movimientos_inventario_existencia_despues", "existencia_despues >= 0");
                    table.CheckConstraint("ck_movimientos_inventario_tipo", "tipo IN ('compra', 'ajuste', 'anulacion')");
                    table.ForeignKey(
                        name: "fk_movimientos_inventario_producto_variantes_producto_variante",
                        column: x => x.producto_variante_id,
                        principalTable: "producto_variantes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_movimientos_inventario_usuarios_creado_por",
                        column: x => x.creado_por,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_existencias_producto_variante_id",
                table: "existencias",
                column: "producto_variante_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_movimientos_inventario_creado_por",
                table: "movimientos_inventario",
                column: "creado_por");

            migrationBuilder.CreateIndex(
                name: "ix_movimientos_inventario_producto_variante_id_creado_en",
                table: "movimientos_inventario",
                columns: new[] { "producto_variante_id", "creado_en" });

            // Las tallas que ya existen reciben su existencia en 0, como las nuevas, que la crean al nacer.
            migrationBuilder.Sql(
                """
                INSERT INTO existencias (producto_variante_id, cantidad, costo_promedio, creado_en)
                SELECT id, 0, 0, now() FROM producto_variantes;
                """);

            // El historial no se edita, no se borra ni se vacía, ni siquiera con SQL directo: se corrige con otro movimiento.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION impedir_cambios_movimientos_inventario() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'El historial de inventario no se edita ni se borra; registra un movimiento nuevo.'
                        USING ERRCODE = 'restrict_violation';
                END;
                $$;

                CREATE TRIGGER tr_movimientos_inventario_inmutables
                    BEFORE UPDATE OR DELETE ON movimientos_inventario
                    FOR EACH ROW EXECUTE FUNCTION impedir_cambios_movimientos_inventario();

                CREATE TRIGGER tr_movimientos_inventario_sin_vaciar
                    BEFORE TRUNCATE ON movimientos_inventario
                    FOR EACH STATEMENT EXECUTE FUNCTION impedir_cambios_movimientos_inventario();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "existencias");

            migrationBuilder.DropTable(
                name: "movimientos_inventario");

            // Los triggers se van con la tabla; la función queda sola.
            migrationBuilder.Sql("DROP FUNCTION impedir_cambios_movimientos_inventario();");
        }
    }
}
