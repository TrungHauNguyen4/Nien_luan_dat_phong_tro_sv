using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Features.ChuTro.PhanAnh;

public record DanhSachPhanAnhChuTroResultDto(
    int TongSoLuong,
    int SoChuaGiaiQuyet,
    IReadOnlyList<PhanAnhSuCoDto> DuLieu
);

public record MoTroChuyenResultDto(
    string ThongBao,
    string Id,
    PhanAnhSuCoDto DuLieu
);

public record ThemBinhLuanPhanAnhResultDto(
    string ThongBao,
    string BinhLuanId,
    BinhLuanPhanAnhDto DuLieu
);

public record CapNhatTrangThaiPhanAnhResultDto(
    string ThongBao,
    string TrangThai
);

