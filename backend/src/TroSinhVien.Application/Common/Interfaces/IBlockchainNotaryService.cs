using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Domain.Entities;

namespace TroSinhVien.Application.Common.Interfaces;

/// <summary>
/// Giao tiếp dịch vụ Ký số và Niêm phong Blockchain (Ethereum Sepolia)
/// </summary>
public interface IBlockchainNotaryService
{
    /// <summary>
    /// Sinh chuỗi chuẩn tắc (Canonical JSON) và tính toán mã băm Keccak-256 từ nội dung hợp đồng
    /// </summary>
    string ComputeCanonicalContractHash(HopDongThue contract);

    /// <summary>
    /// Tính toán mã băm Keccak-256 trực tiếp từ các byte của tệp PDF
    /// </summary>
    string ComputeBytesHash(byte[] fileBytes);

    /// <summary>
    /// Ký số ECDSA bằng Private Key Master của Admin và gửi transaction submitSignedRecord lên Sepolia
    /// </summary>
    Task<BlockchainNotaryResultDto> NotarizeContractAsync(HopDongThue contract, CancellationToken ct = default);

    /// <summary>
    /// Tra cứu tính toàn vẹn on-chain của hợp đồng qua hàm view getRecord (0 Gas)
    /// </summary>
    Task<BlockchainVerifyResultDto> VerifyHashAsync(string dataHash, CancellationToken ct = default);
}

