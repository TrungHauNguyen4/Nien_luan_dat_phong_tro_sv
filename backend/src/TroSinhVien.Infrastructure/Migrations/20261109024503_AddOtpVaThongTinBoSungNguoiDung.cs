using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TroSinhVien.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOtpVaThongTinBoSungNguoiDung : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "SoCccd",
                table: "NguoiDungs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GioiTinh",
                table: "NguoiDungs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "HanOtpQuenMatKhau",
                table: "NguoiDungs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MaOtpQuenMatKhau",
                table: "NguoiDungs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NgaySinh",
                table: "NguoiDungs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SoTaiKhoanNganHang",
                table: "NguoiDungs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TenChuTaiKhoan",
                table: "NguoiDungs",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TenNganHang",
                table: "NguoiDungs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TenNhaTro",
                table: "NguoiDungs",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GioiTinh",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "HanOtpQuenMatKhau",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "MaOtpQuenMatKhau",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "NgaySinh",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "SoTaiKhoanNganHang",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "TenChuTaiKhoan",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "TenNganHang",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "TenNhaTro",
                table: "NguoiDungs");

            migrationBuilder.AlterColumn<string>(
                name: "SoCccd",
                table: "NguoiDungs",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);
        }
    }
}
