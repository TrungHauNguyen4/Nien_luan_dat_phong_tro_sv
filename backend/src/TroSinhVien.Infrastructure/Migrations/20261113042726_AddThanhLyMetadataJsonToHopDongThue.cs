using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TroSinhVien.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddThanhLyMetadataJsonToHopDongThue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.HopDongThues', 'AdminDaDuyetNiemPhong') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [AdminDaDuyetNiemPhong] bit NOT NULL CONSTRAINT [DF_HopDongThues_AdminDaDuyetNiemPhong] DEFAULT CAST(0 AS bit);
IF COL_LENGTH('dbo.HopDongThues', 'BlockchainBlockNumber') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [BlockchainBlockNumber] int NULL;
IF COL_LENGTH('dbo.HopDongThues', 'BlockchainDataHash') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [BlockchainDataHash] nvarchar(100) NULL;
IF COL_LENGTH('dbo.HopDongThues', 'BlockchainNetwork') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [BlockchainNetwork] nvarchar(100) NULL;
IF COL_LENGTH('dbo.HopDongThues', 'BlockchainSigner') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [BlockchainSigner] nvarchar(100) NULL;
IF COL_LENGTH('dbo.HopDongThues', 'BlockchainTimestamp') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [BlockchainTimestamp] datetime2 NULL;
IF COL_LENGTH('dbo.HopDongThues', 'BlockchainTxHash') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [BlockchainTxHash] nvarchar(100) NULL;
IF COL_LENGTH('dbo.HopDongThues', 'DaNiemPhongBlockchain') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [DaNiemPhongBlockchain] bit NOT NULL CONSTRAINT [DF_HopDongThues_DaNiemPhongBlockchain] DEFAULT CAST(0 AS bit);
IF COL_LENGTH('dbo.HopDongThues', 'NgayAdminDuyetNiemPhong') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [NgayAdminDuyetNiemPhong] datetime2 NULL;
IF COL_LENGTH('dbo.HopDongThues', 'NgayYeuCauNiemPhong') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [NgayYeuCauNiemPhong] datetime2 NULL;
IF COL_LENGTH('dbo.HopDongThues', 'NguoiDuyetNiemPhongId') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [NguoiDuyetNiemPhongId] nvarchar(50) NULL;
IF COL_LENGTH('dbo.HopDongThues', 'TepPdfDungLuong') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [TepPdfDungLuong] bigint NULL;
IF COL_LENGTH('dbo.HopDongThues', 'TepPdfTenGoc') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [TepPdfTenGoc] nvarchar(max) NULL;
IF COL_LENGTH('dbo.HopDongThues', 'ThanhLyMetadataJson') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [ThanhLyMetadataJson] nvarchar(max) NULL;
IF COL_LENGTH('dbo.HopDongThues', 'YeuCauNiemPhongBlockchain') IS NULL
    ALTER TABLE [dbo].[HopDongThues] ADD [YeuCauNiemPhongBlockchain] bit NOT NULL CONSTRAINT [DF_HopDongThues_YeuCauNiemPhongBlockchain] DEFAULT CAST(0 AS bit);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_HopDongThues_BlockchainDataHash' AND object_id = OBJECT_ID('dbo.HopDongThues'))
    CREATE INDEX [IX_HopDongThues_BlockchainDataHash] ON [dbo].[HopDongThues] ([BlockchainDataHash]);
");

            migrationBuilder.Sql(@"
UPDATE [dbo].[HopDongThues]
SET [ThanhLyMetadataJson] = [DuongDanFilePdf],
    [DuongDanFilePdf] = NULL
WHERE [ThanhLyMetadataJson] IS NULL
  AND [DuongDanFilePdf] IS NOT NULL
  AND LTRIM([DuongDanFilePdf]) LIKE '{%';
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_HopDongThues_BlockchainDataHash",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "AdminDaDuyetNiemPhong",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "BlockchainBlockNumber",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "BlockchainDataHash",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "BlockchainNetwork",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "BlockchainSigner",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "BlockchainTimestamp",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "BlockchainTxHash",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "DaNiemPhongBlockchain",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "NgayAdminDuyetNiemPhong",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "NgayYeuCauNiemPhong",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "NguoiDuyetNiemPhongId",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "TepPdfDungLuong",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "TepPdfTenGoc",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "ThanhLyMetadataJson",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "YeuCauNiemPhongBlockchain",
                table: "HopDongThues");
        }
    }
}
