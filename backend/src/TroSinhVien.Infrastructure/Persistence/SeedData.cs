using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;

namespace TroSinhVien.Infrastructure.Persistence;

public static class SeedData
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        // 1. Seed Khu Vực
        if (!await context.KhuVucs.AnyAsync())
        {
            var areas = new List<KhuVuc>
            {
                new() { Id = "xk", TenPhuong = "Xuân Khánh", QuanHuyen = "Ninh Kiều", TinhThanh = "Cần Thơ" },
                new() { Id = "ak", TenPhuong = "An Khánh", QuanHuyen = "Ninh Kiều", TinhThanh = "Cần Thơ" },
                new() { Id = "hl", TenPhuong = "Hưng Lợi", QuanHuyen = "Ninh Kiều", TinhThanh = "Cần Thơ" },
                new() { Id = "ab", TenPhuong = "An Bình", QuanHuyen = "Ninh Kiều", TinhThanh = "Cần Thơ" },
                new() { Id = "ck", TenPhuong = "Cái Khế", QuanHuyen = "Ninh Kiều", TinhThanh = "Cần Thơ" },
                new() { Id = "hp", TenPhuong = "Hưng Phú", QuanHuyen = "Cái Răng", TinhThanh = "Cần Thơ" }
            };
            await context.KhuVucs.AddRangeAsync(areas);
            await context.SaveChangesAsync();
        }

        var gf = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

        // 2. Seed Trường Học (với tọa độ WGS84 GPS thực tế Cần Thơ)
        if (!await context.TruongHocs.AnyAsync())
        {
            var schools = new List<TruongHoc>
            {
                new() { Id = "ctu", TenTruong = "Trường Đại học Cần Thơ (Khu II)", TenVietTat = "ĐH Cần Thơ", DiaChi = "Đường 3/2, P. Xuân Khánh, Q. Ninh Kiều", KinhDo = 105.7706, ViDo = 10.0299, ToaDo = gf.CreatePoint(new Coordinate(105.7706, 10.0299)) },
                new() { Id = "ydct", TenTruong = "Trường Đại học Y Dược Cần Thơ", TenVietTat = "ĐH Y Dược", DiaChi = "Nguyễn Văn Cừ, P. An Khánh, Q. Ninh Kiều", KinhDo = 105.7578, ViDo = 10.0336, ToaDo = gf.CreatePoint(new Coordinate(105.7578, 10.0336)) },
                new() { Id = "nctu", TenTruong = "Trường Đại học Nam Cần Thơ", TenVietTat = "ĐH Nam CT", DiaChi = "Nguyễn Văn Cừ nối dài, P. An Bình, Q. Ninh Kiều", KinhDo = 105.7335, ViDo = 9.9984, ToaDo = gf.CreatePoint(new Coordinate(105.7335, 9.9984)) },
                new() { Id = "tdu", TenTruong = "Trường Đại học Tây Đô", TenVietTat = "ĐH Tây Đô", DiaChi = "Trần Chiên, P. Lê Bình, Q. Cái Răng", KinhDo = 105.7891, ViDo = 9.9922, ToaDo = gf.CreatePoint(new Coordinate(105.7891, 9.9922)) },
                new() { Id = "ktcn", TenTruong = "Trường Đại học Kỹ thuật – Công nghệ Cần Thơ", TenVietTat = "ĐH KT-CN", DiaChi = "Nguyễn Văn Cừ, P. An Hòa, Q. Ninh Kiều", KinhDo = 105.7842, ViDo = 10.0468, ToaDo = gf.CreatePoint(new Coordinate(105.7842, 10.0468)) }
            };
            await context.TruongHocs.AddRangeAsync(schools);
            await context.SaveChangesAsync();
        }

        // 3. Seed Danh mục Tiện ích
        if (!await context.TienIchs.AnyAsync())
        {
            var amenities = new List<TienIch>
            {
                new() { Id = "t-wifi", MaTienIch = "wifi", TenTienIch = "Wi-Fi", IconName = "wifi" },
                new() { Id = "t-ac", MaTienIch = "ac", TenTienIch = "Điều hòa", IconName = "air-vent" },
                new() { Id = "t-parking", MaTienIch = "parking", TenTienIch = "Chỗ để xe", IconName = "bike" },
                new() { Id = "t-wc", MaTienIch = "wc", TenTienIch = "WC riêng", IconName = "bath" },
                new() { Id = "t-kitchen", MaTienIch = "kitchen", TenTienIch = "Bếp riêng", IconName = "cooking-pot" },
                new() { Id = "t-heater", MaTienIch = "heater", TenTienIch = "Máy nước nóng", IconName = "thermometer" },
                new() { Id = "t-washer", MaTienIch = "washer", TenTienIch = "Máy giặt", IconName = "washing-machine" },
                new() { Id = "t-freehour", MaTienIch = "freehour", TenTienIch = "Giờ giấc tự do", IconName = "clock" },
                new() { Id = "t-security", MaTienIch = "security", TenTienIch = "Camera an ninh", IconName = "cctv" },
                new() { Id = "t-loft", MaTienIch = "loft", TenTienIch = "Gác lửng", IconName = "layers" },
                new() { Id = "t-fridge", MaTienIch = "fridge", TenTienIch = "Tủ lạnh", IconName = "refrigerator" },
                new() { Id = "t-balcony", MaTienIch = "balcony", TenTienIch = "Ban công", IconName = "sun" }
            };
            await context.TienIchs.AddRangeAsync(amenities);
            await context.SaveChangesAsync();
        }

        // 4. Seed Người dùng mặc định (Chỉ 3 tài khoản: mai.demo@example.com, lan.demo@example.com, admin.demo@example.com)
        if (!await context.NguoiDungs.AnyAsync())
        {
            var pwHash = BCrypt.Net.BCrypt.HashPassword("123456");
            var users = new List<NguoiDung>
            {
                new() { Id = "U001", HoTen = "Trần Thị Mai", Email = "mai.demo@example.com", SoDienThoai = "0901234111", MatKhauHash = pwHash, VaiTro = VaiTroNguoiDung.SinhVien, TrangThaiHoatDong = true, TenVietTat = "TM" },
                new() { Id = "U002", HoTen = "Cô Lan", Email = "lan.demo@example.com", SoDienThoai = "0901234101", MatKhauHash = pwHash, VaiTro = VaiTroNguoiDung.ChuTro, TrangThaiHoatDong = true, TenVietTat = "CL" },
                new() { Id = "U007", HoTen = "Quản trị viên", Email = "admin.demo@example.com", SoDienThoai = "0901234999", MatKhauHash = pwHash, VaiTro = VaiTroNguoiDung.QuanTri, TrangThaiHoatDong = true, TenVietTat = "QT" }
            };
            await context.NguoiDungs.AddRangeAsync(users);
            await context.SaveChangesAsync();
        }
    }
}
