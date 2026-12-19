using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.SinhVien.HoaDon;

public sealed class HoaDonSinhVienListSpec : BaseSpecification<HoaDonTienTro>
{
    public HoaDonSinhVienListSpec(string sinhVienId)
    {
        Where(h => h.SinhVienId == sinhVienId && !h.IsDeleted);
        Include(h => h.PhongTro!);
        Include(h => h.SinhVien!);
        OrderByDescending(h => h.Nam);
        OrderByDescending(h => h.Thang);
    }
}

public sealed class HoaDonSinhVienChiTietSpec : BaseSpecification<HoaDonTienTro>
{
    public HoaDonSinhVienChiTietSpec(string id, string sinhVienId)
    {
        Where(h => h.Id == id && h.SinhVienId == sinhVienId && !h.IsDeleted);
        Include(h => h.PhongTro!);
        Include(h => h.SinhVien!);
    }
}

public sealed class HoaDonSinhVienTrackingSpec : BaseSpecification<HoaDonTienTro>
{
    public HoaDonSinhVienTrackingSpec(string id, string sinhVienId)
    {
        Where(h => h.Id == id && h.SinhVienId == sinhVienId && !h.IsDeleted);
        EnableTracking();
    }
}
