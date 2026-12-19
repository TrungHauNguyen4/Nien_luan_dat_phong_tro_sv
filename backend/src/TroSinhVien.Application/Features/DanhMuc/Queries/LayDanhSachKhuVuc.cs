using MediatR;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.DanhMuc.Queries;

public record KhuVucDto(string Id, string TenPhuong, string QuanHuyen, string TinhThanh);

public record LayDanhSachKhuVucQuery : IRequest<IReadOnlyList<KhuVucDto>>;

internal sealed class KhuVucTheoQuanPhuongSpec : BaseSpecification<KhuVuc>
{
    public KhuVucTheoQuanPhuongSpec()
    {
        OrderBy(k => k.QuanHuyen);
        OrderBy(k => k.TenPhuong);
    }
}

public sealed class LayDanhSachKhuVucHandler : IRequestHandler<LayDanhSachKhuVucQuery, IReadOnlyList<KhuVucDto>>
{
    private readonly IRepository<KhuVuc> _repository;

    public LayDanhSachKhuVucHandler(IRepository<KhuVuc> repository) => _repository = repository;

    public async Task<IReadOnlyList<KhuVucDto>> Handle(LayDanhSachKhuVucQuery request, CancellationToken cancellationToken)
    {
        var items = await _repository.ListAsync(new KhuVucTheoQuanPhuongSpec(), cancellationToken);
        return items.Select(k => new KhuVucDto(k.Id, k.TenPhuong, k.QuanHuyen, k.TinhThanh)).ToList();
    }
}

