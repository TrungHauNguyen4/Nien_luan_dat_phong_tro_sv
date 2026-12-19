using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Domain.Interfaces;
using NguoiDungEntity = TroSinhVien.Domain.Entities.NguoiDung;

namespace TroSinhVien.Application.Features.Admin.NguoiDung;

public record LayDanhSachNguoiDungAdminQuery(
    string? VaiTro,
    int? TrangThaiTaiKhoan,
    string? TuKhoa,
    int PageNumber = 1,
    int PageSize = 15
) : IRequest<DanhSachNguoiDungAdminResultDto>;

public class LayDanhSachNguoiDungAdminQueryHandler : IRequestHandler<LayDanhSachNguoiDungAdminQuery, DanhSachNguoiDungAdminResultDto>
{
    private readonly IRepository<NguoiDungEntity> _userRepo;

    public LayDanhSachNguoiDungAdminQueryHandler(IRepository<NguoiDungEntity> userRepo)
    {
        _userRepo = userRepo;
    }

    public async Task<DanhSachNguoiDungAdminResultDto> Handle(LayDanhSachNguoiDungAdminQuery request, CancellationToken cancellationToken)
    {
        int pageNumber = request.PageNumber > 0 ? request.PageNumber : 1;
        int pageSize = request.PageSize > 0 ? request.PageSize : 15;
        int skip = (pageNumber - 1) * pageSize;

        var countSpec = new NguoiDungAdminCountSpec(request.VaiTro, request.TrangThaiTaiKhoan, request.TuKhoa);
        var total = await _userRepo.CountAsync(countSpec, cancellationToken);

        var listSpec = new NguoiDungAdminListSpec(request.VaiTro, request.TrangThaiTaiKhoan, request.TuKhoa, skip, pageSize);
        var list = await _userRepo.ListAsync(listSpec, cancellationToken);

        var dtos = list.Select(u => new NguoiDungAdminDto
        {
            Id = u.Id,
            HoTen = u.HoTen,
            Email = u.Email,
            SoDienThoai = u.SoDienThoai,
            VaiTro = u.VaiTro.ToString(),
            TrangThaiTaiKhoan = u.TrangThaiTaiKhoan,
            TrangThaiHoatDong = u.TrangThaiHoatDong,
            AnhDaiDien = u.AnhDaiDien,
            CreatedAt = u.CreatedAt,
            SoPhongDangSoHuu = u.DanhSachPhongTro.Count(p => !p.IsDeleted)
        }).ToList();

        return new DanhSachNguoiDungAdminResultDto(
            "Lấy danh sách người dùng thành công!",
            total,
            pageNumber,
            pageSize,
            dtos
        );
    }
}

