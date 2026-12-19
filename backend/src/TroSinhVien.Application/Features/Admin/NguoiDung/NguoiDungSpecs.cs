using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.Admin.NguoiDung;

public sealed class NguoiDungAdminListSpec : BaseSpecification<Domain.Entities.NguoiDung>
{
    public NguoiDungAdminListSpec(string? vaiTro, int? trangThaiTaiKhoan, string? tuKhoa, int skip, int take)
    {
        Where(u => !u.IsDeleted);

        if (!string.IsNullOrWhiteSpace(vaiTro) && vaiTro != "TatCa")
        {
            if (Enum.TryParse<VaiTroNguoiDung>(vaiTro, true, out var vt))
            {
                Where(u => u.VaiTro == vt);
            }
        }

        if (trangThaiTaiKhoan.HasValue)
        {
            Where(u => u.TrangThaiTaiKhoan == trangThaiTaiKhoan.Value);
        }

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var kw = tuKhoa.Trim().ToLower();
            Where(u => u.HoTen.ToLower().Contains(kw) ||
                       u.Email.ToLower().Contains(kw) ||
                       (u.SoDienThoai != null && u.SoDienThoai.Contains(kw)));
        }

        Include(u => u.DanhSachPhongTro);
        OrderByDescending(u => u.CreatedAt);
        ApplyPaging(skip, take);
    }
}

public sealed class NguoiDungAdminCountSpec : BaseSpecification<Domain.Entities.NguoiDung>
{
    public NguoiDungAdminCountSpec(string? vaiTro, int? trangThaiTaiKhoan, string? tuKhoa)
    {
        Where(u => !u.IsDeleted);

        if (!string.IsNullOrWhiteSpace(vaiTro) && vaiTro != "TatCa")
        {
            if (Enum.TryParse<VaiTroNguoiDung>(vaiTro, true, out var vt))
            {
                Where(u => u.VaiTro == vt);
            }
        }

        if (trangThaiTaiKhoan.HasValue)
        {
            Where(u => u.TrangThaiTaiKhoan == trangThaiTaiKhoan.Value);
        }

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var kw = tuKhoa.Trim().ToLower();
            Where(u => u.HoTen.ToLower().Contains(kw) ||
                       u.Email.ToLower().Contains(kw) ||
                       (u.SoDienThoai != null && u.SoDienThoai.Contains(kw)));
        }
    }
}

public sealed class NguoiDungAdminTrackingSpec : BaseSpecification<Domain.Entities.NguoiDung>
{
    public NguoiDungAdminTrackingSpec(string id)
    {
        Where(u => u.Id == id && !u.IsDeleted);
        Include(u => u.DanhSachPhongTro);
        EnableTracking();
    }
}

