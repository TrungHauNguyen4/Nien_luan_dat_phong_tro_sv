using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.SinhVien.HopDong;

public record LayDanhSachHopDongLuuTruQuery : IRequest<IReadOnlyList<HopDongThueChiTietDto>>;

public class LayDanhSachHopDongLuuTruQueryHandler : IRequestHandler<LayDanhSachHopDongLuuTruQuery, IReadOnlyList<HopDongThueChiTietDto>>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDanhSachHopDongLuuTruQueryHandler(IRepository<HopDongThue> hopDongRepo, ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<HopDongThueChiTietDto>> Handle(LayDanhSachHopDongLuuTruQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var list = await _hopDongRepo.ListAsync(new HopDongSinhVienLuuTruSpec(sinhVienId), cancellationToken);
        return list.Select(SinhVienCommon.MapToHopDongDto).ToList();
    }
}

public record LayChiTietHopDongSinhVienQuery(string Id) : IRequest<HopDongThueChiTietDto>;

public class LayChiTietHopDongSinhVienQueryHandler : IRequestHandler<LayChiTietHopDongSinhVienQuery, HopDongThueChiTietDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly ICurrentUserService _currentUser;

    public LayChiTietHopDongSinhVienQueryHandler(IRepository<HopDongThue> hopDongRepo, ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _currentUser = currentUser;
    }

    public async Task<HopDongThueChiTietDto> Handle(LayChiTietHopDongSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienChiTietSpec(request.Id, sinhVienId), cancellationToken);

        if (contract == null)
            throw new NotFoundException("Không tìm thấy hợp đồng này của bạn.");

        return SinhVienCommon.MapToHopDongDto(contract);
    }
}

public record XemTepPdfHopDongSinhVienQuery(string Id) : IRequest<TepPdfSinhVienResultDto>;

public class XemTepPdfHopDongSinhVienQueryHandler : IRequestHandler<XemTepPdfHopDongSinhVienQuery, TepPdfSinhVienResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IFileStorageService _fileStorage;

    public XemTepPdfHopDongSinhVienQueryHandler(
        IRepository<HopDongThue> hopDongRepo,
        ICurrentUserService currentUser,
        IFileStorageService fileStorage)
    {
        _hopDongRepo = hopDongRepo;
        _currentUser = currentUser;
        _fileStorage = fileStorage;
    }

    public async Task<TepPdfSinhVienResultDto> Handle(XemTepPdfHopDongSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienChiTietSpec(request.Id, sinhVienId), cancellationToken);

        var pdfPath = HopDongMetaSerializer.GetPurePdfPath(contract?.DuongDanFilePdf);
        if (contract == null || string.IsNullOrWhiteSpace(pdfPath))
            throw new NotFoundException("Không tìm thấy tệp PDF hợp đồng hợp lệ của bạn.");

        var fullPath = _fileStorage.GetPhysicalPath(pdfPath);
        if (!_fileStorage.Exists(pdfPath))
            throw new NotFoundException("Tệp vật lý không tồn tại trên máy chủ.");

        var safeAsciiName = Path.GetFileName(fullPath);
        var rawName = !string.IsNullOrWhiteSpace(contract.TepPdfTenGoc)
            ? contract.TepPdfTenGoc
            : safeAsciiName;
        var encodedName = Uri.EscapeDataString(rawName);

        return new TepPdfSinhVienResultDto(fullPath, safeAsciiName, encodedName);
    }
}

public record LayHopDongHienTaiSinhVienQuery : IRequest<HopDongHienTaiResultDto>;

public class LayHopDongHienTaiSinhVienQueryHandler : IRequestHandler<LayHopDongHienTaiSinhVienQuery, HopDongHienTaiResultDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly ICurrentUserService _currentUser;

    public LayHopDongHienTaiSinhVienQueryHandler(IRepository<HopDongThue> hopDongRepo, ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _currentUser = currentUser;
    }

    public async Task<HopDongHienTaiResultDto> Handle(LayHopDongHienTaiSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienHienTaiSpec(sinhVienId), cancellationToken);

        if (contract == null)
        {
            return new HopDongHienTaiResultDto(
                false,
                "Bạn chưa có hợp đồng thuê nào đang hoạt động.",
                null
            );
        }

        return new HopDongHienTaiResultDto(
            true,
            "Lấy thông tin hợp đồng hiện tại thành công!",
            SinhVienCommon.MapToHopDongDto(contract)
        );
    }
}

public record LayBienBanBanGiaoQuery : IRequest<BienBanBanGiaoChiTietDto?>;

public class LayBienBanBanGiaoQueryHandler : IRequestHandler<LayBienBanBanGiaoQuery, BienBanBanGiaoChiTietDto?>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly ICurrentUserService _currentUser;

    public LayBienBanBanGiaoQueryHandler(IRepository<HopDongThue> hopDongRepo, ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _currentUser = currentUser;
    }

    public async Task<BienBanBanGiaoChiTietDto?> Handle(LayBienBanBanGiaoQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var contract = await _hopDongRepo.FirstOrDefaultAsync(new HopDongSinhVienActiveTrackingSpec(sinhVienId), cancellationToken);

        if (contract?.BienBanBanGiao == null)
            return null;

        return ThietBiBanGiaoSerializer.ToBienBanDto(contract.BienBanBanGiao);
    }
}

