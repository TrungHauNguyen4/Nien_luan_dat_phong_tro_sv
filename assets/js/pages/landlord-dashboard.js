(async function () {
      const { $, $$, refreshIcons, fmtShort, badge, img } = TSV;

      // Nạp Dashboard Chủ trọ từ Web API
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const user = TSV_API.getCurrentUser();
          if (user && $("#landlord-welcome-title")) {
            $("#landlord-welcome-title").textContent = `Xin chào, ${user.hoTen || "Chủ trọ"}!`;
          }
          if (user && $("#stat-landlord-title")) {
            $("#stat-landlord-title").innerHTML = `<i data-lucide="building" class="i-sm"></i>Dãy trọ ${user.hoTen || ""}`;
          }

          const dash = await TSV_API.ChuTro.getDashboard();
          if (dash) {
            const totalRooms = dash.tongSoPhong || 0;
            const emptyRooms = dash.soPhongTrong || 0;
            const rentedRooms = dash.soPhongDaThue || 0;
            const repairRooms = dash.soPhongDangSuaChua || 0;
            const occupancyRate = (dash.tyLeLapDayPhanTram || 0).toFixed(1);
            const activeListings = dash.soTinDangHienThi || 0;
            const newInquiries = dash.soYeuCauMoi || 0;
            const expiringListings = dash.soTinSapHetHan || 0;

            // Welcome subtitle
            if ($("#head-count-inquiries")) $("#head-count-inquiries").textContent = `${newInquiries} yêu cầu liên hệ mới`;
            if ($("#head-count-expiring")) $("#head-count-expiring").textContent = `${expiringListings} tin đăng`;

            // Stat cards
            if ($("#stat-total-rooms")) $("#stat-total-rooms").textContent = totalRooms;
            if ($("#stat-empty-rooms")) $("#stat-empty-rooms").textContent = emptyRooms;
            if ($("#stat-rented-rooms")) $("#stat-rented-rooms").textContent = rentedRooms;
            if ($("#stat-occupancy-rate")) $("#stat-occupancy-rate").innerHTML = `Tỷ lệ lấp đầy: <strong>${occupancyRate}%</strong>`;
            if ($("#stat-active-listings")) $("#stat-active-listings").textContent = activeListings;
            if ($("#stat-new-inquiries")) $("#stat-new-inquiries").textContent = newInquiries;
            if ($("#stat-expiring-listings")) $("#stat-expiring-listings").textContent = expiringListings;

            // Donut & Room Status Bars
            if ($("#dash-room-badge")) $("#dash-room-badge").textContent = `${totalRooms} phòng`;
            if ($("#donut-percent")) $("#donut-percent").textContent = `${occupancyRate}%`;

            const rentedPct = totalRooms > 0 ? (rentedRooms / totalRooms * 100) : 0;
            const emptyPct = totalRooms > 0 ? (emptyRooms / totalRooms * 100) : 0;
            const repairPct = totalRooms > 0 ? (repairRooms / totalRooms * 100) : 0;

            if ($("#dash-donut-circle")) {
              if (totalRooms > 0) {
                const p1 = rentedPct;
                const p2 = p1 + emptyPct;
                $("#dash-donut-circle").style.background = `conic-gradient(var(--c-success) 0% ${p1}%, var(--c-accent) ${p1}% ${p2}%, var(--c-border-strong) ${p2}% 100%)`;
              } else {
                $("#dash-donut-circle").style.background = `var(--c-border-subtle)`;
              }
            }

            if ($("#hbar-rented-bar")) $("#hbar-rented-bar").style.width = `${rentedPct}%`;
            if ($("#hbar-rented-num")) $("#hbar-rented-num").textContent = rentedRooms;
            if ($("#hbar-empty-bar")) $("#hbar-empty-bar").style.width = `${emptyPct}%`;
            if ($("#hbar-empty-num")) $("#hbar-empty-num").textContent = emptyRooms;
            if ($("#hbar-repair-bar")) $("#hbar-repair-bar").style.width = `${repairPct}%`;
            if ($("#hbar-repair-num")) $("#hbar-repair-num").textContent = repairRooms;

            // 6-Month Bar Chart
            const chartEl = $("#dash-bar-chart");
            if (chartEl) {
              const bieuDo = dash.bieuDo6Thang || [];
              const hasData = bieuDo.some(b => (b.luotXem > 0 || b.soYeuCau > 0));
              if (!hasData || totalRooms === 0) {
                chartEl.innerHTML = `
                  <div class="empty-state py-8 text-center" style="grid-column:1/-1;width:100%;display:flex;flex-direction:column;align-items:center;justify-content:center;min-height:160px;color:var(--c-text-muted)">
                    <i data-lucide="bar-chart-2" style="width:36px;height:36px;opacity:0.4;margin-bottom:8px"></i>
                    <p style="margin:0;font-size:0.875rem">Chưa có số liệu tương tác từ khách tìm trọ.</p>
                  </div>`;
              } else {
                const rawMax = Math.max(...bieuDo.map(b => Math.max(b.luotXem || 0, b.soYeuCau || 0)), 10);
                const yTop = Math.ceil(rawMax / 5) * 5;
                const yGrid = $("#dash-bar-grid");
                if (yGrid) {
                  yGrid.innerHTML = `
                    <span>${yTop}</span>
                    <span>${Math.round(yTop * 0.75)}</span>
                    <span>${Math.round(yTop * 0.5)}</span>
                    <span>${Math.round(yTop * 0.25)}</span>
                    <span>0</span>
                  `;
                }

                chartEl.innerHTML = bieuDo.map(b => {
                  const hViews = (b.luotXem || 0) > 0 ? Math.min(100, Math.max(6, Math.round(((b.luotXem || 0) / yTop) * 100))) : 0;
                  const hInq = (b.soYeuCau || 0) > 0 ? Math.min(100, Math.max(6, Math.round(((b.soYeuCau || 0) / yTop) * 100))) : 0;
                  const monthLabel = (b.thangNam || "").replace(/^T0?(\d+)$/, "Thg $1");

                  return `
                    <div class="bar-chart__col">
                      <div class="bar-chart__bars">
                        <div class="bar-chart__bar" style="height:${hViews}%" data-value="${b.luotXem || 0} lượt xem" title="${b.luotXem || 0} lượt xem"></div>
                        <div class="bar-chart__bar is-accent" style="height:${hInq}%" data-value="${b.soYeuCau || 0} yêu cầu" title="${b.soYeuCau || 0} yêu cầu"></div>
                      </div>
                      <span class="bar-chart__label">${TSV.esc(monthLabel || b.thangNam)}</span>
                    </div>
                  `;
                }).join("");
              }
            }

            // Inquiries link text
            if ($("#link-all-inquiries")) {
              $("#link-all-inquiries").innerHTML = `Xem tất cả (${newInquiries} yêu cầu) <i data-lucide="arrow-right"></i>`;
            }

            // Inquiries Table
            const inqBody = $("#dash-inquiries-body");
            if (inqBody) {
              if (dash.danhSachYeuCauMoiNhat && dash.danhSachYeuCauMoiNhat.length) {
                inqBody.innerHTML = dash.danhSachYeuCauMoiNhat.slice(0, 4).map(inq => {
                  const name = inq.hoTenNguoiLienHe || inq.hoTenNguoiGui || "Khách thuê";
                  const initials = name.substring(0, 2).toUpperCase();
                  const isReturnReq = String(inq.id || "").startsWith("YCTP-");
                  const timeSlot = inq.khungGioHen || inq.khungGioLienHe || "Linh hoạt";
                  const stRaw = String(inq.trangThai ?? "").toLowerCase();
                  let stBadge = "new";
                  if (inq.chuTroDaXacNhanLich || stRaw === "3" || stRaw.includes("daphanhoi")) stBadge = "replied";
                  else if (stRaw === "4" || stRaw.includes("dadong") || stRaw.includes("dong")) stBadge = "closed";
                  else if (stRaw === "2" || stRaw.includes("dangxuly")) stBadge = "processing";
                  const statusCellHtml = (isReturnReq && stBadge !== "closed")
                    ? `<span class="badge badge-pending"><i data-lucide="door-open" class="i-xs"></i>Báo trả phòng</span>`
                    : badge(stBadge);
                  const actionHref = (isReturnReq && stBadge !== "closed")
                    ? `landlord-rooms.html?checkoutRoom=${encodeURIComponent(inq.phongTroId)}#contracts-section`
                    : `landlord-inquiries.html?id=${encodeURIComponent(inq.id)}`;
                  return `
                  <tr>
                    <td>
                      <div class="row" style="gap:10px">
                        <span class="avatar avatar-sm is-accent">${initials}</span>
                        <div>
                          <strong>${TSV.esc(name)}</strong>
                          <span class="t-xs t-muted" style="display:block">${TSV.esc(inq.soDienThoai)}</span>
                        </div>
                      </div>
                    </td>
                    <td>
                      <a href="room-detail.html?id=${inq.phongTroId}" class="t-strong t-truncate" style="max-width:200px;display:block">
                        ${TSV.esc(inq.tieuDePhong || inq.phongTroId)}
                      </a>
                    </td>
                    <td class="t-xs t-muted">${inq.ngayGui ? new Date(inq.ngayGui).toLocaleDateString('vi-VN') : "Hôm nay"}</td>
                    <td><span class="badge badge-neutral">${TSV.esc(timeSlot)}</span></td>
                    <td>${statusCellHtml}</td>
                    <td class="cell-actions" style="text-align:right">
                      <a href="${actionHref}" class="btn ${isReturnReq && stBadge !== "closed" ? "btn-accent" : "btn-secondary"} btn-sm">
                        <i data-lucide="${isReturnReq && stBadge !== "closed" ? "receipt" : "reply"}"></i>${isReturnReq && stBadge !== "closed" ? "Thanh lý" : "Chi tiết"}
                      </a>
                    </td>
                  </tr>
                `;}).join("");
              } else {
                inqBody.innerHTML = `<tr><td colspan="6" class="text-center p-4 t-muted">Chưa có yêu cầu liên hệ hoặc lịch hẹn nào mới.</td></tr>`;
              }
            }

            // Rooms Table
            const roomsBody = $("#dash-rooms-body");
            if (roomsBody) {
              if (dash.danhSachPhongGanDay && dash.danhSachPhongGanDay.length) {
                roomsBody.innerHTML = dash.danhSachPhongGanDay.slice(0, 4).map(r => {
                  let remainLabel = "--";
                  if (r.ngayHetHanTin) {
                    const diffDays = Math.ceil((new Date(r.ngayHetHanTin).getTime() - Date.now()) / 86400000);
                    remainLabel = diffDays > 0 ? `Còn ${diffDays} ngày` : "Hết hạn";
                  }
                  const wardLabel = r.tenPhuong ? (TSV.fmtWard ? TSV.fmtWard(r.tenPhuong) : r.tenPhuong) : (r.quanHuyen || "--");
                  return `
                  <tr>
                    <td>
                      <div class="cell-room">
                        <img src="${img(r.hinhAnhChinh || 1)}" alt="">
                        <div>
                          <code class="code">${TSV.esc(r.maPhong || r.id)}</code>
                          <strong class="t-truncate" style="display:block;max-width:220px">${TSV.esc(r.tieuDe)}</strong>
                        </div>
                      </div>
                    </td>
                    <td style="white-space:nowrap">${TSV.esc(wardLabel)}</td>
                    <td class="t-price">${fmtShort(r.giaThue)}</td>
                    <td>${badge(TSV.mapRoomStatus(r.trangThaiPhong))}</td>
                    <td>${r.trangThaiTinDang ? badge(TSV.mapListingStatus(r.trangThaiTinDang)) : '<span class="badge badge-neutral">Chưa đăng</span>'}</td>
                    <td><span class="t-muted">${remainLabel}</span></td>
                    <td class="cell-actions" style="text-align:right">
                      <a href="landlord-room-form.html?id=${encodeURIComponent(r.id)}" class="btn btn-ghost btn-sm" title="Chỉnh sửa"><i data-lucide="file-pen"></i>Sửa</a>
                      <a href="landlord-rooms.html#contracts-section" class="btn btn-ghost btn-sm" title="Quản lý hợp đồng"><i data-lucide="file-signature"></i>Hợp đồng</a>
                    </td>
                  </tr>
                `;}).join("");
              } else {
                roomsBody.innerHTML = `<tr><td colspan="7" class="text-center p-4 t-muted">Bạn chưa đăng phòng trọ nào. Hãy nhấn "Thêm phòng mới".</td></tr>`;
              }
            }

            refreshIcons();
            return;
          }
        }
      } catch (err) {
        console.warn("Lỗi tải dashboard chủ trọ từ API:", err);
      }

      // Khi chưa kết nối hoặc chưa có dữ liệu: hiển thị 0
      if ($("#stat-total-rooms")) $("#stat-total-rooms").textContent = "0";
      if ($("#stat-empty-rooms")) $("#stat-empty-rooms").textContent = "0";
      if ($("#stat-rented-rooms")) $("#stat-rented-rooms").textContent = "0";
      if ($("#stat-occupancy-rate")) $("#stat-occupancy-rate").innerHTML = `Tỷ lệ lấp đầy: <strong>0.0%</strong>`;
      if ($("#stat-active-listings")) $("#stat-active-listings").textContent = "0";
      if ($("#stat-new-inquiries")) $("#stat-new-inquiries").textContent = "0";
      if ($("#stat-expiring-listings")) $("#stat-expiring-listings").textContent = "0";
      if ($("#head-count-inquiries")) $("#head-count-inquiries").textContent = "0 yêu cầu liên hệ mới";
      if ($("#head-count-expiring")) $("#head-count-expiring").textContent = "0 tin đăng";

      const inqBody = $("#dash-inquiries-body");
      if (inqBody) inqBody.innerHTML = `<tr><td colspan="6" class="text-center p-4 t-muted">Chưa có yêu cầu liên hệ nào mới.</td></tr>`;
      const roomsBody = $("#dash-rooms-body");
      if (roomsBody) roomsBody.innerHTML = `<tr><td colspan="7" class="text-center p-4 t-muted">Chưa có phòng nào.</td></tr>`;

      refreshIcons();
    })();