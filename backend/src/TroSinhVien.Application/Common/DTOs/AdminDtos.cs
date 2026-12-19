using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Application.Common.DTOs;

#region Admin Dashboard DTOs

public class AdminDashboardDto
{
    public int TongNguoiDung { get; set; }
    public int SoSinhVien { get; set; }
    public int SoChuTro { get; set; }
    public int TongPhongTro { get; set; }
    public int SoTinDangDangHienThi { get; set; }
    public int SoTinDangChoDuyet { get; set; }
    public int SoBaoCaoChuaXuLy { get; set; }
    public int SoPhanAnhKhanCap { get; set; }
    public List<AdminBieuDoItemDto> BieuDoTangTruong { get; set; } = new();
    public List<TinDangKiemDuyetDto> TinDangChoDuyetGanDay { get; set; } = new();
    public List<BaoCaoViPhamAdminDto> BaoCaoViPhamGanDay { get; set; } = new();
}

public class AdminBieuDoItemDto
{
    public string Thang { get; set; } = string.Empty; // "T05/2026"
    public int SoTinDangMoi { get; set; }
    public int SoNguoiDungMoi { get; set; }
}

#endregion

#region Kiem Duyet Tin Dang DTOs

public class TinDangKiemDuyetDto
{
    public string Id { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string TieuDePhong { get; set; } = string.Empty;
    public string LoaiPhong { get; set; } = string.Empty;
    public decimal GiaThue { get; set; }
    public double DienTich { get; set; }
    public string? DiaChiChiTiet { get; set; }
    public string? TenPhuong { get; set; }
    public string? TenTruong { get; set; }

    public string ChuTroId { get; set; } = string.Empty;
    public string HoTenChuTro { get; set; } = string.Empty;
    public string? SoDienThoaiChuTro { get; set; }
    public string? EmailChuTro { get; set; }

    public string TrangThai { get; set; } = string.Empty;
    public DateTime? NgayDang { get; set; }
    public DateTime? NgayHetHan { get; set; }
    public int SoNgayHienThi { get; set; }
    public DateTime CreatedAt { get; set; }

    public string? HinhAnhChinh { get; set; }
    public List<string> DanhSachHinhAnh { get; set; } = new();
    public List<string> TienIch { get; set; } = new();

    public string? LyDoTuChoi { get; set; }
    public string? GhiChuHuongDanSuaDoi { get; set; }
}

public class PheDuyetTinDangDto
{
    public int SoNgayHienThi { get; set; } = 30;
}

public class TuChoiTinDangDto
{
    public string LyDoTuChoi { get; set; } = string.Empty;
    public string? GhiChuHuongDanSuaDoi { get; set; }
}

#endregion

#region Bao Cao Vi Pham DTOs

public class BaoCaoViPhamAdminDto
{
    public string Id { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string TieuDePhong { get; set; } = string.Empty;
    public string? DiaChiPhong { get; set; }
    public decimal GiaThue { get; set; }

    public string? NguoiBaoCaoId { get; set; }
    public string? HoTenNguoiBaoCao { get; set; }
    public string? SoDienThoaiNguoiBaoCao { get; set; }

    public string LyDo { get; set; } = string.Empty;
    public string? MoTaChiTiet { get; set; }
    public bool DaXuLy { get; set; }
    public string? KetQuaXuLy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class XuLyBaoCaoViPhamDto
{
    public string? HanhDong { get; set; }
    public bool? GoTinDang { get; set; }
    public string KetQuaXuLy { get; set; } = string.Empty;
}

#endregion

#region Quan Ly Nguoi Dung DTOs

public class NguoiDungAdminDto
{
    public string Id { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string VaiTro { get; set; } = string.Empty;
    public int TrangThaiTaiKhoan { get; set; } // 1: Hoạt động, 2: Chờ xác minh, 3: Đã khóa
    public bool TrangThaiHoatDong { get; set; }
    public string? AnhDaiDien { get; set; }
    public DateTime CreatedAt { get; set; }
    public int SoPhongDangSoHuu { get; set; }
}

public class TaoNguoiDungAdminDto
{
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? MatKhau { get; set; }
    public VaiTroNguoiDung VaiTro { get; set; } = VaiTroNguoiDung.SinhVien;
}

public class DoiTrangThaiTaiKhoanDto
{
    public int TrangThaiTaiKhoan { get; set; } = 3; // 1: Hoạt động, 3: Đã khóa
}

public class SuaNguoiDungAdminDto
{
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public VaiTroNguoiDung? VaiTro { get; set; }
    public int? TrangThaiTaiKhoan { get; set; }
    public string? MatKhauMoi { get; set; }
}

#endregion

#region Master Data CRUD DTOs

public class KhuVucCrudDto
{
    public string Id { get; set; } = string.Empty;
    public string TenPhuong { get; set; } = string.Empty;
    public string QuanHuyen { get; set; } = string.Empty;
    public string TinhThanh { get; set; } = "Cần Thơ";
}

public class TruongHocCrudDto
{
    public string Id { get; set; } = string.Empty;
    public string TenTruong { get; set; } = string.Empty;
    public string TenVietTat { get; set; } = string.Empty;
    public string? DiaChi { get; set; }
    public double KinhDo { get; set; }
    public double ViDo { get; set; }
    public double? BanDoX { get; set; }
    public double? BanDoY { get; set; }
}

public class TienIchCrudDto
{
    public string Id { get; set; } = string.Empty;
    public string MaTienIch { get; set; } = string.Empty;
    public string TenTienIch { get; set; } = string.Empty;
    public string? IconName { get; set; }
}

#endregion

#region Blockchain Tree View DTOs

public class CayHopDongBlockchainDto
{
    public int TongSoChuTro { get; set; }
    public int TongSoSinhVien { get; set; }
    public int TongSoHopDong { get; set; }
    public int TongSoHopDongDaNiemPhong { get; set; }
    public List<CayChuTroItemDto> DanhSachChuTro { get; set; } = new();
}

public class CayChuTroItemDto
{
    public string ChuTroId { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }
    public string? Avatar { get; set; }
    public int TongSoHopDong { get; set; }
    public int SoHopDongDaNiemPhong { get; set; }
    public List<CaySinhVienItemDto> DanhSachSinhVien { get; set; } = new();
}

public class CaySinhVienItemDto
{
    public string SinhVienId { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }
    public string? Avatar { get; set; }
    public string? SoCCCD { get; set; }
    public string? MaSoSinhVien { get; set; }
    public string? TenTruong { get; set; }
    public string? LopKhoa { get; set; }
    public List<CayHopDongItemDto> DanhSachHopDong { get; set; } = new();
}

public class CayHopDongItemDto
{
    public string Id { get; set; } = string.Empty;
    public string MaHopDong { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string? MaPhong { get; set; }
    public string TieuDePhong { get; set; } = string.Empty;
    public string? DiaChiPhong { get; set; }
    public decimal GiaThueThang { get; set; }
    public decimal TienDatCoc { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public bool ChuTroDaKy { get; set; }
    public bool DaKySo { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public bool YeuCauNiemPhongBlockchain { get; set; }
    public bool AdminDaDuyetNiemPhong { get; set; }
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
    public DateTime CreatedAt { get; set; }
}

#endregion
