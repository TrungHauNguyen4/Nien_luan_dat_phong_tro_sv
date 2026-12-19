using System.Linq.Expressions;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Specifications;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;

namespace TroSinhVien.Application.Features.ChuTro.HopDong;

internal sealed class HopDongChuTroListSpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroListSpec(string chuTroId, string? phongTroId = null, string? trangThai = null)
    {
        Where(h => h.ChuTroId == chuTroId && !h.IsDeleted);

        if (!string.IsNullOrWhiteSpace(phongTroId))
        {
            Where(h => h.PhongTroId == phongTroId);
        }

        if (!string.IsNullOrWhiteSpace(trangThai) && Enum.TryParse<TrangThaiHopDong>(trangThai, true, out var stEnum))
        {
            Where(h => h.TrangThai == stEnum);
        }

        Include(h => h.PhongTro!);
        Include(h => h.SinhVien!);
        Include(h => h.BienBanBanGiao!);
        OrderByDescending(h => h.CreatedAt);
    }
}

internal sealed class HopDongChuTroChiTietSpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroChiTietSpec(string id, string chuTroId)
    {
        Where(x => x.Id == id && x.ChuTroId == chuTroId && !x.IsDeleted);
        Include(x => x.PhongTro!);
        Include("PhongTro.ChuTro");
        Include("PhongTro.ChiPhi");
        Include(x => x.SinhVien!);
        Include(x => x.BienBanBanGiao!);
    }
}

internal sealed class HopDongChuTroKySpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroKySpec(string id, string chuTroId)
    {
        Where(h => h.Id == id && h.ChuTroId == chuTroId && !h.IsDeleted);
        Include(h => h.BienBanBanGiao!);
        EnableTracking();
    }
}

internal sealed class HopDongChuTroNiemPhongSpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroNiemPhongSpec(string id, string chuTroId)
    {
        Where(h => h.Id == id && h.ChuTroId == chuTroId && !h.IsDeleted);
        Include(h => h.BienBanBanGiao!);
        Include(h => h.PhongTro!);
        Include(h => h.ChuTro!);
        Include(h => h.SinhVien!);
        EnableTracking();
    }
}

internal sealed class HopDongChuTroPdfSpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroPdfSpec(string id, string chuTroId)
    {
        Where(h => h.Id == id && h.ChuTroId == chuTroId && !h.IsDeleted);
    }
}

internal sealed class HopDongChuTroThietBiSpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroThietBiSpec(string id, string chuTroId)
    {
        Where(h => h.Id == id && h.ChuTroId == chuTroId && !h.IsDeleted);
        Include(h => h.BienBanBanGiao!);
        EnableTracking();
    }
}

internal sealed class HopDongChuTroThanhLySpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroThanhLySpec(string id, string chuTroId)
    {
        Where(h => h.Id == id && h.ChuTroId == chuTroId && !h.IsDeleted);
        Include(h => h.PhongTro!);
        Include("PhongTro.DanhSachTinDang");
        Include(h => h.BienBanBanGiao!);
        Include(h => h.SinhVien!);
        EnableTracking();
    }
}

internal sealed class HopDongChuTroThoiHanSpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroThoiHanSpec(string id, string chuTroId)
    {
        Where(h => h.Id == id && h.ChuTroId == chuTroId && !h.IsDeleted);
        EnableTracking();
    }
}

internal sealed class HopDongChuTroDangChoThueSpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroDangChoThueSpec(string chuTroId)
    {
        Where(h => !h.IsDeleted
                   && h.ChuTroId == chuTroId
                   && h.TrangThai == TrangThaiHopDong.DaKy
                   && h.ChuTroDaKy);
        Include(h => h.PhongTro!);
        Include("PhongTro.KhuVuc");
        Include("PhongTro.DanhSachHinhAnh");
        Include(h => h.SinhVien!);
        Include(h => h.BienBanBanGiao!);
        OrderByDescending(h => h.UpdatedAt ?? h.CreatedAt);
        EnableSplitQuery();
    }
}

internal sealed class PhongTroWithTinDangSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTroWithTinDangSpec(string phongTroId)
    {
        Where(p => p.Id == phongTroId && !p.IsDeleted);
        Include(p => p.DanhSachTinDang!);
        EnableTracking();
    }
}

internal sealed class PhongTroTaoHopDongSpec : BaseSpecification<PhongTroEntity>
{
    public PhongTroTaoHopDongSpec(string phongTroId, string chuTroId)
    {
        Where(p => p.Id == phongTroId && p.ChuTroId == chuTroId && !p.IsDeleted);
        Include(p => p.ChiPhi!);
    }
}

internal sealed class PhanAnhHetHan24hSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhHetHan24hSpec(DateTime nowUtc)
    {
        Where(p => !p.IsDeleted && p.ThoiGianTuDongXoa != null && p.ThoiGianTuDongXoa <= nowUtc);
        Include(p => p.DanhSachBinhLuan);
        EnableTracking();
    }
}

