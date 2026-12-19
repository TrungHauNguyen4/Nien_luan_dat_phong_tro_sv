using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.SinhVien.ThongBao;

public sealed class HopDongDangHieuLucThongBaoSpec : BaseSpecification<HopDongThue>
{
    public HopDongDangHieuLucThongBaoSpec(string sinhVienId)
    {
        Where(h => h.SinhVienId == sinhVienId && h.TrangThai == TrangThaiHopDong.DaKy && !h.IsDeleted);
        Include(h => h.ChuTro!);
        OrderByDescending(h => h.CreatedAt);
    }
}

public sealed class ThongBaoXomTroSinhVienSpec : BaseSpecification<ThongBaoXomTro>
{
    public ThongBaoXomTroSinhVienSpec(
        string chuTroId,
        string phongTroId,
        DateTime nowUtc,
        string? loaiThongBao = null,
        string? mucDoUuTien = null,
        string? phamVi = null,
        string? tuKhoa = null,
        int? take = null)
    {
        Where(t => t.ChuTroId == chuTroId
                   && (t.PhongTroId == null || t.PhongTroId == phongTroId)
                   && !t.IsDeleted
                   && (t.NgayHetHan == null || t.NgayHetHan >= nowUtc));

        if (!string.IsNullOrWhiteSpace(loaiThongBao) && loaiThongBao != "TatCa")
        {
            Where(t => t.LoaiThongBao == loaiThongBao);
        }

        if (!string.IsNullOrWhiteSpace(mucDoUuTien) && mucDoUuTien != "TatCa")
        {
            Where(t => t.MucDoUuTien == mucDoUuTien);
        }

        if (!string.IsNullOrWhiteSpace(phamVi) && phamVi != "TatCa")
        {
            if (phamVi == "Chung")
                Where(t => t.PhongTroId == null);
            else if (phamVi == "Rieng")
                Where(t => t.PhongTroId != null);
        }

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim();
            Where(t => t.TieuDe.Contains(tk) || t.NoiDung.Contains(tk));
        }

        Include(t => t.ChuTro!);
        Include(t => t.PhongTro!);

        OrderByDescending(t => t.GhimDauTrang);
        OrderByDescending(t => t.CreatedAt);

        if (take.HasValue)
        {
            Limit(take.Value);
        }
    }
}
