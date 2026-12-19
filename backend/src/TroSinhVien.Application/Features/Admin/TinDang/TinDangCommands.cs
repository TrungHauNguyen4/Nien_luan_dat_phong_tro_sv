using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;

namespace TroSinhVien.Application.Features.Admin.TinDang;

public record PheDuyetTinDangCommand(string Id, PheDuyetTinDangDto Dto) : IRequest<PheDuyetTinDangResultDto>;

public class PheDuyetTinDangCommandHandler : IRequestHandler<PheDuyetTinDangCommand, PheDuyetTinDangResultDto>
{
    private readonly IRepository<TinDangEntity> _tinDangRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public PheDuyetTinDangCommandHandler(
        IRepository<TinDangEntity> tinDangRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _tinDangRepo = tinDangRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<PheDuyetTinDangResultDto> Handle(PheDuyetTinDangCommand request, CancellationToken cancellationToken)
    {
        var adminId = AdminCommon.LayAdminId(_currentUser);

        var tin = await _tinDangRepo.FirstOrDefaultAsync(new TinDangTrackingSpec(request.Id), cancellationToken);
        if (tin == null)
            throw new NotFoundException("Không tìm thấy tin đăng cần phê duyệt.");

        var dto = request.Dto;
        int soNgay = dto.SoNgayHienThi > 0 ? dto.SoNgayHienThi : (tin.SoNgayHienThi > 0 ? tin.SoNgayHienThi : 30);
        tin.TrangThai = TrangThaiTinDang.DangHienThi;
        tin.NgayDuyet = DateTime.UtcNow;
        tin.NguoiDuyetId = adminId;
        tin.NgayDang = DateTime.UtcNow;
        tin.SoNgayHienThi = soNgay;
        tin.NgayHetHan = DateTime.UtcNow.AddDays(soNgay);
        tin.LyDoTuChoi = null;
        tin.GhiChuHuongDanSuaDoi = null;
        tin.UpdatedAt = DateTime.UtcNow;

        _tinDangRepo.Update(tin);
        await _uow.SaveChangesAsync(cancellationToken);

        return new PheDuyetTinDangResultDto(
            $"Đã phê duyệt tin đăng thành công! Tin sẽ hiển thị trên sàn trong vòng {soNgay} ngày.",
            tin.NgayHetHan
        );
    }
}

public record TuChoiTinDangCommand(string Id, TuChoiTinDangDto Dto) : IRequest<string>;

public class TuChoiTinDangCommandHandler : IRequestHandler<TuChoiTinDangCommand, string>
{
    private readonly IRepository<TinDangEntity> _tinDangRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public TuChoiTinDangCommandHandler(
        IRepository<TinDangEntity> tinDangRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _tinDangRepo = tinDangRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(TuChoiTinDangCommand request, CancellationToken cancellationToken)
    {
        var adminId = AdminCommon.LayAdminId(_currentUser);
        var dto = request.Dto;

        if (string.IsNullOrWhiteSpace(dto.LyDoTuChoi))
            throw new BadRequestException("Vui lòng nhập lý do từ chối tin đăng.");

        var tin = await _tinDangRepo.FirstOrDefaultAsync(new TinDangTrackingSpec(request.Id), cancellationToken);
        if (tin == null)
            throw new NotFoundException("Không tìm thấy tin đăng.");

        tin.TrangThai = TrangThaiTinDang.TuChoi;
        tin.NgayDuyet = DateTime.UtcNow;
        tin.NguoiDuyetId = adminId;
        tin.NgayDang = null;
        tin.LyDoTuChoi = dto.LyDoTuChoi;
        tin.GhiChuHuongDanSuaDoi = dto.GhiChuHuongDanSuaDoi;
        tin.UpdatedAt = DateTime.UtcNow;

        _tinDangRepo.Update(tin);
        await _uow.SaveChangesAsync(cancellationToken);

        return "Đã từ chối tin đăng và gửi phản hồi hướng dẫn sửa đổi cho chủ trọ!";
    }
}

