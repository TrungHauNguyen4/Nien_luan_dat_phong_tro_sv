using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Specifications;

namespace TroSinhVien.Application.Features.SinhVien.DanhGia;

public sealed class DanhGiaSinhVienListSpec : BaseSpecification<DanhGiaPhongTro>
{
    public DanhGiaSinhVienListSpec(string sinhVienId)
    {
        Where(d => d.SinhVienId == sinhVienId && !d.IsDeleted);
        Include(d => d.PhongTro!);
        Include(d => d.SinhVien!);
        OrderByDescending(d => d.CreatedAt);
    }
}

public sealed class DanhGiaPhongTroApprovedSpec : BaseSpecification<DanhGiaPhongTro>
{
    public DanhGiaPhongTroApprovedSpec(string phongTroId)
    {
        Where(d => d.PhongTroId == phongTroId && d.DaDuyet && !d.IsDeleted);
    }
}

