using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Zapateria.Infrastructure.Persistence.Migraciones
{
    /// <summary>
    /// Las tallas pasan a ser un número entero, sin sistema EU/US ni medias tallas (lo exacto va en las medidas
    /// de la variante). Escrita a mano: la generada convertía "orden" (400) en el número de la talla.
    /// </summary>
    public partial class TallasEnteras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Las tallas US solo venían de la siembra. Si alguna variante usara una, la llave foránea impide
            // borrarla y la migración entera se cancela sin cambiar nada.
            migrationBuilder.Sql("DELETE FROM tallas WHERE sistema = 'us';");

            migrationBuilder.DropIndex(name: "ix_tallas_sistema_valor", table: "tallas");
            migrationBuilder.DropCheckConstraint(name: "ck_tallas_sistema", table: "tallas");
            migrationBuilder.DropCheckConstraint(name: "ck_tallas_valor", table: "tallas");
            migrationBuilder.DropColumn(name: "sistema", table: "tallas");
            migrationBuilder.DropColumn(name: "orden", table: "tallas");

            // "40" → 40. Las tallas EU sembradas son todas enteras; si hubiera otra cosa, la conversión falla y se cancela.
            migrationBuilder.Sql("ALTER TABLE tallas ALTER COLUMN valor TYPE integer USING valor::integer;");
            migrationBuilder.RenameColumn(name: "valor", table: "tallas", newName: "numero");

            migrationBuilder.CreateIndex(name: "ix_tallas_numero", table: "tallas", column: "numero", unique: true);
            migrationBuilder.AddCheckConstraint(name: "ck_tallas_numero", table: "tallas", sql: "numero BETWEEN 1 AND 60");
        }

        /// <summary>Vuelve al esquema anterior con todas las tallas como EU. Las tallas US borradas no se recuperan.</summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "ix_tallas_numero", table: "tallas");
            migrationBuilder.DropCheckConstraint(name: "ck_tallas_numero", table: "tallas");

            migrationBuilder.RenameColumn(name: "numero", table: "tallas", newName: "valor");
            migrationBuilder.Sql("ALTER TABLE tallas ALTER COLUMN valor TYPE character varying(6) USING valor::text;");

            migrationBuilder.AddColumn<string>(
                name: "sistema", table: "tallas", type: "character varying(2)", maxLength: 2, nullable: false, defaultValue: "eu");
            migrationBuilder.AddColumn<int>(name: "orden", table: "tallas", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.Sql("UPDATE tallas SET orden = valor::integer * 10;");

            migrationBuilder.CreateIndex(
                name: "ix_tallas_sistema_valor", table: "tallas", columns: new[] { "sistema", "valor" }, unique: true);
            migrationBuilder.AddCheckConstraint(name: "ck_tallas_sistema", table: "tallas", sql: "sistema IN ('eu', 'us')");
            migrationBuilder.AddCheckConstraint(name: "ck_tallas_valor", table: "tallas", sql: "valor ~ '^[0-9A-Z.]{1,6}$'");
        }
    }
}
