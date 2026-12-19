(async function () {
  const {
    roomCard, $, $$, esc, img, fmtVND, refreshIcons, toast, confirm,
    fmtDateVN, toInputDate, addMonthsInputDate, parseLocalDate, openContractTermsPrompt
  } = TSV;

  let currentDash = null;
  let currentAppointments = [];
  let cccdFrontUrl = "";
  let cccdBackUrl = "";
  let studentCardUrl = "";
  let handoverPhotoUrls = [];
  let handoverChecklistItems = [];
  let newReportPhotoUrl = "";
  let pendingContractSignConfirmed = false;
  let viewingContractDetail = null;

  // Messenger-style Chat / Incident state
  let studentTickets = [];
  let selectedTicketId = null;
  let activeReportFilter = "all";
  let svChatPhotoUrl = "";
  let svChatPhotoName = "";
  let svChatPollTimer = null;
  let svRenderedChatSignature = "";
  let isSendingSvMsg = false;
  let svCountdownTimer = null;

  const DEFAULT_CHECKLIST = [
    { ten: "Chìa khóa phòng & thẻ cổng", tinhTrang: "Đủ bộ, hoạt động tốt", dat: true },
    { ten: "Hệ thống đèn chiếu sáng & ổ cắm", tinhTrang: "Hoạt động bình thường", dat: true },
    { ten: "Quạt / Máy điều hòa", tinhTrang: "Hoạt động tốt", dat: true },
    { ten: "Thiết bị vệ sinh, vòi sen, lavabo", tinhTrang: "Không rò rỉ, sạch sẽ", dat: true },
    { ten: "Cửa chính, cửa sổ & chốt khóa", tinhTrang: "Chắc chắn, an toàn", dat: true },
    { ten: "Tường, trần, nền gạch", tinhTrang: "Nguyên vẹn, sạch sẽ", dat: true }
  ];

  async function fetchDashboardAndAppointments() {
    let dashData = null;
    let inqList = [];
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const [dRes, iRes] = await Promise.allSettled([
          TSV_API.SinhVien.getDashboard(),
          TSV_API.SinhVien.getLichHen()
        ]);
        if (dRes.status === "fulfilled" && dRes.value) {
          dashData = dRes.value?.duLieu || dRes.value;
        }
        if (iRes.status === "fulfilled" && iRes.value) {
          const v = iRes.value;
          inqList = v?.duLieu || v?.DuLieu || (Array.isArray(v) ? v : []);
        }
      }
    } catch (err) {
      console.warn("Lỗi tải dữ liệu dashboard sinh viên:", err);
    }
    return { dashData, inqList };
  }

  async function refreshDashboardState() {
    const { dashData, inqList } = await fetchDashboardAndAppointments();
    bindStudentDashboard(dashData, inqList);
  }

  // Helper hiển thị ảnh xem trước (dùng TSV.img để trỏ đúng cổng 5000 cho /uploads/...)
  function setPreviewImage(containerSel, badgeSel, rawUrl, defaultIcon, defaultLabel) {
    const container = $(containerSel);
    const badgeEl = $(badgeSel);
    if (!container) return;
    if (rawUrl) {
      const resolvedUrl = img(rawUrl);
      container.innerHTML = `<img src="${esc(resolvedUrl)}" alt="${esc(defaultLabel)}" style="width:100%;height:100%;object-fit:cover;border-radius:4px;display:block;cursor:pointer">`;
      const imgEl = container.querySelector("img");
      if (imgEl) imgEl.onclick = () => window.open(resolvedUrl, "_blank");
      if (badgeEl) {
        badgeEl.className = "badge badge-available";
        badgeEl.textContent = "Đã có ảnh";
      }
    } else {
      container.innerHTML = `
        <div class="stack-xs text-center" style="gap:4px">
          <i data-lucide="${defaultIcon}" style="width:32px;height:32px;color:var(--c-primary);margin:0 auto"></i>
          <span class="t-xs">${esc(defaultLabel)}</span>
        </div>`;
      if (badgeEl) {
        badgeEl.className = "badge badge-neutral";
        badgeEl.textContent = "Chưa có ảnh";
      }
      refreshIcons();
    }
  }

  function setupUploadButton(btnId, inputId, previewId, badgeId, defaultIcon, defaultLabel, onUploaded) {
    const btn = $(btnId);
    const inp = $(inputId);
    if (!btn || !inp) return;

    btn.onclick = () => inp.click();
    inp.onchange = async () => {
      const file = inp.files && inp.files[0];
      if (!file) return;

      toast({ type: "info", title: "Đang tải ảnh lên...", msg: file.name });
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const res = await TSV_API.SinhVien.uploadAnh(file);
          const url = res?.duLieu?.[0] || res?.DuLieu?.[0] || (Array.isArray(res) ? res[0] : null);
          if (url) {
            onUploaded(url);
            setPreviewImage(previewId, badgeId, url, defaultIcon, defaultLabel);
            toast({ type: "success", title: "Tải ảnh thành công!", msg: "Nhấn Lưu thông tin hồ sơ CT01 để ghi nhận." });
            inp.value = "";
            return;
          }
        }
      } catch (err) {
        console.warn("Upload error:", err);
        toast({ type: "error", title: "Lỗi tải ảnh", msg: err.message || "Vui lòng thử lại" });
      }
    };
  }

  setupUploadButton("#btn-pick-cccd-front", "#inp-cccd-front", "#preview-cccd-front", "#badge-cccd-front", "id-card", "CCCD Mặt trước", (url) => {
    cccdFrontUrl = url;
  });
  setupUploadButton("#btn-pick-cccd-back", "#inp-cccd-back", "#preview-cccd-back", "#badge-cccd-back", "id-card", "CCCD Mặt sau", (url) => {
    cccdBackUrl = url;
  });
  setupUploadButton("#btn-pick-student-card", "#inp-student-card", "#preview-student-card", "#badge-student-card", "graduation-cap", "Thẻ Sinh viên", (url) => {
    studentCardUrl = url;
  });

  function renderHandoverPhotos(isLocked = false) {
    const handoverPreviewWrap = $("#handover-photos-preview");
    if (!handoverPreviewWrap) return;
    handoverPreviewWrap.innerHTML = "";
    handoverPhotoUrls.forEach((rawUrl, index) => {
      const resolvedUrl = img(rawUrl);
      const thumb = document.createElement("div");
      thumb.className = "card card-inset p-1";
      thumb.style.width = "84px";
      thumb.style.height = "84px";
      thumb.style.position = "relative";
      thumb.innerHTML = `
        <img src="${esc(resolvedUrl)}" alt="Ảnh hiện trạng ${index + 1}" style="width:100%;height:100%;object-fit:cover;border-radius:4px;cursor:pointer">
        ${!isLocked ? `<button type="button" data-remove-handover-photo="${index}" title="Xóa ảnh này" style="position:absolute;top:2px;right:2px;width:20px;height:20px;border-radius:50%;border:none;background:rgba(0,0,0,0.65);color:#fff;font-size:12px;line-height:1;cursor:pointer;display:grid;place-items:center">&times;</button>` : ""}
      `;
      thumb.querySelector("img").onclick = () => window.open(resolvedUrl, "_blank");
      const btnDel = thumb.querySelector("[data-remove-handover-photo]");
      if (btnDel) {
        btnDel.onclick = (e) => {
          e.stopPropagation();
          handoverPhotoUrls.splice(index, 1);
          renderHandoverPhotos(isLocked);
        };
      }
      handoverPreviewWrap.appendChild(thumb);
    });
  }

  function renderHandoverChecklist(jsonStr, isLocked = false) {
    const grid = $("#handover-checklist-grid");
    if (!grid) return;
    let items = (window.TSV && typeof TSV.normalizeHandoverChecklist === "function")
      ? TSV.normalizeHandoverChecklist(jsonStr)
      : [];
    if (!items.length) items = DEFAULT_CHECKLIST.map(x => ({ ...x }));
    handoverChecklistItems = items;

    grid.innerHTML = items.map((item, idx) => `
      <label class="check p-2 card card-flat" style="margin:0;align-items:flex-start">
        <input type="checkbox" data-checklist-idx="${idx}" ${item.dat !== false ? "checked" : ""} ${isLocked ? "disabled" : ""}>
        <span class="t-small">
          <strong>${esc(item.ten || "")}</strong>
          ${item.tinhTrang ? `<span class="t-xs t-muted" style="display:block">${esc(item.tinhTrang)}</span>` : ""}
        </span>
      </label>
    `).join("");

    $$("[data-checklist-idx]", grid).forEach(cb => {
      cb.onchange = () => {
        if (isLocked) return;
        const i = Number(cb.dataset.checklistIdx);
        if (handoverChecklistItems[i]) {
          handoverChecklistItems[i].dat = cb.checked;
        }
      };
    });
  }

  // Handover evidence photos (multi upload)
  const dropzoneHandover = $("#dropzone-handover");
  const inpHandoverPhoto = $("#inp-handover-photo");
  if (dropzoneHandover && inpHandoverPhoto) {
    dropzoneHandover.onclick = () => inpHandoverPhoto.click();
    inpHandoverPhoto.onchange = async () => {
      const files = inpHandoverPhoto.files;
      if (!files || !files.length) return;
      toast({ type: "info", title: `Đang tải ${files.length} ảnh hiện trạng lên...` });
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const res = await TSV_API.SinhVien.uploadAnh(Array.from(files));
          const urls = res?.duLieu || res?.DuLieu || (Array.isArray(res) ? res : []);
          if (urls && urls.length) {
            handoverPhotoUrls.push(...urls);
            renderHandoverPhotos(false);
            toast({ type: "success", title: "Đã tải ảnh hiện trạng thành công!", msg: "Ảnh đã hiển thị bên dưới. Nhấn Lưu ở cuối Bước 3 để ghi nhận." });
          }
        }
      } catch (err) {
        console.warn("Lỗi tải ảnh bàn giao:", err);
        toast({ type: "error", title: "Lỗi tải ảnh hiện trạng", msg: err.message });
      }
      inpHandoverPhoto.value = "";
    };
  }

  // New Report Evidence photo
  const dropzoneReport = $("#dropzone-new-report");
  const inpReportPhoto = $("#inp-report-photo");
  const lblReportPhoto = $("#lbl-report-photo");
  if (dropzoneReport && inpReportPhoto) {
    dropzoneReport.onclick = () => inpReportPhoto.click();
    inpReportPhoto.onchange = async () => {
      const file = inpReportPhoto.files && inpReportPhoto.files[0];
      if (!file) return;
      if (lblReportPhoto) lblReportPhoto.textContent = "Đang tải: " + file.name;
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const res = await TSV_API.SinhVien.uploadAnh(file);
          const url = res?.duLieu?.[0] || res?.DuLieu?.[0] || (Array.isArray(res) ? res[0] : null);
          if (url) {
            newReportPhotoUrl = url;
            if (lblReportPhoto) lblReportPhoto.innerHTML = `<span style="color:var(--c-success)">✓ Đã đính kèm ảnh: ${esc(file.name)}</span>`;
            toast({ type: "success", title: "Đính kèm ảnh minh chứng thành công!" });
            return;
          }
        }
      } catch (err) {
        console.warn("Lỗi upload report photo:", err);
        if (lblReportPhoto) lblReportPhoto.textContent = "Lỗi tải ảnh. Nhấn để chọn lại.";
      }
    };
  }

  function collectStep2DateOverrides() {
    const startEl = $("#step2-start-date");
    const endEl = $("#step2-end-date");
    const termEl = $("#step2-term-months");
    const payDayEl = $("#step2-pay-day");
    if (!startEl || !endEl) return null;
    const ngayBatDau = startEl.value || null;
    const ngayKetThuc = endEl.value || null;
    const termVal = termEl?.value || "custom";
    const thoiHanThang = termVal !== "custom" ? (parseInt(termVal, 10) || null) : null;
    const ngayDongTienHangThang = payDayEl ? (parseInt(payDayEl.value, 10) || 5) : 5;
    if (!ngayBatDau || !ngayKetThuc) return null;
    return { ngayBatDau, ngayKetThuc, thoiHanThang, ngayDongTienHangThang };
  }

  function renderContractPaper(hd, user) {
    const paper = $("#step-contract .card-body");
    if (!paper || !hd) return;
    const isSavedSigned = Boolean(hd.daKySo);
    const canEditDates = !hd.daKySo && !hd.chuTroDaKy && hd.trangThai === "ChoKy";
    const signDate = hd.ngayKy ? fmtDateVN(hd.ngayKy) : fmtDateVN(new Date());
    const rentStr = hd.giaThueThang ? (Number(hd.giaThueThang).toLocaleString("vi-VN") + " đ/tháng") : "Theo thỏa thuận";
    const depStr = hd.tienDatCoc ? (Number(hd.tienDatCoc).toLocaleString("vi-VN") + " đ") : "0 đ";
    const elecStr = hd.donGiaDienThoaThuan ? (Number(hd.donGiaDienThoaThuan).toLocaleString("vi-VN") + " đ/kWh") : "3.500 đ/kWh";
    const waterStr = hd.donGiaNuocThoaThuan ? (Number(hd.donGiaNuocThoaThuan).toLocaleString("vi-VN") + " đ/m³") : "15.000 đ/m³";
    const payDayNum = Number(hd.ngayDongTienHangThang || 5);
    const payDay = String(payDayNum).padStart(2, "0");

    const maHd = hd.maHopDong || hd.id || "HD-MOI";
    const inputStart = toInputDate(hd.ngayBatDau) || toInputDate(new Date());
    const inputEnd = toInputDate(hd.ngayKetThuc) || addMonthsInputDate(inputStart, 6);
    const ngayBatDauStr = fmtDateVN(inputStart, fmtDateVN(new Date()));
    const ngayKetThucStr = hd.ngayKetThuc ? fmtDateVN(hd.ngayKetThuc, "Theo thỏa thuận") : fmtDateVN(inputEnd, "Theo thỏa thuận");

    // Detect matching standard term (3, 6, 9, 12, 24 months)
    let matchedMonths = "custom";
    for (const m of [3, 6, 9, 12, 24]) {
      if (addMonthsInputDate(inputStart, m) === inputEnd) {
        matchedMonths = String(m);
        break;
      }
    }

    const landlordName = hd.hoTenChuTro || "Chủ trọ";
    const landlordPhone = hd.soDienThoaiChuTro || "Chưa cập nhật";
    const roomAddress = hd.diaChiPhong || "Theo hồ sơ phòng trọ";
    const roomTitle = hd.tieuDePhong || "Phòng trọ";

    const studentName = hd.hoTenKhaiBao || user?.hoTen || "Người thuê";
    const studentCccd = hd.soCCCD || "Chưa khai báo ở Bước 1";
    const studentPhone = user?.soDienThoai || "Chưa cập nhật";
    const studentSchool = hd.tenTruong || "Chưa cập nhật";
    const studentMssv = hd.maSoSinhVien || "--";

    const dateEditorHtml = canEditDates ? `
      <div class="card card-inset p-4 mb-4" id="step2-dates-editor" style="border:1.5px solid var(--c-accent-200);background:#FFFCF5">
        <div class="row-between mb-3" style="flex-wrap:wrap;gap:8px">
          <div>
            <strong class="t-small" style="color:var(--c-accent-900);display:flex;align-items:center;gap:6px">
              <i data-lucide="calendar-check" class="i-sm"></i>Kiểm tra &amp; Điều chỉnh thời hạn hợp đồng
            </strong>
            <span class="t-xs t-muted">Bạn có thể chọn lại chính xác ngày dọn vào ở, số tháng thuê và ngày kết thúc theo thỏa thuận với Chủ trọ (trước khi Chủ trọ ký duyệt).</span>
          </div>
          <button type="button" class="btn btn-secondary btn-sm" id="btn-save-contract-dates">
            <i data-lucide="calendar-sync"></i>Lưu cập nhật ngày hợp đồng
          </button>
        </div>
        <div class="grid grid-4" style="gap:10px">
          <div class="field">
            <label class="label t-xs" for="step2-start-date">Ngày bắt đầu thuê</label>
            <input class="input input-sm" type="date" id="step2-start-date" value="${esc(inputStart)}">
          </div>
          <div class="field">
            <label class="label t-xs" for="step2-term-months">Kỳ hạn thuê</label>
            <select class="select input-sm" id="step2-term-months">
              <option value="3" ${matchedMonths === "3" ? "selected" : ""}>3 tháng</option>
              <option value="6" ${matchedMonths === "6" ? "selected" : ""}>6 tháng</option>
              <option value="9" ${matchedMonths === "9" ? "selected" : ""}>9 tháng (1 năm học)</option>
              <option value="12" ${matchedMonths === "12" ? "selected" : ""}>12 tháng (1 năm)</option>
              <option value="24" ${matchedMonths === "24" ? "selected" : ""}>24 tháng</option>
              <option value="custom" ${matchedMonths === "custom" ? "selected" : ""}>Tự chọn ngày kết thúc</option>
            </select>
          </div>
          <div class="field">
            <label class="label t-xs" for="step2-end-date">Ngày kết thúc</label>
            <input class="input input-sm" type="date" id="step2-end-date" value="${esc(inputEnd)}">
          </div>
          <div class="field">
            <label class="label t-xs" for="step2-pay-day">Ngày đóng tiền/tháng</label>
            <select class="select input-sm" id="step2-pay-day">
              ${[1, 5, 10, 15, 20, 25].map(d => `<option value="${d}" ${payDayNum === d ? "selected" : ""}>Ngày ${String(d).padStart(2, "0")} hàng tháng</option>`).join("")}
            </select>
          </div>
        </div>
      </div>
    ` : "";

    let sideBSignatureHtml = "";
    if (isSavedSigned) {
      sideBSignatureHtml = `
        <div class="digital-signature-stamp badge badge-available" style="font-size:12px;padding:6px 12px">
          <i data-lucide="shield-check" class="i-sm"></i>Đã ký xác nhận &amp; Đã lưu (${signDate})
        </div>
      `;
    } else if (pendingContractSignConfirmed) {
      sideBSignatureHtml = `
        <div class="digital-signature-stamp stack-xs" style="align-items:center">
          <span class="badge badge-available" style="font-size:12px;padding:6px 12px">
            <i data-lucide="check-circle-2" class="i-sm"></i>Đã xác nhận ký tên (${esc(studentName)})
          </span>
          <span class="t-xs" style="color:var(--c-accent-700);font-weight:600">Hãy nhấn nút "Lưu hợp đồng đã ký" bên dưới để lưu lại!</span>
        </div>
      `;
    } else {
      sideBSignatureHtml = `
        <div class="digital-signature-stamp" style="padding:10px;border:1.5px dashed var(--c-accent);border-radius:8px;background:var(--c-accent-50)">
          <button type="button" class="btn btn-accent btn-md" id="btn-confirm-sign-spot" style="box-shadow:var(--shadow-md)">
            <i data-lucide="pen-tool"></i>Xác nhận ký
          </button>
          <div class="t-xs t-muted mt-1">Đặt chữ ký điện tử ngay tại ô ký tên Bên B</div>
        </div>
      `;
    }

    paper.innerHTML = `
      ${dateEditorHtml}
      <div class="contract-paper printable-contract-area mb-4">
        <div class="row-between mb-4" style="flex-wrap:wrap;gap:10px">
          <div>
            <h4 class="mb-0" style="font-size:16pt">HỢP ĐỒNG THUÊ PHÒNG TRỌ ĐIỆN TỬ</h4>
            <span class="t-xs t-muted">Số: ${esc(maHd)} · Ngày hiệu lực: <span id="paper-lbl-created-date">${ngayBatDauStr}</span></span>
          </div>
          <div class="contract-stamp digital-signature-stamp ${isSavedSigned && hd.chuTroDaKy ? "is-valid" : ""}" style="${isSavedSigned && hd.chuTroDaKy ? "" : "color:var(--c-warning);border-color:var(--c-warning)"}">
            <i data-lucide="${isSavedSigned && hd.chuTroDaKy ? "shield-check" : "clock"}"></i>${isSavedSigned && hd.chuTroDaKy ? "ĐÃ KÝ ĐỦ 2 BÊN" : (isSavedSigned ? "CHỜ CHỦ TRỌ KÝ XÁC NHẬN" : "CHỜ NGƯỜI THUÊ KÝ & LƯU")}
          </div>
        </div>

        <div class="grid grid-2 mb-4" style="gap:14px;font-size:var(--fs-sm)">
          <div class="card card-inset p-3">
            <strong>BÊN CHO THUÊ (BÊN A):</strong>
            <div class="t-xs t-muted mt-1 stack-xs">
              <div>Họ tên: <strong>${esc(landlordName)}</strong></div>
              <div>Số điện thoại: ${esc(landlordPhone)}</div>
              <div>Địa chỉ phòng/dãy trọ: ${esc(roomAddress)}</div>
            </div>
          </div>
          <div class="card card-inset p-3">
            <strong>BÊN THUÊ (BÊN B):</strong>
            <div class="t-xs t-muted mt-1 stack-xs">
              <div>Họ tên: <strong>${esc(studentName)}</strong></div>
              <div>CCCD: ${esc(studentCccd)} · SĐT: ${esc(studentPhone)}</div>
              <div>Trường / Đơn vị: ${esc(studentSchool)} · MSSV: ${esc(studentMssv)}</div>
            </div>
          </div>
        </div>

        <div class="t-small mb-4" style="line-height:1.7">
          <p><strong>Điều 1. Đối tượng thuê:</strong> ${esc(roomTitle)}, địa chỉ: ${esc(roomAddress)}. Thời hạn thuê từ <strong id="paper-lbl-start-date">${ngayBatDauStr}</strong> đến <strong id="paper-lbl-end-date">${ngayKetThucStr}</strong>.</p>
          <p><strong>Điều 2. Giá thuê &amp; Đặt cọc:</strong> Giá thuê <strong>${esc(rentStr)}</strong> (thanh toán định kỳ từ ngày 01 đến ngày <strong id="paper-lbl-pay-day">${payDay}</strong> hàng tháng). Tiền đặt cọc giữ phòng: <strong>${esc(depStr)}</strong> (được hoàn trả khi thanh lý hợp đồng đúng cam kết và đối soát hết chi phí).</p>
          <p><strong>Điều 3. Chi phí dịch vụ:</strong> Tiền điện: <strong>${esc(elecStr)}</strong> (theo công tơ riêng); Tiền nước: <strong>${esc(waterStr)}</strong> (theo đồng hồ đo riêng).</p>
          <p class="mb-0"><strong>Điều 4. Cam kết nội quy:</strong> Bên B cam đoan sử dụng phòng đúng mục đích cư trú, chấp hành đầy đủ quy định an ninh trật tự, PCCC, không sử dụng chất cấm/chất cháy nổ và giữ gìn vệ sinh chung khu trọ.</p>
        </div>

        <div class="row-between pt-4" style="border-top:1px dashed var(--c-border);margin-top:24px;align-items:flex-start;flex-wrap:wrap;gap:20px">
          <div style="text-align:center;min-width:210px;flex:1">
            <span class="t-xs t-muted" style="display:block;font-weight:700">ĐẠI DIỆN BÊN CHO THUÊ (BÊN A)</span>
            <div class="t-strong mt-2 mb-2" style="font-family:var(--font-heading);color:var(--c-primary)">${esc(landlordName)}</div>
            ${hd.chuTroDaKy ? `
              <div class="digital-signature-stamp badge badge-available" style="font-size:11px;padding:5px 10px">
                <i data-lucide="shield-check" class="i-xs"></i>Chủ trọ đã ký xác nhận điện tử
              </div>
            ` : `
              <div class="digital-signature-stamp badge badge-pending" style="font-size:11px;padding:5px 10px">
                <i data-lucide="clock" class="i-xs"></i>Chờ chủ trọ ký xác nhận
              </div>
            `}
            <div class="blank-signature-line" style="display:none"></div>
            <div class="blank-signature-caption" style="display:none">(Ký và ghi rõ họ tên)</div>
          </div>

          <div style="text-align:center;min-width:210px;flex:1">
            <span class="t-xs t-muted" style="display:block;font-weight:700">ĐẠI DIỆN BÊN THUÊ (BÊN B)</span>
            <div class="t-strong mt-2 mb-2" style="font-family:var(--font-heading);color:var(--c-primary)">${esc(studentName)}</div>
            ${sideBSignatureHtml}
            <div class="blank-signature-line" style="display:none"></div>
            <div class="blank-signature-caption" style="display:none">(Ký và ghi rõ họ tên)</div>
          </div>
        </div>
      </div>

      <div class="row-between" style="flex-wrap:wrap;gap:10px">
        <div class="row-wrap" style="gap:10px">
          ${!isSavedSigned ? `
            <button type="button" class="btn ${pendingContractSignConfirmed ? "btn-primary" : "btn-secondary"} btn-md" id="btn-save-signed-contract" ${pendingContractSignConfirmed ? "" : "disabled"}>
              <i data-lucide="save"></i>Lưu hợp đồng đã ký (Bước 2)
            </button>
          ` : `
            <span class="badge badge-available" style="padding:6px 12px"><i data-lucide="check-circle" class="i-sm"></i>Đã lưu chữ ký hợp đồng (Bước 2 hoàn tất)</span>
          `}
        </div>
        <div class="row-wrap" style="gap:8px">
          <button type="button" class="btn btn-secondary btn-sm" id="btn-doc-print-contract">
            <i data-lucide="printer"></i>In hợp đồng ra giấy (Trống chỗ ký)
          </button>
        </div>
      </div>
    `;

    // Wire live date preview in Step 2 editor
    const startInp = $("#step2-start-date");
    const termSel = $("#step2-term-months");
    const endInp = $("#step2-end-date");
    const payDaySel = $("#step2-pay-day");

    const syncPaperPreview = () => {
      const sVal = startInp?.value || "";
      const eVal = endInp?.value || "";
      const pVal = String(payDaySel?.value || 5).padStart(2, "0");
      if ($("#paper-lbl-created-date") && sVal) $("#paper-lbl-created-date").textContent = fmtDateVN(sVal);
      if ($("#paper-lbl-start-date") && sVal) $("#paper-lbl-start-date").textContent = fmtDateVN(sVal);
      if ($("#paper-lbl-end-date") && eVal) $("#paper-lbl-end-date").textContent = fmtDateVN(eVal);
      if ($("#paper-lbl-pay-day")) $("#paper-lbl-pay-day").textContent = pVal;
    };

    if (startInp && termSel && endInp) {
      startInp.onchange = () => {
        if (termSel.value !== "custom") {
          const m = parseInt(termSel.value, 10) || 6;
          endInp.value = addMonthsInputDate(startInp.value, m);
        }
        syncPaperPreview();
      };
      termSel.onchange = () => {
        if (termSel.value !== "custom") {
          const m = parseInt(termSel.value, 10) || 6;
          endInp.value = addMonthsInputDate(startInp.value, m);
        }
        syncPaperPreview();
      };
      endInp.onchange = () => {
        termSel.value = "custom";
        syncPaperPreview();
      };
    }
    if (payDaySel) payDaySel.onchange = syncPaperPreview;

    refreshIcons();
  }

  function renderStudentContractArchive(archiveList = []) {
    const tbody = $("#student-contracts-archive-body");
    if (!tbody) return;

    if (!Array.isArray(archiveList) || archiveList.length === 0) {
      tbody.innerHTML = `
        <tr>
          <td colspan="6" class="p-6 text-center t-muted">
            Chưa có hồ sơ hợp đồng nào được lưu trữ. Sau khi bạn đặt lịch hẹn, gặp chủ trọ và tạo hợp đồng, toàn bộ hợp đồng sẽ được lưu trữ tại đây.
          </td>
        </tr>
      `;
      return;
    }

    tbody.innerHTML = archiveList.map(item => {
      const startD = fmtDateVN(item.ngayBatDau);
      const endD = fmtDateVN(item.ngayKetThuc);
      const stepsDone = item.soBuocDaHoanThanh ?? 0;

      let stBadge = "";
      if (item.trangThai === "DaChamDut") {
        const renewNote = item.thongTinGiaHan?.daGiaHanSangMa
          ? `<span class="t-xs" style="display:block;margin-top:3px;color:var(--c-primary)">Đã gia hạn sang: <strong>#${esc(item.thongTinGiaHan.daGiaHanSangMa)}</strong></span>`
          : "";
        const refundNote = item.bienBanThanhLy
          ? `<span class="t-xs t-muted" style="display:block;margin-top:3px">Hoàn cọc: <strong style="color:var(--c-success)">${fmtVND(item.bienBanThanhLy.tienCocHoanLai || 0)}</strong></span>`
          : "";
        stBadge = `<span class="badge badge-expired"><i data-lucide="archive" class="i-xs"></i>${item.thongTinGiaHan?.daGiaHanSangMa ? "Đã gia hạn (Lưu trữ)" : "Đã thanh lý (Lưu trữ)"}</span>${renewNote}${refundNote}`;
      } else if (item.chuTroDaKy && item.daKySo) {
        stBadge = `<span class="badge badge-available"><i data-lucide="shield-check" class="i-xs"></i>Đang hiệu lực (Đã ký 2 bên)</span>` +
          (item.coYeuCauTraPhong ? `<div style="margin-top:4px"><span class="badge badge-pending"><i data-lucide="door-open" class="i-xs"></i>Đang chờ thanh lý trả phòng</span></div>` : "");
      } else if (stepsDone >= 3 && !item.chuTroDaKy) {
        stBadge = `<span class="badge badge-pending"><i data-lucide="clock" class="i-xs"></i>Đã tạo (${stepsDone}/3) · Chờ chủ trọ ký</span>`;
      } else {
        stBadge = `<span class="badge badge-neutral"><i data-lucide="file-pen" class="i-xs"></i>Đang soạn hồ sơ (${stepsDone}/3)</span>`;
      }

      if (item.daNiemPhongBlockchain) {
        const shortDataHash = item.blockchainDataHash ? `${item.blockchainDataHash.slice(0, 8)}...${item.blockchainDataHash.slice(-6)}` : "";
        const shortTxHash = item.blockchainTxHash ? `${item.blockchainTxHash.slice(0, 8)}...${item.blockchainTxHash.slice(-6)}` : "";
        const verifyUrl = `verify-contract.html?hash=${encodeURIComponent(item.blockchainDataHash || item.blockchainTxHash || "")}`;

        stBadge += `
          <div style="margin-top:6px;padding:6px 8px;background:var(--c-neutral-50,#f8fafc);border:1px solid var(--c-border,#e2e8f0);border-radius:6px;font-size:11px;line-height:1.4">
            <div style="display:flex;align-items:center;justify-content:space-between;gap:4px;margin-bottom:4px">
              <span class="badge badge-success" style="font-size:10px;padding:2px 6px" title="Hồ sơ đã được chứng thực điện tử & niêm phong"><i data-lucide="shield-check" class="i-xs"></i>Đã chứng thực số</span>
              <a href="${verifyUrl}" target="_blank" rel="noopener noreferrer" class="t-accent" style="font-weight:600;display:inline-flex;align-items:center;gap:2px;text-decoration:none" title="Tra cứu trực tiếp tính nguyên vẹn">
                <i data-lucide="external-link" style="width:11px;height:11px"></i>Tra cứu
              </a>
            </div>
            ${item.blockchainDataHash ? `
              <div style="display:flex;align-items:center;justify-content:space-between;gap:4px;margin-top:2px" title="Mã bảo mật văn bản (Data Hash)">
                <span class="t-muted">Mã bảo mật:</span>
                <span style="display:inline-flex;align-items:center;gap:3px">
                  <code class="code" style="font-size:10.5px;padding:1px 4px">${esc(shortDataHash)}</code>
                  <button type="button" class="btn btn-ghost btn-icon btn-xs" data-copy-val="${esc(item.blockchainDataHash)}" data-copy-label="mã bảo mật văn bản" title="Sao chép mã bảo mật" style="padding:1px;width:18px;height:18px;min-height:0">
                    <i data-lucide="copy" style="width:11px;height:11px"></i>
                  </button>
                </span>
              </div>
            ` : ""}
            ${item.blockchainTxHash ? `
              <div style="display:flex;align-items:center;justify-content:space-between;gap:4px;margin-top:2px" title="Mã giao dịch lưu trữ (TxHash)">
                <span class="t-muted">Mã giao dịch:</span>
                <span style="display:inline-flex;align-items:center;gap:3px">
                  <code class="code" style="font-size:10.5px;padding:1px 4px">${esc(shortTxHash)}</code>
                  <button type="button" class="btn btn-ghost btn-icon btn-xs" data-copy-val="${esc(item.blockchainTxHash)}" data-copy-label="mã giao dịch" title="Sao chép mã giao dịch" style="padding:1px;width:18px;height:18px;min-height:0">
                    <i data-lucide="copy" style="width:11px;height:11px"></i>
                  </button>
                </span>
              </div>
            ` : ""}
          </div>
        `;
      }

      return `
        <tr>
          <td data-label="Mã hợp đồng">
            <code class="code">${esc(item.maHopDong || item.id)}</code>
            <span class="t-xs t-muted" style="display:block">${item.createdAt ? fmtDateVN(item.createdAt, "") : ""}</span>
          </td>
          <td data-label="Phòng thuê">
            <strong class="t-small" style="display:block">${esc(item.tieuDePhong || item.phongTroId)}</strong>
            <span class="t-xs t-muted">${esc(item.diaChiPhong || "")}</span>
          </td>
          <td data-label="Chủ trọ">
            <strong>${esc(item.hoTenChuTro || "Chủ trọ")}</strong>
            <span class="t-xs t-muted" style="display:block">${esc(item.soDienThoaiChuTro || "")}</span>
          </td>
          <td data-label="Thời hạn & Giá thuê">
            <strong class="t-price">${fmtVND(item.giaThueThang)}</strong>
            <span class="t-xs t-muted" style="display:block">${startD} → ${endD}</span>
          </td>
          <td data-label="Trạng thái">${stBadge}</td>
          <td data-label="Thao tác" style="text-align:right">
            <div class="row" style="gap:6px;justify-content:flex-end;flex-wrap:wrap">
              <button type="button" class="btn btn-secondary btn-sm" data-view-sv-hd="${esc(item.id)}">
                <i data-lucide="eye"></i>Xem lại
              </button>
              ${item.duongDanFilePdf ? `
                <a href="${(window.TSV && TSV.img) ? TSV.img(item.duongDanFilePdf) : item.duongDanFilePdf}" target="_blank" rel="noopener noreferrer" class="btn btn-secondary btn-sm" title="Tải tệp PDF đã chứng thực">
                  <i data-lucide="file-down"></i>Tệp PDF
                </a>
              ` : ""}
              ${(item.trangThai === "DaChamDut" || item.bienBanThanhLy) ? `
                <button type="button" class="btn btn-accent btn-sm" data-print-sv-liquidation="${esc(item.id)}" title="In Biên bản thanh lý trả phòng">
                  <i data-lucide="receipt"></i>In thanh lý
                </button>
              ` : ""}
              <button type="button" class="btn btn-ghost btn-sm" data-print-sv-hd="${esc(item.id)}">
                <i data-lucide="printer"></i>In bộ HĐ
              </button>
            </div>
          </td>
        </tr>
      `;
    }).join("");

    tbody.querySelectorAll("[data-copy-val]").forEach(btn => {
      btn.onclick = (e) => {
        e.stopPropagation();
        const val = btn.dataset.copyVal;
        const label = btn.dataset.copyLabel || "mã";
        if (val) {
          navigator.clipboard.writeText(val).then(() => {
            toast({ type: "success", title: `Đã sao chép ${label}!`, msg: val });
          }).catch(() => {
            prompt("Sao chép mã:", val);
          });
        }
      };
    });

    refreshIcons();
  }

  async function openStudentContractViewModal(contractId) {
    const dlg = $("#dialog-student-contract-view");
    const bodyEl = $("#sv-view-contract-body");
    if (!dlg || !bodyEl) return;

    let hd = null;
    if (contractId && window.TSV_API && TSV_API.isAuthenticated()) {
      try {
        const res = await TSV_API.SinhVien.getChiTietHopDong(contractId);
        hd = res?.duLieu || res;
      } catch (err) {
        toast({ type: "error", title: "Không thể tải chi tiết hồ sơ", msg: err.message });
        return;
      }
    } else if (currentDash?.hopDongHienTai) {
      hd = currentDash.hopDongHienTai;
    }

    if (!hd) return;
    const user = window.TSV_API?.getCurrentUser?.() || {};
    hd.soDienThoaiSinhVien = hd.soDienThoaiSinhVien || user.soDienThoai || "";
    viewingContractDetail = hd;

    let displayContractCode = hd.maHopDong || hd.id || "--";
    const rawMaPhong = hd.maPhong || "";
    if (displayContractCode.length > 25 && rawMaPhong) {
      displayContractCode = displayContractCode.replace(new RegExp("[0-9a-f]{20,}", "i"), rawMaPhong);
    }
    const displayRoomCode = rawMaPhong || (hd.phongTroId && hd.phongTroId.length > 25 ? hd.phongTroId.substring(0, 8) : (hd.phongTroId || "--"));

    const stLabel = hd.trangThai === "DaChamDut"
      ? "Đã thanh lý (Lưu trữ)"
      : (hd.chuTroDaKy && hd.daKySo ? "Đang hiệu lực (Đã ký 2 bên)" : "Chờ chủ trọ ký xác nhận");

    if ($("#sv-view-contract-title")) {
      $("#sv-view-contract-title").textContent = `Hồ sơ thuê phòng: ${hd.tieuDePhong || hd.phongTroId}`;
    }
    if ($("#sv-view-contract-sub")) {
      $("#sv-view-contract-sub").textContent = `Mã HĐ: #${displayContractCode} · Trạng thái: ${stLabel}`;
    }

    const isLiquidated = hd.trangThai === "DaChamDut" || Boolean(hd.bienBanThanhLy);
    const optLiq = $("#opt-sv-print-liquidation");
    const optAll = $("#opt-sv-print-all");
    const selPrint = $("#sel-student-print-mode");
    if (optLiq) optLiq.hidden = !isLiquidated;
    if (optAll) optAll.textContent = isLiquidated ? "In trọn bộ hồ sơ (Kèm Biên bản thanh lý)" : "In trọn bộ hồ sơ (3 biểu mẫu)";
    if (selPrint && !isLiquidated && selPrint.value === "liquidation") {
      selPrint.value = "all";
    }

    const docs = [
      { label: "CCCD Mặt trước", url: hd.anhCccdMatTruocUrl },
      { label: "CCCD Mặt sau", url: hd.anhCccdMatSauUrl },
      { label: "Thẻ Sinh viên", url: hd.anhTheSinhVienUrl }
    ];

    const bb = hd.bienBanBanGiao || {};
    let bbPhotos = [];
    if (bb.hinhAnhBanGiaoJson) {
      try {
        bbPhotos = typeof bb.hinhAnhBanGiaoJson === "string" ? JSON.parse(bb.hinhAnhBanGiaoJson) : bb.hinhAnhBanGiaoJson;
      } catch {}
    }
    const bbChecklist = (window.TSV && typeof TSV.normalizeHandoverChecklist === "function")
      ? TSV.normalizeHandoverChecklist(bb.danhSachThietBiJson)
      : [];

    bodyEl.innerHTML = `
      <div class="contract-summary-strip mb-3">
        <div class="summary-item">
          <span class="label">Tiền thuê phòng</span>
          <span class="val highlight">${fmtVND(hd.giaThueThang)}/tháng</span>
        </div>
        <div class="summary-item">
          <span class="label">Tiền đặt cọc</span>
          <span class="val">${fmtVND(hd.tienDatCoc)}</span>
        </div>
        <div class="summary-item">
          <span class="label">Thời hạn thuê</span>
          <span class="val">${fmtDateVN(hd.ngayBatDau)} → ${fmtDateVN(hd.ngayKetThuc)}</span>
        </div>
        <div class="summary-item">
          <span class="label">Tiến độ hồ sơ</span>
          <span class="val">
            <span class="badge ${hd.chuTroDaKy && hd.daKySo ? "badge-available" : "badge-accent"}">${stLabel}</span>
          </span>
        </div>
      </div>

      ${hd.daNiemPhongBlockchain ? (() => {
        const verifyUrl = `verify-contract.html?hash=${encodeURIComponent(hd.blockchainDataHash || hd.blockchainTxHash || "")}`;
        return `
          <div class="card p-3 mb-3" style="background:linear-gradient(135deg,#f0fdf4,#e0f2fe);border:1px solid #86efac;border-radius:8px">
            <div class="row-between mb-2" style="flex-wrap:wrap;gap:8px">
              <div style="display:flex;align-items:center;gap:8px">
                <span class="badge badge-success"><i data-lucide="shield-check" class="i-xs"></i>Đã chứng thực số &amp; Niêm phong điện tử</span>
                <span class="t-xs t-muted">Hồ sơ đã được lưu trữ an toàn, chống giả mạo</span>
              </div>
              <a href="${verifyUrl}" target="_blank" rel="noopener noreferrer" class="btn btn-primary btn-xs" style="text-decoration:none">
                <i data-lucide="shield-check"></i>Tra cứu &amp; Giám định ngay
              </a>
            </div>
            <div class="grid grid-2" style="gap:8px;font-size:12px">
              <div style="background:#fff;padding:8px 10px;border-radius:6px;border:1px solid #bbf7d0">
                <div class="t-xs t-muted mb-1" style="display:flex;align-items:center;justify-content:space-between">
                  <span><strong>Mã bảo mật văn bản (Data Hash):</strong></span>
                  <button type="button" class="btn btn-ghost btn-xs" data-copy-val="${esc(hd.blockchainDataHash)}" data-copy-label="mã bảo mật văn bản" style="padding:1px 6px;height:auto">
                    <i data-lucide="copy" class="i-xs"></i>Sao chép
                  </button>
                </div>
                <code class="code" style="display:block;word-break:break-all;font-size:11px;background:transparent;padding:0;color:var(--c-text)">${esc(hd.blockchainDataHash || "--")}</code>
              </div>
              <div style="background:#fff;padding:8px 10px;border-radius:6px;border:1px solid #bae6fd">
                <div class="t-xs t-muted mb-1" style="display:flex;align-items:center;justify-content:space-between">
                  <span><strong>Mã giao dịch lưu trữ (TxHash):</strong></span>
                  <button type="button" class="btn btn-ghost btn-xs" data-copy-val="${esc(hd.blockchainTxHash)}" data-copy-label="mã giao dịch" style="padding:1px 6px;height:auto">
                    <i data-lucide="copy" class="i-xs"></i>Sao chép
                  </button>
                </div>
                <code class="code" style="display:block;word-break:break-all;font-size:11px;background:transparent;padding:0;color:var(--c-text)">${esc(hd.blockchainTxHash || "--")}</code>
              </div>
            </div>
          </div>
        `;
      })() : ""}

      <div class="card card-inset p-4">
        <div class="row-between mb-2">
          <strong class="t-small"><i data-lucide="user-check" class="i-sm"></i>1. Thông tin người thuê &amp; Hồ sơ đăng ký tạm trú (Mẫu CT01)</strong>
          <span class="badge ${hd.soCCCD ? "badge-available" : "badge-pending"}">${hd.soCCCD ? "Đã nộp khai báo CT01" : "Chưa hoàn tất"}</span>
        </div>
        <div class="grid grid-3 mb-3" style="gap:10px;font-size:var(--fs-sm)">
          <div><span class="t-muted">Họ và tên:</span> <strong>${esc(hd.hoTenKhaiBao || user.hoTen || "--")}</strong></div>
          <div><span class="t-muted">Số CCCD:</span> <strong>${esc(hd.soCCCD || "--")}</strong></div>
          <div><span class="t-muted">Ngày sinh:</span> <strong>${hd.ngaySinh ? fmtDateVN(hd.ngaySinh) : "--"}</strong> (${esc(hd.gioiTinh || "--")})</div>
          <div><span class="t-muted">Trường học:</span> <strong>${esc(hd.tenTruong || "--")}</strong></div>
          <div><span class="t-muted">Lớp / Khoa:</span> <strong>${esc(hd.lopKhoa || "--")}</strong></div>
          <div><span class="t-muted">Mã số SV:</span> <strong>${esc(hd.maSoSinhVien || "--")}</strong></div>
          <div><span class="t-muted">Số điện thoại:</span> <strong>${esc(hd.soDienThoaiSinhVien || user.soDienThoai || "--")}</strong></div>
          <div><span class="t-muted">Email:</span> <strong>${esc(hd.emailSinhVien || user.email || "--")}</strong></div>
          <div><span class="t-muted">Người liên hệ:</span> <strong>${esc(hd.nguoiLienHeKhanCap || "--")}</strong> (${esc(hd.sdtPhuHuynh || "--")})</div>
          <div style="grid-column:1/-1"><span class="t-muted">Hộ khẩu thường trú:</span> <strong>${esc(hd.hoKhauThuongTru || "--")}</strong></div>
        </div>
        <div class="grid grid-3" style="gap:10px">
          ${docs.map(d => {
            const u = d.url ? img(d.url) : "";
            return `
              <div class="card p-2 text-center" style="background:#fff">
                <span class="t-xs t-muted mb-1" style="display:block">${esc(d.label)}</span>
                ${u
                  ? `<img src="${esc(u)}" alt="${esc(d.label)}" style="width:100%;height:120px;object-fit:cover;border-radius:4px;cursor:pointer" onclick="window.open('${esc(u)}','_blank')">`
                  : `<div style="height:120px;display:grid;place-items:center;background:var(--c-neutral-100);border-radius:4px" class="t-xs t-muted">Chưa có ảnh</div>`}
              </div>
            `;
          }).join("")}
        </div>
      </div>

      <div class="card card-inset p-4">
        <div class="row-between mb-3">
          <strong class="t-small"><i data-lucide="file-text" class="i-sm"></i>2. Hợp đồng thuê phòng điện tử &amp; Điều khoản cam kết</strong>
          <span class="badge ${hd.chuTroDaKy && hd.daKySo ? "badge-available" : "badge-pending"}">${hd.chuTroDaKy && hd.daKySo ? "Đã ký đủ 2 bên" : (hd.daKySo ? "Bạn đã ký số · Chờ chủ trọ ký" : "Chưa ký")}</span>
        </div>
        <div class="contract-paper mb-3">
          <div class="contract-paper__header text-center mb-3">
            <h4 style="margin:0;font-size:1rem;text-transform:uppercase;letter-spacing:0.5px">Cộng hòa Xã hội Chủ nghĩa Việt Nam</h4>
            <p class="t-xs t-muted mb-2">Độc lập – Tự do – Hạnh phúc</p>
            <div style="width:120px;height:1.5px;background:var(--c-neutral-400);margin:0 auto 12px auto"></div>
            <h3 style="font-size:1.15rem;font-weight:700;margin:0 0 4px 0;color:var(--c-accent-900)">HỢP ĐỒNG THUÊ PHÒNG TRỌ ĐIỆN TỬ</h3>
            <p class="t-xs t-muted mb-0">Mã hợp đồng: <strong>#${esc(displayContractCode)}</strong></p>
          </div>
          <div class="grid grid-2 mb-3" style="gap:12px">
            <div class="party-box">
              <span class="party-title">BÊN CHO THUÊ (BÊN A)</span>
              <div>Họ tên: <strong>${esc(hd.hoTenChuTro || "--")}</strong></div>
              <div>Số điện thoại: <strong>${esc(hd.soDienThoaiChuTro || "--")}</strong></div>
              <div>Email: <strong>${esc(hd.emailChuTro || "--")}</strong></div>
              <div>Địa chỉ: <strong>${esc(hd.diaChiPhong || "--")}</strong></div>
            </div>
            <div class="party-box">
              <span class="party-title">BÊN THUÊ (BÊN B)</span>
              <div>Họ tên: <strong>${esc(hd.hoTenKhaiBao || user.hoTen || "--")}</strong></div>
              <div>Số CCCD: <strong>${esc(hd.soCCCD || "--")}</strong></div>
              <div>Số điện thoại: <strong>${esc(hd.soDienThoaiSinhVien || user.soDienThoai || "--")}</strong></div>
              <div>Hộ khẩu thường trú: <strong>${esc(hd.hoKhauThuongTru || "--")}</strong></div>
            </div>
          </div>
          <div class="stack" style="gap:8px;font-size:var(--fs-sm);line-height:1.6">
            <p><strong>Điều 1. Đối tượng thuê:</strong> Bên A đồng ý cho Bên B thuê phòng trọ <strong>${esc(hd.tieuDePhong)}</strong> (Mã phòng: <strong>${esc(displayRoomCode)}</strong>${hd.dienTich > 0 ? ` · Diện tích: <strong>${hd.dienTich} m²</strong>` : ""}), địa chỉ tại: <em>${esc(hd.diaChiPhong || "--")}</em>. Thời hạn thuê từ ngày <strong>${fmtDateVN(hd.ngayBatDau)}</strong> đến ngày <strong>${fmtDateVN(hd.ngayKetThuc)}</strong>.</p>
            <p><strong>Điều 2. Giá thuê &amp; Đặt cọc:</strong> Giá tiền thuê phòng: <strong>${fmtVND(hd.giaThueThang)}/tháng</strong> (thanh toán định kỳ vào <strong>ngày ${String(hd.ngayDongTienHangThang || 5).padStart(2, "0")} hàng tháng</strong>). Tiền đặt cọc bảo đảm hợp đồng: <strong>${fmtVND(hd.tienDatCoc)}</strong>.</p>
            <p><strong>Điều 3. Chi phí dịch vụ &amp; Tiện ích:</strong> Tiền điện: <strong>${fmtVND(hd.donGiaDienThoaThuan || 3500)}/kWh</strong>; Tiền nước: <strong>${fmtVND(hd.donGiaNuocThoaThuan || 15000)}/m³</strong>; Internet: <strong>${hd.phiInternetThang > 0 ? fmtVND(hd.phiInternetThang) + "/tháng" : "Miễn phí"}</strong>; Dịch vụ chung: <strong>${hd.phiDichVuThang > 0 ? fmtVND(hd.phiDichVuThang) + "/tháng" : "Đã bao gồm"}</strong>.</p>
            <p><strong>Điều 4. Quyền &amp; Nghĩa vụ:</strong> Bên B cam kết giữ gìn vệ sinh, tuân thủ an ninh trật tự, giờ giấc (${esc(hd.quyDinhGioGiac || "Tự do ra vào 24/7")}) và PCCC chung.</p>
            <p class="mb-0"><strong>Điều 5. Hiệu lực hợp đồng:</strong> Hợp đồng có giá trị cam kết điện tử giữa hai bên kể từ thời điểm Đại diện Bên A (Chủ trọ) ký xác nhận trên hệ thống.</p>
          </div>
        </div>
        <div class="grid grid-2 pt-2" style="border-top:1px dashed var(--c-border);gap:12px;text-align:center">
          <div>
            <span class="t-xs t-muted" style="display:block">CHỮ KÝ SỐ BÊN A (CHỦ TRỌ)</span>
            <strong style="display:block;margin:4px 0">${esc(hd.hoTenChuTro || "Chủ trọ")}</strong>
            <span class="badge ${hd.chuTroDaKy ? "badge-available" : "badge-pending"}">${hd.chuTroDaKy ? "Đã ký xác nhận điện tử" : "Chờ chủ trọ ký xác nhận"}</span>
          </div>
          <div>
            <span class="t-xs t-muted" style="display:block">CHỮ KÝ SỐ BÊN B (NGƯỜI THUÊ)</span>
            <strong style="display:block;margin:4px 0">${esc(hd.hoTenKhaiBao || user.hoTen || "Người thuê")}</strong>
            <span class="badge ${hd.daKySo ? "badge-available" : "badge-pending"}">${hd.daKySo ? "Đã ký số điện tử" : "Chưa ký"}</span>
          </div>
        </div>
      </div>

      <div class="card card-inset p-4">
        <div class="row-between mb-2">
          <strong class="t-small"><i data-lucide="clipboard-check" class="i-sm"></i>3. Biên bản bàn giao phòng &amp; Chỉ số điện nước ban đầu</strong>
          <span class="badge ${bb.sinhVienDaKyXacNhan ? (bb.chuTroDaKyXacNhan ? "badge-available" : "badge-pending") : "badge-neutral"}">
            ${bb.sinhVienDaKyXacNhan ? (bb.chuTroDaKyXacNhan ? "Đã xác nhận 2 bên" : "Đã tạo · Chờ chủ trọ ký") : "Chưa xác nhận"}
          </span>
        </div>
        <div class="grid grid-2 mb-3" style="gap:10px">
          <div class="card p-2 text-center" style="background:#fff">
            <span class="t-xs t-muted">Chỉ số Điện ban đầu</span>
            <strong class="h3 mb-0" style="display:block">${bb.chiSoDienBanDau ?? 0} kWh</strong>
          </div>
          <div class="card p-2 text-center" style="background:#fff">
            <span class="t-xs t-muted">Chỉ số Nước ban đầu</span>
            <strong class="h3 mb-0" style="display:block">${bb.chiSoNuocBanDau ?? 0} m³</strong>
          </div>
        </div>
        ${Array.isArray(bbChecklist) && bbChecklist.length ? `
          <div class="grid grid-2 mb-3" style="gap:6px">
            ${bbChecklist.map(it => `
              <div class="card p-2 t-xs row-between" style="background:#fff">
                <span><strong>${esc(it.ten || "")}</strong>${it.tinhTrang ? ` — <span class="t-muted">${esc(it.tinhTrang)}</span>` : ""}</span>
                <span class="badge ${it.dat !== false ? "badge-available" : "badge-pending"}">${it.dat !== false ? "Đạt" : "Lưu ý"}</span>
              </div>
            `).join("")}
          </div>
        ` : ""}
        <p class="t-xs t-muted mb-2">Ghi chú hiện trạng: <em>${esc(bb.ghiChuHienTrang || "Không có ghi chú thêm.")}</em></p>
        ${Array.isArray(bbPhotos) && bbPhotos.length ? `
          <div class="grid grid-3" style="gap:8px">
            ${bbPhotos.map(raw => {
              const u = img(raw);
              return `<img src="${esc(u)}" alt="Ảnh bàn giao" style="width:100%;height:110px;object-fit:cover;border-radius:4px;cursor:pointer" onclick="window.open('${esc(u)}','_blank')">`;
            }).join("")}
          </div>
        ` : `<div class="t-xs t-muted">Chưa có hình ảnh bàn giao đính kèm.</div>`}
      </div>
      ${hd.bienBanThanhLy ? (() => {
        const tl = hd.bienBanThanhLy;
        const elecUsed = Math.max(0, Number(tl.chiSoDienCuoi || 0) - Number(tl.chiSoDienBanDau || 0));
        const waterUsed = Math.max(0, Number(tl.chiSoNuocCuoi || 0) - Number(tl.chiSoNuocBanDau || 0));
        return `
          <div class="card p-4" style="background:#FAF8F5;border:1.5px solid var(--c-accent-200)">
            <div class="row-between mb-3" style="flex-wrap:wrap;gap:8px">
              <strong class="t-small"><i data-lucide="receipt" class="i-sm"></i>4. Biên bản thanh lý hợp đồng &amp; Đối soát hoàn trả tiền cọc</strong>
              <span class="badge badge-available">Đã hoàn tất thanh lý (${fmtDateVN(tl.ngayThanhLy)})</span>
            </div>
            <div class="grid grid-2 mb-3" style="gap:10px;font-size:var(--fs-sm)">
              <div class="card p-3" style="background:#fff">
                <span class="t-xs t-muted" style="display:block">Chốt công tơ Điện cuối kỳ</span>
                <strong>${tl.chiSoDienBanDau ?? 0} → ${tl.chiSoDienCuoi ?? 0} kWh</strong> (${elecUsed} kWh)
                <div class="t-xs t-muted mt-1">Thành tiền: <strong style="color:var(--c-text)">${fmtVND(tl.tienDienPhatSinh || 0)}</strong></div>
              </div>
              <div class="card p-3" style="background:#fff">
                <span class="t-xs t-muted" style="display:block">Chốt đồng hồ Nước cuối kỳ</span>
                <strong>${tl.chiSoNuocBanDau ?? 0} → ${tl.chiSoNuocCuoi ?? 0} m³</strong> (${waterUsed} m³)
                <div class="t-xs t-muted mt-1">Thành tiền: <strong style="color:var(--c-text)">${fmtVND(tl.tienNuocPhatSinh || 0)}</strong></div>
              </div>
            </div>
            <div class="grid grid-2 mb-3" style="gap:8px;font-size:var(--fs-sm)">
              <div>Tiền đặt cọc ban đầu: <strong>${fmtVND(tl.tienDatCocBanDau ?? hd.tienDatCoc ?? 0)}</strong></div>
              <div>Khấu trừ khác: <strong>${fmtVND(tl.phiKhauTruKhac || 0)}</strong> ${tl.lyDoKhauTru ? `(${esc(tl.lyDoKhauTru)})` : ""}</div>
              <div style="grid-column:1/-1;padding-top:6px;border-top:1px dashed var(--c-border)">
                Số tiền cọc hoàn trả người thuê: <strong style="color:var(--c-success);font-size:16px">${fmtVND(tl.tienCocHoanLai || 0)}</strong>
                ${Number(tl.soTienSinhVienCanDongThem || 0) > 0 ? `<span class="t-xs" style="color:var(--c-error);margin-left:8px">(Cần thanh toán thêm: ${fmtVND(tl.soTienSinhVienCanDongThem)})</span>` : ""}
              </div>
              ${tl.soTaiKhoanHoanCoc ? `<div style="grid-column:1/-1" class="t-xs t-muted">Tài khoản nhận cọc: <strong>${esc(tl.tenNganHangHoanCoc || "")} — ${esc(tl.soTaiKhoanHoanCoc)} (${esc(tl.tenChuTaiKhoanHoanCoc || "")})</strong></div>` : ""}
            </div>
            ${tl.ghiChuThanhLy ? `<p class="t-xs t-muted mb-0">Ghi chú thanh lý của Chủ trọ: <em>${esc(tl.ghiChuThanhLy)}</em></p>` : ""}
          </div>
        `;
      })() : (hd.coYeuCauTraPhong && hd.yeuCauTraPhong ? `
        <div class="card p-4" style="background:#FFFBEB;border:1.5px solid #FCD34D">
          <div class="row-between mb-2">
            <strong class="t-small" style="color:#92400E"><i data-lucide="door-open" class="i-sm"></i>Yêu cầu trả phòng đang chờ Chủ trọ kiểm tra &amp; thanh lý</strong>
            <span class="badge badge-pending">Dự kiến trả: ${fmtDateVN(hd.yeuCauTraPhong.ngayTraPhongDuKien)}</span>
          </div>
          <div class="t-xs" style="color:#78350F">
            Lý do: <strong>${esc(hd.yeuCauTraPhong.lyDoTraPhong || "--")}</strong>
            ${hd.yeuCauTraPhong.soTaiKhoanNhanCoc ? ` · Nhận hoàn cọc qua: <strong>${esc(hd.yeuCauTraPhong.tenNganHang || "")} - ${esc(hd.yeuCauTraPhong.soTaiKhoanNhanCoc)} (${esc(hd.yeuCauTraPhong.tenChuTaiKhoan || "")})</strong>` : ""}
          </div>
        </div>
      ` : "")}
    `;

    bodyEl.querySelectorAll("[data-copy-val]").forEach(btn => {
      btn.onclick = (e) => {
        e.stopPropagation();
        const val = btn.dataset.copyVal;
        const label = btn.dataset.copyLabel || "mã";
        if (val) {
          navigator.clipboard.writeText(val).then(() => {
            toast({ type: "success", title: `Đã sao chép ${label}!`, msg: val });
          }).catch(() => {
            prompt("Sao chép mã:", val);
          });
        }
      };
    });

    dlg.showModal();
    refreshIcons();
  }

  function bindStudentDashboard(dash, appointments = []) {
    currentDash = dash;
    currentAppointments = Array.isArray(appointments) ? appointments : [];

    const wrapActive = $("#active-tenancy-wrapper");
    const procBanner = $("#procedures-banner");
    const procFlow = $("#procedures-flow");
    const procCompletedBanner = $("#procedures-completed-banner");
    const todoList = $("#student-todo-list");
    const boardList = $("#student-board-list");

    const user = window.TSV_API ? TSV_API.getCurrentUser() : null;
    if (user && $("#student-welcome-title")) {
      $("#student-welcome-title").textContent = `Xin chào, ${user.hoTen || "Sinh viên"}!`;
    }

    // Luôn cập nhật Kho lưu trữ hợp đồng
    renderStudentContractArchive(dash?.danhSachHopDongLuuTru || []);

    if (dash && dash.coHopDongHienTai && dash.hopDongHienTai) {
      const hd = dash.hopDongHienTai;
      if (user && !hd.soDienThoaiSinhVien) hd.soDienThoaiSinhVien = user.soDienThoai;

      if (procBanner) procBanner.style.display = "none";
      if (procFlow) procFlow.style.display = "block";

      if ($("#lbl-report-landlord-name")) {
        $("#lbl-report-landlord-name").textContent = `(${hd.hoTenChuTro || "Chủ trọ"})`;
      }

      const step1Done = Boolean(hd.soCCCD);
      const step2Done = Boolean(hd.daKySo);
      const step3Done = Boolean(hd.bienBanBanGiao?.sinhVienDaKyXacNhan);
      const stepsDoneCount = (step1Done ? 1 : 0) + (step2Done ? 1 : 0) + (step3Done ? 1 : 0);
      const studentDone3Steps = step1Done && step2Done && step3Done;
      const bothSigned = Boolean(studentDone3Steps && hd.chuTroDaKy && (hd.bienBanBanGiao?.chuTroDaKyXacNhan || hd.trangThai === "DaKy"));
      const pPct = Math.round((stepsDoneCount / 3) * 100);

      if ($("#student-welcome-sub")) {
        if (bothSigned) {
          $("#student-welcome-sub").innerHTML = `Đang thuê chính thức <strong>${esc(hd.tieuDePhong || "Phòng trọ")}</strong> (${esc(hd.diaChiPhong || "")}).`;
        } else if (studentDone3Steps) {
          $("#student-welcome-sub").innerHTML = `Đã tạo hồ sơ thuê <strong>${esc(hd.tieuDePhong || "Phòng trọ")}</strong> — <strong>Đang chờ Chủ trọ ký xác nhận</strong>.`;
        } else {
          $("#student-welcome-sub").innerHTML = `Đang hoàn thiện hồ sơ hợp đồng phòng <strong>${esc(hd.tieuDePhong || "Phòng trọ")}</strong> (${stepsDoneCount}/3 biểu mẫu).`;
        }
      }

      // Banner trạng thái sau khi tạo xong 3 bước
      if (procCompletedBanner) {
        if (bothSigned) {
          procCompletedBanner.style.display = "block";
          procCompletedBanner.innerHTML = `
            <div class="card p-5" style="background:#ECFDF5;border:1.5px solid #6EE7B7">
              <div class="row-between" style="flex-wrap:wrap;gap:14px;align-items:center">
                <div class="row" style="gap:12px;align-items:center">
                  <span class="icon-tile" style="background:#D1FAE5;color:#059669"><i data-lucide="shield-check"></i></span>
                  <div>
                    <strong style="color:#065F46;font-size:15px;display:block">Hợp đồng đã được Chủ trọ ký xác nhận — Chính thức có hiệu lực!</strong>
                    <span class="t-xs" style="color:#047857">Toàn bộ 3 biểu mẫu (CT01, Hợp đồng điện tử, Biên bản bàn giao) đã được lưu trữ an toàn. Bạn có thể xem lại hoặc in ra giấy bất cứ lúc nào.</span>
                  </div>
                </div>
                <div class="row" style="gap:8px;flex-wrap:wrap">
                  <button type="button" class="btn btn-secondary btn-sm" data-open-current-dossier="1"><i data-lucide="eye"></i>Xem lại hồ sơ đã tạo</button>
                  <button type="button" class="btn btn-primary btn-sm" data-print-current-dossier="1"><i data-lucide="printer"></i>In hợp đồng / Biên bản</button>
                </div>
              </div>
            </div>
          `;
        } else if (studentDone3Steps) {
          procCompletedBanner.style.display = "block";
          procCompletedBanner.innerHTML = `
            <div class="card p-5" style="background:#FFFBEB;border:1.5px solid #FCD34D">
              <div class="row-between" style="flex-wrap:wrap;gap:14px;align-items:center">
                <div class="row" style="gap:12px;align-items:center">
                  <span class="icon-tile is-accent"><i data-lucide="clock"></i></span>
                  <div>
                    <strong style="color:#92400E;font-size:15px;display:block">Đã tạo &amp; Lưu trọn bộ hồ sơ hợp đồng (3/3) — Đang chờ Chủ trọ ký xác nhận</strong>
                    <span class="t-xs" style="color:#B45309">Hồ sơ của bạn đã được chuyển sang trang Quản lý Hợp đồng của Chủ trọ (${esc(hd.hoTenChuTro || "Chủ trọ")}) để kiểm tra và ký xác nhận điện tử.</span>
                  </div>
                </div>
                <div class="row" style="gap:8px;flex-wrap:wrap">
                  <button type="button" class="btn btn-secondary btn-sm" data-open-current-dossier="1"><i data-lucide="eye"></i>Xem lại hồ sơ đã tạo</button>
                  <button type="button" class="btn btn-primary btn-sm" data-print-current-dossier="1"><i data-lucide="printer"></i>In ra giấy (Trống chữ ký)</button>
                </div>
              </div>
            </div>
          `;
        } else {
          procCompletedBanner.style.display = "none";
          procCompletedBanner.innerHTML = "";
        }
      }

      const rentStr = fmtVND(hd.giaThueThang || 0);
      const depStr = fmtVND(hd.tienDatCoc || 0);
      const startStr = fmtDateVN(hd.ngayBatDau);
      const endStr = fmtDateVN(hd.ngayKetThuc);
      const payDayStr = `Ngày ${String(hd.ngayDongTienHangThang || 5).padStart(2, "0")} hàng tháng`;

      let tenancyBadgeClass = "badge-pending";
      let tenancyBadgeIcon = "clock";
      let tenancyBadgeLabel = `Đang điền hồ sơ hợp đồng (${stepsDoneCount}/3)`;
      let progressTextColor = "var(--c-accent-700)";
      let progressTextLabel = `Đã hoàn thành ${stepsDoneCount}/3 biểu mẫu (${pPct}%)`;
      let progressBarBg = "var(--c-accent)";

      if (bothSigned) {
        tenancyBadgeClass = "badge-available";
        tenancyBadgeIcon = "check-circle";
        tenancyBadgeLabel = "Hợp đồng chính thức hiệu lực (Đã ký 2 bên)";
        progressTextColor = "var(--c-success)";
        progressTextLabel = "Hợp đồng đã có đầy đủ chữ ký 2 bên và chính thức có hiệu lực";
        progressBarBg = "var(--c-success)";
      } else if (studentDone3Steps) {
        tenancyBadgeClass = "badge-pending";
        tenancyBadgeIcon = "clock";
        tenancyBadgeLabel = "Đã tạo hồ sơ (3/3) · Chờ chủ trọ ký xác nhận";
        progressTextColor = "var(--c-accent-700)";
        progressTextLabel = "Bạn đã lưu đủ 3 biểu mẫu — Đang chờ chủ trọ ký xác nhận";
        progressBarBg = "var(--c-accent)";
      }

      if (wrapActive) {
        wrapActive.innerHTML = `
          <div class="card p-6 mb-6" style="border-left:5px solid ${bothSigned ? "var(--c-success)" : "var(--c-accent)"};background:linear-gradient(180deg,#FFFFFF,#FCFAF5)">
            <div class="row-between mb-4" style="flex-wrap:wrap;gap:10px">
              <div class="row" style="gap:10px">
                <span class="icon-tile is-accent"><i data-lucide="home"></i></span>
                <div>
                  <div class="row" style="gap:8px;flex-wrap:wrap">
                    <h2 class="h3 mb-0">${esc(hd.tieuDePhong || "Phòng trọ")} — ${esc(hd.hoTenChuTro || "Chủ trọ")}</h2>
                    <span class="badge ${tenancyBadgeClass}" id="badge-tenancy-status">
                      <i data-lucide="${tenancyBadgeIcon}" class="i-sm"></i>
                      ${tenancyBadgeLabel}
                    </span>
                  </div>
                  <p class="t-muted t-xs mt-1 mb-0">Mã hợp đồng: <strong>#${esc(hd.maHopDong || hd.id)}</strong> · ${esc(hd.diaChiPhong || "")}</p>
                </div>
              </div>
              <div class="row" style="gap:8px;flex-wrap:wrap">
                <button type="button" class="btn btn-primary btn-sm" id="btn-quick-direct-chat">
                  <i data-lucide="message-circle"></i>Nhắn tin Chủ trọ
                </button>
                <span class="badge badge-neutral" style="font-size:12px;padding:4px 10px;gap:6px;border:1px solid var(--c-border)"><i data-lucide="phone" class="i-xs"></i>SĐT Chủ trọ: <strong>${esc(hd.soDienThoaiChuTro || "Chưa cập nhật")}</strong></span>
              </div>
            </div>

            <div class="mb-4">
              <div class="row-between t-xs mb-1">
                <span>Tiến độ hồ sơ hợp đồng &amp; nhận phòng:</span>
                <strong id="tenancy-progress-text" class="t-strong" style="color:${progressTextColor}">${progressTextLabel}</strong>
              </div>
              <div class="progress" style="height:8px"><span id="tenancy-progress-bar" style="width:${studentDone3Steps ? 100 : pPct}%;background:${progressBarBg}"></span></div>
            </div>

            <div class="facts mb-4">
              <div class="fact">
                <span>Giá thuê hàng tháng</span>
                <strong>${esc(rentStr)}</strong>
              </div>
              <div class="fact">
                <span>Tiền cọc giữ phòng</span>
                <strong style="color:var(--c-success)">${esc(depStr)}</strong>
              </div>
              <div class="fact">
                <span>Kỳ hạn hợp đồng</span>
                <strong>${startStr} – ${endStr}</strong>
              </div>
              <div class="fact">
                <span>Kỳ đóng tiền định kỳ</span>
                <strong style="color:var(--c-accent-700)">${esc(payDayStr)}</strong>
              </div>
            </div>

            ${hd.thongTinGiaHan?.laHopDongGiaHan ? `
              <div class="card p-3 mb-4" style="background:#EFF6FF;border:1.5px solid #93C5FD;color:#1E40AF;font-size:13px">
                <i data-lucide="repeat" class="i-sm"></i>
                <strong>Hợp đồng gia hạn (Lần ${Number(hd.thongTinGiaHan.lanGiaHanThu || 1)}):</strong> Kế thừa thông tin từ <strong>#${esc(hd.thongTinGiaHan.maHopDongGoc || "")}</strong>. Vui lòng kiểm tra thời hạn, giá thuê và ký xác nhận lại để hợp đồng có hiệu lực.
              </div>
            ` : ""}

            ${(hd.coYeuCauGiaHan && hd.yeuCauGiaHan) ? `
              <div class="card p-4 mb-4" style="background:#EEF2FF;border:1.5px solid #A5B4FC">
                <div class="row-between" style="flex-wrap:wrap;gap:12px;align-items:center">
                  <div class="row" style="gap:10px;align-items:flex-start">
                    <span class="icon-tile is-primary"><i data-lucide="calendar-plus"></i></span>
                    <div>
                      <strong style="color:#3730A3;display:block">Bạn đã gửi yêu cầu gia hạn hợp đồng — Đang chờ Chủ trọ duyệt</strong>
                      <div class="t-xs mt-1" style="color:#312E81">
                        Ngày kết thúc đề xuất: <strong>${fmtDateVN(hd.yeuCauGiaHan.ngayKetThucDeXuat)}</strong>
                        ${hd.yeuCauGiaHan.soThangGiaHan ? ` (${hd.yeuCauGiaHan.soThangGiaHan} tháng)` : ""}
                        ${hd.yeuCauGiaHan.ghiChuSinhVien ? ` · Ghi chú: <strong>${esc(hd.yeuCauGiaHan.ghiChuSinhVien)}</strong>` : ""}
                      </div>
                    </div>
                  </div>
                  <button type="button" class="btn btn-ghost btn-sm t-error" id="btn-cancel-renew-request" style="color:var(--c-error)">
                    <i data-lucide="undo-2"></i>Rút lại yêu cầu gia hạn
                  </button>
                </div>
              </div>
            ` : (hd.yeuCauGiaHan?.trangThaiXuLy === "TuChoi" ? `
              <div class="card p-3 mb-4" style="background:#FEF2F2;border:1px solid #FECACA;color:#991B1B;font-size:13px">
                <i data-lucide="x-circle" class="i-sm"></i>
                <strong>Yêu cầu gia hạn trước đó đã bị từ chối:</strong> ${esc(hd.yeuCauGiaHan.phanHoiChuTro || "Chủ trọ chưa đồng ý gia hạn.")}
              </div>
            ` : "")}

            ${(hd.coYeuCauTraPhong && hd.yeuCauTraPhong) ? `
              <div class="card p-4 mb-4" style="background:#FFFBEB;border:1.5px solid #FCD34D">
                <div class="row-between" style="flex-wrap:wrap;gap:12px;align-items:center">
                  <div class="row" style="gap:10px;align-items:flex-start">
                    <span class="icon-tile is-accent"><i data-lucide="door-open"></i></span>
                    <div>
                      <strong style="color:#92400E;display:block">Bạn đã gửi yêu cầu trả phòng — Chờ Chủ trọ kiểm tra &amp; hoàn trả tiền cọc</strong>
                      <div class="t-xs mt-1" style="color:#78350F">
                        Ngày dự kiến bàn giao trả phòng: <strong>${fmtDateVN(hd.yeuCauTraPhong.ngayTraPhongDuKien)}</strong>
                        · Lý do: <strong>${esc(hd.yeuCauTraPhong.lyDoTraPhong || "--")}</strong>
                        ${hd.yeuCauTraPhong.soTaiKhoanNhanCoc ? `<br>Tài khoản nhận hoàn cọc: <strong>${esc(hd.yeuCauTraPhong.tenNganHang || "")} — STK ${esc(hd.yeuCauTraPhong.soTaiKhoanNhanCoc)} (${esc(hd.yeuCauTraPhong.tenChuTaiKhoan || "")})</strong>` : ""}
                      </div>
                    </div>
                  </div>
                  <div class="row" style="gap:8px;flex-wrap:wrap">
                    <button type="button" class="btn btn-secondary btn-sm" id="btn-quick-return-room">
                      <i data-lucide="file-pen"></i>Sửa thông tin trả phòng
                    </button>
                    <button type="button" class="btn btn-ghost btn-sm t-error" id="btn-cancel-return-request" style="color:var(--c-error)">
                      <i data-lucide="undo-2"></i>Rút lại yêu cầu
                    </button>
                  </div>
                </div>
              </div>
            ` : ""}

            <div class="row-wrap" style="gap:8px">
              ${!studentDone3Steps ? `
                <button type="button" class="btn btn-accent btn-sm" id="btn-quick-goto-handover">
                  <i data-lucide="file-pen"></i>Tiếp tục điền hồ sơ hợp đồng (${stepsDoneCount}/3)
                </button>
              ` : `
                <button type="button" class="btn btn-primary btn-sm" data-open-current-dossier="1">
                  <i data-lucide="eye"></i>Xem lại &amp; In hồ sơ hợp đồng
                </button>
              `}
              <button type="button" class="btn btn-secondary btn-sm" id="btn-quick-archive-contracts">
                <i data-lucide="archive"></i>Kho lưu trữ hợp đồng
              </button>
              <button type="button" class="btn btn-secondary btn-sm" id="btn-quick-report-tab">
                <i data-lucide="wrench"></i>Báo sự cố &amp; Nhắn tin
              </button>
              ${(bothSigned && !hd.coYeuCauTraPhong && !hd.coYeuCauGiaHan) ? `
                <button type="button" class="btn btn-accent btn-sm" id="btn-quick-renew-room">
                  <i data-lucide="calendar-plus"></i>Yêu cầu gia hạn
                </button>
              ` : ""}
              ${(bothSigned && !hd.coYeuCauTraPhong) ? `
                <button type="button" class="btn btn-ghost btn-sm t-error" id="btn-quick-return-room" style="color:var(--c-error)">
                  <i data-lucide="log-out"></i>Yêu cầu trả phòng
                </button>
              ` : ""}
            </div>
          </div>
        `;
      }

      if ($("#stat-proc-step")) $("#stat-proc-step").textContent = `${stepsDoneCount} / 3`;
      if ($("#stat-proc-desc")) {
        $("#stat-proc-desc").textContent = bothSigned
          ? "Đã ký đủ 2 bên"
          : (studentDone3Steps ? "Chờ chủ trọ ký xác nhận" : "Đang điền biểu mẫu");
      }

      // Cập nhật trạng thái Step 1 (CT01)
      if ($("#badge-ct01-status")) {
        $("#badge-ct01-status").className = step1Done ? "badge badge-available" : "badge badge-pending";
        $("#badge-ct01-status").innerHTML = step1Done
          ? `<i data-lucide="check-circle" class="i-sm"></i>Đã lưu hồ sơ CT01`
          : `<i data-lucide="clock" class="i-sm"></i>Chờ hoàn tất khai báo`;
      }

      if ($("#reg-name")) $("#reg-name").value = hd.hoTenKhaiBao || user?.hoTen || "";
      if ($("#reg-cccd")) $("#reg-cccd").value = hd.soCCCD || "";
      if ($("#reg-dob")) {
        $("#reg-dob").value = hd.ngaySinh ? toInputDate(hd.ngaySinh) : "";
      }
      if ($("#reg-gender") && hd.gioiTinh) $("#reg-gender").value = hd.gioiTinh;
      if ($("#reg-hokhau")) $("#reg-hokhau").value = hd.hoKhauThuongTru || "";
      if ($("#reg-school")) $("#reg-school").value = hd.tenTruong || "";
      if ($("#reg-class")) $("#reg-class").value = hd.lopKhoa || "";
      if ($("#reg-mssv")) $("#reg-mssv").value = hd.maSoSinhVien || "";
      if ($("#reg-parent-name")) $("#reg-parent-name").value = hd.nguoiLienHeKhanCap || hd.hoTenNguoiLienHeKhanCap || "";
      if ($("#reg-parent-phone")) $("#reg-parent-phone").value = hd.sdtPhuHuynh || hd.sdtNguoiLienHeKhanCap || "";

      cccdFrontUrl = hd.anhCccdMatTruocUrl || "";
      cccdBackUrl = hd.anhCccdMatSauUrl || "";
      studentCardUrl = hd.anhTheSinhVienUrl || "";
      setPreviewImage("#preview-cccd-front", "#badge-cccd-front", cccdFrontUrl, "id-card", "CCCD Mặt trước");
      setPreviewImage("#preview-cccd-back", "#badge-cccd-back", cccdBackUrl, "id-card", "CCCD Mặt sau");
      setPreviewImage("#preview-student-card", "#badge-student-card", studentCardUrl, "graduation-cap", "Thẻ Sinh viên");

      // Cập nhật trạng thái Step 2 (Hợp đồng điện tử)
      if (step2Done) pendingContractSignConfirmed = false;
      if ($("#badge-contract-status")) {
        $("#badge-contract-status").className = step2Done
          ? (hd.chuTroDaKy ? "badge badge-available" : "badge badge-accent")
          : "badge badge-pending";
        $("#badge-contract-status").innerHTML = step2Done
          ? (hd.chuTroDaKy
            ? `<i data-lucide="shield-check" class="i-sm"></i>Đã ký đủ 2 bên`
            : `<i data-lucide="check-circle" class="i-sm"></i>Đã ký &amp; Lưu · Chờ chủ trọ ký`)
          : `<i data-lucide="clock" class="i-sm"></i>Chờ xác nhận ký &amp; lưu`;
      }
      // Banner bảo chứng Blockchain
      const bcBanner = $("#student-blockchain-cert-banner");
      if (bcBanner) {
        if (hd.daNiemPhongBlockchain) {
          bcBanner.style.display = "block";
          const resolvedPdf = hd.duongDanFilePdf ? ((window.TSV && TSV.img) ? TSV.img(hd.duongDanFilePdf) : hd.duongDanFilePdf) : "";
          const txShort = hd.blockchainTxHash ? `${hd.blockchainTxHash.substring(0, 10)}...${hd.blockchainTxHash.substring(hd.blockchainTxHash.length - 8)}` : "";
          bcBanner.innerHTML = `
            <div class="card card-inset p-3 mb-3" style="background:#f0fdf4;border:1.5px solid #86efac;border-radius:12px">
              <div class="row-between" style="display:flex;justify-content:space-between;align-items:flex-start;flex-wrap:wrap;gap:10px">
                <div class="row" style="gap:10px;align-items:center">
                  <div class="icon-tile is-accent" style="width:40px;height:40px;border-radius:10px;background:#dcfce7;color:#16a34a">
                    <i data-lucide="shield-check" style="width:24px;height:24px"></i>
                  </div>
                  <div>
                    <div class="row" style="gap:6px;align-items:center">
                      <strong style="color:#15803d;font-size:14px">Hợp đồng đã được Chứng thực điện tử &amp; Niêm phong bảo mật</strong>
                      <span class="badge badge-success" style="font-size:10.5px">Đã xác thực số</span>
                    </div>
                    <span class="t-xs t-muted" style="display:block;margin-top:2px">
                      Mã kiểm tra tính toàn vẹn: <code style="word-break:break-all;color:#0284c7;font-weight:700">${esc(hd.blockchainDataHash || '--')}</code>
                    </span>
                    ${hd.blockchainTxHash ? `
                      <span class="t-xs t-muted" style="display:block">
                        Mã số biên nhận: <code style="color:#16a34a">${esc(txShort)}</code> ${hd.blockchainBlockNumber ? `(Số lưu trữ: #${hd.blockchainBlockNumber})` : ""}
                      </span>
                    ` : ""}
                  </div>
                </div>
                <div class="row" style="gap:8px;align-items:center;flex-wrap:wrap">
                  ${resolvedPdf ? `
                    <a href="${resolvedPdf}" target="_blank" rel="noopener noreferrer" class="btn btn-secondary btn-sm">
                      <i data-lucide="file-down" class="i-xs"></i>Xem tệp PDF gốc
                    </a>
                  ` : ""}
                  <a href="verify-contract.html?hash=${encodeURIComponent(hd.blockchainDataHash || hd.blockchainTxHash || '')}" target="_blank" class="btn btn-primary btn-sm">
                    <i data-lucide="check-circle" class="i-xs"></i>Kiểm tra tính nguyên vẹn
                  </a>
                </div>
              </div>
            </div>
          `;
        } else {
          bcBanner.style.display = "none";
          bcBanner.innerHTML = "";
        }
      }
      renderContractPaper(hd, user);

      // Cập nhật trạng thái Step 3 (Biên bản bàn giao)
      const isCt01Locked = Boolean((step2Done && step3Done) || bothSigned || hd.trangThai !== "ChoKy");
      const formCt01 = $("#form-resident-profile");
      if (formCt01) {
        $$("input, select, textarea, button[type='submit']", formCt01).forEach(el => {
          el.disabled = isCt01Locked;
        });
      }

      const bb = hd.bienBanBanGiao || {};
      const isHandoverLocked = Boolean(step3Done || bothSigned || hd.trangThai !== "ChoKy");
      if ($("#input-elec")) {
        $("#input-elec").value = bb.chiSoDienBanDau ?? 0;
        $("#input-elec").disabled = isHandoverLocked;
      }
      if ($("#input-water")) {
        $("#input-water").value = bb.chiSoNuocBanDau ?? 0;
        $("#input-water").disabled = isHandoverLocked;
      }
      if ($("#handover-notes")) {
        $("#handover-notes").value = bb.ghiChuHienTrang || "";
        $("#handover-notes").disabled = isHandoverLocked;
      }
      if ($("#dropzone-handover")) {
        $("#dropzone-handover").style.display = isHandoverLocked ? "none" : "block";
      }

      handoverPhotoUrls = [];
      if (bb.hinhAnhBanGiaoJson) {
        try {
          const parsedPhotos = typeof bb.hinhAnhBanGiaoJson === "string" ? JSON.parse(bb.hinhAnhBanGiaoJson) : bb.hinhAnhBanGiaoJson;
          if (Array.isArray(parsedPhotos)) handoverPhotoUrls = parsedPhotos.slice();
        } catch {}
      }
      renderHandoverPhotos(isHandoverLocked);
      renderHandoverChecklist(bb.danhSachThietBiJson, isHandoverLocked);

      const btnHandover = $("#btn-confirm-handover");
      if (step3Done) {
        if ($("#badge-handover-state")) {
          $("#badge-handover-state").className = bothSigned ? "badge badge-available" : "badge badge-pending";
          $("#badge-handover-state").innerHTML = bothSigned
            ? `<i data-lucide="check-circle" class="i-sm"></i>Đã ký hoàn tất 2 bên`
            : `<i data-lucide="clock" class="i-sm"></i>Đã lưu biên bản · Chờ chủ trọ ký xác nhận`;
        }
        if (btnHandover) {
          btnHandover.disabled = true;
          btnHandover.innerHTML = bothSigned
            ? `<i data-lucide="check-circle"></i>Hồ sơ đã được Chủ trọ ký xác nhận`
            : `<i data-lucide="lock"></i>Đã ký xác nhận bàn giao (Chờ chủ trọ ký duyệt)`;
          btnHandover.className = bothSigned ? "btn btn-success btn-lg" : "btn btn-secondary btn-lg";
        }
      } else {
        if ($("#badge-handover-state")) {
          $("#badge-handover-state").className = "badge badge-pending";
          $("#badge-handover-state").innerHTML = `<i data-lucide="clock" class="i-sm"></i>Chờ kiểm tra &amp; lưu`;
        }
        if (btnHandover) {
          btnHandover.disabled = false;
          btnHandover.innerHTML = `<i data-lucide="check-circle-2"></i>Lưu toàn bộ hồ sơ &amp; Gửi chủ trọ ký xác nhận`;
          btnHandover.className = "btn btn-accent btn-lg";
        }
      }

      // Cập nhật Stepper chính xác theo dữ liệu thực tế
      const s1 = $("#stepper-item-ct01"), n1 = $("#stepper-num-ct01");
      const s2 = $("#stepper-item-contract"), n2 = $("#stepper-num-contract");
      const s3 = $("#stepper-item-handover"), n3 = $("#stepper-num-handover");

      if (s1) s1.className = step1Done ? "stepper-nav__item is-done" : "stepper-nav__item is-active";
      if (n1) n1.innerHTML = step1Done ? `<i data-lucide="check" class="i-sm"></i>` : "1";

      if (s2) s2.className = step2Done ? "stepper-nav__item is-done" : (step1Done ? "stepper-nav__item is-active" : "stepper-nav__item");
      if (n2) n2.innerHTML = step2Done ? `<i data-lucide="check" class="i-sm"></i>` : "2";

      if (s3) s3.className = step3Done ? "stepper-nav__item is-done" : (step1Done && step2Done ? "stepper-nav__item is-active" : "stepper-nav__item");
      if (n3) n3.innerHTML = step3Done ? `<i data-lucide="check" class="i-sm"></i>` : "3";

      if ($("#badge-tab-proc")) {
        const rem = 3 - stepsDoneCount;
        $("#badge-tab-proc").textContent = rem;
        $("#badge-tab-proc").style.display = rem > 0 ? "inline-block" : "none";
      }

      // Render Việc cần làm & Bảng tin xóm trọ từ dữ liệu thật của API
      if (todoList) {
        const apiTodos = dash.danhSachViecCanLam || [];
        if (apiTodos.length > 0) {
          todoList.innerHTML = apiTodos.map(td => `
            <li class="p-3 card card-flat row-between mb-2" style="border-left:3px solid ${td.loaiUuTien === "warning" ? "var(--c-warning)" : "var(--c-accent)"}">
              <div>
                <strong>${esc(td.tieuDe)}</strong>
                <p class="t-xs t-muted mb-0">${esc(td.moTa || "")}</p>
              </div>
              <button type="button" class="btn btn-primary btn-sm" data-todo-tab="${esc(td.tabTarget || "procedures")}">Thực hiện</button>
            </li>
          `).join("");
        } else {
          todoList.innerHTML = `<li class="p-4 text-center t-muted"><i data-lucide="check-check" class="i-md mb-1"></i><br>${bothSigned ? "Hồ sơ hợp đồng của bạn đã hoàn tất đầy đủ." : "Bạn đã hoàn tất phần kê khai, đang chờ chủ trọ ký xác nhận."}</li>`;
        }
      }

      if (boardList) {
        const notices = dash.bangTinXomTro || [];
        if (notices.length > 0) {
          boardList.innerHTML = notices.map(tb => {
            let priorityBadge = "";
            if (tb.mucDoUuTien === "KhanCap") {
              priorityBadge = '<span class="badge" style="background:#fee2e2;color:#b91c1c;font-size:0.7rem;padding:1px 6px">Khẩn cấp</span>';
            } else if (tb.mucDoUuTien === "QuanTrong") {
              priorityBadge = '<span class="badge" style="background:#fef3c7;color:#b45309;font-size:0.7rem;padding:1px 6px">Quan trọng</span>';
            }

            const pinnedBadge = tb.ghimDauTrang ? '<span class="badge badge-accent" style="font-size:0.7rem;padding:1px 6px"><i data-lucide="pin" style="width:10px;height:10px"></i> Ghim</span>' : '';
            const scopeBadge = tb.tenPhong || tb.maPhong ? `<span class="badge badge-secondary" style="font-size:0.7rem;padding:1px 6px">Phòng ${esc(tb.maPhong || tb.tenPhong)}</span>` : '';
            const imgUrl = tb.hinhAnh ? (window.TSV?.img ? TSV.img(tb.hinhAnh) : tb.hinhAnh) : '';
            const imgHtml = imgUrl ? `<div class="mt-2"><img src="${esc(imgUrl)}" alt="Ảnh thông báo" style="max-height:100px;border-radius:var(--r-sm, 6px);object-fit:cover;cursor:pointer" onclick="window.location.href='student-notices.html'"></div>` : '';

            return `
              <li class="p-3 card card-flat mb-2" style="${tb.ghimDauTrang ? 'border-left:3px solid var(--c-accent)' : ''}">
                <div class="row-between mb-1" style="flex-wrap:wrap;gap:4px">
                  <div class="row" style="gap:4px;align-items:center;flex-wrap:wrap">
                    ${pinnedBadge}
                    ${priorityBadge}
                    ${scopeBadge}
                    <strong>${esc(tb.tieuDe)}</strong>
                  </div>
                  <span class="t-xs t-muted">${tb.ngayDang ? fmtDateVN(tb.ngayDang, "") : ""}</span>
                </div>
                <p class="t-xs t-muted mb-0" style="white-space:pre-line">${esc(tb.noiDung || "")}</p>
                ${imgHtml}
              </li>
            `;
          }).join("");
        } else {
          boardList.innerHTML = `<li class="p-4 text-center t-muted"><i data-lucide="bell-off" class="i-md mb-1"></i><br>Chưa có thông báo mới từ ban quản lý dãy trọ.</li>`;
        }
      }

    } else {
      // CHƯA CÓ HỢP ĐỒNG ĐANG HIỆU LỰC
      if (procFlow) procFlow.style.display = "none";
      if (procBanner) procBanner.style.display = "block";

      // TrangThaiLienHe enum: Moi = 1, DangXuLy = 2, DaPhanHoi = 3, DaDong = 4
      const confirmedApp = currentAppointments.find(y => {
        const st = String(y.trangThai ?? "").toLowerCase();
        const isClosed = st === "4" || st.includes("dadong") || st.includes("dong");
        const isConfirmed = Boolean(y.chuTroDaXacNhanLich) || st === "3" || st.includes("daphanhoi");
        return !isClosed && isConfirmed;
      });

      if (confirmedApp) {
        if ($("#student-welcome-sub")) {
          $("#student-welcome-sub").innerHTML = `Chủ trọ đã xác nhận lịch hẹn phòng <strong>${esc(confirmedApp.tieuDePhong || "Phòng trọ")}</strong>! Sau khi gặp trực tiếp và thỏa thuận, hãy bấm <strong>Tiến hành tạo hợp đồng</strong>.`;
        }

        if (wrapActive) {
          wrapActive.innerHTML = `
            <div class="card p-6 mb-6" style="border-left:5px solid var(--c-accent);background:linear-gradient(180deg,#FFFFFF,#FCFAF5)">
              <div class="row-between mb-3" style="flex-wrap:wrap;gap:12px">
                <div class="row" style="gap:12px;align-items:center">
                  <span class="icon-tile is-accent"><i data-lucide="file-signature"></i></span>
                  <div>
                    <div class="row" style="gap:8px;align-items:center;flex-wrap:wrap">
                      <h2 class="h3 mb-0">${esc(confirmedApp.tieuDePhong || "Phòng trọ đã hẹn xem")}</h2>
                      <span class="badge badge-available"><i data-lucide="check-circle" class="i-sm"></i>Chủ trọ đã xác nhận lịch hẹn</span>
                    </div>
                    <p class="t-muted t-xs mt-1 mb-0">Chủ trọ: <strong>${esc(confirmedApp.hoTenChuTro || "Chủ trọ")}</strong> · SĐT: <strong>${esc(confirmedApp.soDienThoaiChuTro || "Chưa cập nhật")}</strong> · ${esc(confirmedApp.diaChiChiTiet || "")}</p>
                  </div>
                </div>
                <button type="button" class="btn btn-primary btn-lg" data-book-room-id="${esc(confirmedApp.phongTroId)}" data-book-inq-id="${esc(confirmedApp.id)}">
                  <i data-lucide="file-signature"></i>Tiến hành tạo hợp đồng (3 biểu mẫu)
                </button>
              </div>
              <div class="alert alert-info mb-0">
                <i data-lucide="info"></i>
                <div>
                  <div class="alert-title">Hướng dẫn quy trình sau khi Chủ trọ xác nhận lịch hẹn:</div>
                  <p class="mb-0">Sau khi bạn đến xem phòng thực tế và thỏa thuận trực tiếp với Chủ trọ, hãy nhấn <strong>"Tiến hành tạo hợp đồng (3 biểu mẫu)"</strong> để kê khai Tờ khai tạm trú CT01, ký Hợp đồng điện tử và lập Biên bản bàn giao phòng.</p>
                </div>
              </div>
            </div>
          `;
        }

        if (procBanner) {
          procBanner.innerHTML = `
            <div class="card p-8 text-center state" style="background:linear-gradient(180deg,#FFFFFF,#FAF8F5)">
              <div class="state__icon" style="color:var(--c-accent);background:rgba(217,119,6,0.1)"><i data-lucide="file-signature"></i></div>
              <h2 class="h2 mb-2">Bắt đầu tạo hồ sơ hợp đồng thuê phòng</h2>
              <p class="t-muted mb-4" style="max-width:600px;margin:0 auto 20px auto">
                Chủ trọ <strong>${esc(confirmedApp.hoTenChuTro || "Chủ trọ")}</strong> đã xác nhận lịch hẹn xem phòng <strong>${esc(confirmedApp.tieuDePhong || "Phòng trọ")}</strong>.<br>
                Sau khi hai bên gặp mặt thỏa thuận trực tiếp, hãy bấm nút dưới đây để tạo bộ 3 biểu mẫu hợp đồng và gửi Chủ trọ ký xác nhận.
              </p>
              <div class="row-center" style="gap:12px;flex-wrap:wrap">
                <button type="button" class="btn btn-primary btn-lg" data-book-room-id="${esc(confirmedApp.phongTroId)}" data-book-inq-id="${esc(confirmedApp.id)}">
                  <i data-lucide="file-signature"></i>Tiến hành tạo hợp đồng ngay
                </button>
                <button type="button" class="btn btn-secondary btn-lg" data-todo-tab="inquiries">
                  <i data-lucide="calendar"></i>Xem lại lịch hẹn
                </button>
              </div>
            </div>
          `;
        }

        if (todoList) {
          todoList.innerHTML = `
            <li class="p-3 card card-flat row-between" style="border-left:3px solid var(--c-accent)">
              <div>
                <strong>Gặp chủ trọ &amp; Tạo hợp đồng: ${esc(confirmedApp.tieuDePhong || "")}</strong>
                <p class="t-xs t-muted mb-0">Chủ trọ đã xác nhận lịch hẹn. Bấm để khởi tạo 3 biểu mẫu hợp đồng sau khi thỏa thuận.</p>
              </div>
              <button type="button" class="btn btn-primary btn-sm" data-book-room-id="${esc(confirmedApp.phongTroId)}" data-book-inq-id="${esc(confirmedApp.id)}">Tạo hợp đồng</button>
            </li>
          `;
        }
      } else {
        if ($("#student-welcome-sub")) {
          $("#student-welcome-sub").textContent = "Hiện tại bạn chưa có hợp đồng thuê phòng nào đang hiệu lực. Hãy tìm phòng và đặt lịch hẹn xem phòng!";
        }
        if (wrapActive) {
          const latestEnded = (dash?.danhSachHopDongLuuTru || []).find(x => x.trangThai === "DaChamDut");
          const endedBannerHtml = latestEnded ? `
            <div class="card p-4 mb-4" style="background:#ECFDF5;border:1.5px solid #6EE7B7">
              <div class="row-between" style="flex-wrap:wrap;gap:12px;align-items:center">
                <div class="row" style="gap:10px;align-items:center">
                  <span class="icon-tile" style="background:#D1FAE5;color:#059669"><i data-lucide="receipt"></i></span>
                  <div>
                    <strong style="color:#065F46;display:block">Đã hoàn tất trả phòng &amp; thanh lý hợp đồng #${esc(latestEnded.maHopDong || latestEnded.id)}</strong>
                    <span class="t-xs" style="color:#047857">
                      Phòng: <strong>${esc(latestEnded.tieuDePhong || latestEnded.phongTroId)}</strong>
                      ${latestEnded.bienBanThanhLy ? ` · Tiền cọc hoàn lại: <strong>${fmtVND(latestEnded.bienBanThanhLy.tienCocHoanLai || 0)}</strong>` : ""}
                      · Toàn bộ hợp đồng &amp; biên bản thanh lý đã được lưu trong Kho lưu trữ.
                    </span>
                  </div>
                </div>
                <div class="row" style="gap:8px;flex-wrap:wrap">
                  <button type="button" class="btn btn-secondary btn-sm" data-view-sv-hd="${esc(latestEnded.id)}">
                    <i data-lucide="eye"></i>Xem biên bản thanh lý
                  </button>
                  <button type="button" class="btn btn-primary btn-sm" data-print-sv-liquidation="${esc(latestEnded.id)}">
                    <i data-lucide="printer"></i>In biên bản thanh lý
                  </button>
                </div>
              </div>
            </div>
          ` : "";

          wrapActive.innerHTML = `
            ${endedBannerHtml}
            <div class="card p-6 mb-6 text-center state" style="background:var(--c-surface)">
              <div class="state__icon"><i data-lucide="home"></i></div>
              <h3>Bạn chưa có phòng trọ đang thuê</h3>
              <p class="t-muted">Hiện tại bạn chưa có hợp đồng thuê phòng nào đang hiệu lực. Hãy tìm phòng phù hợp, đặt lịch hẹn để chủ trọ xác nhận, gặp mặt thỏa thuận và tiến hành ký hợp đồng!</p>
              <div class="row-center mt-3" style="gap:10px;flex-wrap:wrap">
                <a href="rooms.html" class="btn btn-primary"><i data-lucide="search"></i>Tìm phòng &amp; Đặt lịch hẹn</a>
                ${(dash?.danhSachHopDongLuuTru?.length > 0) ? `<button type="button" class="btn btn-secondary" id="btn-quick-archive-contracts"><i data-lucide="archive"></i>Xem hợp đồng đã lưu trữ (${dash.danhSachHopDongLuuTru.length})</button>` : ""}
              </div>
            </div>
          `;
        }

        if (procBanner) {
          procBanner.innerHTML = `
            <div class="card p-8 text-center state">
              <div class="state__icon"><i data-lucide="file-question"></i></div>
              <h3>Chưa có hồ sơ nhận phòng đang thực hiện</h3>
              <p class="t-muted">Quy trình 3 biểu mẫu (1. Tờ khai tạm trú CT01, 2. Hợp đồng điện tử, 3. Biên bản bàn giao phòng) sẽ mở ngay sau khi Chủ trọ xác nhận lịch hẹn của bạn và hai bên thống nhất tạo hợp đồng.</p>
              <div class="row-center mt-3"><a href="rooms.html" class="btn btn-primary"><i data-lucide="search"></i>Xem danh sách phòng trọ</a></div>
            </div>
          `;
        }

        if (todoList) {
          todoList.innerHTML = `<li class="p-4 text-center t-muted"><i data-lucide="check-check" class="i-md mb-1"></i><br>Bạn không có đầu việc nào cần làm lúc này.</li>`;
        }
      }

      if (boardList) {
        boardList.innerHTML = `<li class="p-4 text-center t-muted"><i data-lucide="bell-off" class="i-md mb-1"></i><br>Chưa có thông báo nào từ xóm trọ.</li>`;
      }

      if ($("#stat-proc-step")) $("#stat-proc-step").textContent = "0 / 3";
      if ($("#stat-proc-desc")) $("#stat-proc-desc").textContent = "Chưa có hợp đồng";
      if ($("#badge-tab-proc")) {
        $("#badge-tab-proc").textContent = confirmedApp ? "1" : "0";
        $("#badge-tab-proc").style.display = confirmedApp ? "inline-block" : "none";
      }
    }

    // Cập nhật các thẻ thống kê đúng theo CSDL thực tế
    if (dash && dash.thongKe) {
      if ($("#stat-rep-count")) $("#stat-rep-count").textContent = `${dash.thongKe.soPhanAnhDangXuLy || 0} phiếu`;
      if ($("#stat-rep-desc")) $("#stat-rep-desc").textContent = `${dash.thongKe.soPhanAnhDaGiaiQuyet || 0} phiếu đã giải quyết`;
      if ($("#stat-app-count")) $("#stat-app-count").textContent = `${dash.thongKe.soLichHenSapToi || 0} lịch`;
      if ($("#stat-fav-count")) $("#stat-fav-count").textContent = `${dash.thongKe.soPhongDaLuu || 0}`;
    }

    loadStudentAppointments();
    loadStudentReports();
    refreshIcons();
  }

  window.confirmAppointment = async function (id) {
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        await TSV_API.SinhVien.xacNhanLichHen(id);
        toast({
          type: "success",
          title: "Đã xác nhận tham dự lịch hẹn!",
          msg: "Sau khi gặp trực tiếp chủ trọ và thỏa thuận, bạn có thể bấm Tiến hành tạo hợp đồng."
        });
        await refreshDashboardState();
      }
    } catch (err) {
      toast({ type: "error", title: "Lỗi xác nhận lịch hẹn", msg: err.message || "Vui lòng thử lại" });
    }
  };

  async function loadStudentAppointments() {
    const appBody = $("#student-appointments-body");
    if (!appBody) return;
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const inqRes = await TSV_API.SinhVien.getLichHen();
        const list = inqRes?.duLieu || inqRes?.DuLieu || (Array.isArray(inqRes) ? inqRes : []);
        currentAppointments = list;

        const activeCount = Array.isArray(list)
          ? list.filter(y => {
              const st = String(y.trangThai ?? "").toLowerCase();
              return st !== "4" && !st.includes("dadong") && !st.includes("dong");
            }).length
          : 0;

        const badgeTab = $("#badge-tab-inq");
        if (badgeTab) {
          badgeTab.textContent = activeCount;
          badgeTab.style.display = activeCount > 0 ? "inline-block" : "none";
        }
        if ($("#stat-app-count")) $("#stat-app-count").textContent = `${activeCount} lịch`;

        if (Array.isArray(list) && list.length > 0) {
          const hasActiveContract = Boolean(currentDash?.coHopDongHienTai);

          appBody.innerHTML = list.map(y => {
            const st = String(y.trangThai ?? "").toLowerCase();
            const isClosed = st === "4" || st.includes("dadong") || st.includes("dong");
            const isLandlordConfirmed = Boolean(y.chuTroDaXacNhanLich) || st === "3" || st.includes("daphanhoi");

            let badgeHtml = "";
            let actionHtml = "";

            if (isClosed) {
              badgeHtml = `<span class="badge badge-neutral"><i data-lucide="archive" class="i-sm"></i>Đã đóng / Hoàn tất</span>`;
              actionHtml = `
                <button type="button" class="btn btn-ghost btn-sm text-error" data-delete-app="${esc(y.id)}" title="Xóa lịch hẹn">
                  <i data-lucide="trash-2"></i>Xóa
                </button>
              `;
            } else if (isLandlordConfirmed) {
              badgeHtml = `<span class="badge badge-available"><i data-lucide="check-circle" class="i-sm"></i>Chủ trọ đã xác nhận</span>`;
              actionHtml = `
                <div class="row" style="gap:6px;justify-content:flex-end;flex-wrap:wrap">
                  ${!hasActiveContract ? `
                    <button type="button" class="btn btn-primary btn-sm" data-book-room-id="${esc(y.phongTroId)}" data-book-inq-id="${esc(y.id)}">
                      <i data-lucide="file-signature"></i>Tiến hành tạo hợp đồng
                    </button>
                  ` : `
                    <button type="button" class="btn btn-secondary btn-sm" data-todo-tab="procedures">
                      <i data-lucide="file-check-2"></i>Xem hồ sơ hợp đồng
                    </button>
                  `}
                  <button type="button" class="btn btn-ghost btn-sm text-error" data-cancel-app="${esc(y.id)}">
                    <i data-lucide="calendar-x"></i>Hủy hẹn
                  </button>
                </div>
              `;
            } else {
              badgeHtml = `<span class="badge badge-pending"><i data-lucide="clock" class="i-sm"></i>Chờ chủ trọ xác nhận</span>`;
              actionHtml = `
                <div class="row" style="gap:6px;justify-content:flex-end">
                  <button type="button" class="btn btn-ghost btn-sm text-error" data-cancel-app="${esc(y.id)}">
                    <i data-lucide="calendar-x"></i>Hủy hẹn
                  </button>
                </div>
              `;
            }

            return `
              <tr>
                <td>
                  <div class="cell-room">
                    <img src="${img(y.hinhAnhPhong || 1)}" alt="" style="width:50px;height:40px;object-fit:cover;border-radius:4px">
                    <div>
                      <code class="code">${esc(y.id || "LH")}</code>
                      <strong class="t-truncate" style="display:block;max-width:240px">
                        <a href="room-detail.html?id=${encodeURIComponent(y.phongTroId)}">${esc(y.tieuDePhong || "Phòng trọ")}</a>
                      </strong>
                      <span class="t-xs t-muted">${esc(y.diaChiChiTiet || "")}</span>
                    </div>
                  </div>
                </td>
                <td><strong>${esc(y.hoTenChuTro || "Chủ trọ")}</strong></td>
                <td><strong class="t-strong t-small">${esc(y.soDienThoaiChuTro || "Chưa cập nhật")}</strong></td>
                <td>
                  <strong>${esc(y.khungGioLienHe || "Linh hoạt")}</strong>
                  ${y.ngayDuKienDonVao ? `<div class="t-xs t-muted">Dự kiến dọn vào: <strong>${fmtDateVN(y.ngayDuKienDonVao)}</strong></div>` : ""}
                </td>
                <td>${badgeHtml}</td>
                <td style="text-align:right">${actionHtml}</td>
              </tr>
            `;
          }).join("");

          bindCancelAppointmentButtons();
          refreshIcons();
          return;
        }
      }
    } catch (e) {
      console.warn("Lỗi tải lịch hẹn xem phòng:", e);
    }

    if ($("#badge-tab-inq")) {
      $("#badge-tab-inq").textContent = "0";
      $("#badge-tab-inq").style.display = "none";
    }

    appBody.innerHTML = `
      <tr>
        <td colspan="6" class="p-6 text-center t-muted">
          <div class="state">
            <div class="state__icon"><i data-lucide="calendar-x"></i></div>
            <h3>Chưa có lịch hẹn xem phòng nào</h3>
            <p>Bạn chưa gửi yêu cầu liên hệ hoặc lịch hẹn xem phòng trọ nào.</p>
            <div class="row-center mt-3"><a href="rooms.html" class="btn btn-primary btn-sm"><i data-lucide="search"></i>Tìm phòng &amp; Hẹn xem ngay</a></div>
          </div>
        </td>
      </tr>
    `;
    refreshIcons();
  }

  function bindCancelAppointmentButtons() {
    $$("[data-cancel-app]").forEach(btn => {
      btn.onclick = async () => {
        const ok = await confirm({
          title: "Hủy lịch hẹn xem phòng này?",
          message: "Hệ thống sẽ chuyển lịch hẹn sang trạng thái Đã hủy và thông báo cho chủ trọ.",
          confirmText: "Hủy lịch hẹn",
          cancelText: "Giữ lịch hẹn",
          tone: "danger"
        });
        if (ok) {
          try {
            if (window.TSV_API && TSV_API.isAuthenticated()) {
              await TSV_API.SinhVien.huyLichHen(btn.dataset.cancelApp);
            }
            toast({ type: "success", title: "Đã hủy lịch hẹn xem phòng!" });
            await refreshDashboardState();
          } catch (err) {
            toast({ type: "error", title: "Lỗi hủy lịch hẹn", msg: err.message });
          }
        }
      };
    });

    $$("[data-delete-app]").forEach(btn => {
      btn.onclick = async () => {
        const ok = await confirm({
          title: "Xóa thông tin lịch hẹn đã đóng?",
          message: "Bạn có chắc chắn muốn xóa lịch hẹn này khỏi danh sách?",
          confirmText: "Xóa vĩnh viễn",
          cancelText: "Hủy bỏ",
          tone: "danger"
        });
        if (ok) {
          try {
            if (window.TSV_API && TSV_API.isAuthenticated()) {
              await TSV_API.SinhVien.xoaLichHen(btn.dataset.deleteApp);
            }
            toast({ type: "success", title: "Đã xóa lịch hẹn thành công!" });
            await refreshDashboardState();
          } catch (err) {
            toast({ type: "error", title: "Lỗi xóa lịch hẹn", msg: err.message });
          }
        }
      };
    });
  }

  // ==================== MESSENGER-STYLE PHẢN ÁNH & NHẮN TIN TRỰC TIẾP ====================
  function isTicketResolved(t) {
    const st = String(t?.trangThai || "");
    return st === "DaGiaiQuyet" || st === "DaXuLy" || st === "DaDong" || st === "3";
  }

  function formatChatTime(val) {
    if (!val) return "";
    const d = new Date(val);
    if (isNaN(d.getTime())) return "";
    const now = new Date();
    const sameDay = d.getFullYear() === now.getFullYear() && d.getMonth() === now.getMonth() && d.getDate() === now.getDate();
    const hm = d.toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" });
    if (sameDay) return hm;
    return `${hm} · ${String(d.getDate()).padStart(2, "0")}/${String(d.getMonth() + 1).padStart(2, "0")}`;
  }

  function formatSvCountdown(targetDate, soGiayConLai) {
    if (typeof soGiayConLai === "number" && !isNaN(soGiayConLai)) {
      if (soGiayConLai <= 0) return "00:00:00 (Hết hạn 24h)";
      const h = Math.floor(soGiayConLai / 3600);
      const m = Math.floor((soGiayConLai % 3600) / 60);
      const s = Math.floor(soGiayConLai % 60);
      return `${h} giờ ${m < 10 ? "0" + m : m} phút ${s < 10 ? "0" + s : s} giây`;
    }
    if (!targetDate) return "";
    let sStr = String(targetDate).trim();
    if (!sStr.endsWith("Z") && !sStr.includes("+")) sStr += "Z";
    const diff = new Date(sStr).getTime() - Date.now();
    if (diff <= 0) return "00:00:00 (Hết hạn 24h)";
    const h = Math.floor(diff / (1000 * 60 * 60));
    const m = Math.floor((diff % (1000 * 60 * 60)) / (1000 * 60));
    const s = Math.floor((diff % (1000 * 60)) / 1000);
    return `${h} giờ ${m < 10 ? "0" + m : m} phút ${s < 10 ? "0" + s : s} giây`;
  }

  function initialsFromName(name) {
    const parts = String(name || "CT").trim().split(/\s+/).filter(Boolean);
    if (parts.length === 0) return "CT";
    if (parts.length === 1) return parts[0].substring(0, 2).toUpperCase();
    return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
  }

  function getFilteredTickets(list, filter) {
    if (filter === "processing") return list.filter(t => !isTicketResolved(t));
    if (filter === "resolved") return list.filter(t => isTicketResolved(t));
    return list;
  }

  function buildChatMessagesHtml(t) {
    const isDirectChannel = String(t.phanLoai || "").includes("Trao đổi trực tiếp") || String(t.maPhieu || "").startsWith("TN-");
    const attachImg = t.anhDinhKemUrl ? img(t.anhDinhKemUrl) : "";
    const createdTime = formatChatTime(t.createdAt);

    let html = "";
    if (isDirectChannel) {
      html += `
        <div class="tsv-msg tsv-msg--system">
          <div class="tsv-msg__bubble">
            Kênh nhắn tin trực tiếp với Chủ trọ ${esc(t.hoTenChuTro || currentDash?.hopDongHienTai?.hoTenChuTro || "")} (${esc(t.tieuDePhong || t.phongTroId || "")})
          </div>
        </div>
      `;
    } else {
      html += `
        <div class="tsv-msg tsv-msg--mine">
          <div class="tsv-msg__body">
            <div class="tsv-msg__bubble">
              <strong style="display:block;margin-bottom:3px">📋 ${esc(t.tieuDe || "Phản ánh sự cố")}</strong>
              <div>${esc(t.moTa || "")}</div>
              ${attachImg ? `<img src="${esc(attachImg)}" class="tsv-msg__img" alt="Ảnh hiện trường" onclick="window.open('${esc(attachImg)}','_blank')">` : ""}
            </div>
            <div class="tsv-msg__meta">Bạn đã gửi phản ánh · ${esc(createdTime)}</div>
          </div>
        </div>
      `;
    }

    const comments = Array.isArray(t.danhSachBinhLuan) ? t.danhSachBinhLuan : [];
    if (comments.length === 0 && !isDirectChannel) {
      html += `
        <div class="tsv-msg tsv-msg--system">
          <div class="tsv-msg__bubble">
            Đã kết nối kênh chat trực tiếp — Bạn có thể nhắn thêm chi tiết hoặc gửi ảnh cho ${t.noiTiepNhan && String(t.noiTiepNhan).includes("Quản trị") ? "Ban Quản trị" : "Chủ trọ"} ngay bên dưới.
          </div>
        </div>
      `;
    }

    comments.forEach(b => {
      const content = String(b.noiDung || "");
      const photo = b.anhDinhKemUrl ? img(b.anhDinhKemUrl) : "";
      const timeStr = formatChatTime(b.createdAt);
      if (content.startsWith("[Hệ thống]")) {
        html += `
          <div class="tsv-msg tsv-msg--system">
            <div class="tsv-msg__bubble">${esc(content.replace(/^\[Hệ thống\]\s*/i, ""))} · ${esc(timeStr)}</div>
          </div>
        `;
        return;
      }

      const isMine = b.vaiTroNguoiGui === "SinhVien";
      const roleLabel = b.vaiTroNguoiGui === "ChuTro" ? "Chủ trọ" : (b.vaiTroNguoiGui === "QuanTriVien" || b.vaiTroNguoiGui === "Admin" ? "Quản trị viên" : "");
      const displayText = content === "📷 Đã gửi một hình ảnh" && photo ? "" : content;

      if (isMine) {
        html += `
          <div class="tsv-msg tsv-msg--mine">
            <div class="tsv-msg__body">
              <div class="tsv-msg__bubble">
                ${displayText ? `<div>${esc(displayText)}</div>` : ""}
                ${photo ? `<img src="${esc(photo)}" class="tsv-msg__img" alt="Ảnh đính kèm" onclick="window.open('${esc(photo)}','_blank')">` : ""}
              </div>
              <div class="tsv-msg__meta">${esc(timeStr)}</div>
            </div>
          </div>
        `;
      } else {
        html += `
          <div class="tsv-msg tsv-msg--theirs">
            <span class="avatar avatar-sm is-accent">${esc(initialsFromName(b.hoTenNguoiGui || "CT"))}</span>
            <div class="tsv-msg__body">
              <div class="tsv-msg__bubble">
                <div class="t-xs" style="font-weight:700;color:var(--c-accent-800);margin-bottom:2px">
                  ${esc(b.hoTenNguoiGui || "Chủ trọ")}${roleLabel ? ` · ${esc(roleLabel)}` : ""}
                </div>
                ${displayText ? `<div>${esc(displayText)}</div>` : ""}
                ${photo ? `<img src="${esc(photo)}" class="tsv-msg__img" alt="Ảnh đính kèm" onclick="window.open('${esc(photo)}','_blank')">` : ""}
              </div>
              <div class="tsv-msg__meta">${esc(timeStr)}</div>
            </div>
          </div>
        `;
      }
    });

    return html;
  }

  function renderStudentChatThreads() {
    const reportsCont = $("#reports-container");
    if (!reportsCont) return;

    const filtered = getFilteredTickets(studentTickets, activeReportFilter);
    if (!filtered.length) {
      reportsCont.innerHTML = `
        <div class="p-6 text-center state">
          <div class="state__icon" style="width:44px;height:44px;margin:0 auto 8px auto"><i data-lucide="message-square-plus"></i></div>
          <strong class="t-small" style="display:block;margin-bottom:4px">Chưa có cuộc trò chuyện nào</strong>
          <p class="t-xs t-muted mb-3">Bấm "Nhắn tin trực tiếp Chủ trọ" hoặc "Tạo phản ánh sự cố mới" để bắt đầu trao đổi.</p>
        </div>
      `;
      refreshIcons();
      return;
    }

    reportsCont.innerHTML = filtered.map(t => {
      const resolved = isTicketResolved(t);
      const isActive = t.id === selectedTicketId;
      const isToAdmin = String(t.noiTiepNhan || "").includes("Quản trị") || t.noiTiepNhan === "BanQuanTri";
      const partnerName = isToAdmin
        ? "Ban Quản trị Hệ thống"
        : (t.hoTenChuTro || currentDash?.hopDongHienTai?.hoTenChuTro || "Chủ trọ");
      const code = t.maPhieu || ("PA-" + String(t.id || "").substring(0, 6));
      const comments = Array.isArray(t.danhSachBinhLuan) ? t.danhSachBinhLuan : [];
      const lastComment = comments.length > 0 ? comments[comments.length - 1] : null;
      const previewPrefix = lastComment
        ? (lastComment.vaiTroNguoiGui === "SinhVien" ? "Bạn: " : `${lastComment.hoTenNguoiGui || "Chủ trọ"}: `)
        : "";
      const previewBody = lastComment ? (lastComment.noiDung || "📷 Hình ảnh") : (t.moTa || t.tieuDe || "");
      const lastTime = formatChatTime(lastComment?.createdAt || t.updatedAt || t.createdAt);
      const isUrgent = t.mucDo === "NghiemTrong" || t.mucDo === "KhanCap" || String(t.mucDo || "").includes("Khẩn");

      return `
        <div class="tsv-chat-thread ${isActive ? "is-active" : ""}" data-select-ticket="${esc(t.id)}">
          <div class="tsv-chat-thread__avatar ${isToAdmin ? "" : "is-landlord"}">
            ${esc(isToAdmin ? "QT" : initialsFromName(partnerName))}
            <span class="tsv-online-dot"></span>
          </div>
          <div class="tsv-chat-thread__body">
            <div class="tsv-chat-thread__top">
              <span class="tsv-chat-thread__name">${esc(partnerName)}</span>
              <span class="tsv-chat-thread__time">${esc(lastTime)}</span>
            </div>
            <div class="t-xs t-strong t-truncate" style="color:var(--c-text)">${esc(t.tieuDe || "Trao đổi trực tiếp")}</div>
            <div class="tsv-chat-thread__sub">${esc(previewPrefix + previewBody)}</div>
            <div class="tsv-chat-thread__tags">
              <span class="badge badge-neutral" style="font-size:10px;padding:1px 6px">#${esc(code)}</span>
              ${isUrgent && !resolved ? `<span class="badge badge-error" style="font-size:10px;padding:1px 6px">Khẩn cấp</span>` : ""}
              <span class="badge ${resolved ? "badge-available" : "badge-pending"}" style="font-size:10px;padding:1px 6px">
                ${resolved ? "Đã xong" : (t.trangThai === "DangXuLy" ? "Đang trao đổi" : "Mới gửi")}
              </span>
            </div>
          </div>
        </div>
      `;
    }).join("");

    $$("[data-select-ticket]", reportsCont).forEach(el => {
      el.onclick = () => {
        selectedTicketId = el.dataset.selectTicket;
        svRenderedChatSignature = "";
        $("#sv-messenger-box")?.classList.add("is-thread-open");
        renderStudentChatThreads();
        renderStudentChatMain(false);
      };
    });

    refreshIcons();
  }

  function renderStudentChatMain(silent = false) {
    const mainEl = $("#sv-chat-main");
    if (!mainEl) return;

    const ticket = studentTickets.find(x => x.id === selectedTicketId);
    if (!ticket) {
      svRenderedChatSignature = "";
      mainEl.innerHTML = `
        <div class="state" style="margin:auto;padding:32px">
          <div class="state__icon"><i data-lucide="messages-square"></i></div>
          <h3>Nhắn tin trực tiếp với Chủ trọ</h3>
          <p class="t-muted" style="max-width:420px;margin:0 auto 14px auto">
            Khi gửi phản ánh bất cập hoặc bấm <strong>"Nhắn tin trực tiếp Chủ trọ"</strong>, cửa sổ chat trực tiếp sẽ hiển thị ngay tại đây để hai bên trao đổi nhanh chóng.
          </p>
          ${currentDash?.coHopDongHienTai ? `
            <div class="row-center" style="gap:10px;flex-wrap:wrap">
              <button type="button" class="btn btn-primary btn-sm" id="btn-empty-start-chat">
                <i data-lucide="message-circle"></i>Mở chat với Chủ trọ ngay
              </button>
              <button type="button" class="btn btn-secondary btn-sm" id="btn-empty-new-report">
                <i data-lucide="plus-circle"></i>Gửi phản ánh sự cố
              </button>
            </div>
          ` : ""}
        </div>
      `;
      if ($("#btn-empty-start-chat")) $("#btn-empty-start-chat").onclick = () => openDirectChatWithLandlord();
      if ($("#btn-empty-new-report")) $("#btn-empty-new-report").onclick = () => $("#btn-create-report")?.click();
      refreshIcons();
      return;
    }

    const comments = Array.isArray(ticket.danhSachBinhLuan) ? ticket.danhSachBinhLuan : [];
    const lastCommentId = comments.length ? comments[comments.length - 1].id : "";
    const sig = `${ticket.id}|${ticket.trangThai}|${comments.length}|${lastCommentId}|${svChatPhotoUrl}`;

    // Nếu đang cập nhật ngầm mà không có tin nhắn/trạng thái mới thì giữ nguyên khung nhập liệu
    if (silent && sig === svRenderedChatSignature) {
      return;
    }

    // Nếu người dùng đang gõ chữ mà có tin nhắn mới tới -> chỉ cập nhật luồng tin nhắn (#sv-chat-stream) để không mất chữ đang gõ!
    const existingInput = $("#sv-chat-input");
    const isTypingNow = silent && existingInput && (document.activeElement === existingInput || existingInput.value.trim().length > 0);
    if (isTypingNow && $("#sv-chat-stream") && svRenderedChatSignature.startsWith(ticket.id + "|")) {
      svRenderedChatSignature = sig;
      const streamEl = $("#sv-chat-stream");
      streamEl.innerHTML = buildChatMessagesHtml(ticket);
      streamEl.scrollTop = streamEl.scrollHeight;
      return;
    }

    const preservedDraft = existingInput && svRenderedChatSignature.startsWith(ticket.id + "|") ? existingInput.value : "";
    svRenderedChatSignature = sig;

    const resolved = isTicketResolved(ticket);
    const isLiquidated = !!ticket.thoiGianTuDongXoa;
    const isToAdmin = String(ticket.noiTiepNhan || "").includes("Quản trị") || ticket.noiTiepNhan === "BanQuanTri";
    const partnerName = isToAdmin
      ? "Ban Quản trị Hệ thống"
      : (ticket.hoTenChuTro || currentDash?.hopDongHienTai?.hoTenChuTro || "Chủ trọ");
    const partnerPhone = isToAdmin
      ? ""
      : (ticket.soDienThoaiChuTro || currentDash?.hopDongHienTai?.soDienThoaiChuTro || "");
    const code = ticket.maPhieu || ("PA-" + String(ticket.id || "").substring(0, 6));
    const isDirectChannel = String(ticket.phanLoai || "").includes("Trao đổi trực tiếp") || String(ticket.maPhieu || "").startsWith("TN-");
    const attachImg = ticket.anhDinhKemUrl ? img(ticket.anhDinhKemUrl) : "";

    const quickReplies = isDirectChannel ? [
      "Chào chủ trọ, em muốn trao đổi một số thông tin ạ",
      "Khi nào chủ trọ tiện ghé qua phòng ạ?",
      "Hiện tại em đang có ở phòng ạ",
      "Dạ em cảm ơn chủ trọ nhiều ạ!"
    ] : [
      "Chào chủ trọ, nhờ kiểm tra giúp em vấn đề này ạ",
      "Khi nào thợ có thể ghé kiểm tra được ạ?",
      "Hiện tại em đang có ở phòng ạ",
      "Sự cố đã ổn rồi, em cảm ơn chủ trọ nhiều ạ!"
    ];

    mainEl.innerHTML = `
      <div class="tsv-chat-header">
        <div class="tsv-chat-header__partner">
          <button type="button" class="btn btn-ghost btn-icon btn-sm tsv-chat-back-btn" id="btn-sv-chat-back" title="Danh sách hội thoại">
            <i data-lucide="arrow-left"></i>
          </button>
          <div class="tsv-chat-thread__avatar ${isToAdmin ? "" : "is-landlord"}" style="width:40px;height:40px;font-size:13px">
            ${esc(isToAdmin ? "QT" : initialsFromName(partnerName))}
            <span class="tsv-online-dot"></span>
          </div>
          <div>
            <div class="row" style="gap:8px;align-items:center;flex-wrap:wrap">
              <strong style="font-size:15px">${esc(partnerName)}</strong>
              <span class="badge ${isLiquidated ? "badge-neutral" : (resolved ? "badge-available" : "badge-pending")}" style="font-size:11px">
                ${isLiquidated ? "Đã thanh lý (Chỉ đọc)" : (resolved ? "Đã giải quyết" : "Đang kết nối trực tiếp")}
              </span>
            </div>
            <div class="t-xs t-muted">
              #${esc(code)} · ${esc(ticket.tieuDePhong || ticket.phongTroId || "Phòng đang thuê")}
              ${partnerPhone ? ` · SĐT: <strong>${esc(partnerPhone)}</strong>` : ""}
            </div>
          </div>
        </div>
        <div class="row-wrap" style="gap:6px">
          ${!isDirectChannel && !resolved && !isLiquidated ? `
            <button type="button" class="btn btn-success btn-sm" id="btn-sv-chat-resolve" title="Xác nhận sự cố đã khắc phục xong">
              <i data-lucide="circle-check"></i>Đã khắc phục xong
            </button>
            ${!isToAdmin ? `
              <button type="button" class="btn btn-ghost btn-sm text-error" id="btn-sv-chat-escalate" title="Chuyển khiếu nại lên Admin">
                <i data-lucide="flag"></i>Khiếu nại
              </button>
            ` : ""}
          ` : ""}
        </div>
      </div>

      ${isLiquidated ? `
        <div class="tsv-chat-countdown-bar" style="background:#FFFBEB;color:#92400E;padding:9px 16px;border-bottom:1px solid #FDE68A;font-size:12.5px;display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:8px">
          <div class="row" style="gap:8px;align-items:center">
            <i data-lucide="clock" class="i-sm" style="color:#D97706"></i>
            <span>Phòng đã hoàn tất thanh lý. Tin nhắn và hình ảnh phòng này sẽ tự động xóa sau:</span>
          </div>
          <strong id="sv-chat-countdown-timer" style="color:#B45309;font-family:monospace;font-size:13.5px">${formatSvCountdown(ticket.thoiGianTuDongXoa, ticket.soGiayConLai)}</strong>
        </div>
      ` : ""}

      ${!isDirectChannel ? `
        <div class="tsv-chat-pinned">
          <div class="tsv-chat-pinned__info">
            <div class="row" style="gap:6px;margin-bottom:2px;flex-wrap:wrap">
              <span class="badge badge-neutral" style="font-size:10.5px"><i data-lucide="wrench" class="i-xs"></i>${esc(ticket.phanLoai || "Phản ánh sự cố")}</span>
              <span class="t-xs t-muted">Gửi ngày ${fmtDateVN(ticket.createdAt)}</span>
            </div>
            <strong class="t-small" style="display:block;color:var(--c-text)">${esc(ticket.tieuDe || "")}</strong>
          </div>
          ${attachImg ? `<img src="${esc(attachImg)}" class="tsv-chat-pinned__thumb" alt="Ảnh hiện trường" onclick="window.open('${esc(attachImg)}','_blank')">` : ""}
        </div>
      ` : ""}

      <div class="tsv-chat-stream" id="sv-chat-stream">
        ${buildChatMessagesHtml(ticket)}
      </div>

      ${isLiquidated ? `
        <div class="p-2 t-xs t-muted" style="text-align:center;background:var(--c-bg-subtle,#F9FAFB);border-top:1px solid var(--c-border)">
          🔒 Kênh trao đổi đã đóng sau khi thanh lý phòng. Lịch sử được lưu tạm thời để đối soát trong 24h.
        </div>
      ` : `
        <div class="tsv-chat-quick-bar">
          ${quickReplies.map(q => `<button type="button" class="tsv-quick-chip" data-sv-quick="${esc(q)}">${esc(q)}</button>`).join("")}
        </div>
      `}

      ${svChatPhotoUrl && !isLiquidated ? `
        <div class="tsv-chat-attach-preview">
          <img src="${esc(img(svChatPhotoUrl))}" alt="Ảnh đính kèm">
          <span class="t-xs t-strong" style="flex:1">Đã đính kèm ảnh: ${esc(svChatPhotoName || "Hình ảnh hiện trường")}</span>
          <button type="button" class="btn btn-ghost btn-sm text-error" id="btn-sv-remove-chat-photo"><i data-lucide="x"></i>Bỏ ảnh</button>
        </div>
      ` : ""}

      <form class="tsv-chat-composer" id="form-sv-chat-send">
        <button type="button" class="btn btn-secondary btn-icon" id="btn-sv-pick-chat-photo" title="Gửi kèm hình ảnh" ${isLiquidated ? "disabled style='opacity:0.4;pointer-events:none'" : ""}>
          <i data-lucide="image-plus"></i>
        </button>
        <textarea id="sv-chat-input" rows="1" ${isLiquidated ? 'disabled placeholder="Kênh trò chuyện đang trong chế độ chỉ đọc để đối soát và sẽ tự động xóa sau 24 giờ."' : `placeholder="Nhập tin nhắn gửi ${esc(partnerName)}... (Nhấn Enter để gửi, Shift+Enter xuống dòng)"`}>${isLiquidated ? "" : esc(preservedDraft)}</textarea>
        <button type="submit" class="btn btn-primary" id="btn-sv-send-msg" style="height:40px;padding:0 16px" ${isLiquidated ? "disabled style='opacity:0.4;pointer-events:none'" : ""}>
          <i data-lucide="send"></i>Gửi
        </button>
      </form>
    `;

    const streamEl = $("#sv-chat-stream");
    if (streamEl) streamEl.scrollTop = streamEl.scrollHeight;

    if ($("#btn-sv-chat-back")) {
      $("#btn-sv-chat-back").onclick = () => $("#sv-messenger-box")?.classList.remove("is-thread-open");
    }
    if ($("#btn-sv-chat-resolve")) {
      $("#btn-sv-chat-resolve").onclick = () => window.resolveTicket(ticket.id);
    }
    if ($("#btn-sv-chat-escalate")) {
      $("#btn-sv-chat-escalate").onclick = () => window.escalateTicket(ticket.id);
    }
    if ($("#btn-sv-pick-chat-photo")) {
      $("#btn-sv-pick-chat-photo").onclick = () => $("#inp-sv-chat-photo")?.click();
    }
    if ($("#btn-sv-remove-chat-photo")) {
      $("#btn-sv-remove-chat-photo").onclick = () => {
        svChatPhotoUrl = "";
        svChatPhotoName = "";
        svRenderedChatSignature = "";
        renderStudentChatMain(false);
      };
    }

    $$("[data-sv-quick]", mainEl).forEach(chip => {
      chip.onclick = () => {
        const inp = $("#sv-chat-input");
        if (!inp) return;
        inp.value = chip.dataset.svQuick || "";
        inp.focus();
      };
    });

    const chatInp = $("#sv-chat-input");
    if (chatInp) {
      chatInp.addEventListener("keydown", (ev) => {
        if (ev.key === "Enter" && !ev.shiftKey) {
          ev.preventDefault();
          $("#form-sv-chat-send")?.requestSubmit();
        }
      });
    }

    const chatForm = $("#form-sv-chat-send");
    if (chatForm) {
      chatForm.onsubmit = async (ev) => {
        ev.preventDefault();
        await sendStudentChatMessage(ticket.id);
      };
    }

    if (svCountdownTimer) {
      clearInterval(svCountdownTimer);
      svCountdownTimer = null;
    }
    if (isLiquidated && ticket.thoiGianTuDongXoa) {
      svCountdownTimer = setInterval(() => {
        const el = $("#sv-chat-countdown-timer");
        if (!el) {
          clearInterval(svCountdownTimer);
          svCountdownTimer = null;
          return;
        }
        const txt = formatSvCountdown(ticket.thoiGianTuDongXoa);
        el.textContent = txt;
        if (txt.includes("Hết hạn")) {
          clearInterval(svCountdownTimer);
          svCountdownTimer = null;
          loadStudentReports("all", false);
        }
      }, 1000);
    }

    refreshIcons();
  }

  async function sendStudentChatMessage(ticketId) {
    if (isSendingSvMsg || !ticketId) return;
    const inp = $("#sv-chat-input");
    const text = inp?.value.trim() || "";
    const photo = svChatPhotoUrl || null;
    if (!text && !photo) return;

    isSendingSvMsg = true;
    const sendBtn = $("#btn-sv-send-msg");
    if (sendBtn) sendBtn.disabled = true;

    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        await TSV_API.SinhVien.themBinhLuanPhanAnh(ticketId, {
          noiDung: text || "📷 Đã gửi một hình ảnh",
          anhDinhKemUrl: photo
        });
        if (inp) inp.value = "";
        svChatPhotoUrl = "";
        svChatPhotoName = "";
        svRenderedChatSignature = "";
        await loadStudentReports(activeReportFilter, false);
        setTimeout(() => $("#sv-chat-input")?.focus(), 50);
      }
    } catch (err) {
      toast({ type: "error", title: "Không gửi được tin nhắn", msg: err.message || "Vui lòng thử lại." });
    } finally {
      isSendingSvMsg = false;
      if (sendBtn) sendBtn.disabled = false;
    }
  }

  // Upload ảnh trực tiếp trong khung chat của sinh viên
  const inpSvChatPhoto = $("#inp-sv-chat-photo");
  if (inpSvChatPhoto) {
    inpSvChatPhoto.onchange = async () => {
      const file = inpSvChatPhoto.files && inpSvChatPhoto.files[0];
      if (!file) return;
      toast({ type: "info", title: "Đang tải ảnh đính kèm...", msg: file.name });
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const res = await TSV_API.SinhVien.uploadAnh(file);
          const url = res?.duLieu?.[0] || res?.DuLieu?.[0] || (Array.isArray(res) ? res[0] : null);
          if (url) {
            svChatPhotoUrl = url;
            svChatPhotoName = file.name;
            svRenderedChatSignature = "";
            renderStudentChatMain(false);
            $("#sv-chat-input")?.focus();
          }
        }
      } catch (err) {
        toast({ type: "error", title: "Lỗi tải ảnh", msg: err.message });
      }
      inpSvChatPhoto.value = "";
    };
  }

  async function openDirectChatWithLandlord() {
    if (!currentDash?.coHopDongHienTai) {
      toast({
        type: "warning",
        title: "Chưa có phòng đang thuê",
        msg: "Chức năng nhắn tin trực tiếp với Chủ trọ dành cho sinh viên đang có hợp đồng thuê phòng."
      });
      return;
    }

    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.SinhVien.moTroChuyenChuTro({});
        const conv = res?.duLieu || res;
        const convId = res?.id || conv?.id;
        if (convId) selectedTicketId = convId;
        activeReportFilter = "all";
        $$("#report-filter-tabs button").forEach(b => b.classList.toggle("is-active", b.dataset.filter === "all"));

        const url = new URL(window.location);
        url.searchParams.set("tab", "reports");
        window.history.pushState({}, "", url);

        svRenderedChatSignature = "";
        switchTab("reports");
        await loadStudentReports("all", false);
        $("#sv-messenger-box")?.classList.add("is-thread-open");
        setTimeout(() => $("#sv-chat-input")?.focus(), 120);
      }
    } catch (err) {
      toast({ type: "error", title: "Không thể mở cuộc trò chuyện", msg: err.message || "Vui lòng thử lại." });
    }
  }

  async function loadStudentReports(filter = activeReportFilter, silent = false) {
    activeReportFilter = filter || "all";
    const reportsCont = $("#reports-container");
    if (!reportsCont) return;

    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.SinhVien.getPhanAnh("TatCa");
        const list = res?.duLieu || res?.DuLieu || (Array.isArray(res) ? res : []);
        studentTickets = Array.isArray(list) ? list : [];

        const allCount = studentTickets.length;
        const procCount = studentTickets.filter(t => !isTicketResolved(t)).length;
        const resCount = studentTickets.filter(t => isTicketResolved(t)).length;

        if ($("#count-rep-all")) $("#count-rep-all").textContent = allCount;
        if ($("#count-rep-proc")) $("#count-rep-proc").textContent = procCount;
        if ($("#count-rep-res")) $("#count-rep-res").textContent = resCount;
        if ($("#badge-tab-rep")) {
          $("#badge-tab-rep").textContent = procCount;
          $("#badge-tab-rep").style.display = procCount > 0 ? "inline-block" : "none";
        }
        if ($("#stat-rep-count")) $("#stat-rep-count").textContent = `${procCount} phiếu`;
        if ($("#stat-rep-desc")) $("#stat-rep-desc").textContent = `${resCount} phiếu đã giải quyết`;

        const filtered = getFilteredTickets(studentTickets, activeReportFilter);
        if (!selectedTicketId || !studentTickets.some(x => x.id === selectedTicketId)) {
          selectedTicketId = filtered[0]?.id || studentTickets[0]?.id || null;
        }

        renderStudentChatThreads();
        renderStudentChatMain(silent);
        return;
      }
    } catch (err) {
      if (!silent) console.warn("Lỗi tải phản ánh & tin nhắn:", err);
    }

    if (!silent) {
      if ($("#badge-tab-rep")) {
        $("#badge-tab-rep").textContent = "0";
        $("#badge-tab-rep").style.display = "none";
      }
      renderStudentChatThreads();
      renderStudentChatMain(false);
    }
  }

  function startStudentChatPolling() {
    stopStudentChatPolling();
    svChatPollTimer = setInterval(() => {
      const pane = $("#tab-pane-reports");
      if (!document.hidden && pane && pane.style.display !== "none") {
        loadStudentReports(activeReportFilter, true);
      }
    }, 4500);
  }

  function stopStudentChatPolling() {
    if (svChatPollTimer) {
      clearInterval(svChatPollTimer);
      svChatPollTimer = null;
    }
  }

  window.resolveTicket = async function (id) {
    const ok = await confirm({
      title: "Xác nhận sự cố đã được sửa xong?",
      message: "Bạn xác nhận chủ trọ hoặc thợ đã khắc phục xong sự cố này và phòng trọ hoạt động bình thường?",
      confirmText: "Đúng, đã sửa xong",
      cancelText: "Chưa xong",
      tone: "success"
    });
    if (!ok) return;

    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        await TSV_API.SinhVien.dongPhanAnh(id, { danhGiaSao: 5, nhanXet: "Đã khắc phục xong hoàn tất." });
        toast({ type: "success", title: "Đã xác nhận hoàn tất khắc phục sự cố!" });
        svRenderedChatSignature = "";
        await loadStudentReports(activeReportFilter, false);
      }
    } catch (err) {
      toast({ type: "error", title: "Lỗi đóng phản ánh", msg: err.message });
    }
  };

  window.openReplyModal = function (id) {
    selectedTicketId = id;
    svRenderedChatSignature = "";
    switchTab("reports");
    loadStudentReports(activeReportFilter, false).then(() => {
      $("#sv-messenger-box")?.classList.add("is-thread-open");
      $("#sv-chat-input")?.focus();
    });
  };

  window.escalateTicket = async function (id) {
    const ok = await confirm({
      title: "Chuyển khiếu nại lên Ban Quản trị?",
      message: "Khiếu nại chỉ nên gửi lên Ban Quản trị khi chủ trọ chậm trễ trên 48h hoặc vi phạm nghiêm trọng cam kết.",
      confirmText: "Gửi Admin",
      cancelText: "Hủy",
      tone: "danger"
    });
    if (!ok) return;

    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        await TSV_API.SinhVien.khieuNaiQuanTri(id);
        toast({
          type: "info",
          title: "Đã chuyển khiếu nại lên Ban Quản trị!",
          msg: "Đội ngũ quản trị viên sẽ liên hệ và hỗ trợ giải quyết trong thời gian sớm nhất."
        });
        svRenderedChatSignature = "";
        await loadStudentReports(activeReportFilter, false);
      }
    } catch (err) {
      toast({ type: "error", title: "Lỗi chuyển khiếu nại", msg: err.message });
    }
  };

  // Tab switching logic
  const tabButtons = $$("#student-main-tabs button");
  const panes = $$(".student-pane");

  function switchTab(targetTab) {
    tabButtons.forEach(btn => {
      const act = btn.dataset.studentTab === targetTab;
      btn.classList.toggle("is-active", act);
      btn.setAttribute("aria-selected", act ? "true" : "false");
    });

    panes.forEach(p => {
      p.style.display = p.id === `tab-pane-${targetTab}` ? "block" : "none";
    });

    const sideLinks = $$(".sidebar__link");
    sideLinks.forEach(link => {
      const href = link.getAttribute("href") || "";
      if (targetTab === "procedures" && href === "student-dashboard.html?tab=procedures") {
        link.setAttribute("aria-current", "page");
      } else if (targetTab === "reports" && href.includes("tab=reports")) {
        link.setAttribute("aria-current", "page");
      } else if (targetTab === "inquiries" && href.includes("tab=inquiries")) {
        link.setAttribute("aria-current", "page");
      } else if (targetTab === "overview" && href === "student-dashboard.html") {
        link.setAttribute("aria-current", "page");
      } else {
        link.removeAttribute("aria-current");
      }
    });

    if (targetTab === "inquiries") {
      stopStudentChatPolling();
      loadStudentAppointments();
    } else if (targetTab === "reports") {
      loadStudentReports(activeReportFilter, false);
      startStudentChatPolling();
    } else {
      stopStudentChatPolling();
    }

    refreshIcons();
  }
  window.switchTab = switchTab;

  tabButtons.forEach(btn => {
    btn.onclick = () => {
      const tab = btn.dataset.studentTab;
      const url = new URL(window.location);
      url.searchParams.set("tab", tab);
      window.history.pushState({}, "", url);
      switchTab(tab);
    };
  });

  // Stepper scroll targeting
  $$(".stepper-nav__item").forEach(item => {
    item.onclick = () => {
      const target = item.dataset.stepperTarget;
      const el = $("#" + target);
      if (el) el.scrollIntoView({ behavior: "smooth", block: "start" });
    };
  });

  // Helper thu thập dữ liệu Form 1 (CT01)
  function collectCt01FormData() {
    const user = window.TSV_API ? TSV_API.getCurrentUser() : null;
    return {
      hoTenKhaiBao: $("#reg-name")?.value.trim() || user?.hoTen || "",
      soCCCD: $("#reg-cccd")?.value.trim() || "",
      ngaySinh: $("#reg-dob")?.value || null,
      gioiTinh: $("#reg-gender")?.value || "Nam",
      hoKhauThuongTru: $("#reg-hokhau")?.value.trim() || "",
      tenTruong: $("#reg-school")?.value.trim() || "",
      lopKhoa: $("#reg-class")?.value.trim() || "",
      maSoSinhVien: $("#reg-mssv")?.value.trim() || "",
      nguoiLienHeKhanCap: $("#reg-parent-name")?.value.trim() || "",
      sdtPhuHuynh: $("#reg-parent-phone")?.value.trim() || "",
      anhCccdMatTruocUrl: cccdFrontUrl || null,
      anhCccdMatSauUrl: cccdBackUrl || null,
      anhTheSinhVienUrl: studentCardUrl || null
    };
  }

  // Bước 1: Lưu thông tin hồ sơ CT01
  const formResidentProfile = $("#form-resident-profile");
  if (formResidentProfile) {
    formResidentProfile.onsubmit = async (e) => {
      e.preventDefault();
      const data = collectCt01FormData();
      if (!data.hoTenKhaiBao || !data.soCCCD) {
        toast({ type: "warning", title: "Thiếu thông tin bắt buộc", msg: "Vui lòng nhập Họ tên và Số CCCD (12 chữ số)." });
        return;
      }

      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          await TSV_API.SinhVien.capNhatCT01(data);
        }
        await refreshDashboardState();
        toast({
          type: "success",
          title: "Đã lưu hồ sơ CT01 (Bước 1)!",
          msg: "Thông tin định danh và ảnh giấy tờ đã được lưu. Mời bạn kiểm tra ngày hiệu lực và bấm 'Xác nhận ký' ở Bước 2."
        });
        setTimeout(() => {
          $("#step-contract")?.scrollIntoView({ behavior: "smooth", block: "start" });
        }, 400);
      } catch (err) {
        console.warn("API capNhatCT01 error:", err);
        toast({ type: "error", title: "Lỗi lưu hồ sơ CT01", msg: err.message || "Vui lòng kiểm tra lại dữ liệu." });
      }
    };
  }

  // Bước 3: Lưu Biên bản bàn giao & Hoàn tất trọn bộ 3 biểu mẫu gửi Chủ trọ ký xác nhận
  const btnConfirmHandover = $("#btn-confirm-handover");
  if (btnConfirmHandover) {
    btnConfirmHandover.onclick = async () => {
      const hd = currentDash?.hopDongHienTai;
      if (!hd) return;
      if (hd.bienBanBanGiao?.sinhVienDaKyXacNhan || hd.chuTroDaKy || hd.trangThai !== "ChoKy") {
        toast({ type: "warning", title: "Biên bản đã khóa", msg: "Biên bản bàn giao đã được ký xác nhận, không thể chỉnh sửa lại." });
        return;
      }

      // 1. Đảm bảo Bước 1 (CT01) đã được điền và lưu
      const ct01Data = collectCt01FormData();
      if (!ct01Data.soCCCD) {
        toast({
          type: "warning",
          title: "Chưa hoàn tất Bước 1 (Hồ sơ CT01)",
          msg: "Vui lòng nhập Số CCCD và lưu thông tin người thuê ở Bước 1 trước khi hoàn tất hồ sơ."
        });
        $("#step-registration")?.scrollIntoView({ behavior: "smooth", block: "start" });
        return;
      }

      // 2. Đảm bảo Bước 2 (Xác nhận ký hợp đồng) đã được bấm
      if (!hd.daKySo && !pendingContractSignConfirmed) {
        toast({
          type: "warning",
          title: "Chưa ký xác nhận Hợp đồng (Bước 2)",
          msg: "Vui lòng đọc Hợp đồng ở Bước 2 và nhấn nút 'Xác nhận ký' ngay tại ô ký tên Bên B."
        });
        $("#step-contract")?.scrollIntoView({ behavior: "smooth", block: "start" });
        return;
      }

      const dateOverrides = collectStep2DateOverrides();
      const elec = parseFloat($("#input-elec")?.value) || 0;
      const water = parseFloat($("#input-water")?.value) || 0;
      const notes = $("#handover-notes")?.value.trim() || "";

      const ok = await confirm({
        title: "Lưu toàn bộ hồ sơ & Gửi Chủ trọ ký xác nhận?",
        message: `Hệ thống sẽ lưu toàn bộ 3 biểu mẫu của bạn:\n• Bước 1: Hồ sơ đăng ký tạm trú CT01\n• Bước 2: Hợp đồng thuê trọ điện tử (${dateOverrides ? `${fmtDateVN(dateOverrides.ngayBatDau)} → ${fmtDateVN(dateOverrides.ngayKetThuc)}` : `${fmtDateVN(hd.ngayBatDau)} → ${fmtDateVN(hd.ngayKetThuc)}`})\n• Bước 3: Biên bản bàn giao phòng (Điện: ${elec} kWh, Nước: ${water} m³)\n\nSau khi lưu, hồ sơ sẽ hiển thị trạng thái "Chờ chủ trọ ký xác nhận" và bạn có thể xem lại hoặc in ra bất cứ lúc nào.`,
        confirmText: "Lưu toàn bộ & Gửi Chủ trọ",
        cancelText: "Kiểm tra lại",
        tone: "primary"
      });
      if (!ok) return;

      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          await TSV_API.SinhVien.capNhatCT01(ct01Data);

          if (!hd.chuTroDaKy && dateOverrides) {
            await TSV_API.SinhVien.capNhatThoiHanHopDong(dateOverrides);
          }

          if (!hd.daKySo && pendingContractSignConfirmed) {
            await TSV_API.SinhVien.kyHopDong(true, dateOverrides || {});
            pendingContractSignConfirmed = false;
          }

          await TSV_API.SinhVien.kyBienBanBanGiao({
            dongYChiSo: true,
            chiSoDienBanDau: elec,
            chiSoNuocBanDau: water,
            ghiChu: notes,
            danhSachThietBiJson: JSON.stringify(handoverChecklistItems),
            danhSachAnhBanGiao: handoverPhotoUrls,
            danhSachAnhBanGiaoJson: JSON.stringify(handoverPhotoUrls)
          });
        }

        await refreshDashboardState();
        toast({
          type: "success",
          title: "Đã tạo và lưu trọn bộ hồ sơ hợp đồng!",
          msg: "Hồ sơ đang chờ Chủ trọ ký xác nhận. Bạn có thể bấm 'Xem lại hồ sơ đã tạo' để kiểm tra hoặc in ra giấy."
        });
        setTimeout(() => {
          $("#procedures-completed-banner")?.scrollIntoView({ behavior: "smooth", block: "start" });
        }, 250);
      } catch (err) {
        console.warn("Lỗi lưu biên bản bàn giao:", err);
        toast({ type: "error", title: "Lỗi lưu hồ sơ", msg: err.message || "Vui lòng thử lại." });
      }
    };
  }

  // Khởi tạo hợp đồng sau khi Chủ trọ xác nhận lịch hẹn & gặp mặt thỏa thuận (Cho phép chọn chính xác ngày bắt đầu & thời hạn)
  window.bookRoom = async function (phongTroId, inquiryId) {
    const matchedApp = currentAppointments.find(x => (inquiryId && x.id === inquiryId) || x.phongTroId === phongTroId);
    const terms = await openContractTermsPrompt({
      title: "Thiết lập ngày bắt đầu & thời hạn hợp đồng",
      subtitle: `${matchedApp?.tieuDePhong || `Phòng ${phongTroId}`} · Hãy xác nhận ngày bắt đầu thuê thực tế theo thỏa thuận với Chủ trọ.`,
      defaultStartDate: matchedApp?.ngayDuKienDonVao || new Date(),
      defaultMonths: 6,
      defaultPayDay: 5,
      confirmText: "Tạo hồ sơ hợp đồng ngay"
    });
    if (!terms) return;

    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.SinhVien.datPhong({
          phongTroId: phongTroId,
          yeuCauLienHeId: inquiryId,
          ngayBatDau: terms.ngayBatDau,
          ngayKetThuc: terms.ngayKetThuc,
          thoiHanThang: terms.thoiHanThang,
          ngayDongTienHangThang: terms.ngayDongTienHangThang
        });
        toast({
          type: "success",
          title: "Đã khởi tạo hồ sơ hợp đồng!",
          msg: `Thời hạn hợp đồng: ${fmtDateVN(terms.ngayBatDau)} → ${fmtDateVN(terms.ngayKetThuc)}. Mời bạn điền lần lượt 3 biểu mẫu nhận phòng.`
        });
        await refreshDashboardState();
        switchTab("procedures");
        window.scrollTo({ top: 0, behavior: "smooth" });
      }
    } catch (err) {
      toast({
        type: "error",
        title: "Không thể khởi tạo hợp đồng",
        msg: err.message || "Vui lòng kiểm tra lại trạng thái lịch hẹn hoặc phòng trọ."
      });
    }
  };

  // Event Delegation cho toàn bộ các nút động trên Overview, Hợp đồng Bước 2 & Kho lưu trữ
  document.addEventListener("click", async (e) => {
    const t = e.target;

    // Lưu cập nhật ngày hiệu lực hợp đồng ở Bước 2
    if (t.closest("#btn-save-contract-dates")) {
      const overrides = collectStep2DateOverrides();
      if (!overrides) return;
      const sD = parseLocalDate(overrides.ngayBatDau);
      const eD = parseLocalDate(overrides.ngayKetThuc);
      if (!sD || !eD || eD <= sD) {
        toast({
          type: "warning",
          title: "Ngày hợp đồng chưa hợp lệ",
          msg: "Ngày kết thúc hợp đồng phải lớn hơn ngày bắt đầu thuê."
        });
        return;
      }
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          await TSV_API.SinhVien.capNhatThoiHanHopDong(overrides);
          await refreshDashboardState();
          toast({
            type: "success",
            title: "Đã cập nhật ngày hợp đồng!",
            msg: `Thời hạn thuê mới: ${fmtDateVN(overrides.ngayBatDau)} → ${fmtDateVN(overrides.ngayKetThuc)}.`
          });
        }
      } catch (err) {
        toast({ type: "error", title: "Lỗi cập nhật thời hạn", msg: err.message });
      }
      return;
    }

    // Nút "Xác nhận ký" đặt ngay tại chỗ ký tên Bên B (Bước 2)
    if (t.closest("#btn-confirm-sign-spot")) {
      const ct01Data = collectCt01FormData();
      if (!ct01Data.soCCCD && !currentDash?.hopDongHienTai?.soCCCD) {
        toast({
          type: "warning",
          title: "Vui lòng điền Số CCCD ở Bước 1 trước",
          msg: "Hợp đồng cần Số CCCD của Bên B để hiển thị đầy đủ thông tin pháp lý trước khi ký."
        });
        $("#step-registration")?.scrollIntoView({ behavior: "smooth", block: "start" });
        return;
      }
      const overrides = collectStep2DateOverrides() || {};
      pendingContractSignConfirmed = true;
      const user = window.TSV_API?.getCurrentUser?.() || null;
      if (currentDash?.hopDongHienTai) {
        renderContractPaper({ ...currentDash.hopDongHienTai, ...ct01Data, ...overrides }, user);
      }
      toast({
        type: "info",
        title: "Đã xác nhận chữ ký tại ô Bên B!",
        msg: "Bây giờ hãy nhấn nút 'Lưu hợp đồng đã ký (Bước 2)' ngay bên dưới để lưu lại."
      });
      return;
    }

    // Nút "Lưu hợp đồng đã ký (Bước 2)"
    if (t.closest("#btn-save-signed-contract")) {
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const ct01Data = collectCt01FormData();
          if (ct01Data.soCCCD) {
            await TSV_API.SinhVien.capNhatCT01(ct01Data);
          }
          const overrides = collectStep2DateOverrides() || {};
          await TSV_API.SinhVien.kyHopDong(true, overrides);
          pendingContractSignConfirmed = false;
          await refreshDashboardState();
          toast({
            type: "success",
            title: "Đã lưu Hợp đồng điện tử (Bước 2)!",
            msg: "Chữ ký và thời hạn hợp đồng đã được lưu. Mời bạn tiếp tục kiểm tra Biên bản bàn giao ở Bước 3."
          });
          setTimeout(() => {
            $("#step-handover")?.scrollIntoView({ behavior: "smooth", block: "start" });
          }, 350);
        }
      } catch (err) {
        toast({ type: "error", title: "Lỗi lưu hợp đồng", msg: err.message || "Vui lòng thử lại." });
      }
      return;
    }

    // Nút In hợp đồng ở Bước 2
    if (t.closest("#btn-doc-print-contract")) {
      if (currentDash?.hopDongHienTai) {
        const overrides = collectStep2DateOverrides() || {};
        TSV.printContractDossier({ ...currentDash.hopDongHienTai, ...overrides }, "contract");
      }
      return;
    }

    // Nút mở Nhắn tin trực tiếp Chủ trọ
    if (t.closest("#btn-quick-direct-chat") || t.closest("#btn-head-direct-chat") || t.closest("#btn-direct-chat-landlord")) {
      await openDirectChatWithLandlord();
      return;
    }

    // Các nút trên thẻ Tổng quan & Banner
    if (t.closest("#btn-quick-goto-handover")) {
      switchTab("procedures");
      const hd = currentDash?.hopDongHienTai;
      const targetEl = !hd?.soCCCD ? $("#step-registration") : (!hd?.daKySo ? $("#step-contract") : $("#step-handover"));
      setTimeout(() => targetEl?.scrollIntoView({ behavior: "smooth", block: "start" }), 100);
      return;
    }

    if (t.closest("#btn-quick-archive-contracts")) {
      switchTab("procedures");
      setTimeout(() => $("#student-contracts-archive")?.scrollIntoView({ behavior: "smooth", block: "start" }), 100);
      return;
    }

    if (t.closest("#btn-quick-report-tab")) {
      const url = new URL(window.location);
      url.searchParams.set("tab", "reports");
      window.history.pushState({}, "", url);
      switchTab("reports");
      return;
    }

    if (t.closest("#btn-quick-return-room")) {
      const modalReturnRoom = $("#modal-return-room-dialog");
      if (modalReturnRoom) {
        const hd = currentDash?.hopDongHienTai;
        const yc = hd?.coYeuCauTraPhong ? hd.yeuCauTraPhong : null;
        const user = window.TSV_API?.getCurrentUser?.() || {};

        if (yc && yc.ngayTraPhongDuKien) {
          if ($("#return-date")) $("#return-date").value = toInputDate(yc.ngayTraPhongDuKien);
        } else {
          const d = new Date();
          d.setDate(d.getDate() + 15);
          if ($("#return-date")) $("#return-date").value = toInputDate(d);
        }

        if ($("#return-reason") && yc?.lyDoTraPhong) {
          const opts = Array.from($("#return-reason").options).map(o => o.value);
          $("#return-reason").value = opts.includes(yc.lyDoTraPhong) ? yc.lyDoTraPhong : "Khác";
        }
        if ($("#return-bank")) $("#return-bank").value = yc?.tenNganHang || "";
        if ($("#return-stk")) $("#return-stk").value = yc?.soTaiKhoanNhanCoc || "";
        if ($("#return-acc-name")) {
          $("#return-acc-name").value = yc?.tenChuTaiKhoan || (hd?.hoTenKhaiBao || user.hoTen || "").toUpperCase();
        }
        if ($("#return-note")) $("#return-note").value = yc?.ghiChuThem || "";

        modalReturnRoom.showModal();
        refreshIcons();
      }
      return;
    }

    if (t.closest("#btn-cancel-return-request")) {
      const ok = await confirm({
        title: "Rút lại yêu cầu trả phòng?",
        message: "Bạn muốn hủy yêu cầu trả phòng đã gửi và tiếp tục thuê phòng theo hợp đồng hiện tại?",
        confirmText: "Rút lại yêu cầu",
        cancelText: "Giữ nguyên",
        tone: "primary"
      });
      if (!ok) return;
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const res = await TSV_API.SinhVien.huyYeuCauTraPhong();
          await refreshDashboardState();
          toast({
            type: "success",
            title: "Đã rút lại yêu cầu trả phòng!",
            msg: res?.thongBao || "Hợp đồng thuê phòng của bạn tiếp tục có hiệu lực bình thường."
          });
        }
      } catch (err) {
        toast({ type: "error", title: "Không thể hủy yêu cầu", msg: err.message });
      }
      return;
    }

    if (t.closest("#btn-quick-renew-room")) {
      if (currentDash?.hopDongHienTai) openStudentRenewModal(currentDash.hopDongHienTai);
      return;
    }

    if (t.closest("#btn-cancel-renew-request")) {
      const ok = await confirm({
        title: "Rút lại yêu cầu gia hạn?",
        message: "Bạn muốn hủy yêu cầu gia hạn hợp đồng đang chờ Chủ trọ duyệt?",
        confirmText: "Rút lại yêu cầu",
        cancelText: "Giữ nguyên",
        tone: "primary"
      });
      if (!ok) return;
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const res = await TSV_API.SinhVien.huyYeuCauGiaHanHopDong();
          await refreshDashboardState();
          toast({
            type: "success",
            title: "Đã hủy yêu cầu gia hạn!",
            msg: res?.thongBao || "Yêu cầu gia hạn hợp đồng đã được rút lại."
          });
        }
      } catch (err) {
        toast({ type: "error", title: "Không thể hủy yêu cầu", msg: err.message });
      }
      return;
    }

    if (t.closest("[data-open-current-dossier]") || t.closest("#btn-review-active-dossier")) {
      const curId = currentDash?.hopDongHienTai?.id;
      await openStudentContractViewModal(curId);
      return;
    }

    if (t.closest("[data-print-current-dossier]") || t.closest("#btn-print-active-dossier")) {
      if (currentDash?.hopDongHienTai) {
        TSV.printContractDossier(currentDash.hopDongHienTai, "all");
      }
      return;
    }

    const viewSvHdBtn = t.closest("[data-view-sv-hd]");
    if (viewSvHdBtn) {
      await openStudentContractViewModal(viewSvHdBtn.dataset.viewSvHd);
      return;
    }

    const printSvLiqBtn = t.closest("[data-print-sv-liquidation]");
    if (printSvLiqBtn) {
      try {
        const res = await TSV_API.SinhVien.getChiTietHopDong(printSvLiqBtn.dataset.printSvLiquidation);
        const detail = res?.duLieu || res;
        if (detail) {
          const user = window.TSV_API?.getCurrentUser?.() || {};
          detail.soDienThoaiSinhVien = detail.soDienThoaiSinhVien || user.soDienThoai || "";
          TSV.printContractDossier(detail, "liquidation");
        }
      } catch (err) {
        toast({ type: "error", title: "Lỗi tải biên bản thanh lý để in", msg: err.message });
      }
      return;
    }

    const printSvHdBtn = t.closest("[data-print-sv-hd]");
    if (printSvHdBtn) {
      try {
        const res = await TSV_API.SinhVien.getChiTietHopDong(printSvHdBtn.dataset.printSvHd);
        const detail = res?.duLieu || res;
        if (detail) {
          const user = window.TSV_API?.getCurrentUser?.() || {};
          detail.soDienThoaiSinhVien = detail.soDienThoaiSinhVien || user.soDienThoai || "";
          TSV.printContractDossier(detail, "all");
        }
      } catch (err) {
        toast({ type: "error", title: "Lỗi tải hợp đồng để in", msg: err.message });
      }
      return;
    }

    const bookBtn = t.closest("[data-book-room-id]");
    if (bookBtn) {
      window.bookRoom(bookBtn.dataset.bookRoomId, bookBtn.dataset.bookInqId);
      return;
    }

    const todoTabBtn = t.closest("[data-todo-tab]");
    if (todoTabBtn) {
      switchTab(todoTabBtn.dataset.todoTab);
      return;
    }
  });

  // Các nút in lẻ cho Bước 1, Bước 3 và Modal Xem lại Hồ sơ
  if ($("#btn-export-ct01")) {
    $("#btn-export-ct01").onclick = () => {
      if (currentDash?.hopDongHienTai) {
        const merged = { ...currentDash.hopDongHienTai, ...collectCt01FormData() };
        TSV.printContractDossier(merged, "ct01");
      }
    };
  }

  if ($("#btn-print-handover-doc")) {
    $("#btn-print-handover-doc").onclick = () => {
      if (currentDash?.hopDongHienTai) {
        TSV.printContractDossier(currentDash.hopDongHienTai, "handover");
      }
    };
  }

  if ($("#btn-student-modal-print")) {
    $("#btn-student-modal-print").onclick = () => {
      if (!viewingContractDetail) return;
      const mode = $("#sel-student-print-mode")?.value || "all";
      TSV.printContractDossier(viewingContractDetail, mode);
    };
  }

  // ==================== REPORT TICKETS MODAL LOGIC ====================
  const reportDialog = $("#modal-report-dialog");
  const btnOpenReportModal = $("#btn-create-report");
  const btnHeadNewReport = $("#btn-head-new-report");
  const btnCloseReportModal = $("#btn-close-report-modal");
  const btnCancelReport = $("#btn-cancel-report");
  const formNewReport = $("#form-new-report");

  const openReportModal = () => {
    if (!currentDash?.coHopDongHienTai) {
      toast({
        type: "warning",
        title: "Chưa có phòng đang thuê",
        msg: "Chức năng gửi phản ánh sự cố chỉ áp dụng khi bạn đang có hợp đồng thuê phòng."
      });
      return;
    }
    if (reportDialog && reportDialog.showModal) {
      reportDialog.showModal();
      refreshIcons();
    }
  };
  const closeReportModal = () => {
    if (reportDialog && reportDialog.close) reportDialog.close();
  };

  if (btnOpenReportModal) btnOpenReportModal.onclick = openReportModal;
  if (btnHeadNewReport) btnHeadNewReport.onclick = openReportModal;
  if (btnCloseReportModal) btnCloseReportModal.onclick = closeReportModal;
  if (btnCancelReport) btnCancelReport.onclick = closeReportModal;

  if (formNewReport) {
    formNewReport.onsubmit = async (e) => {
      e.preventDefault();
      const repTo = formNewReport.querySelector('input[name="report_to"]:checked')?.value || "landlord";
      const category = $("#report-category")?.value || "Cơ sở vật chất";
      const urgency = formNewReport.querySelector('input[name="report_urgency"]:checked')?.value || "BinhThuong";
      const title = $("#report-title")?.value.trim() || "";
      const content = $("#report-content")?.value.trim() || "";

      if (!title || !content) {
        toast({ type: "warning", title: "Vui lòng điền tiêu đề và mô tả sự cố" });
        return;
      }

      try {
        let createdId = null;
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const createdRes = await TSV_API.SinhVien.taoPhanAnh({
            tieuDe: title,
            moTa: content,
            phanLoai: category,
            mucDo: urgency,
            noiTiepNhan: repTo === "admin" ? "BanQuanTri" : "ChuTro",
            anhDinhKemUrl: newReportPhotoUrl || null
          });
          createdId = createdRes?.id || createdRes?.duLieu?.id || null;
        }

        toast({
          type: "success",
          title: "Đã gửi phản ánh & Mở kênh nhắn tin trực tiếp!",
          msg: `Bạn có thể nhắn tin trao đổi trực tiếp với ${repTo === "admin" ? "Ban Quản trị" : "Chủ trọ"} ngay tại cửa sổ chat.`
        });

        closeReportModal();
        formNewReport.reset();
        newReportPhotoUrl = "";
        if (lblReportPhoto) lblReportPhoto.textContent = "Nhấn để đính kèm hình ảnh hiện trường";

        if (createdId) selectedTicketId = createdId;
        activeReportFilter = "all";
        $$("#report-filter-tabs button").forEach(b => b.classList.toggle("is-active", b.dataset.filter === "all"));

        const url = new URL(window.location);
        url.searchParams.set("tab", "reports");
        window.history.pushState({}, "", url);

        svRenderedChatSignature = "";
        switchTab("reports");
        await loadStudentReports("all", false);
        $("#sv-messenger-box")?.classList.add("is-thread-open");
        setTimeout(() => $("#sv-chat-input")?.focus(), 140);
      } catch (err) {
        toast({ type: "error", title: "Lỗi gửi phản ánh", msg: err.message || "Vui lòng thử lại" });
      }
    };
  }

  // Reply Ticket Modal Logic (fallback)
  const replyDialog = $("#modal-reply-dialog");
  const formReply = $("#form-reply-ticket");
  const btnCloseReply = $("#btn-close-reply-modal");
  const btnCancelReply = $("#btn-cancel-reply-modal");

  const closeReply = () => { if (replyDialog && replyDialog.close) replyDialog.close(); };
  if (btnCloseReply) btnCloseReply.onclick = closeReply;
  if (btnCancelReply) btnCancelReply.onclick = closeReply;

  if (formReply) {
    formReply.onsubmit = async (e) => {
      e.preventDefault();
      const ticketId = $("#reply-ticket-id")?.value;
      const msg = $("#reply-ticket-msg")?.value.trim();
      if (!ticketId || !msg) return;

      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          await TSV_API.SinhVien.themBinhLuanPhanAnh(ticketId, { noiDung: msg });
          toast({ type: "success", title: "Đã gửi tin nhắn thành công!" });
          closeReply();
          formReply.reset();
          svRenderedChatSignature = "";
          loadStudentReports(activeReportFilter, false);
        }
      } catch (err) {
        toast({ type: "error", title: "Lỗi gửi tin nhắn", msg: err.message });
      }
    };
  }

  $$("#report-filter-tabs button").forEach(btn => {
    btn.onclick = () => {
      $$("#report-filter-tabs button").forEach(b => b.classList.toggle("is-active", b === btn));
      svRenderedChatSignature = "";
      loadStudentReports(btn.dataset.filter || "all", false);
    };
  });

  // Return room modal close & submit
  const modalReturnRoom = $("#modal-return-room-dialog");
  const btnCloseReturnModal = $("#btn-close-return-modal");
  const btnCancelReturn = $("#btn-cancel-return");
  const formReturnRoom = $("#form-return-room");

  if (btnCloseReturnModal && modalReturnRoom) btnCloseReturnModal.onclick = () => modalReturnRoom.close();
  if (btnCancelReturn && modalReturnRoom) btnCancelReturn.onclick = () => modalReturnRoom.close();

  if (formReturnRoom) {
    formReturnRoom.onsubmit = async (e) => {
      e.preventDefault();
      const confirmed = window.confirm("Trong 24h các tin nhắn liên hệ phản ánh đến chủ trọ sẽ còn giữ lại, sau 24h các tin nhắn sẽ tự động xóa, bạn có chắc chắn không?");
      if (!confirmed) return;

      const leaveDate = $("#return-date").value;
      const reason = $("#return-reason").value;
      const bank = $("#return-bank")?.value.trim() || "";
      const stk = $("#return-stk")?.value.trim() || "";
      const accName = $("#return-acc-name")?.value.trim() || "";
      const note = $("#return-note")?.value.trim() || "";

      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          await TSV_API.SinhVien.yeuCauTraPhong({
            ngayTraPhongDuKien: leaveDate || null,
            lyDoTraPhong: reason,
            tenNganHang: bank,
            soTaiKhoanNhanCoc: stk,
            tenChuTaiKhoan: accName,
            ghiChuThem: note
          });
        }
        modalReturnRoom?.close();
        await refreshDashboardState();
        toast({
          type: "success",
          title: "Đã gửi yêu cầu trả phòng!",
          msg: "Thông tin trả phòng và tài khoản nhận hoàn cọc đã được chuyển sang Chủ trọ để kiểm tra và thanh lý."
        });
      } catch (err) {
        toast({ type: "error", title: "Lỗi gửi yêu cầu", msg: err.message });
      }
    };
  }

  // Nạp dữ liệu ban đầu
  function openStudentRenewModal(hd) {
    let dlg = document.getElementById("modal-student-renew-dynamic");
    if (!dlg) {
      dlg = document.createElement("dialog");
      dlg.id = "modal-student-renew-dynamic";
      dlg.className = "modal";
      dlg.style.maxWidth = "480px";
      dlg.innerHTML = `
        <div class="modal-head">
          <div class="row" style="gap:10px">
            <span class="icon-tile is-accent"><i data-lucide="calendar-plus"></i></span>
            <div>
              <h3 class="h3 mb-0">Yêu cầu gia hạn hợp đồng</h3>
              <p class="t-xs t-muted mb-0" id="sv-renew-subtitle"></p>
            </div>
          </div>
          <button type="button" class="btn btn-ghost btn-sm" id="sv-renew-close"><i data-lucide="x"></i></button>
        </div>
        <form id="sv-renew-form" class="modal-body stack" style="gap:14px">
          <div class="field">
            <label class="label">Thời hạn muốn gia hạn thêm (tháng)</label>
            <select class="select" id="sv-renew-months">
              <option value="3">3 tháng</option>
              <option value="6" selected>6 tháng</option>
              <option value="12">12 tháng (1 năm)</option>
              <option value="custom">Tự chọn ngày kết thúc mới</option>
            </select>
          </div>
          <div class="field" id="sv-renew-date-wrap" style="display:none">
            <label class="label">Ngày kết thúc mới đề xuất</label>
            <input type="date" class="input" id="sv-renew-enddate">
          </div>
          <div class="field">
            <label class="label">Ghi chú gửi Chủ trọ (không bắt buộc)</label>
            <textarea class="textarea" id="sv-renew-note" rows="3" placeholder="Ví dụ: Em muốn ở thêm 6 tháng giữ nguyên giá thuê..."></textarea>
          </div>
          <div class="modal-foot" style="padding:0;border:0;justify-content:flex-end;gap:8px">
            <button type="button" class="btn btn-ghost btn-sm" id="sv-renew-cancel">Đóng</button>
            <button type="submit" class="btn btn-primary btn-sm"><i data-lucide="send"></i>Gửi yêu cầu gia hạn</button>
          </div>
        </form>
      `;
      document.body.appendChild(dlg);
      dlg.querySelector("#sv-renew-close").onclick = () => dlg.close();
      dlg.querySelector("#sv-renew-cancel").onclick = () => dlg.close();
      dlg.querySelector("#sv-renew-months").onchange = (ev) => {
        dlg.querySelector("#sv-renew-date-wrap").style.display = ev.target.value === "custom" ? "block" : "none";
      };
      dlg.querySelector("#sv-renew-form").onsubmit = async (ev) => {
        ev.preventDefault();
        const mVal = dlg.querySelector("#sv-renew-months").value;
        const endDateVal = dlg.querySelector("#sv-renew-enddate").value;
        const noteVal = dlg.querySelector("#sv-renew-note").value.trim();
        if (mVal === "custom" && !endDateVal) {
          toast({ type: "warning", title: "Thiếu ngày kết thúc", msg: "Vui lòng chọn ngày kết thúc mới đề xuất." });
          return;
        }
        try {
          await TSV_API.SinhVien.yeuCauGiaHanHopDong({
            soThangGiaHan: mVal === "custom" ? null : Number(mVal),
            ngayKetThucMoi: mVal === "custom" ? endDateVal : null,
            ghiChu: noteVal || null
          });
          dlg.close();
          await refreshDashboardState();
          toast({
            type: "success",
            title: "Đã gửi yêu cầu gia hạn!",
            msg: "Yêu cầu gia hạn của bạn đã được chuyển tới Chủ trọ xem xét."
          });
        } catch (err) {
          toast({ type: "error", title: "Lỗi gửi yêu cầu", msg: err.message });
        }
      };
    }
    dlg.querySelector("#sv-renew-subtitle").textContent = `HĐ #${hd.maHopDong || hd.id} · Hết hạn hiện tại: ${fmtDateVN(hd.ngayKetThuc)}`;
    dlg.querySelector("#sv-renew-note").value = "";
    dlg.showModal();
    if (window.lucide) lucide.createIcons();
  }

  const { dashData, inqList } = await fetchDashboardAndAppointments();
  bindStudentDashboard(dashData, inqList);

  // Tải phòng đã lưu & phòng đang cho thuê từ CSDL thật
  try {
    if (window.TSV_API) {
      const recRes = await TSV_API.PhongTro.timKiem({ soLuong: 3, sapXep: "xem_nhieu" });
      const recList = recRes?.duLieu?.danhSach || recRes?.danhSach || [];
      if ($("#student-recommended-grid")) {
        $("#student-recommended-grid").innerHTML = recList.length
          ? recList.map(r => roomCard(r)).join("")
          : `<p class="t-muted" style="grid-column:1/-1">Hiện chưa có phòng trọ nào đang hiển thị.</p>`;
      }

      if (TSV_API.isAuthenticated()) {
        const favRes = await TSV_API.PhongTro.getYeuThich();
        const favItems = favRes?.duLieu || favRes?.danhSach || [];
        const favRooms = favItems.map(x => x.phongTro || x).filter(Boolean);
        if ($("#stat-fav-count")) $("#stat-fav-count").textContent = String(favRooms.length);
        if ($("#student-saved-grid")) {
          $("#student-saved-grid").innerHTML = favRooms.length
            ? favRooms.slice(0, 3).map(r => roomCard(r)).join("")
            : `<p class="t-muted" style="grid-column:1/-1">Bạn chưa lưu phòng trọ nào.</p>`;
        }
      }
      refreshIcons();
    }
  } catch (err) {
    console.warn("Lỗi tải phòng dashboard sinh viên:", err);
  }

  // Mở đúng tab từ URL (?tab=procedures#student-contracts-archive, ?tab=reports, ?tab=inquiries)
  const urlParams = new URLSearchParams(window.location.search);
  const initialTab = urlParams.get("tab") || "overview";
  switchTab(initialTab);

  if (window.location.hash === "#student-contracts-archive") {
    switchTab("procedures");
    setTimeout(() => {
      $("#student-contracts-archive")?.scrollIntoView({ behavior: "smooth", block: "start" });
    }, 180);
  }

  refreshIcons();
})();
