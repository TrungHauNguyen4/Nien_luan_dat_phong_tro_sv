using MediatR;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.DanhMuc.Queries;

public record TienIchDto(string Id, string MaTienIch, string TenTienIch, string IconName);

public record LayDanhSachTienIchQuery : IRequest<IReadOnlyList<TienIchDto>>;

internal sealed class TienIchTheoTenSpec : BaseSpecification<TienIch>
{
    public TienIchTheoTenSpec() => OrderBy(t => t.TenTienIch);
}

public sealed class LayDanhSachTienIchHandler : IRequestHandler<LayDanhSachTienIchQuery, IReadOnlyList<TienIchDto>>
{
    private readonly IRepository<TienIch> _repository;

    public LayDanhSachTienIchHandler(IRepository<TienIch> repository) => _repository = repository;

    public async Task<IReadOnlyList<TienIchDto>> Handle(LayDanhSachTienIchQuery request, CancellationToken cancellationToken)
    {
        var items = await _repository.ListAsync(new TienIchTheoTenSpec(), cancellationToken);
        return items.Select(t => new TienIchDto(t.Id, t.MaTienIch, t.TenTienIch, t.IconName)).ToList();
    }
}

