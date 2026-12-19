using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.SinhVien;

internal static class SinhVienCommon
{
    public static string LaySinhVienId(ICurrentUserService currentUser)
    {
        if (string.IsNullOrEmpty(currentUser.UserId))
            throw new UnauthorizedException("Phiên đăng nhập không hợp lệ.");
        return currentUser.UserId;
    }

    public static DateTime GetVietnamNow() => DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7), DateTimeKind.Unspecified);

    public static DateTime GetVietnamToday() => GetVietnamNow().Date;

    public static bool TryParseCalendarDate(string? raw, out DateTime parsedDate)
    {
        parsedDate = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var s = raw.Trim();
        if (s.Length >= 10 && s[4] == '-' && s[7] == '-')
        {
            var datePart = s.Substring(0, 10);
            if (DateTime.TryParseExact(datePart, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var isoDate))
            {
                parsedDate = DateTime.SpecifyKind(isoDate.Date, DateTimeKind.Unspecified);
                return true;
            }
        }

        string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "yyyy/MM/dd" };
        if (DateTime.TryParseExact(s, formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var exact))
        {
            parsedDate = DateTime.SpecifyKind(exact.Date, DateTimeKind.Unspecified);
            return true;
        }

        if (DateTime.TryParse(s, new System.Globalization.CultureInfo("vi-VN"), System.Globalization.DateTimeStyles.None, out var vi))
        {
            parsedDate = DateTime.SpecifyKind(vi.Date, DateTimeKind.Unspecified);
            return true;
        }

        return false;
    }

    public static HopDongThueChiTietDto MapToHopDongDto(HopDongThue h)
    {
        var meta = HopDongMetaSerializer.Parse(h.ThanhLyMetadataJson, h.DuongDanFilePdf);
        bool b1 = !string.IsNullOrWhiteSpace(h.SoCCCD) && !string.IsNullOrWhiteSpace(h.HoTenKhaiBao);
        bool b2 = h.DaKySo;
        bool b3 = h.BienBanBanGiao != null && h.BienBanBanGiao.SinhVienDaKyXacNhan;
        int soBuoc = (b1 ? 1 : 0) + (b2 ? 1 : 0) + (b3 ? 1 : 0);

        var dto = new HopDongThueChiTietDto
        {
            Id = h.Id,
            MaHopDong = h.MaHopDong,
            PhongTroId = h.PhongTroId,
            MaPhong = h.PhongTro?.MaPhong ?? h.PhongTroId,
            DienTich = h.PhongTro?.DienTich ?? 0,
            TieuDePhong = h.PhongTro?.TieuDe ?? "Phòng trọ",
            DiaChiPhong = h.PhongTro?.DiaChiChiTiet,
            HinhAnhPhong = h.PhongTro?.DanhSachHinhAnh?.FirstOrDefault(x => x.LaAnhChinh)?.DuongDanAnh
                ?? h.PhongTro?.DanhSachHinhAnh?.FirstOrDefault()?.DuongDanAnh,
            ChuTroId = h.ChuTroId,
            HoTenChuTro = h.ChuTro?.HoTen ?? "Chủ trọ",
            SoDienThoaiChuTro = h.ChuTro?.SoDienThoai,
            EmailChuTro = h.ChuTro?.Email,
            PhiInternetThang = h.PhongTro?.ChiPhi?.PhiInternetThang,
            PhiDichVuThang = h.PhongTro?.ChiPhi?.PhiDichVuThang,
            QuyDinhGioGiac = h.PhongTro?.QuyDinhGioGiac,
            NgayBatDau = h.NgayBatDau,
            NgayKetThuc = h.NgayKetThuc,
            GiaThueThang = h.GiaThueThang,
            TienDatCoc = h.TienDatCoc,
            TrangThai = h.TrangThai.ToString(),
            DaKySo = h.DaKySo,
            ChuTroDaKy = h.ChuTroDaKy,
            NgayKy = h.NgayKy,
            DuongDanFilePdf = HopDongMetaSerializer.GetPurePdfPath(h.DuongDanFilePdf),
            DonGiaDienThoaThuan = h.DonGiaDienThoaThuan,
            DonGiaNuocThoaThuan = h.DonGiaNuocThoaThuan,
            NgayDongTienHangThang = h.NgayDongTienHangThang,
            HoTenKhaiBao = h.HoTenKhaiBao,
            SoCCCD = h.SoCCCD,
            NgaySinh = h.NgaySinh,
            GioiTinh = h.GioiTinh,
            HoKhauThuongTru = h.HoKhauThuongTru,
            TenTruong = h.TenTruong,
            LopKhoa = h.LopKhoa,
            MaSoSinhVien = h.MaSoSinhVien,
            NguoiLienHeKhanCap = h.NguoiLienHeKhanCap,
            SdtPhuHuynh = h.SdtPhuHuynh,
            CreatedAt = h.CreatedAt,
            AnhCccdMatTruocUrl = h.AnhCccdMatTruocUrl,
            AnhCccdMatSauUrl = h.AnhCccdMatSauUrl,
            AnhTheSinhVienUrl = h.AnhTheSinhVienUrl,
            SoBuocDaHoanThanh = soBuoc,
            YeuCauTraPhong = meta.YeuCauTraPhong,
            BienBanThanhLy = meta.BienBanThanhLy,
            YeuCauGiaHan = meta.YeuCauGiaHan,
            ThongTinGiaHan = meta.ThongTinGiaHan,

            YeuCauNiemPhongBlockchain = h.YeuCauNiemPhongBlockchain,
            NgayYeuCauNiemPhong = h.NgayYeuCauNiemPhong,
            AdminDaDuyetNiemPhong = h.AdminDaDuyetNiemPhong,
            NgayAdminDuyetNiemPhong = h.NgayAdminDuyetNiemPhong,
            DaNiemPhongBlockchain = h.DaNiemPhongBlockchain,
            BlockchainTxHash = h.BlockchainTxHash,
            BlockchainDataHash = h.BlockchainDataHash,
            BlockchainBlockNumber = h.BlockchainBlockNumber,
            BlockchainTimestamp = h.BlockchainTimestamp,
            BlockchainNetwork = h.BlockchainNetwork,
            BlockchainSigner = h.BlockchainSigner,
            TepPdfTenGoc = h.TepPdfTenGoc,
            TepPdfDungLuong = h.TepPdfDungLuong
        };

        if (h.BienBanBanGiao != null)
        {
            dto.BienBanBanGiao = ThietBiBanGiaoSerializer.ToBienBanDto(h.BienBanBanGiao);
        }

        return dto;
    }

    public static PhanAnhSuCoDto MapToPhanAnhDto(PhanAnhSuCo p)
    {
        return new PhanAnhSuCoDto
        {
            Id = p.Id,
            MaPhieu = p.MaPhieu,
            PhongTroId = p.PhongTroId,
            TieuDePhong = p.PhongTro?.TieuDe ?? "Phòng trọ",
            DiaChiPhong = p.PhongTro?.DiaChiChiTiet,
            SinhVienId = p.SinhVienId,
            HoTenSinhVien = p.SinhVien?.HoTen ?? "Sinh viên",
            SoDienThoaiSinhVien = p.SinhVien?.SoDienThoai,
            ChuTroId = p.PhongTro?.ChuTroId,
            HoTenChuTro = p.PhongTro?.ChuTro?.HoTen ?? "Chủ trọ",
            SoDienThoaiChuTro = p.PhongTro?.ChuTro?.SoDienThoai,
            NoiTiepNhan = p.NoiTiepNhan,
            PhanLoai = p.PhanLoai,
            MucDo = p.MucDo.ToString(),
            TieuDe = p.TieuDe,
            MoTa = p.MoTa,
            AnhDinhKemUrl = p.AnhDinhKemUrl,
            TrangThai = p.TrangThai.ToString(),
            DanhGiaHaiLongSao = p.DanhGiaHaiLongSao,
            PhanHoiGiaiQuyet = p.PhanHoiGiaiQuyet,
            ThoiGianTuDongXoa = p.ThoiGianTuDongXoa.HasValue ? DateTime.SpecifyKind(p.ThoiGianTuDongXoa.Value, DateTimeKind.Utc) : null,
            SoGiayConLai = p.ThoiGianTuDongXoa.HasValue ? Math.Max(0, (DateTime.SpecifyKind(p.ThoiGianTuDongXoa.Value, DateTimeKind.Utc) - DateTime.UtcNow).TotalSeconds) : null,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            DanhSachBinhLuan = p.DanhSachBinhLuan != null
                ? p.DanhSachBinhLuan
                    .OrderBy(b => b.CreatedAt)
                    .Select(b => new BinhLuanPhanAnhDto
                    {
                        Id = b.Id,
                        NguoiGuiId = b.NguoiGuiId,
                        HoTenNguoiGui = b.NguoiGui?.HoTen ?? "Người dùng",
                        VaiTroNguoiGui = b.NguoiGui?.VaiTro.ToString() ?? "SinhVien",
                        AnhDaiDien = b.NguoiGui?.AnhDaiDien,
                        NoiDung = b.NoiDung,
                        AnhDinhKemUrl = b.AnhDinhKemUrl,
                        CreatedAt = b.CreatedAt
                    }).ToList()
                : new List<BinhLuanPhanAnhDto>()
        };
    }

    public static async Task KiemTraVaXoaTinNhanHetHan24hAsync(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<BinhLuanPhanAnh> binhLuanRepo,
        IUnitOfWork uow,
        CancellationToken ct = default)
    {
        var nowUtc = DateTime.UtcNow;
        var expiredTickets = await phanAnhRepo.ListAsync(new PhanAnhHetHan24hSpec(nowUtc), ct);

        if (expiredTickets.Count > 0)
        {
            foreach (var t in expiredTickets)
            {
                if (t.DanhSachBinhLuan != null && t.DanhSachBinhLuan.Count > 0)
                {
                    binhLuanRepo.DeleteRange(t.DanhSachBinhLuan);
                }
                t.IsDeleted = true;
                t.UpdatedAt = nowUtc;
                phanAnhRepo.Update(t);
            }
            await uow.SaveChangesAsync(ct);
        }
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

