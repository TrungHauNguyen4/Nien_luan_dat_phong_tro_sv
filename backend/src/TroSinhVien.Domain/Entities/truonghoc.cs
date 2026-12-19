using NetTopologySuite.Geometries;
using TroSinhVien.Domain.Common;

namespace TroSinhVien.Domain.Entities;

/// <summary>
/// Thực thể trường đại học / cao đẳng
/// </summary>
public class TruongHoc : BaseEntity
{
    public string TenTruong { get; set; } = string.Empty;
    public string TenVietTat { get; set; } = string.Empty;
    public string? DiaChi { get; set; }
    
    // Tọa độ GPS (WGS84) của trường học để tính bán kính khoảng cách
    public Point? ToaDo { get; set; }
    public double KinhDo { get; set; }
    public double ViDo { get; set; }

    // Tọa độ minh họa 2D % trên bản đồ giao diện frontend
    public double? BanDoX { get; set; }
    public double? BanDoY { get; set; }

    public ICollection<PhongTro> DanhSachPhongTro { get; set; } = new List<PhongTro>();
}
