using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Application.Features.SinhVien.ThongBao;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.SinhVien.Dashboard;

public record LayDashboardSinhVienQuery : IRequest<SinhVienDashboardDto>;

public class LayDashboardSinhVienQueryHandler : IRequestHandler<LayDashboardSinhVienQuery, SinhVienDashboardDto>
{
    private readonly IRepository<HopDongThue> _hopDongRepo;
    private readonly IRepository<PhanAnhSuCo> _phanAnhRepo;
    private readonly IRepository<YeuCauLienHe> _yeuCauRepo;
    private readonly IRepository<PhongTroYeuThich> _yeuThichRepo;
    private readonly IRepository<ThongBaoXomTro> _thongBaoRepo;
    private readonly ICurrentUserService _currentUser;

    public LayDashboardSinhVienQueryHandler(
        IRepository<HopDongThue> hopDongRepo,
        IRepository<PhanAnhSuCo> phanAnhRepo,
        IRepository<YeuCauLienHe> yeuCauRepo,
        IRepository<PhongTroYeuThich> yeuThichRepo,
        IRepository<ThongBaoXomTro> thongBaoRepo,
        ICurrentUserService currentUser)
    {
        _hopDongRepo = hopDongRepo;
        _phanAnhRepo = phanAnhRepo;
        _yeuCauRepo = yeuCauRepo;
        _yeuThichRepo = yeuThichRepo;
        _thongBaoRepo = thongBaoRepo;
        _currentUser = currentUser;
    }

    public async Task<SinhVienDashboardDto> Handle(LayDashboardSinhVienQuery request, CancellationToken cancellationToken)
    {
        var sinhVienId = SinhVienCommon.LaySinhVienId(_currentUser);

        // 1. Lấy toàn bộ danh sách hợp đồng lưu trữ của sinh viên & xác định hợp đồng đang chạy
        var allContracts = await _hopDongRepo.ListAsync(new HopDongSinhVienDashboardSpec(sinhVienId), cancellationToken);
        var contract = allContracts.FirstOrDefault(h => h.TrangThai != TrangThaiHopDong.DaChamDut);

        var result = new SinhVienDashboardDto
        {
            DanhSachHopDongLuuTru = allContracts.Select(SinhVienCommon.MapToHopDongDto).ToList()
        };

        if (contract != null)
        {
            result.CoHopDongHienTai = true;
            result.HopDongHienTai = SinhVienCommon.MapToHopDongDto(contract);

            // Đánh giá tiến độ 3 bước nhận phòng
            bool b1Ct01 = !string.IsNullOrWhiteSpace(contract.SoCCCD) && !string.IsNullOrWhiteSpace(contract.HoTenKhaiBao);
            bool b2KyHd = contract.DaKySo;
            bool b3BanGiao = contract.BienBanBanGiao != null && contract.BienBanBanGiao.SinhVienDaKyXacNhan;

            int soBuocXong = (b1Ct01 ? 1 : 0) + (b2KyHd ? 1 : 0) + (b3BanGiao ? 1 : 0);

            result.TienDoThuTuc = new TienDoThuTucDto
            {
                TongSoBuoc = 3,
                SoBuocDaHoanThanh = soBuocXong,
                HoSoCt01HoanThanh = b1Ct01,
                HopDongDaKy = b2KyHd,
                BienBanBanGiaoDaKy = b3BanGiao
            };

            // Danh sách việc cần làm
            if (!b1Ct01)
            {
                result.DanhSachViecCanLam.Add(new ViecCanLamDto
                {
                    Id = "todo-ct01",
                    TieuDe = "Bước 1: Khai báo hồ sơ tạm trú CT01",
                    MoTa = "Bổ sung số CCCD, hộ khẩu và ảnh chụp giấy tờ tùy thân để chủ trọ đăng ký tạm trú.",
                    MucDoUuTien = "Cao",
                    LoaiViec = "CT01",
                    DaHoanThanh = false
                });
            }
            if (!b2KyHd)
            {
                result.DanhSachViecCanLam.Add(new ViecCanLamDto
                {
                    Id = "todo-sign",
                    TieuDe = "Bước 2: Ký xác nhận hợp đồng điện tử",
                    MoTa = "Đọc kỹ các điều khoản và bấm xác nhận ký tên ngay tại ô chữ ký hợp đồng.",
                    MucDoUuTien = "Cao",
                    LoaiViec = "KyHopDong",
                    DaHoanThanh = false
                });
            }
            if (!b3BanGiao)
            {
                result.DanhSachViecCanLam.Add(new ViecCanLamDto
                {
                    Id = "todo-handover",
                    TieuDe = "Bước 3: Biên bản bàn giao & chỉ số điện nước",
                    MoTa = "Kiểm tra chỉ số điện nước ban đầu, tải ảnh hiện trạng và lưu toàn bộ hồ sơ.",
                    MucDoUuTien = "Cao",
                    LoaiViec = "BanGiao",
                    DaHoanThanh = false
                });
            }
            if (soBuocXong == 3 && !contract.ChuTroDaKy)
            {
                result.DanhSachViecCanLam.Add(new ViecCanLamDto
                {
                    Id = "todo-wait-landlord",
                    TieuDe = "Chờ chủ trọ ký xác nhận hợp đồng & biên bản",
                    MoTa = "Bạn đã hoàn tất tạo 3 biểu mẫu hồ sơ. Hợp đồng sẽ chính thức có hiệu lực sau khi chủ trọ ký xác nhận.",
                    MucDoUuTien = "TrungBinh",
                    LoaiViec = "ChoChuTroKy",
                    DaHoanThanh = false
                });
            }
            if (result.HopDongHienTai.CoYeuCauTraPhong && result.HopDongHienTai.YeuCauTraPhong != null)
            {
                var yc = result.HopDongHienTai.YeuCauTraPhong;
                result.DanhSachViecCanLam.Add(new ViecCanLamDto
                {
                    Id = "todo-return-room",
                    TieuDe = $"Đang chờ chủ trọ kiểm tra & thanh lý trả phòng ({yc.NgayTraPhongDuKien:dd/MM/yyyy})",
                    MoTa = $"Bạn đã gửi yêu cầu trả phòng ({yc.LyDoTraPhong}). Chủ trọ sẽ đối soát chỉ số điện nước cuối kỳ và hoàn trả tiền đặt cọc.",
                    MucDoUuTien = "TrungBinh",
                    LoaiViec = "TraPhong",
                    DaHoanThanh = false
                });
            }
        }
        else
        {
            result.CoHopDongHienTai = false;
            result.TienDoThuTuc = new TienDoThuTucDto
            {
                TongSoBuoc = 3,
                SoBuocDaHoanThanh = 0
            };
        }

        // 2. Thống kê số liệu
        var tickets = await _phanAnhRepo.FindAsync(p => p.SinhVienId == sinhVienId && !p.IsDeleted, cancellationToken);
        var soPhanAnhDangXuLy = tickets.Count(p => p.TrangThai != TrangThaiPhanAnh.DaGiaiQuyet);
        var soPhanAnhDaGiaiQuyet = tickets.Count(p => p.TrangThai == TrangThaiPhanAnh.DaGiaiQuyet);

        var inquiries = await _yeuCauRepo.FindAsync(y => y.SinhVienId == sinhVienId && !y.Id.StartsWith("YCTP-") && y.TrangThai != TrangThaiLienHe.DaDong && !y.IsDeleted, cancellationToken);
        var soLichHenSapToi = inquiries.Count;

        var allSaved = await _yeuThichRepo.FindAsync(y => y.SinhVienId == sinhVienId, cancellationToken);
        var soPhongDaLuu = allSaved.Count;

        result.ThongKe = new SinhVienThongKeDto
        {
            SoThuTucHoanThanh = result.TienDoThuTuc.SoBuocDaHoanThanh,
            SoPhanAnhDangXuLy = soPhanAnhDangXuLy,
            SoPhanAnhDaGiaiQuyet = soPhanAnhDaGiaiQuyet,
            SoLichHenSapToi = soLichHenSapToi,
            SoPhongDaLuu = soPhongDaLuu
        };

        // 3. Bảng tin xóm trọ (chỉ hiển thị cho sinh viên có hợp đồng đã ký hiệu lực)
        result.BangTinXomTro = new List<BangTinXomTroDto>();
        if (contract != null && contract.TrangThai == TrangThaiHopDong.DaKy)
        {
            var nowUtc = DateTime.UtcNow;
            var notices = await _thongBaoRepo.ListAsync(new ThongBaoXomTroSinhVienSpec(contract.ChuTroId, contract.PhongTroId, nowUtc, take: 5), cancellationToken);

            result.BangTinXomTro = notices.Select(t => new BangTinXomTroDto
            {
                Id = t.Id,
                NguoiGui = contract.ChuTro != null ? contract.ChuTro.HoTen : "Chủ trọ",
                TieuDe = t.TieuDe,
                NoiDung = t.NoiDung,
                HinhAnh = t.HinhAnh,
                NgayDang = DateTime.SpecifyKind(t.CreatedAt, DateTimeKind.Utc),
                LoaiThongBao = t.LoaiThongBao,
                MucDoUuTien = t.MucDoUuTien,
                GhimDauTrang = t.GhimDauTrang,
                NgayHetHan = t.NgayHetHan.HasValue ? DateTime.SpecifyKind(t.NgayHetHan.Value, DateTimeKind.Utc) : null,
                PhongTroId = t.PhongTroId,
                MaPhong = t.PhongTro?.MaPhong,
                TenPhong = t.PhongTro?.TieuDe
            }).ToList();
        }

        // 4. Phòng đã lưu gần đây
        var savedRooms = await _yeuThichRepo.ListAsync(new PhongTroYeuThichSinhVienSpec(sinhVienId, 4), cancellationToken);
        result.PhongDaLuuGanDay = savedRooms.Select(y => new PhongTroYeuThichItemDto
        {
            Id = y.PhongTroId,
            TieuDe = y.PhongTro != null ? y.PhongTro.TieuDe : "Phòng trọ",
            GiaThue = y.PhongTro != null ? y.PhongTro.GiaThue : 0,
            DienTich = y.PhongTro != null ? y.PhongTro.DienTich : 0,
            DiaChiChiTiet = y.PhongTro != null ? y.PhongTro.DiaChiChiTiet : "",
            TenPhuong = y.PhongTro?.KhuVuc?.TenPhuong ?? "",
            HinhAnhChinh = y.PhongTro?.DanhSachHinhAnh?.FirstOrDefault(h => h.LaAnhChinh)?.DuongDanAnh
                ?? y.PhongTro?.DanhSachHinhAnh?.FirstOrDefault()?.DuongDanAnh ?? "",
            NgayLuu = y.NgayLuu
        }).ToList();

        return result;
    }
}

