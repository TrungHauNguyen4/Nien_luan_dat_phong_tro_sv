(async function () {
  const { roomCard, $, $$, ic, esc, img, refreshIcons, store, toast, confirm: confirmDialog, validateForm, renderAvatar } = TSV;

  const tabs = $("#prof-tabs");
  const panePersonal = $("#tab-pane-personal");
  const paneSaved = $("#tab-pane-saved");
  const paneSec = $("#tab-pane-security");
  const paneSettings = $("#tab-pane-settings");

  const avatarBox = $("#prof-avatar-box");
  const fileInput = $("#inp-avatar-file");
  const btnTriggerAvatar = $("#btn-trigger-avatar");
  const avatarWrap = $("#avatar-wrap");
  const btnDash = $("#btn-goto-dash");

  // Đọc thông tin từ session thật nếu có
  let curUser = (typeof TSV_API !== "undefined") ? TSV_API.getUser() : null;
  if (typeof TSV_API !== "undefined" && TSV_API.getToken()) {
    try {
      const res = await TSV_API.Auth.getMe();
      if (res && res.thanhCong && res.duLieu) {
        curUser = res.duLieu;
        TSV_API.setUser(curUser);
      }
    } catch (e) {
      console.warn("Không lấy được profile từ API:", e);
    }
  }

  const role = curUser ? (curUser.vaiTro || "SinhVien") : "SinhVien";
  const isLandlord = role === "ChuTro" || role === "landlord";
  const isAdmin = role === "QuanTri" || role === "admin";
  const isStudent = !isLandlord && !isAdmin;

  // Cập nhật giao diện Banner Header
  function updateBannerUi(user) {
    if (!user) return;
    $("#prof-name").textContent = user.hoTen || "Tài khoản";
    $("#prof-email").textContent = user.email || "";
    $("#prof-phone-display").innerHTML = `<i data-lucide="phone" class="i-xs" style="vertical-align:middle;margin-right:4px"></i>SĐT: <strong>${esc(user.soDienThoai || 'Chưa cập nhật')}</strong>`;

    if (user.createdAt) {
      const d = new Date(user.createdAt);
      $("#prof-joined").innerHTML = `<i data-lucide="calendar" class="i-xs" style="vertical-align:middle;margin-right:4px"></i>Tham gia: <strong>${d.toLocaleDateString('vi-VN')}</strong>`;
    }

    // Avatar
    if (avatarBox) {
      avatarBox.innerHTML = renderAvatar ? renderAvatar(user, "avatar-xl") : `<span class="avatar avatar-xl is-accent">${esc(user.tenVietTat || 'ND')}</span>`;
    }

    // Role badge
    const roleBadge = $("#prof-role-badge");
    const tabRoleTag = $("#prof-tab-role-tag");
    if (isLandlord) {
      roleBadge.className = "badge badge-accent";
      roleBadge.innerHTML = `<i data-lucide="store" class="i-sm"></i>Chủ trọ`;
      if (tabRoleTag) tabRoleTag.textContent = "Chủ trọ";
      if (btnDash) {
        btnDash.href = "landlord-dashboard.html";
        btnDash.innerHTML = `<i data-lucide="layout-dashboard"></i>Bảng điều khiển Chủ trọ`;
      }
      $("#sec-landlord-info").style.display = "block";
      $("#sec-student-info").style.display = "none";
    } else if (isAdmin) {
      roleBadge.className = "badge badge-neutral";
      roleBadge.innerHTML = `<i data-lucide="shield-check" class="i-sm"></i>Quản trị viên`;
      if (tabRoleTag) tabRoleTag.textContent = "Quản trị viên";
      if (btnDash) {
        btnDash.href = "admin-dashboard.html";
        btnDash.innerHTML = `<i data-lucide="layout-dashboard"></i>Bảng điều khiển Quản trị`;
      }
      $("#sec-landlord-info").style.display = "none";
      $("#sec-student-info").style.display = "none";
    } else {
      roleBadge.className = "badge badge-active";
      roleBadge.innerHTML = `<i data-lucide="graduation-cap" class="i-sm"></i>Sinh viên`;
      if (tabRoleTag) tabRoleTag.textContent = "Sinh viên";
      if (btnDash) {
        btnDash.href = "student-dashboard.html";
        btnDash.innerHTML = `<i data-lucide="layout-dashboard"></i>Bảng điều khiển Sinh viên`;
      }
      $("#sec-landlord-info").style.display = "none";
      $("#sec-student-info").style.display = "block";
    }
    refreshIcons();
  }

  // Điền dữ liệu vào form cập nhật thông tin cá nhân
  function populateForm(user) {
    if (!user) return;
    if ($("#edit-name")) $("#edit-name").value = user.hoTen || "";
    if ($("#edit-phone")) $("#edit-phone").value = user.soDienThoai || "";
    if ($("#edit-email")) $("#edit-email").value = user.email || "";

    if ($("#edit-dob") && user.ngaySinh) {
      try {
        const iso = new Date(user.ngaySinh).toISOString().split("T")[0];
        $("#edit-dob").value = iso;
      } catch {}
    }
    if ($("#edit-gender")) $("#edit-gender").value = user.gioiTinh || "";
    if ($("#edit-hometown")) $("#edit-hometown").value = user.queQuan || "";

    // Sinh viên
    if ($("#edit-school")) $("#edit-school").value = user.truongHoc || "";
    if ($("#edit-mssv")) $("#edit-mssv").value = user.maSoSinhVien || "";
    if ($("#edit-cccd")) $("#edit-cccd").value = user.soCccd || "";

    // Chủ trọ
    if ($("#edit-motel-name")) $("#edit-motel-name").value = user.tenNhaTro || "";
    if ($("#edit-landlord-cccd")) $("#edit-landlord-cccd").value = user.soCccd || "";
    if ($("#edit-bank-name")) $("#edit-bank-name").value = user.tenNganHang || "";
    if ($("#edit-bank-account")) $("#edit-bank-account").value = user.soTaiKhoanNganHang || "";
    if ($("#edit-bank-owner")) $("#edit-bank-owner").value = user.tenChuTaiKhoan || "";
  }

  updateBannerUi(curUser);
  populateForm(curUser);

  // XỬ LÝ UPLOAD ẢNH ĐẠI DIỆN TRỰC TIẾP
  function triggerChooseFile() {
    if (fileInput) fileInput.click();
  }
  if (btnTriggerAvatar) btnTriggerAvatar.onclick = (e) => { e.stopPropagation(); triggerChooseFile(); };
  if (avatarWrap) avatarWrap.onclick = triggerChooseFile;

  if (fileInput) {
    fileInput.onchange = async () => {
      const file = fileInput.files && fileInput.files[0];
      if (!file) return;

      if (file.size > 5 * 1024 * 1024) {
        toast({ type: "warning", title: "Ảnh quá lớn", msg: "Dung lượng ảnh đại diện tối đa là 5MB." });
        fileInput.value = "";
        return;
      }

      // Live Preview FileReader
      const reader = new FileReader();
      reader.onload = (e) => {
        avatarBox.innerHTML = `<img src="${e.target.result}" class="avatar avatar-xl" alt="Preview Avatar" style="object-fit:cover;border-radius:50%">`;
      };
      reader.readAsDataURL(file);

      // Gọi API Upload
      try {
        toast({ type: "info", title: "Đang tải ảnh lên...", timeout: 1500 });
        if (window.TSV_API) {
          const res = await TSV_API.Auth.uploadAvatar(file);
          if (res && res.duLieu) {
            curUser = res.duLieu;
            TSV_API.setUser(curUser);
            updateBannerUi(curUser);

            // Đồng bộ avatar lên thanh Topbar & Sidebar ngay lập tức
            $$(".user-chip .avatar, .sidebar__role .avatar").forEach(el => {
              if (el.tagName === "IMG") {
                el.src = TSV.img(curUser.anhDaiDien);
              } else {
                const newImg = document.createElement("img");
                newImg.src = TSV.img(curUser.anhDaiDien);
                newImg.className = "avatar avatar-sm";
                newImg.style.objectFit = "cover";
                newImg.style.borderRadius = "50%";
                el.replaceWith(newImg);
              }
            });

            toast({ type: "success", title: "Cập nhật ảnh đại diện thành công!" });
          }
        }
      } catch (err) {
        toast({ type: "error", title: "Lỗi tải ảnh đại diện", msg: err.message || "Không thể cập nhật ảnh." });
        updateBannerUi(curUser);
      } finally {
        fileInput.value = "";
      }
    };
  }

  // TAB SWITCHING
  function switchTab(t) {
    $$("#prof-tabs button").forEach(b => {
      const act = b.dataset.profTab === t;
      b.classList.toggle("is-active", act);
      b.setAttribute("aria-selected", act ? "true" : "false");
    });

    panePersonal.style.display = t === "personal" ? "block" : "none";
    paneSaved.style.display = t === "saved" ? "block" : "none";
    paneSec.style.display = t === "security" ? "block" : "none";
    paneSettings.style.display = t === "settings" ? "block" : "none";

    if (t === "saved") {
      renderSavedRooms();
      renderInquiries();
    }
  }

  tabs.addEventListener("click", e => {
    const b = e.target.closest("button");
    if (b) switchTab(b.dataset.profTab);
  });

  // TAB 1: FORM CẬP NHẬT HỒ SƠ
  const editForm = $("#edit-profile-form");
  if (editForm) {
    editForm.onsubmit = async (e) => {
      e.preventDefault();
      if (!validateForm(editForm)) return;

      const btnSave = $("#btn-save-profile");
      btnSave.classList.add("is-loading");

      const postData = {
        hoTen: $("#edit-name").value.trim(),
        soDienThoai: $("#edit-phone").value.trim(),
        ngaySinh: $("#edit-dob")?.value || null,
        gioiTinh: $("#edit-gender")?.value || null,
        queQuan: $("#edit-hometown")?.value.trim() || null
      };

      if (isStudent) {
        postData.truongHoc = $("#edit-school")?.value.trim() || null;
        postData.maSoSinhVien = $("#edit-mssv")?.value.trim() || null;
        postData.soCccd = $("#edit-cccd")?.value.trim() || null;
      } else if (isLandlord) {
        postData.tenNhaTro = $("#edit-motel-name")?.value.trim() || null;
        postData.soCccd = $("#edit-landlord-cccd")?.value.trim() || null;
        postData.tenNganHang = $("#edit-bank-name")?.value.trim() || null;
        postData.soTaiKhoanNganHang = $("#edit-bank-account")?.value.trim() || null;
        postData.tenChuTaiKhoan = $("#edit-bank-owner")?.value.trim() || null;
      }

      try {
        if (typeof TSV_API !== "undefined" && TSV_API.getToken()) {
          const res = await TSV_API.Auth.updateProfile(postData);
          if (res && res.duLieu) {
            curUser = res.duLieu;
            TSV_API.setUser(curUser);
            updateBannerUi(curUser);
          }
        }
        toast({ type: "success", title: "Cập nhật hồ sơ thành công!", msg: "Dữ liệu cá nhân của bạn đã được đồng bộ." });
      } catch (err) {
        toast({ type: "error", title: "Lỗi cập nhật", msg: err.message || "Vui lòng kiểm tra lại dữ liệu nhập." });
      } finally {
        btnSave.classList.remove("is-loading");
      }
    };
  }

  // TAB 2: PHÒNG ĐÃ LƯU & LỊCH HẸN
  const grid = $("#saved-rooms-grid");
  async function renderSavedRooms() {
    const favIds = store.favs();
    $("#count-saved-favs").textContent = favIds.length;

    let rooms = [];
    try {
      if (window.TSV_API) {
        const favRes = await TSV_API.PhongTro.getYeuThich();
        const list = favRes?.duLieu || favRes?.DuLieu || favRes?.danhSach || (Array.isArray(favRes) ? favRes : []);
        if (Array.isArray(list) && list.length) {
          rooms = list.map(item => TSV.normalizeRoom(item.phongTro || item.PhongTro || item)).filter(Boolean);
        }
      }
    } catch (e) {
      console.warn("Lỗi tải phòng yêu thích từ API:", e);
    }

    if (rooms.length === 0 && favIds.length > 0) {
      try {
        if (window.TSV_API) {
          const fetchPromises = favIds.map(id => TSV_API.PhongTro.getChiTiet(id).catch(() => null));
          const fetchedRooms = await Promise.all(fetchPromises);
          rooms = fetchedRooms.filter(Boolean).map(r => TSV.normalizeRoom(r));
        }
      } catch (e) {
        console.warn("Lỗi nạp phòng yêu thích fallback:", e);
      }
    }

    const finalCount = rooms.length > 0 ? rooms.length : favIds.length;
    $("#count-saved-favs").textContent = finalCount;

    if (rooms.length === 0) {
      grid.innerHTML = `
        <div class="state" style="grid-column:1/-1">
          <div class="state__icon"><i data-lucide="heart-off"></i></div>
          <h3>Bạn chưa lưu phòng trọ nào</h3>
          <p>Khi duyệt danh sách phòng, hãy nhấn vào biểu tượng trái tim để lưu lại các phòng ưng ý tại đây.</p>
          <a href="rooms.html" class="btn btn-primary mt-2"><i data-lucide="search"></i>Khám phá phòng trọ ngay</a>
        </div>
      `;
      $("#btn-clear-favs").style.display = "none";
    } else {
      grid.innerHTML = rooms.map(r => roomCard(r)).join("");
      $("#btn-clear-favs").style.display = "inline-flex";
    }
    refreshIcons();
  }

  async function renderInquiries() {
    const inqBody = $("#profile-inquiries-body");
    if (!inqBody) return;
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.SinhVien.getLichHen();
        const list = res?.duLieu || res?.DuLieu || (Array.isArray(res) ? res : []);
        if (Array.isArray(list) && list.length > 0) {
          inqBody.innerHTML = list.map(y => {
            const badgeHtml = y.trangThai === "DaPhanHoi" || y.chuTroDaXacNhanLich
              ? `<span class="badge badge-available"><i data-lucide="check-circle" class="i-sm"></i>Đã xác nhận</span>`
              : (y.trangThai === "DaDong"
                ? `<span class="badge badge-neutral"><i data-lucide="x-circle" class="i-sm"></i>Đã hủy/đóng</span>`
                : `<span class="badge badge-pending"><i data-lucide="clock" class="i-sm"></i>Chờ phản hồi</span>`);
            const canCancel = y.trangThai !== "DaDong";
            return `
              <tr>
                <td>
                  <code class="code">${y.id || 'Y-REQ'}</code>
                  <strong class="t-truncate" style="display:block;max-width:240px">
                    <a href="room-detail.html?id=${y.phongTroId}">${esc(y.tieuDePhong || 'Phòng trọ')}</a>
                  </strong>
                  <span class="t-xs t-muted">${esc(y.diaChiChiTiet || '')}</span>
                </td>
                <td>${esc(y.hoTenChuTro || 'Chủ trọ')}</td>
                <td><strong>${esc(y.soDienThoaiChuTro || '09xx xxx xxx')}</strong></td>
                <td>
                  <strong>${esc(y.khungGioLienHe || 'Bất kỳ lúc nào')}</strong>
                  ${y.ngayDuKienDonVao ? `<div class="t-xs t-muted">Dọn vào: ${new Date(y.ngayDuKienDonVao).toLocaleDateString('vi-VN')}</div>` : ''}
                </td>
                <td>${badgeHtml}</td>
                <td style="text-align:right">
                  ${canCancel ? `<button type="button" class="btn btn-ghost btn-sm text-error" onclick="cancelProfileInquiry('${y.id}')"><i data-lucide="calendar-x"></i>Hủy</button>` : '<span class="t-xs t-muted">Hoàn tất</span>'}
                </td>
              </tr>
            `;
          }).join("");
          refreshIcons();
          return;
        }
      }
    } catch (e) {
      console.warn("Lỗi tải lịch hẹn profile:", e);
    }

    inqBody.innerHTML = `
      <tr>
        <td colspan="6" class="p-6 text-center t-muted">
          <div class="state">
            <div class="state__icon"><i data-lucide="calendar-x"></i></div>
            <h3>Chưa có lịch hẹn xem phòng nào</h3>
            <p>Bạn chưa gửi yêu cầu liên hệ hoặc lịch hẹn xem phòng trọ nào.</p>
            <a href="rooms.html" class="btn btn-primary btn-sm mt-2"><i data-lucide="search"></i>Tìm phòng &amp; Đặt lịch ngay</a>
          </div>
        </td>
      </tr>
    `;
    refreshIcons();
  }

  window.cancelProfileInquiry = async (id) => {
    const ok = await confirmDialog({
      title: "Hủy lịch hẹn xem phòng?",
      message: "Bạn có chắc chắn muốn hủy yêu cầu lịch hẹn xem phòng này?",
      confirmText: "Hủy lịch hẹn",
      cancelText: "Giữ lại"
    });
    if (!ok) return;
    try {
      if (window.TSV_API) {
        await TSV_API.SinhVien.huyLichHen(id);
        toast({ type: "success", title: "Đã hủy lịch hẹn xem phòng!" });
        renderInquiries();
      }
    } catch (err) {
      toast({ type: "error", title: "Lỗi hủy lịch hẹn", msg: err.message });
    }
  };

  $("#btn-clear-favs").onclick = async () => {
    const favIds = store.favs();
    localStorage.removeItem("tsv_favorites");
    if (window.TSV_API && TSV_API.isAuthenticated()) {
      for (const id of favIds) {
        try { await TSV_API.PhongTro.xoaYeuThich(id); } catch {}
      }
    }
    TSV.updateCounters();
    renderSavedRooms();
    toast({ type: "info", title: "Đã xóa toàn bộ phòng yêu thích" });
  };

  // TAB 3: FORM ĐỔI MẬT KHẨU TÍCH HỢP
  const changePwForm = $("#form-inline-change-pw");
  const newPwInp = $("#new-pw");
  const meterProfile = $("#pw-meter-profile");
  const hintProfile = $("#pw-hint-profile");

  if (newPwInp && meterProfile && hintProfile) {
    newPwInp.addEventListener("input", () => {
      const val = newPwInp.value;
      let score = 0;
      if (val.length >= 6) score++;
      if (val.length >= 8) score++;
      if (/[A-Z]/.test(val) && /[0-9]/.test(val)) score++;
      if (/[^A-Za-z0-9]/.test(val)) score++;

      meterProfile.dataset.level = score;
      const labels = ["Chưa nhập", "Mật khẩu yếu", "Trung bình", "Khá an toàn", "Rất mạnh!"];
      hintProfile.textContent = `Độ mạnh: ${labels[score]}`;
    });
  }

  if (changePwForm) {
    changePwForm.onsubmit = async (e) => {
      e.preventDefault();
      if (!validateForm(changePwForm)) return;

      const curPw = $("#cur-pw").value;
      const newPw = $("#new-pw").value;
      const btnSavePw = $("#btn-submit-inline-pw");

      btnSavePw.classList.add("is-loading");
      try {
        if (typeof TSV_API !== "undefined" && TSV_API.getToken()) {
          await TSV_API.Auth.changePassword(curPw, newPw);
        }
        toast({
          type: "success",
          title: "Đổi mật khẩu thành công!",
          msg: "Mật khẩu tài khoản của bạn đã được cập nhật an toàn."
        });
        changePwForm.reset();
        meterProfile.dataset.level = 0;
        hintProfile.textContent = "Độ mạnh mật khẩu mới";
      } catch (err) {
        toast({
          type: "error",
          title: "Lỗi đổi mật khẩu",
          msg: err.message || "Mật khẩu hiện tại không chính xác."
        });
      } finally {
        btnSavePw.classList.remove("is-loading");
      }
    };
  }

  // TAB 4: CÀI ĐẶT & XÓA TÀI KHOẢN
  const profEmailCb = $("#pref-email-notif");
  const profSmsCb = $("#pref-sms-notif");

  if (window.TSV_API?.isAuthenticated() && window.TSV_API?.ThongBao) {
    TSV_API.ThongBao.getCaiDat().then(res => {
      const d = res?.duLieu;
      if (d) {
        if (profEmailCb) profEmailCb.checked = !!d.nhanThongBaoEmail;
        if (profSmsCb) profSmsCb.checked = !!d.nhanThongBaoSms;
      }
    }).catch(() => {});
  }

  $$("#tab-pane-settings .switch input").forEach(sw => {
    sw.onchange = async () => {
      if (window.TSV_API?.isAuthenticated() && window.TSV_API?.ThongBao) {
        try {
          await TSV_API.ThongBao.capNhatCaiDat({
            nhanThongBaoEmail: profEmailCb ? profEmailCb.checked : true,
            nhanThongBaoSms: profSmsCb ? profSmsCb.checked : true,
            nhanThongBaoDay: true,
            chiNhanTinKhanCap: false
          });
          toast({ type: "success", title: "Đã lưu cài đặt thông báo!", timeout: 1500 });
        } catch {
          toast({ type: "error", title: "Không thể lưu cài đặt thông báo." });
        }
      } else {
        toast({ type: "success", title: "Đã lưu cài đặt thông báo!", timeout: 1500 });
      }
    };
  });

  const btnDeleteAcc = $("#btn-delete-profile-account");
  if (btnDeleteAcc) {
    btnDeleteAcc.onclick = async () => {
      const ok = await confirmDialog({
        title: "Xác nhận xóa tài khoản cá nhân?",
        message: "Toàn bộ thông tin tài khoản và dữ liệu liên quan sẽ bị xóa khỏi hệ thống. Thao tác này không thể hoàn tác.",
        confirmText: "Tôi chắc chắn, xóa tài khoản",
        cancelText: "Hủy bỏ",
        tone: "danger"
      });
      if (ok) {
        try {
          if (typeof TSV_API !== "undefined" && TSV_API.getToken()) {
            await TSV_API.Auth.deleteAccount();
          } else {
            localStorage.clear();
          }
          toast({ type: "success", title: "Đã xóa tài khoản!", msg: "Đang quay về trang đăng nhập..." });
          setTimeout(() => {
            window.location.href = "login.html";
          }, 1200);
        } catch (err) {
          toast({ type: "error", title: "Không thể xóa tài khoản", msg: err.message || "Vui lòng thử lại sau." });
        }
      }
    };
  }

  // Khởi tạo tab từ hash URL (#saved)
  if (window.location.hash === "#saved") {
    switchTab("saved");
  } else {
    switchTab("personal");
  }

  refreshIcons();
})();
