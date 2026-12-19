using MediatR;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Admin.Blockchain;

public record DuyetHoSoHopDongNiemPhongCommand(string Id) : IRequest<DuyetHoSoHopDongNiemPhongResultDto>;

public class DuyetHoSoHopDongNiemPhongCommandHandler : IRequestHandler<DuyetHoSoHopDongNiemPhongCommand, DuyetHoSoHopDongNiemPhongResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DuyetHoSoHopDongNiemPhongCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<DuyetHoSoHopDongNiemPhongResultDto> Handle(DuyetHoSoHopDongNiemPhongCommand request, CancellationToken cancellationToken)
    {
        var adminId = AdminCommon.LayAdminId(_currentUser);

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongBlockchainTrackingSpec(request.Id), cancellationToken);
        if (contract == null)
            throw new NotFoundException("Không tìm thấy hợp đồng để duyệt.");

        if (!contract.YeuCauNiemPhongBlockchain)
            throw new BadRequestException("Chủ trọ chưa gửi yêu cầu niêm phong cho hợp đồng này.");

        if (contract.DaNiemPhongBlockchain)
            throw new BadRequestException("Hợp đồng này đã được niêm phong hoàn tất trên Blockchain.");

        contract.AdminDaDuyetNiemPhong = true;
        contract.NgayAdminDuyetNiemPhong = DateTime.UtcNow;
        contract.NguoiDuyetNiemPhongId = adminId;
        contract.UpdatedAt = DateTime.UtcNow;

        _hopDongRepo.Update(contract);
        await _uow.SaveChangesAsync(cancellationToken);

        return new DuyetHoSoHopDongNiemPhongResultDto(
            true,
            $"Đã duyệt hồ sơ hợp đồng {contract.MaHopDong} thành công! Nút Niêm phong Blockchain đã được kích hoạt sẵn sàng ký số on-chain.",
            contract.Id,
            contract.MaHopDong,
            contract.AdminDaDuyetNiemPhong,
            contract.DaNiemPhongBlockchain
        );
    }
}

public record TienHanhNiemPhongBlockchainCommand(string Id) : IRequest<TienHanhNiemPhongBlockchainResultDto>;

public class TienHanhNiemPhongBlockchainCommandHandler : IRequestHandler<TienHanhNiemPhongBlockchainCommand, TienHanhNiemPhongBlockchainResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IBlockchainNotaryService _blockchainService;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public TienHanhNiemPhongBlockchainCommandHandler(
        IRepository<HopDongThue> hopDongRepo,
        IBlockchainNotaryService blockchainService,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _blockchainService = blockchainService;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<TienHanhNiemPhongBlockchainResultDto> Handle(TienHanhNiemPhongBlockchainCommand request, CancellationToken cancellationToken)
    {
        AdminCommon.LayAdminId(_currentUser);

        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongBlockchainTrackingSpec(request.Id), cancellationToken);
        if (contract == null)
            throw new NotFoundException("Không tìm thấy hợp đồng để niêm phong.");

        if (!contract.AdminDaDuyetNiemPhong)
            throw new BadRequestException("Hồ sơ hợp đồng phải được Admin duyệt trước khi tiến hành ký số niêm phong.");

        if (contract.DaNiemPhongBlockchain && !string.IsNullOrEmpty(contract.BlockchainTxHash))
        {
            return new TienHanhNiemPhongBlockchainResultDto(
                true,
                "Hợp đồng này đã được niêm phong On-Chain từ trước.",
                contract.Id,
                contract.MaHopDong,
                contract.DaNiemPhongBlockchain,
                contract.BlockchainTxHash,
                contract.BlockchainDataHash,
                contract.BlockchainBlockNumber,
                contract.BlockchainSigner,
                contract.BlockchainTimestamp,
                null,
                true
            );
        }

        var res = await _blockchainService.NotarizeContractAsync(contract, cancellationToken);
        if (!res.ThanhCong)
        {
            throw new BadGatewayException(res.ThongBao ?? "Ký số và gửi giao dịch Blockchain thất bại. Vui lòng kiểm tra lại kết nối Sepolia.");
        }

        contract.DaNiemPhongBlockchain = true;
        contract.BlockchainTxHash = res.TransactionHash;
        contract.BlockchainDataHash = res.DataHash;
        contract.BlockchainBlockNumber = res.BlockNumber;
        contract.BlockchainSigner = res.Signer;
        contract.BlockchainTimestamp = res.Timestamp ?? DateTime.UtcNow;
        contract.BlockchainNetwork = res.Network;
        contract.UpdatedAt = DateTime.UtcNow;

        _hopDongRepo.Update(contract);
        await _uow.SaveChangesAsync(cancellationToken);

        return new TienHanhNiemPhongBlockchainResultDto(
            true,
            $"Niêm phong hợp đồng {contract.MaHopDong} lên Ethereum Sepolia thành công! Giao dịch được lưu vĩnh viễn tại Block #{res.BlockNumber}.",
            contract.Id,
            contract.MaHopDong,
            contract.DaNiemPhongBlockchain,
            res.TransactionHash,
            res.DataHash,
            res.BlockNumber,
            res.Signer,
            res.Timestamp,
            res.ExplorerUrl,
            false
        );
    }
}

public record XacThucFileHopDongCongKhaiCommand(byte[] FileBytes, string FileName, long FileSize) : IRequest<XacThucFileHopDongResultDto>;

public class XacThucFileHopDongCongKhaiCommandHandler : IRequestHandler<XacThucFileHopDongCongKhaiCommand, XacThucFileHopDongResultDto>
{
    private readonly IBlockchainNotaryService _blockchainService;

    public XacThucFileHopDongCongKhaiCommandHandler(IBlockchainNotaryService blockchainService)
    {
        _blockchainService = blockchainService;
    }

    public async Task<XacThucFileHopDongResultDto> Handle(XacThucFileHopDongCongKhaiCommand request, CancellationToken cancellationToken)
    {
        var fileHash = _blockchainService.ComputeBytesHash(request.FileBytes);
        var result = await _blockchainService.VerifyHashAsync(fileHash, cancellationToken);

        return new XacThucFileHopDongResultDto(
            result.HopLe,
            result,
            fileHash,
            request.FileName,
            request.FileSize
        );
    }
}

