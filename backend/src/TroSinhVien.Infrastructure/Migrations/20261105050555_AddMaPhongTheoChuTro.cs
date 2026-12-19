using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TroSinhVien.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMaPhongTheoChuTro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PhongTros_ChuTroId' AND object_id = OBJECT_ID('PhongTros'))
                BEGIN
                    DROP INDEX [IX_PhongTros_ChuTroId] ON [PhongTros];
                END
            ");

            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'YeuCauLienHes' AND COLUMN_NAME = 'SinhVienDaXacNhanLich')
                BEGIN
                    ALTER TABLE [YeuCauLienHes] ADD [SinhVienDaXacNhanLich] bit NOT NULL DEFAULT 0;
                END

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'YeuCauLienHes' AND COLUMN_NAME = 'ThoiGianChuTroXacNhan')
                BEGIN
                    ALTER TABLE [YeuCauLienHes] ADD [ThoiGianChuTroXacNhan] datetime2 NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'YeuCauLienHes' AND COLUMN_NAME = 'ThoiGianSinhVienXacNhan')
                BEGIN
                    ALTER TABLE [YeuCauLienHes] ADD [ThoiGianSinhVienXacNhan] datetime2 NULL;
                END

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'PhanAnhSuCos' AND COLUMN_NAME = 'ThoiGianTuDongXoa')
                BEGIN
                    ALTER TABLE [PhanAnhSuCos] ADD [ThoiGianTuDongXoa] datetime2 NULL;
                END
            ");

            migrationBuilder.AddColumn<string>(
                name: "MaPhong",
                table: "PhongTros",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(@"
                UPDATE p
                SET p.MaPhong = 'P' + RIGHT('000' + CAST(x.rn AS varchar(10)), 3)
                FROM PhongTros p
                INNER JOIN (
                    SELECT Id, ROW_NUMBER() OVER (PARTITION BY ChuTroId ORDER BY CreatedAt, Id) AS rn
                    FROM PhongTros
                ) x ON x.Id = p.Id;
            ");

            migrationBuilder.CreateIndex(
                name: "IX_PhongTros_ChuTroId_MaPhong",
                table: "PhongTros",
                columns: new[] { "ChuTroId", "MaPhong" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PhongTros_ChuTroId_MaPhong",
                table: "PhongTros");

            migrationBuilder.DropColumn(
                name: "MaPhong",
                table: "PhongTros");

            migrationBuilder.CreateIndex(
                name: "IX_PhongTros_ChuTroId",
                table: "PhongTros",
                column: "ChuTroId");
        }
    }
}
