using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Auth.Queries;

public record LayThongTinCaNhanQuery : IRequest<NguoiDungDto>;

public sealed class LayThongTinCaNhanHandler : IRequestHandler<LayThongTinCaNhanQuery, NguoiDungDto>
{
    private readonly IRepository<NguoiDung> _nguoiDungs;
    private readonly ICurrentUserService _currentUser;

    public LayThongTinCaNhanHandler(IRepository<NguoiDung> nguoiDungs, ICurrentUserService currentUser)
    {
        _nguoiDungs = nguoiDungs;
        _currentUser = currentUser;
    }

    public async Task<NguoiDungDto> Handle(LayThongTinCaNhanQuery request, CancellationToken ct)
    {
        var userId = AuthMapper.LayUserId(_currentUser);
        var nguoiDung = await _nguoiDungs.FirstOrDefaultAsync(new NguoiDungTheoIdSpec(userId, true, false), ct)
            ?? throw new NotFoundException("Không tìm thấy thông tin tài khoản.");

        return AuthMapper.ToDto(nguoiDung);
    }
}

