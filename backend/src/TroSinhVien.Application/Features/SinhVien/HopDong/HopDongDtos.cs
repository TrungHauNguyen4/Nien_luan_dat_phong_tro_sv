using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Features.SinhVien.HopDong;

public record HopDongHienTaiResultDto(
    bool CoHopDong,
    string ThongBao,
    HopDongThueChiTietDto? DuLieu
);

public record DatPhongResultDto(
    string ThongBao,
    HopDongThueChiTietDto DuLieu
);

public record KhaiBaoTamTruResultDto(
    string ThongBao,
    HopDongThueChiTietDto DuLieu
);

public record CapNhatThoiHanResultDto(
    string ThongBao,
    DateTime NgayBatDau,
    DateTime NgayKetThuc,
    int? NgayDongTienHangThang,
    HopDongThueChiTietDto DuLieu
);

public record KyHopDongResultDto(
    string ThongBao,
    HopDongThueChiTietDto DuLieu
);

public record KyBienBanBanGiaoResultDto(
    string ThongBao,
    BienBanBanGiaoChiTietDto DuLieu
);

public record YeuCauTraPhongResultDto(
    string ThongBao,
    DateTime NgayDuKien,
    ThongTinYeuCauTraPhongDto DuLieu
);

public record TepPdfSinhVienResultDto(
    string PhysicalPath,
    string SafeAsciiName,
    string EncodedName
);

