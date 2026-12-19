using NetTopologySuite.Geometries;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.PhongTro;

// ===== Kết quả trả về (giữ nguyên hình dạng JSON cũ) =====

public record PhongTuongTuDto(string Id, string TieuDe, decimal GiaThue, double DienTich, string? DiaChiChiTiet, string? HinhAnhChinh);

public record ChiTietPhongTroResult(PhongTroSummaryDto PhongTro, IReadOnlyList<PhongTuongTuDto> PhongTuongTu);

public record GanTruongResult(string TruongHoc, double BanKinhKm, IReadOnlyList<PhongTroSummaryDto> DanhSach);

public record SoSanhResult(int TongSoPhong, SoSanhPhongTroDto KetQua);

public record YeuThichItemDto(string Id, string PhongTroId, DateTime NgayLuu, PhongTroSummaryDto PhongTro);

public record DanhGiaCongKhaiDto(
    string Id, string PhongTroId, string SinhVienId, string HoTenSinhVien, string? AnhDaiDien,
    int SoSao, string? TieuDe, string? NoiDung,
    double DiemVeSinh, double DiemAnNinh, double DiemGiaCa, double DiemThaiDoChuTro,
    string? HinhAnhDinhKemJson, string? ChuTroPhanHoi, DateTime? NgayPhanHoi, int LuotThichHuuIch, DateTime CreatedAt);

// ===== Mapper =====

internal static class PhongTroMapper
{
    public static PhongTroSummaryDto ToSummaryDto(Domain.Entities.PhongTro p, Point? toaDoGoc)
    {
        double? khoangCachDenGocKm = null;
        if (toaDoGoc != null && p.ToaDo != null)
            khoangCachDenGocKm = Math.Round(p.ToaDo.Distance(toaDoGoc) / 1000.0, 2);

        var tinHienThi = p.DanhSachTinDang?
            .Where(t => !t.IsDeleted && t.TrangThai == TrangThaiTinDang.DangHienThi)
            .OrderByDescending(t => t.NgayDang ?? t.CreatedAt)
            .FirstOrDefault();

        DateTime? ngayDangUtc = null;
        if (tinHienThi != null)
        {
            var raw = tinHienThi.NgayDang ?? tinHienThi.CreatedAt;
            ngayDangUtc = DateTime.SpecifyKind(raw, DateTimeKind.Utc);
        }
        else if (p.CreatedAt != default)
        {
            ngayDangUtc = DateTime.SpecifyKind(p.CreatedAt, DateTimeKind.Utc);
        }

        var ngayTaoUtc = p.CreatedAt != default ? DateTime.SpecifyKind(p.CreatedAt, DateTimeKind.Utc) : (DateTime?)null;

        var daChoThue = p.TrangThai == TrangThaiPhong.DaChoThue
            || (p.DanhSachHopDongThue != null && p.DanhSachHopDongThue.Any(h =>
                !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy && h.NgayKetThuc >= DateTime.UtcNow));

        var hinhAnhs = p.DanhSachHinhAnh.OrderBy(h => h.ThuTuHienThi).Select(h => h.DuongDanAnh).ToList();

        return new PhongTroSummaryDto
        {
            Id = p.Id,
            MaPhong = p.MaPhong ?? p.Id,
            TieuDe = p.TieuDe,
            MoTa = p.MoTa,
            LoaiPhong = p.LoaiPhong,
            GiaThue = p.GiaThue,
            DienTich = p.DienTich,
            TienCoc = p.TienCoc,
            SucChuaToiDa = p.SucChuaToiDa,
            TangLau = p.TangLau,
            ThoiHanHopDongToiThieuThang = p.ThoiHanHopDongToiThieuThang,
            QuyDinhGioGiac = p.QuyDinhGioGiac,
            DiaChiChiTiet = p.DiaChiChiTiet,
            TenPhuong = p.KhuVuc?.TenPhuong,
            QuanHuyen = p.KhuVuc?.QuanHuyen,
            TinhThanh = p.KhuVuc?.TinhThanh,
            TruongHocId = p.TruongHocId,
            TenTruongHoc = p.TruongHoc?.TenTruong,
            TruongHocGanNhat = p.TruongHoc?.TenVietTat,
            KhoangCachTruongKm = p.KhoangCachTruongKm,
            KhoangCachDenTruongChonKm = khoangCachDenGocKm,
            KinhDo = p.KinhDo,
            ViDo = p.ViDo,
            BanDoX = p.BanDoX,
            BanDoY = p.BanDoY,
            NgayDang = ngayDangUtc,
            NgayTao = ngayTaoUtc,
            TrangThai = daChoThue ? TrangThaiPhong.DaChoThue.ToString() : p.TrangThai.ToString(),
            LuotXem = p.LuotXem,
            HinhAnhChinh = hinhAnhs.FirstOrDefault(),
            DanhSachHinhAnh = hinhAnhs,
            ChiPhi = p.ChiPhi != null ? new ChiPhiPhongDto
            {
                GiaDienKwh = p.ChiPhi.GiaDienKwh,
                GiaNuocKhoi = p.ChiPhi.GiaNuocKhoi,
                PhiInternetThang = p.ChiPhi.PhiInternetThang,
                PhiDichVuThang = p.ChiPhi.PhiDichVuThang
            } : null,
            DanhSachTienIch = p.DanhSachTienIch
                .Where(t => t.TienIch != null)
                .Select(t => new TienIchDto
                {
                    Id = t.TienIch!.Id,
                    MaTienIch = t.TienIch.MaTienIch,
                    TenTienIch = t.TienIch.TenTienIch,
                    IconName = t.TienIch.IconName
                }).ToList(),
            ChuTro = p.ChuTro != null ? new ChuTroSummaryDto
            {
                Id = p.ChuTro.Id,
                HoTen = p.ChuTro.HoTen,
                SoDienThoai = p.ChuTro.SoDienThoai,
                TenVietTat = p.ChuTro.TenVietTat,
                AnhDaiDien = p.ChuTro.AnhDaiDien
            } : null
        };
    }

    public static bool DaChoThueTheoHopDong(Domain.Entities.PhongTro p)
        => p.TrangThai == TrangThaiPhong.DaChoThue
           || (p.DanhSachHopDongThue != null && p.DanhSachHopDongThue.Any(h =>
               !h.IsDeleted && h.TrangThai == TrangThaiHopDong.DaKy && h.ChuTroDaKy));
}

// ===== Specifications dùng chung =====

/// <summary>Phòng đang có tin hiển thị, chưa xóa – nền cho các truy vấn công khai.</summary>
internal abstract class PhongTroCongKhaiSpecBase : BaseSpecification<Domain.Entities.PhongTro>
{
    protected PhongTroCongKhaiSpecBase(bool kemHopDong = true)
    {
        EnableSplitQuery();
        Where(p => !p.IsDeleted && p.DanhSachTinDang.Any(t => !t.IsDeleted && t.TrangThai == TrangThaiTinDang.DangHienThi));
        IncludeTomTat(kemHopDong);
    }

    protected void IncludeTomTat(bool kemHopDong)
    {
        Include("ChiPhi");
        Include("KhuVuc");
        Include("TruongHoc");
        Include("DanhSachHinhAnh");
        Include("DanhSachTienIch.TienIch");
        if (kemHopDong) Include("DanhSachHopDongThue");
        Include("DanhSachTinDang");
        Include("ChuTro");
    }
}

internal sealed class PhongTroMoiNhatSpec : PhongTroCongKhaiSpecBase
{
    public PhongTroMoiNhatSpec(int soLuong)
    {
        OrderByDescending(p => p.CreatedAt);
        Limit(soLuong);
    }
}

/// <summary>Phòng theo Id hoặc MaPhong, chưa xóa, kèm đầy đủ thông tin chi tiết.</summary>
internal sealed class PhongTroChiTietSpec : BaseSpecification<Domain.Entities.PhongTro>
{
    public PhongTroChiTietSpec(string idHoacMa, bool theoMaPhong, bool tracking)
    {
        EnableSplitQuery();
        Include("ChiPhi");
        Include("KhuVuc");
        Include("TruongHoc");
        Include("ChuTro");
        Include("DanhSachHinhAnh");
        Include("DanhSachTinDang");
        Include("DanhSachHopDongThue");
        Include("DanhSachTienIch.TienIch");

        if (theoMaPhong) Where(p => p.MaPhong == idHoacMa && !p.IsDeleted);
        else Where(p => p.Id == idHoacMa && !p.IsDeleted);

        if (tracking) EnableTracking();
    }
}
