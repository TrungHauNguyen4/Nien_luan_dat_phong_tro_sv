using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Features.SinhVien.PhanAnh;

public record DanhSachPhanAnhResultDto(
    string ThongBao,
    int TongSoLuong,
    IReadOnlyList<PhanAnhSuCoDto> DuLieu
);

public record TaoPhanAnhResultDto(
    string ThongBao,
    string Id,
    string MaPhieu,
    PhanAnhSuCoDto? DuLieu
);

public record MoTroChuyenResultDto(
    string ThongBao,
    string Id,
    PhanAnhSuCoDto? DuLieu
);

public record ThemBinhLuanResultDto(
    string ThongBao,
    string BinhLuanId,
    BinhLuanPhanAnhDto DuLieu
);

