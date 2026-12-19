(async function () {
  const { data: D, roomCard, $, ic, refreshIcons, img: tsvImg, fmtTag: tsvFmtTag, esc: tsvEsc } = TSV;

  let activeSchoolId = null;

  // Helper hàm vẽ các tab trường học từ danh sách thực tế
  const tabs = $("#school-tabs");
  function renderSchoolTabs() {
    if (!tabs || !D.schools || !D.schools.length) return;
    tabs.innerHTML = D.schools.map((s, i) =>
      `<button type="button" role="tab" aria-selected="${s.id === activeSchoolId || (!activeSchoolId && i === 0)}" data-school="${s.id}">${ic("graduation-cap")}${s.short || s.name}</button>`
    ).join("");
    refreshIcons();
  }

  // 1. Nạp danh mục Khu vực & Trường học từ API
  try {
    if (window.TSV_API) {
      const [resAreas, resSchools] = await Promise.allSettled([
        TSV_API.DanhMuc.getKhuVuc(),
        TSV_API.DanhMuc.getTruongHoc()
      ]);

      if (resAreas.status === "fulfilled" && Array.isArray(resAreas.value) && resAreas.value.length) {
        $("#s-area").innerHTML = '<option value="">Tất cả khu vực</option>' +
          resAreas.value.map(a => `<option value="${a.tenPhuong}">P. ${a.tenPhuong} (${a.quanHuyen || "Ninh Kiều"})</option>`).join("");
      } else if (D.areas && D.areas.length) {
        $("#s-area").insertAdjacentHTML("beforeend", D.areas.map(a => `<option value="${a.name}">P. ${a.name} (${a.district})</option>`).join(""));
      }

      if (resSchools.status === "fulfilled" && Array.isArray(resSchools.value) && resSchools.value.length) {
        D.schools = resSchools.value.map(s => ({
          id: s.id,
          name: s.tenTruong,
          short: s.tenVietTat || s.tenTruong
        }));
        $("#s-school").innerHTML = '<option value="">Bất kỳ trường nào</option>' +
          D.schools.map(s => `<option value="${s.id}">${s.name}</option>`).join("");
      } else if (D.schools && D.schools.length) {
        $("#s-school").insertAdjacentHTML("beforeend", D.schools.map(s => `<option value="${s.id}">${s.name}</option>`).join(""));
      }
    }
  } catch (e) {
    console.warn("Dùng fallback danh mục", e);
  }
  $("#s-type").insertAdjacentHTML("beforeend", D.types.map(t => `<option>${t}</option>`).join(""));

  // 2. Nạp phòng nổi bật (xem nhiều) và phòng mới nhất
  try {
    if (window.TSV_API) {
      const [resPopular, resNewest] = await Promise.allSettled([
        TSV_API.PhongTro.timKiem({ sapXep: "xem_nhieu", soLuong: 4 }),
        TSV_API.PhongTro.timKiem({ sapXep: "moi_nhat", soLuong: 4 })
      ]);

      if (resPopular.status === "fulfilled" && resPopular.value && resPopular.value.danhSach && resPopular.value.danhSach.length) {
        $("#featured").innerHTML = resPopular.value.danhSach.map(r => roomCard(r)).join("");

        // Cập nhật 2 thẻ Polaroid Hero với dữ liệu phòng thực tế
        const p1 = resPopular.value.danhSach[0];
        const p2 = resPopular.value.danhSach[1] || p1;
        const card1 = $("#hero-card-1");
        const card2 = $("#hero-card-2");
        if (card1 && p1) {
          const img1 = (p1.danhSachHinhAnh && p1.danhSachHinhAnh[0]) || p1.hinhAnhChinh || "assets/img/room-1.jpg";
          card1.href = `room-detail.html?id=${p1.id}`;
          card1.innerHTML = `<img src="${tsvImg(img1)}" alt="${tsvEsc(p1.tieuDe)}"><strong>${tsvEsc(p1.loaiPhong || 'Phòng trọ')} · ${tsvFmtTag(p1.giaThue)}</strong><span>P. ${tsvEsc(p1.tenPhuong || '')} · ${p1.dienTich} m²</span>`;
        }
        if (card2 && p2) {
          const img2 = (p2.danhSachHinhAnh && p2.danhSachHinhAnh[0]) || p2.hinhAnhChinh || "assets/img/room-2.jpg";
          card2.href = `room-detail.html?id=${p2.id}`;
          card2.innerHTML = `<img src="${tsvImg(img2)}" alt="${tsvEsc(p2.tieuDe)}"><strong>${tsvEsc(p2.loaiPhong || 'Phòng trọ')} · ${tsvFmtTag(p2.giaThue)}</strong><span>P. ${tsvEsc(p2.tenPhuong || '')} · ${p2.dienTich} m²</span>`;
        }
      } else {
        $("#featured").innerHTML = `<div class="state" style="grid-column:1/-1"><div class="state__icon">${ic("door-closed")}</div><h3>Chưa có phòng nổi bật</h3><p>Hệ thống đang cập nhật các phòng trọ mới nhất từ CSDL.</p></div>`;
      }

      if (resNewest.status === "fulfilled" && resNewest.value && resNewest.value.danhSach && resNewest.value.danhSach.length) {
        $("#newest").innerHTML = resNewest.value.danhSach.map(r => roomCard(r)).join("");
      } else {
        $("#newest").innerHTML = `<div class="state" style="grid-column:1/-1"><div class="state__icon">${ic("door-closed")}</div><h3>Chưa có phòng mới đăng</h3><p>Hãy quay lại sau hoặc đăng phòng trọ của bạn.</p></div>`;
      }
    }
  } catch (e) {
    console.warn("Lỗi tải phòng từ API", e);
    $("#featured").innerHTML = `<div class="state" style="grid-column:1/-1"><div class="state__icon">${ic("wifi-off")}</div><h3>Không thể kết nối máy chủ</h3><p>Vui lòng đảm bảo backend ASP.NET Core đang chạy.</p></div>`;
    $("#newest").innerHTML = `<div class="state" style="grid-column:1/-1"><div class="state__icon">${ic("wifi-off")}</div><h3>Không thể kết nối máy chủ</h3><p>Vui lòng đảm bảo backend ASP.NET Core đang chạy.</p></div>`;
  }

  // 3. Tab trường học & danh sách phòng gần trường
  async function showSchool(id) {
    if (!id) return;
    activeSchoolId = id;
    if (tabs) {
      tabs.querySelectorAll("button").forEach(b => b.setAttribute("aria-selected", b.dataset.school === id ? "true" : "false"));
    }
    try {
      if (window.TSV_API) {
        const res = await TSV_API.PhongTro.timKiem({ truongHocId: id, sapXep: "khoang_cach_tang", soLuong: 4 });
        if (res && res.danhSach && res.danhSach.length) {
          $("#near").innerHTML = res.danhSach.map(r => roomCard(r)).join("");
          const nearAll = $("#near-all");
          if (nearAll) nearAll.href = "rooms.html?school=" + encodeURIComponent(id);
          refreshIcons();
          return;
        }
      }
    } catch (e) {
      console.warn("Lỗi tải phòng gần trường:", e);
    }
    $("#near").innerHTML = `<div class="state" style="grid-column:1/-1"><div class="state__icon">${ic("search-x")}</div><h3>Chưa có phòng gần trường này</h3><p>Thử chọn trường khác hoặc mở rộng tìm kiếm trên trang bản đồ.</p></div>`;
    const nearAll = $("#near-all");
    if (nearAll) nearAll.href = "rooms.html?school=" + encodeURIComponent(id);
    refreshIcons();
  }

  if (tabs) {
    renderSchoolTabs();
    tabs.addEventListener("click", e => {
      const b = e.target.closest("button");
      if (b && b.dataset.school) showSchool(b.dataset.school);
    });
  }

  // Tự động kích hoạt trường đầu tiên
  const initialSchoolId = (D.schools && D.schools[0] && D.schools[0].id) ? D.schools[0].id : "ctu";
  showSchool(initialSchoolId);

  // 4. Nạp số liệu thống kê thực tế cho khối Tổng quan sàn trọ & điều hướng nút
  try {
    if (window.TSV_API) {
      const resStats = await TSV_API.PhongTro.getThongKeTrangChu().catch(() => null);
      const st = resStats?.duLieu || resStats;
      if (st) {
        const elEmpty = $("#stat-empty-rooms");
        const elActive = $("#stat-active-listings");
        const elPct = $("#stat-rented-pct");
        const elBar = $("#stat-rented-bar");
        if (elEmpty) elEmpty.textContent = String(st.phongTrong ?? 0);
        if (elActive) elActive.textContent = String(st.tongTinDang ?? 0);
        if (elPct) elPct.textContent = `${st.tyLeDaChoThue ?? 0}%`;
        if (elBar) elBar.style.width = `${st.tyLeDaChoThue ?? 0}%`;
      }

      // Điều chỉnh nút CTA phù hợp với vai trò
      const ctaBtn = $("#cta-landlord-btn");
      if (ctaBtn) {
        const role = TSV_API.getUserRole?.();
        if (role === "ChuTro") {
          ctaBtn.textContent = "Bảng điều khiển chủ trọ";
          ctaBtn.href = "landlord-dashboard.html";
        } else if (role === "QuanTri") {
          ctaBtn.textContent = "Bảng điều khiển quản trị";
          ctaBtn.href = "admin-dashboard.html";
        } else if (role === "SinhVien") {
          ctaBtn.textContent = "Khám phá phòng trọ";
          ctaBtn.href = "rooms.html";
        } else {
          ctaBtn.textContent = "Đăng nhập chủ trọ";
          ctaBtn.href = "login.html?redirect=landlord-dashboard.html";
        }
      }
    }
  } catch (e) {
    console.warn("Lỗi tải thống kê trang chủ:", e);
  }

  refreshIcons();
})();
