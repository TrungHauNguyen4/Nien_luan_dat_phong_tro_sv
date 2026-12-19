using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Features.Admin.TinDang;

public record DanhSachTinDangKiemDuyetResultDto(
    string ThongBao,
    int TongSoLuong,
    int TrangHienTai,
    int SoLuongMoiTrang,
    IReadOnlyList<TinDangKiemDuyetDto> DuLieu
);

public record PheDuyetTinDangResultDto(
    string ThongBao,
    DateTime? NgayHetHan
);

