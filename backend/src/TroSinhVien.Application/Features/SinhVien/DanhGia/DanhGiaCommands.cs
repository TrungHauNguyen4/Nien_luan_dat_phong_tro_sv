using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;
using PhongTroEntity = TroSinhVien.Domain.Entities.PhongTro;

namespace TroSinhVien.Application.Features.SinhVien.DanhGia;

public record TaoDanhGiaSinhVienCommand(TaoDanhGiaPhongTroDto Dto) : IRequest<TaoDanhGiaResultDto>;

public class TaoDanhGiaSinhVienCommandHandler : IRequestHandler<TaoDanhGiaSinhVienCommand, TaoDanhGiaResultDto>
{
    private readonly IRepository<DanhGiaPhongTro> _danhGiaRepo;
    private readonly IRepository<PhongTroEntity> _phongRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public TaoDanhGiaSinhVienCommandHandler(
        IRepository<DanhGiaPhongTro> danhGiaRepo,
        IRepository<PhongTroEntity> phongRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _danhGiaRepo = danhGiaRepo;
        _phongRepo = phongRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<TaoDanhGiaResultDto> Handle(TaoDanhGiaSinhVienCommand request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);
        var dto = request.Dto;

        var phong = await _phongRepo.GetByIdAsync(dto.PhongTroId, cancellationToken);
        if (phong == null || phong.IsDeleted)
            throw new NotFoundException("Không tìm thấy phòng trọ này.");

        var review = new DanhGiaPhongTro
        {
            Id = "DG-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            PhongTroId = dto.PhongTroId,
            SinhVienId = sinhVienId,
            SoSao = Math.Clamp(dto.SoSao, 1, 5),
            TieuDe = dto.TieuDe,
            NoiDung = dto.NoiDung,
            DiemVeSinh = dto.DiemVeSinh,
            DiemAnNinh = dto.DiemAnNinh,
            DiemGiaCa = dto.DiemGiaCa,
            DiemThaiDoChuTro = dto.DiemThaiDoChuTro,
            HinhAnhDinhKemJson = dto.HinhAnhDinhKemJson,
            DaDuyet = true,
            CreatedAt = DateTime.UtcNow
        };

        await _danhGiaRepo.AddAsync(review, cancellationToken);

        var existingReviews = await _danhGiaRepo.ListAsync(new DanhGiaPhongTroApprovedSpec(dto.PhongTroId), cancellationToken);
        var tatCaDanhGia = existingReviews.Select(d => d.SoSao).ToList();
        tatCaDanhGia.Add(review.SoSao);

        phong.TongSoDanhGia = tatCaDanhGia.Count;
        phong.DiemDanhGiaTrungBinh = Math.Round(tatCaDanhGia.Average(), 1);

        _phongRepo.Update(phong);
        await _uow.SaveChangesAsync(cancellationToken);

        return new TaoDanhGiaResultDto(
            "Cảm ơn bạn đã gửi đánh giá phòng trọ!",
            review.Id
        );
    }
}

