using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Admin.PhanAnh;

public record PhanHoiPhanAnhAdminCommand(string Id, ThemBinhLuanDto Dto) : IRequest<string>;

public class PhanHoiPhanAnhAdminCommandHandler : IRequestHandler<PhanHoiPhanAnhAdminCommand, string>
{
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<BinhLuanPhanAnh> _binhLuanRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public PhanHoiPhanAnhAdminCommandHandler(
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<BinhLuanPhanAnh> binhLuanRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _phanAnhRepo = phanAnhRepo;
        _binhLuanRepo = binhLuanRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(PhanHoiPhanAnhAdminCommand request, CancellationToken cancellationToken)
    {
        var adminId = AdminCommon.LayAdminId(_currentUser);
        var dto = request.Dto;

        if (string.IsNullOrWhiteSpace(dto.NoiDung))
            throw new BadRequestException("Nội dung phản hồi không được để trống.");

        var ticket = await _phanAnhRepo.FirstOrDefaultAsync(new PhanAnhQuanTriTrackingSpec(request.Id), cancellationToken);
        if (ticket == null)
            throw new NotFoundException("Không tìm thấy phiếu phản ánh.");

        var comment = new BinhLuanPhanAnh
        {
            Id = Guid.NewGuid().ToString(),
            PhanAnhSuCoId = ticket.Id,
            NguoiGuiId = adminId,
            NoiDung = "[Ban Quản Trị] " + dto.NoiDung.Trim(),
            AnhDinhKemUrl = dto.AnhDinhKemUrl,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = adminId
        };

        ticket.TrangThai = TrangThaiPhanAnh.DangXuLy;
        ticket.UpdatedAt = DateTime.UtcNow;

        _phanAnhRepo.Update(ticket);
        await _binhLuanRepo.AddAsync(comment, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return "Quản trị viên đã gửi phản hồi can thiệp thành công!";
    }
}

