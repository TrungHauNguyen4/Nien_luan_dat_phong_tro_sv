using MediatR;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.DanhMuc.Queries;

/// <summary>Dùng cho GET api/danhmuc/truonghoc (kèm BanDoX/BanDoY như hành vi cũ).</summary>
public record TruongHocDanhMucDto(
    string Id, string TenTruong, string TenVietTat, string? DiaChi,
    double KinhDo, double ViDo, double? BanDoX, double? BanDoY);

/// <summary>Dùng cho GET api/truonghoc.</summary>
public record TruongHocDto(
    string Id, string TenTruong, string TenVietTat, string? DiaChi, double KinhDo, double ViDo);

public record LayDanhMucTruongHocQuery : IRequest<IReadOnlyList<TruongHocDanhMucDto>>;
public record LayDanhSachTruongHocQuery : IRequest<IReadOnlyList<TruongHocDto>>;

internal sealed class TruongHocTheoTenSpec : BaseSpecification<TruongHoc>
{
    public TruongHocTheoTenSpec() => OrderBy(t => t.TenTruong);
}

internal sealed class TruongHocKhongSapXepSpec : BaseSpecification<TruongHoc> { }

public sealed class LayDanhMucTruongHocHandler : IRequestHandler<LayDanhMucTruongHocQuery, IReadOnlyList<TruongHocDanhMucDto>>
{
    private readonly IRepository<TruongHoc> _repository;

    public LayDanhMucTruongHocHandler(IRepository<TruongHoc> repository) => _repository = repository;

    public async Task<IReadOnlyList<TruongHocDanhMucDto>> Handle(LayDanhMucTruongHocQuery request, CancellationToken cancellationToken)
    {
        var items = await _repository.ListAsync(new TruongHocTheoTenSpec(), cancellationToken);
        return items.Select(t => new TruongHocDanhMucDto(
            t.Id, t.TenTruong, t.TenVietTat, t.DiaChi, t.KinhDo, t.ViDo, t.BanDoX, t.BanDoY)).ToList();
    }
}

public sealed class LayDanhSachTruongHocHandler : IRequestHandler<LayDanhSachTruongHocQuery, IReadOnlyList<TruongHocDto>>
{
    private readonly IRepository<TruongHoc> _repository;

    public LayDanhSachTruongHocHandler(IRepository<TruongHoc> repository) => _repository = repository;

    public async Task<IReadOnlyList<TruongHocDto>> Handle(LayDanhSachTruongHocQuery request, CancellationToken cancellationToken)
    {
        // Hành vi cũ: không sắp xếp
        var items = await _repository.ListAsync(new TruongHocKhongSapXepSpec(), cancellationToken);
        return items.Select(t => new TruongHocDto(t.Id, t.TenTruong, t.TenVietTat, t.DiaChi, t.KinhDo, t.ViDo)).ToList();
    }
}

