/**
 * student-notices.js — Trang Bảng tin xóm trọ dành cho Sinh viên
 * Hiển thị các thông báo từ chủ trọ gửi chung cho xóm hoặc riêng cho phòng của bạn.
 */
document.addEventListener("DOMContentLoaded", async () => {
  if (!window.TSV_API || !window.TSV_API.isAuthenticated()) {
    window.location.href = "login.html?redirect=student-notices.html";
    return;
  }
  const user = window.TSV_API.getUser();
  if (user && user.vaiTro !== "SinhVien") {
    if (window.TSV?.toast) {
      TSV.toast({ type: "warning", title: "Từ chối truy cập", msg: "Trang này chỉ dành cho tài khoản Sinh viên." });
    }
    window.location.href = user.vaiTro === "ChuTro" ? "landlord-dashboard.html" : (user.vaiTro === "QuanTri" ? "admin-dashboard.html" : "index.html");
    return;
  }

  // DOM Elements
  const container = document.getElementById("student-notices-container");
  const filterSearch = document.getElementById("filter-search-sv");
  const filterScope = document.getElementById("filter-scope-sv");
  const filterType = document.getElementById("filter-type-sv");
  const filterPriority = document.getElementById("filter-priority-sv");
  const btnReset = document.getElementById("btn-reset-sv");

  const houseBanner = document.getElementById("house-info-banner");
  const noContractBanner = document.getElementById("no-contract-banner");
  const houseRoomName = document.getElementById("house-room-name");
  const houseLandlordInfo = document.getElementById("house-landlord-info");

  // Lightbox
  const lightboxModal = document.getElementById("lightbox-modal");
  const lightboxImg = document.getElementById("lightbox-img");
  const btnCloseLightbox = document.getElementById("btn-close-lightbox");

  const LOAI_LABELS = {
    "Chung": "Thông báo chung",
    "DienNuoc": "Tiền điện & nước",
    "AnNinh": "An ninh trật tự",
    "VeSinh": "Vệ sinh môi trường",
    "ThuTien": "Thu tiền phòng"
  };

  const PRIORITY_LABELS = {
    "BinhThuong": "Bình thường",
    "QuanTrong": "Quan trọng",
    "KhanCap": "Khẩn cấp"
  };

  function resolveImgUrl(url) {
    if (!url) return "";
    if (window.TSV?.img) return TSV.img(url);
    if (url.startsWith("http://") || url.startsWith("https://") || url.startsWith("data:")) return url;
    const base = window.TSV_API?.BASE_URL ? window.TSV_API.BASE_URL.replace(/\/api\/?$/i, "") : "http://localhost:5000";
    return url.startsWith("/") ? `${base}${url}` : `${base}/${url}`;
  }

  // 1. Kiểm tra hợp đồng và nạp thông tin nhà trọ
  async function checkContractInfo() {
    try {
      const res = await window.TSV_API.SinhVien.getDashboard();
      if (res && res.thanhCong && res.duLieu) {
        const d = res.duLieu;
        if (d.coHopDongHienTai && d.hopDongHienTai) {
          const hd = d.hopDongHienTai;
          houseBanner.style.display = "block";
          noContractBanner.style.display = "none";
          houseRoomName.textContent = hd.tieuDePhong ? `Phòng: ${hd.tieuDePhong} (${hd.diaChiPhong || ''})` : "Phòng đang thuê";
          houseLandlordInfo.textContent = `Chủ trọ: ${hd.hoTenChuTro || 'Chủ trọ'} · SĐT: ${hd.soDienThoaiChuTro || 'Chưa cập nhật'}`;
        } else {
          houseBanner.style.display = "none";
          noContractBanner.style.display = "block";
        }
      }
    } catch (e) {
      console.warn("Lỗi kiểm tra thông tin hợp đồng:", e);
    }
  }

  // 2. Tải danh sách thông báo
  async function loadNotices() {
    container.innerHTML = `
      <div class="card p-5 text-center t-muted">
        <i data-lucide="loader-2" class="spin mb-2" style="width:28px;height:28px;display:inline-block"></i>
        <div>Đang tải thông báo xóm trọ...</div>
      </div>
    `;
    if (window.lucide) window.lucide.createIcons();

    try {
      const params = {};
      if (filterSearch && filterSearch.value.trim()) params.tuKhoa = filterSearch.value.trim();
      if (filterScope && filterScope.value && filterScope.value !== "TatCa") params.phamVi = filterScope.value;
      if (filterType && filterType.value && filterType.value !== "TatCa") params.loaiThongBao = filterType.value;
      if (filterPriority && filterPriority.value && filterPriority.value !== "TatCa") params.mucDoUuTien = filterPriority.value;

      const res = await window.TSV_API.SinhVien.getThongBaoXomTro(params);
      if (res && res.thanhCong && Array.isArray(res.duLieu)) {
        renderNotices(res.duLieu);
      } else {
        container.innerHTML = `<div class="card p-5 text-center t-muted">Không có dữ liệu bảng tin.</div>`;
      }
    } catch (err) {
      console.error(err);
      container.innerHTML = `<div class="card p-5 text-center t-muted">Đã xảy ra lỗi khi kết nối bảng tin xóm trọ.</div>`;
    }
  }

  // Render danh sách
  function renderNotices(items) {
    if (!items || items.length === 0) {
      container.innerHTML = `
        <div class="card p-5 text-center t-muted" style="border:2px dashed var(--c-border)">
          <i data-lucide="bell-off" style="width:40px;height:40px;margin:0 auto 12px;opacity:0.6"></i>
          <h4 class="h4 mb-1">Hiện không có thông báo nào</h4>
          <p class="t-small mb-0">Chủ trọ chưa gửi thông báo nào mới hoặc tất cả thông báo trước đó đã hết hạn.</p>
        </div>
      `;
      if (window.lucide) window.lucide.createIcons();
      return;
    }

    container.innerHTML = items.map(t => {
      const typeLabel = LOAI_LABELS[t.loaiThongBao] || t.loaiThongBao || "Thông báo";
      const prioLabel = PRIORITY_LABELS[t.mucDoUuTien] || t.mucDoUuTien || "Bình thường";
      const isPinned = t.ghimDauTrang;

      let roomScopeBadge = '<span class="badge badge-neutral"><i data-lucide="home"></i> Toàn xóm trọ</span>';
      if (t.phongTroId) {
        roomScopeBadge = `<span class="badge badge-pending"><i data-lucide="door-closed"></i> Dành riêng phòng bạn (${escapeHtml(t.maPhong || t.tieuDePhong || '')})</span>`;
      }

      const postDate = t.createdAt ? new Date(t.createdAt).toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" }) : "";
      let expiryHtml = "";
      if (t.ngayHetHan) {
        const expDate = new Date(t.ngayHetHan).toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" });
        expiryHtml = `<span class="badge badge-warning"><i data-lucide="clock"></i> Hạn: ${expDate}</span>`;
      }

      let imageHtml = "";
      if (t.hinhAnh) {
        const fullImg = resolveImgUrl(t.hinhAnh);
        imageHtml = `
          <div style="margin-top:10px;max-width:540px">
            <img src="${escapeHtml(fullImg)}" alt="Ảnh thông báo" class="notice-img-thumb" data-zoom-img="${escapeHtml(fullImg)}" title="Nhấp để xem ảnh to" onerror="this.parentElement.style.display='none'">
          </div>
        `;
      }

      const isUnread = !t.daDoc;
      return `
        <article class="notice-card ${isPinned ? 'is-pinned' : ''}" data-notice-id="${escapeHtml(t.id)}">
          <div class="row-between" style="align-items:flex-start;gap:8px">
            <div class="notice-card__meta">
              ${isUnread ? '<span class="badge" data-unread-badge style="background:var(--c-error, #dc2626);color:#fff">Mới</span>' : ''}
              ${isPinned ? '<span class="notice-pinned-badge"><i data-lucide="pin" style="width:11px;height:11px"></i> Thông báo ghim</span>' : ''}
              ${roomScopeBadge}
              <span class="badge priority-badge-${t.mucDoUuTien}">${prioLabel}</span>
              <span class="badge badge-neutral">${typeLabel}</span>
              ${expiryHtml}
            </div>
            ${isUnread ? `<button type="button" class="btn btn-secondary btn-sm btn-mark-notice-read" data-id="${escapeHtml(t.id)}"><i data-lucide="check"></i> Đã đọc</button>` : ''}
          </div>

          <div>
            <h2 class="h3 mb-1" style="font-size:1.2rem;color:var(--c-text)">${escapeHtml(t.tieuDe)}</h2>
            <div class="t-xs t-muted">
              <i data-lucide="user" style="width:12px;height:12px;display:inline-block;vertical-align:middle;margin-right:2px"></i> ${escapeHtml(t.hoTenChuTro || 'Chủ trọ')} · 
              <i data-lucide="calendar" style="width:12px;height:12px;display:inline-block;vertical-align:middle;margin-right:2px"></i> ${postDate}
            </div>
          </div>

          <div class="notice-content">${escapeHtml(t.noiDung)}</div>

          ${imageHtml}
        </article>
      `;
    }).join("");

    if (window.lucide) window.lucide.createIcons();

    // Zoom ảnh
    container.querySelectorAll("[data-zoom-img]").forEach(img => {
      img.addEventListener("click", () => {
        lightboxImg.src = img.getAttribute("data-zoom-img");
        if (lightboxModal.showModal) lightboxModal.showModal();
        else lightboxModal.classList.add("is-open");
      });
    });

    // Đánh dấu đã đọc
    container.querySelectorAll(".btn-mark-notice-read").forEach(btn => {
      btn.addEventListener("click", async () => {
        const id = btn.dataset.id;
        btn.disabled = true;
        try {
          await window.TSV_API.SinhVien.danhDauDaDocThongBaoXomTro(id);
          const card = btn.closest(".notice-card");
          card?.querySelector("[data-unread-badge]")?.remove();
          btn.remove();
        } catch {
          btn.disabled = false;
        }
      });
    });
  }

  // Lightbox close
  function closeLightbox() {
    if (lightboxModal.close) lightboxModal.close();
    else lightboxModal.classList.remove("is-open");
  }
  if (btnCloseLightbox) btnCloseLightbox.addEventListener("click", closeLightbox);
  if (lightboxModal) {
    lightboxModal.addEventListener("click", (e) => {
      if (e.target === lightboxModal) closeLightbox();
    });
  }

  // Tìm kiếm và lọc
  let searchDebounce;
  if (filterSearch) {
    filterSearch.addEventListener("input", () => {
      clearTimeout(searchDebounce);
      searchDebounce = setTimeout(loadNotices, 350);
    });
  }
  if (filterScope) filterScope.addEventListener("change", loadNotices);
  if (filterType) filterType.addEventListener("change", loadNotices);
  if (filterPriority) filterPriority.addEventListener("change", loadNotices);

  if (btnReset) {
    btnReset.addEventListener("click", () => {
      if (filterSearch) filterSearch.value = "";
      if (filterScope) filterScope.value = "TatCa";
      if (filterType) filterType.value = "TatCa";
      if (filterPriority) filterPriority.value = "TatCa";
      loadNotices();
    });
  }

  function escapeHtml(str) {
    if (!str) return "";
    return str
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#039;");
  }

  // Khởi tạo
  await checkContractInfo();
  await loadNotices();
});
