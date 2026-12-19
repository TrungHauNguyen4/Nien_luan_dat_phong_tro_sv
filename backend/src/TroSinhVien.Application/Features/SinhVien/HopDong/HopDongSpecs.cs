using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.SinhVien.HopDong;

internal sealed class HopDongSinhVienLuuTruSpec : BaseSpecification<HopDongThue>
{
    public HopDongSinhVienLuuTruSpec(string sinhVienId)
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

internal sealed class HopDongSinhVienChiTietSpec : BaseSpecification<HopDongThue>
{
    public HopDongSinhVienChiTietSpec(string id, string sinhVienId)
    {
        Where(h => h.Id == id && h.SinhVienId == sinhVienId && !h.IsDeleted);
        Include(h => h.PhongTro!);
        Include("PhongTro.DanhSachHinhAnh");
        Include("PhongTro.ChiPhi");
        Include(h => h.ChuTro!);
        Include(h => h.BienBanBanGiao!);
    }
}

internal sealed class HopDongSinhVienHienTaiSpec : BaseSpecification<HopDongThue>
{
    public HopDongSinhVienHienTaiSpec(string sinhVienId)
    {
        Where(h => h.SinhVienId == sinhVienId && h.TrangThai != TrangThaiHopDong.DaChamDut && !h.IsDeleted);
        Include(h => h.PhongTro!);
        Include("PhongTro.DanhSachHinhAnh");
        Include("PhongTro.ChiPhi");
        Include(h => h.ChuTro!);
        Include(h => h.BienBanBanGiao!);
        OrderByDescending(h => h.CreatedAt);
    }
}

internal sealed class HopDongSinhVienActiveTrackingSpec : BaseSpecification<HopDongThue>
{
    public HopDongSinhVienActiveTrackingSpec(string sinhVienId)
    {
        Where(h => h.SinhVienId == sinhVienId && h.TrangThai != TrangThaiHopDong.DaChamDut && !h.IsDeleted);
        Include(h => h.BienBanBanGiao!);
        OrderByDescending(h => h.CreatedAt);
        EnableTracking();
    }
}

internal sealed class HopDongSinhVienYeuCauTraPhongSpec : BaseSpecification<HopDongThue>
{
    public HopDongSinhVienYeuCauTraPhongSpec(string sinhVienId)
    {
        Where(h => h.SinhVienId == sinhVienId && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy && !h.IsDeleted);
        Include(h => h.PhongTro!);
        Include(h => h.BienBanBanGiao!);
        OrderByDescending(h => h.CreatedAt);
        EnableTracking();
    }
}

internal sealed class HopDongSinhVienDaKySpec : BaseSpecification<HopDongThue>
{
    public HopDongSinhVienDaKySpec(string sinhVienId)
    {
        Where(h => h.SinhVienId == sinhVienId && h.TrangThai == TrangThaiHopDong.DaKy && !h.IsDeleted);
        OrderByDescending(h => h.CreatedAt);
        EnableTracking();
    }
}

internal sealed class PhongTroDatPhongSpec : BaseSpecification<Domain.Entities.PhongTro>
{
    public PhongTroDatPhongSpec(string phongTroId)
    {
        Where(p => p.Id == phongTroId && !p.IsDeleted);
        Include(p => p.ChiPhi!);
        Include(p => p.ChuTro!);
        Include(p => p.DanhSachHinhAnh);
    }
}

