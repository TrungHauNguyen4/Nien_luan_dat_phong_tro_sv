using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace TroSinhVien.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class KhoiTaoCoSoDuLieu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KhuVucs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TenPhuong = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    QuanHuyen = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TinhThanh = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhuVucs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDungs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    MatKhauHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VaiTro = table.Column<int>(type: "int", nullable: false),
                    TrangThaiHoatDong = table.Column<bool>(type: "bit", nullable: false),
                    AnhDaiDien = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TenVietTat = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDungs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TienIchs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaTienIch = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenTienIch = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IconName = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TienIchs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TruongHocs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenTruong = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TenVietTat = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ToaDo = table.Column<Point>(type: "geography", nullable: true),
                    KinhDo = table.Column<double>(type: "float", nullable: false),
                    ViDo = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TruongHocs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PhongTros",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ChuTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LoaiPhong = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    GiaThue = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DienTich = table.Column<double>(type: "float", nullable: false),
                    TienCoc = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SucChuaToiDa = table.Column<int>(type: "int", nullable: false),
                    TangLau = table.Column<int>(type: "int", nullable: true),
                    ThoiHanHopDongToiThieuThang = table.Column<int>(type: "int", nullable: false),
                    QuyDinhGioGiac = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DiaChiChiTiet = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    KhuVucId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    TruongHocId = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    KhoangCachTruongKm = table.Column<double>(type: "float", nullable: false),
                    ToaDo = table.Column<Point>(type: "geography", nullable: true),
                    KinhDo = table.Column<double>(type: "float", nullable: false),
                    ViDo = table.Column<double>(type: "float", nullable: false),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    LuotXem = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhongTros", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhongTros_KhuVucs_KhuVucId",
                        column: x => x.KhuVucId,
                        principalTable: "KhuVucs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_PhongTros_NguoiDungs_ChuTroId",
                        column: x => x.ChuTroId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PhongTros_TruongHocs_TruongHocId",
                        column: x => x.TruongHocId,
                        principalTable: "TruongHocs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "BaoCaoViPhams",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    NguoiBaoCaoId = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    LyDo = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    MoTaChiTiet = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DaXuLy = table.Column<bool>(type: "bit", nullable: false),
                    KetQuaXuLy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaoCaoViPhams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BaoCaoViPhams_NguoiDungs_NguoiBaoCaoId",
                        column: x => x.NguoiBaoCaoId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_BaoCaoViPhams_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChiPhiPhongs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    GiaDienKwh = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    GiaNuocKhoi = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PhiInternetThang = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PhiDichVuThang = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiPhiPhongs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChiPhiPhongs_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HinhAnhPhongs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    DuongDanAnh = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    LaAnhChinh = table.Column<bool>(type: "bit", nullable: false),
                    ThuTuHienThi = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HinhAnhPhongs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HinhAnhPhongs_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HopDongThues",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaHopDong = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    SinhVienId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    ChuTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    NgayBatDau = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayKetThuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GiaThueThang = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TienDatCoc = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    DaKySo = table.Column<bool>(type: "bit", nullable: false),
                    NgayKy = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DuongDanFilePdf = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HoTenKhaiBao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SoCCCD = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgaySinh = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GioiTinh = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HoKhauThuongTru = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TenTruong = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MaSoSinhVien = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NguoiLienHeKhanCap = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SdtPhuHuynh = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HopDongThues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HopDongThues_NguoiDungs_ChuTroId",
                        column: x => x.ChuTroId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HopDongThues_NguoiDungs_SinhVienId",
                        column: x => x.SinhVienId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HopDongThues_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PhanAnhSuCos",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaPhieu = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    SinhVienId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    NoiTiepNhan = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PhanLoai = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MucDo = table.Column<int>(type: "int", nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AnhDinhKemUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    DanhGiaHaiLongSao = table.Column<int>(type: "int", nullable: true),
                    PhanHoiGiaiQuyet = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhanAnhSuCos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhanAnhSuCos_NguoiDungs_SinhVienId",
                        column: x => x.SinhVienId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PhanAnhSuCos_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PhongTroTienIchs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    TienIchId = table.Column<string>(type: "nvarchar(50)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhongTroTienIchs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhongTroTienIchs_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PhongTroTienIchs_TienIchs_TienIchId",
                        column: x => x.TienIchId,
                        principalTable: "TienIchs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TinDangs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    NgayDang = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NgayHetHan = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SoNgayHienThi = table.Column<int>(type: "int", nullable: false),
                    LyDoTuChoi = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GhiChuHuongDanSuaDoi = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NguoiDuyetId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayDuyet = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TinDangs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TinDangs_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "YeuCauLienHes",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhongTroId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    SinhVienId = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    HoTenNguoiLienHe = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SoDienThoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TruongHoacNgheNghiep = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    KhungGioLienHe = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayDuKienDonVao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SoNguoiO = table.Column<int>(type: "int", nullable: false),
                    LoiNhan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    GhiChuNoiBoChuTro = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YeuCauLienHes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YeuCauLienHes_NguoiDungs_SinhVienId",
                        column: x => x.SinhVienId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_YeuCauLienHes_PhongTros_PhongTroId",
                        column: x => x.PhongTroId,
                        principalTable: "PhongTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BienBanBanGiaos",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    HopDongThueId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    ChiSoDienBanDau = table.Column<double>(type: "float", nullable: false),
                    ChiSoNuocBanDau = table.Column<double>(type: "float", nullable: false),
                    DanhSachThietBiJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GhiChuHienTrang = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SinhVienDaKyXacNhan = table.Column<bool>(type: "bit", nullable: false),
                    NgayKyXacNhan = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BienBanBanGiaos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BienBanBanGiaos_HopDongThues_HopDongThueId",
                        column: x => x.HopDongThueId,
                        principalTable: "HopDongThues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BinhLuanPhanAnhs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhanAnhSuCoId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    NguoiGuiId = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AnhDinhKemUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BinhLuanPhanAnhs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BinhLuanPhanAnhs_NguoiDungs_NguoiGuiId",
                        column: x => x.NguoiGuiId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BinhLuanPhanAnhs_PhanAnhSuCos_PhanAnhSuCoId",
                        column: x => x.PhanAnhSuCoId,
                        principalTable: "PhanAnhSuCos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoViPhams_NguoiBaoCaoId",
                table: "BaoCaoViPhams",
                column: "NguoiBaoCaoId");

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoViPhams_PhongTroId",
                table: "BaoCaoViPhams",
                column: "PhongTroId");

            migrationBuilder.CreateIndex(
                name: "IX_BienBanBanGiaos_HopDongThueId",
                table: "BienBanBanGiaos",
                column: "HopDongThueId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BinhLuanPhanAnhs_NguoiGuiId",
                table: "BinhLuanPhanAnhs",
                column: "NguoiGuiId");

            migrationBuilder.CreateIndex(
                name: "IX_BinhLuanPhanAnhs_PhanAnhSuCoId",
                table: "BinhLuanPhanAnhs",
                column: "PhanAnhSuCoId");

            migrationBuilder.CreateIndex(
                name: "IX_ChiPhiPhongs_PhongTroId",
                table: "ChiPhiPhongs",
                column: "PhongTroId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HinhAnhPhongs_PhongTroId",
                table: "HinhAnhPhongs",
                column: "PhongTroId");

            migrationBuilder.CreateIndex(
                name: "IX_HopDongThues_ChuTroId",
                table: "HopDongThues",
                column: "ChuTroId");

            migrationBuilder.CreateIndex(
                name: "IX_HopDongThues_PhongTroId",
                table: "HopDongThues",
                column: "PhongTroId");

            migrationBuilder.CreateIndex(
                name: "IX_HopDongThues_SinhVienId",
                table: "HopDongThues",
                column: "SinhVienId");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDungs_Email",
                table: "NguoiDungs",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhanAnhSuCos_PhongTroId",
                table: "PhanAnhSuCos",
                column: "PhongTroId");

            migrationBuilder.CreateIndex(
                name: "IX_PhanAnhSuCos_SinhVienId",
                table: "PhanAnhSuCos",
                column: "SinhVienId");

            migrationBuilder.CreateIndex(
                name: "IX_PhongTros_ChuTroId",
                table: "PhongTros",
                column: "ChuTroId");

            migrationBuilder.CreateIndex(
                name: "IX_PhongTros_KhuVucId",
                table: "PhongTros",
                column: "KhuVucId");

            migrationBuilder.CreateIndex(
                name: "IX_PhongTros_TruongHocId",
                table: "PhongTros",
                column: "TruongHocId");

            migrationBuilder.CreateIndex(
                name: "IX_PhongTroTienIchs_PhongTroId",
                table: "PhongTroTienIchs",
                column: "PhongTroId");

            migrationBuilder.CreateIndex(
                name: "IX_PhongTroTienIchs_TienIchId",
                table: "PhongTroTienIchs",
                column: "TienIchId");

            migrationBuilder.CreateIndex(
                name: "IX_TienIchs_MaTienIch",
                table: "TienIchs",
                column: "MaTienIch",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TinDangs_PhongTroId",
                table: "TinDangs",
                column: "PhongTroId");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauLienHes_PhongTroId",
                table: "YeuCauLienHes",
                column: "PhongTroId");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauLienHes_SinhVienId",
                table: "YeuCauLienHes",
                column: "SinhVienId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BaoCaoViPhams");

            migrationBuilder.DropTable(
                name: "BienBanBanGiaos");

            migrationBuilder.DropTable(
                name: "BinhLuanPhanAnhs");

            migrationBuilder.DropTable(
                name: "ChiPhiPhongs");

            migrationBuilder.DropTable(
                name: "HinhAnhPhongs");

            migrationBuilder.DropTable(
                name: "PhongTroTienIchs");

            migrationBuilder.DropTable(
                name: "TinDangs");

            migrationBuilder.DropTable(
                name: "YeuCauLienHes");

            migrationBuilder.DropTable(
                name: "HopDongThues");

            migrationBuilder.DropTable(
                name: "PhanAnhSuCos");

            migrationBuilder.DropTable(
                name: "TienIchs");

            migrationBuilder.DropTable(
                name: "PhongTros");

            migrationBuilder.DropTable(
                name: "KhuVucs");

            migrationBuilder.DropTable(
                name: "NguoiDungs");

            migrationBuilder.DropTable(
                name: "TruongHocs");
        }
    }
}
