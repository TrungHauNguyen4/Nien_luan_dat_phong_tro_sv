using MediatR;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Auth.Commands;

public record XoaTaiKhoanCommand : IRequest;

public sealed class XoaTaiKhoanHandler : IRequestHandler<XoaTaiKhoanCommand>
{
    private readonly IRepository<NguoiDung> _nguoiDungs;
    private readonly IRepository<HopDongThue> _hopDongs;
    private readonly IRepository<TinDang> _tinDangs;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XoaTaiKhoanHandler(
        IRepository<NguoiDung> nguoiDungs, IRepository<HopDongThue> hopDongs, IRepository<TinDang> tinDangs,
        IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _nguoiDungs = nguoiDungs;
        _hopDongs = hopDongs;
        _tinDangs = tinDangs;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task Handle(XoaTaiKhoanCommand request, CancellationToken ct)
    {
        var userId = AuthMapper.LayUserId(_currentUser);
        var u = await _nguoiDungs.FirstOrDefaultAsync(new NguoiDungKemPhongVaHopDongSpec(userId), ct)
            ?? throw new NotFoundException("Không tìm thấy thông tin tài khoản.");

        if (u.VaiTro == VaiTroNguoiDung.SinhVien)
        {
            var coHopDongDangThue = u.DanhSachHopDongThue.Any(h => h.TrangThai == TrangThaiHopDong.DaKy && !h.IsDeleted);
            if (coHopDongDangThue)
                throw new BadRequestException("Bạn đang có hợp đồng thuê phòng hiệu lực. Vui lòng hoàn tất thủ tục trả phòng và thanh lý hợp đồng trước khi xóa tài khoản.");
        }

        if (u.VaiTro == VaiTroNguoiDung.ChuTro)
        {
            var phongIds = u.DanhSachPhongTro.Select(p => p.Id).ToList();

            if (await _hopDongs.AnyAsync(new HopDongDaKyTheoPhongSpec(phongIds), ct))
                throw new BadRequestException("Bạn đang có phòng trọ có hợp đồng thuê còn hiệu lực. Vui lòng thanh lý toàn bộ hợp đồng thuê phòng trước khi xóa tài khoản.");

            // Gỡ bỏ các tin đăng của chủ trọ
            var tinDangs = await _tinDangs.ListAsync(new TinDangTheoPhongSpec(phongIds), ct);
            foreach (var tin in tinDangs)
            {
                tin.TrangThai = TrangThaiTinDang.TuChoi;
                tin.LyDoTuChoi = "Tài khoản chủ trọ đã bị gỡ theo yêu cầu cá nhân.";
                tin.UpdatedAt = DateTime.UtcNow;
            }
        }

        // Soft delete tài khoản
        u.IsDeleted = true;
        u.TrangThaiHoatDong = false;
        u.TrangThaiTaiKhoan = 3;
        u.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
    }
}

