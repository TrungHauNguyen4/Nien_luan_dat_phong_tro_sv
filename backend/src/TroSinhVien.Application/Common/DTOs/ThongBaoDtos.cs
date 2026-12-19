namespace TroSinhVien.Application.Common.DTOs;

public class ThongBaoXomTroItemDto
{
    public string Id { get; set; } = string.Empty;
    public string ChuTroId { get; set; } = string.Empty;
    public string TenChuTro { get; set; } = string.Empty;
    public string? PhongTroId { get; set; }
    public string? MaPhong { get; set; }
    public string? TieuDePhong { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? HinhAnh { get; set; }
    public string LoaiThongBao { get; set; } = "Chung"; // DienNuoc, AnNinh, VeSinh, ThuTien, Chung
    public string MucDoUuTien { get; set; } = "BinhThuong"; // BinhThuong, QuanTrong, KhanCap
    public bool GhimDauTrang { get; set; }
    public DateTime? NgayHetHan { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool DaHetHan => NgayHetHan.HasValue && NgayHetHan.Value < DateTime.UtcNow;
}

public class ThongKeThongBaoXomTroDto
{
    public int TongSo { get; set; }
    public int DangGhim { get; set; }
    public int KhanCapQuanTrong { get; set; }
    public int DaHetHan { get; set; }
}

public class TaoThongBaoXomTroRequest
{
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? HinhAnh { get; set; }
    public string LoaiThongBao { get; set; } = "Chung"; // DienNuoc, AnNinh, VeSinh, ThuTien, Chung
    public string MucDoUuTien { get; set; } = "BinhThuong"; // BinhThuong, QuanTrong, KhanCap
    public bool GhimDauTrang { get; set; }
    public string? PhongTroId { get; set; }
    public DateTime? NgayHetHan { get; set; }
}

public class CapNhatThongBaoXomTroRequest
{
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? HinhAnh { get; set; }
    public string LoaiThongBao { get; set; } = "Chung";
    public string MucDoUuTien { get; set; } = "BinhThuong";
    public bool GhimDauTrang { get; set; }
    public string? PhongTroId { get; set; }
    public DateTime? NgayHetHan { get; set; }
}

