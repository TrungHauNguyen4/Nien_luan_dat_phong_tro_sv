using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Features.Admin.BaoCaoViPham;

public record DanhSachBaoCaoViPhamResultDto(
    string ThongBao,
    int TongSoLuong,
    IReadOnlyList<BaoCaoViPhamAdminDto> DuLieu
);

public record XuLyBaoCaoViPhamResultDto(
    string ThongBao,
    string? KetQua
);

