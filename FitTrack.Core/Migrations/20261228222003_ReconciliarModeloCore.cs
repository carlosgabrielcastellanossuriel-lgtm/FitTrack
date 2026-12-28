using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitTrack.Core.Migrations
{
    /// <inheritdoc />
    public partial class ReconciliarModeloCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Vacío a propósito: solo se actualiza el snapshot del modelo.
            // Las tablas obsoletas se eliminarán más adelante en otra migración.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Vacío a propósito: no se revierte nada porque Up no cambió la base de datos.
        }
    }
}
