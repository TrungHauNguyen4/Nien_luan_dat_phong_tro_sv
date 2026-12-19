using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.ChuTro.PhanAnh;

internal sealed class PhanAnhChuTroListSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhChuTroListSpec(string chuTroId, string? phongTroId = null, string? trangThai = null)
    {
        Where(p => !p.IsDeleted && p.PhongTro != null && p.PhongTro.ChuTroId == chuTroId);

        if (!string.IsNullOrWhiteSpace(phongTroId))
        {
            Where(p => p.PhongTroId == phongTroId);
        }

        if (!string.IsNullOrWhiteSpace(trangThai) && trangThai != "TatCa" && Enum.TryParse<TrangThaiPhanAnh>(trangThai, true, out var parsedSt))
        {
            Where(p => p.TrangThai == parsedSt);
        }

        Include(p => p.PhongTro!);
        Include("PhongTro.ChuTro");
        Include(p => p.SinhVien!);
        Include(p => p.DanhSachBinhLuan!);
        Include("DanhSachBinhLuan.NguoiGui");
        OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt);
        EnableSplitQuery();
    }
}

internal sealed class PhanAnhChuTroChiTietSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhChuTroChiTietSpec(string id, string chuTroId)
    {
        Where(p => p.Id == id && !p.IsDeleted && p.PhongTro != null && p.PhongTro.ChuTroId == chuTroId);
        Include(p => p.PhongTro!);
        Include("PhongTro.ChuTro");
        Include(p => p.SinhVien!);
        Include(p => p.DanhSachBinhLuan!);
        Include("DanhSachBinhLuan.NguoiGui");
    }
}

internal sealed class PhanAnhChuTroUpdateSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhChuTroUpdateSpec(string id, string chuTroId)
    {
        Where(p => p.Id == id && !p.IsDeleted && p.PhongTro != null && p.PhongTro.ChuTroId == chuTroId);
        Include(p => p.PhongTro!);
        EnableTracking();
    }
}

internal sealed class HopDongChuTroActiveByRoomSpec : BaseSpecification<HopDongThue>
{
    public HopDongChuTroActiveByRoomSpec(string chuTroId, string phongTroId)
    {
        Where(h => !h.IsDeleted && h.ChuTroId == chuTroId && h.PhongTroId == phongTroId && h.TrangThai != TrangThaiHopDong.DaChamDut);
        Include(h => h.PhongTro!);
        Include("PhongTro.ChuTro");
        Include(h => h.SinhVien!);
        OrderByDescending(h => h.CreatedAt);
    }
}

internal sealed class PhanAnhChuTroOpenChatSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhChuTroOpenChatSpec(string phongTroId, string sinhVienId)
    {
        Where(p => !p.IsDeleted && p.PhongTroId == phongTroId && p.SinhVienId == sinhVienId && p.TrangThai != TrangThaiPhanAnh.DaGiaiQuyet);
        Include(p => p.PhongTro!);
        Include("PhongTro.ChuTro");
        Include(p => p.SinhVien!);
        Include(p => p.DanhSachBinhLuan!);
        Include("DanhSachBinhLuan.NguoiGui");
        OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt);
    }
}

internal sealed class PhanAnhMaPhieuSpec : BaseSpecification<PhanAnhSuCo>
{
    public PhanAnhMaPhieuSpec(string maPhieu)
    {
        Where(p => p.MaPhieu == maPhieu);
    }
}

