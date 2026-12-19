using NetTopologySuite.Geometries;
using TroSinhVien.Domain.Common;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể phòng trọ - Đối tượng kinh doanh trọng tâm của nền tảng
/// </summary>
public class PhongTro : AuditableEntity
{
    public string ChuTroId { get; set; } = string.Empty;
    public NguoiDung? ChuTro { get; set; }

    /// <summary>
    /// Mã phòng trọ hiển thị cho chủ trọ (Ví dụ: P001, P-101), duy nhất theo từng chủ trọ
    /// </summary>
    public string MaPhong { get; set; } = string.Empty;

    public string TieuDe { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string LoaiPhong { get; set; } = "Phòng trọ"; // Phòng trọ, Chung cư mini, Ở ghép, Nhà nguyên căn
    public decimal GiaThue { get; set; }                 // Giá thuê VND/tháng
    public double DienTich { get; set; }                 // m2
    public decimal TienCoc { get; set; }                 // VND
    public int SucChuaToiDa { get; set; } = 2;           // Số người tối đa
    public int? TangLau { get; set; } = 1;
    public int ThoiHanHopDongToiThieuThang { get; set; } = 6;
    public string? QuyDinhGioGiac { get; set; }

    // Địa chỉ & Khu vực
    public string? DiaChiChiTiet { get; set; }
    public string? KhuVucId { get; set; }
    public KhuVuc? KhuVuc { get; set; }

    // Trường học gần nhất & Khoảng cách
    public string? TruongHocId { get; set; }
    public TruongHoc? TruongHoc { get; set; }
    public double KhoangCachTruongKm { get; set; } = 0.5;

    // Tọa độ địa lý GPS (phục vụ SQL Server Spatial queries & Leaflet map)
    public Point? ToaDo { get; set; }
    public double KinhDo { get; set; }
    public double ViDo { get; set; }

    // Tọa độ minh họa 2D % trên bản đồ giao diện frontend
    public double? BanDoX { get; set; }
    public double? BanDoY { get; set; }

    public TrangThaiPhong TrangThai { get; set; } = TrangThaiPhong.ConPhong;
    public int LuotXem { get; set; } = 0;
    public double DiemDanhGiaTrungBinh { get; set; } = 5.0;
    public int TongSoDanhGia { get; set; } = 0;

    // Điều hướng chi tiết
    public ChiPhiPhong? ChiPhi { get; set; }
    public ICollection<HinhAnhPhong> DanhSachHinhAnh { get; set; } = new List<HinhAnhPhong>();
    public ICollection<PhongTroTienIch> DanhSachTienIch { get; set; } = new List<PhongTroTienIch>();
    public ICollection<TinDang> DanhSachTinDang { get; set; } = new List<TinDang>();
    public ICollection<YeuCauLienHe> DanhSachYeuCauLienHe { get; set; } = new List<YeuCauLienHe>();
    public ICollection<HopDongThue> DanhSachHopDongThue { get; set; } = new List<HopDongThue>();
    public ICollection<PhanAnhSuCo> DanhSachPhanAnhSuCo { get; set; } = new List<PhanAnhSuCo>();
    public ICollection<PhongTroYeuThich> DanhSachYeuThich { get; set; } = new List<PhongTroYeuThich>();
    public ICollection<DanhGiaPhongTro> DanhSachDanhGia { get; set; } = new List<DanhGiaPhongTro>();
    public ICollection<HoaDonTienTro> DanhSachHoaDon { get; set; } = new List<HoaDonTienTro>();
    public ICollection<ThongBaoXomTro> DanhSachThongBao { get; set; } = new List<ThongBaoXomTro>();
}
