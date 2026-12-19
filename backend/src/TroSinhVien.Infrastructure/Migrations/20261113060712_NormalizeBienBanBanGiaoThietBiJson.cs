using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TroSinhVien.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeBienBanBanGiaoThietBiJson : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF OBJECT_ID(N'dbo.BienBanBanGiaos', N'U') IS NOT NULL
                BEGIN
                    UPDATE dbo.BienBanBanGiaos
                    SET DanhSachThietBiJson =
                        REPLACE(
                            REPLACE(
                                REPLACE(
                                    CAST(DanhSachThietBiJson AS nvarchar(max)) COLLATE Latin1_General_BIN2,
                                    N'""Ten"":', N'""ten"":'
                                ),
                                N'""TinhTrang"":', N'""tinhTrang"":'
                            ),
                            N'""Dat"":', N'""dat"":'
                        ) COLLATE DATABASE_DEFAULT
                    WHERE DanhSachThietBiJson IS NOT NULL
                      AND (
                          CHARINDEX(N'""Ten"":', DanhSachThietBiJson COLLATE Latin1_General_BIN2) > 0
                          OR CHARINDEX(N'""TinhTrang"":', DanhSachThietBiJson COLLATE Latin1_General_BIN2) > 0
                          OR CHARINDEX(N'""Dat"":', DanhSachThietBiJson COLLATE Latin1_General_BIN2) > 0
                      );
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
