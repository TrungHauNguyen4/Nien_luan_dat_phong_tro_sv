using TroSinhVien.Domain.Common;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể hợp đồng thuê phòng trọ số hóa kèm thông tin tạm trú CT01
/// </summary>
public class HopDongThue : AuditableEntity
{
    public string MaHopDong { get; set; } = string.Empty; // Ví dụ: HĐ-2026-088

    public string PhongTroId { get; set; } = string.Empty;
    public PhongTro? PhongTro { get; set; }

    public string SinhVienId { get; set; } = string.Empty;
    public NguoiDung? SinhVien { get; set; }

    public string ChuTroId { get; set; } = string.Empty;
    public NguoiDung? ChuTro { get; set; }

    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public decimal GiaThueThang { get; set; }
    public decimal TienDatCoc { get; set; }
    public TrangThaiHopDong TrangThai { get; set; } = TrangThaiHopDong.DaKy;

    // Ký số hóa
    public bool DaKySo { get; set; } = true;
    public bool ChuTroDaKy { get; set; } = false;
    public DateTime? NgayKy { get; set; }
    public string? DuongDanFilePdf { get; set; }
    public string? TepPdfTenGoc { get; set; }
    public long? TepPdfDungLuong { get; set; }
    public string? ThanhLyMetadataJson { get; set; }

    // Quy trình Duyệt & Niêm phong Blockchain (Ethereum Sepolia - Chống spam cạn ví)
    public bool YeuCauNiemPhongBlockchain { get; set; } = false;
    public DateTime? NgayYeuCauNiemPhong { get; set; }
    public bool AdminDaDuyetNiemPhong { get; set; } = false;
    public DateTime? NgayAdminDuyetNiemPhong { get; set; }
    public string? NguoiDuyetNiemPhongId { get; set; }

    // Dữ liệu chứng thực On-Chain Blockchain
    public bool DaNiemPhongBlockchain { get; set; } = false;
    public string? BlockchainTxHash { get; set; }
    public string? BlockchainDataHash { get; set; }
    public int? BlockchainBlockNumber { get; set; }
    public string? BlockchainSigner { get; set; }
    public DateTime? BlockchainTimestamp { get; set; }
    public string? BlockchainNetwork { get; set; }

    // Thỏa thuận chi phí điện nước & hạn đóng tiền
    public decimal? DonGiaDienThoaThuan { get; set; }
    public decimal? DonGiaNuocThoaThuan { get; set; }
    public int? NgayDongTienHangThang { get; set; }

    // Hồ sơ tạm trú (Mẫu CT01 - TC-A08)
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

    // Minh chứng giấy tờ tùy thân
    public string? AnhCccdMatTruocUrl { get; set; }
    public string? AnhCccdMatSauUrl { get; set; }
    public string? AnhTheSinhVienUrl { get; set; }

    // Biên bản bàn giao trang thiết bị và chỉ số
    public BienBanBanGiao? BienBanBanGiao { get; set; }

    // Danh sách hóa đơn tiền phòng & điện nước hàng tháng
    public ICollection<HoaDonTienTro> DanhSachHoaDon { get; set; } = new List<HoaDonTienTro>();
}
