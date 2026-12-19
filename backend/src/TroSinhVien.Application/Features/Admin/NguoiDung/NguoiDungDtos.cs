using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Features.Admin.NguoiDung;

public record DanhSachNguoiDungAdminResultDto(
    string ThongBao,
    int TongSoLuong,
    int TrangHienTai,
    int SoLuongMoiTrang,
    IReadOnlyList<NguoiDungAdminDto> DuLieu
);

public record TaoNguoiDungAdminResultDto(
    string ThongBao,
    string UserId
);

public record DoiTrangThaiTaiKhoanResultDto(
    string ThongBao,
    int TrangThaiMoi
);

public record CapNhatNguoiDungAdminResultDto(
    string ThongBao,
    object DuLieu
);

