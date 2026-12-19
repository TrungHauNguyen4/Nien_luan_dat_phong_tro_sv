using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.SinhVien.HoaDon;

public record ThanhToanHoaDonSinhVienCommand(string Id, ThanhToanHoaDonDto Dto) : IRequest<string>;

public class ThanhToanHoaDonSinhVienCommandHandler : IRequestHandler<ThanhToanHoaDonSinhVienCommand, string>
{
    private readonly IRepository<HoaDonTienTro> _hoaDonRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public ThanhToanHoaDonSinhVienCommandHandler(
        IRepository<HoaDonTienTro> hoaDonRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _hoaDonRepo = hoaDonRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(ThanhToanHoaDonSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        var h = await _hoaDonRepo.FirstOrDefaultAsync(new HoaDonSinhVienTrackingSpec(request.Id, sinhVienId), cancellationToken);
        if (h == null)
            throw new NotFoundException("Không tìm thấy hóa đơn.");

        if (h.TrangThai == TrangThaiHoaDon.DaThanhToan)
            throw new BadRequestException("Hóa đơn này đã được thanh toán trước đó, không thể thanh toán lại.");

        h.TrangThai = TrangThaiHoaDon.DaThanhToan;
        h.NgayThanhToan = DateTime.UtcNow;
        h.PhuongThucThanhToan = request.Dto.PhuongThucThanhToan ?? "ChuyenKhoan";
        h.GhiChuThanhToan = request.Dto.GhiChu;
        h.UpdatedAt = DateTime.UtcNow;

        _hoaDonRepo.Update(h);
        await _uow.SaveChangesAsync(cancellationToken);

        return "Xác nhận thanh toán hóa đơn thành công!";
    }
}

