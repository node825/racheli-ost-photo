using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RacheliOstPhoto.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBackgroundPhoto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BackgroundPhotoId",
                table: "SiteSettings",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BackgroundPhotoId",
                table: "SiteSettings");
        }
    }
}
