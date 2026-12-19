using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Features.Admin.Blockchain;

public record DanhSachHopDongNiemPhongResultDto(
    bool ThanhCong,
    int TongSoLuong,
    IReadOnlyList<HopDongBlockchainModerationDto> DuLieu
);

public record DuyetHoSoHopDongNiemPhongResultDto(
    bool ThanhCong,
    string ThongBao,
    string Id,
    string MaHopDong,
    bool AdminDaDuyetNiemPhong,
    bool DaNiemPhongBlockchain
);

public record TienHanhNiemPhongBlockchainResultDto(
    bool ThanhCong,
    string ThongBao,
    string? Id = null,
    string? MaHopDong = null,
    bool? DaNiemPhongBlockchain = null,
    string? TransactionHash = null,
    string? DataHash = null,
    long? BlockNumber = null,
    string? Signer = null,
    DateTime? Timestamp = null,
    string? ExplorerUrl = null,
    bool OnChainTuTruoc = false
);

public record TepPdfAdminResultDto(
    string PhysicalPath,
    string SafeAsciiName,
    string EncodedName
);

public record XacThucFileHopDongResultDto(
    bool ThanhCong,
    BlockchainVerifyResultDto DuLieu,
    string FileHash,
    string FileName,
    long FileSize
);

