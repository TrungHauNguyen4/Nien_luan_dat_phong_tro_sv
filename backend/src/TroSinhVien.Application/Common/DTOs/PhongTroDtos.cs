namespace TroSinhVien.Application.Common.DTOs;

/// <summary>
/// Tham số tìm kiếm và lọc phòng trọ đa tiêu chí
/// </summary>
public class TimKiemPhongTroRequest
{
    public string? TuKhoa { get; set; }
    public decimal? GiaTu { get; set; }
    public decimal? GiaDen { get; set; }
    public double? DienTichTu { get; set; }
    public double? DienTichDen { get; set; }
    public string? QuanHuyen { get; set; }
    public string? KhuVucId { get; set; }
    public string? LoaiPhong { get; set; }
    public string? TruongHocId { get; set; }
    public double? BanKinhKm { get; set; }
    public string? TienIchIds { get; set; } // Phân tách bằng dấu phẩy, vd: "wifi,ac,parking"
    public string? SapXep { get; set; } = "moi_nhat"; // gia_tang, gia_giam, khoang_cach_tang, dien_tich_giam, moi_nhat, xem_nhieu
    public int Trang { get; set; } = 1;
    public int SoLuong { get; set; } = 12;
}

public class ChiPhiPhongDto
{
    public decimal GiaDienKwh { get; set; }
    public decimal GiaNuocKhoi { get; set; }
    public decimal PhiInternetThang { get; set; }
    public decimal PhiDichVuThang { get; set; }
}

public class TienIchDto
{
    public string Id { get; set; } = string.Empty;
    public string MaTienIch { get; set; } = string.Empty;
    public string TenTienIch { get; set; } = string.Empty;
    public string IconName { get; set; } = string.Empty;
}

public class ChuTroSummaryDto
{
    public string Id { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? TenVietTat { get; set; }
    public string? AnhDaiDien { get; set; }
}

public class PhongTroSummaryDto
{
    public string Id { get; set; } = string.Empty;
    public string? MaPhong { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string LoaiPhong { get; set; } = string.Empty;
    public decimal GiaThue { get; set; }
    public double DienTich { get; set; }
    public decimal TienCoc { get; set; }
    public int SucChuaToiDa { get; set; }
    public int? TangLau { get; set; }
    public int ThoiHanHopDongToiThieuThang { get; set; }
    public string? QuyDinhGioGiac { get; set; }
    public string? DiaChiChiTiet { get; set; }
    public string? TenPhuong { get; set; }
    public string? QuanHuyen { get; set; }
    public string? TinhThanh { get; set; }
    public string? TruongHocId { get; set; }
    public string? TenTruongHoc { get; set; }
    public string? TruongHocGanNhat { get; set; }
    public double? KhoangCachTruongKm { get; set; }
    public double? KhoangCachDenTruongChonKm { get; set; }
    public double? KinhDo { get; set; }
    public double? ViDo { get; set; }
    public double? BanDoX { get; set; }
    public double? BanDoY { get; set; }
    public DateTime? NgayDang { get; set; }
    public DateTime? NgayTao { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public int LuotXem { get; set; }
    public string? HinhAnhChinh { get; set; }
    public List<string> DanhSachHinhAnh { get; set; } = new();
    public ChiPhiPhongDto? ChiPhi { get; set; }
    public List<TienIchDto> DanhSachTienIch { get; set; } = new();
    public ChuTroSummaryDto? ChuTro { get; set; }
}

public class ThongKeTrangChuDto
{
    public int TongPhong { get; set; }
    public int PhongTrong { get; set; }
    public int DaChoThue { get; set; }
    public int TyLeDaChoThue { get; set; }
    public int TongTinDang { get; set; }
    public int TongTruongHoc { get; set; }
    public int TongKhuVuc { get; set; }
}

public class KetQuaTimKiemPhongTroDto
{
    public int TongSoLuong { get; set; }
    public int TrangHienTai { get; set; }
    public int TongSoTrang { get; set; }
    public int SoLuongMoiTrang { get; set; }
    public List<PhongTroSummaryDto> DanhSach { get; set; } = new();
}

public class TienIchSoSanhRowDto
{
    public TienIchDto TienIch { get; set; } = new();
    public Dictionary<string, bool> CoTienIch { get; set; } = new();
}

public class SoSanhPhongTroDto
{
    public List<PhongTroSummaryDto> DanhSachPhong { get; set; } = new();
    public List<TienIchSoSanhRowDto> MaTranTienIch { get; set; } = new();
}

public class DatLichHenRequestDto
{
    public string? HoTen { get; set; }
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }
    public string? TruongHoc { get; set; }
    public string? KhungGio { get; set; }
    public DateTime? NgayHen { get; set; }
    public int? SoNguoiO { get; set; }
    public string? GhiChu { get; set; }
    public string? LoiNhan { get; set; }
}
