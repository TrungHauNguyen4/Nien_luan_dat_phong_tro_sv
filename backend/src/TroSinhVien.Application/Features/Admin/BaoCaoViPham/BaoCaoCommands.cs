using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using BaoCaoViPhamEntity = TroSinhVien.Domain.Entities.BaoCaoViPham;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;

namespace TroSinhVien.Application.Features.Admin.BaoCaoViPham;

public record XuLyBaoCaoViPhamCommand(string Id, XuLyBaoCaoViPhamDto Dto) : IRequest<XuLyBaoCaoViPhamResultDto>;

public class XuLyBaoCaoViPhamCommandHandler : IRequestHandler<XuLyBaoCaoViPhamCommand, XuLyBaoCaoViPhamResultDto>
{
    private readonly IRepository<BaoCaoViPhamEntity> _baoCaoRepo;
    private readonly IRepository<TinDangEntity> _tinDangRepo;
    private readonly IUnitOfWork _uow;

    public XuLyBaoCaoViPhamCommandHandler(
        IRepository<BaoCaoViPhamEntity> baoCaoRepo,
        IRepository<TinDangEntity> tinDangRepo,
        IUnitOfWork uow)
    {
        _baoCaoRepo = baoCaoRepo;
        _tinDangRepo = tinDangRepo;
        _uow = uow;
    }

    public async Task<XuLyBaoCaoViPhamResultDto> Handle(XuLyBaoCaoViPhamCommand request, CancellationToken cancellationToken)
    {
        var report = await _baoCaoRepo.FirstOrDefaultAsync(new BaoCaoViPhamTrackingSpec(request.Id), cancellationToken);
        if (report == null)
            throw new NotFoundException("Không tìm thấy báo cáo vi phạm.");

        var dto = request.Dto;
        report.DaXuLy = true;

        bool goTin = (dto.GoTinDang.HasValue && dto.GoTinDang.Value)
            || (!string.IsNullOrEmpty(dto.HanhDong) && dto.HanhDong.Equals("GoTinDang", StringComparison.OrdinalIgnoreCase));

        if (goTin)
        {
            report.KetQuaXuLy = "[Đã gỡ tin] " + (string.IsNullOrWhiteSpace(dto.KetQuaXuLy) ? "Gỡ tin đăng vi phạm quy chế cộng đồng." : dto.KetQuaXuLy);

            var tin = await _tinDangRepo.FirstOrDefaultAsync(new TinDangPhongTroTrackingSpec(report.PhongTroId), cancellationToken);
            if (tin != null)
            {
                tin.TrangThai = TrangThaiTinDang.TuChoi;
                tin.NgayDang = null;
                tin.LyDoTuChoi = "Tin đăng bị gỡ do vi phạm: " + report.LyDo;
                tin.UpdatedAt = DateTime.UtcNow;
                _tinDangRepo.Update(tin);
            }
        }
        else
        {
            report.KetQuaXuLy = "[Bác bỏ] " + (string.IsNullOrWhiteSpace(dto.KetQuaXuLy) ? "Báo cáo không đủ căn cứ vi phạm." : dto.KetQuaXuLy);
        }

        _baoCaoRepo.Update(report);
        await _uow.SaveChangesAsync(cancellationToken);

        return new XuLyBaoCaoViPhamResultDto(
            "Đã xử lý báo cáo vi phạm thành công!",
            report.KetQuaXuLy
        );
    }
}

