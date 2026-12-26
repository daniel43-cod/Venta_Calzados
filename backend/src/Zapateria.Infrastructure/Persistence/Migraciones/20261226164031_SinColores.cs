using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Zapateria.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class SinColores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_producto_imagenes_colores_color_id",
                table: "producto_imagenes");

            migrationBuilder.DropForeignKey(
                name: "fk_producto_variantes_colores_color_id",
                table: "producto_variantes");

            migrationBuilder.DropTable(
                name: "colores");

            migrationBuilder.DropIndex(
                name: "ix_producto_variantes_color_id",
                table: "producto_variantes");

            migrationBuilder.DropIndex(
                name: "ix_producto_variantes_producto_id_color_id_talla_id",
                table: "producto_variantes");

            migrationBuilder.DropIndex(
                name: "ix_producto_imagenes_color_id",
                table: "producto_imagenes");

            migrationBuilder.DropColumn(
                name: "color_id",
                table: "producto_variantes");

            migrationBuilder.DropColumn(
                name: "color_id",
                table: "producto_imagenes");

            migrationBuilder.CreateIndex(
                name: "ix_producto_variantes_producto_id_talla_id",
                table: "producto_variantes",
                columns: new[] { "producto_id", "talla_id" },
                unique: true);
        }

        /// <summary>
        /// Solo revierte con el catálogo sin variantes: los colores borrados no se pueden recuperar
        /// y color_id volvería con 0, que no apunta a ningún color.
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_producto_variantes_producto_id_talla_id",
                table: "producto_variantes");

            migrationBuilder.AddColumn<long>(
                name: "color_id",
                table: "producto_variantes",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "color_id",
                table: "producto_imagenes",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "colores",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    abreviatura = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    hex = table.Column<string>(type: "character(7)", fixedLength: true, maxLength: 7, nullable: true),
                    nombre = table.Column<string>(type: "citext", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_colores", x => x.id);
                    table.CheckConstraint("ck_colores_abreviatura", "abreviatura ~ '^[A-Z0-9]{2,4}$'");
                    table.CheckConstraint("ck_colores_hex", "hex IS NULL OR hex ~ '^#[0-9A-F]{6}$'");
                    table.CheckConstraint("ck_colores_nombre_largo", "char_length(nombre) <= 40");
                    table.CheckConstraint("ck_colores_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
                });

            migrationBuilder.CreateIndex(
                name: "ix_producto_variantes_color_id",
                table: "producto_variantes",
                column: "color_id");

            migrationBuilder.CreateIndex(
                name: "ix_producto_variantes_producto_id_color_id_talla_id",
                table: "producto_variantes",
                columns: new[] { "producto_id", "color_id", "talla_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_producto_imagenes_color_id",
                table: "producto_imagenes",
                column: "color_id");

            migrationBuilder.CreateIndex(
                name: "ix_colores_abreviatura",
                table: "colores",
                column: "abreviatura",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_colores_nombre",
                table: "colores",
                column: "nombre",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_producto_imagenes_colores_color_id",
                table: "producto_imagenes",
                column: "color_id",
                principalTable: "colores",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_producto_variantes_colores_color_id",
                table: "producto_variantes",
                column: "color_id",
                principalTable: "colores",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
