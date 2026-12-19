/* ==========================================================================
   TRỌ SINH VIÊN — API CLIENT (Kết nối trực tiếp ASP.NET Core 9.0 Web API)
   - Quản lý cấu hình API_BASE_URL (http://localhost:5000/api)
   - Quản lý Token JWT và Session trong LocalStorage (tsv_auth_token, tsv_user_info)
   - Tự động đính kèm Authorization: Bearer <token>
   - Xử lý mã lỗi tập trung (401 tự chuyển login, 403, 500)
   ========================================================================== */

(function () {
  const API_BASE_URL = "http://localhost:5000/api";
  const LS_TOKEN = "tsv_auth_token";
  const LS_USER = "tsv_user_info";

  /* ---------- Quản lý Session & LocalStorage ---------- */
  function getToken() {
    try {
      return localStorage.getItem(LS_TOKEN);
    } catch {
      return null;
    }
  }

  function setToken(token) {
    try {
      if (token) localStorage.setItem(LS_TOKEN, token);
      else localStorage.removeItem(LS_TOKEN);
    } catch { }
  }

  function getUser() {
    try {
      const u = localStorage.getItem(LS_USER);
      return u ? JSON.parse(u) : null;
    } catch {
      return null;
    }
  }

  function setUser(user) {
    try {
      if (user) localStorage.setItem(LS_USER, JSON.stringify(user));
      else localStorage.removeItem(LS_USER);
    } catch { }
  }

  function clearSession() {
    try {
      localStorage.removeItem("tsv_compare");
      localStorage.removeItem("tsv_compare_guest");
      localStorage.removeItem("tsv_favorites");
      localStorage.removeItem(LS_TOKEN);
      localStorage.removeItem(LS_USER);
      // Ghi chú: Giữ lại tsv_compare_${user.id} để khi người dùng đăng nhập lại trên máy này
      // danh sách phòng so sánh của họ vẫn được khôi phục nguyên vẹn.
    } catch { }
  }

  function isAuthenticated() {
    return !!getToken();
  }

  function getUserRole() {
    const user = getUser();
    return user ? user.vaiTro : null; // "SinhVien", "ChuTro", "QuanTri"
  }

  /* ---------- Hàm gửi HTTP Request tập trung ---------- */
  async function request(endpoint, options = {}) {
    const url = endpoint.startsWith("http") ? endpoint : `${API_BASE_URL}${endpoint}`;
    const headers = options.headers || {};

    const token = getToken();
    if (token) {
      headers["Authorization"] = `Bearer ${token}`;
    }

    if (!(options.body instanceof FormData)) {
      headers["Content-Type"] = "application/json; charset=utf-8";
    }

    const config = {
      method: options.method || "GET",
      headers: headers,
      ...options
    };

    if (config.body && typeof config.body === "object" && !(config.body instanceof FormData)) {
      config.body = JSON.stringify(config.body);
    }

    try {
      const res = await fetch(url, config);

      // Nếu 401: Hết phiên đăng nhập
      if (res.status === 401) {
        clearSession();
        if (!location.pathname.endsWith("login.html") && !location.pathname.endsWith("register.html")) {
          if (window.TSV_APP && window.TSV_APP.toast) {
            window.TSV_APP.toast({
              type: "warning",
              title: "Phiên đăng nhập hết hạn",
              msg: "Vui lòng đăng nhập lại để tiếp tục sử dụng hệ thống."
            });
          }
          setTimeout(() => {
            window.location.href = `login.html?redirect=${encodeURIComponent(location.pathname + location.search)}`;
          }, 1200);
        }
        throw new Error("Phiên đăng nhập hết hạn hoặc chưa được ủy quyền.");
      }

      // Nếu 403: Không có quyền truy cập
      if (res.status === 403) {
        let msg = "Bạn không có quyền thực hiện thao tác này.";
        try {
          const errData = await res.json();
          if (errData?.thongBao || errData?.ThongBao || errData?.message) {
            msg = errData.thongBao || errData.ThongBao || errData.message;
          }
        } catch (_) { /* ignore non-JSON 403 */ }
        if (window.TSV_APP && window.TSV_APP.toast) {
          window.TSV_APP.toast({
            type: "error",
            title: "Từ chối truy cập",
            msg
          });
        }
        throw new Error(msg);
      }

      // Xử lý download file nhị phân (Excel / PDF)
      const contentType = res.headers.get("content-type") || "";
      if (contentType.includes("spreadsheetml") || contentType.includes("octet-stream") || contentType.includes("pdf")) {
        if (!res.ok) throw new Error("Tải tệp không thành công.");
        return await res.blob();
      }

      const data = await res.json().catch(() => ({}));
      if (!res.ok) {
        const errorMsg = data.thongBao || data.ThongBao || data.message || data.detail || data.Detail || `Lỗi máy chủ (${res.status})`;
        throw new Error(errorMsg);
      }

      // Chuẩn hóa và unwrap thông minh dữ liệu trả về từ ASP.NET Core API
      if (data && typeof data === "object" && data.duLieu !== undefined) {
        if (Array.isArray(data.duLieu)) {
          const arr = data.duLieu;
          arr.thanhCong = data.thanhCong;
          arr.duLieu = data.duLieu;
          arr.danhSach = data.duLieu; // Tương thích với code gọi res.danhSach
          arr.tongSoLuong = data.tongSoLuong || arr.length;
          return arr;
        } else if (typeof data.duLieu === "object" && data.duLieu !== null) {
          return { ...data.duLieu, ...data, duLieu: data.duLieu };
        }
      }

      return data;
    } catch (err) {
      console.error(`[TSV_API Error] ${config.method} ${url}:`, err);
      throw err;
    }
  }

  /* ==========================================================================
     ĐÓNG GÓI CÁC DỊCH VỤ API THEO PHÂN HỆ
     ========================================================================== */

  const API = {
    BASE_URL: API_BASE_URL,
    getToken,
    setToken,
    getUser,
    getCurrentUser: getUser,
    setUser,
    clearSession,
    isAuthenticated,
    getUserRole,
    request,

    // 1. Xác thực & Tài khoản
    Auth: {
      async login(email, matKhau) {
        const res = await request("/auth/login", {
          method: "POST",
          body: { email, matKhau }
        });
        if (res.thanhCong && res.token) {
          setToken(res.token);
          setUser(res.nguoiDung);
        }
        return res;
      },
      async register(data) {
        const res = await request("/auth/register", {
          method: "POST",
          body: data
        });
        if (res.thanhCong && res.token) {
          setToken(res.token);
          setUser(res.nguoiDung);
        }
        return res;
      },
      async getMe() {
        return await request("/auth/me");
      },
      async updateProfile(data) {
        const res = await request("/auth/profile", {
          method: "PUT",
          body: data
        });
        if (res.thanhCong && res.duLieu) {
          setUser(res.duLieu);
        }
        return res;
      },
      async changePassword(matKhauCu, matKhauMoi) {
        return await request("/auth/change-password", {
          method: "POST",
          body: { matKhauHienTai: matKhauCu, matKhauCu, matKhauMoi }
        });
      },
      async uploadAvatar(file) {
        const formData = new FormData();
        formData.append("file", file);
        const res = await request("/auth/avatar", {
          method: "POST",
          body: formData
        });
        if (res.thanhCong && res.duLieu) {
          setUser(res.duLieu);
        }
        return res;
      },
      async forgotPassword(email) {
        return await request("/auth/forgot-password", {
          method: "POST",
          body: { email }
        });
      },
      async resetPassword(email, maOtp, matKhauMoi) {
        return await request("/auth/reset-password", {
          method: "POST",
          body: { email, maOtp, matKhauMoi }
        });
      },
      async deleteAccount() {
        const res = await request("/auth/account", {
          method: "DELETE"
        });
        if (res.thanhCong) {
          clearSession();
        }
        return res;
      },
      logout() {
        clearSession();
        window.location.href = "login.html";
      }
    },

    // 2. Danh mục hệ thống
    DanhMuc: {
      async getKhuVuc() {
        return await request("/danhmuc/khuvuc");
      },
      async getTruongHoc() {
        return await request("/danhmuc/truonghoc");
      },
      async getTienIch() {
        return await request("/danhmuc/tienich");
      }
    },

    // 3. Khám phá & Tìm kiếm phòng trọ
    PhongTro: {
      async timKiem(params = {}) {
        const qs = new URLSearchParams();
        for (const [k, v] of Object.entries(params)) {
          if (v !== undefined && v !== null && v !== "") {
            if (Array.isArray(v)) {
              v.forEach((item) => qs.append(k, item));
            } else {
              qs.append(k, v);
            }
          }
        }
        return await request(`/phongtro/tim-kiem?${qs.toString()}`);
      },
      async getChiTiet(id) {
        return await request(`/phongtro/${id}`);
      },
      async getGanTruong(truongHocId, maxDistanceInKm = 5) {
        return await request(`/phongtro/gantruong/${truongHocId}?maxDistanceInKm=${maxDistanceInKm}`);
      },
      async soSanh(danhSachId = []) {
        const idList = Array.isArray(danhSachId) ? danhSachId : [danhSachId];
        const idsParam = idList.map((id) => encodeURIComponent(id)).join(",");
        return await request(`/phongtro/so-sanh?ids=${idsParam}`);
      },
      async themYeuThich(id) {
        return await request(`/phongtro/${id}/yeu-thich`, { method: "POST" });
      },
      async xoaYeuThich(id) {
        return await request(`/phongtro/${id}/yeu-thich`, { method: "DELETE" });
      },
      async toggleYeuThich(id, isAdd = null) {
        if (isAdd === false) {
          return await request(`/phongtro/${id}/yeu-thich`, { method: "DELETE" });
        }
        return await request(`/phongtro/${id}/yeu-thich`, { method: "POST" });
      },
      async getYeuThich() {
        return await request("/phongtro/yeu-thich");
      },
      async getYeuThichIds() {
        return await request("/phongtro/yeu-thich/ids");
      },
      async datLichHen(id, data) {
        return await request(`/phongtro/${id}/dat-lich`, {
          method: "POST",
          body: data
        });
      },
      async getDanhGia(id) {
        return await request(`/phongtro/${id}/danh-gia`);
      },
      async baoCaoViPham(id, data) {
        return await request(`/phongtro/${encodeURIComponent(id)}/bao-cao`, {
          method: "POST",
          body: data
        });
      },
      async getThongKeTrangChu() {
        return await request("/phongtro/thong-ke-trang-chu");
      }
    },

    // 4. Phân hệ Sinh viên
    SinhVien: {
      async getDashboard() {
        return await request("/sinhvien/dashboard");
      },
      async datPhong(data) {
        return await request("/sinhvien/dat-phong", {
          method: "POST",
          body: data
        });
      },
      async getHopDong() {
        return await request("/sinhvien/hop-dong");
      },
      async getLichSuHopDong() {
        return await request("/sinhvien/hop-dong/lich-su");
      },
      async getChiTietHopDong(id) {
        return await request(`/sinhvien/hop-dong/${encodeURIComponent(id)}`);
      },
      async capNhatCT01(data) {
        return await request("/sinhvien/thu-tuc/tam-tru-ct01", {
          method: "PUT",
          body: data
        });
      },
      async uploadAnh(files) {
        const formData = new FormData();
        if (files instanceof FileList || Array.isArray(files)) {
          Array.from(files).forEach(f => formData.append("files", f));
        } else if (files instanceof File) {
          formData.append("files", files);
        }
        return await request("/sinhvien/upload-anh", {
          method: "POST",
          body: formData
        });
      },
      async kyHopDong(dongY = true, extra = {}) {
        return await request("/sinhvien/thu-tuc/ky-hop-dong", {
          method: "POST",
          body: { dongYDieuKhoan: dongY, ...extra }
        });
      },
      async capNhatThoiHanHopDong(data) {
        return await request("/sinhvien/thu-tuc/thoi-han-hop-dong", {
          method: "PUT",
          body: data
        });
      },
      async getBienBanBanGiao() {
        return await request("/sinhvien/thu-tuc/bien-ban-ban-giao");
      },
      async kyBienBanBanGiao(data) {
        return await request("/sinhvien/thu-tuc/ky-bien-ban-ban-giao", {
          method: "POST",
          body: data
        });
      },
      async getPhanAnh(trangThai = "TatCa") {
        return await request(`/sinhvien/phan-anh?trangThai=${trangThai}`);
      },
      async getChiTietPhanAnh(id) {
        return await request(`/sinhvien/phan-anh/${id}`);
      },
      async taoPhanAnh(data) {
        return await request("/sinhvien/phan-anh", {
          method: "POST",
          body: data
        });
      },
      async moTroChuyenChuTro(data = {}) {
        return await request("/sinhvien/phan-anh/mo-tro-chuyen", {
          method: "POST",
          body: data
        });
      },
      async themBinhLuanPhanAnh(id, data) {
        return await request(`/sinhvien/phan-anh/${id}/binh-luan`, {
          method: "POST",
          body: data
        });
      },
      async dongPhanAnh(id, data) {
        return await request(`/sinhvien/phan-anh/${id}/xac-nhan-hoan-thanh`, {
          method: "POST",
          body: data
        });
      },
      async khieuNaiQuanTri(id) {
        return await request(`/sinhvien/phan-anh/${id}/khieu-nai-quan-tri`, {
          method: "POST"
        });
      },
      async getLichHen() {
        return await request("/sinhvien/lich-hen");
      },
      async xacNhanLichHen(id) {
        return await request(`/sinhvien/lich-hen/${id}/xac-nhan`, {
          method: "POST"
        });
      },
      async huyLichHen(id) {
        return await request(`/sinhvien/lich-hen/${id}/huy`, {
          method: "POST"
        });
      },
      async xoaLichHen(id) {
        return await request(`/sinhvien/lich-hen/${id}`, {
          method: "DELETE"
        });
      },
      async baoCaoViPham(data) {
        return await request("/sinhvien/bao-cao-vi-pham", {
          method: "POST",
          body: data
        });
      },
      async yeuCauTraPhong(data) {
        return await request("/sinhvien/hop-dong/yeu-cau-tra-phong", {
          method: "POST",
          body: data
        });
      },
      async huyYeuCauTraPhong() {
        return await request("/sinhvien/hop-dong/huy-yeu-cau-tra-phong", {
          method: "POST"
        });
      },
      async yeuCauGiaHanHopDong(data) {
        return await request("/sinhvien/hop-dong/yeu-cau-gia-han", {
          method: "POST",
          body: data
        });
      },
      async huyYeuCauGiaHanHopDong() {
        return await request("/sinhvien/hop-dong/huy-yeu-cau-gia-han", {
          method: "POST"
        });
      },
      // Hóa đơn tiền trọ & điện nước
      async getHoaDon() {
        return await request("/sinhvien/hoa-don");
      },
      async getChiTietHoaDon(id) {
        return await request(`/sinhvien/hoa-don/${id}`);
      },
      async thanhToanHoaDon(id, data = {}) {
        return await request(`/sinhvien/hoa-don/${id}/thanh-toan`, {
          method: "POST",
          body: data
        });
      },
      // Thông báo xóm trọ
      async getThongBaoXomTro(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/sinhvien/thong-bao-xom-tro${qs ? '?' + qs : ''}`);
      },
      async danhDauDaDocThongBaoXomTro(id) {
        return await request(`/sinhvien/thong-bao-xom-tro/${encodeURIComponent(id)}/da-doc`, {
          method: "POST"
        });
      },
      // Đánh giá phòng trọ
      async getDanhGia() {
        return await request("/sinhvien/danh-gia");
      },
      async taoDanhGia(data) {
        return await request("/sinhvien/danh-gia", {
          method: "POST",
          body: data
        });
      },
      getTepPdfUrl(id) {
        return `${API_BASE_URL}/sinhvien/hop-dong/${encodeURIComponent(id)}/tep-pdf`;
      }
    },

    // 5. Phân hệ Chủ trọ
    ChuTro: {
      async getDashboard(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/chutro/dashboard${qs ? '?' + qs : ''}`);
      },
      async getThongKe(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/chutro/thong-ke${qs ? '?' + qs : ''}`);
      },
      async getPhongTros(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/chutro/phong-tro?${qs}`);
      },
      async getChiTietPhong(id) {
        return await request(`/chutro/phong-tro/${id}`);
      },
      async getMaPhongTiepTheo() {
        return await request("/chutro/phong-tro/ma-tiep-theo");
      },
      async kiemTraMaPhong(ma) {
        return await request(`/chutro/phong-tro/kiem-tra-ma?ma=${encodeURIComponent(ma)}`);
      },
      async uploadAnh(files) {
        const formData = new FormData();
        if (files instanceof FileList || Array.isArray(files)) {
          Array.from(files).forEach(f => formData.append("files", f));
        } else if (files instanceof File) {
          formData.append("files", files);
        }
        return await request("/chutro/upload-anh", {
          method: "POST",
          body: formData
        });
      },
      async taoPhongTro(data) {
        return await request("/chutro/phong-tro", {
          method: "POST",
          body: data
        });
      },
      async suaPhongTro(id, data) {
        return await request(`/chutro/phong-tro/${id}`, {
          method: "PUT",
          body: data
        });
      },
      async xoaPhongTro(id) {
        return await request(`/chutro/phong-tro/${id}`, {
          method: "DELETE"
        });
      },
      async getPhongTroThungRac() {
        return await request("/chutro/phong-tro/thung-rac");
      },
      async khoiPhucPhongTro(id) {
        return await request(`/chutro/phong-tro/${id}/khoi-phuc`, {
          method: "POST"
        });
      },
      async xoaPhongTroVinhVien(id) {
        return await request(`/chutro/phong-tro/${id}/vinh-vien`, {
          method: "DELETE"
        });
      },
      async donSachThungRac() {
        return await request("/chutro/phong-tro/thung-rac/don-sach", {
          method: "DELETE"
        });
      },
      async doiTrangThaiPhong(id, trangThaiPhong) {
        return await request(`/chutro/phong-tro/${id}/trang-thai`, {
          method: "PATCH",
          body: { trangThaiPhong }
        });
      },
      async getTinDangs(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/chutro/tin-dang?${qs}`);
      },
      async doiTrangThaiTin(id, trangThai) {
        return await request(`/chutro/tin-dang/${id}/trang-thai`, {
          method: "PATCH",
          body: { trangThai, trangThaiMoi: trangThai }
        });
      },
      async giaHanTin(id, soNgayGiaHan = 30) {
        return await request(`/chutro/tin-dang/${id}/gia-han`, {
          method: "POST",
          body: { soNgayGiaHan }
        });
      },
      async getYeuCauLienHe(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/chutro/yeu-cau-lien-he?${qs}`);
      },
      async capNhatYeuCauLienHe(id, data) {
        return await request(`/chutro/yeu-cau-lien-he/${id}`, {
          method: "PUT",
          body: data
        });
      },
      async xoaYeuCauLienHe(id) {
        return await request(`/chutro/yeu-cau-lien-he/${id}`, {
          method: "DELETE"
        });
      },
      async donDepYeuCauDaDong() {
        return await request("/chutro/yeu-cau-lien-he/don-dep-da-dong", {
          method: "DELETE"
        });
      },
      async xuatDanhSachPhongExcel() {
        return await request("/chutro/excel/xuat-phong");
      },
      async taiTepMauExcel() {
        return await request("/chutro/excel/tai-mau");
      },
      async kiemTraFileExcel(file) {
        const fd = new FormData();
        fd.append("file", file);
        return await request("/chutro/excel/kiem-tra-file", {
          method: "POST",
          body: fd
        });
      },
      async xacNhanNhapExcel(danhSachDong) {
        return await request("/chutro/excel/xac-nhan-nhap", {
          method: "POST",
          body: { danhSachDong: Array.isArray(danhSachDong) ? danhSachDong : [] }
        });
      },
      async getHopDongs(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/chutro/hop-dong?${qs}`);
      },
      async getChiTietHopDong(id) {
        return await request(`/chutro/hop-dong/${id}`);
      },
      async kyHopDong(id) {
        return await request(`/chutro/hop-dong/${id}/ky-xac-nhan`, {
          method: "POST"
        });
      },
      async yeuCauNiemPhongBlockchain(id, file) {
        if (file instanceof File || file instanceof Blob) {
          const fd = new FormData();
          fd.append("fileHopDongPdf", file);
          return await request(`/chutro/hop-dong/${id}/yeu-cau-niem-phong-blockchain`, {
            method: "POST",
            body: fd
          });
        }
        return await request(`/chutro/hop-dong/${id}/yeu-cau-niem-phong-blockchain`, {
          method: "POST"
        });
      },
      async taoHopDong(data) {
        return await request("/chutro/tao-hop-dong", {
          method: "POST",
          body: data
        });
      },
      async capNhatThietBiBanGiao(hopDongId, danhSachThietBi) {
        return await request(`/chutro/hop-dong/${encodeURIComponent(hopDongId)}/thiet-bi-ban-giao`, {
          method: "PUT",
          body: {
            danhSachThietBi: Array.isArray(danhSachThietBi) ? danhSachThietBi : null,
            danhSachThietBiJson: typeof danhSachThietBi === "string" ? danhSachThietBi : JSON.stringify(danhSachThietBi)
          }
        });
      },
      async capNhatThoiHanHopDong(hopDongId, data) {
        return await request(`/chutro/hop-dong/${encodeURIComponent(hopDongId)}/thoi-han`, {
          method: "PUT",
          body: data
        });
      },
      async thanhLyTraPhong(hopDongId, data) {
        return await request(`/chutro/hop-dong/${hopDongId}/thanh-ly-tra-phong`, {
          method: "POST",
          body: data
        });
      },
      async giaHanHopDong(hopDongId, data) {
        return await request(`/chutro/hop-dong/${hopDongId}/gia-han`, {
          method: "POST",
          body: data
        });
      },
      async getPhongDangThue() {
        return await request("/chutro/phong-dang-thue");
      },
      async getPhanAnhs(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/chutro/phan-anh${qs ? "?" + qs : ""}`);
      },
      async getChiTietPhanAnh(id) {
        return await request(`/chutro/phan-anh/${encodeURIComponent(id)}`);
      },
      async moTroChuyenNguoiThue(data) {
        return await request("/chutro/phan-anh/mo-tro-chuyen", {
          method: "POST",
          body: data
        });
      },
      async themBinhLuanPhanAnh(id, data) {
        return await request(`/chutro/phan-anh/${encodeURIComponent(id)}/binh-luan`, {
          method: "POST",
          body: data
        });
      },
      async capNhatTrangThaiPhanAnh(id, data) {
        return await request(`/chutro/phan-anh/${encodeURIComponent(id)}/trang-thai`, {
          method: "PATCH",
          body: data
        });
      },
      // Bảng tin xóm trọ (Chủ trọ đăng không cần duyệt)
      async getThongBao(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/chutro/thong-bao${qs ? '?' + qs : ''}`);
      },
      async getChiTietThongBao(id) {
        return await request(`/chutro/thong-bao/${encodeURIComponent(id)}`);
      },
      async taoThongBao(data) {
        return await request("/chutro/thong-bao", {
          method: "POST",
          body: data
        });
      },
      async capNhatThongBao(id, data) {
        return await request(`/chutro/thong-bao/${encodeURIComponent(id)}`, {
          method: "PUT",
          body: data
        });
      },
      async ghimThongBao(id) {
        return await request(`/chutro/thong-bao/${encodeURIComponent(id)}/ghim`, {
          method: "PATCH"
        });
      },
      async xoaThongBao(id) {
        return await request(`/chutro/thong-bao/${encodeURIComponent(id)}`, {
          method: "DELETE"
        });
      },
      async uploadAnhThongBao(file) {
        const formData = new FormData();
        formData.append("file", file);
        return await request("/chutro/thong-bao/upload-anh", {
          method: "POST",
          body: formData
        });
      },
      getTepPdfUrl(id) {
        return `${API_BASE_URL}/chutro/hop-dong/${encodeURIComponent(id)}/tep-pdf`;
      }
    },

    // 5b. Thông báo cá nhân & Cài đặt thông báo (dùng chung mọi vai trò)
    ThongBao: {
      async getDanhSach(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/thong-bao${qs ? '?' + qs : ''}`);
      },
      async getSoChuaDoc() {
        return await request("/thong-bao/so-chua-doc");
      },
      async danhDauDaDoc(id) {
        return await request(`/thong-bao/${encodeURIComponent(id)}/da-doc`, {
          method: "PATCH"
        });
      },
      async docTatCa() {
        return await request("/thong-bao/doc-tat-ca", {
          method: "PATCH"
        });
      },
      async getCaiDat() {
        return await request("/thong-bao/cai-dat");
      },
      async capNhatCaiDat(data) {
        return await request("/thong-bao/cai-dat", {
          method: "PUT",
          body: data
        });
      }
    },

    // 6. Phân hệ Quản trị viên
    Admin: {
      async getDashboard() {
        return await request("/admin/dashboard");
      },
      async getTinKiemDuyet(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/admin/kiem-duyet/tin-dang?${qs}`);
      },
      async getChiTietTinKiemDuyet(id) {
        return await request(`/admin/kiem-duyet/tin-dang/${id}`);
      },
      async pheDuyetTin(id, soNgayHienThi = 30) {
        return await request(`/admin/kiem-duyet/tin-dang/${id}/duyet`, {
          method: "POST",
          body: { soNgayHienThi }
        });
      },
      async tuChoiTin(id, data) {
        return await request(`/admin/kiem-duyet/tin-dang/${id}/tu-choi`, {
          method: "POST",
          body: data
        });
      },
      async getBaoCaoViPham(daXuLy = null) {
        const qs = daXuLy !== null ? `?daXuLy=${daXuLy}` : "";
        return await request(`/admin/bao-cao-vi-pham${qs}`);
      },
      async xuLyBaoCaoViPham(id, data) {
        return await request(`/admin/bao-cao-vi-pham/${id}/xu-ly`, {
          method: "POST",
          body: data
        });
      },
      async getPhanAnhQuanTri() {
        return await request("/admin/phan-anh");
      },
      async phanHoiPhanAnh(id, data) {
        return await request(`/admin/phan-anh/${id}/phan-hoi`, {
          method: "POST",
          body: data
        });
      },
      async getNguoiDungs(params = {}) {
        const qs = new URLSearchParams(params).toString();
        return await request(`/admin/nguoi-dung?${qs}`);
      },
      async taoNguoiDung(data) {
        return await request("/admin/nguoi-dung", {
          method: "POST",
          body: data
        });
      },
      async suaNguoiDung(id, data) {
        return await request(`/admin/nguoi-dung/${id}`, {
          method: "PUT",
          body: data
        });
      },
      async xoaNguoiDung(id) {
        return await request(`/admin/nguoi-dung/${id}`, {
          method: "DELETE"
        });
      },
      async doiTrangThaiUser(id, trangThaiTaiKhoan) {
        return await request(`/admin/nguoi-dung/${id}/trang-thai`, {
          method: "PATCH",
          body: { trangThaiTaiKhoan }
        });
      },
      // Master Data CRUD
      async getKhuVucs() { return await request("/admin/danhmuc/khu-vuc"); },
      async taoKhuVuc(data) { return await request("/admin/danhmuc/khu-vuc", { method: "POST", body: data }); },
      async suaKhuVuc(id, data) { return await request(`/admin/danhmuc/khu-vuc/${id}`, { method: "PUT", body: data }); },
      async xoaKhuVuc(id) { return await request(`/admin/danhmuc/khu-vuc/${id}`, { method: "DELETE" }); },

      async getTruongHocs() { return await request("/admin/danhmuc/truong-hoc"); },
      async taoTruongHoc(data) { return await request("/admin/danhmuc/truong-hoc", { method: "POST", body: data }); },
      async suaTruongHoc(id, data) { return await request(`/admin/danhmuc/truong-hoc/${id}`, { method: "PUT", body: data }); },
      async xoaTruongHoc(id) { return await request(`/admin/danhmuc/truong-hoc/${id}`, { method: "DELETE" }); },

      async getTienIchs() { return await request("/admin/danhmuc/tien-ich"); },
      async taoTienIch(data) { return await request("/admin/danhmuc/tien-ich", { method: "POST", body: data }); },
      async suaTienIch(id, data) { return await request(`/admin/danhmuc/tien-ich/${id}`, { method: "PUT", body: data }); },
      async xoaTienIch(id) { return await request(`/admin/danhmuc/tien-ich/${id}`, { method: "DELETE" }); },

      // Kiểm duyệt & Niêm phong Hợp đồng Blockchain (Sepolia)
      async getHopDongBlockchain(trangThai = "") {
        const qs = trangThai ? `?trangThai=${encodeURIComponent(trangThai)}` : "";
        return await request(`/admin/kiem-duyet/hop-dong-blockchain${qs}`);
      },
      async getChiTietHopDongBlockchain(id) {
        return await request(`/admin/kiem-duyet/hop-dong-blockchain/${encodeURIComponent(id)}`);
      },
      async duyetHopDongBlockchain(id) {
        return await request(`/admin/kiem-duyet/hop-dong-blockchain/${encodeURIComponent(id)}/duyet`, {
          method: "POST"
        });
      },
      async niemPhongHopDongBlockchain(id) {
        return await request(`/admin/kiem-duyet/hop-dong-blockchain/${encodeURIComponent(id)}/niem-phong`, {
          method: "POST"
        });
      },
      async getCayHopDongBlockchain() {
        return await request("/admin/cay-hop-dong-blockchain");
      },
      getTepPdfUrl(id) {
        return `${API_BASE_URL}/admin/hop-dong/${encodeURIComponent(id)}/tep-pdf`;
      }
    },
    Blockchain: {
      async xacThucHash(hash) {
        return await request(`/admin/xac-thuc-hop-dong/${encodeURIComponent(hash)}`);
      },
      async kiemTraFile(file) {
        const fd = new FormData();
        fd.append("file", file);
        return await request("/admin/xac-thuc-hop-dong/kiem-tra-file", {
          method: "POST",
          body: fd
        });
      }
    }
  };

  // Xuất ra phạm vi toàn cục
  window.TSV_API = API;
})();
