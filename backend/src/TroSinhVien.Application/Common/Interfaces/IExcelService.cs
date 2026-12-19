using TroSinhVien.Application.Common.DTOs;

namespace TroSinhVien.Application.Common.Interfaces;

/// <summary>
/// Cổng giao tiếp dịch vụ xử lý bảng tính Excel (.xlsx) với ClosedXML
/// </summary>
public interface IExcelService
{
    /// <summary>
    /// Xuất danh sách toàn bộ phòng trọ của chủ trọ ra tệp .xlsx
    /// </summary>
    Task<byte[]> XuatDanhSachPhongTroAsync(string chuTroId);

    /// <summary>
    /// Tạo tệp Excel mẫu chuẩn (.xlsx) kèm dữ liệu minh họa để chủ trọ nhập danh sách phòng hàng loạt
    /// </summary>
    Task<byte[]> TaoTepMauNhapPhongAsync();

    /// <summary>
    /// Đọc tệp Excel (.xlsx) tải lên và kiểm tra tính hợp lệ từng dòng dữ liệu
    /// </summary>
    Task<KetQuaKiemTraExcelDto> PhanTichVaKiemTraTepNhapPhongAsync(Stream fileStream, string fileName, string chuTroId, CancellationToken ct = default);
}
