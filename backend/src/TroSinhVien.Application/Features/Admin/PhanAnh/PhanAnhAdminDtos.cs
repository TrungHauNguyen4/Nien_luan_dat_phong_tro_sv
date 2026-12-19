using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Features.Admin.PhanAnh;

public record DanhSachPhanAnhAdminResultDto(
    string ThongBao,
    int TongSoLuong,
    IReadOnlyList<PhanAnhSuCoDto> DuLieu
);

