using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Zapateria.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class Catalogo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateSequence(
                name: "codigos_barras_internos",
                maxValue: 99999999999L);

            migrationBuilder.CreateTable(
                name: "categorias",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true),
                    nombre = table.Column<string>(type: "citext", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categorias", x => x.id);
                    table.CheckConstraint("ck_categorias_nombre_largo", "char_length(nombre) <= 60");
                    table.CheckConstraint("ck_categorias_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "colores",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre = table.Column<string>(type: "citext", nullable: false),
                    abreviatura = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    hex = table.Column<string>(type: "character(7)", fixedLength: true, maxLength: 7, nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_colores", x => x.id);
                    table.CheckConstraint("ck_colores_abreviatura", "abreviatura ~ '^[A-Z0-9]{2,4}$'");
                    table.CheckConstraint("ck_colores_hex", "hex IS NULL OR hex ~ '^#[0-9A-F]{6}$'");
                    table.CheckConstraint("ck_colores_nombre_largo", "char_length(nombre) <= 40");
                    table.CheckConstraint("ck_colores_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "marcas",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true),
                    nombre = table.Column<string>(type: "citext", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marcas", x => x.id);
                    table.CheckConstraint("ck_marcas_nombre_largo", "char_length(nombre) <= 60");
                    table.CheckConstraint("ck_marcas_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "tallas",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sistema = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    valor = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tallas", x => x.id);
                    table.CheckConstraint("ck_tallas_sistema", "sistema IN ('eu', 'us')");
                    table.CheckConstraint("ck_tallas_valor", "valor ~ '^[0-9A-Z.]{1,6}$'");
                });

            migrationBuilder.CreateTable(
                name: "productos",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    codigo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    marca_id = table.Column<long>(type: "bigint", nullable: false),
                    categoria_id = table.Column<long>(type: "bigint", nullable: false),
                    genero = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    precio_base = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    peso_lb = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    publicado = table.Column<bool>(type: "boolean", nullable: false),
                    publicado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_productos", x => x.id);
                    table.CheckConstraint("ck_productos_codigo", "codigo ~ '^[A-Z0-9]{2,10}$'");
                    table.CheckConstraint("ck_productos_genero", "genero IN ('hombre', 'mujer', 'unisex', 'nino', 'nina')");
                    table.CheckConstraint("ck_productos_nombre_no_vacio", "char_length(btrim(nombre)) > 0");
                    table.CheckConstraint("ck_productos_peso_lb", "peso_lb IS NULL OR peso_lb > 0");
                    table.CheckConstraint("ck_productos_precio_base", "precio_base > 0");
                    table.CheckConstraint("ck_productos_publicado_activo", "NOT publicado OR activo");
                    table.CheckConstraint("ck_productos_publicado_en", "publicado = (publicado_en IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_productos_categorias_categoria_id",
                        column: x => x.categoria_id,
                        principalTable: "categorias",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_productos_marcas_marca_id",
                        column: x => x.marca_id,
                        principalTable: "marcas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "producto_imagenes",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    producto_id = table.Column<long>(type: "bigint", nullable: false),
                    color_id = table.Column<long>(type: "bigint", nullable: true),
                    clave = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    es_principal = table.Column<bool>(type: "boolean", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_producto_imagenes", x => x.id);
                    table.CheckConstraint("ck_producto_imagenes_clave_no_vacia", "char_length(btrim(clave)) > 0");
                    table.CheckConstraint("ck_producto_imagenes_orden", "orden > 0");
                    table.CheckConstraint("ck_producto_imagenes_principal_activa", "NOT es_principal OR activo");
                    table.ForeignKey(
                        name: "fk_producto_imagenes_colores_color_id",
                        column: x => x.color_id,
                        principalTable: "colores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_producto_imagenes_productos_producto_id",
                        column: x => x.producto_id,
                        principalTable: "productos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "producto_variantes",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    producto_id = table.Column<long>(type: "bigint", nullable: false),
                    color_id = table.Column<long>(type: "bigint", nullable: false),
                    talla_id = table.Column<long>(type: "bigint", nullable: false),
                    sku = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    codigo_barras = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: true),
                    origen_codigo_barras = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                    precio = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    existencia_minima = table.Column<int>(type: "integer", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    alto_cm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    ancho_cm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    descripcion_medidas = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    largo_plantilla_cm = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actualizado_por = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_producto_variantes", x => x.id);
                    table.CheckConstraint("ck_producto_variantes_alto", "alto_cm IS NULL OR (alto_cm > 0 AND alto_cm <= 100)");
                    table.CheckConstraint("ck_producto_variantes_ancho", "ancho_cm IS NULL OR (ancho_cm > 0 AND ancho_cm <= 100)");
                    table.CheckConstraint("ck_producto_variantes_codigo_barras", "codigo_barras IS NULL OR codigo_barras ~ '^[0-9]{8,14}$'");
                    table.CheckConstraint("ck_producto_variantes_codigo_con_origen", "(codigo_barras IS NULL) = (origen_codigo_barras IS NULL)");
                    table.CheckConstraint("ck_producto_variantes_existencia_minima", "existencia_minima >= 0");
                    table.CheckConstraint("ck_producto_variantes_largo_plantilla", "largo_plantilla_cm IS NULL OR (largo_plantilla_cm > 0 AND largo_plantilla_cm <= 100)");
                    table.CheckConstraint("ck_producto_variantes_origen_codigo_barras", "origen_codigo_barras IS NULL OR origen_codigo_barras IN ('fabricante', 'manual', 'generado')");
                    table.CheckConstraint("ck_producto_variantes_precio", "precio > 0");
                    table.CheckConstraint("ck_producto_variantes_sku", "sku ~ '^[A-Z0-9.-]{1,30}$'");
                    table.ForeignKey(
                        name: "fk_producto_variantes_colores_color_id",
                        column: x => x.color_id,
                        principalTable: "colores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_producto_variantes_productos_producto_id",
                        column: x => x.producto_id,
                        principalTable: "productos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_producto_variantes_tallas_talla_id",
                        column: x => x.talla_id,
                        principalTable: "tallas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_categorias_nombre",
                table: "categorias",
                column: "nombre",
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "ix_marcas_nombre",
                table: "marcas",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_producto_imagenes_clave",
                table: "producto_imagenes",
                column: "clave",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_producto_imagenes_color_id",
                table: "producto_imagenes",
                column: "color_id");

            migrationBuilder.CreateIndex(
                name: "ix_producto_imagenes_producto_id",
                table: "producto_imagenes",
                column: "producto_id");

            migrationBuilder.CreateIndex(
                name: "ux_producto_imagenes_una_principal",
                table: "producto_imagenes",
                column: "producto_id",
                unique: true,
                filter: "es_principal");

            migrationBuilder.CreateIndex(
                name: "ix_producto_variantes_codigo_barras",
                table: "producto_variantes",
                column: "codigo_barras",
                unique: true);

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
                name: "ix_producto_variantes_sku",
                table: "producto_variantes",
                column: "sku",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_producto_variantes_sku_trgm",
                table: "producto_variantes",
                column: "sku")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_producto_variantes_talla_id",
                table: "producto_variantes",
                column: "talla_id");

            migrationBuilder.CreateIndex(
                name: "ix_productos_categoria_id",
                table: "productos",
                column: "categoria_id");

            migrationBuilder.CreateIndex(
                name: "ix_productos_codigo",
                table: "productos",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_productos_marca_id",
                table: "productos",
                column: "marca_id");

            migrationBuilder.CreateIndex(
                name: "ix_productos_nombre_trgm",
                table: "productos",
                column: "nombre")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_tallas_sistema_valor",
                table: "tallas",
                columns: new[] { "sistema", "valor" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "producto_imagenes");

            migrationBuilder.DropTable(
                name: "producto_variantes");

            migrationBuilder.DropTable(
                name: "colores");

            migrationBuilder.DropTable(
                name: "productos");

            migrationBuilder.DropTable(
                name: "tallas");

            migrationBuilder.DropTable(
                name: "categorias");

            migrationBuilder.DropTable(
                name: "marcas");

            migrationBuilder.DropSequence(
                name: "codigos_barras_internos");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");
        }
    }
}
