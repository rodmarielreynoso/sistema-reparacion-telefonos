using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_reparacion_telefonos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarPerfilTecnico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PerfilesTecnicos",
                columns: table => new
                {
                    TecnicoId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Especialidad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AniosExperiencia = table.Column<int>(type: "int", nullable: true),
                    Certificaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Biografia = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Horario = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerfilesTecnicos", x => x.TecnicoId);
                    table.ForeignKey(
                        name: "FK_PerfilesTecnicos_AspNetUsers_TecnicoId",
                        column: x => x.TecnicoId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PerfilesTecnicos");
        }
    }
}
