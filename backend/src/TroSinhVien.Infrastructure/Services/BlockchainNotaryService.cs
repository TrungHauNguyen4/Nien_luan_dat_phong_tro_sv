using System.Numerics;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Nethereum.Hex.HexConvertors.Extensions;
using Nethereum.Signer;
using Nethereum.Util;
using Nethereum.Web3;
using Nethereum.Web3.Accounts;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Infrastructure.Persistence;

namespace TroSinhVien.Infrastructure.Services;

public class BlockchainNotaryService : IBlockchainNotaryService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<BlockchainNotaryService> _logger;

    private readonly string _rpcUrl;
    private readonly string _contractAddress;
    private readonly string _masterPrivateKey;
    private readonly string _network;
    private readonly string _explorerUrl;

    private const string ContractAbi = @"[
      {
        ""type"": ""function"",
        ""name"": ""submitSignedRecord"",
        ""inputs"": [
          { ""name"": ""dataHash"", ""type"": ""bytes32"" },
          { ""name"": ""signature"", ""type"": ""bytes"" }
        ],
        ""outputs"": [],
        ""stateMutability"": ""nonpayable""
      },
      {
        ""type"": ""function"",
        ""name"": ""records"",
        ""inputs"": [
          { ""name"": ""dataHash"", ""type"": ""bytes32"" }
        ],
        ""outputs"": [
          { ""name"": ""dataHash"", ""type"": ""bytes32"" },
          { ""name"": ""signer"", ""type"": ""address"" },
          { ""name"": ""timestamp"", ""type"": ""uint256"" }
        ],
        ""stateMutability"": ""view""
      },
      {
        ""type"": ""function"",
        ""name"": ""getRecord"",
        ""inputs"": [
          { ""name"": ""dataHash"", ""type"": ""bytes32"" }
        ],
        ""outputs"": [
          {
            ""name"": """",
            ""type"": ""tuple"",
            ""components"": [
              { ""name"": ""dataHash"", ""type"": ""bytes32"" },
              { ""name"": ""signer"", ""type"": ""address"" },
              { ""name"": ""timestamp"", ""type"": ""uint256"" }
            ]
          }
        ],
        ""stateMutability"": ""view""
      }
    ]";

    public BlockchainNotaryService(
        ApplicationDbContext context,
        IConfiguration configuration,
        ILogger<BlockchainNotaryService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;

        _rpcUrl = _configuration["BlockchainSettings:RpcUrl"]
            ?? "https://ethereum-sepolia-rpc.publicnode.com";
        _contractAddress = _configuration["BlockchainSettings:ContractAddress"]
            ?? "0xC54ad469C7eBE3a7C84b728335247C6fBDaE1bB8";
        _masterPrivateKey = (_configuration["BlockchainSettings:MasterPrivateKey"] ?? string.Empty).Trim();
        _network = _configuration["BlockchainSettings:Network"]
            ?? "Ethereum Sepolia Testnet";
        _explorerUrl = _configuration["BlockchainSettings:ExplorerUrl"]
            ?? "https://sepolia.etherscan.io/tx/";
    }

    /// <summary>
    /// Chuẩn hóa nội dung hợp đồng thành JSON chuẩn tắc và tính toán mã băm Keccak-256
    /// </summary>
    public string ComputeCanonicalContractHash(HopDongThue contract)
    {
        var canonicalData = new
        {
            maHopDong = contract.MaHopDong?.Trim().ToUpperInvariant() ?? string.Empty,
            phongTroId = contract.PhongTroId ?? string.Empty,
            chuTroId = contract.ChuTroId ?? string.Empty,
            sinhVienId = contract.SinhVienId ?? string.Empty,
            soCCCD = contract.SoCCCD?.Trim() ?? string.Empty,
            giaThueThang = contract.GiaThueThang,
            tienDatCoc = contract.TienDatCoc,
            donGiaDien = contract.DonGiaDienThoaThuan ?? 3500,
            donGiaNuoc = contract.DonGiaNuocThoaThuan ?? 15000,
            ngayDongTien = contract.NgayDongTienHangThang ?? 5,
            ngayBatDau = contract.NgayBatDau.ToString("yyyy-MM-dd"),
            ngayKetThuc = contract.NgayKetThuc.ToString("yyyy-MM-dd"),
            ngayKy = contract.NgayKy?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty
        };

        var json = JsonSerializer.Serialize(canonicalData);
        var utf8Bytes = Encoding.UTF8.GetBytes(json);
        var keccak = new Sha3Keccack();
        var hashBytes = keccak.CalculateHash(utf8Bytes);
        return "0x" + hashBytes.ToHex();
    }

    /// <summary>
    /// Tính toán mã băm Keccak-256 từ các byte của tệp PDF
    /// </summary>
    public string ComputeBytesHash(byte[] fileBytes)
    {
        if (fileBytes == null || fileBytes.Length == 0) return string.Empty;
        var keccak = new Sha3Keccack();
        var hashBytes = keccak.CalculateHash(fileBytes);
        return "0x" + hashBytes.ToHex();
    }

    /// <summary>
    /// Ký số ECDSA bằng Ví Master và gửi giao dịch submitSignedRecord lên Sepolia
    /// </summary>
    public async Task<BlockchainNotaryResultDto> NotarizeContractAsync(HopDongThue contract, CancellationToken ct = default)
    {
        try
        {
            var dataHashHex = !string.IsNullOrEmpty(contract.BlockchainDataHash)
                ? contract.BlockchainDataHash
                : ComputeCanonicalContractHash(contract);
            _logger.LogInformation("[Blockchain] Bắt đầu niêm phong hợp đồng {MaHopDong} với Hash: {Hash}", contract.MaHopDong, dataHashHex);

            if (string.IsNullOrWhiteSpace(_masterPrivateKey))
            {
                _logger.LogWarning("[Blockchain] Thiếu cấu hình BlockchainSettings:MasterPrivateKey trong User Secrets hoặc biến môi trường.");
                return new BlockchainNotaryResultDto
                {
                    ThanhCong = false,
                    ThongBao = "Chưa cấu hình khóa ví hệ thống (BlockchainSettings:MasterPrivateKey) trong User Secrets hoặc biến môi trường."
                };
            }

            var account = new Account(_masterPrivateKey);
            var web3 = new Web3(account, _rpcUrl);

            var dataHashBytes = dataHashHex.HexToByteArray();
            if (dataHashBytes.Length != 32)
            {
                return new BlockchainNotaryResultDto
                {
                    ThanhCong = false,
                    ThongBao = "Mã băm hợp đồng không đúng chuẩn bytes32."
                };
            }

            var ethContract = web3.Eth.GetContract(ContractAbi, _contractAddress);
            var recordsFunction = ethContract.GetFunction("records");

            // 1. Kiểm tra 0 Gas: xem mã Hash này đã tồn tại trên Smart Contract chưa (Anti-Drain)
            try
            {
                var existingRecord = await recordsFunction.CallDeserializingToObjectAsync<OnChainSignedRecordDto>(dataHashBytes);
                if (existingRecord != null && existingRecord.Timestamp > 0 && !string.IsNullOrEmpty(existingRecord.Signer) && existingRecord.Signer != "0x0000000000000000000000000000000000000000")
                {
                    _logger.LogInformation("[Blockchain Anti-Drain] Hợp đồng {MaHopDong} đã tồn tại On-Chain lúc {Timestamp}", contract.MaHopDong, existingRecord.Timestamp);
                    var unixSec = (long)existingRecord.Timestamp;
                    var timestamp = DateTimeOffset.FromUnixTimeSeconds(unixSec).UtcDateTime;

                    return new BlockchainNotaryResultDto
                    {
                        ThanhCong = true,
                        ThongBao = "Hợp đồng này đã được bảo chứng bất biến trên Blockchain từ trước (Tiết kiệm 100% phí Gas)!",
                        TransactionHash = contract.BlockchainTxHash ?? "On-Chain Verified",
                        DataHash = dataHashHex,
                        BlockNumber = contract.BlockchainBlockNumber ?? 0,
                        Signer = existingRecord.Signer,
                        Timestamp = timestamp,
                        Network = _network,
                        ExplorerUrl = !string.IsNullOrEmpty(contract.BlockchainTxHash) ? _explorerUrl + contract.BlockchainTxHash : null
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Chưa tìm thấy record trên chain, tiếp tục ký mới.");
            }

            // 2. Tạo chữ ký ECDSA theo chuẩn Ethereum Message Prefix: \x19Ethereum Signed Message:\n32 + dataHash
            var messageSigner = new EthereumMessageSigner();
            var signatureHex = messageSigner.Sign(dataHashBytes, new EthECKey(_masterPrivateKey));
            var signatureBytes = signatureHex.HexToByteArray();

            // 3. Gửi transaction submitSignedRecord(dataHash, signature) lên mạng Sepolia
            var submitFunction = ethContract.GetFunction("submitSignedRecord");

            Nethereum.Hex.HexTypes.HexBigInteger gasLimit;
            try
            {
                var est = await submitFunction.EstimateGasAsync(account.Address, null, null, dataHashBytes, signatureBytes);
                gasLimit = new Nethereum.Hex.HexTypes.HexBigInteger(BigInteger.Max(est.Value + 40000, 150000));
            }
            catch
            {
                gasLimit = new Nethereum.Hex.HexTypes.HexBigInteger(200000);
            }

            _logger.LogInformation("[Blockchain] Đang gửi transaction lên mạng Sepolia với GasLimit: {Gas}...", gasLimit.Value);
            var receipt = await submitFunction.SendTransactionAndWaitForReceiptAsync(
                from: account.Address,
                gas: gasLimit,
                value: null,
                receiptRequestCancellationToken: null,
                dataHashBytes,
                signatureBytes);

            if (receipt == null || receipt.Status.Value == 0)
            {
                _logger.LogError("[Blockchain] Transaction thất bại hoặc bị revert: {TxHash}", receipt?.TransactionHash);
                return new BlockchainNotaryResultDto
                {
                    ThanhCong = false,
                    ThongBao = "Giao dịch Smart Contract bị từ chối trên mạng Sepolia (Revert)."
                };
            }

            _logger.LogInformation("[Blockchain] Niêm phong thành công! TxHash: {TxHash}, Block: {Block}", receipt.TransactionHash, receipt.BlockNumber.Value);

            var blockNumber = (int)receipt.BlockNumber.Value;
            var now = DateTime.UtcNow;

            return new BlockchainNotaryResultDto
            {
                ThanhCong = true,
                ThongBao = "Niêm phong hợp đồng lên Ethereum Sepolia thành công!",
                TransactionHash = receipt.TransactionHash,
                DataHash = dataHashHex,
                BlockNumber = blockNumber,
                Signer = account.Address,
                Timestamp = now,
                Network = _network,
                ExplorerUrl = _explorerUrl + receipt.TransactionHash
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Blockchain] Lỗi ngoại lệ khi niêm phong hợp đồng: {Message}", ex.Message);
            return new BlockchainNotaryResultDto
            {
                ThanhCong = false,
                ThongBao = "Lỗi kết nối Blockchain: " + ex.Message
            };
        }
    }

    /// <summary>
    /// Tra cứu tính toàn vẹn của hợp đồng trực tiếp trên Smart Contract Sepolia (0 Gas)
    /// </summary>
    public async Task<BlockchainVerifyResultDto> VerifyHashAsync(string dataHash, CancellationToken ct = default)
    {
        try
        {
            var hashClean = dataHash.Trim();
            if (!hashClean.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                hashClean = "0x" + hashClean;
            }

            var hashBytes = hashClean.HexToByteArray();
            if (hashBytes.Length != 32)
            {
                return new BlockchainVerifyResultDto
                {
                    TonTaiOnChain = false,
                    HopLe = false,
                    ThongBao = "Mã băm không đúng định dạng bytes32 (phải có 64 ký tự hex kèm tiền tố 0x)."
                };
            }

            var web3 = new Web3(_rpcUrl);
            var contract = web3.Eth.GetContract(ContractAbi, _contractAddress);
            var recordsFunction = contract.GetFunction("records");

            var record = await recordsFunction.CallDeserializingToObjectAsync<OnChainSignedRecordDto>(hashBytes);

            string? resolvedTxHash = null;
            long? resolvedBlockNumber = null;

            if (record == null || record.Timestamp == 0 || string.IsNullOrEmpty(record.Signer) || record.Signer == "0x0000000000000000000000000000000000000000")
            {
                // Thử kiểm tra xem hashClean có phải là Transaction Hash (TxHash) hay không
                // 1. Tìm trong DB trước
                var hdByTx = await _context.HopDongThues
                    .Include(h => h.PhongTro)
                    .Include(h => h.ChuTro)
                    .Include(h => h.SinhVien)
                    .FirstOrDefaultAsync(h => h.BlockchainTxHash == hashClean && !h.IsDeleted, ct);

                if (hdByTx != null && !string.IsNullOrEmpty(hdByTx.BlockchainDataHash))
                {
                    var dataHashClean = hdByTx.BlockchainDataHash.Trim();
                    if (!dataHashClean.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) dataHashClean = "0x" + dataHashClean;
                    var dbHashBytes = dataHashClean.HexToByteArray();
                    record = await recordsFunction.CallDeserializingToObjectAsync<OnChainSignedRecordDto>(dbHashBytes);
                    if (record != null && record.Timestamp > 0 && !string.IsNullOrEmpty(record.Signer) && record.Signer != "0x0000000000000000000000000000000000000000")
                    {
                        hashClean = dataHashClean;
                        resolvedTxHash = hdByTx.BlockchainTxHash;
                        resolvedBlockNumber = hdByTx.BlockchainBlockNumber;
                    }
                }

                // 2. Nếu DB chưa có, truy vấn trực tiếp từ mạng Ethereum Sepolia qua TxHash
                if (record == null || record.Timestamp == 0 || string.IsNullOrEmpty(record.Signer) || record.Signer == "0x0000000000000000000000000000000000000000")
                {
                    try
                    {
                        var tx = await web3.Eth.Transactions.GetTransactionByHash.SendRequestAsync(hashClean);
                        if (tx != null && !string.IsNullOrEmpty(tx.Input) && tx.Input.Length >= 74)
                        {
                            var extractedDataHash = "0x" + tx.Input.Substring(10, 64);
                            var extractedBytes = extractedDataHash.HexToByteArray();
                            var txRecord = await recordsFunction.CallDeserializingToObjectAsync<OnChainSignedRecordDto>(extractedBytes);
                            if (txRecord != null && txRecord.Timestamp > 0 && !string.IsNullOrEmpty(txRecord.Signer) && txRecord.Signer != "0x0000000000000000000000000000000000000000")
                            {
                                record = txRecord;
                                hashClean = extractedDataHash;
                                resolvedTxHash = tx.TransactionHash;
                                resolvedBlockNumber = tx.BlockNumber != null ? (long)tx.BlockNumber.Value : null;
                            }
                        }
                    }
                    catch
                    {
                        // Bỏ qua lỗi kết nối RPC tx
                    }
                }
            }

            if (record == null || record.Timestamp == 0 || string.IsNullOrEmpty(record.Signer) || record.Signer == "0x0000000000000000000000000000000000000000")
            {
                return new BlockchainVerifyResultDto
                {
                    TonTaiOnChain = false,
                    HopLe = false,
                    DataHash = hashClean,
                    ThongBao = "Dữ liệu này CHƯA TỪNG được lưu trữ hoặc đã bị chỉnh sửa, không khớp với bản gốc trên Blockchain."
                };
            }

            var unixSec = (long)record.Timestamp;
            var blockTime = DateTimeOffset.FromUnixTimeSeconds(unixSec).UtcDateTime;

            // Tra cứu thêm thông tin hợp đồng tương ứng trong TroSinhVienDb
            var hd = await _context.HopDongThues
                .Include(h => h.PhongTro)
                .Include(h => h.ChuTro)
                .Include(h => h.SinhVien)
                .FirstOrDefaultAsync(h => h.BlockchainDataHash == hashClean && !h.IsDeleted, ct);

            return new BlockchainVerifyResultDto
            {
                TonTaiOnChain = true,
                HopLe = true,
                ThongBao = "Hợp đồng HỢP PHÁP, CHÍNH CHỦ VÀ TOÀN VẸN 100% trên mạng lưới Ethereum Blockchain!",
                DataHash = hashClean,
                Signer = record.Signer,
                Timestamp = blockTime,
                TransactionHash = resolvedTxHash ?? hd?.BlockchainTxHash,
                BlockNumber = (int?)(resolvedBlockNumber ?? hd?.BlockchainBlockNumber),
                Network = _network,
                ExplorerUrl = !string.IsNullOrEmpty(resolvedTxHash ?? hd?.BlockchainTxHash) ? _explorerUrl + (resolvedTxHash ?? hd?.BlockchainTxHash) : null,

                // Metadata đối soát
                HopDongId = hd?.Id,
                MaHopDong = hd?.MaHopDong,
                TenPhong = hd?.PhongTro?.TieuDe ?? hd?.PhongTro?.MaPhong,
                TenChuTro = hd?.ChuTro?.HoTen,
                SoDienThoaiChuTro = hd?.ChuTro?.SoDienThoai,
                TenSinhVien = hd?.HoTenKhaiBao ?? hd?.SinhVien?.HoTen,
                SoCCCD = hd?.SoCCCD,
                GiaThueThang = hd?.GiaThueThang,
                TienDatCoc = hd?.TienDatCoc,
                NgayBatDau = hd?.NgayBatDau,
                NgayKetThuc = hd?.NgayKetThuc,
                NgayKy = hd?.NgayKy,
                DuongDanFilePdf = hd?.DuongDanFilePdf,
                TepPdfTenGoc = hd?.TepPdfTenGoc,
                TepPdfDungLuong = hd?.TepPdfDungLuong
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Blockchain Verify] Lỗi tra cứu hash {Hash}: {Message}", dataHash, ex.Message);
            return new BlockchainVerifyResultDto
            {
                TonTaiOnChain = false,
                HopLe = false,
                ThongBao = "Lỗi tra cứu Blockchain: " + ex.Message
            };
        }
    }
}

/// <summary>
/// Cấu trúc ánh xạ từ tuple trả về của Smart Contract: (bytes32 dataHash, address signer, uint256 timestamp)
/// </summary>
[Nethereum.ABI.FunctionEncoding.Attributes.FunctionOutput]
public class OnChainSignedRecordDto : Nethereum.ABI.FunctionEncoding.Attributes.IFunctionOutputDTO
{
    [Nethereum.ABI.FunctionEncoding.Attributes.Parameter("bytes32", "dataHash", 1)]
    public byte[] DataHash { get; set; } = Array.Empty<byte>();

    [Nethereum.ABI.FunctionEncoding.Attributes.Parameter("address", "signer", 2)]
    public string Signer { get; set; } = string.Empty;

    [Nethereum.ABI.FunctionEncoding.Attributes.Parameter("uint256", "timestamp", 3)]
    public BigInteger Timestamp { get; set; }
}
