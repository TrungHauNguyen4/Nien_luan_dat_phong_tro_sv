using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TroSinhVien.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddHinhAnhNgayHetHanThongBaoXomTro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ThongBaoXomTros_ChuTroId",
                table: "ThongBaoXomTros");

            migrationBuilder.AlterColumn<string>(
                name: "NoiDung",
                table: "ThongBaoXomTros",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "HinhAnh",
                table: "ThongBaoXomTros",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NgayHetHan",
                table: "ThongBaoXomTros",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaoXomTros_ChuTroId_IsDeleted_GhimDauTrang_CreatedAt",
                table: "ThongBaoXomTros",
                columns: new[] { "ChuTroId", "IsDeleted", "GhimDauTrang", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ThongBaoXomTros_ChuTroId_IsDeleted_GhimDauTrang_CreatedAt",
                table: "ThongBaoXomTros");

            migrationBuilder.DropColumn(
                name: "HinhAnh",
                table: "ThongBaoXomTros");

            migrationBuilder.DropColumn(
                name: "NgayHetHan",
                table: "ThongBaoXomTros");

            migrationBuilder.AlterColumn<string>(
                name: "NoiDung",
                table: "ThongBaoXomTros",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000);

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaoXomTros_ChuTroId",
                table: "ThongBaoXomTros",
                column: "ChuTroId");
        }
    }
}
