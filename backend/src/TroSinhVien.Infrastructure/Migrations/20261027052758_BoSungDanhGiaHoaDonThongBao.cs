using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TroSinhVien.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BoSungDanhGiaHoaDonThongBao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH('YeuCauLienHes', 'ChuTroDaXacNhanLich') IS NULL
    ALTER TABLE [YeuCauLienHes] ADD [ChuTroDaXacNhanLich] bit NOT NULL DEFAULT CAST(0 AS bit);

IF COL_LENGTH('YeuCauLienHes', 'ThoiGianHenChinhThuc') IS NULL
    ALTER TABLE [YeuCauLienHes] ADD [ThoiGianHenChinhThuc] datetime2 NULL;

IF COL_LENGTH('TruongHocs', 'BanDoX') IS NULL
    ALTER TABLE [TruongHocs] ADD [BanDoX] float NULL;

IF COL_LENGTH('TruongHocs', 'BanDoY') IS NULL
    ALTER TABLE [TruongHocs] ADD [BanDoY] float NULL;

IF COL_LENGTH('PhongTros', 'BanDoX') IS NULL
    ALTER TABLE [PhongTros] ADD [BanDoX] float NULL;

IF COL_LENGTH('PhongTros', 'BanDoY') IS NULL
    ALTER TABLE [PhongTros] ADD [BanDoY] float NULL;

IF COL_LENGTH('PhongTros', 'DiemDanhGiaTrungBinh') IS NULL
    ALTER TABLE [PhongTros] ADD [DiemDanhGiaTrungBinh] float NOT NULL DEFAULT 5.0;

IF COL_LENGTH('PhongTros', 'TongSoDanhGia') IS NULL
    ALTER TABLE [PhongTros] ADD [TongSoDanhGia] int NOT NULL DEFAULT 0;

IF COL_LENGTH('NguoiDungs', 'MaSoSinhVien') IS NULL
    ALTER TABLE [NguoiDungs] ADD [MaSoSinhVien] nvarchar(max) NULL;

IF COL_LENGTH('NguoiDungs', 'QueQuan') IS NULL
    ALTER TABLE [NguoiDungs] ADD [QueQuan] nvarchar(max) NULL;

IF COL_LENGTH('NguoiDungs', 'SoCccd') IS NULL
    ALTER TABLE [NguoiDungs] ADD [SoCccd] nvarchar(max) NULL;

IF COL_LENGTH('NguoiDungs', 'TrangThaiTaiKhoan') IS NULL
    ALTER TABLE [NguoiDungs] ADD [TrangThaiTaiKhoan] int NOT NULL DEFAULT 1;

IF COL_LENGTH('NguoiDungs', 'TruongHoc') IS NULL
    ALTER TABLE [NguoiDungs] ADD [TruongHoc] nvarchar(max) NULL;

IF COL_LENGTH('HopDongThues', 'AnhCccdMatSauUrl') IS NULL
    ALTER TABLE [HopDongThues] ADD [AnhCccdMatSauUrl] nvarchar(max) NULL;

IF COL_LENGTH('HopDongThues', 'AnhCccdMatTruocUrl') IS NULL
    ALTER TABLE [HopDongThues] ADD [AnhCccdMatTruocUrl] nvarchar(max) NULL;

IF COL_LENGTH('HopDongThues', 'AnhTheSinhVienUrl') IS NULL
    ALTER TABLE [HopDongThues] ADD [AnhTheSinhVienUrl] nvarchar(max) NULL;

IF COL_LENGTH('HopDongThues', 'ChuTroDaKy') IS NULL
    ALTER TABLE [HopDongThues] ADD [ChuTroDaKy] bit NOT NULL DEFAULT CAST(0 AS bit);

IF COL_LENGTH('HopDongThues', 'DonGiaDienThoaThuan') IS NULL
    ALTER TABLE [HopDongThues] ADD [DonGiaDienThoaThuan] decimal(18,2) NULL;

IF COL_LENGTH('HopDongThues', 'DonGiaNuocThoaThuan') IS NULL
    ALTER TABLE [HopDongThues] ADD [DonGiaNuocThoaThuan] decimal(18,2) NULL;

IF COL_LENGTH('HopDongThues', 'LopKhoa') IS NULL
    ALTER TABLE [HopDongThues] ADD [LopKhoa] nvarchar(max) NULL;

IF COL_LENGTH('HopDongThues', 'NgayDongTienHangThang') IS NULL
    ALTER TABLE [HopDongThues] ADD [NgayDongTienHangThang] int NULL;

IF COL_LENGTH('BienBanBanGiaos', 'ChuTroDaKyXacNhan') IS NULL
    ALTER TABLE [BienBanBanGiaos] ADD [ChuTroDaKyXacNhan] bit NOT NULL DEFAULT CAST(0 AS bit);

IF COL_LENGTH('BienBanBanGiaos', 'HinhAnhBanGiaoJson') IS NULL
    ALTER TABLE [BienBanBanGiaos] ADD [HinhAnhBanGiaoJson] nvarchar(max) NULL;
");

            migrationBuilder.CreateTable(
                name: "DanhGiaPhongTros",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    SinhVienId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    SoSao = table.Column<int>(type: "int", nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    NoiDung = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    DiemVeSinh = table.Column<double>(type: "float", nullable: false),
                    DiemAnNinh = table.Column<double>(type: "float", nullable: false),
                    DiemGiaCa = table.Column<double>(type: "float", nullable: false),
                    DiemThaiDoChuTro = table.Column<double>(type: "float", nullable: false),
                    HinhAnhDinhKemJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ChuTroPhanHoi = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayPhanHoi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DaDuyet = table.Column<bool>(type: "bit", nullable: false),
                    LuotThichHuuIch = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DanhGiaPhongTros", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DanhGiaPhongTros_NguoiDungs_SinhVienId",
                        column: x => x.SinhVienId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DanhGiaPhongTros_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HoaDonTienTros",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaHoaDon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    HopDongThueId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    SinhVienId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    Thang = table.Column<int>(type: "int", nullable: false),
                    Nam = table.Column<int>(type: "int", nullable: false),
                    TienPhong = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SoDienCu = table.Column<double>(type: "float", nullable: false),
                    SoDienMoi = table.Column<double>(type: "float", nullable: false),
                    DonGiaDien = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TienDien = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SoNuocCu = table.Column<double>(type: "float", nullable: false),
                    SoNuocMoi = table.Column<double>(type: "float", nullable: false),
                    DonGiaNuoc = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TienNuoc = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PhiInternet = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PhiDichVuRac = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ChiPhiPhatSinhKhac = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GhiChuChiPhiPhatSinh = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TongTien = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    HanDongTien = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    NgayThanhToan = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PhuongThucThanhToan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GhiChuThanhToan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HoaDonTienTros", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HoaDonTienTros_HopDongThues_HopDongThueId",
                        column: x => x.HopDongThueId,
                        principalTable: "HopDongThues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HoaDonTienTros_NguoiDungs_SinhVienId",
                        column: x => x.SinhVienId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HoaDonTienTros_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });



            migrationBuilder.CreateTable(
                name: "ThongBaoXomTros",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ChuTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    TieuDe = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LoaiThongBao = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MucDoUuTien = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    GhimDauTrang = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBaoXomTros", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThongBaoXomTros_NguoiDungs_ChuTroId",
                        column: x => x.ChuTroId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThongBaoXomTros_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DanhGiaPhongTros_PhongTroId",
                table: "DanhGiaPhongTros",
                column: "PhongTroId");

            migrationBuilder.CreateIndex(
                name: "IX_DanhGiaPhongTros_SinhVienId",
                table: "DanhGiaPhongTros",
                column: "SinhVienId");

            migrationBuilder.CreateIndex(
                name: "IX_HoaDonTienTros_HopDongThueId",
                table: "HoaDonTienTros",
                column: "HopDongThueId");

            migrationBuilder.CreateIndex(
                name: "IX_HoaDonTienTros_PhongTroId",
                table: "HoaDonTienTros",
                column: "PhongTroId");

            migrationBuilder.CreateIndex(
                name: "IX_HoaDonTienTros_SinhVienId",
                table: "HoaDonTienTros",
                column: "SinhVienId");

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaoXomTros_ChuTroId",
                table: "ThongBaoXomTros",
                column: "ChuTroId");

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaoXomTros_PhongTroId",
                table: "ThongBaoXomTros",
                column: "PhongTroId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DanhGiaPhongTros");

            migrationBuilder.DropTable(
                name: "HoaDonTienTros");

            migrationBuilder.DropTable(
                name: "ThongBaoXomTros");

            migrationBuilder.DropColumn(
                name: "ChuTroDaXacNhanLich",
                table: "YeuCauLienHes");

            migrationBuilder.DropColumn(
                name: "ThoiGianHenChinhThuc",
                table: "YeuCauLienHes");

            migrationBuilder.DropColumn(
                name: "BanDoX",
                table: "TruongHocs");

            migrationBuilder.DropColumn(
                name: "BanDoY",
                table: "TruongHocs");

            migrationBuilder.DropColumn(
                name: "BanDoX",
                table: "PhongTros");

            migrationBuilder.DropColumn(
                name: "BanDoY",
                table: "PhongTros");

            migrationBuilder.DropColumn(
                name: "DiemDanhGiaTrungBinh",
                table: "PhongTros");

            migrationBuilder.DropColumn(
                name: "TongSoDanhGia",
                table: "PhongTros");

            migrationBuilder.DropColumn(
                name: "MaSoSinhVien",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "QueQuan",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "SoCccd",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "TrangThaiTaiKhoan",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "TruongHoc",
                table: "NguoiDungs");

            migrationBuilder.DropColumn(
                name: "AnhCccdMatSauUrl",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "AnhCccdMatTruocUrl",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "AnhTheSinhVienUrl",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "ChuTroDaKy",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "DonGiaDienThoaThuan",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "DonGiaNuocThoaThuan",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "LopKhoa",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "NgayDongTienHangThang",
                table: "HopDongThues");

            migrationBuilder.DropColumn(
                name: "ChuTroDaKyXacNhan",
                table: "BienBanBanGiaos");

            migrationBuilder.DropColumn(
                name: "HinhAnhBanGiaoJson",
                table: "BienBanBanGiaos");
        }
    }
}
