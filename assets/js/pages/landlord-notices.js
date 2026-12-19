/**
 * landlord-notices.js — Quản lý Bảng tin xóm trọ cho Chủ trọ
 * Hỗ trợ tạo, sửa, xóa, ghim thông báo, tải ảnh, lọc theo phòng và hạn tin.
 */
document.addEventListener("DOMContentLoaded", async () => {
  if (!window.TSV_API || !window.TSV_API.isAuthenticated()) {
    window.location.href = "login.html?redirect=landlord-notices.html";
    return;
  }
  const user = window.TSV_API.getUser();
  if (user && user.vaiTro !== "ChuTro") {
    if (window.TSV?.toast) {
      TSV.toast({ type: "warning", title: "Từ chối truy cập", msg: "Trang này chỉ dành cho tài khoản Chủ trọ." });
    }
    window.location.href = "index.html";
    return;
  }

  // DOM Elements
  const container = document.getElementById("notices-container");
  const filterSearch = document.getElementById("filter-search");
  const filterRoom = document.getElementById("filter-room");
  const filterType = document.getElementById("filter-type");
  const filterPriority = document.getElementById("filter-priority");
  const filterStatus = document.getElementById("filter-status");
  const btnReset = document.getElementById("btn-reset-filters");

  // Stats
  const statTotal = document.getElementById("stat-total");
  const statPinned = document.getElementById("stat-pinned");
  const statUrgent = document.getElementById("stat-urgent");
  const statExpired = document.getElementById("stat-expired");

  // Modal Elements
  const modal = document.getElementById("notice-modal");
  const modalTitle = document.getElementById("modal-title");
  const formNotice = document.getElementById("form-notice");
  const btnOpenCreate = document.getElementById("btn-open-create");
  const btnCloseModal = document.getElementById("btn-close-modal");
  const btnCancelModal = document.getElementById("btn-cancel-modal");
  const btnSaveNotice = document.getElementById("btn-save-notice");

  // Form Fields
  const inpId = document.getElementById("notice-id");
  const inpTitle = document.getElementById("inp-title");
  const inpType = document.getElementById("inp-type");
  const inpPriority = document.getElementById("inp-priority");
  const inpRoom = document.getElementById("inp-room");
  const inpExpiry = document.getElementById("inp-expiry");
  const inpPinned = document.getElementById("inp-pinned");
  const inpContent = document.getElementById("inp-content");
  const inpImageFile = document.getElementById("inp-image-file");
  const inpImageUrl = document.getElementById("inp-image-url");
  const btnTriggerUpload = document.getElementById("btn-trigger-upload");
  const uploadStatusText = document.getElementById("upload-status-text");
  const imagePreviewWrapper = document.getElementById("image-preview-wrapper");
  const imagePreviewImg = document.getElementById("image-preview-img");
  const btnRemoveImage = document.getElementById("btn-remove-image");

  // Lightbox
  const lightboxModal = document.getElementById("lightbox-modal");
  const lightboxImg = document.getElementById("lightbox-img");
  const btnCloseLightbox = document.getElementById("btn-close-lightbox");

  let roomsList = [];
  let currentNotices = [];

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

  function toDatetimeLocalValue(dateStr) {
    if (!dateStr) return "";
    const d = new Date(dateStr);
    if (isNaN(d.getTime())) return "";
    const pad = n => String(n).padStart(2, '0');
    return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
  }

  // 1. Tải danh sách phòng trọ để hiển thị dropdown phạm vi
  async function loadRooms() {
    try {
      const res = await window.TSV_API.ChuTro.getPhongTros({ pageSize: 200 });
      if (res && res.thanhCong && res.duLieu) {
        roomsList = res.duLieu.danhSach || res.duLieu || [];

        filterRoom.innerHTML = '<option value="TatCa">Tất cả phạm vi</option><option value="Chung">Chung toàn xóm</option>';
        inpRoom.innerHTML = '<option value="Chung">Gửi toàn bộ xóm trọ</option>';

        roomsList.forEach(p => {
          const roomCode = p.maPhong || p.id;
          const optText = `Phòng ${roomCode}${p.tieuDe ? ' — ' + p.tieuDe : ''}`.trim();
          filterRoom.insertAdjacentHTML("beforeend", `<option value="${escapeHtml(p.id)}">${escapeHtml(optText)}</option>`);
          inpRoom.insertAdjacentHTML("beforeend", `<option value="${escapeHtml(p.id)}">${escapeHtml(optText)}</option>`);
        });
      }
    } catch (err) {
      console.warn("Không thể tải danh sách phòng:", err);
    }
  }

  // 2. Tải danh sách thông báo
  async function loadNotices() {
    container.innerHTML = `
      <div class="card p-5 text-center t-muted" style="grid-column:1/-1">
        <i data-lucide="loader-2" class="spin mb-2" style="width:28px;height:28px;display:inline-block"></i>
        <div>Đang tải dữ liệu bảng tin...</div>
      </div>
    `;
    if (window.lucide) window.lucide.createIcons();

    try {
      const params = {};
      if (filterSearch.value.trim()) params.tuKhoa = filterSearch.value.trim();
      if (filterRoom.value && filterRoom.value !== "TatCa") params.phongTroId = filterRoom.value;
      if (filterType.value && filterType.value !== "TatCa") params.loaiThongBao = filterType.value;
      if (filterPriority.value && filterPriority.value !== "TatCa") params.mucDoUuTien = filterPriority.value;
      if (filterStatus.value && filterStatus.value !== "all") params.trangThai = filterStatus.value;

      const res = await window.TSV_API.ChuTro.getThongBao(params);
      if (res && res.thanhCong && Array.isArray(res.duLieu)) {
        currentNotices = res.duLieu;
        renderNotices(currentNotices);
        if (res.thongKe) {
          statTotal.textContent = res.thongKe.tongSo ?? 0;
          statPinned.textContent = res.thongKe.dangGhim ?? 0;
          statUrgent.textContent = res.thongKe.khanCapQuanTrong ?? 0;
          statExpired.textContent = res.thongKe.daHetHan ?? 0;
        } else {
          updateStats(currentNotices);
        }
      } else {
        container.innerHTML = `<div class="card p-5 text-center t-muted" style="grid-column:1/-1">Không thể tải thông báo.</div>`;
      }
    } catch (err) {
      console.error(err);
      container.innerHTML = `<div class="card p-5 text-center t-muted" style="grid-column:1/-1">Đã xảy ra lỗi khi tải thông báo xóm trọ.</div>`;
    }
  }

  function updateStats(items) {
    const total = items.length;
    const pinned = items.filter(i => i.ghimDauTrang).length;
    const urgent = items.filter(i => i.mucDoUuTien === "KhanCap" || i.mucDoUuTien === "QuanTrong").length;
    const expired = items.filter(i => i.daHetHan).length;

    statTotal.textContent = total;
    statPinned.textContent = pinned;
    statUrgent.textContent = urgent;
    statExpired.textContent = expired;
  }

  // Render danh sách thẻ thông báo
  function renderNotices(items) {
    if (!items || items.length === 0) {
      container.innerHTML = `
        <div class="card p-5 text-center t-muted" style="grid-column:1/-1;border:2px dashed var(--c-border)">
          <i data-lucide="bell-off" style="width:40px;height:40px;margin:0 auto 12px;opacity:0.6"></i>
          <h4 class="h4 mb-1">Chưa có thông báo nào</h4>
          <p class="t-small mb-3">Bạn chưa đăng thông báo nào phù hợp với bộ lọc hiện tại.</p>
          <button type="button" class="btn btn-primary btn-sm" onclick="document.getElementById('btn-open-create').click()">
            <i data-lucide="plus-circle"></i> Đăng thông báo đầu tiên
          </button>
        </div>
      `;
      if (window.lucide) window.lucide.createIcons();
      return;
    }

    container.innerHTML = items.map(t => {
      const typeLabel = LOAI_LABELS[t.loaiThongBao] || t.loaiThongBao || "Thông báo";
      const prioLabel = PRIORITY_LABELS[t.mucDoUuTien] || t.mucDoUuTien || "Bình thường";
      const isPinned = t.ghimDauTrang;
      const isExpired = t.daHetHan;

      let roomScopeBadge = '<span class="badge badge-neutral"><i data-lucide="home"></i> Toàn xóm trọ</span>';
      if (t.phongTroId) {
        roomScopeBadge = `<span class="badge badge-pending"><i data-lucide="door-closed"></i> Phòng ${escapeHtml(t.maPhong || t.tieuDePhong || t.phongTroId)}</span>`;
      }

      const postDate = t.createdAt ? new Date(t.createdAt).toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" }) : "";
      let expiryHtml = "";
      if (t.ngayHetHan) {
        const expDate = new Date(t.ngayHetHan).toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" });
        if (isExpired) {
          expiryHtml = `<span class="badge badge-expired"><i data-lucide="clock"></i> Hết hạn lúc: ${expDate}</span>`;
        } else {
          expiryHtml = `<span class="badge badge-warning"><i data-lucide="clock"></i> Hết hạn: ${expDate}</span>`;
        }
      }

      let imageHtml = "";
      if (t.hinhAnh) {
        const fullImg = resolveImgUrl(t.hinhAnh);
        imageHtml = `
          <div style="margin-top:6px">
            <img src="${escapeHtml(fullImg)}" alt="Ảnh thông báo" class="notice-img-thumb" data-zoom-img="${escapeHtml(fullImg)}" onerror="this.parentElement.style.display='none'">
          </div>
        `;
      }

      return `
        <article class="notice-card ${isPinned ? 'is-pinned' : ''} ${isExpired ? 'is-expired' : ''}" data-id="${t.id}">
          <div class="notice-card__top">
            <div class="notice-card__meta">
              ${isPinned ? '<span class="notice-pinned-badge"><i data-lucide="pin" style="width:11px;height:11px"></i> Đang ghim</span>' : ''}
              ${roomScopeBadge}
              <span class="badge priority-badge-${t.mucDoUuTien}">${prioLabel}</span>
              <span class="badge badge-neutral">${typeLabel}</span>
              ${expiryHtml}
            </div>
            <div class="notice-card__actions">
              <button type="button" class="btn btn-icon btn-secondary btn-sm btn-toggle-pin" data-id="${t.id}" title="${isPinned ? 'Bỏ ghim' : 'Ghim lên đầu'}">
                <i data-lucide="pin" style="${isPinned ? 'color:var(--c-accent-700)' : ''}"></i>
              </button>
              <button type="button" class="btn btn-icon btn-secondary btn-sm btn-edit-notice" data-id="${t.id}" title="Sửa thông báo">
                <i data-lucide="edit-3"></i>
              </button>
              <button type="button" class="btn btn-icon btn-secondary btn-sm btn-delete-notice" data-id="${t.id}" title="Xóa thông báo" style="color:var(--c-error)">
                <i data-lucide="trash-2"></i>
              </button>
            </div>
          </div>

          <div>
            <h3 class="h4 mb-1" style="color:var(--c-text);font-size:1.1rem">${escapeHtml(t.tieuDe)}</h3>
            <div class="t-xs t-muted"><i data-lucide="calendar" style="width:12px;height:12px;display:inline-block;vertical-align:middle;margin-right:2px"></i> Đăng lúc: ${postDate}</div>
          </div>

          <div class="notice-content">${escapeHtml(t.noiDung)}</div>

          ${imageHtml}
        </article>
      `;
    }).join("");

    if (window.lucide) window.lucide.createIcons();
    bindCardEvents();
  }

  function bindCardEvents() {
    // Zoom ảnh
    container.querySelectorAll("[data-zoom-img]").forEach(img => {
      img.addEventListener("click", () => {
        lightboxImg.src = img.getAttribute("data-zoom-img");
        if (lightboxModal.showModal) lightboxModal.showModal();
        else lightboxModal.classList.add("is-open");
      });
    });

    // Toggle Pin
    container.querySelectorAll(".btn-toggle-pin").forEach(btn => {
      btn.addEventListener("click", async () => {
        const id = btn.dataset.id;
        try {
          btn.disabled = true;
          const res = await window.TSV_API.ChuTro.ghimThongBao(id);
          if (res && res.thanhCong) {
            if (window.TSV?.toast) {
              TSV.toast({ type: "success", title: res.thongBao || "Đã cập nhật trạng thái ghim!" });
            }
            loadNotices();
          } else {
            if (window.TSV?.toast) {
              TSV.toast({ type: "error", title: res?.thongBao || "Không thể thay đổi trạng thái ghim." });
            }
          }
        } catch (e) {
          if (window.TSV?.toast) {
            TSV.toast({ type: "error", title: "Lỗi kết nối khi ghim thông báo." });
          }
        } finally {
          btn.disabled = false;
        }
      });
    });

    // Sửa
    container.querySelectorAll(".btn-edit-notice").forEach(btn => {
      btn.addEventListener("click", () => {
        const id = btn.dataset.id;
        const item = currentNotices.find(n => n.id === id);
        if (item) openEditModal(item);
      });
    });

    // Xóa
    container.querySelectorAll(".btn-delete-notice").forEach(btn => {
      btn.addEventListener("click", async () => {
        const id = btn.dataset.id;
        const item = currentNotices.find(n => n.id === id);
        const confirmTitle = item ? `"${item.tieuDe}"` : "thông báo này";

        const ok = await (window.TSV?.confirm ? TSV.confirm({
          title: "Xóa thông báo xóm trọ",
          message: `Bạn có chắc chắn muốn xóa ${confirmTitle}? Hành động này sẽ ẩn thông báo khỏi người thuê.`,
          confirmText: "Xóa thông báo",
          tone: "danger"
        }) : Promise.resolve(confirm(`Bạn có chắc chắn muốn xóa ${confirmTitle}?`)));

        if (!ok) return;

        try {
          btn.disabled = true;
          const res = await window.TSV_API.ChuTro.xoaThongBao(id);
          if (res && res.thanhCong) {
            if (window.TSV?.toast) {
              TSV.toast({ type: "success", title: "Đã xóa thông báo xóm trọ." });
            }
            loadNotices();
          } else {
            if (window.TSV?.toast) {
              TSV.toast({ type: "error", title: res?.thongBao || "Không thể xóa thông báo." });
            }
          }
        } catch (e) {
          if (window.TSV?.toast) {
            TSV.toast({ type: "error", title: "Lỗi khi xóa thông báo." });
          }
        } finally {
          btn.disabled = false;
        }
      });
    });
  }

  // Mở modal tạo mới
  btnOpenCreate.addEventListener("click", () => {
    inpRoom.querySelectorAll("option[data-temp-room]").forEach(opt => opt.remove());
    formNotice.reset();
    inpId.value = "";
    inpImageUrl.value = "";
    imagePreviewWrapper.style.display = "none";
    imagePreviewImg.src = "";
    uploadStatusText.textContent = "Tối đa 5MB (.jpg, .png, .webp)";
    modalTitle.textContent = "Đăng thông báo mới";
    btnSaveNotice.innerHTML = '<i data-lucide="check"></i> Đăng thông báo';
    if (modal.showModal) modal.showModal();
    else modal.classList.add("is-open");
    if (window.lucide) window.lucide.createIcons();
    inpTitle.focus();
  });

  // Mở modal sửa
  function openEditModal(item) {
    inpRoom.querySelectorAll("option[data-temp-room]").forEach(opt => opt.remove());
    inpId.value = item.id;
    inpTitle.value = item.tieuDe || "";
    inpType.value = item.loaiThongBao || "Chung";
    inpPriority.value = item.mucDoUuTien || "BinhThuong";

    if (item.phongTroId) {
      const hasOption = Array.from(inpRoom.options).some(opt => opt.value === item.phongTroId);
      if (!hasOption) {
        const fallbackLabel = `Phòng ${item.maPhong || item.tieuDePhong || item.phongTroId} (không còn hoạt động)`;
        inpRoom.insertAdjacentHTML("beforeend", `<option value="${escapeHtml(item.phongTroId)}" data-temp-room="true">${escapeHtml(fallbackLabel)}</option>`);
      }
      inpRoom.value = item.phongTroId;
    } else {
      inpRoom.value = "Chung";
    }

    inpPinned.checked = !!item.ghimDauTrang;
    inpContent.value = item.noiDung || "";
    inpExpiry.value = toDatetimeLocalValue(item.ngayHetHan);

    if (item.hinhAnh) {
      inpImageUrl.value = item.hinhAnh;
      imagePreviewImg.src = resolveImgUrl(item.hinhAnh);
      imagePreviewWrapper.style.display = "block";
      uploadStatusText.textContent = "Đã có ảnh đính kèm.";
    } else {
      inpImageUrl.value = "";
      imagePreviewWrapper.style.display = "none";
      imagePreviewImg.src = "";
      uploadStatusText.textContent = "Tối đa 5MB (.jpg, .png, .webp)";
    }

    modalTitle.textContent = "Chỉnh sửa thông báo";
    btnSaveNotice.innerHTML = '<i data-lucide="check"></i> Lưu thay đổi';
    if (modal.showModal) modal.showModal();
    else modal.classList.add("is-open");
    if (window.lucide) window.lucide.createIcons();
  }

  // Đóng modal
  function closeModal() {
    if (modal.close) modal.close();
    else modal.classList.remove("is-open");
  }
  btnCloseModal.addEventListener("click", closeModal);
  btnCancelModal.addEventListener("click", closeModal);

  // Lightbox close
  function closeLightbox() {
    if (lightboxModal.close) lightboxModal.close();
    else lightboxModal.classList.remove("is-open");
  }
  btnCloseLightbox.addEventListener("click", closeLightbox);
  lightboxModal.addEventListener("click", (e) => {
    if (e.target === lightboxModal) closeLightbox();
  });

  // Upload ảnh
  btnTriggerUpload.addEventListener("click", () => inpImageFile.click());

  inpImageFile.addEventListener("change", async () => {
    const file = inpImageFile.files[0];
    if (!file) return;

    if (file.size > 5 * 1024 * 1024) {
      if (window.TSV?.toast) {
        TSV.toast({ type: "warning", title: "Ảnh quá lớn", msg: "Kích thước tệp vượt quá 5MB. Vui lòng chọn ảnh nhỏ hơn." });
      }
      inpImageFile.value = "";
      return;
    }

    uploadStatusText.textContent = "Đang tải ảnh lên máy chủ...";
    btnTriggerUpload.disabled = true;

    try {
      const res = await window.TSV_API.ChuTro.uploadAnhThongBao(file);
      if (res && res.thanhCong && res.duongDan) {
        inpImageUrl.value = res.duongDan;
        imagePreviewImg.src = resolveImgUrl(res.duongDan);
        imagePreviewWrapper.style.display = "block";
        uploadStatusText.textContent = "Tải ảnh thành công!";
        if (window.TSV?.toast) {
          TSV.toast({ type: "success", title: "Đã tải ảnh đính kèm thành công!" });
        }
      } else {
        if (window.TSV?.toast) {
          TSV.toast({ type: "error", title: res?.thongBao || "Tải ảnh thất bại." });
        }
        uploadStatusText.textContent = "Tải ảnh thất bại.";
      }
    } catch (err) {
      console.error(err);
      if (window.TSV?.toast) {
        TSV.toast({ type: "error", title: "Lỗi kết nối tải ảnh lên máy chủ." });
      }
      uploadStatusText.textContent = "Lỗi khi tải ảnh.";
    } finally {
      btnTriggerUpload.disabled = false;
      inpImageFile.value = "";
      if (window.lucide) window.lucide.createIcons();
    }
  });

  // Xóa ảnh đã chọn
  btnRemoveImage.addEventListener("click", () => {
    inpImageUrl.value = "";
    imagePreviewImg.src = "";
    imagePreviewWrapper.style.display = "none";
    uploadStatusText.textContent = "Đã gỡ ảnh. Tối đa 5MB (.jpg, .png, .webp)";
  });

  // Submit form Đăng / Sửa
  formNotice.addEventListener("submit", async (e) => {
    e.preventDefault();

    const title = inpTitle.value.trim();
    const content = inpContent.value.trim();
    if (!title) {
      if (window.TSV?.toast) TSV.toast({ type: "warning", title: "Vui lòng nhập tiêu đề thông báo." });
      inpTitle.focus();
      return;
    }
    if (!content) {
      if (window.TSV?.toast) TSV.toast({ type: "warning", title: "Vui lòng nhập nội dung thông báo." });
      inpContent.focus();
      return;
    }
    if (!inpRoom.value) {
      if (window.TSV?.toast) TSV.toast({ type: "warning", title: "Phạm vi phòng trọ không hợp lệ." });
      inpRoom.focus();
      return;
    }

    let expiryIso = null;
    if (inpExpiry.value) {
      const d = new Date(inpExpiry.value);
      if (!isNaN(d.getTime())) {
        if (d.getTime() <= Date.now()) {
          if (window.TSV?.toast) TSV.toast({ type: "warning", title: "Thời hạn hiển thị phải ở tương lai." });
          inpExpiry.focus();
          return;
        }
        expiryIso = d.toISOString();
      }
    }

    const payload = {
      tieuDe: title,
      noiDung: content,
      loaiThongBao: inpType.value,
      mucDoUuTien: inpPriority.value,
      phongTroId: inpRoom.value === "Chung" ? null : inpRoom.value,
      ghimDauTrang: inpPinned.checked,
      hinhAnh: inpImageUrl.value.trim() || null,
      ngayHetHan: expiryIso
    };

    const editId = inpId.value;
    btnSaveNotice.disabled = true;
    btnSaveNotice.innerHTML = '<i data-lucide="loader-2" class="spin"></i> Đang xử lý...';
    if (window.lucide) window.lucide.createIcons();

    try {
      let res;
      if (editId) {
        res = await window.TSV_API.ChuTro.capNhatThongBao(editId, payload);
      } else {
        res = await window.TSV_API.ChuTro.taoThongBao(payload);
      }

      if (res && res.thanhCong) {
        closeModal();
        if (window.TSV?.toast) {
          TSV.toast({ type: "success", title: editId ? "Đã lưu thay đổi thông báo!" : "Đăng thông báo xóm trọ thành công!" });
        }
        loadNotices();
      } else {
        if (window.TSV?.toast) {
          TSV.toast({ type: "error", title: res?.thongBao || "Có lỗi xảy ra khi lưu thông báo." });
        }
      }
    } catch (err) {
      console.error(err);
      if (window.TSV?.toast) {
        TSV.toast({ type: "error", title: "Đã xảy ra lỗi khi kết nối tới máy chủ." });
      }
    } finally {
      btnSaveNotice.disabled = false;
      btnSaveNotice.innerHTML = editId ? '<i data-lucide="check"></i> Lưu thay đổi' : '<i data-lucide="check"></i> Đăng thông báo';
      if (window.lucide) window.lucide.createIcons();
    }
  });

  // Lọc và Tìm kiếm
  let searchDebounce;
  filterSearch.addEventListener("input", () => {
    clearTimeout(searchDebounce);
    searchDebounce = setTimeout(loadNotices, 350);
  });
  filterRoom.addEventListener("change", loadNotices);
  filterType.addEventListener("change", loadNotices);
  filterPriority.addEventListener("change", loadNotices);
  filterStatus.addEventListener("change", loadNotices);

  btnReset.addEventListener("click", () => {
    filterSearch.value = "";
    filterRoom.value = "TatCa";
    filterType.value = "TatCa";
    filterPriority.value = "TatCa";
    filterStatus.value = "all";
    loadNotices();
  });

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
  await loadRooms();
  await loadNotices();
});
