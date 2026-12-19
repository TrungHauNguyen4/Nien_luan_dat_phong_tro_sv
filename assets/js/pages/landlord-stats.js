(async function () {
  const { $, $$, ic, refreshIcons, fmtVND, fmtWard, toast, badge, esc, mapRoomStatus, confirm } = TSV;

  let currentPeriod = "month";
  let parsedExcelRows = [];

  const btnGotoImport = $("#btn-goto-import-excel");
  if (btnGotoImport) {
    btnGotoImport.onclick = () => {
      $("#excel-tool-card")?.scrollIntoView({ behavior: "smooth", block: "start" });
    };
  }

  // ==========================================
  // 1. XUẤT DANH SÁCH PHÒNG RA EXCEL (.xlsx)
  // ==========================================
  const btnExportExcel = $("#btn-export-excel");
  if (btnExportExcel) {
    btnExportExcel.onclick = async () => {
      try {
        if (!window.TSV_API || !TSV_API.isAuthenticated()) {
          toast({ type: "warning", title: "Yêu cầu đăng nhập", msg: "Vui lòng đăng nhập tài khoản chủ trọ." });
          return;
        }

        const originalHtml = btnExportExcel.innerHTML;
        btnExportExcel.disabled = true;
        btnExportExcel.innerHTML = '<i data-lucide="loader" class="animate-spin"></i> Đang xuất Excel...';
        if (typeof refreshIcons === "function") refreshIcons();

        try {
          const blob = await TSV_API.ChuTro.xuatDanhSachPhongExcel();
          if (blob && blob.size > 0) {
            const url = URL.createObjectURL(blob);
            const a = document.createElement("a");
            a.href = url;
            const todayStr = new Date().toISOString().split("T")[0];
            a.download = `Danh_Sach_Phong_${todayStr}.xlsx`;
            document.body.appendChild(a);
            a.click();
            a.remove();
            URL.revokeObjectURL(url);
            toast({
              type: "success",
              title: "Xuất file Excel thành công",
              msg: "Danh sách toàn bộ phòng trọ đã được xuất ra tệp Excel (.xlsx) chuẩn hóa."
            });
          } else {
            throw new Error("Không nhận được dữ liệu xuất từ máy chủ.");
          }
        } finally {
          btnExportExcel.disabled = false;
          btnExportExcel.innerHTML = originalHtml;
          if (typeof refreshIcons === "function") refreshIcons();
        }
      } catch (err) {
        console.error("Lỗi xuất Excel:", err);
        toast({
          type: "error",
          title: "Xuất Excel thất bại",
          msg: err.message || "Có lỗi xảy ra khi tạo tệp Excel danh sách phòng."
        });
      }
    };
  }

  // ==========================================
  // 2. THỐNG KÊ DOANH THU & HIỆU QUẢ
  // ==========================================
  function renderStats(rawStats) {
    if (!rawStats) return;
    const stats = rawStats.duLieu && typeof rawStats.duLieu === "object" ? { ...rawStats, ...rawStats.duLieu } : rawStats;

    const currentRev = stats.doanhThuDuKienKy ?? 0;
    const occupancy = (stats.tyLeLapDayPhanTram || 0).toFixed(1);
    const rented = stats.soPhongDaThue || 0;
    const total = stats.tongSoPhong || 0;
    const empty = stats.soPhongTrong || 0;
    const repair = stats.soPhongDangSuaChua || 0;
    const potentialRev = stats.doanhThuTiemNangKy ?? 0;
    const periodLabel = stats.nhanKyBaoCao || "kỳ này";

    // 1. Thẻ Doanh thu dự kiến
    if ($("#stat-revenue-label")) {
      $("#stat-revenue-label").textContent = `Doanh thu dự kiến (${periodLabel})`;
    }
    if ($("#stat-current-revenue")) {
      $("#stat-current-revenue").textContent = fmtVND(currentRev);
    }
    if ($("#stat-revenue-foot")) {
      if (stats.coSoLieuKyTruoc) {
        const isUp = stats.phanTramTangTruong >= 0;
        const trendClass = isUp ? "trend-up" : "trend-down";
        const trendIcon = isUp ? "trending-up" : "trending-down";
        const sign = isUp ? "+" : "";
        let extraCollected = "";
        if (stats.doanhThuHoaDonDaThu > 0) {
          extraCollected = ` · Đã thu qua HĐ: <strong>${fmtVND(stats.doanhThuHoaDonDaThu)}</strong>`;
        }
        $("#stat-revenue-foot").innerHTML = `
          <span class="${trendClass}"><i data-lucide="${trendIcon}" class="i-sm"></i>${sign}${stats.phanTramTangTruong}%</span> so với kỳ trước${extraCollected}
        `;
      } else {
        $("#stat-revenue-foot").innerHTML = `<span class="t-muted">Dựa trên các hợp đồng thuê có hiệu lực trong kỳ</span>`;
      }
    }

    // 2. Thẻ Tỷ lệ lấp đầy
    if ($("#stat-occupancy")) {
      $("#stat-occupancy").textContent = `${occupancy}%`;
    }
    if ($("#stat-occupancy-foot")) {
      $("#stat-occupancy-foot").innerHTML = `<span>${rented} phòng đã có khách / ${total} phòng</span>`;
    }

    // 3. Thẻ Doanh thu tiềm năng
    if ($("#stat-potential-label")) {
      $("#stat-potential-label").textContent = `Doanh thu tiềm năng (${periodLabel})`;
    }
    if ($("#stat-potential-revenue")) {
      $("#stat-potential-revenue").textContent = fmtVND(potentialRev);
    }
    if ($("#stat-potential-foot")) {
      $("#stat-potential-foot").innerHTML = `<span class="t-muted">Còn trống ${empty} phòng${repair > 0 ? `, ${repair} đang sửa chữa` : ""}</span>`;
    }

    // 4. Biểu đồ doanh thu
    const chartTitle = $("#chart-title");
    if (chartTitle) {
      chartTitle.textContent = stats.kyBaoCao === "nam"
        ? `Biểu đồ doanh thu 12 tháng (${periodLabel})`
        : `Biểu đồ doanh thu tiền phòng 6 tháng qua (${periodLabel})`;
    }

    const chartSub = $("#chart-sub");
    if (chartSub) {
      chartSub.textContent = `Đơn vị: Triệu đồng (VNĐ) — Cập nhật từ dữ liệu hợp đồng thuê thực tế`;
    }

    const chartCont = $("#stats-chart-bars");
    const gridCont = $("#stats-chart-grid");

    if (chartCont) {
      const bieuDo = stats.bieuDoDoanhThu || [];
      const hasData = bieuDo.some(b => (b.doanhThu || 0) > 0);

      if (!hasData || total === 0) {
        chartCont.innerHTML = `
          <div class="empty-state py-8 text-center" style="grid-column:1/-1;width:100%;display:flex;flex-direction:column;align-items:center;justify-content:center;min-height:160px;color:var(--c-text-muted)">
            <i data-lucide="bar-chart-2" style="width:36px;height:36px;opacity:0.4;margin-bottom:8px"></i>
            <p style="margin:0;font-size:0.875rem">Chưa có số liệu doanh thu khi chưa có phòng hoặc chưa có hợp đồng thuê có hiệu lực trong kỳ.</p>
          </div>`;
        if (gridCont) {
          gridCont.innerHTML = `<span>--</span><span>--</span><span>--</span><span>--</span><span>0</span>`;
        }
      } else {
        const rawMax = Math.max(...bieuDo.map(b => (b.doanhThu || 0)), 1000000);
        let maxTri = Math.ceil(rawMax / 1000000);
        if (maxTri < 4) maxTri = 4;
        const maxVnd = maxTri * 1000000;

        if (gridCont) {
          const step = maxTri / 4;
          gridCont.innerHTML = `
            <span>${maxTri} tr</span>
            <span>${Number((step * 3).toFixed(1))} tr</span>
            <span>${Number((step * 2).toFixed(1))} tr</span>
            <span>${Number(step.toFixed(1))} tr</span>
            <span>0</span>
          `;
        }

        chartCont.innerHTML = bieuDo.map(item => {
          const revVal = item.doanhThu || 0;
          const valTr = (revVal / 1000000).toFixed(1);
          const inqVal = item.soYeuCau || 0;
          const h = revVal > 0
            ? Math.min(100, Math.max(8, Math.round((revVal / maxVnd) * 100)))
            : 0;

          const tooltipText = `${item.thangNam}: ${fmtVND(revVal)}${inqVal > 0 ? ` (${inqVal} yêu cầu liên hệ)` : ""}`;

          return `
            <div class="bar-chart__col">
              <div class="bar-chart__bars">
                <div class="bar-chart__bar is-sage" style="height:${h}%" title="${tooltipText}" data-value="${valTr} tr"></div>
              </div>
              <span class="bar-chart__label">${item.thangNam}</span>
            </div>
          `;
        }).join("");
      }
    }

    // 5. Bảng hiệu quả khai thác từng phòng
    const perfCount = $("#room-perf-count");
    if (perfCount) {
      perfCount.textContent = `${total} phòng`;
    }

    const perfBody = $("#room-performance-body");
    if (perfBody) {
      const phongs = stats.danhSachHieuQuaPhong || [];
      if (!phongs.length) {
        perfBody.innerHTML = `<tr><td colspan="9" class="text-center p-6 t-muted">Chưa có phòng trọ nào trong hệ thống. Hãy vào mục Thêm phòng mới để bắt đầu.</td></tr>`;
      } else {
        perfBody.innerHTML = phongs.map(p => {
          const stKey = mapRoomStatus(p.trangThaiPhong);
          const tenantCell = p.tenNguoiThueHienTai
            ? `<strong style="color:var(--c-primary)">${esc(p.tenNguoiThueHienTai)}</strong>`
            : `<span class="t-muted">Chưa có</span>`;

          const revCell = p.doanhThuTrongKy > 0
            ? `<strong class="t-price" style="color:var(--c-accent-700)">${fmtVND(p.doanhThuTrongKy)}</strong>`
            : `<span class="t-muted">0 đ</span>`;

          return `
            <tr>
              <td style="white-space:nowrap"><code class="code">${esc(p.maPhong || p.id)}</code></td>
              <td>
                <a href="room-detail.html?id=${encodeURIComponent(p.id)}" class="t-strong t-truncate" style="max-width:260px;display:block" title="${esc(p.tieuDe)}">
                  ${esc(p.tieuDe)}
                </a>
              </td>
              <td style="white-space:nowrap;min-width:130px">${esc(fmtWard ? fmtWard(p.tenPhuong) : (p.tenPhuong || "--"))}</td>
              <td class="t-price" style="white-space:nowrap">${fmtVND(p.GiaThue || p.giaThue)}</td>
              <td style="white-space:nowrap">${badge(stKey)}</td>
              <td style="white-space:nowrap">${tenantCell}</td>
              <td style="text-align:right;white-space:nowrap" class="t-num">${p.luotXem || 0}</td>
              <td style="text-align:right;white-space:nowrap" class="t-num">${p.soYeuCauLienHe || 0}</td>
              <td style="text-align:right;white-space:nowrap">${revCell}</td>
            </tr>
          `;
        }).join("");
      }
    }

    if (typeof refreshIcons === "function") refreshIcons();
  }

  async function loadStats(period = currentPeriod) {
    currentPeriod = period;
    const periodMap = {
      month: "thang",
      quarter: "quy",
      year: "nam"
    };

    if (window.TSV_API && TSV_API.isAuthenticated()) {
      try {
        const paramKy = periodMap[period] || "thang";
        const res = await TSV_API.ChuTro.getThongKe({ ky: paramKy });
        renderStats(res);
      } catch (err) {
        console.warn("Lỗi tải thống kê chuyên sâu chủ trọ:", err);
      }
    }
  }

  // Cập nhật nhãn năm động trên nút Năm nay
  const btnYear = $("#btn-period-year");
  if (btnYear) {
    btnYear.textContent = `Năm ${new Date().getFullYear()}`;
  }

  // Xử lý chuyển tab Thời gian (Tháng này / Quý này / Năm nay)
  const periodButtons = $$("#period-segmented button") || [];
  periodButtons.forEach(btn => {
    btn.onclick = () => {
      periodButtons.forEach(b => b.classList.remove("is-active"));
      btn.classList.add("is-active");
      const period = btn.getAttribute("data-period") || "month";
      loadStats(period);
    };
  });

  // Khởi tạo nạp dữ liệu ban đầu
  await loadStats("month");

  // ==========================================
  // 3. NHẬP DANH SÁCH PHÒNG TỪ EXCEL (4 BƯỚC)
  // ==========================================
  const btnDownloadTemplate = $("#btn-download-template");
  const dropzone = $("#excel-dropzone");
  const fileInput = $("#file-excel-input");
  const uploadPanel = $("#upload-panel");
  const previewPanel = $("#preview-panel");
  const previewBody = $("#excel-preview-body");
  const btnReupload = $("#btn-reupload");
  const btnCancelImport = $("#btn-cancel-import");
  const btnConfirmImport = $("#btn-confirm-import");

  function setStepState(stepNumber) {
    const steps = [$("#step-1"), $("#step-2"), $("#step-3"), $("#step-4")];
    steps.forEach((el, idx) => {
      if (!el) return;
      const num = idx + 1;
      el.className = "excel-step";
      if (num < stepNumber) el.classList.add("is-done");
      else if (num === stepNumber) el.classList.add("is-active");
    });
  }

  function resetExcelImportUi() {
    parsedExcelRows = [];
    if (fileInput) fileInput.value = "";
    if (uploadPanel) uploadPanel.style.display = "block";
    if (previewPanel) previewPanel.style.display = "none";
    if (previewBody) previewBody.innerHTML = "";
    setStepState(1);
    if (typeof refreshIcons === "function") refreshIcons();
  }

  if (btnDownloadTemplate) {
    btnDownloadTemplate.onclick = async () => {
      try {
        if (!window.TSV_API || !TSV_API.isAuthenticated()) {
          toast({ type: "warning", title: "Yêu cầu đăng nhập", msg: "Vui lòng đăng nhập tài khoản chủ trọ." });
          return;
        }
        const origHtml = btnDownloadTemplate.innerHTML;
        btnDownloadTemplate.disabled = true;
        btnDownloadTemplate.innerHTML = '<i data-lucide="loader" class="animate-spin"></i> Đang tạo tệp mẫu...';
        if (typeof refreshIcons === "function") refreshIcons();
        try {
          const blob = await TSV_API.ChuTro.taiTepMauExcel();
          if (blob && blob.size > 0) {
            const url = URL.createObjectURL(blob);
            const a = document.createElement("a");
            a.href = url;
            a.download = "Mau_Nhap_Phong_Tro_TroSinhVien.xlsx";
            document.body.appendChild(a);
            a.click();
            a.remove();
            URL.revokeObjectURL(url);
            toast({
              type: "success",
              title: "Đã tải tệp Excel mẫu",
              msg: "Bạn hãy điền thông tin phòng vào tệp mẫu rồi tải lên ở khung bên dưới."
            });
          }
        } finally {
          btnDownloadTemplate.disabled = false;
          btnDownloadTemplate.innerHTML = origHtml;
          if (typeof refreshIcons === "function") refreshIcons();
        }
      } catch (err) {
        toast({
          type: "error",
          title: "Không thể tải tệp mẫu",
          msg: err.message || "Vui lòng thử lại sau."
        });
      }
    };
  }

  async function handleExcelFileSelected(file) {
    if (!file) return;
    if (!file.name.toLowerCase().endsWith(".xlsx")) {
      toast({
        type: "warning",
        title: "Định dạng chưa hỗ trợ",
        msg: "Vui lòng chọn tệp bảng tính có đuôi .xlsx (bạn có thể nhấn 'Tải tệp Excel mẫu chuẩn' ở góc trên)."
      });
      return;
    }

    try {
      setStepState(2);
      toast({ type: "info", title: "Đang kiểm tra tệp Excel...", msg: `Đang phân tích dữ liệu từ tệp ${file.name}` });

      const res = await TSV_API.ChuTro.kiemTraFileExcel(file);
      const data = res?.duLieu || res;
      const rows = Array.isArray(data?.danhSachDong) ? data.danhSachDong : [];
      parsedExcelRows = rows;

      if (uploadPanel) uploadPanel.style.display = "none";
      if (previewPanel) previewPanel.style.display = "block";
      setStepState(3);

      const validCount = data?.soDongHopLe ?? rows.filter(r => r.hopLe).length;
      const invalidCount = data?.soDongLoi ?? (rows.length - validCount);

      if ($("#preview-filename")) {
        $("#preview-filename").innerHTML = `<i data-lucide="file-spreadsheet" class="i-sm" style="vertical-align:middle;margin-right:4px"></i>${esc(data?.tenTep || file.name)} (${rows.length} dòng)`;
      }

      const alertBox = $("#validation-summary-alert");
      if (alertBox) {
        alertBox.className = invalidCount > 0 ? "alert alert-warning mb-4" : "alert alert-info mb-4";
      }
      if ($("#val-alert-title")) {
        $("#val-alert-title").textContent = `Kết quả kiểm tra dữ liệu: ${validCount} dòng hợp lệ, ${invalidCount} dòng có lỗi`;
      }
      if ($("#val-alert-desc")) {
        $("#val-alert-desc").textContent = invalidCount > 0
          ? "Các dòng có màu nền đỏ chứa lỗi dữ liệu (hoặc trùng mã phòng) sẽ bị bỏ qua. Chỉ các dòng hợp lệ mới được tạo mới ở chế độ Bản nháp."
          : "Tất cả các dòng dữ liệu đều hợp lệ! Nhấn 'Xác nhận nhập' bên dưới để lưu toàn bộ phòng vào hệ thống (chế độ Bản nháp).";
      }

      if (btnConfirmImport) {
        btnConfirmImport.disabled = validCount === 0;
        btnConfirmImport.innerHTML = validCount > 0
          ? `<i data-lucide="check"></i>Xác nhận nhập ${validCount} phòng hợp lệ`
          : `<i data-lucide="x-circle"></i>Không có dòng hợp lệ để nhập`;
      }

      if (previewBody) {
        previewBody.innerHTML = rows.map(r => {
          const errs = Array.isArray(r.danhSachLoi) ? r.danhSachLoi : [];
          const codeBadge = r.tuDongSinhMa
            ? `<code class="code">${esc(r.maPhong)}</code> <span class="badge badge-neutral" style="font-size:10px;padding:1px 5px">Tự sinh</span>`
            : `<code class="code">${esc(r.maPhong || "--")}</code>`;
          const areaAddr = [r.tenPhuong ? `P. ${r.tenPhuong}` : "", r.diaChiChiTiet || ""].filter(Boolean).join(" · ");
          const elecWater = (r.giaDienKwh > 0 && r.giaNuocKhoi > 0)
            ? `${fmtVND(r.giaDienKwh)}/kWh · ${fmtVND(r.giaNuocKhoi)}/m³`
            : `<span class="t-error">Thiếu giá điện/nước</span>`;

          return `
            <tr class="${r.hopLe ? "" : "row-invalid"}">
              <td class="t-center t-muted t-strong">#${r.soDong}</td>
              <td style="white-space:nowrap">${codeBadge}</td>
              <td style="max-width:240px">
                <strong class="t-truncate" style="display:block" title="${esc(r.tieuDe)}">${esc(r.tieuDe || "(Trống tiêu đề)")}</strong>
                <span class="t-xs t-muted">${esc(r.loaiPhong || "Phòng trọ")}</span>
              </td>
              <td style="max-width:220px"><span class="t-xs">${esc(areaAddr || "--")}</span></td>
              <td class="t-price" style="white-space:nowrap">${r.giaThue >= 100000 ? fmtVND(r.giaThue) : '<span class="t-error">Không hợp lệ</span>'}</td>
              <td style="white-space:nowrap">${r.dienTich > 0 ? `${r.dienTich} m²` : '<span class="t-error">--</span>'}</td>
              <td style="white-space:nowrap"><span class="t-xs">${elecWater}</span></td>
              <td>
                ${r.hopLe
                  ? '<span class="t-success row" style="gap:4px"><i data-lucide="check-circle-2" class="i-sm"></i>Hợp lệ (Bản nháp)</span>'
                  : `<span class="t-error row" style="gap:4px;align-items:flex-start"><i data-lucide="alert-circle" class="i-sm" style="flex-shrink:0;margin-top:2px"></i><span>${errs.map(e => esc(e)).join("; ")}</span></span>`}
              </td>
            </tr>
          `;
        }).join("");
      }

      if (typeof refreshIcons === "function") refreshIcons();
    } catch (err) {
      resetExcelImportUi();
      toast({
        type: "error",
        title: "Không thể đọc tệp Excel",
        msg: err.message || "Vui lòng kiểm tra lại định dạng tệp .xlsx."
      });
    }
  }

  if (dropzone && fileInput) {
    dropzone.onclick = () => fileInput.click();
    dropzone.ondragover = (e) => { e.preventDefault(); dropzone.classList.add("is-drag"); };
    dropzone.ondragleave = () => dropzone.classList.remove("is-drag");
    dropzone.ondrop = (e) => {
      e.preventDefault();
      dropzone.classList.remove("is-drag");
      const f = e.dataTransfer?.files?.[0];
      if (f) handleExcelFileSelected(f);
    };
    fileInput.onchange = (e) => {
      const f = e.target.files?.[0];
      if (f) handleExcelFileSelected(f);
    };
  }

  if (btnReupload) btnReupload.onclick = resetExcelImportUi;
  if (btnCancelImport) btnCancelImport.onclick = resetExcelImportUi;

  if (btnConfirmImport) {
    btnConfirmImport.onclick = async () => {
      const validRows = parsedExcelRows.filter(r => r.hopLe);
      if (!validRows.length) {
        toast({ type: "warning", title: "Không có dòng hợp lệ", msg: "Vui lòng sửa các dòng lỗi và tải tệp lên lại." });
        return;
      }

      const ok = typeof confirm === "function"
        ? await confirm({
            title: `Xác nhận nhập ${validRows.length} phòng vào hệ thống?`,
            message: `Hệ thống sẽ tạo mới ${validRows.length} phòng hợp lệ và để Tin đăng ở chế độ Bản nháp (Tạm dừng) để bạn bổ sung hình ảnh thực tế trước khi gửi duyệt.${parsedExcelRows.length > validRows.length ? `\n(${parsedExcelRows.length - validRows.length} dòng lỗi sẽ bị bỏ qua)` : ""}`,
            confirmText: `Nhập ${validRows.length} phòng`,
            cancelText: "Hủy",
            tone: "primary"
          })
        : window.confirm(`Xác nhận nhập ${validRows.length} phòng hợp lệ vào hệ thống?`);

      if (!ok) return;

      const origHtml = btnConfirmImport.innerHTML;
      btnConfirmImport.disabled = true;
      btnConfirmImport.innerHTML = '<i data-lucide="loader" class="animate-spin"></i> Đang lưu vào CSDL...';
      if (typeof refreshIcons === "function") refreshIcons();

      try {
        const res = await TSV_API.ChuTro.xacNhanNhapExcel(validRows);
        setStepState(4);
        toast({
          type: "success",
          title: "Nhập phòng từ Excel thành công!",
          msg: res?.thongBao || `Đã thêm ${res?.soPhongDaTao || validRows.length} phòng mới ở chế độ Bản nháp.`
        });
        await loadStats(currentPeriod);
        setTimeout(() => {
          resetExcelImportUi();
        }, 1800);
      } catch (err) {
        btnConfirmImport.disabled = false;
        btnConfirmImport.innerHTML = origHtml;
        if (typeof refreshIcons === "function") refreshIcons();
        toast({
          type: "error",
          title: "Nhập dữ liệu thất bại",
          msg: err.message || "Có lỗi xảy ra khi lưu danh sách phòng từ Excel."
        });
      }
    };
  }

  if (typeof refreshIcons === "function") refreshIcons();
})();
