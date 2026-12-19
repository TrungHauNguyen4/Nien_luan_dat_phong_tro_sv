using TroSinhVien.Application.Common.Behaviours;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Features.Auth;
using TroSinhVien.Application.Features.ChuTro.ThongBao;
using TroSinhVien.Application.Features.PhongTro.Commands;
using TroSinhVien.Application.Features.PhongTro.Queries;
using TroSinhVien.Application.Features.SinhVien.DanhGia;
using TroSinhVien.Infrastructure.Services;
using Xunit;

namespace TroSinhVien.Tests;

public class SecurityAndValidationTests
{
    [Fact]
    public void MatKhauHopLe_TuChoiBackdoor123456VaHashTho()
    {
        var hasher = new PasswordHasher();
        var realHash = hasher.HashPassword("MatKhauAnToan@2026");

        Assert.True(AuthMapper.MatKhauHopLe(hasher, "MatKhauAnToan@2026", realHash));
        Assert.False(AuthMapper.MatKhauHopLe(hasher, "123456", realHash));
        Assert.False(AuthMapper.MatKhauHopLe(hasher, realHash, realHash));
        Assert.False(AuthMapper.MatKhauHopLe(hasher, "SaiMatKhau", realHash));
    }

    [Theory]
    [InlineData("0912345678", true)]
    [InlineData("+84912345678", true)]
    [InlineData("0912 345 678", true)]
    [InlineData("abc1234567", false)]
    [InlineData("12345", false)]
    public void CommonValidationRules_KiemTraSoDienThoaiVietNam(string phone, bool expected)
    {
        Assert.Equal(expected, CommonValidationRules.BeValidPhoneRequired(phone));
    }

    [Theory]
    [InlineData("012345678", true)]
    [InlineData("012345678901", true)]
    [InlineData("01234", false)]
    [InlineData("01234567890a", false)]
    public void CommonValidationRules_KiemTraCccd(string cccd, bool expected)
    {
        Assert.Equal(expected, CommonValidationRules.BeValidCccdRequired(cccd));
    }

    [Fact]
    public void TaoThongBaoValidator_ChanDuLieuKhongHopLe()
    {
        var validator = new TaoThongBaoChuTroValidator();
        var invalidCmd = new TaoThongBaoChuTroCommand(new TaoThongBaoXomTroRequest
        {
            TieuDe = new string('A', 260),
            NoiDung = "Nội dung",
            LoaiThongBao = "KhongHopLe",
            HinhAnh = "https://evil.com/x.jpg",
            NgayHetHan = DateTime.UtcNow.AddDays(-1)
        });

        var result = validator.Validate(invalidCmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("TieuDe"));
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("LoaiThongBao"));
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("HinhAnh"));
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("NgayHetHan"));
    }

    [Fact]
    public void TaoDanhGiaValidator_ChanDiemNgoaiKhoang1Den5()
    {
        var validator = new TaoDanhGiaSinhVienValidator();
        var cmd = new TaoDanhGiaSinhVienCommand(new TaoDanhGiaPhongTroDto
        {
            PhongTroId = "P001",
            SoSao = 9,
            NoiDung = "",
            DiemVeSinh = -2
        });

        var result = validator.Validate(cmd);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("SoSao"));
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("NoiDung"));
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("DiemVeSinh"));
    }

    [Fact]
    public void TimKiemPhongTroValidator_KiemTraBanKinhVaGia()
    {
        var validator = new TimKiemPhongTroValidator();

        var bad = validator.Validate(new TimKiemPhongTroQuery(new TimKiemPhongTroRequest
        {
            BanKinhKm = 100,
            GiaTu = -500
        }));
        Assert.False(bad.IsValid);

        var ok = validator.Validate(new TimKiemPhongTroQuery(new TimKiemPhongTroRequest
        {
            BanKinhKm = 5,
            GiaTu = 1000000
        }));
        Assert.True(ok.IsValid);
    }

    [Fact]
    public void DatLichHenValidator_ChanNgayHenQuaKhuVaSdtSai()
    {
        var validator = new DatLichHenValidator();
        var bad = validator.Validate(new DatLichHenCommand(
            "P001", "Nguyễn Văn A", "khong-phai-sdt", "bad-email", null, null,
            DateTime.UtcNow.AddDays(-2), 25, null, null));

        Assert.False(bad.IsValid);
        Assert.Contains(bad.Errors, e => e.PropertyName == "SoDienThoai");
        Assert.Contains(bad.Errors, e => e.PropertyName == "Email");
        Assert.Contains(bad.Errors, e => e.PropertyName == "SoNguoiO");
        Assert.Contains(bad.Errors, e => e.PropertyName == "NgayHen");
    }
}
