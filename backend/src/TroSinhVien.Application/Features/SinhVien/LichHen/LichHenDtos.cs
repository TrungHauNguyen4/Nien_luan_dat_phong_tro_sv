using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Features.SinhVien.LichHen;

public record DanhSachLichHenResultDto(
    string ThongBao,
    int TongSoLuong,
    IReadOnlyList<LichHenSinhVienDto> DuLieu
);

public record XacNhanLichHenResultDto(
    string ThongBao,
    bool ChuTroDaXacNhan,
    bool SinhVienDaXacNhan,
    bool CaHaiDaXacNhan
);

public record BaoCaoViPhamResultDto(
    string ThongBao,
    string BaoCaoId
);

