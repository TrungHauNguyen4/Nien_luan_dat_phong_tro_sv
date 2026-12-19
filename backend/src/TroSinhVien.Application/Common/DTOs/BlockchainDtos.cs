namespace TroSinhVien.Application.Common.DTOs;

/// <summary>
/// Kết quả sau khi ký số và niêm phong hợp đồng lên Ethereum Sepolia
/// </summary>
public class BlockchainNotaryResultDto
{
    public bool ThanhCong { get; set; }
    public string? ThongBao { get; set; }
    public string? TransactionHash { get; set; }
    public string? DataHash { get; set; }
    public int? BlockNumber { get; set; }
    public string? Signer { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Network { get; set; } = "Ethereum Sepolia Testnet";
    public string? ExplorerUrl { get; set; }
}

/// <summary>
/// Kết quả xác thực / kiểm định tính toàn vẹn của hợp đồng từ Blockchain
/// </summary>
public class BlockchainVerifyResultDto
{
    public bool TonTaiOnChain { get; set; }
    public bool HopLe { get; set; }
    public string? ThongBao { get; set; }
    public string? DataHash { get; set; }
    public string? Signer { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? TransactionHash { get; set; }
    public int? BlockNumber { get; set; }
    public string? Network { get; set; } = "Ethereum Sepolia Testnet";
    public string? ExplorerUrl { get; set; }

    // Thông tin đối soát hợp đồng trong CSDL (nếu tìm thấy)
    public string? HopDongId { get; set; }
    public string? MaHopDong { get; set; }
    public string? TenPhong { get; set; }
    public string? TenChuTro { get; set; }
    public string? SoDienThoaiChuTro { get; set; }
    public string? TenSinhVien { get; set; }
    public string? SoCCCD { get; set; }
    public decimal? GiaThueThang { get; set; }
    public decimal? TienDatCoc { get; set; }
    public DateTime? NgayBatDau { get; set; }
    public DateTime? NgayKetThuc { get; set; }
    public DateTime? NgayKy { get; set; }
    public string? DuongDanFilePdf { get; set; }
    public string? TepPdfTenGoc { get; set; }
    public long? TepPdfDungLuong { get; set; }
}

/// <summary>
/// DTO hợp đồng hiển thị trong hàng đợi kiểm duyệt Blockchain của Admin
/// </summary>
public class HopDongBlockchainModerationDto
{
    public string Id { get; set; } = string.Empty;
    public string MaHopDong { get; set; } = string.Empty;
    public string PhongTroId { get; set; } = string.Empty;
    public string TenPhong { get; set; } = string.Empty;
    public string DiaChiPhong { get; set; } = string.Empty;
    public string ChuTroId { get; set; } = string.Empty;
    public string TenChuTro { get; set; } = string.Empty;
    public string SoDienThoaiChuTro { get; set; } = string.Empty;
    public string SinhVienId { get; set; } = string.Empty;
    public string TenSinhVien { get; set; } = string.Empty;
    public string SoCCCD { get; set; } = string.Empty;
    public string SoDienThoaiSinhVien { get; set; } = string.Empty;
    public decimal GiaThueThang { get; set; }
    public decimal TienDatCoc { get; set; }
    public decimal? DonGiaDien { get; set; }
    public decimal? DonGiaNuoc { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public DateTime? NgayKy { get; set; }
    public string? DuongDanFilePdf { get; set; }
    public string? TepPdfTenGoc { get; set; }
    public long? TepPdfDungLuong { get; set; }
    public DateTime? NgayYeuCauNiemPhong { get; set; }
    public bool AdminDaDuyetNiemPhong { get; set; }
    public DateTime? NgayAdminDuyetNiemPhong { get; set; }
    public bool DaNiemPhongBlockchain { get; set; }
    public string? BlockchainTxHash { get; set; }
    public string? BlockchainDataHash { get; set; }
    public int? BlockchainBlockNumber { get; set; }
    public DateTime? BlockchainTimestamp { get; set; }
    public string? BlockchainSigner { get; set; }
    public string? BlockchainNetwork { get; set; }
    public string TrangThaiKiemDuyet { get; set; } = "ChoDuyet"; // ChoDuyet | DaDuyet | DaNiemPhong
}

