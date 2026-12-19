using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.SinhVien.Dashboard;

internal sealed class HopDongSinhVienDashboardSpec : BaseSpecification<HopDongThue>
{
    public HopDongSinhVienDashboardSpec(string sinhVienId)
    {
        Where(h => h.SinhVienId == sinhVienId && !h.IsDeleted);
        Include(h => h.PhongTro!);
        Include("PhongTro.DanhSachHinhAnh");
        Include("PhongTro.ChiPhi");
        Include(h => h.ChuTro!);
        Include(h => h.BienBanBanGiao!);
        OrderByDescending(h => h.CreatedAt);
        EnableSplitQuery();
    }
}

internal sealed class PhongTroYeuThichSinhVienSpec : BaseSpecification<PhongTroYeuThich>
{
    public PhongTroYeuThichSinhVienSpec(string sinhVienId, int take = 4)
    {
        Where(y => y.SinhVienId == sinhVienId);
        Include(y => y.PhongTro!);
        Include("PhongTro.KhuVuc");
        Include("PhongTro.DanhSachHinhAnh");
        OrderByDescending(y => y.NgayLuu);
        Limit(take);
    }
}


