using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Application.Common.DTOs;

#region SinhVien Dashboard DTOs

public class SinhVienDashboardDto
{
    public bool CoHopDongHienTai { get; set; }
    public HopDongThueChiTietDto? HopDongHienTai { get; set; }
    public List<HopDongThueChiTietDto> DanhSachHopDongLuuTru { get; set; } = new();
    public TienDoThuTucDto TienDoThuTuc { get; set; } = new();
    public SinhVienThongKeDto ThongKe { get; set; } = new();
    public List<ViecCanLamDto> DanhSachViecCanLam { get; set; } = new();
    public List<BangTinXomTroDto> BangTinXomTro { get; set; } = new();
    public List<PhongTroYeuThichItemDto> PhongDaLuuGanDay { get; set; } = new();
}

public class TienDoThuTucDto
{
    public int TongSoBuoc { get; set; } = 3;
    public int SoBuocDaHoanThanh { get; set; }
    public int PhanTramHoanThanh => TongSoBuoc > 0 ? (int)Math.Round((double)SoBuocDaHoanThanh / TongSoBuoc * 100) : 0;
    public bool HoSoCt01HoanThanh { get; set; }
    public bool HopDongDaKy { get; set; }
    public bool BienBanBanGiaoDaKy { get; set; }
}

public class SinhVienThongKeDto
{
    public int SoThuTucHoanThanh { get; set; }
    public int SoPhanAnhDangXuLy { get; set; }
    public int SoPhanAnhDaGiaiQuyet { get; set; }
    public int SoLichHenSapToi { get; set; }
    public int SoPhongDaLuu { get; set; }
}

public class ViecCanLamDto
{
    public string Id { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string MoTa { get; set; } = string.Empty;
    public string MucDoUuTien { get; set; } = "TrungBinh"; // Cao, TrungBinh, Thap
    public string LoaiViec { get; set; } = string.Empty; // CT01, KyHopDong, BanGiao, PhanAnh, TraPhong
    public bool DaHoanThanh { get; set; }
    public string LoaiUuTien => MucDoUuTien == "Cao" ? "accent" : "warning";
    public string TabTarget => LoaiViec == "PhanAnh" ? "reports" : (LoaiViec == "TraPhong" ? "overview" : "procedures");
}

public class BangTinXomTroDto
{
    public string Id { get; set; } = string.Empty;
    public string NguoiGui { get; set; } = "Chủ trọ";
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? HinhAnh { get; set; }
    public DateTime NgayDang { get; set; }
    public string LoaiThongBao { get; set; } = "Chung"; // DienNuoc, AnNinh, VeSinh, ThuTien, Chung
    public string MucDoUuTien { get; set; } = "BinhThuong"; // BinhThuong, QuanTrong, KhanCap
    public bool GhimDauTrang { get; set; }
    public DateTime? NgayHetHan { get; set; }
    public string? PhongTroId { get; set; }
    public string? MaPhong { get; set; }
    public string? TenPhong { get; set; }
}

public class PhongTroYeuThichItemDto
{
    public string Id { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public decimal GiaThue { get; set; }
    public double DienTich { get; set; }
    public string? DiaChiChiTiet { get; set; }
    public string? TenPhuong { get; set; }
    public string? HinhAnhChinh { get; set; }
    public DateTime NgayLuu { get; set; }
}

#endregion

#region Hop Dong & Thu Tuc CT01 DTOs

public class HopDongThueChiTietDto
{
    public string Id { get; set; } = string.Empty;
    public string MaHopDong { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string? MaPhong { get; set; }
    public double DienTich { get; set; }
    public string TieuDePhong { get; set; } = string.Empty;
    public string? DiaChiPhong { get; set; }
    public string? HinhAnhPhong { get; set; }

    public string ChuTroId { get; set; } = string.Empty;
    public string HoTenChuTro { get; set; } = string.Empty;
    public string? SoDienThoaiChuTro { get; set; }
    public string? EmailChuTro { get; set; }

    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public decimal GiaThueThang { get; set; }
    public decimal TienDatCoc { get; set; }
    public string TrangThai { get; set; } = string.Empty;

    public bool DaKySo { get; set; }
    public bool ChuTroDaKy { get; set; }
    public DateTime? NgayKy { get; set; }
    public string? DuongDanFilePdf { get; set; }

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
    public string? HoTenNguoiLienHeKhanCap => NguoiLienHeKhanCap;
    public string? SdtNguoiLienHeKhanCap => SdtPhuHuynh;
    public DateTime CreatedAt { get; set; }

    // Ảnh minh chứng
    public string? AnhCccdMatTruocUrl { get; set; }
    public string? AnhCccdMatSauUrl { get; set; }
    public string? AnhTheSinhVienUrl { get; set; }

    public int SoBuocDaHoanThanh { get; set; }
    public bool CoYeuCauTraPhong => YeuCauTraPhong?.DangChoXuLy == true;
    public ThongTinYeuCauTraPhongDto? YeuCauTraPhong { get; set; }
    public ThongTinThanhLyDto? BienBanThanhLy { get; set; }
    public bool CoYeuCauGiaHan => YeuCauGiaHan?.DangChoXuLy == true;
    public ThongTinYeuCauGiaHanDto? YeuCauGiaHan { get; set; }
    public ThongTinGiaHanKeThuaDto? ThongTinGiaHan { get; set; }

    // Quản lý quy trình duyệt & Niêm phong Blockchain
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
    public string? TepPdfTenGoc { get; set; }
    public long? TepPdfDungLuong { get; set; }

    public BienBanBanGiaoChiTietDto? BienBanBanGiao { get; set; }
}

public class CapNhatTamTruCt01Dto
{
    public string HoTenKhaiBao { get; set; } = string.Empty;
    public string SoCCCD { get; set; } = string.Empty;
    public string? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string HoKhauThuongTru { get; set; } = string.Empty;
    public string? TenTruong { get; set; }
    public string? LopKhoa { get; set; }
    public string? MaSoSinhVien { get; set; }
    public string? NguoiLienHeKhanCap { get; set; }
    public string? SdtPhuHuynh { get; set; }

    // Alias tương thích frontend
    public string? HoTenNguoiLienHeKhanCap
    {
        get => NguoiLienHeKhanCap;
        set { if (!string.IsNullOrWhiteSpace(value)) NguoiLienHeKhanCap = value; }
    }
    public string? SdtNguoiLienHeKhanCap
    {
        get => SdtPhuHuynh;
        set { if (!string.IsNullOrWhiteSpace(value)) SdtPhuHuynh = value; }
    }

    public string? AnhCccdMatTruocUrl { get; set; }
    public string? AnhCccdMatSauUrl { get; set; }
    public string? AnhTheSinhVienUrl { get; set; }

    // Hỗ trợ alias khi frontend gửi không có hậu tố Url
    public string? AnhCccdMatTruoc { get => AnhCccdMatTruocUrl; set { if (!string.IsNullOrWhiteSpace(value)) AnhCccdMatTruocUrl = value; } }
    public string? AnhCccdMatSau { get => AnhCccdMatSauUrl; set { if (!string.IsNullOrWhiteSpace(value)) AnhCccdMatSauUrl = value; } }
    public string? AnhTheSinhVien { get => AnhTheSinhVienUrl; set { if (!string.IsNullOrWhiteSpace(value)) AnhTheSinhVienUrl = value; } }
}

public class KyHopDongDto
{
    public bool DongYDieuKhoan { get; set; } = true;
    public string? NgayBatDau { get; set; }
    public string? NgayKetThuc { get; set; }
    public int? ThoiHanThang { get; set; }
    public int? NgayDongTienHangThang { get; set; }
}

public class CapNhatThoiHanHopDongDto
{
    public string? NgayBatDau { get; set; }
    public string? NgayKetThuc { get; set; }
    public int? ThoiHanThang { get; set; }
    public int? NgayDongTienHangThang { get; set; }
}

public class BienBanBanGiaoChiTietDto
{
    public string Id { get; set; } = string.Empty;
    public string HopDongThueId { get; set; } = string.Empty;
    public double ChiSoDienBanDau { get; set; }
    public double ChiSoNuocBanDau { get; set; }
    public string? DanhSachThietBiJson { get; set; }
    public string? HinhAnhBanGiaoJson { get; set; }
    public string? GhiChuHienTrang { get; set; }
    public bool SinhVienDaKyXacNhan { get; set; }
    public bool ChuTroDaKyXacNhan { get; set; }
    public DateTime? NgayKyXacNhan { get; set; }
}

public class KyBienBanBanGiaoDto
{
    public bool XacNhanChiSo { get; set; } = true;
    public bool DongYChiSo { get => XacNhanChiSo; set => XacNhanChiSo = value; }
    public double ChiSoDienBanDau { get; set; }
    public double ChiSoNuocBanDau { get; set; }
    public string? DanhSachThietBiJson { get; set; }
    public string? DanhSachAnhBanGiaoJson { get; set; }
    public List<string>? DanhSachAnhBanGiao { get; set; }
    public string? GhiChuHienTrang { get; set; }
    public string? GhiChu { get => GhiChuHienTrang; set => GhiChuHienTrang = value; }
}

public class YeuCauTraPhongDto
{
    public string? NgayTraPhongDuKien { get; set; }
    public string LyDoTraPhong { get; set; } = string.Empty;
    public string? SoTaiKhoanNhanCoc { get; set; }
    public string? TenNganHang { get; set; }
    public string? TenChuTaiKhoan { get; set; }
    public string? GhiChuThem { get; set; }
}

public class ThongTinYeuCauTraPhongDto
{
    public DateTime NgayGuiYeuCau { get; set; }
    public DateTime NgayTraPhongDuKien { get; set; }
    public string LyDoTraPhong { get; set; } = string.Empty;
    public string? TenNganHang { get; set; }
    public string? SoTaiKhoanNhanCoc { get; set; }
    public string? TenChuTaiKhoan { get; set; }
    public string? GhiChuThem { get; set; }
    public bool DangChoXuLy { get; set; } = true;
    public string? YeuCauLienHeId { get; set; }
}

public class ThongTinThanhLyDto
{
    public DateTime NgayThanhLy { get; set; }
    public double ChiSoDienBanDau { get; set; }
    public double ChiSoDienCuoi { get; set; }
    public decimal DonGiaDien { get; set; }
    public decimal TienDienPhatSinh { get; set; }
    public double ChiSoNuocBanDau { get; set; }
    public double ChiSoNuocCuoi { get; set; }
    public decimal DonGiaNuoc { get; set; }
    public decimal TienNuocPhatSinh { get; set; }
    public decimal PhiKhauTruKhac { get; set; }
    public string? LyDoKhauTru { get; set; }
    public decimal TienDatCocBanDau { get; set; }
    public decimal TienCocHoanLai { get; set; }
    public decimal SoTienSinhVienCanDongThem { get; set; }
    public string? TenNganHangHoanCoc { get; set; }
    public string? SoTaiKhoanHoanCoc { get; set; }
    public string? TenChuTaiKhoanHoanCoc { get; set; }
    public string? GhiChuThanhLy { get; set; }
    public string TrangThaiPhongSauKhiTra { get; set; } = "ConPhong";
}

public class ThongTinYeuCauGiaHanDto
{
    public bool DangChoXuLy { get; set; }
    public DateTime NgayGuiYeuCau { get; set; }
    public int? SoThangGiaHan { get; set; }
    public DateTime NgayKetThucDeXuat { get; set; }
    public string? GhiChuSinhVien { get; set; }
    public string TrangThaiXuLy { get; set; } = "ChoDuyet"; // ChoDuyet | DaDuyet | TuChoi | DaHuy
    public string? PhanHoiChuTro { get; set; }
    public DateTime? NgayXuLy { get; set; }
    public string? HopDongMoiId { get; set; }
    public string? MaHopDongMoi { get; set; }
}

public class ThongTinGiaHanKeThuaDto
{
    public bool LaHopDongGiaHan { get; set; }
    public string? HopDongGocId { get; set; }
    public string? MaHopDongGoc { get; set; }
    public int LanGiaHanThu { get; set; }
    public DateTime? NgayGiaHan { get; set; }
    public decimal? GiaThueCu { get; set; }
    public decimal? GiaThueMoi { get; set; }
    public string? DaGiaHanSangId { get; set; }
    public string? DaGiaHanSangMa { get; set; }
}

public class YeuCauGiaHanHopDongDto
{
    public int? SoThangGiaHan { get; set; }
    public string? NgayKetThucMoi { get; set; }
    public string? GhiChu { get; set; }
}

public class HopDongLifecycleMeta
{
    public ThongTinYeuCauTraPhongDto? YeuCauTraPhong { get; set; }
    public ThongTinThanhLyDto? BienBanThanhLy { get; set; }
    public ThongTinYeuCauGiaHanDto? YeuCauGiaHan { get; set; }
    public ThongTinGiaHanKeThuaDto? ThongTinGiaHan { get; set; }
}

public static class HopDongMetaSerializer
{
    private static readonly System.Text.Json.JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static HopDongLifecycleMeta Parse(string? primaryJson, string? legacyFallback = null)
    {
        var raw = !string.IsNullOrWhiteSpace(primaryJson) ? primaryJson : legacyFallback;
        if (string.IsNullOrWhiteSpace(raw)) return new HopDongLifecycleMeta();
        var trimmed = raw.Trim();
        if (!trimmed.StartsWith("{")) return new HopDongLifecycleMeta();
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<HopDongLifecycleMeta>(trimmed, JsonOpts)
                   ?? new HopDongLifecycleMeta();
        }
        catch
        {
            return new HopDongLifecycleMeta();
        }
    }

    public static string? GetPurePdfPath(string? duongDanFilePdf)
    {
        if (string.IsNullOrWhiteSpace(duongDanFilePdf)) return null;
        return duongDanFilePdf.TrimStart().StartsWith("{") ? null : duongDanFilePdf;
    }

    public static string Serialize(HopDongLifecycleMeta meta)
    {
        return System.Text.Json.JsonSerializer.Serialize(meta, JsonOpts);
    }
}

public class DatPhongRequestDto
{
    public string PhongTroId { get; set; } = string.Empty;
    public string? YeuCauLienHeId { get; set; }
    public string? GhiChu { get; set; }
    public string? NgayBatDau { get; set; }
    public string? NgayKetThuc { get; set; }
    public int? ThoiHanThang { get; set; }
    public int? NgayDongTienHangThang { get; set; }
}

#endregion

#region Phan Anh Su Co & Trao Doi 2 Chieu DTOs

public class PhanAnhSuCoDto
{
    public string Id { get; set; } = string.Empty;
    public string MaPhieu { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string TieuDePhong { get; set; } = string.Empty;
    public string? DiaChiPhong { get; set; }
    public string SinhVienId { get; set; } = string.Empty;
    public string HoTenSinhVien { get; set; } = string.Empty;
    public string? SoDienThoaiSinhVien { get; set; }
    public string? ChuTroId { get; set; }
    public string? HoTenChuTro { get; set; }
    public string? SoDienThoaiChuTro { get; set; }

    public string NoiTiepNhan { get; set; } = "Chủ trọ";
    public string PhanLoai { get; set; } = "Cơ sở vật chất";
    public string MucDo { get; set; } = "BinhThuong";
    public string TieuDe { get; set; } = string.Empty;
    public string MoTa { get; set; } = string.Empty;
    public string? AnhDinhKemUrl { get; set; }

    public string TrangThai { get; set; } = "Moi";
    public int? DanhGiaHaiLongSao { get; set; }
    public string? PhanHoiGiaiQuyet { get; set; }
    public DateTime? ThoiGianTuDongXoa { get; set; }
    public double? SoGiayConLai { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public List<BinhLuanPhanAnhDto> DanhSachBinhLuan { get; set; } = new();
}

public class TaoPhanAnhSuCoDto
{
    public string? PhongTroId { get; set; }
    public string? NoiTiepNhan { get; set; } = "Chủ trọ"; // Chủ trọ hoặc Quản trị viên
    public string? PhanLoai { get; set; } = "Cơ sở vật chất"; // Điện nước, An ninh, Tiếng ồn, Cơ sở vật chất...
    public string? MucDo { get; set; } = "BinhThuong"; // Nhận cả chuỗi tiếng Việt lẫn tên Enum để không bị lỗi 400
    public string TieuDe { get; set; } = string.Empty;
    public string MoTa { get; set; } = string.Empty;
    public string? AnhDinhKemUrl { get; set; }

    // Alias tương thích frontend
    public string? NoiDung { get => MoTa; set { if (!string.IsNullOrWhiteSpace(value)) MoTa = value; } }
    public string? LoaiSuCo { get => PhanLoai; set { if (!string.IsNullOrWhiteSpace(value)) PhanLoai = value; } }
    public string? MucDoUuTien
    {
        set
        {
            if (!string.IsNullOrWhiteSpace(value)) MucDo = value;
        }
    }
    public bool? GuiDenQuanTri
    {
        set
        {
            if (value.HasValue) NoiTiepNhan = value.Value ? "Quản trị viên" : "Chủ trọ";
        }
    }

    public MucDoKhanCap ResolveMucDo()
    {
        if (string.IsNullOrWhiteSpace(MucDo)) return MucDoKhanCap.BinhThuong;
        var raw = MucDo.Trim();
        if (Enum.TryParse<MucDoKhanCap>(raw, true, out var parsed)) return parsed;

        var lower = raw.ToLowerInvariant();
        if (lower.Contains("an toàn") || lower.Contains("an toan") || lower.Contains("nghiêm trọng") || lower.Contains("nghiem trong") || lower == "3")
            return MucDoKhanCap.NghiemTrong;
        if (lower.Contains("khẩn") || lower.Contains("khan") || lower.Contains("24h") || lower.Contains("cao") || lower == "2")
            return MucDoKhanCap.KhanCap;

        return MucDoKhanCap.BinhThuong;
    }

    public string ResolveNoiTiepNhan()
    {
        if (string.IsNullOrWhiteSpace(NoiTiepNhan)) return "Chủ trọ";
        var lower = NoiTiepNhan.Trim().ToLowerInvariant();
        if (lower.Contains("quantri") || lower.Contains("quản trị") || lower.Contains("admin"))
            return "Quản trị viên";
        return "Chủ trọ";
    }
}

public class MoTroChuyenTrucTiepDto
{
    public string? PhongTroId { get; set; }
    public string? TieuDe { get; set; }
    public string? TinNhanDauTien { get; set; }
}

public class BinhLuanPhanAnhDto
{
    public string Id { get; set; } = string.Empty;
    public string NguoiGuiId { get; set; } = string.Empty;
    public string HoTenNguoiGui { get; set; } = string.Empty;
    public string VaiTroNguoiGui { get; set; } = string.Empty; // SinhVien, ChuTro, QuanTri
    public string? AnhDaiDien { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public string? AnhDinhKemUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ThemBinhLuanDto
{
    public string NoiDung { get; set; } = string.Empty;
    public string? AnhDinhKemUrl { get; set; }
}

public class DanhGiaHaiLongPhanAnhDto
{
    public int DanhGiaHaiLongSao { get; set; } = 5; // 1 - 5
    public string? PhanHoiGiaiQuyet { get; set; }
    public int? DanhGiaSao { set { if (value.HasValue) DanhGiaHaiLongSao = value.Value; } }
    public string? NhanXet { set { if (!string.IsNullOrWhiteSpace(value)) PhanHoiGiaiQuyet = value; } }
}

#endregion

#region Lich Hen & Bao Cao Vi Pham DTOs

public class LichHenSinhVienDto
{
    public string Id { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string TieuDePhong { get; set; } = string.Empty;
    public decimal GiaThue { get; set; }
    public string? DiaChiChiTiet { get; set; }
    public string? HoTenChuTro { get; set; }
    public string? SoDienThoaiChuTro { get; set; }
    public string? HinhAnhPhong { get; set; }

    public string? KhungGioLienHe { get; set; }
    public DateTime? NgayDuKienDonVao { get; set; }
    public int SoNguoiO { get; set; }
    public string? LoiNhan { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public DateTime? ThoiGianHenChinhThuc { get; set; }
    public bool ChuTroDaXacNhanLich { get; set; }
    public bool SinhVienDaXacNhanLich { get; set; }
    public DateTime? ThoiGianSinhVienXacNhan { get; set; }
    public bool CaHaiDaXacNhan => ChuTroDaXacNhanLich && SinhVienDaXacNhanLich;
    public DateTime NgayGui { get; set; }
}

public class TaoBaoCaoViPhamDto
{
    public string PhongTroId { get; set; } = string.Empty;
    public string LyDo { get; set; } = string.Empty;
    public string? MoTaChiTiet { get; set; }
}

#endregion

#region Danh Gia Phong Tro DTOs

public class DanhGiaPhongTroDto
{
    public string Id { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string TieuDePhong { get; set; } = string.Empty;
    public string SinhVienId { get; set; } = string.Empty;
    public string HoTenSinhVien { get; set; } = string.Empty;
    public string? AnhDaiDienSinhVien { get; set; }
    public int SoSao { get; set; }
    public string? TieuDe { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public double DiemVeSinh { get; set; }
    public double DiemAnNinh { get; set; }
    public double DiemGiaCa { get; set; }
    public double DiemThaiDoChuTro { get; set; }
    public string? HinhAnhDinhKemJson { get; set; }
    public string? ChuTroPhanHoi { get; set; }
    public DateTime? NgayPhanHoi { get; set; }
    public int LuotThichHuuIch { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TaoDanhGiaPhongTroDto
{
    public string PhongTroId { get; set; } = string.Empty;
    public int SoSao { get; set; } = 5;
    public string? TieuDe { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public double DiemVeSinh { get; set; } = 5.0;
    public double DiemAnNinh { get; set; } = 5.0;
    public double DiemGiaCa { get; set; } = 5.0;
    public double DiemThaiDoChuTro { get; set; } = 5.0;
    public string? HinhAnhDinhKemJson { get; set; }
}

public class PhanHoiDanhGiaDto
{
    public string ChuTroPhanHoi { get; set; } = string.Empty;
}

#endregion

#region Hoa Don Tien Tro DTOs

public class HoaDonTienTroDto
{
    public string Id { get; set; } = string.Empty;
    public string MaHoaDon { get; set; } = string.Empty;
    public string HopDongThueId { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string TieuDePhong { get; set; } = string.Empty;
    public string? DiaChiPhong { get; set; }
    public string SinhVienId { get; set; } = string.Empty;
    public string HoTenSinhVien { get; set; } = string.Empty;
    public int Thang { get; set; }
    public int Nam { get; set; }

    public decimal TienPhong { get; set; }
    public double SoDienCu { get; set; }
    public double SoDienMoi { get; set; }
    public double SoDienTieuThu { get; set; }
    public decimal DonGiaDien { get; set; }
    public decimal TienDien { get; set; }

    public double SoNuocCu { get; set; }
    public double SoNuocMoi { get; set; }
    public double SoNuocTieuThu { get; set; }
    public decimal DonGiaNuoc { get; set; }
    public decimal TienNuoc { get; set; }

    public decimal PhiInternet { get; set; }
    public decimal PhiDichVuRac { get; set; }
    public decimal ChiPhiPhatSinhKhac { get; set; }
    public string? GhiChuChiPhiPhatSinh { get; set; }
    public decimal TongTien { get; set; }

    public DateTime HanDongTien { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public DateTime? NgayThanhToan { get; set; }
    public string? PhuongThucThanhToan { get; set; }
    public string? GhiChuThanhToan { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TaoHoaDonTienTroDto
{
    public string HopDongThueId { get; set; } = string.Empty;
    public int Thang { get; set; }
    public int Nam { get; set; }
    public double SoDienCu { get; set; }
    public double SoDienMoi { get; set; }
    public double SoNuocCu { get; set; }
    public double SoNuocMoi { get; set; }
    public decimal ChiPhiPhatSinhKhac { get; set; } = 0;
    public string? GhiChuChiPhiPhatSinh { get; set; }
    public DateTime HanDongTien { get; set; }
}

public class ThanhToanHoaDonDto
{
    public string PhuongThucThanhToan { get; set; } = "ChuyenKhoan"; // ChuyenKhoan, TienMat
    public string? GhiChu { get; set; }
}

#endregion

#region Thong Bao Xom Tro DTOs

public class ThongBaoXomTroChiTietDto
{
    public string Id { get; set; } = string.Empty;
    public string ChuTroId { get; set; } = string.Empty;
    public string HoTenChuTro { get; set; } = string.Empty;
    public string? PhongTroId { get; set; }
    public string? MaPhong { get; set; }
    public string? TieuDePhong { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? HinhAnh { get; set; }
    public string LoaiThongBao { get; set; } = "Chung";
    public string MucDoUuTien { get; set; } = "BinhThuong";
    public bool GhimDauTrang { get; set; }
    public bool DaDoc { get; set; }
    public DateTime? NgayHetHan { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TaoThongBaoXomTroDto
{
    public string? PhongTroId { get; set; } // Null nếu phát hành toàn xóm trọ
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string LoaiThongBao { get; set; } = "Chung"; // DienNuoc, AnNinh, VeSinh, ThuTien, Chung
    public string MucDoUuTien { get; set; } = "BinhThuong";
    public bool GhimDauTrang { get; set; } = false;
}

#endregion
