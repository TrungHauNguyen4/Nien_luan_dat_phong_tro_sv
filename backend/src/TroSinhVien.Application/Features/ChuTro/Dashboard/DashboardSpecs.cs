using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Specifications;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;

namespace TroSinhVien.Application.Features.ChuTro.Dashboard;

internal sealed class PhongTroChuTroDashboardSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTroChuTroDashboardSpec(string chuTroId)
    {
        Where(p => !p.IsDeleted && p.ChuTroId == chuTroId);
        Include(p => p.DanhSachHopDongThue);
    }
}

internal sealed class PhongTroChuTroChiTietStatsSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTroChuTroChiTietStatsSpec(string chuTroId)
    {
        Where(p => !p.IsDeleted && p.ChuTroId == chuTroId);
        Include(p => p.KhuVuc!);
        Include(p => p.DanhSachHopDongThue);
        Include("DanhSachHopDongThue.SinhVien");
        Include(p => p.DanhSachYeuCauLienHe);
        OrderBy(p => p.MaPhong);
    }
}

internal sealed class PhongTroChuTroGanDaySpec : BaseSpecification<PhongTroEntity>
{
    public PhongTroChuTroGanDaySpec(string chuTroId, int take = 5)
    {
        Where(p => !p.IsDeleted && p.ChuTroId == chuTroId);
        Include(p => p.KhuVuc!);
        Include(p => p.DanhSachHinhAnh);
        Include(p => p.DanhSachTinDang);
        OrderByDescending(p => p.CreatedAt);
        Limit(take);
        EnableSplitQuery();
    }
}

internal sealed class HopDongChuTroDashboardSpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroDashboardSpec(string chuTroId)
    {
        Where(h => !h.IsDeleted && h.ChuTroId == chuTroId && h.ChuTroDaKy);
    }
}

internal sealed class TinDangChuTroDashboardSpec : BaseSpecification<TinDangEntity>
{
    public TinDangChuTroDashboardSpec(string chuTroId)
    {
        Where(t => !t.IsDeleted && t.PhongTro != null && !t.PhongTro.IsDeleted && t.PhongTro.ChuTroId == chuTroId);
    }
}

internal sealed class YeuCauLienHeChuTroDashboardSpec : BaseSpecification<YeuCauLienHe>
{
    public YeuCauLienHeChuTroDashboardSpec(string chuTroId)
    {
        Where(y => !y.IsDeleted && y.PhongTro != null && !y.PhongTro.IsDeleted && y.PhongTro.ChuTroId == chuTroId);
    }
}

internal sealed class YeuCauLienHeMoiNhatSpec : BaseSpecification<YeuCauLienHe>
{
    public YeuCauLienHeMoiNhatSpec(string chuTroId, int take = 5)
    {
        Where(y => !y.IsDeleted && y.PhongTro != null && !y.PhongTro.IsDeleted && y.PhongTro.ChuTroId == chuTroId);
        Include(y => y.PhongTro!);
        Include("PhongTro.DanhSachHinhAnh");
        OrderByDescending(y => y.CreatedAt);
        Limit(take);
    }
}

internal sealed class HoaDonChuTroDashboardSpec : BaseSpecification<HoaDonTienTro>
{
    public HoaDonChuTroDashboardSpec(string chuTroId)
    {
        Where(hd => !hd.IsDeleted && hd.PhongTro != null && hd.PhongTro.ChuTroId == chuTroId);
        Include(hd => hd.PhongTro!);
    }
}

