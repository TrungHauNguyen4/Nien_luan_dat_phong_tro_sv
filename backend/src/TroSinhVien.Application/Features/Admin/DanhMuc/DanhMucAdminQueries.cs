using MediatR;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Admin.DanhMuc;

public record LayDanhMucKhuVucAdminQuery : IRequest<IReadOnlyList<KhuVucAdminDto>>;

public class LayDanhMucKhuVucAdminQueryHandler : IRequestHandler<LayDanhMucKhuVucAdminQuery, IReadOnlyList<KhuVucAdminDto>>
{
    private readonly IRepository<KhuVuc> _khuVucRepo;

    public LayDanhMucKhuVucAdminQueryHandler(IRepository<KhuVuc> khuVucRepo)
    {
        _khuVucRepo = khuVucRepo;
    }

    public async Task<IReadOnlyList<KhuVucAdminDto>> Handle(LayDanhMucKhuVucAdminQuery request, CancellationToken cancellationToken)
    {
        var list = await _khuVucRepo.ListAsync(new KhuVucAdminListSpec(), cancellationToken);
        return list.Select(k => new KhuVucAdminDto(k.Id, k.TenPhuong, k.QuanHuyen, k.TinhThanh)).ToList();
    }
}

public record LayDanhMucTruongHocAdminQuery : IRequest<IReadOnlyList<TruongHocAdminDto>>;

public class LayDanhMucTruongHocAdminQueryHandler : IRequestHandler<LayDanhMucTruongHocAdminQuery, IReadOnlyList<TruongHocAdminDto>>
{
    private readonly IRepository<TruongHoc> _truongHocRepo;

    public LayDanhMucTruongHocAdminQueryHandler(IRepository<TruongHoc> truongHocRepo)
    {
        _truongHocRepo = truongHocRepo;
    }

    public async Task<IReadOnlyList<TruongHocAdminDto>> Handle(LayDanhMucTruongHocAdminQuery request, CancellationToken cancellationToken)
    {
        var list = await _truongHocRepo.ListAsync(new TruongHocAdminListSpec(), cancellationToken);
        return list.Select(t => new TruongHocAdminDto(t.Id, t.TenTruong, t.TenVietTat, t.DiaChi, t.KinhDo, t.ViDo, t.BanDoX, t.BanDoY)).ToList();
    }
}

public record LayDanhMucTienIchAdminQuery : IRequest<IReadOnlyList<TienIchAdminDto>>;

public class LayDanhMucTienIchAdminQueryHandler : IRequestHandler<LayDanhMucTienIchAdminQuery, IReadOnlyList<TienIchAdminDto>>
{
    private readonly IRepository<TienIch> _tienIchRepo;

    public LayDanhMucTienIchAdminQueryHandler(IRepository<TienIch> tienIchRepo)
    {
        _tienIchRepo = tienIchRepo;
    }

    public async Task<IReadOnlyList<TienIchAdminDto>> Handle(LayDanhMucTienIchAdminQuery request, CancellationToken cancellationToken)
    {
        var list = await _tienIchRepo.ListAsync(new TienIchAdminListSpec(), cancellationToken);
        return list.Select(t => new TienIchAdminDto(t.Id, t.MaTienIch, t.TenTienIch, t.IconName)).ToList();
    }
}

