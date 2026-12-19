using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;
using BaoCaoViPhamEntity = TroSinhVien.Domain.Entities.BaoCaoViPham;

namespace TroSinhVien.Application.Features.Admin;

internal static class AdminCommon
{
    public static string LayAdminId(ICurrentUserService currentUser)
    {
        if (string.IsNullOrEmpty(currentUser.UserId))
            throw new UnauthorizedException("Phiên đăng nhập quản trị không hợp lệ.");
        return currentUser.UserId;
    }

    public static TinDangKiemDuyetDto MapToTinDangDto(TinDangEntity t)
    {
        var p = t.PhongTro;
        return new TinDangKiemDuyetDto
        {
            Id = t.Id,
            PhongTroId = t.PhongTroId,
            TieuDePhong = p?.TieuDe ?? "Phòng trọ",
            LoaiPhong = p?.LoaiPhong ?? "Phòng trọ",
            GiaThue = p?.GiaThue ?? 0,
            DienTich = p?.DienTich ?? 0,
            DiaChiChiTiet = p?.DiaChiChiTiet,
            TenPhuong = p?.KhuVuc?.TenPhuong,
            TenTruong = p?.TruongHoc?.TenVietTat,
            ChuTroId = p?.ChuTroId ?? "",
            HoTenChuTro = p?.ChuTro?.HoTen ?? "Chủ trọ",
            SoDienThoaiChuTro = p?.ChuTro?.SoDienThoai,
            EmailChuTro = p?.ChuTro?.Email,
            TrangThai = t.TrangThai.ToString(),
            NgayDang = t.NgayDang,
            NgayHetHan = t.NgayHetHan,
            SoNgayHienThi = t.SoNgayHienThi,
            CreatedAt = t.CreatedAt,
            HinhAnhChinh = p?.DanhSachHinhAnh?.FirstOrDefault(h => h.LaAnhChinh)?.DuongDanAnh
                ?? p?.DanhSachHinhAnh?.FirstOrDefault()?.DuongDanAnh,
            DanhSachHinhAnh = p?.DanhSachHinhAnh?.Select(h => h.DuongDanAnh).ToList() ?? new(),
            TienIch = p?.DanhSachTienIch?.Select(pt => pt.TienIch != null ? pt.TienIch.TenTienIch : "").Where(s => !string.IsNullOrEmpty(s)).ToList() ?? new(),
            LyDoTuChoi = t.LyDoTuChoi,
            GhiChuHuongDanSuaDoi = t.GhiChuHuongDanSuaDoi
        };
    }

    public static BaoCaoViPhamAdminDto MapToBaoCaoDto(BaoCaoViPhamEntity b)
    {
        return new BaoCaoViPhamAdminDto
        {
            Id = b.Id,
            PhongTroId = b.PhongTroId,
            TieuDePhong = b.PhongTro?.TieuDe ?? "Phòng trọ",
            DiaChiPhong = b.PhongTro?.DiaChiChiTiet,
            GiaThue = b.PhongTro?.GiaThue ?? 0,
            NguoiBaoCaoId = b.NguoiBaoCaoId,
            HoTenNguoiBaoCao = b.NguoiBaoCao?.HoTen ?? "Người thuê ẩn danh",
            SoDienThoaiNguoiBaoCao = b.NguoiBaoCao?.SoDienThoai,
            LyDo = b.LyDo,
            MoTaChiTiet = b.MoTaChiTiet,
            DaXuLy = b.DaXuLy,
            KetQuaXuLy = b.KetQuaXuLy,
            CreatedAt = b.CreatedAt
        };
    }
}
