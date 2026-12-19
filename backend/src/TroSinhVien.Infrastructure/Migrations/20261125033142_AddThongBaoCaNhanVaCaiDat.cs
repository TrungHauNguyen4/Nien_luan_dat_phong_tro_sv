using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TroSinhVien.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddThongBaoCaNhanVaCaiDat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CaiDatThongBaos",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NguoiDungId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NhanThongBaoEmail = table.Column<bool>(type: "bit", nullable: false),
                    NhanThongBaoSms = table.Column<bool>(type: "bit", nullable: false),
                    NhanThongBaoDay = table.Column<bool>(type: "bit", nullable: false),
                    ChiNhanTinKhanCap = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaiDatThongBaos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CaiDatThongBaos_NguoiDungs_NguoiDungId",
                        column: x => x.NguoiDungId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ThongBaoNguoiDungs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NguoiNhanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Loai = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DuongDan = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ThamChieuId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DaDoc = table.Column<bool>(type: "bit", nullable: false),
                    NgayDoc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBaoNguoiDungs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThongBaoNguoiDungs_NguoiDungs_NguoiNhanId",
                        column: x => x.NguoiNhanId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ThongBaoXomTroDaDocs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ThongBaoId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SinhVienId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NgayDoc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBaoXomTroDaDocs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThongBaoXomTroDaDocs_NguoiDungs_SinhVienId",
                        column: x => x.SinhVienId,
                        principalTable: "NguoiDungs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThongBaoXomTroDaDocs_ThongBaoXomTros_ThongBaoId",
                        column: x => x.ThongBaoId,
                        principalTable: "ThongBaoXomTros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CaiDatThongBaos_NguoiDungId",
                table: "CaiDatThongBaos",
                column: "NguoiDungId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaoNguoiDungs_NguoiNhanId_DaDoc_CreatedAt",
                table: "ThongBaoNguoiDungs",
                columns: new[] { "NguoiNhanId", "DaDoc", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaoXomTroDaDocs_SinhVienId",
                table: "ThongBaoXomTroDaDocs",
                column: "SinhVienId");

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaoXomTroDaDocs_ThongBaoId_SinhVienId",
                table: "ThongBaoXomTroDaDocs",
                columns: new[] { "ThongBaoId", "SinhVienId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CaiDatThongBaos");

            migrationBuilder.DropTable(
                name: "ThongBaoNguoiDungs");

            migrationBuilder.DropTable(
                name: "ThongBaoXomTroDaDocs");
        }
    }
}
