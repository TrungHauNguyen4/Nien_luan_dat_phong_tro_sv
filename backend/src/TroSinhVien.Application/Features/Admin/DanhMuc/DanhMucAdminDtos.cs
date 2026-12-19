namespace TroSinhVien.Application.Features.Admin.DanhMuc;

public record KhuVucAdminDto(
    string Id,
    string TenPhuong,
    string QuanHuyen,
    string TinhThanh
);

public record TruongHocAdminDto(
    string Id,
    string TenTruong,
    string? TenVietTat,
    string? DiaChi,
    double KinhDo,
    double ViDo,
    double? BanDoX,
    double? BanDoY
);

public record TienIchAdminDto(
    string Id,
    string MaTienIch,
    string TenTienIch,
    string? IconName
);

