(async function () {
      const { data: D, $, $$, ic, refreshIcons, badge, toast } = TSV;


      let dashData = null;

      try {
        if (typeof TSV_API !== "undefined") {
          const res = await TSV_API.Admin.getDashboard();
          if (res && res.thanhCong && res.duLieu) {
            dashData = res.duLieu;
          }
        }
      } catch (err) {
        console.warn("Lỗi tải API Admin Dashboard:", err);
      }

      if (dashData) {
        $("#stat-users").textContent = (dashData.tongNguoiDung || 0).toLocaleString("vi-VN");
        $("#stat-users-sub").innerHTML = `<span>${dashData.soSinhVien || 0} SV · ${dashData.soChuTro || 0} Chủ trọ</span>`;
        $("#stat-landlords").textContent = (dashData.soChuTro || 0).toLocaleString("vi-VN");
        $("#stat-rooms").textContent = (dashData.tongPhongTro || 0).toLocaleString("vi-VN");
        $("#stat-active").textContent = (dashData.soTinDangDangHienThi || 0).toLocaleString("vi-VN");
        $("#stat-pending").textContent = (dashData.soTinDangChoDuyet || 0).toLocaleString("vi-VN");
        $("#stat-reports").textContent = (dashData.soBaoCaoChuaXuLy || 0).toLocaleString("vi-VN");
        if ($("#btn-quick-moderation")) {
          $("#btn-quick-moderation").innerHTML = `<i data-lucide="shield-check"></i>Kiểm duyệt ${dashData.soTinDangChoDuyet || 0} tin mới`;
        }

        // Biểu đồ tăng trưởng
        const chartCont = $("#admin-chart-bars");
        if (chartCont && dashData.bieuDoTangTruong && dashData.bieuDoTangTruong.length > 0) {
          const maxVal = Math.max(...dashData.bieuDoTangTruong.map(b => Math.max(b.soNguoiDungMoi || 0, b.soTinDangMoi || 0)), 10);
          chartCont.innerHTML = dashData.bieuDoTangTruong.map(item => {
            const hUser = Math.min(100, Math.max(10, Math.round(((item.soNguoiDungMoi || 0) / maxVal) * 90)));
            const hTin = Math.min(100, Math.max(10, Math.round(((item.soTinDangMoi || 0) / maxVal) * 90)));
            return `
              <div class="bar-chart__col">
                <div class="bar-chart__bars">
                  <div class="bar-chart__bar" style="height:${hUser}%" data-value="${item.soNguoiDungMoi || 0} người"></div>
                  <div class="bar-chart__bar is-accent" style="height:${hTin}%" data-value="${item.soTinDangMoi || 0} tin"></div>
                </div>
                <span class="bar-chart__label">${item.thang.split("/")[0]}</span>
              </div>
            `;
          }).join("");
        }

        // Hàng đợi kiểm duyệt khẩn cấp
        const qBadge = $("#quick-pending-badge");
        const qList = $("#quick-pending-list");
        const pendingItems = dashData.tinDangChoDuyetGanDay || [];
        qBadge.textContent = `${pendingItems.length} tin chờ`;

        if (pendingItems.length === 0) {
          qList.innerHTML = `<div class="p-4 text-center t-muted"><i data-lucide="check-check" class="i-lg mb-2"></i><br>Không có tin nào chờ duyệt.</div>`;
        } else {
          qList.innerHTML = pendingItems.map(t => `
            <div class="card card-flat p-3" style="padding:10px 12px">
              <div class="row-between mb-1">
                <code class="code">${t.id}</code>
                <span class="t-xs t-muted">${t.ngayDang ? new Date(t.ngayDang).toLocaleDateString('vi-VN') : 'Mới gửi'}</span>
              </div>
              <strong class="t-small t-truncate" style="display:block">${t.tieuDePhong}</strong>
              <span class="t-xs t-muted">Chủ trọ: ${t.hoTenChuTro || 'Chủ trọ'} · ${t.tenPhuong || ''}</span>
              <div class="row mt-2">
                <a href="admin-moderation.html?id=${t.id}" class="btn btn-secondary btn-sm grow"><i data-lucide="eye"></i>Xem xét</a>
              </div>
            </div>
          `).join("");
        }

        // Báo cáo vi phạm gần đây
        const rBody = $("#dash-reports-body");
        const reportItems = dashData.baoCaoViPhamGanDay || [];
        if (reportItems.length === 0) {
          rBody.innerHTML = `<tr><td colspan="6" class="text-center p-4 t-muted">Không có báo cáo vi phạm nào chưa xử lý.</td></tr>`;
        } else {
          rBody.innerHTML = reportItems.map(rep => `
            <tr>
              <td><code class="code">${rep.id}</code></td>
              <td>
                <a href="room-detail.html?id=${rep.phongTroId}" target="_blank" class="t-strong t-truncate" style="max-width:260px;display:block">
                  ${rep.tieuDePhong || rep.phongTroId}
                </a>
              </td>
              <td><span class="t-error t-strong">${rep.lyDo}</span></td>
              <td><span>${rep.hoTenNguoiBaoCao || 'Người thuê ẩn danh'}</span></td>
              <td class="t-xs t-muted">${rep.createdAt ? new Date(rep.createdAt).toLocaleDateString('vi-VN') : '--'}</td>
              <td class="cell-actions" style="text-align:right">
                <a href="admin-moderation.html?tab=reports&id=${rep.id}" class="btn btn-secondary btn-sm">
                  <i data-lucide="shield-alert"></i>Xử lý
                </a>
              </td>
            </tr>
          `).join("");
        }
      } else {
        $("#stat-users").textContent = "0";
        $("#stat-landlords").textContent = "0";
        $("#stat-rooms").textContent = "0";
        $("#stat-active").textContent = "0";
        $("#stat-pending").textContent = "0";
        $("#stat-reports").textContent = "0";

        const rBody = $("#dash-reports-body");
        if (rBody) rBody.innerHTML = `<tr><td colspan="6" class="text-center p-4 t-muted">Chưa có dữ liệu báo cáo vi phạm.</td></tr>`;
      }

      refreshIcons();
    })();