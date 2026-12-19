using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.Auth;

internal static class AuthMapper
{
    public static NguoiDungDto ToDto(NguoiDung u) => new()
    {
        Id = u.Id,
        HoTen = u.HoTen,
        Email = u.Email,
        SoDienThoai = u.SoDienThoai,
        VaiTro = u.VaiTro.ToString(),
        TrangThaiTaiKhoan = u.TrangThaiTaiKhoan,
        AnhDaiDien = u.AnhDaiDien,
        TenVietTat = u.TenVietTat,
        CreatedAt = u.CreatedAt,
        TruongHoc = u.TruongHoc,
        MaSoSinhVien = u.MaSoSinhVien,
        SoCccd = u.SoCccd,
        QueQuan = u.QueQuan,
        NgaySinh = u.NgaySinh,
        GioiTinh = u.GioiTinh,
        TenNhaTro = u.TenNhaTro,
        SoTaiKhoanNganHang = u.SoTaiKhoanNganHang,
        TenNganHang = u.TenNganHang,
        TenChuTaiKhoan = u.TenChuTaiKhoan
    };

    /// <summary>Tên viết tắt từ họ tên; <paramref name="macDinh"/> dùng khi họ tên rỗng.</summary>
    public static string TaoTenVietTat(string hoTen, string macDinh)
    {
        var words = hoTen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length switch
        {
            0 => macDinh,
            1 => words[0].Substring(0, Math.Min(2, words[0].Length)).ToUpper(),
            _ => (words[0][0].ToString() + words[^1][0].ToString()).ToUpper()
        };
    }

    public static bool MatKhauHopLe(IPasswordHasher hasher, string matKhau, string hash)
        => hasher.VerifyPassword(matKhau, hash);

    public static string LayUserId(ICurrentUserService currentUser)
        => string.IsNullOrEmpty(currentUser.UserId) ? throw new UnauthorizedException() : currentUser.UserId;
}

// ===== Specifications =====

internal sealed class NguoiDungTheoEmailSpec : BaseSpecification<NguoiDung>
{
    /// <param name="emailLower">Email đã trim + lower.</param>
    /// <param name="chiChuaXoa">true = loại bỏ tài khoản đã xóa mềm.</param>
    public NguoiDungTheoEmailSpec(string emailLower, bool chiChuaXoa, bool tracking)
    {
        if (chiChuaXoa) Where(u => u.Email.ToLower() == emailLower && !u.IsDeleted);
        else Where(u => u.Email.ToLower() == emailLower);

        if (tracking) EnableTracking();
    }
}

internal sealed class NguoiDungTheoIdSpec : BaseSpecification<NguoiDung>
{
    public NguoiDungTheoIdSpec(string id, bool chiChuaXoa, bool tracking)
    {
        if (chiChuaXoa) Where(u => u.Id == id && !u.IsDeleted);
        else Where(u => u.Id == id);

        if (tracking) EnableTracking();
    }
}

internal sealed class NguoiDungKemPhongVaHopDongSpec : BaseSpecification<NguoiDung>
{
    public NguoiDungKemPhongVaHopDongSpec(string id)
    {
        Where(u => u.Id == id && !u.IsDeleted);
        Include(u => u.DanhSachPhongTro);
        Include(u => u.DanhSachHopDongThue);
        EnableTracking();
    }
}

internal sealed class HopDongDaKyTheoPhongSpec : BaseSpecification<HopDongThue>
{
    public HopDongDaKyTheoPhongSpec(List<string> phongIds)
        => Where(h => phongIds.Contains(h.PhongTroId) && h.TrangThai == TrangThaiHopDong.DaKy && !h.IsDeleted);
}

internal sealed class TinDangTheoPhongSpec : BaseSpecification<TinDang>
{
    public TinDangTheoPhongSpec(List<string> phongIds)
    {
        Where(t => phongIds.Contains(t.PhongTroId) && !t.IsDeleted);
        EnableTracking();
    }
}
