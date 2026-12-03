using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EMCYA.Modulos.Proyecciones.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class Proyecciones_Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "proy_clientes_config",
                columns: table => new
                {
                    client_id = table.Column<int>(type: "integer", nullable: false),
                    mes_cierre = table.Column<int>(type: "integer", nullable: true),
                    alias_carpeta = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proy_clientes_config", x => x.client_id);
                    table.CheckConstraint("ck_proy_clientes_config_mes", "mes_cierre IS NULL OR mes_cierre BETWEEN 1 AND 12");
                    table.ForeignKey(
                        name: "fk_proy_clientes_config_clients",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "proy_ejercicios",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    client_id = table.Column<int>(type: "integer", nullable: false),
                    anio_cierre = table.Column<int>(type: "integer", nullable: false),
                    mes_cierre = table.Column<int>(type: "integer", nullable: false),
                    nombre = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creado_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cerrado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    cerrado_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proy_ejercicios", x => x.id);
                    table.CheckConstraint("ck_proy_ejercicios_mes", "mes_cierre BETWEEN 1 AND 12");
                    table.ForeignKey(
                        name: "fk_proy_ejercicios_clients",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "proy_textos_documento",
                columns: table => new
                {
                    sha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    version_extractor = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    texto = table.Column<string>(type: "text", nullable: false),
                    paginas = table.Column<int>(type: "integer", nullable: false),
                    usa_ocr = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proy_textos_documento", x => new { x.sha256, x.version_extractor });
                });

            migrationBuilder.CreateTable(
                name: "proy_cargas",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    client_id = table.Column<int>(type: "integer", nullable: false),
                    ejercicio_id = table.Column<int>(type: "integer", nullable: true),
                    periodo = table.Column<DateOnly>(type: "date", nullable: true),
                    resultado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    celdas_escritas = table.Column<int>(type: "integer", nullable: false),
                    avisos = table.Column<string>(type: "jsonb", nullable: false),
                    control = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    informe = table.Column<string>(type: "text", nullable: false),
                    documentos = table.Column<string>(type: "jsonb", nullable: false),
                    version_id = table.Column<long>(type: "bigint", nullable: true),
                    usuario_email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proy_cargas", x => x.id);
                    table.ForeignKey(
                        name: "fk_proy_cargas_clients",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_proy_cargas_ejercicios",
                        column: x => x.ejercicio_id,
                        principalTable: "proy_ejercicios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "proy_documentos",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    client_id = table.Column<int>(type: "integer", nullable: true),
                    ejercicio_id = table.Column<int>(type: "integer", nullable: true),
                    tipo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    periodo = table.Column<DateOnly>(type: "date", nullable: true),
                    sha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    nombre_original = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    nombre_estandar = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    ruta = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    bytes = table.Column<long>(type: "bigint", nullable: false),
                    secuencia = table.Column<int>(type: "integer", nullable: true),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    motivo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    usuario_email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    subido_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    procesado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    borrado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proy_documentos", x => x.id);
                    table.ForeignKey(
                        name: "fk_proy_documentos_clients",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_proy_documentos_ejercicios",
                        column: x => x.ejercicio_id,
                        principalTable: "proy_ejercicios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "proy_versiones",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    client_id = table.Column<int>(type: "integer", nullable: false),
                    ejercicio_id = table.Column<int>(type: "integer", nullable: true),
                    tipo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    contenido = table.Column<byte[]>(type: "bytea", nullable: false),
                    usuario_email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proy_versiones", x => x.id);
                    table.ForeignKey(
                        name: "fk_proy_versiones_clients",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_proy_versiones_ejercicios",
                        column: x => x.ejercicio_id,
                        principalTable: "proy_ejercicios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "proy_celdas",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ejercicio_id = table.Column<int>(type: "integer", nullable: false),
                    periodo = table.Column<DateOnly>(type: "date", nullable: false),
                    columna = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    importe = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    origen = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    documento_id = table.Column<int>(type: "integer", nullable: true),
                    cuenta = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    detalle = table.Column<string>(type: "text", nullable: true),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    actualizado_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proy_celdas", x => x.id);
                    table.ForeignKey(
                        name: "fk_proy_celdas_documentos",
                        column: x => x.documento_id,
                        principalTable: "proy_documentos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_proy_celdas_ejercicios",
                        column: x => x.ejercicio_id,
                        principalTable: "proy_ejercicios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_proy_cargas_cliente_fecha",
                table: "proy_cargas",
                columns: new[] { "client_id", "fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_proy_cargas_ejercicio_id",
                table: "proy_cargas",
                column: "ejercicio_id");

            migrationBuilder.CreateIndex(
                name: "IX_proy_celdas_documento_id",
                table: "proy_celdas",
                column: "documento_id");

            migrationBuilder.CreateIndex(
                name: "ux_proy_celdas_ejercicio_periodo_columna",
                table: "proy_celdas",
                columns: new[] { "ejercicio_id", "periodo", "columna" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_proy_documentos_ejercicio_periodo",
                table: "proy_documentos",
                columns: new[] { "ejercicio_id", "periodo" });

            migrationBuilder.CreateIndex(
                name: "ux_proy_documentos_cliente_sha",
                table: "proy_documentos",
                columns: new[] { "client_id", "sha256" },
                unique: true,
                filter: "client_id IS NOT NULL AND estado <> 'Borrado'");

            migrationBuilder.CreateIndex(
                name: "ux_proy_ejercicios_cliente_anio",
                table: "proy_ejercicios",
                columns: new[] { "client_id", "anio_cierre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_proy_versiones_cliente_fecha",
                table: "proy_versiones",
                columns: new[] { "client_id", "creado_en" });

            migrationBuilder.CreateIndex(
                name: "IX_proy_versiones_ejercicio_id",
                table: "proy_versiones",
                column: "ejercicio_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "proy_cargas");

            migrationBuilder.DropTable(
                name: "proy_celdas");

            migrationBuilder.DropTable(
                name: "proy_clientes_config");

            migrationBuilder.DropTable(
                name: "proy_textos_documento");

            migrationBuilder.DropTable(
                name: "proy_versiones");

            migrationBuilder.DropTable(
                name: "proy_documentos");

            migrationBuilder.DropTable(
                name: "proy_ejercicios");
        }
    }
}
