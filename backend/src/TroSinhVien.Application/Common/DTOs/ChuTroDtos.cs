using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Application.Common.DTOs;

#region 1. DTOs Bảng điều khiển (Dashboard)
public class BieuDoDoanhThuItemDto
{
    public string ThangNam { get; set; } = string.Empty; // "T05/26", "T06/26"...
    public decimal DoanhThu { get; set; }
    public int LuotXem { get; set; }
    public int SoYeuCau { get; set; }
}

public class ChuTroDashboardDto
{
    public int TongSoPhong { get; set; }
    public int SoPhongTrong { get; set; }
    public int SoPhongDaThue { get; set; }
    public int SoPhongDangSuaChua { get; set; }
    public double TyLeLapDayPhanTram { get; set; }
    public decimal DoanhThuUocTinhThang { get; set; }
    public decimal DoanhThuTiemNang { get; set; }
    public int SoTinDangHienThi { get; set; }
    public int SoTinDangChoDuyet { get; set; }
    public int SoTinSapHetHan { get; set; }
    public int SoYeuCauMoi { get; set; }
    public List<YeuCauLienHeChuTroDto> DanhSachYeuCauMoiNhat { get; set; } = new();
    public List<PhongTroChuTroSummaryDto> DanhSachPhongGanDay { get; set; } = new();
    public List<BieuDoDoanhThuItemDto> BieuDo6Thang { get; set; } = new();
}
#endregion

#region 2. DTOs Danh sách & Chi tiết phòng trọ
public class HinhAnhPhongDto
{
    public string? Id { get; set; }
    public string DuongDanAnh { get; set; } = string.Empty;
    public bool LaAnhChinh { get; set; }
    public int ThuTuHienThi { get; set; }
}

public class PhongTroChuTroSummaryDto
{
    public string Id { get; set; } = string.Empty;
    public string MaPhong { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string LoaiPhong { get; set; } = string.Empty;
    public decimal GiaThue { get; set; }
    public double DienTich { get; set; }
    public string? DiaChiChiTiet { get; set; }
    public string? TenPhuong { get; set; }
    public string? QuanHuyen { get; set; }
    public TrangThaiPhong TrangThaiPhong { get; set; }
    public TrangThaiTinDang? TrangThaiTinDang { get; set; }
    public int LuotXem { get; set; }
    public string? HinhAnhChinh { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgayHetHanTin { get; set; }
}

public class ChiTietPhongTroChuTroDto
{
    // Nhóm 1: Cơ bản
    public string Id { get; set; } = string.Empty;
    public string MaPhong { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string LoaiPhong { get; set; } = string.Empty;
    public int SucChuaToiDa { get; set; }
    public int? TangLau { get; set; }

    // Nhóm 2: Giá & Chi phí
    public decimal GiaThue { get; set; }
    public double DienTich { get; set; }
    public decimal TienCoc { get; set; }
    public decimal GiaDienKwh { get; set; }
    public decimal GiaNuocKhoi { get; set; }
    public decimal PhiInternetThang { get; set; }
    public decimal PhiDichVuThang { get; set; }

    // Nhóm 3: Địa chỉ & Vị trí
    public string? KhuVucId { get; set; }
    public string? TenPhuong { get; set; }
    public string? QuanHuyen { get; set; }
    public string? TinhThanh { get; set; }
    public string? DiaChiChiTiet { get; set; }
    public string? TruongHocId { get; set; }
    public string? TenTruongHoc { get; set; }
    public double? KhoangCachTruongKm { get; set; }
    public double? KinhDo { get; set; }
    public double? ViDo { get; set; }
    public double? BanDoX { get; set; }
    public double? BanDoY { get; set; }

    // Nhóm 4: Tiện ích
    public List<string> DanhSachTienIchIds { get; set; } = new();
    public List<TienIchDto> DanhSachTienIch { get; set; } = new();

    // Nhóm 5: Album ảnh
    public List<HinhAnhPhongDto> DanhSachHinhAnh { get; set; } = new();

    // Nhóm 6: Quy định & Hợp đồng
    public string? MoTa { get; set; }
    public int ThoiHanHopDongToiThieuThang { get; set; }
    public string? QuyDinhGioGiac { get; set; }

    // Nhóm 7: Tình trạng & Tin đăng
    public TrangThaiPhong TrangThaiPhong { get; set; }
    public TrangThaiTinDang? TrangThaiTinDang { get; set; }
    public DateTime? NgayDang { get; set; }
    public DateTime? NgayHetHan { get; set; }
    public int SoNgayHienThi { get; set; } = 30;
    public string? LyDoTuChoi { get; set; }
    public string? GhiChuHuongDanSuaDoi { get; set; }
}
#endregion

#region 3. DTOs Tạo & Cập nhật phòng trọ (7 nhóm thông tin)
public class TaoPhongTroRequest
{
    // Nhóm 1: Cơ bản
    public string? Id { get; set; }
    public string? MaPhong { get; set; }

    [Required(ErrorMessage = "Tiêu đề phòng trọ là bắt buộc")]
    [MaxLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]
    public string TieuDe { get; set; } = string.Empty;

    public string LoaiPhong { get; set; } = "Phòng trọ";
    public int SucChuaToiDa { get; set; } = 2;
    public int? TangLau { get; set; } = 1;

    // Nhóm 2: Giá & Chi phí
    [Range(100000, 50000000, ErrorMessage = "Giá thuê phải từ 100.000 đến 50.000.000 VND")]
    public decimal GiaThue { get; set; }

    [Range(5, 200, ErrorMessage = "Diện tích phải từ 5 đến 200 m²")]
    public double DienTich { get; set; }

    public decimal TienCoc { get; set; } = 0;
    public decimal? GiaDienKwh { get; set; }
    public decimal? GiaNuocKhoi { get; set; }
    public decimal? PhiInternetThang { get; set; }
    public decimal? PhiDichVuThang { get; set; }

    // Nhóm 3: Địa chỉ & Vị trí
    public string? KhuVucId { get; set; }
    public string? TenPhuong { get; set; }
    public string? QuanHuyen { get; set; }
    public string? TinhThanh { get; set; }

    [Required(ErrorMessage = "Địa chỉ chi tiết là bắt buộc")]
    [MaxLength(250, ErrorMessage = "Địa chỉ chi tiết tối đa 250 ký tự")]
    public string DiaChiChiTiet { get; set; } = string.Empty;

    public string? TruongHocId { get; set; }
    public double? KhoangCachTruongKm { get; set; }
    public double? KinhDo { get; set; }
    public double? ViDo { get; set; }
    public double? BanDoX { get; set; }
    public double? BanDoY { get; set; }

    // Nhóm 4: Tiện ích
    public List<string> TienIchIds { get; set; } = new();
    public List<string>? DanhSachTienIchIds { get; set; }

    // Nhóm 5: Album ảnh
    public List<string> DanhSachHinhAnh { get; set; } = new();

    // Nhóm 6: Quy định & Hợp đồng
    public string? MoTa { get; set; }
    public int ThoiHanHopDongToiThieuThang { get; set; } = 6;
    public string? QuyDinhGioGiac { get; set; }

    // Nhóm 7: Tình trạng & Tin đăng
    public TrangThaiPhong TrangThaiPhong { get; set; } = TrangThaiPhong.ConPhong;
    public bool GuiDuyetNgay { get; set; } = true;
    public int SoNgayHienThi { get; set; } = 30;
}

public class CapNhatPhongTroRequest : TaoPhongTroRequest
{
}

public class DoiTrangThaiPhongRequest
{
    [Required]
    public TrangThaiPhong TrangThaiPhong { get; set; }
}
#endregion

#region 4. DTOs Quản lý Tin đăng & Yêu cầu liên hệ
public class TinDangChuTroDto
{
    public string Id { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string? MaPhong { get; set; }
    public string TieuDePhong { get; set; } = string.Empty;
    public decimal GiaThue { get; set; }
    public double DienTich { get; set; }
    public string? TenPhuong { get; set; }
    public string? DiaChiPhong { get; set; }
    public string? HinhAnhChinh { get; set; }
    public int LuotXem { get; set; }
    public TrangThaiTinDang TrangThai { get; set; }
    public TrangThaiPhong? TrangThaiPhong { get; set; }
    public DateTime? NgayDang { get; set; }
    public DateTime? NgayHetHan { get; set; }
    public int SoNgayHienThi { get; set; } = 30;
    public int SoNgayConLai { get; set; }
    public bool DaDuocDuyet { get; set; }
    public string? LyDoTuChoi { get; set; }
    public string? GhiChuHuongDanSuaDoi { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class GiaHanTinDangRequest
{
    [Range(7, 180, ErrorMessage = "Thời gian gia hạn từ 7 đến 180 ngày")]
    public int SoNgayGiaHan { get; set; } = 30;
}

public class DoiTrangThaiTinDangRequest
{
    public TrangThaiTinDang TrangThai { get; set; }
    public TrangThaiTinDang? TrangThaiMoi { get; set; }
}

public class YeuCauLienHeChuTroDto
{
    public string Id { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string? MaPhong { get; set; }
    public string TieuDePhong { get; set; } = string.Empty;
    public string? HinhAnhPhong { get; set; }
    public string HoTenNguoiLienHe { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? TruongHoacNgheNghiep { get; set; }
    public string? KhungGioLienHe { get; set; }
    public DateTime? NgayDuKienDonVao { get; set; }
    public int SoNguoiO { get; set; }
    public string? LoiNhan { get; set; }
    public TrangThaiLienHe TrangThai { get; set; }
    public DateTime? ThoiGianHenChinhThuc { get; set; }
    public bool ChuTroDaXacNhanLich { get; set; }
    public bool SinhVienDaXacNhanLich { get; set; }
    public DateTime? ThoiGianSinhVienXacNhan { get; set; }
    public bool CaHaiDaXacNhan => ChuTroDaXacNhanLich && SinhVienDaXacNhanLich;
    public string? GhiChuNoiBoChuTro { get; set; }
    public DateTime NgayGui { get; set; }
}

public class CapNhatYeuCauLienHeRequest
{
    public TrangThaiLienHe? TrangThai { get; set; }
    public DateTime? ThoiGianHenChinhThuc { get; set; }
    public bool? ChuTroDaXacNhanLich { get; set; }
    public string? GhiChuNoiBoChuTro { get; set; }
    public string? GhiChuNoiBo { set { if (value != null) GhiChuNoiBoChuTro = value; } }
}
#endregion

#region 6. DTOs Quản lý Hợp đồng & Thanh lý trả phòng
public class HopDongChuTroListItemDto
{
    public string Id { get; set; } = string.Empty;
    public string MaHopDong { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string? MaPhong { get; set; }
    public string TieuDePhong { get; set; } = string.Empty;
    public string SinhVienId { get; set; } = string.Empty;
    public string HoTenSinhVien { get; set; } = string.Empty;
    public string? SoDienThoaiSinhVien { get; set; }
    public string? EmailSinhVien { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public decimal GiaThueThang { get; set; }
    public decimal TienDatCoc { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public bool DaKySo { get; set; }
    public bool ChuTroDaKy { get; set; }
    public bool DaKhaiBaoCt01 { get; set; }
    public bool SinhVienDaKyBanGiao { get; set; }
    public bool ChuTroDaKyBanGiao { get; set; }
    public int SoBuocSinhVienHoanThanh { get; set; }
    public bool CoYeuCauTraPhong { get; set; }
    public ThongTinYeuCauTraPhongDto? YeuCauTraPhong { get; set; }
    public ThongTinThanhLyDto? BienBanThanhLy { get; set; }
    public bool CoYeuCauGiaHan { get; set; }
    public ThongTinYeuCauGiaHanDto? YeuCauGiaHan { get; set; }
    public ThongTinGiaHanKeThuaDto? ThongTinGiaHan { get; set; }
    public DateTime? NgayKy { get; set; }
    public DateTime CreatedAt { get; set; }

    // Quản lý quy trình duyệt & Niêm phong Blockchain (Chống spam cạn ví)
    public bool YeuCauNiemPhongBlockchain { get; set; }
    public DateTime? NgayYeuCauNiemPhong { get; set; }
    public bool AdminDaDuyetNiemPhong { get; set; }
    public DateTime? NgayAdminDuyetNiemPhong { get; set; }
    public bool DaNiemPhongBlockchain { get; set; }
    public string? BlockchainTxHash { get; set; }
    public string? BlockchainDataHash { get; set; }
    public int? BlockchainBlockNumber { get; set; }
    public DateTime? BlockchainTimestamp { get; set; }
    public string? BlockchainNetwork { get; set; }
    public string? BlockchainSigner { get; set; }
    public string? DuongDanFilePdf { get; set; }
    public string? TepPdfTenGoc { get; set; }
    public long? TepPdfDungLuong { get; set; }
}

public class HopDongChuTroChiTietDto : HopDongChuTroListItemDto
{
    public string? DiaChiPhong { get; set; }
    public double DienTich { get; set; }
    public string? HoTenChuTro { get; set; }
    public string? SoDienThoaiChuTro { get; set; }
    public string? EmailChuTro { get; set; }
    public decimal? DonGiaDienThoaThuan { get; set; }
    public decimal? DonGiaNuocThoaThuan { get; set; }
    public decimal? PhiInternetThang { get; set; }
    public decimal? PhiDichVuThang { get; set; }
    public string? QuyDinhGioGiac { get; set; }
    public int? NgayDongTienHangThang { get; set; }

    // Hồ sơ tạm trú CT01
    public string? HoTenKhaiBao { get; set; }
    public string? SoCCCD { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string? HoKhauThuongTru { get; set; }
    public string? TenTruong { get; set; }
    public string? LopKhoa { get; set; }
    public string? MaSoSinhVien { get; set; }
    public string? NguoiLienHeKhanCap { get; set; }
    public string? SdtPhuHuynh { get; set; }
    public string? AnhCccdMatTruocUrl { get; set; }
    public string? AnhCccdMatSauUrl { get; set; }
    public string? AnhTheSinhVienUrl { get; set; }

    // Biên bản bàn giao
    public BienBanBanGiaoChiTietDto? BienBanBanGiao { get; set; }
}

public class ThanhLyTraPhongDto
{
    public double ChiSoDienCuoi { get; set; }
    public double ChiSoNuocCuoi { get; set; }
    public decimal? TienDienPhatSinh { get; set; }
    public decimal? TienNuocPhatSinh { get; set; }
    public decimal? PhiKhauTruKhac { get; set; }
    public string? LyDoKhauTru { get; set; }
    public decimal? TienCocHoanLai { get; set; }
    public string? GhiChuThanhLy { get; set; }
    public string TrangThaiPhongMoi { get; set; } = "ConPhong"; // "ConPhong" hoặc "DangSuaChua"
}

public class ThietBiBanGiaoItemDto
{
    public string Ten { get; set; } = string.Empty;
    public string? TinhTrang { get; set; } = "Hoạt động tốt";
    public bool Dat { get; set; } = true;
}

/// <summary>
/// Chuẩn hóa JSON danh mục thiết bị bàn giao về định dạng camelCase thống nhất (tương thích dữ liệu cũ PascalCase).
/// </summary>
public static class ThietBiBanGiaoSerializer
{
    public const string DefaultJson =
        "[{\"ten\":\"Chìa khóa phòng & thẻ cổng\",\"tinhTrang\":\"Đủ bộ, hoạt động tốt\",\"dat\":true}," +
        "{\"ten\":\"Hệ thống đèn chiếu sáng & ổ cắm\",\"tinhTrang\":\"Hoạt động bình thường\",\"dat\":true}," +
        "{\"ten\":\"Quạt / Máy điều hòa\",\"tinhTrang\":\"Hoạt động tốt\",\"dat\":true}," +
        "{\"ten\":\"Thiết bị vệ sinh, vòi sen, lavabo\",\"tinhTrang\":\"Không rò rỉ, sạch sẽ\",\"dat\":true}," +
        "{\"ten\":\"Cửa chính, cửa sổ & chốt khóa\",\"tinhTrang\":\"Chắc chắn, an toàn\",\"dat\":true}," +
        "{\"ten\":\"Tường, trần, nền gạch\",\"tinhTrang\":\"Nguyên vẹn\",\"dat\":true}]";

    private static readonly JsonSerializerOptions CamelOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static string NormalizeFromItems(IEnumerable<ThietBiBanGiaoItemDto> items)
    {
        var clean = items
            .Where(x => !string.IsNullOrWhiteSpace(x.Ten))
            .Select(x => new ThietBiBanGiaoItemDto
            {
                Ten = x.Ten.Trim(),
                TinhTrang = x.TinhTrang?.Trim() ?? string.Empty,
                Dat = x.Dat
            })
            .ToList();
        return JsonSerializer.Serialize(clean, CamelOpts);
    }

    public static string? NormalizeJson(string? rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson)) return rawJson;
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return rawJson;

            var list = new List<ThietBiBanGiaoItemDto>();
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                if (el.ValueKind != JsonValueKind.Object) continue;
                var ten = ReadString(el, "ten", "Ten", "name", "Name");
                var tinhTrang = ReadString(el, "tinhTrang", "TinhTrang", "note", "Note");
                var dat = ReadBool(el, true, "dat", "Dat");
                list.Add(new ThietBiBanGiaoItemDto { Ten = ten, TinhTrang = tinhTrang, Dat = dat });
            }

            return JsonSerializer.Serialize(list, CamelOpts);
        }
        catch
        {
            return rawJson;
        }
    }

    public static BienBanBanGiaoChiTietDto ToBienBanDto(BienBanBanGiao bb) => new()
    {
        Id = bb.Id,
        HopDongThueId = bb.HopDongThueId,
        ChiSoDienBanDau = bb.ChiSoDienBanDau,
        ChiSoNuocBanDau = bb.ChiSoNuocBanDau,
        DanhSachThietBiJson = NormalizeJson(bb.DanhSachThietBiJson),
        HinhAnhBanGiaoJson = bb.HinhAnhBanGiaoJson,
        GhiChuHienTrang = bb.GhiChuHienTrang,
        SinhVienDaKyXacNhan = bb.SinhVienDaKyXacNhan,
        ChuTroDaKyXacNhan = bb.ChuTroDaKyXacNhan,
        NgayKyXacNhan = bb.NgayKyXacNhan
    };

    private static string ReadString(JsonElement el, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (el.TryGetProperty(k, out var val) && val.ValueKind == JsonValueKind.String)
                return val.GetString()?.Trim() ?? string.Empty;
        }
        return string.Empty;
    }

    private static bool ReadBool(JsonElement el, bool fallback, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (el.TryGetProperty(k, out var val))
            {
                if (val.ValueKind == JsonValueKind.True) return true;
                if (val.ValueKind == JsonValueKind.False) return false;
            }
        }
        return fallback;
    }
}

public class CapNhatThietBiBanGiaoRequest
{
    public List<ThietBiBanGiaoItemDto>? DanhSachThietBi { get; set; }
    public string? DanhSachThietBiJson { get; set; }
}

public class TaoHopDongChuTroRequest
{
    public string PhongTroId { get; set; } = string.Empty;
    public string? SinhVienId { get; set; }
    public string? YeuCauLienHeId { get; set; }
    public decimal? GiaThueThang { get; set; }
    public decimal? TienDatCoc { get; set; }
    public int? ThoiHanThang { get; set; }
    public string? NgayBatDau { get; set; }
    public string? NgayKetThuc { get; set; }
    public int? NgayDongTienHangThang { get; set; }
    public List<ThietBiBanGiaoItemDto>? DanhSachThietBi { get; set; }
    public string? DanhSachThietBiJson { get; set; }
}

public class PhongDangChoThueDto
{
    public string PhongTroId { get; set; } = string.Empty;
    public string TieuDePhong { get; set; } = string.Empty;
    public string LoaiPhong { get; set; } = "Phòng trọ";
    public string? DiaChiPhong { get; set; }
    public string? TenPhuong { get; set; }
    public string? HinhAnhPhong { get; set; }
    public double DienTich { get; set; }

    public string HopDongId { get; set; } = string.Empty;
    public string MaHopDong { get; set; } = string.Empty;
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public int SoNgayConLai { get; set; }
    public decimal GiaThueThang { get; set; }
    public decimal TienDatCoc { get; set; }
    public decimal DonGiaDien { get; set; }
    public decimal DonGiaNuoc { get; set; }
    public int NgayDongTienHangThang { get; set; } = 5;

    public string SinhVienId { get; set; } = string.Empty;
    public string HoTenSinhVien { get; set; } = string.Empty;
    public string? HoTenNguoiThue => HoTenSinhVien;
    public string? SoDienThoaiSinhVien { get; set; }
    public string? SoDienThoaiNguoiThue => SoDienThoaiSinhVien;
    public string? EmailSinhVien { get; set; }
    public string? SoCCCD { get; set; }
    public string? TenTruong { get; set; }
    public string? MaSoSinhVien { get; set; }
    public bool DaKhaiBaoCt01 { get; set; }

    public double ChiSoDienBanDau { get; set; }
    public double ChiSoNuocBanDau { get; set; }

    public bool CoYeuCauTraPhong { get; set; }
    public ThongTinYeuCauTraPhongDto? YeuCauTraPhong { get; set; }
    public bool CoYeuCauGiaHan { get; set; }
    public ThongTinYeuCauGiaHanDto? YeuCauGiaHan { get; set; }
    public ThongTinGiaHanKeThuaDto? ThongTinGiaHan { get; set; }

    public int SoPhanAnhChuaXuLy { get; set; }
    public int TongSoPhanAnh { get; set; }
    public string? PhanAnhMoiNhatId { get; set; }

    // Blockchain & Tệp PDF bảo chứng
    public bool DaNiemPhongBlockchain { get; set; }
    public string? BlockchainTxHash { get; set; }
    public string? BlockchainDataHash { get; set; }
    public int? BlockchainBlockNumber { get; set; }
    public DateTime? BlockchainTimestamp { get; set; }
    public string? DuongDanFilePdf { get; set; }
    public string? TepPdfTenGoc { get; set; }
}

public class GiaHanHopDongChuTroDto
{
    public bool ChapNhan { get; set; } = true;
    public int? SoThangGiaHan { get; set; }
    public string? NgayKetThucMoi { get; set; }
    public decimal? GiaThueMoi { get; set; }
    public string? GhiChu { get; set; }
}

public class CapNhatTrangThaiPhanAnhChuTroDto
{
    public string TrangThai { get; set; } = "DangXuLy"; // Moi, DangXuLy, DaGiaiQuyet
    public string? PhanHoiGiaiQuyet { get; set; }
}
#endregion

#region 7. DTOs Thống kê chuyên sâu (landlord-stats)
public class ThongKeChiTietChuTroDto
{
    public string KyBaoCao { get; set; } = "thang"; // thang, quy, nam
    public string NhanKyBaoCao { get; set; } = string.Empty; // "Tháng 11/2026", "Quý 4/2026", "Năm 2026"
    public int TongSoPhong { get; set; }
    public int SoPhongDaThue { get; set; }
    public int SoPhongTrong { get; set; }
    public int SoPhongDangSuaChua { get; set; }
    public double TyLeLapDayPhanTram { get; set; }

    public decimal DoanhThuDuKienKy { get; set; }
    public decimal DoanhThuKyTruoc { get; set; }
    public double PhanTramTangTruong { get; set; }
    public bool CoSoLieuKyTruoc { get; set; }

    public decimal DoanhThuTiemNangKy { get; set; }
    public decimal DoanhThuHoaDonDaThu { get; set; }
    public decimal DoanhThuHoaDonChuaThu { get; set; }

    public List<BieuDoDoanhThuItemDto> BieuDoDoanhThu { get; set; } = new();
    public List<ThongKeHieuQuaPhongItemDto> DanhSachHieuQuaPhong { get; set; } = new();
}

public class ThongKeHieuQuaPhongItemDto
{
    public string Id { get; set; } = string.Empty;
    public string MaPhong { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string? TenPhuong { get; set; }
    public decimal GiaThue { get; set; }
    public TrangThaiPhong TrangThaiPhong { get; set; }
    public int LuotXem { get; set; }
    public int SoYeuCauLienHe { get; set; }
    public string? TenNguoiThueHienTai { get; set; }
    public decimal DoanhThuTrongKy { get; set; }
}

public class DongNhapPhongExcelDto
{
    public int SoDong { get; set; }
    public string MaPhong { get; set; } = string.Empty;
    public bool TuDongSinhMa { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string LoaiPhong { get; set; } = "Phòng trọ";
    public decimal GiaThue { get; set; }
    public double DienTich { get; set; }
    public decimal TienCoc { get; set; }
    public decimal GiaDienKwh { get; set; }
    public decimal GiaNuocKhoi { get; set; }
    public decimal PhiInternetThang { get; set; }
    public decimal PhiDichVuThang { get; set; }
    public string? TenPhuong { get; set; }
    public string? QuanHuyen { get; set; }
    public string DiaChiChiTiet { get; set; } = string.Empty;
    public string? TenTruongGanNhat { get; set; }
    public string? TienIchChuoi { get; set; }
    public int SucChuaToiDa { get; set; } = 2;
    public int TangLau { get; set; } = 1;
    public string? MoTa { get; set; }
    public string TinhTrangPhong { get; set; } = "Còn phòng";
    public bool HopLe { get; set; }
    public List<string> DanhSachLoi { get; set; } = new();
}

public class KetQuaKiemTraExcelDto
{
    public string TenTep { get; set; } = string.Empty;
    public int TongSoDong { get; set; }
    public int SoDongHopLe { get; set; }
    public int SoDongLoi { get; set; }
    public List<DongNhapPhongExcelDto> DanhSachDong { get; set; } = new();
}

public class XacNhanNhapExcelRequest
{
    public List<DongNhapPhongExcelDto> DanhSachDong { get; set; } = new();
}

public class KetQuaNhapExcelDto
{
    public int SoPhongDaTao { get; set; }
    public int SoDongBoQua { get; set; }
    public List<string> DanhSachMaPhongMoi { get; set; } = new();
    public string ThongBao { get; set; } = string.Empty;
}
#endregion


