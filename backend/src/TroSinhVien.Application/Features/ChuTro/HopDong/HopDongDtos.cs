using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Features.ChuTro.HopDong;

public record ChuTroKyHopDongResultDto(
    string ThongBao,
    string TrangThai,
    bool ChuTroDaKy
);

public record YeuCauNiemPhongBlockchainResultDto(
    string ThongBao,
    bool YeuCauNiemPhongBlockchain,
    bool AdminDaDuyetNiemPhong,
    bool DaNiemPhongBlockchain,
    string? DuongDanFilePdf,
    string? TepPdfTenGoc,
    string? BlockchainDataHash
);

public record TepPdfHopDongResultDto(
    string PhysicalPath,
    string SafeAsciiName,
    string EncodedName
);

public record TaoHopDongResultDto(
    string ThongBao,
    string HopDongId,
    string MaHopDong
);

public record CapNhatThietBiBanGiaoResultDto(
    string ThongBao,
    string? DanhSachThietBiJson
);

public record ThanhLyTraPhongResultDto(
    string ThongBao,
    string? TrangThaiPhong,
    decimal? TienCocHoanLai,
    ThongTinThanhLyDto? DuLieu
);

public record CapNhatThoiHanHopDongResultDto(
    string ThongBao,
    DateTime NgayBatDau,
    DateTime NgayKetThuc,
    int? NgayDongTienHangThang
);

public record PhongDangChoThueSummaryDto(
    int TongSoPhongDangThue,
    decimal TongDoanhThuThang,
    decimal TongTienCocDangGiu,
    int TongPhanAnhCanXuLy,
    IReadOnlyList<PhongDangChoThueDto> DuLieu
);

