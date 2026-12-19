using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;

namespace TroSinhVien.Application.Features.SinhVien.LichHen;

public record XacNhanLichHenSinhVienCommand(string Id) : IRequest<XacNhanLichHenResultDto>;

public class XacNhanLichHenSinhVienCommandHandler : IRequestHandler<XacNhanLichHenSinhVienCommand, XacNhanLichHenResultDto>
{
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XacNhanLichHenSinhVienCommandHandler(
        IRepository<YeuCauLienHe> yeuCauRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _yeuCauRepo = yeuCauRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<XacNhanLichHenResultDto> Handle(XacNhanLichHenSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var inquiry = await _yeuCauRepo.FirstOrDefaultAsync(new LichHenSinhVienTrackingSpec(request.Id, sinhVienId), cancellationToken);
        if (inquiry == null)
            throw new NotFoundException("Không tìm thấy yêu cầu lịch hẹn xem phòng.");

        inquiry.SinhVienDaXacNhanLich = true;
        inquiry.ThoiGianSinhVienXacNhan = DateTime.UtcNow;
        inquiry.UpdatedAt = DateTime.UtcNow;

        _yeuCauRepo.Update(inquiry);
        await _uow.SaveChangesAsync(cancellationToken);

        return new XacNhanLichHenResultDto(
            "Bạn đã xác nhận lịch hẹn xem phòng thành công! Sau khi xem phòng ưng ý, bạn có thể tiến hành làm hợp đồng.",
            inquiry.ChuTroDaXacNhanLich,
            inquiry.SinhVienDaXacNhanLich,
            inquiry.ChuTroDaXacNhanLich && inquiry.SinhVienDaXacNhanLich
        );
    }
}

public record HuyLichHenSinhVienCommand(string Id) : IRequest<string>;

public class HuyLichHenSinhVienCommandHandler : IRequestHandler<HuyLichHenSinhVienCommand, string>
{
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public HuyLichHenSinhVienCommandHandler(
        IRepository<YeuCauLienHe> yeuCauRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _yeuCauRepo = yeuCauRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(HuyLichHenSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var inquiry = await _yeuCauRepo.FirstOrDefaultAsync(new LichHenSinhVienTrackingSpec(request.Id, sinhVienId), cancellationToken);
        if (inquiry == null)
            throw new NotFoundException("Không tìm thấy lịch hẹn cần hủy.");

        inquiry.TrangThai = TrangThaiLienHe.DaDong;
        inquiry.GhiChuNoiBoChuTro = (inquiry.GhiChuNoiBoChuTro + " [Sinh viên đã hủy hẹn]").Trim();
        inquiry.UpdatedAt = DateTime.UtcNow;

        _yeuCauRepo.Update(inquiry);
        await _uow.SaveChangesAsync(cancellationToken);

        return "Hủy lịch hẹn thành công!";
    }
}

public record XoaLichHenSinhVienCommand(string Id) : IRequest<string>;

public class XoaLichHenSinhVienCommandHandler : IRequestHandler<XoaLichHenSinhVienCommand, string>
{
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XoaLichHenSinhVienCommandHandler(
        IRepository<YeuCauLienHe> yeuCauRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _yeuCauRepo = yeuCauRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(XoaLichHenSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var inquiry = await _yeuCauRepo.FirstOrDefaultAsync(new LichHenSinhVienAnyTrackingSpec(request.Id, sinhVienId), cancellationToken);
        if (inquiry == null)
            throw new NotFoundException("Không tìm thấy lịch hẹn cần xóa.");

        inquiry.IsDeleted = true;
        inquiry.UpdatedAt = DateTime.UtcNow;
        _yeuCauRepo.Update(inquiry);
        await _uow.SaveChangesAsync(cancellationToken);

        return "Đã xóa lịch hẹn xem phòng thành công!";
    }
}

public record GuiBaoCaoViPhamSinhVienCommand(TaoBaoCaoViPhamDto Dto) : IRequest<BaoCaoViPhamResultDto>;

public class GuiBaoCaoViPhamSinhVienCommandHandler : IRequestHandler<GuiBaoCaoViPhamSinhVienCommand, BaoCaoViPhamResultDto>
{
    private readonly IRepository<BaoCaoViPham> _baoCaoRepo;
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public GuiBaoCaoViPhamSinhVienCommandHandler(
        IRepository<BaoCaoViPham> baoCaoRepo,
        IRepository<PhongTroEntity> phongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _baoCaoRepo = baoCaoRepo;
        _phongRepo = phongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<BaoCaoViPhamResultDto> Handle(GuiBaoCaoViPhamSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        if (string.IsNullOrWhiteSpace(dto.PhongTroId) || string.IsNullOrWhiteSpace(dto.LyDo))
            throw new BadRequestException("Mã phòng trọ và lý do báo cáo là bắt buộc.");

        if (dto.LyDo.Trim().Length > 250)
            throw new BadRequestException("Lý do báo cáo tối đa 250 ký tự.");

        var phong = await _phongRepo.GetByIdAsync(dto.PhongTroId, cancellationToken);
        if (phong == null || phong.IsDeleted)
            throw new NotFoundException("Không tìm thấy phòng trọ cần báo cáo.");

        var report = new BaoCaoViPham
        {
            Id = Guid.NewGuid().ToString(),
            PhongTroId = dto.PhongTroId,
            NguoiBaoCaoId = sinhVienId,
            LyDo = dto.LyDo,
            MoTaChiTiet = dto.MoTaChiTiet,
            DaXuLy = false,
            CreatedAt = DateTime.UtcNow
        };

        await _baoCaoRepo.AddAsync(report, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return new BaoCaoViPhamResultDto(
            "Gửi báo cáo vi phạm thành công! Ban quản trị sẽ xác minh và xử lý nghiêm các trường hợp sai lệch.",
            report.Id
        );
    }
}

