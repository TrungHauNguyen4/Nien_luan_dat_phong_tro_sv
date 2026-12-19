(async function () {
  const {
    $, $$, ic, esc, refreshIcons, fmtShort, fmtVND, badge, timeAgo, toast, confirm, img,
    fmtDateVN, toInputDate, addMonthsInputDate, parseLocalDate
  } = TSV;

  let roomsData = [];
  let trashRoomsData = [];
  let contractsData = [];
  let rentedRoomsData = [];
  let landlordChats = [];
  let selectedLlChatId = null;
  let activeLlChatFilter = "all";
  let llChatPhotoUrl = "";
  let llChatPhotoName = "";
  let llRenderedChatSig = "";
  let isSendingLlMsg = false;
  let llCountdownTimerId = null;

  let activeFilter = "";
  let activeContractFilter = "";
  let searchQuery = "";
  let activeType = "";
  let activeSort = "id-asc";
  let editingRoomId = null;

  const urlParams = new URLSearchParams(window.location.search);
  if (urlParams.get("q")) {
    searchQuery = urlParams.get("q").trim().toLowerCase();
    if ($("#room-search")) $("#room-search").value = urlParams.get("q").trim();
  }

  const tbody = $("#rooms-table-body");
  const tabs = $("#room-status-tabs");
  const statusModal = $("#quick-status-dialog");
  const checkoutModal = $("#checkout-room-dialog");
  const contractModal = $("#dialog-landlord-contract");
  const contractsTbody = $("#contracts-table-body");
  const contractTabs = $("#contract-status-tabs");

  let activeCheckoutDeposit = 0;
  let activeCheckoutInitElec = 0;
  let activeCheckoutInitWater = 0;
  let activeCheckoutUnitElec = 3500;
  let activeCheckoutUnitWater = 15000;
  let activeContractId = null;
  let activeContractDetail = null;

  async function loadRooms() {
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.ChuTro.getPhongTros();
        const items = Array.isArray(res) ? res : (res?.danhSach || res?.duLieu || []);
        roomsData = Array.isArray(items) ? items.map(r => TSV.normalizeRoom(r)) : [];
      }
    } catch (err) {
      console.warn("Lỗi tải danh sách phòng của chủ trọ từ API:", err);
    }
    updateCounts();
    renderTable();
  }

  async function loadTrashRooms() {
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.ChuTro.getPhongTroThungRac();
        const items = Array.isArray(res) ? res : (res?.duLieu || []);
        trashRoomsData = Array.isArray(items) ? items.map(r => TSV.normalizeRoom(r)) : [];
      }
    } catch (err) {
      console.warn("Lỗi tải thùng rác phòng trọ từ API:", err);
      trashRoomsData = [];
    }
    if ($("#count-trash")) $("#count-trash").textContent = trashRoomsData.length;
    if (activeFilter === "trash") renderTable();
  }

  async function loadContracts() {
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.ChuTro.getHopDongs();
        contractsData = Array.isArray(res?.duLieu) ? res.duLieu : (Array.isArray(res) ? res : []);
      }
    } catch (err) {
      console.warn("Lỗi tải danh sách hợp đồng của chủ trọ:", err);
      contractsData = [];
    }
    updateContractCounts();
    renderContractsTable();
    updateCounts();
    renderTable();
  }

  async function loadRentedRooms() {
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.ChuTro.getPhongDangThue();
        rentedRoomsData = Array.isArray(res?.duLieu) ? res.duLieu : (Array.isArray(res) ? res : []);
      }
    } catch (err) {
      console.warn("Lỗi tải danh sách phòng đang cho thuê:", err);
      rentedRoomsData = [];
    }
    renderRentedRooms();
  }

  function initialsFromName(name) {
    const parts = String(name || "SV").trim().split(/\s+/).filter(Boolean);
    if (!parts.length) return "SV";
    if (parts.length === 1) return parts[0].substring(0, 2).toUpperCase();
    return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
  }

  function renderRentedRooms() {
    const grid = $("#rented-rooms-grid");
    
    // Đồng bộ nếu contractsData có hợp đồng hiệu lực nhưng API phong-dang-thue chưa nạp kịp
    let activeList = Array.isArray(rentedRoomsData) ? [...rentedRoomsData] : [];
    if (activeList.length === 0 && Array.isArray(contractsData) && contractsData.length > 0) {
      const activeHds = contractsData.filter(c => c.trangThai === "DaKy" && c.chuTroDaKy);
      if (activeHds.length > 0) {
        activeList = activeHds.map(h => ({
          giaThueThang: h.giaThueThang || h.giaThue || 0,
          tienDatCoc: h.tienDatCoc || 0,
          soPhanAnhDangMo: 0
        }));
      }
    }

    const count = activeList.length;
    const totalRev = activeList.reduce((s, r) => s + Number(r.giaThueThang || 0), 0);
    const totalDep = activeList.reduce((s, r) => s + Number(r.tienDatCoc || 0), 0);
    const openIssues = landlordChats.filter(t => !isLlTicketResolved(t)).length
      || activeList.reduce((s, r) => s + Number(r.soPhanAnhDangMo || 0), 0);

    if ($("#head-rented-count")) $("#head-rented-count").textContent = count;
    if ($("#rented-kpi-count")) $("#rented-kpi-count").textContent = `${count} phòng`;
    if ($("#rented-kpi-revenue")) {
      $("#rented-kpi-revenue").innerHTML = count > 0 
        ? `${fmtVND(totalRev)} <span class="t-xs t-muted" style="font-size:12px;font-weight:normal;display:block;margin-top:2px">(${count} phòng đang thuê)</span>`
        : `0 đ <span class="t-xs t-muted" style="font-size:12px;font-weight:normal;display:block;margin-top:2px">(Chưa phát sinh phòng thuê)</span>`;
    }
    if ($("#rented-kpi-deposit")) {
      $("#rented-kpi-deposit").innerHTML = count > 0
        ? `${fmtVND(totalDep)} <span class="t-xs t-muted" style="font-size:12px;font-weight:normal;display:block;margin-top:2px">(Cọc bảo đảm HĐ)</span>`
        : `0 đ <span class="t-xs t-muted" style="font-size:12px;font-weight:normal;display:block;margin-top:2px">(Chưa có tiền cọc)</span>`;
    }
    if ($("#rented-kpi-issues")) $("#rented-kpi-issues").textContent = `${openIssues} mục`;

    if (!grid) return;
    if (count === 0) {
      grid.innerHTML = `
        <div class="card p-8 text-center state" style="grid-column:1/-1">
          <div class="state__icon"><i data-lucide="key-round"></i></div>
          <h3>Hiện chưa có phòng nào đang cho thuê</h3>
          <p class="t-muted">Khi Chủ trọ ký xác nhận hợp đồng với sinh viên, phòng đang thuê sẽ hiển thị đầy đủ hồ sơ người thuê, chỉ số điện nước và nút nhắn tin trực tiếp tại đây.</p>
        </div>
      `;
      refreshIcons();
      return;
    }

    grid.innerHTML = rentedRoomsData.map(item => {
      const startD = fmtDateVN(item.ngayBatDau);
      const endD = fmtDateVN(item.ngayKetThuc);
      const daysLeft = Number(item.soNgayConLai ?? 0);
      const daysBadgeClass = daysLeft < 0 ? "badge-error" : (daysLeft <= 30 ? "badge-pending" : "badge-available");
      const daysLabel = daysLeft < 0 ? `Quá hạn ${Math.abs(daysLeft)} ngày` : `Còn ${daysLeft} ngày`;
      const payDayStr = `Ngày ${String(item.ngayDongTienHangThang || 5).padStart(2, "0")}`;
      const openTickets = Number(item.soPhanAnhDangMo || 0);
      const tenantName = item.hoTenSinhVien || item.hoTenNguoiThue || "Người thuê";
      const tenantPhone = item.soDienThoaiSinhVien || item.soDienThoaiNguoiThue || "--";

      return `
        <article class="rented-card">
          <div class="rented-card__head">
            <img src="${esc(img(item.anhDaiDienPhong || 1))}" class="rented-card__thumb" alt="${esc(item.tieuDePhong || item.phongTroId)}">
            <div style="flex:1;min-width:0">
              <div class="row-between" style="gap:8px;flex-wrap:wrap;margin-bottom:4px">
                <div class="row" style="gap:6px;align-items:center">
                  <code class="code">${esc(item.phongTroId)}</code>
                  <span class="badge badge-rented">Đang cho thuê</span>
                </div>
                <span class="badge ${daysBadgeClass}" style="font-size:11px">${esc(daysLabel)}</span>
              </div>
              <strong class="t-truncate" style="display:block;font-size:15px" title="${esc(item.tieuDePhong || "")}">${esc(item.tieuDePhong || item.phongTroId)}</strong>
              <span class="t-xs t-muted t-truncate" style="display:block">${esc(item.phuongXa || item.diaChiPhong || "")} · ${item.dienTich || 0} m²</span>
            </div>
          </div>

          <div class="rented-card__body">
            <!-- Thông tin người đang thuê -->
            <div class="rented-card__tenant">
              <span class="avatar is-accent">${esc(initialsFromName(tenantName))}</span>
              <div style="flex:1;min-width:0">
                <div class="row-between" style="gap:6px;flex-wrap:wrap">
                  <strong style="font-size:14px">${esc(tenantName)}</strong>
                  <span class="badge ${item.daKhaiBaoCt01 ? "badge-available" : "badge-pending"}" style="font-size:10.5px">
                    ${item.daKhaiBaoCt01 ? "Đã khai CT01" : "Thiếu CT01"}
                  </span>
                </div>
                <div class="t-xs t-muted mt-1">
                  SĐT: <strong class="t-strong">${esc(tenantPhone)}</strong>
                  ${item.soCCCD ? ` · CCCD: <strong>${esc(item.soCCCD)}</strong>` : ""}
                </div>
                ${(item.tenTruong || item.maSoSinhVien) ? `
                  <div class="t-xs t-muted t-truncate">${esc(item.tenTruong || "")}${item.maSoSinhVien ? ` (${esc(item.maSoSinhVien)})` : ""}</div>
                ` : ""}
              </div>
            </div>

            <!-- Thông số Hợp đồng & Điện nước -->
            <div class="rented-card__metrics">
              <div class="rented-metric">
                <span>Mã HĐ &amp; Thời hạn thuê</span>
                <strong>#${esc(item.maHopDong || item.hopDongId)}</strong>
                <div class="t-xs t-muted">${startD} → ${endD}</div>
              </div>
              <div class="rented-metric">
                <span>Tiền thuê &amp; Tiền cọc</span>
                <strong style="color:var(--c-accent-700)">${fmtVND(item.giaThueThang)}/tháng</strong>
                <div class="t-xs t-muted">Cọc: ${fmtVND(item.tienDatCoc)} · Đóng ${payDayStr}</div>
              </div>
              <div class="rented-metric">
                <span>Công tơ Điện bàn giao</span>
                <strong>${item.chiSoDienBanDau ?? 0} kWh</strong>
                <div class="t-xs t-muted">Đơn giá: ${fmtVND(item.donGiaDien || 3500)}/kWh</div>
              </div>
              <div class="rented-metric">
                <span>Đồng hồ Nước bàn giao</span>
                <strong>${item.chiSoNuocBanDau ?? 0} m³</strong>
                <div class="t-xs t-muted">Đơn giá: ${fmtVND(item.donGiaNuoc || 15000)}/m³</div>
              </div>
            </div>

            ${item.daNiemPhongBlockchain ? `
              <div class="card card-inset p-2 mb-2" style="background:#f0fdf4;border:1px solid #86efac;border-radius:8px">
                <div class="row-between" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:6px">
                  <div class="row" style="gap:6px;align-items:center">
                    <span class="badge badge-success" style="font-size:11px">
                      <i data-lucide="shield-check" class="i-xs"></i>Đã chứng thực điện tử
                    </span>
                    ${item.blockchainBlockNumber ? `<span class="t-xs t-muted">Số lưu trữ: #${item.blockchainBlockNumber}</span>` : ""}
                  </div>
                  <div class="row" style="gap:6px;align-items:center">
                    ${item.duongDanFilePdf ? `
                      <a href="${(window.TSV && TSV.img) ? TSV.img(item.duongDanFilePdf) : item.duongDanFilePdf}" target="_blank" rel="noopener" class="btn btn-secondary btn-xs" title="Tải tệp PDF đã chứng thực">
                        <i data-lucide="file-down" class="i-xs"></i>Tệp PDF
                      </a>
                    ` : ""}
                  </div>
                </div>
              </div>
            ` : ""}

            ${item.coYeuCauGiaHan ? `
              <div class="p-2 card" style="background:#EEF2FF;border:1px solid #A5B4FC;font-size:12px;color:#3730A3">
                <i data-lucide="calendar-plus" class="i-xs"></i>
                <strong>Khách xin gia hạn hợp đồng:</strong> Đến ${fmtDateVN(item.yeuCauGiaHan?.ngayKetThucDeXuat)}${item.yeuCauGiaHan?.soThangGiaHan ? ` (${item.yeuCauGiaHan.soThangGiaHan} tháng)` : ""}${item.yeuCauGiaHan?.ghiChuSinhVien ? ` — ${esc(item.yeuCauGiaHan.ghiChuSinhVien)}` : ""}
              </div>
            ` : ""}

            ${item.coYeuCauTraPhong ? `
              <div class="p-2 card" style="background:#FFFBEB;border:1px solid #FCD34D;font-size:12px;color:#92400E">
                <i data-lucide="door-open" class="i-xs"></i>
                <strong>Khách báo trả phòng:</strong> Dự kiến ${fmtDateVN(item.yeuCauTraPhong?.ngayTraPhongDuKien)} — ${esc(item.yeuCauTraPhong?.lyDoTraPhong || "")}
              </div>
            ` : ""}

            ${openTickets > 0 ? `
              <div class="p-2 card row-between" style="background:#FEF2F2;border:1px solid #FECACA;font-size:12px;color:#991B1B">
                <span><i data-lucide="alert-circle" class="i-xs"></i> Đang có <strong>${openTickets} phản ánh / tin nhắn</strong> cần xử lý</span>
                <button type="button" class="btn btn-ghost btn-sm" style="height:24px;padding:0 8px;color:#991B1B" data-chat-rented-room="${esc(item.phongTroId)}">Mở chat ngay</button>
              </div>
            ` : ""}
          </div>

          <div class="rented-card__foot">
            <div class="row-wrap" style="gap:6px">
              <button type="button" class="btn btn-primary btn-sm" data-chat-rented-room="${esc(item.phongTroId)}">
                <i data-lucide="message-circle"></i>Nhắn tin người thuê
              </button>
              <button type="button" class="btn btn-secondary btn-sm" data-open-rented-hd="${esc(item.hopDongId)}">
                <i data-lucide="file-text"></i>Hồ sơ HĐ
              </button>
              ${!item.coYeuCauTraPhong ? `
                <button type="button" class="btn ${item.coYeuCauGiaHan ? "btn-primary" : "btn-secondary"} btn-sm" data-renew-rented-hd="${esc(item.hopDongId)}">
                  <i data-lucide="calendar-plus"></i>${item.coYeuCauGiaHan ? "Duyệt gia hạn" : "Gia hạn HĐ"}
                </button>
              ` : ""}
            </div>
            <button type="button" class="btn ${item.coYeuCauTraPhong ? "btn-accent" : "btn-secondary"} btn-sm"
              ${item.coYeuCauGiaHan ? `
              <div class="p-2 card" style="background:#EEF2FF;border:1px solid #A5B4FC;font-size:12px;color:#3730A3">
                <i data-lucide="calendar-plus" class="i-xs"></i>
                <strong>Khách xin gia hạn hợp đồng:</strong> Đến ${fmtDateVN(item.yeuCauGiaHan?.ngayKetThucDeXuat)}${item.yeuCauGiaHan?.soThangGiaHan ? ` (${item.yeuCauGiaHan.soThangGiaHan} tháng)` : ""}${item.yeuCauGiaHan?.ghiChuSinhVien ? ` — ${esc(item.yeuCauGiaHan.ghiChuSinhVien)}` : ""}
              </div>
            ` : ""}

            ${item.coYeuCauTraPhong ? `data-checkout-rented-room="${esc(item.phongTroId)}" data-checkout-rented-hd="${esc(item.hopDongId)}" title="Khách đã gửi yêu cầu trả phòng: Tiến hành nghiệm thu &amp; hoàn cọc"` : `disabled title="Sinh viên đang thuê chưa gửi yêu cầu trả phòng trên hệ thống" style="opacity:0.65;cursor:not-allowed"`}>
              <i data-lucide="${item.coYeuCauTraPhong ? "receipt" : "clock"}"></i>${item.coYeuCauTraPhong ? "Xử lý trả phòng" : "Chờ khách báo trả"}
            </button>
          </div>
        </article>
      `;
    }).join("");

    $$("[data-chat-rented-room]", grid).forEach(btn => {
      btn.onclick = () => openLandlordDirectChatByRoom(btn.dataset.chatRentedRoom);
    });
    $$("[data-open-rented-hd]", grid).forEach(btn => {
      btn.onclick = () => openContractModalById(btn.dataset.openRentedHd);
    });
    $$("[data-renew-rented-hd]", grid).forEach(btn => {
      btn.onclick = () => openLandlordRenewModal(btn.dataset.renewRentedHd);
    });
    $$("[data-checkout-rented-room]", grid).forEach(btn => {
      btn.onclick = () => openCheckoutModal(btn.dataset.checkoutRentedRoom, btn.dataset.checkoutRentedHd);
    });

    refreshIcons();
  }

  function updateCounts() {
    roomsData.forEach(r => {
      const activeHd = contractsData.find(c => c.phongTroId === r.id && c.trangThai === "DaKy" && c.chuTroDaKy);
      if (activeHd) {
        r.status = "rented";
      }
    });
    const total = roomsData.length;
    const avail = roomsData.filter(r => r.status === "available").length;
    const rented = roomsData.filter(r => r.status === "rented").length;
    const repair = roomsData.filter(r => r.status === "maintenance").length;

    if ($("#count-all")) $("#count-all").textContent = total;
    if ($("#count-available")) $("#count-available").textContent = avail;
    if ($("#count-rented")) $("#count-rented").textContent = rented;
    if ($("#count-repair")) $("#count-repair").textContent = repair;
    if ($("#count-trash")) $("#count-trash").textContent = trashRoomsData.length;
  }

  function updateContractCounts() {
    const allCount = contractsData.length;
    const pendingCount = contractsData.filter(c => c.trangThai === "ChoKy" || (!c.chuTroDaKy && c.trangThai !== "DaChamDut")).length;
    const activeCount = contractsData.filter(c => c.trangThai === "DaKy" && c.chuTroDaKy).length;
    const endedCount = contractsData.filter(c => c.trangThai === "DaChamDut").length;
    const blockchainCount = contractsData.filter(c => c.daNiemPhongBlockchain).length;

    if ($("#count-hd-all")) $("#count-hd-all").textContent = allCount;
    if ($("#count-hd-pending")) $("#count-hd-pending").textContent = pendingCount;
    if ($("#count-hd-active")) $("#count-hd-active").textContent = activeCount;
    if ($("#count-hd-ended")) $("#count-hd-ended").textContent = endedCount;
    if ($("#count-hd-blockchain")) $("#count-hd-blockchain").textContent = blockchainCount;
  }

  function filterRooms() {
    const isTrash = activeFilter === "trash";
    const source = isTrash ? trashRoomsData : roomsData;
    return source.filter(r => {
      if (activeFilter && !isTrash && r.status !== activeFilter) return false;
      if (activeType && r.type !== activeType) return false;
      if (searchQuery) {
        const hit = (r.maPhong || "").toLowerCase().includes(searchQuery) ||
                    (r.id || "").toLowerCase().includes(searchQuery) ||
                    (r.title || "").toLowerCase().includes(searchQuery) ||
                    (r.ward || "").toLowerCase().includes(searchQuery);
        if (!hit) return false;
      }
      return true;
    }).sort((a, b) => {
      if (activeSort === "price-asc") return a.price - b.price;
      if (activeSort === "price-desc") return b.price - a.price;
      if (activeSort === "area-desc") return b.area - a.area;
      return (a.maPhong || a.id || "").localeCompare(b.maPhong || b.id || "");
    });
  }

  function renderTable() {
    if (!tbody) return;
    const isTrash = activeFilter === "trash";
    const list = filterRooms();
    const totalCount = isTrash ? trashRoomsData.length : roomsData.length;
    if ($("#table-summary-count")) {
      $("#table-summary-count").textContent = isTrash
        ? `Hiển thị ${list.length} trong số ${trashRoomsData.length} phòng trong Thùng rác`
        : `Hiển thị ${list.length} trong số ${roomsData.length} phòng`;
    }

    const btnEmptyTrash = $("#btn-empty-trash");
    if (btnEmptyTrash) {
      btnEmptyTrash.style.display = (isTrash && trashRoomsData.length > 0) ? "inline-flex" : "none";
      btnEmptyTrash.onclick = handleEmptyTrash;
    }

    if (list.length === 0) {
      tbody.innerHTML = `
        <tr>
          <td colspan="8" style="text-align:center;padding:var(--s-8)">
            <div class="state">
              <div class="state__icon"><i data-lucide="${isTrash ? "trash" : "door-closed"}"></i></div>
              <h3>${isTrash ? "Thùng rác đang trống" : "Không tìm thấy phòng phù hợp"}</h3>
              <p>${isTrash ? "Hiện tại không có phòng trọ nào nằm trong thùng rác." : "Không có phòng nào thỏa mãn điều kiện lọc. Thử thay đổi từ khóa hoặc bộ lọc trạng thái."}</p>
            </div>
          </td>
        </tr>
      `;
      refreshIcons();
      return;
    }

    tbody.innerHTML = list.map(r => {
      if (isTrash) {
        return `
          <tr data-row-id="${esc(r.id)}">
            <td data-label="Phòng" class="cell-full">
              <div class="cell-room">
                <img src="${img((r.images && r.images[0]) || 1)}" alt="">
                <div>
                  <code class="code">${esc(r.maPhong || r.id)}</code>
                  <strong class="t-truncate" style="display:block;max-width:220px" title="${esc(r.title)}">${esc(r.title)}</strong>
                  <span class="t-xs t-muted">${esc(r.type)}</span>
                </div>
              </div>
            </td>
            <td data-label="Khu vực" style="white-space:nowrap;min-width:115px">${esc(r.ward || "--")}</td>
            <td data-label="Giá thuê" class="t-price">${fmtShort(r.price)}</td>
            <td data-label="Diện tích"><strong>${r.area} m²</strong></td>
            <td data-label="Trạng thái phòng">
              <span class="badge badge-neutral" style="color:var(--c-error)"><i data-lucide="trash" class="i-xs" style="margin-right:2px"></i>Đã xóa tạm</span>
            </td>
            <td data-label="Tin đăng">
              <span class="badge badge-neutral">Đã gỡ tin</span>
            </td>
            <td data-label="Cập nhật" class="t-xs t-muted">${timeAgo(r.posted)}</td>
            <td data-label="Thao tác" class="cell-actions" style="text-align:right">
              <div class="row" style="justify-content:flex-end;gap:6px">
                <button type="button" class="btn btn-secondary btn-sm" data-restore-room="${esc(r.id)}" title="Khôi phục phòng về danh sách hoạt động">
                  <i data-lucide="rotate-ccw"></i>Khôi phục
                </button>
                <button type="button" class="btn btn-ghost btn-sm" data-permanent-del-room="${esc(r.id)}" style="color:var(--c-error)" title="Xóa vĩnh viễn khỏi CSDL">
                  <i data-lucide="trash-2"></i>Xóa vĩnh viễn
                </button>
              </div>
            </td>
          </tr>
        `;
      }

      const hasListing = Boolean(r.tinDangId || (r.trangThaiTinDang !== undefined && r.trangThaiTinDang !== null));
      let listingStatus = TSV.mapListingStatus(r.trangThaiTinDang) || "active";
      if (r.status === "maintenance" && (listingStatus === "active" || !r.trangThaiTinDang)) {
        listingStatus = "stopped";
      }
      const activeHd = contractsData.find(c => c.phongTroId === r.id && c.trangThai !== "DaChamDut");
      const isRented = r.status === "rented" || Boolean(activeHd && activeHd.trangThai === "DaKy" && activeHd.chuTroDaKy);
      if (isRented) r.status = "rented";
      const hdBtnBadge = activeHd && !activeHd.chuTroDaKy && activeHd.soBuocSinhVienHoanThanh === 3
        ? `<span class="badge badge-pending" style="margin-left:4px;padding:1px 6px;font-size:10px">Chờ ký</span>`
        : "";
      const returnReqBadge = activeHd?.coYeuCauTraPhong
        ? `<div style="margin-top:4px"><span class="badge badge-pending" style="font-size:10.5px"><i data-lucide="door-open" class="i-xs"></i>Khách báo trả phòng</span></div>`
        : "";
      const canCheckoutRoom = isRented;

      return `
        <tr data-row-id="${esc(r.id)}">
          <td data-label="Phòng" class="cell-full">
            <div class="cell-room">
              <img src="${img((r.images && r.images[0]) || 1)}" alt="">
              <div>
                <code class="code">${esc(r.maPhong || r.id)}</code>
                <strong class="t-truncate" style="display:block;max-width:220px" title="${esc(r.title)}"><a href="room-detail.html?id=${encodeURIComponent(r.id)}">${esc(r.title)}</a></strong>
                <span class="t-xs t-muted">${esc(r.type)}</span>
              </div>
            </div>
          </td>
          <td data-label="Khu vực" style="white-space:nowrap;min-width:115px">${esc(r.ward || "--")}</td>
          <td data-label="Giá thuê" class="t-price">${fmtShort(r.price)}</td>
          <td data-label="Diện tích"><strong>${r.area} m²</strong></td>
          <td data-label="Trạng thái phòng">
            ${isRented ? `
              <span class="badge badge-rented" title="Phòng đang có hợp đồng thuê có hiệu lực, không thể chuyển trạng thái thủ công">
                <i data-lucide="key-round" class="i-xs"></i>Đã thuê
              </span>
            ` : `
              <button type="button" class="btn btn-ghost btn-sm" data-change-status="${esc(r.id)}" title="Nhấn để đổi trạng thái">
                ${badge(r.status)}
                <i data-lucide="chevron-down" class="i-sm" style="margin-left:2px"></i>
              </button>
            `}
            ${returnReqBadge}
          </td>
          <td data-label="Tin đăng">
            ${hasListing ? `<a href="landlord-listings.html?id=${encodeURIComponent(r.id)}">${badge(listingStatus)}</a>` : '<span class="badge badge-neutral">Chưa có tin</span>'}
          </td>
          <td data-label="Cập nhật" class="t-xs t-muted">${timeAgo(r.posted)}</td>
          <td data-label="Thao tác" class="cell-actions" style="text-align:right">
            ${canCheckoutRoom ? `
              <button type="button" class="btn btn-ghost btn-sm" data-chat-room-row="${esc(r.id)}" title="Nhắn tin trực tiếp với người đang thuê">
                <i data-lucide="message-circle"></i>Nhắn tin
              </button>
            ` : ""}
            <button type="button" class="btn btn-ghost btn-sm" data-view-contract="${esc(r.id)}" title="Xem hồ sơ & Ký hợp đồng">
              <i data-lucide="file-check-2"></i>Hợp đồng${hdBtnBadge}
            </button>
            ${canCheckoutRoom ? `
              <button type="button" class="btn ${activeHd?.coYeuCauTraPhong ? "btn-accent" : "btn-secondary"} btn-sm"
                ${activeHd?.coYeuCauTraPhong ? `data-checkout-room="${esc(r.id)}" title="Khách đã gửi yêu cầu trả phòng: Tiến hành nghiệm thu & hoàn cọc"` : `disabled title="Sinh viên chưa gửi yêu cầu trả phòng trên hệ thống" style="opacity:0.65;cursor:not-allowed"`}>
                <i data-lucide="${activeHd?.coYeuCauTraPhong ? "receipt" : "clock"}"></i>${activeHd?.coYeuCauTraPhong ? "Xử lý trả phòng" : "Chờ khách báo trả"}
              </button>
            ` : ""}
            <a href="room-detail.html?id=${encodeURIComponent(r.id)}" class="btn btn-ghost btn-icon" title="Xem trên web công khai"><i data-lucide="eye"></i></a>
            ${isRented ? `
              <a href="landlord-room-form.html?id=${encodeURIComponent(r.id)}" class="btn btn-ghost btn-icon" title="Xem chi tiết phòng (Đang khóa sửa do có người thuê)" style="opacity:0.75"><i data-lucide="file-text"></i></a>
              <button type="button" class="btn btn-ghost btn-icon" disabled style="opacity:0.35;cursor:not-allowed" title="Phòng đang có người thuê, vui lòng thanh lý trả phòng trước khi xóa"><i data-lucide="trash-2"></i></button>
            ` : `
              <a href="landlord-room-form.html?id=${encodeURIComponent(r.id)}" class="btn btn-ghost btn-icon" title="Chỉnh sửa"><i data-lucide="file-pen"></i></a>
              <button type="button" class="btn btn-ghost btn-icon" data-del-room="${esc(r.id)}" style="color:var(--c-error)" title="Xóa phòng"><i data-lucide="trash-2"></i></button>
            `}
          </td>
        </tr>
      `;
    }).join("");

    $$("[data-restore-room]").forEach(btn => {
      btn.onclick = () => handleRestoreRoom(btn.dataset.restoreRoom);
    });

    $$("[data-permanent-del-room]").forEach(btn => {
      btn.onclick = () => handlePermanentDeleteRoom(btn.dataset.permanentDelRoom);
    });

    $$("[data-chat-room-row]").forEach(btn => {
      btn.onclick = () => openLandlordDirectChatByRoom(btn.dataset.chatRoomRow);
    });

    $$("[data-checkout-room]").forEach(btn => {
      btn.onclick = () => openCheckoutModal(btn.dataset.checkoutRoom);
    });

    $$("[data-change-status]").forEach(btn => {
      btn.onclick = () => {
        editingRoomId = btn.dataset.changeStatus;
        const r = roomsData.find(x => x.id === editingRoomId);
        if (!r || !statusModal) return;
        $("#dialog-room-name").textContent = `${r.maPhong || r.id} — ${r.title}`;
        $("#sel-quick-status").value = r.status;
        statusModal.showModal();
      };
    });

    $$("[data-del-room]").forEach(btn => {
      btn.onclick = () => handleDeleteRoom(btn.dataset.delRoom);
    });

    $$("[data-view-contract]").forEach(btn => {
      btn.onclick = () => openContractModalByRoom(btn.dataset.viewContract);
    });

    refreshIcons();
  }

  function renderContractsTable() {
    if (!contractsTbody) return;
    let list = contractsData.slice();
    if (activeContractFilter === "ChoKy") {
      list = list.filter(c => c.trangThai !== "DaChamDut" && !c.chuTroDaKy);
    } else if (activeContractFilter === "DaKy") {
      list = list.filter(c => c.trangThai === "DaKy" && c.chuTroDaKy);
    } else if (activeContractFilter === "DaChamDut") {
      list = list.filter(c => c.trangThai === "DaChamDut");
    } else if (activeContractFilter === "Blockchain") {
      list = list.filter(c => c.daNiemPhongBlockchain);
    }

    if (list.length === 0) {
      contractsTbody.innerHTML = `
        <tr>
          <td colspan="7" style="text-align:center;padding:var(--s-6)">
            <div class="state" style="padding:18px">
              <div class="state__icon"><i data-lucide="file-signature"></i></div>
              <h3>Chưa có hồ sơ hợp đồng nào</h3>
              <p>Khi người thuê đặt lịch hẹn, thỏa thuận và khởi tạo hồ sơ hợp đồng (3 biểu mẫu), toàn bộ hợp đồng sẽ hiển thị và lưu trữ tại đây để bạn kiểm tra, ký xác nhận và in ra giấy.</p>
            </div>
          </td>
        </tr>
      `;
      refreshIcons();
      return;
    }

    contractsTbody.innerHTML = list.map(c => {
      const startD = fmtDateVN(c.ngayBatDau);
      const endD = fmtDateVN(c.ngayKetThuc);
      const stepsDone = c.soBuocSinhVienHoanThanh ?? ((c.daKhaiBaoCt01 ? 1 : 0) + (c.daKySo ? 1 : 0) + (c.sinhVienDaKyBanGiao ? 1 : 0));

      let statusHtml = "";
      if (c.trangThai === "DaChamDut") {
        const renewNote = c.thongTinGiaHan?.daGiaHanSangMa
          ? `<span class="t-xs" style="display:block;margin-top:3px;color:var(--c-primary)">Đã gia hạn sang: <strong>#${esc(c.thongTinGiaHan.daGiaHanSangMa)}</strong></span>`
          : "";
        const refundNote = c.bienBanThanhLy
          ? `<span class="t-xs t-muted" style="display:block;margin-top:3px">Hoàn cọc: <strong style="color:var(--c-success)">${fmtVND(c.bienBanThanhLy.tienCocHoanLai || 0)}</strong></span>`
          : "";
        statusHtml = `<span class="badge badge-expired"><i data-lucide="archive" class="i-xs"></i>${c.thongTinGiaHan?.daGiaHanSangMa ? "Đã gia hạn (Lưu trữ)" : "Đã thanh lý (Lưu trữ)"}</span>${renewNote}${refundNote}`;
      } else if (c.chuTroDaKy && c.daKySo) {
        const expRetD = c.yeuCauTraPhong?.ngayTraPhongDuKien ? fmtDateVN(c.yeuCauTraPhong.ngayTraPhongDuKien, "") : "";
        const expRenewD = c.yeuCauGiaHan?.ngayKetThucDeXuat ? fmtDateVN(c.yeuCauGiaHan.ngayKetThucDeXuat, "") : "";
        statusHtml = `<span class="badge badge-available"><i data-lucide="shield-check" class="i-xs"></i>Đang hiệu lực (Đã ký 2 bên)</span>` +
          (c.thongTinGiaHan?.laHopDongGiaHan ? `<div style="margin-top:4px"><span class="badge badge-neutral"><i data-lucide="repeat" class="i-xs"></i>Gia hạn lần ${Number(c.thongTinGiaHan.lanGiaHanThu || 1)} (từ #${esc(c.thongTinGiaHan.maHopDongGoc || "")})</span></div>` : "") +
          (c.coYeuCauGiaHan ? `<div style="margin-top:4px"><span class="badge badge-pending"><i data-lucide="calendar-plus" class="i-xs"></i>Khách xin gia hạn${expRenewD ? ` (đến ${expRenewD})` : ""}</span></div>` : "") +
          (c.coYeuCauTraPhong ? `<div style="margin-top:4px"><span class="badge badge-pending"><i data-lucide="door-open" class="i-xs"></i>Khách báo trả phòng${expRetD ? ` (${expRetD})` : ""}</span></div>` : "");
      } else if (stepsDone === 3 && !c.chuTroDaKy) {
        statusHtml = `<span class="badge badge-pending"><i data-lucide="pen-tool" class="i-xs"></i>Chờ Chủ trọ ký xác nhận</span>` +
          (c.thongTinGiaHan?.laHopDongGiaHan ? `<div style="margin-top:4px"><span class="badge badge-neutral"><i data-lucide="repeat" class="i-xs"></i>HĐ gia hạn từ #${esc(c.thongTinGiaHan.maHopDongGoc || "")}</span></div>` : "");
      } else {
        statusHtml = `<span class="badge badge-neutral"><i data-lucide="clock-3" class="i-xs"></i>Người thuê đang điền (${stepsDone}/3)</span>` +
          (c.thongTinGiaHan?.laHopDongGiaHan ? `<div style="margin-top:4px"><span class="badge badge-neutral"><i data-lucide="repeat" class="i-xs"></i>HĐ gia hạn từ #${esc(c.thongTinGiaHan.maHopDongGoc || "")}</span></div>` : "");
      }

      if (c.daNiemPhongBlockchain) {
        const shortDataHash = c.blockchainDataHash ? `${c.blockchainDataHash.slice(0, 8)}...${c.blockchainDataHash.slice(-6)}` : "";
        const shortTxHash = c.blockchainTxHash ? `${c.blockchainTxHash.slice(0, 8)}...${c.blockchainTxHash.slice(-6)}` : "";
        const verifyUrl = `verify-contract.html?hash=${encodeURIComponent(c.blockchainDataHash || c.blockchainTxHash || "")}`;

        statusHtml += `
          <div style="margin-top:6px;padding:6px 8px;background:var(--c-neutral-50,#f8fafc);border:1px solid var(--c-border,#e2e8f0);border-radius:6px;font-size:11px;line-height:1.4">
            <div style="display:flex;align-items:center;justify-content:space-between;gap:4px;margin-bottom:4px">
              <span class="badge badge-success" style="font-size:10px;padding:2px 6px" title="Hồ sơ đã được chứng thực số & niêm phong điện tử"><i data-lucide="shield-check" class="i-xs"></i>Đã chứng thực số</span>
              <a href="${verifyUrl}" target="_blank" rel="noopener noreferrer" class="t-accent" style="font-weight:600;display:inline-flex;align-items:center;gap:2px;text-decoration:none" title="Tra cứu trực tiếp tính nguyên vẹn">
                <i data-lucide="external-link" style="width:11px;height:11px"></i>Tra cứu
              </a>
            </div>
            ${c.blockchainDataHash ? `
              <div style="display:flex;align-items:center;justify-content:space-between;gap:4px;margin-top:2px" title="Mã bảo mật văn bản (Data Hash)">
                <span class="t-muted">Mã bảo mật:</span>
                <span style="display:inline-flex;align-items:center;gap:3px">
                  <code class="code" style="font-size:10.5px;padding:1px 4px">${esc(shortDataHash)}</code>
                  <button type="button" class="btn btn-ghost btn-icon btn-xs" data-copy-val="${esc(c.blockchainDataHash)}" data-copy-label="mã bảo mật văn bản" title="Sao chép mã bảo mật" style="padding:1px;width:18px;height:18px;min-height:0">
                    <i data-lucide="copy" style="width:11px;height:11px"></i>
                  </button>
                </span>
              </div>
            ` : ""}
            ${c.blockchainTxHash ? `
              <div style="display:flex;align-items:center;justify-content:space-between;gap:4px;margin-top:2px" title="Mã giao dịch lưu trữ (TxHash)">
                <span class="t-muted">Mã giao dịch:</span>
                <span style="display:inline-flex;align-items:center;gap:3px">
                  <code class="code" style="font-size:10.5px;padding:1px 4px">${esc(shortTxHash)}</code>
                  <button type="button" class="btn btn-ghost btn-icon btn-xs" data-copy-val="${esc(c.blockchainTxHash)}" data-copy-label="mã giao dịch" title="Sao chép mã giao dịch" style="padding:1px;width:18px;height:18px;min-height:0">
                    <i data-lucide="copy" style="width:11px;height:11px"></i>
                  </button>
                </span>
              </div>
            ` : ""}
          </div>
        `;
      }

      const stepPills = `
        <div class="row" style="gap:4px;flex-wrap:wrap">
          <span class="badge ${c.daKhaiBaoCt01 ? "badge-available" : "badge-neutral"}" style="font-size:10.5px">1. CT01</span>
          <span class="badge ${c.daKySo ? "badge-available" : "badge-neutral"}" style="font-size:10.5px">2. Hợp đồng</span>
          <span class="badge ${c.sinhVienDaKyBanGiao ? "badge-available" : "badge-neutral"}" style="font-size:10.5px">3. Bàn giao</span>
          ${c.trangThai === "DaChamDut" ? `<span class="badge badge-expired" style="font-size:10.5px">4. Thanh lý</span>` : ""}
        </div>
      `;

      const canCheckoutThisContract = c.trangThai === "DaKy" && c.chuTroDaKy;

      return `
        <tr>
          <td data-label="Mã hợp đồng">
            <code class="code">${esc(c.maHopDong || c.id)}</code>
            <span class="t-xs t-muted" style="display:block">${c.createdAt ? fmtDateVN(c.createdAt, "") : ""}</span>
          </td>
          <td data-label="Phòng">
            <code class="code">${esc(c.phongTroId)}</code>
            <strong class="t-small t-truncate" style="display:block;max-width:190px">${esc(c.tieuDePhong)}</strong>
          </td>
          <td data-label="Người thuê">
            <strong>${esc(c.hoTenSinhVien || "Người thuê")}</strong>
            <span class="t-xs t-muted" style="display:block">${esc(c.soDienThoaiSinhVien || "--")}</span>
          </td>
          <td data-label="Thời hạn & Giá thuê">
            <strong class="t-price">${fmtVND(c.giaThueThang)}</strong>
            <span class="t-xs t-muted" style="display:block">${startD} → ${endD}</span>
          </td>
          <td data-label="Hồ sơ 3 bước">${stepPills}</td>
          <td data-label="Trạng thái">${statusHtml}</td>
          <td data-label="Thao tác" class="cell-actions" style="text-align:right">
            ${c.trangThai !== "DaChamDut" ? `
              <button type="button" class="btn btn-ghost btn-sm" data-chat-hd-room="${esc(c.phongTroId)}" title="Nhắn tin với người thuê">
                <i data-lucide="message-circle"></i>Nhắn tin
              </button>
            ` : ""}
            <button type="button" class="btn ${(!c.chuTroDaKy && stepsDone === 3 && c.trangThai !== "DaChamDut") ? "btn-primary" : "btn-secondary"} btn-sm" data-open-hd-id="${esc(c.id)}">
              <i data-lucide="${(!c.chuTroDaKy && stepsDone === 3 && c.trangThai !== "DaChamDut") ? "file-signature" : "eye"}"></i>
              ${(!c.chuTroDaKy && stepsDone === 3 && c.trangThai !== "DaChamDut") ? "Xem & Ký xác nhận" : "Xem hồ sơ"}
            </button>
            ${(canCheckoutThisContract && !c.coYeuCauTraPhong) ? `
              <button type="button" class="btn ${c.coYeuCauGiaHan ? "btn-primary" : "btn-ghost"} btn-sm" data-renew-hd-id="${esc(c.id)}" title="Gia hạn hợp đồng (tạo bản kế thừa chờ ký lại)">
                <i data-lucide="calendar-plus"></i>${c.coYeuCauGiaHan ? "Duyệt gia hạn" : "Gia hạn"}
              </button>
            ` : ""}
            ${canCheckoutThisContract ? `
              <button type="button" class="btn ${c.coYeuCauTraPhong ? "btn-accent" : "btn-ghost"} btn-sm" data-checkout-hd-id="${esc(c.id)}" data-checkout-hd-room="${esc(c.phongTroId)}" title="Lập biên bản thanh lý & trả phòng" style="${c.coYeuCauTraPhong ? "" : "color:var(--c-accent-700)"}">
                <i data-lucide="receipt"></i>Thanh lý
              </button>
            ` : ""}
            ${(c.trangThai === "DaChamDut" || c.bienBanThanhLy) ? `
              <button type="button" class="btn btn-accent btn-sm" data-print-hd-liq="${esc(c.id)}" title="In Biên bản thanh lý trả phòng">
                <i data-lucide="receipt"></i>In thanh lý
              </button>
            ` : ""}
            ${c.duongDanFilePdf ? `
              <a href="${(window.TSV && TSV.img) ? TSV.img(c.duongDanFilePdf) : c.duongDanFilePdf}" target="_blank" rel="noopener noreferrer" class="btn btn-secondary btn-sm" title="Tải tệp PDF bảo chứng">
                <i data-lucide="file-down"></i>PDF
              </a>
            ` : ""}
            <button type="button" class="btn btn-ghost btn-sm" data-print-hd-id="${esc(c.id)}" title="In hợp đồng & biên bản (Trống chữ ký & Ẩn ảnh)">
              <i data-lucide="printer"></i>In
            </button>
          </td>
        </tr>
      `;
    }).join("");

    $$("[data-chat-hd-room]").forEach(btn => {
      btn.onclick = () => openLandlordDirectChatByRoom(btn.dataset.chatHdRoom);
    });

    $$("[data-open-hd-id]").forEach(btn => {
      btn.onclick = () => openContractModalById(btn.dataset.openHdId);
    });

    $$("[data-checkout-hd-id]").forEach(btn => {
      btn.onclick = () => openCheckoutModal(btn.dataset.checkoutHdRoom, btn.dataset.checkoutHdId);
    });

    $$("[data-renew-hd-id]").forEach(btn => {
      btn.onclick = () => openLandlordRenewModal(btn.dataset.renewHdId);
    });

    $$("[data-print-hd-liq]").forEach(btn => {
      btn.onclick = async () => {
        const hdId = btn.dataset.printHdLiq;
        try {
          const detailRes = await TSV_API.ChuTro.getChiTietHopDong(hdId);
          if (detailRes && detailRes.duLieu) {
            TSV.printContractDossier(detailRes.duLieu, "liquidation");
          }
        } catch (err) {
          toast({ type: "error", title: "Không thể tải biên bản thanh lý để in", msg: err.message });
        }
      };
    });

    $$("[data-print-hd-id]").forEach(btn => {
      btn.onclick = async () => {
        const hdId = btn.dataset.printHdId;
        try {
          const detailRes = await TSV_API.ChuTro.getChiTietHopDong(hdId);
          if (detailRes && detailRes.duLieu) {
            TSV.printContractDossier(detailRes.duLieu, "all");
          }
        } catch (err) {
          toast({ type: "error", title: "Không thể tải hợp đồng để in", msg: err.message });
        }
      };
    });

    contractsTbody.querySelectorAll("[data-copy-val]").forEach(btn => {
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

  function recalcRefund() {
    const elec = Math.max(0, parseFloat($("#co-elec-cost")?.value) || 0);
    const water = Math.max(0, parseFloat($("#co-water-cost")?.value) || 0);
    const ded = Math.max(0, parseFloat($("#co-deduction")?.value) || 0);
    const totalDed = elec + water + ded;
    const refund = Math.max(0, activeCheckoutDeposit - totalDed);
    const extraDue = totalDed > activeCheckoutDeposit ? (totalDed - activeCheckoutDeposit) : 0;

    if ($("#co-refund-total")) $("#co-refund-total").textContent = refund.toLocaleString("vi-VN") + " đ";
    if ($("#co-refund-subtext")) {
      if (extraDue > 0) {
        $("#co-refund-subtext").innerHTML = `<span style="color:var(--c-error);font-weight:600">Tổng phí vượt tiền cọc — Khách cần thanh toán thêm: ${extraDue.toLocaleString("vi-VN")} đ</span>`;
      } else {
        $("#co-refund-subtext").textContent = `Tổng khấu trừ điện, nước & phí khác: ${totalDed.toLocaleString("vi-VN")} đ`;
      }
    }
  }

  if ($("#co-elec-end")) {
    $("#co-elec-end").oninput = () => {
      const endVal = parseFloat($("#co-elec-end").value);
      if (!isNaN(endVal) && $("#co-elec-cost")) {
        const used = Math.max(0, endVal - activeCheckoutInitElec);
        $("#co-elec-cost").value = Math.round(used * activeCheckoutUnitElec);
      }
      recalcRefund();
    };
  }

  if ($("#co-water-end")) {
    $("#co-water-end").oninput = () => {
      const endVal = parseFloat($("#co-water-end").value);
      if (!isNaN(endVal) && $("#co-water-cost")) {
        const used = Math.max(0, endVal - activeCheckoutInitWater);
        $("#co-water-cost").value = Math.round(used * activeCheckoutUnitWater);
      }
      recalcRefund();
    };
  }

  if ($("#co-elec-cost")) $("#co-elec-cost").oninput = recalcRefund;
  if ($("#co-water-cost")) $("#co-water-cost").oninput = recalcRefund;
  if ($("#co-deduction")) $("#co-deduction").oninput = recalcRefund;

  async function openCheckoutModal(roomId, explicitContractId = null) {
    if (!checkoutModal) return;
    const r = roomsData.find(x => x.id === roomId);

    let contractId = explicitContractId || "";
    let detail = null;
    let depositVal = r ? (r.deposit || r.price || 0) : 0;
    let studentName = "--";
    let maHopDong = "";
    let initElec = 0;
    let initWater = 0;
    let unitElec = 3500;
    let unitWater = 15000;

    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        if (!contractId && roomId) {
          const hdRes = await TSV_API.ChuTro.getHopDongs({ phongTroId: roomId, trangThai: "DaKy" });
          const list = Array.isArray(hdRes?.duLieu) ? hdRes.duLieu : (Array.isArray(hdRes) ? hdRes : []);
          if (list.length > 0) {
            contractId = list[0].id;
          }
        }
        if (contractId) {
          const detailRes = await TSV_API.ChuTro.getChiTietHopDong(contractId);
          detail = detailRes?.duLieu || detailRes;
          if (detail) {
            roomId = roomId || detail.phongTroId;
            depositVal = detail.tienDatCoc ?? depositVal;
            studentName = detail.hoTenKhaiBao || detail.hoTenSinhVien || studentName;
            maHopDong = detail.maHopDong || detail.id;
            unitElec = Number(detail.donGiaDienThoaThuan || 3500);
            unitWater = Number(detail.donGiaNuocThoaThuan || 15000);
            if (detail.bienBanBanGiao) {
              initElec = Number(detail.bienBanBanGiao.chiSoDienBanDau ?? 0);
              initWater = Number(detail.bienBanBanGiao.chiSoNuocBanDau ?? 0);
            }
          }
        }
      }
    } catch (e) {
      console.warn("Lỗi tải thông tin hợp đồng để thanh lý:", e);
    }

    if (!contractId || !detail) {
      toast({
        type: "warning",
        title: "Không tìm thấy hợp đồng đang hiệu lực",
        msg: "Phòng này hiện chưa có hợp đồng Đã ký để thanh lý. Bạn có thể đổi trạng thái phòng trực tiếp."
      });
      return;
    }

    if (detail.trangThai === "DaChamDut") {
      toast({
        type: "info",
        title: "Hợp đồng đã được thanh lý",
        msg: "Hợp đồng này đã hoàn tất thanh lý trả phòng trước đó."
      });
      return;
    }

    const hasCheckoutRequest = Boolean(detail.coYeuCauTraPhong || detail.yeuCauTraPhong?.dangChoXuLy);
    if (!hasCheckoutRequest) {
      toast({
        type: "warning",
        title: "Chưa có yêu cầu trả phòng từ Sinh viên",
        msg: `Phòng ${roomId || detail.phongTroId} đang có người thuê bình thường. Sinh viên chưa gửi yêu cầu trả phòng trên hệ thống, do đó chưa thể tiến hành nghiệm thu và hoàn cọc.`
      });
      return;
    }

    $("#co-room-id").value = roomId || detail.phongTroId || "";
    $("#co-contract-id").value = contractId;
    $("#co-dialog-subtitle").textContent = `${roomId || detail.phongTroId} — ${detail.tieuDePhong || r?.title || "Phòng trọ"}`;

    activeCheckoutDeposit = Number(depositVal || 0);
    activeCheckoutInitElec = initElec;
    activeCheckoutInitWater = initWater;
    activeCheckoutUnitElec = unitElec;
    activeCheckoutUnitWater = unitWater;

    $("#co-deposit-val").textContent = activeCheckoutDeposit.toLocaleString("vi-VN") + " đ";
    $("#co-student-name").textContent = `${studentName}${maHopDong ? ` (#${maHopDong})` : ""}`;

    if ($("#co-elec-hint")) {
      $("#co-elec-hint").textContent = `Chỉ số đầu: ${initElec} kWh · Đơn giá HĐ: ${unitElec.toLocaleString("vi-VN")} đ/kWh`;
    }
    if ($("#co-water-hint")) {
      $("#co-water-hint").textContent = `Chỉ số đầu: ${initWater} m³ · Đơn giá HĐ: ${unitWater.toLocaleString("vi-VN")} đ/m³`;
    }

    // Hiển thị thông tin yêu cầu trả phòng & STK nhận hoàn cọc của sinh viên (nếu có)
    const reqBox = $("#co-return-request-box");
    if (reqBox) {
      const yc = detail.yeuCauTraPhong;
      if (yc && (detail.coYeuCauTraPhong || yc.lyDoTraPhong)) {
        const expDate = fmtDateVN(yc.ngayTraPhongDuKien);
        reqBox.style.display = "block";
        reqBox.innerHTML = `
          <div class="row-between mb-1" style="flex-wrap:wrap;gap:6px">
            <strong class="t-xs" style="color:#92400E"><i data-lucide="door-open" class="i-xs"></i>Thông tin yêu cầu trả phòng từ người thuê:</strong>
            <span class="badge badge-pending">Dự kiến trả: ${expDate}</span>
          </div>
          <div class="t-xs stack-xs" style="color:#78350F">
            <div>Lý do trả phòng: <strong>${esc(yc.lyDoTraPhong || "--")}</strong></div>
            ${yc.soTaiKhoanNhanCoc ? `
              <div>Tài khoản nhận hoàn cọc: <strong>${esc(yc.tenNganHang || "Ngân hàng")} — STK: ${esc(yc.soTaiKhoanNhanCoc)} (${esc(yc.tenChuTaiKhoan || studentName)})</strong></div>
            ` : `<div>Phương thức nhận cọc: <strong>Chưa kê khai STK (nhận tiền mặt/chuyển khoản trực tiếp)</strong></div>`}
            ${yc.ghiChuThem ? `<div>Ghi chú của sinh viên: <em>${esc(yc.ghiChuThem)}</em></div>` : ""}
          </div>
        `;
      } else {
        reqBox.style.display = "none";
        reqBox.innerHTML = "";
      }
    }

    $("#co-elec-end").min = String(initElec);
    $("#co-elec-end").value = initElec;
    $("#co-elec-cost").value = 0;

    $("#co-water-end").min = String(initWater);
    $("#co-water-end").value = initWater;
    $("#co-water-cost").value = 0;

    $("#co-deduction").value = 0;
    $("#co-deduction-reason").value = "";
    if ($("#co-note")) $("#co-note").value = "";
    recalcRefund();

    checkoutModal.showModal();
    refreshIcons();
  }

  if ($("#checkout-room-form")) {
    $("#checkout-room-form").onsubmit = async (e) => {
      e.preventDefault();
      const roomId = $("#co-room-id").value;
      const contractId = $("#co-contract-id").value;
      const elecEnd = parseFloat($("#co-elec-end").value);
      const waterEnd = parseFloat($("#co-water-end").value);
      const elecCost = Math.max(0, parseFloat($("#co-elec-cost").value) || 0);
      const waterCost = Math.max(0, parseFloat($("#co-water-cost").value) || 0);
      const deduction = Math.max(0, parseFloat($("#co-deduction").value) || 0);
      const reason = $("#co-deduction-reason").value.trim();
      const note = $("#co-note")?.value.trim() || "";
      const refund = Math.max(0, activeCheckoutDeposit - elecCost - waterCost - deduction);
      const newStatus = $("#co-new-status").value;

      if (isNaN(elecEnd) || elecEnd < activeCheckoutInitElec) {
        toast({
          type: "warning",
          title: "Chỉ số điện cuối không hợp lệ",
          msg: `Chỉ số điện cuối kỳ (${isNaN(elecEnd) ? "--" : elecEnd} kWh) không được nhỏ hơn chỉ số điện bàn giao ban đầu (${activeCheckoutInitElec} kWh).`
        });
        $("#co-elec-end")?.focus();
        return;
      }

      if (isNaN(waterEnd) || waterEnd < activeCheckoutInitWater) {
        toast({
          type: "warning",
          title: "Chỉ số nước cuối không hợp lệ",
          msg: `Chỉ số nước cuối kỳ (${isNaN(waterEnd) ? "--" : waterEnd} m³) không được nhỏ hơn chỉ số nước bàn giao ban đầu (${activeCheckoutInitWater} m³).`
        });
        $("#co-water-end")?.focus();
        return;
      }

      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          await TSV_API.ChuTro.thanhLyTraPhong(contractId, {
            chiSoDienCuoi: elecEnd,
            chiSoNuocCuoi: waterEnd,
            tienDienPhatSinh: elecCost,
            tienNuocPhatSinh: waterCost,
            phiKhauTruKhac: deduction,
            lyDoKhauTru: reason,
            tienCocHoanLai: refund,
            ghiChuThanhLy: note,
            trangThaiPhongMoi: newStatus === "maintenance" ? "DangSuaChua" : "ConPhong"
          });
        }
      } catch (err) {
        toast({ type: "error", title: "Lỗi thanh lý trả phòng", msg: err.message || "Vui lòng thử lại." });
        return;
      }

      checkoutModal.close();
      await Promise.all([loadContracts(), loadRooms(), loadRentedRooms(), loadLandlordChats(true)]);
      toast({
        type: "success",
        title: "Hoàn tất thanh lý & Trả phòng!",
        msg: `Biên bản thanh lý đã được lưu vào Kho lưu trữ (Hoàn cọc: ${refund.toLocaleString("vi-VN")} đ). Phòng ${roomId} đã chuyển sang '${newStatus === "maintenance" ? "Đang sửa chữa" : "Còn phòng"}'.`
      });
    };
  }

  async function handleDeleteRoom(id) {
    const r = roomsData.find(x => x.id === id);
    const name = r ? (r.maPhong || r.id) : id;
    if (r && r.status === "rented") {
      toast({
        type: "warning",
        title: "Phòng đang có người thuê",
        msg: `Phòng ${name} đang ở trạng thái 'Đã cho thuê'. Vui lòng bấm 'Trả phòng' để hoàn tất biên bản thanh lý hợp đồng trước khi xóa.`
      });
      return;
    }

    const ok = await confirm({
      title: `Chuyển phòng ${name} vào thùng rác?`,
      message: `Phòng trọ ${name} sẽ được chuyển vào mục 'Thùng rác' và tự động dừng hiển thị tin đăng công khai. Bạn có thể khôi phục hoặc xóa vĩnh viễn bất cứ lúc nào.`,
      confirmText: "Chuyển vào thùng rác",
      cancelText: "Hủy bỏ",
      tone: "warning",
      icon: "trash-2"
    });
    if (ok) {
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          await TSV_API.ChuTro.xoaPhongTro(id);
        }
        await Promise.all([loadRooms(), loadTrashRooms()]);
        renderTable();
        toast({ type: "success", title: `Đã chuyển phòng ${name} vào thùng rác`, msg: "Bạn có thể xem hoặc khôi phục tại tab 'Thùng rác'." });
      } catch (err) {
        toast({
          type: "error",
          title: `Không thể chuyển phòng ${name} vào thùng rác`,
          msg: err.message || "Đã xảy ra lỗi khi xóa phòng. Vui lòng kiểm tra lại trạng thái hợp đồng."
        });
      }
    }
  }

  async function handleRestoreRoom(id) {
    const r = trashRoomsData.find(x => x.id === id);
    const name = r ? (r.maPhong || r.id) : id;
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.ChuTro.khoiPhucPhongTro(id);
        toast({
          type: "success",
          title: "Khôi phục thành công",
          msg: res?.thongBao || `Phòng ${name} đã được khôi phục về danh sách phòng hoạt động.`
        });
      }
      await Promise.all([loadRooms(), loadTrashRooms()]);
      renderTable();
    } catch (err) {
      toast({
        type: "error",
        title: "Lỗi khôi phục",
        msg: err.message || "Không thể khôi phục phòng trọ."
      });
    }
  }

  async function handlePermanentDeleteRoom(id) {
    const r = trashRoomsData.find(x => x.id === id);
    const name = r ? (r.maPhong || r.id) : id;
    const ok = await confirm({
      title: `Xác nhận xóa vĩnh viễn phòng ${name}?`,
      message: `CẢNH BÁO: Thao tác này sẽ XÓA TOÀN BỘ dữ liệu phòng ${name}, tin đăng, chi phí, ảnh liên quan khỏi cơ sở dữ liệu. Mã phòng ${name} sẽ được giải phóng. Bạn KHÔNG THỂ khôi phục sau khi xóa!`,
      confirmText: "Xóa vĩnh viễn",
      cancelText: "Hủy bỏ",
      tone: "danger",
      icon: "trash-2"
    });
    if (!ok) return;

    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.ChuTro.xoaPhongTroVinhVien(id);
        toast({
          type: "success",
          title: "Đã xóa vĩnh viễn",
          msg: res?.thongBao || `Đã xóa vĩnh viễn phòng ${name} khỏi hệ thống.`
        });
      }
      await loadTrashRooms();
      renderTable();
    } catch (err) {
      toast({
        type: "error",
        title: "Không thể xóa vĩnh viễn",
        msg: err.message || "Đã xảy ra lỗi khi xóa vĩnh viễn phòng trọ."
      });
    }
  }

  async function handleEmptyTrash() {
    if (trashRoomsData.length === 0) return;
    const ok = await confirm({
      title: "Dọn sạch thùng rác?",
      message: `Bạn có chắc chắn muốn xóa vĩnh viễn toàn bộ ${trashRoomsData.length} phòng trong thùng rác? Dữ liệu bị xóa sẽ không thể phục hồi. (Các phòng có chứng từ hợp đồng/hóa đơn lịch sử sẽ được tự động giữ lại).`,
      confirmText: "Dọn sạch thùng rác",
      cancelText: "Hủy",
      tone: "danger",
      icon: "trash-2"
    });
    if (!ok) return;

    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.ChuTro.donSachThungRac();
        toast({
          type: "success",
          title: "Đã dọn dẹp thùng rác",
          msg: res?.thongBao || "Đã xóa vĩnh viễn các phòng đủ điều kiện."
        });
      }
      await loadTrashRooms();
      renderTable();
    } catch (err) {
      toast({
        type: "error",
        title: "Lỗi dọn thùng rác",
        msg: err.message || "Không thể dọn sạch thùng rác."
      });
    }
  }

  // Subtabs in contract dialog
  $$("#dialog-landlord-contract .tabs button").forEach(tab => {
    tab.onclick = () => {
      $$("#dialog-landlord-contract .tabs button").forEach(b => b.classList.remove("is-active"));
      tab.classList.add("is-active");
      const part = tab.dataset.part;
      if ($("#ll-part1-content")) $("#ll-part1-content").style.display = part === "1" ? "block" : "none";
      if ($("#ll-part2-content")) $("#ll-part2-content").style.display = part === "2" ? "block" : "none";
      if ($("#ll-part3-content")) $("#ll-part3-content").style.display = part === "3" ? "block" : "none";
      if ($("#ll-part4-content")) $("#ll-part4-content").style.display = part === "4" ? "block" : "none";
    };
  });

  async function openContractModalByRoom(roomId) {
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.ChuTro.getHopDongs({ phongTroId: roomId });
        const list = res?.duLieu || [];
        const activeOrPending = list.find(x => x.trangThai !== "DaChamDut") || list[0];
        if (activeOrPending) {
          await openContractModalById(activeOrPending.id);
          return;
        }
      }
    } catch (err) {
      console.warn("Lỗi tải hợp đồng theo phòng:", err);
    }
    toast({
      type: "info",
      title: "Chưa có hồ sơ hợp đồng",
      msg: `Phòng ${roomId} hiện chưa có hợp đồng thuê nào được khởi tạo.`
    });
  }

  function collectLandlordModalDateOverrides() {
    const startEl = $("#ll-edit-start-date");
    const endEl = $("#ll-edit-end-date");
    const termEl = $("#ll-edit-term-months");
    const payDayEl = $("#ll-edit-pay-day");
    if (!startEl || !endEl) return null;
    const ngayBatDau = startEl.value || null;
    const ngayKetThuc = endEl.value || null;
    const thoiHanThang = (termEl && termEl.value !== "custom") ? (parseInt(termEl.value, 10) || null) : null;
    const ngayDongTienHangThang = payDayEl ? (parseInt(payDayEl.value, 10) || 5) : 5;
    if (!ngayBatDau || !ngayKetThuc) return null;
    return { ngayBatDau, ngayKetThuc, thoiHanThang, ngayDongTienHangThang };
  }

  async function openContractModalById(contractId) {
    if (!contractModal || !contractId) return;
    let contract = null;
    try {
      const detailRes = await TSV_API.ChuTro.getChiTietHopDong(contractId);
      if (detailRes && detailRes.thanhCong && detailRes.duLieu) {
        contract = detailRes.duLieu;
      }
    } catch (err) {
      toast({ type: "error", title: "Lỗi tải chi tiết hợp đồng", msg: err.message });
      return;
    }

    if (!contract) return;
    activeContractId = contract.id;
    activeContractDetail = contract;

    // Reset subtab to 1
    $$("#dialog-landlord-contract .tabs button").forEach(b => b.classList.remove("is-active"));
    $("#tab-ll-part1")?.classList.add("is-active");
    if ($("#ll-part1-content")) $("#ll-part1-content").style.display = "block";
    if ($("#ll-part2-content")) $("#ll-part2-content").style.display = "none";
    if ($("#ll-part3-content")) $("#ll-part3-content").style.display = "none";
    if ($("#ll-part4-content")) $("#ll-part4-content").style.display = "none";

    const isLiquidated = contract.trangThai === "DaChamDut" || Boolean(contract.bienBanThanhLy);
    if ($("#opt-ll-print-liquidation")) $("#opt-ll-print-liquidation").hidden = !isLiquidated;
    if ($("#opt-ll-print-all")) {
      $("#opt-ll-print-all").textContent = isLiquidated
        ? "In trọn bộ hồ sơ (Kèm Biên bản thanh lý)"
        : "In trọn bộ hồ sơ (3 biểu mẫu)";
    }
    if ($("#sel-landlord-print-mode") && !isLiquidated && $("#sel-landlord-print-mode").value === "liquidation") {
      $("#sel-landlord-print-mode").value = "all";
    }

    const stLabel = contract.trangThai === "DaChamDut"
      ? "Đã thanh lý (Lưu trữ)"
      : (contract.chuTroDaKy ? "Đang hiệu lực (Đã ký 2 bên)" : "Chờ ký xác nhận");

    const displayRoomCode = contract.maPhong || contract.phongTroId || "Phòng trọ";
    let displayContractCode = contract.maHopDong || contract.id || "--";
    if (displayContractCode.length > 25 && contract.maPhong) {
      displayContractCode = displayContractCode.replace(/[0-9a-f]{32}/i, contract.maPhong);
    }

    if ($("#ll-contract-title")) $("#ll-contract-title").textContent = `Hồ sơ & Hợp đồng thuê: ${contract.tieuDePhong || displayRoomCode}`;
    if ($("#ll-contract-subtitle")) $("#ll-contract-subtitle").textContent = `Mã HĐ: #${displayContractCode} · Mã phòng: ${displayRoomCode} · Trạng thái: ${stLabel}`;

    const rentStr = fmtVND(contract.giaThueThang || 0) + "/tháng";
    const depStr = fmtVND(contract.tienDatCoc || 0);
    const startStr = fmtDateVN(contract.ngayBatDau);
    const endStr = fmtDateVN(contract.ngayKetThuc);
    const bb = contract.bienBanBanGiao;
    const hasCt01 = Boolean(contract.soCCCD);
    const hasSigned = Boolean(contract.daKySo);
    const hasHandover = Boolean(bb && bb.sinhVienDaKyXacNhan);
    const stepsDone = (hasCt01 ? 1 : 0) + (hasSigned ? 1 : 0) + (hasHandover ? 1 : 0);

    // Populate Summary Strip
    if ($("#ll-strip-rent")) $("#ll-strip-rent").textContent = rentStr;
    if ($("#ll-strip-deposit")) $("#ll-strip-deposit").textContent = depStr;
    if ($("#ll-strip-period")) $("#ll-strip-period").textContent = `${startStr} → ${endStr}`;
    if ($("#ll-strip-progress")) {
      $("#ll-strip-progress").innerHTML = stepsDone === 3
        ? `<span class="badge badge-available">Đủ 3/3 bước (Sẵn sàng ký)</span>`
        : `<span class="badge badge-accent">Hoàn thành ${stepsDone}/3 bước</span>`;
    }

    // Blockchain Notary Certificate Banner
    const bcBanner = $("#ll-contract-blockchain-banner");
    if (bcBanner) {
      if (contract.daNiemPhongBlockchain) {
        const verifyUrl = `verify-contract.html?hash=${encodeURIComponent(contract.blockchainDataHash || contract.blockchainTxHash || "")}`;
        bcBanner.style.display = "block";
        bcBanner.innerHTML = `
          <div class="card p-3" style="background:linear-gradient(135deg,#f0fdf4,#e0f2fe);border:1px solid #86efac;border-radius:8px">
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
                  <button type="button" class="btn btn-ghost btn-xs" data-copy-val="${esc(contract.blockchainDataHash)}" data-copy-label="mã bảo mật văn bản" style="padding:1px 6px;height:auto">
                    <i data-lucide="copy" class="i-xs"></i>Sao chép
                  </button>
                </div>
                <code class="code" style="display:block;word-break:break-all;font-size:11px;background:transparent;padding:0;color:var(--c-text)">${esc(contract.blockchainDataHash || "--")}</code>
              </div>
              <div style="background:#fff;padding:8px 10px;border-radius:6px;border:1px solid #bae6fd">
                <div class="t-xs t-muted mb-1" style="display:flex;align-items:center;justify-content:space-between">
                  <span><strong>Mã giao dịch lưu trữ (TxHash):</strong></span>
                  <button type="button" class="btn btn-ghost btn-xs" data-copy-val="${esc(contract.blockchainTxHash)}" data-copy-label="mã giao dịch" style="padding:1px 6px;height:auto">
                    <i data-lucide="copy" class="i-xs"></i>Sao chép
                  </button>
                </div>
                <code class="code" style="display:block;word-break:break-all;font-size:11px;background:transparent;padding:0;color:var(--c-text)">${esc(contract.blockchainTxHash || "--")}</code>
              </div>
            </div>
          </div>
        `;
        bcBanner.querySelectorAll("[data-copy-val]").forEach(btn => {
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
      } else {
        bcBanner.style.display = "none";
        bcBanner.innerHTML = "";
      }
    }

    // Tab badges
    if ($("#tab-badge-part1")) {
      $("#tab-badge-part1").className = `badge contract-tab-badge ${hasCt01 ? "badge-available" : "badge-pending"}`;
      $("#tab-badge-part1").textContent = hasCt01 ? "Đã nộp" : "Chưa có";
    }
    if ($("#tab-badge-part2")) {
      $("#tab-badge-part2").className = `badge contract-tab-badge ${contract.chuTroDaKy ? "badge-available" : (contract.daKySo ? "badge-accent" : "badge-pending")}`;
      $("#tab-badge-part2").textContent = contract.chuTroDaKy ? "Đã ký 2 bên" : (contract.daKySo ? "Chờ bạn ký" : "Chờ SV ký");
    }
    if ($("#tab-badge-part3")) {
      $("#tab-badge-part3").className = `badge contract-tab-badge ${hasHandover ? "badge-available" : "badge-neutral"}`;
      $("#tab-badge-part3").textContent = hasHandover ? "Đã lập" : "Chưa lập";
    }
    if ($("#tab-badge-part4")) {
      if (isLiquidated) {
        $("#tab-badge-part4").style.display = "inline-block";
        $("#tab-badge-part4").className = "badge contract-tab-badge badge-neutral";
        $("#tab-badge-part4").textContent = "Đã thanh lý";
      } else if (contract.coYeuCauTraPhong) {
        $("#tab-badge-part4").style.display = "inline-block";
        $("#tab-badge-part4").className = "badge contract-tab-badge badge-pending";
        $("#tab-badge-part4").textContent = "Có yêu cầu";
      } else {
        $("#tab-badge-part4").style.display = "none";
      }
    }

    // Part 1: CT01
    if ($("#ll-ct01-status")) {
      $("#ll-ct01-status").className = hasCt01 ? "badge badge-available" : "badge badge-pending";
      $("#ll-ct01-status").textContent = hasCt01 ? "Đã nộp khai báo CT01" : "Người thuê chưa kê khai CT01";
    }
    if ($("#ll-sv-name")) $("#ll-sv-name").textContent = contract.hoTenKhaiBao || contract.hoTenSinhVien || "--";
    if ($("#ll-sv-cccd")) $("#ll-sv-cccd").textContent = contract.soCCCD || "--";
    if ($("#ll-sv-dob")) $("#ll-sv-dob").textContent = contract.ngaySinh ? fmtDateVN(contract.ngaySinh) : "--";
    if ($("#ll-sv-gender")) $("#ll-sv-gender").textContent = contract.gioiTinh || "--";
    if ($("#ll-sv-school")) $("#ll-sv-school").textContent = contract.tenTruong || "--";
    if ($("#ll-sv-class")) $("#ll-sv-class").textContent = contract.lopKhoa || "--";
    if ($("#ll-sv-mssv")) $("#ll-sv-mssv").textContent = contract.maSoSinhVien || "--";
    if ($("#ll-sv-phone")) $("#ll-sv-phone").textContent = contract.soDienThoaiSinhVien || "--";
    if ($("#ll-sv-email")) $("#ll-sv-email").textContent = contract.emailSinhVien || "--";
    if ($("#ll-sv-hokhau")) $("#ll-sv-hokhau").textContent = contract.hoKhauThuongTru || "--";
    if ($("#ll-sv-parent")) $("#ll-sv-parent").textContent = contract.nguoiLienHeKhanCap || "--";
    if ($("#ll-sv-parent-phone")) $("#ll-sv-parent-phone").textContent = contract.sdtPhuHuynh || "--";

    // Part 1 Photos
    const docsWrap = $("#ll-photos-docs");
    if (docsWrap) {
      docsWrap.innerHTML = "";
      const docs = [
        { label: "CCCD Mặt trước", url: contract.anhCccdMatTruocUrl },
        { label: "CCCD Mặt sau", url: contract.anhCccdMatSauUrl },
        { label: "Thẻ Sinh viên", url: contract.anhTheSinhVienUrl }
      ];
      docs.forEach(d => {
        const resolvedUrl = d.url ? img(d.url) : "";
        const card = document.createElement("div");
        card.className = "card card-inset p-2 text-center";
        card.innerHTML = `
          <span class="t-xs t-muted mb-1" style="display:block">${esc(d.label)}</span>
          ${resolvedUrl ? `
            <img src="${esc(resolvedUrl)}" alt="${esc(d.label)}" style="width:100%;height:140px;object-fit:cover;border-radius:6px;cursor:pointer" data-full-url="${esc(resolvedUrl)}">
          ` : `
            <div style="height:140px;background:var(--c-neutral-100);display:flex;align-items:center;justify-content:center;color:var(--c-muted);font-size:12px;border-radius:6px">
              Chưa đính kèm ảnh
            </div>
          `}
        `;
        const imgEl = card.querySelector("img[data-full-url]");
        if (imgEl) imgEl.onclick = () => window.open(resolvedUrl, "_blank");
        docsWrap.appendChild(card);
      });
    }

    // Part 2: Contract paper + Date editor (before Landlord signs)
    const user = window.TSV_API ? TSV_API.getCurrentUser() : {};
    const landlordName = contract.hoTenChuTro || user?.hoTen || "Chủ trọ";
    const landlordPhone = contract.soDienThoaiChuTro || user?.soDienThoai || "--";
    const landlordEmail = contract.emailChuTro || user?.email || "--";

    if ($("#ll-contract-code-text")) $("#ll-contract-code-text").textContent = `Mã hợp đồng: #${displayContractCode}`;
    if ($("#ll-hd-landlord-name")) $("#ll-hd-landlord-name").textContent = landlordName;
    if ($("#ll-hd-landlord-phone")) $("#ll-hd-landlord-phone").textContent = landlordPhone;
    if ($("#ll-hd-landlord-email")) $("#ll-hd-landlord-email").textContent = landlordEmail;
    if ($("#ll-hd-room-address")) $("#ll-hd-room-address").textContent = contract.diaChiPhong || "--";

    if ($("#ll-hd-student-name")) $("#ll-hd-student-name").textContent = contract.hoTenKhaiBao || contract.hoTenSinhVien || "--";
    if ($("#ll-hd-student-cccd")) $("#ll-hd-student-cccd").textContent = contract.soCCCD || "--";
    if ($("#ll-hd-student-dob")) $("#ll-hd-student-dob").textContent = contract.ngaySinh ? fmtDateVN(contract.ngaySinh) : "--";
    if ($("#ll-hd-student-phone")) $("#ll-hd-student-phone").textContent = contract.soDienThoaiSinhVien || "--";
    if ($("#ll-hd-student-hokhau")) $("#ll-hd-student-hokhau").textContent = contract.hoKhauThuongTru || "--";

    const elecStr = fmtVND(contract.donGiaDienThoaThuan || 3500) + "/kWh";
    const waterStr = fmtVND(contract.donGiaNuocThoaThuan || 15000) + "/m³";
    const payDayNum = Number(contract.ngayDongTienHangThang || 5);
    const payDay = String(payDayNum).padStart(2, "0");

    const datesEditorWrap = $("#ll-contract-dates-editor");
    if (datesEditorWrap) {
      if (!contract.daKySo && !contract.chuTroDaKy && contract.trangThai === "ChoKy") {
        const inS = toInputDate(contract.ngayBatDau) || toInputDate(new Date());
        const inE = toInputDate(contract.ngayKetThuc) || addMonthsInputDate(inS, 6);
        let matchedM = "custom";
        for (const m of [3, 6, 9, 12, 24]) {
          if (addMonthsInputDate(inS, m) === inE) {
            matchedM = String(m);
            break;
          }
        }
        datesEditorWrap.style.display = "block";
        datesEditorWrap.innerHTML = `
          <div class="contract-date-toolbar mb-3">
            <div class="row-between mb-2" style="flex-wrap:wrap;gap:8px">
              <div>
                <strong class="t-small" style="color:var(--c-accent-900)"><i data-lucide="calendar-check" class="i-xs" style="vertical-align:middle;margin-right:4px"></i>Kiểm tra &amp; Điều chỉnh thời hạn hợp đồng trước khi ký duyệt:</strong>
                <span class="t-xs t-muted" style="display:block;margin-top:2px">Nội dung Điều 1 &amp; Điều 2 bên dưới sẽ tự động cập nhật theo các mốc thời gian bạn chọn.</span>
              </div>
              <button type="button" class="btn btn-secondary btn-sm" id="btn-ll-save-dates">
                <i data-lucide="save"></i>Lưu ngày hợp đồng
              </button>
            </div>
            <div class="contract-date-grid">
              <div class="field">
                <label class="label t-xs" for="ll-edit-start-date">Ngày bắt đầu nhận phòng</label>
                <input class="input input-sm" type="date" id="ll-edit-start-date" value="${esc(inS)}">
              </div>
              <div class="field">
                <label class="label t-xs" for="ll-edit-term-months">Kỳ hạn thuê thỏa thuận</label>
                <select class="select input-sm" id="ll-edit-term-months">
                  <option value="3" ${matchedM === "3" ? "selected" : ""}>3 tháng (Ngắn hạn)</option>
                  <option value="6" ${matchedM === "6" ? "selected" : ""}>6 tháng (Tiêu chuẩn / 1 học kỳ)</option>
                  <option value="9" ${matchedM === "9" ? "selected" : ""}>9 tháng (Năm học)</option>
                  <option value="12" ${matchedM === "12" ? "selected" : ""}>12 tháng (1 năm)</option>
                  <option value="24" ${matchedM === "24" ? "selected" : ""}>24 tháng (2 năm)</option>
                  <option value="custom" ${matchedM === "custom" ? "selected" : ""}>Tự chọn ngày kết thúc</option>
                </select>
              </div>
              <div class="field">
                <label class="label t-xs" for="ll-edit-end-date">Ngày kết thúc thuê</label>
                <input class="input input-sm" type="date" id="ll-edit-end-date" value="${esc(inE)}">
              </div>
              <div class="field">
                <label class="label t-xs" for="ll-edit-pay-day">Ngày thanh toán hàng tháng</label>
                <select class="select input-sm" id="ll-edit-pay-day">
                  ${[1, 5, 10, 15, 20, 25].map(d => `<option value="${d}" ${payDayNum === d ? "selected" : ""}>Ngày ${String(d).padStart(2, "0")} hàng tháng</option>`).join("")}
                </select>
              </div>
            </div>
          </div>
        `;
      } else {
        datesEditorWrap.style.display = "none";
        datesEditorWrap.innerHTML = "";
      }
    }

    if ($("#ll-hd-terms")) {
      const areaStr = contract.dienTich > 0 ? `${contract.dienTich} m²` : "";
      const netStr = contract.phiInternetThang > 0 ? fmtVND(contract.phiInternetThang) + "/tháng" : "Miễn phí";
      const serviceStr = contract.phiDichVuThang > 0 ? fmtVND(contract.phiDichVuThang) + "/tháng" : "Đã bao gồm";
      const curfewStr = contract.quyDinhGioGiac || "Tự do ra vào 24/7";

      $("#ll-hd-terms").innerHTML = `
        <div class="stack" style="gap:10px">
          <p><strong>Điều 1. Đối tượng thuê:</strong> Bên A đồng ý cho Bên B thuê phòng trọ <strong>${esc(contract.tieuDePhong)}</strong> (Mã phòng: <strong>${esc(displayRoomCode)}</strong>${areaStr ? ` · Diện tích: <strong>${areaStr}</strong>` : ""}), địa chỉ tại: <em>${esc(contract.diaChiPhong || "--")}</em>. Thời hạn thuê bắt đầu từ ngày <strong id="ll-paper-start">${startStr}</strong> đến hết ngày <strong id="ll-paper-end">${endStr}</strong>.</p>
          <p><strong>Điều 2. Giá thuê &amp; Đặt cọc:</strong> Giá tiền thuê phòng là <strong>${esc(rentStr)}</strong> (thanh toán định kỳ vào <strong>ngày <span id="ll-paper-payday">${payDay}</span> hàng tháng</strong>). Tiền đặt cọc bảo đảm thực hiện hợp đồng là <strong>${esc(depStr)}</strong>, số tiền cọc này sẽ được hoàn trả đầy đủ cho Bên B khi kết thúc hợp đồng theo biên bản bàn giao và thanh lý.</p>
          <p><strong>Điều 3. Chi phí dịch vụ &amp; Tiện ích:</strong> Tiền điện tính theo công tơ thực tế: <strong>${esc(elecStr)}</strong>; Tiền nước sinh hoạt: <strong>${esc(waterStr)}</strong>; Phí Internet/Wifi: <strong>${esc(netStr)}</strong>; Phí dịch vụ chung/vệ sinh: <strong>${esc(serviceStr)}</strong>.</p>
          <p><strong>Điều 4. Quyền &amp; Nghĩa vụ hai bên:</strong> Bên A bàn giao phòng đúng hiện trạng và trang thiết bị ghi trong Biên bản bàn giao; Bên B có trách nhiệm sử dụng đúng mục đích ở, giữ gìn vệ sinh, chấp hành quy định an ninh trật tự, quy định giờ giấc (${esc(curfewStr)}) và an toàn PCCC chung của khu trọ.</p>
          <p class="mb-0"><strong>Điều 5. Hiệu lực hợp đồng:</strong> Hợp đồng điện tử này có giá trị cam kết pháp lý ràng buộc giữa hai bên kể từ thời điểm Đại diện Bên A (Chủ trọ) ký xác nhận điện tử trên hệ thống.</p>
        </div>
      `;
    }

    const llStartInp = $("#ll-edit-start-date");
    const llTermSel = $("#ll-edit-term-months");
    const llEndInp = $("#ll-edit-end-date");
    const llPaySel = $("#ll-edit-pay-day");
    const syncLlTermsPreview = () => {
      if ($("#ll-paper-start") && llStartInp?.value) $("#ll-paper-start").textContent = fmtDateVN(llStartInp.value);
      if ($("#ll-paper-end") && llEndInp?.value) $("#ll-paper-end").textContent = fmtDateVN(llEndInp.value);
      if ($("#ll-paper-payday") && llPaySel?.value) $("#ll-paper-payday").textContent = String(llPaySel.value).padStart(2, "0");
      if ($("#ll-strip-period") && llStartInp?.value && llEndInp?.value) {
        $("#ll-strip-period").textContent = `${fmtDateVN(llStartInp.value)} → ${fmtDateVN(llEndInp.value)}`;
      }
    };
    if (llStartInp && llTermSel && llEndInp) {
      llStartInp.onchange = () => {
        if (llTermSel.value !== "custom") llEndInp.value = addMonthsInputDate(llStartInp.value, parseInt(llTermSel.value, 10) || 6);
        syncLlTermsPreview();
      };
      llTermSel.onchange = () => {
        if (llTermSel.value !== "custom") llEndInp.value = addMonthsInputDate(llStartInp.value, parseInt(llTermSel.value, 10) || 6);
        syncLlTermsPreview();
      };
      llEndInp.onchange = () => {
        llTermSel.value = "custom";
        syncLlTermsPreview();
      };
    }
    if (llPaySel) llPaySel.onchange = syncLlTermsPreview;

    if ($("#btn-ll-save-dates")) {
      $("#btn-ll-save-dates").onclick = async () => {
        const ov = collectLandlordModalDateOverrides();
        if (!ov) return;
        const sD = parseLocalDate(ov.ngayBatDau);
        const eD = parseLocalDate(ov.ngayKetThuc);
        if (!sD || !eD || eD <= sD) {
          toast({ type: "warning", title: "Ngày kết thúc phải lớn hơn ngày bắt đầu thuê" });
          return;
        }
        try {
          await TSV_API.ChuTro.capNhatThoiHanHopDong(contract.id, ov);
          activeContractDetail.ngayBatDau = ov.ngayBatDau;
          activeContractDetail.ngayKetThuc = ov.ngayKetThuc;
          activeContractDetail.ngayDongTienHangThang = ov.ngayDongTienHangThang;
          await loadContracts();
          toast({
            type: "success",
            title: "Đã cập nhật thời hạn hợp đồng!",
            msg: `${fmtDateVN(ov.ngayBatDau)} → ${fmtDateVN(ov.ngayKetThuc)}`
          });
        } catch (err) {
          toast({ type: "error", title: "Lỗi cập nhật thời hạn", msg: err.message });
        }
      };
    }

    if ($("#ll-stamp-a-name")) $("#ll-stamp-a-name").textContent = landlordName;
    if ($("#ll-stamp-b-name")) $("#ll-stamp-b-name").textContent = contract.hoTenKhaiBao || contract.hoTenSinhVien || "--";

    if ($("#ll-stamp-a")) {
      if (contract.chuTroDaKy) {
        $("#ll-stamp-a").innerHTML = `<span class="badge badge-available"><i data-lucide="shield-check" class="i-xs"></i>Chủ trọ đã ký xác nhận điện tử</span>`;
      } else {
        $("#ll-stamp-a").innerHTML = `<span class="badge badge-pending"><i data-lucide="clock" class="i-xs"></i>Chờ chủ trọ ký xác nhận</span>`;
      }
    }

    if ($("#ll-stamp-b")) {
      if (contract.daKySo) {
        const signD = fmtDateVN(contract.ngayKy, "Đã ký");
        $("#ll-stamp-b").innerHTML = `<span class="badge badge-available"><i data-lucide="shield-check" class="i-xs"></i>Người thuê đã ký số (${signD})</span>`;
      } else {
        $("#ll-stamp-b").innerHTML = `<span class="badge badge-pending"><i data-lucide="clock" class="i-xs"></i>Chờ người thuê ký</span>`;
      }
    }

    // Part 3: Handover
    const checklistWrap = $("#ll-handover-checklist");
    if (checklistWrap) checklistWrap.innerHTML = "";
    const btnEditChecklist = $("#btn-ll-edit-checklist");
    const isChecklistLocked = Boolean(
      contract.chuTroDaKy ||
      contract.trangThai !== "ChoKy" ||
      bb?.sinhVienDaKyXacNhan ||
      bb?.chuTroDaKyXacNhan
    );
    if (btnEditChecklist) {
      btnEditChecklist.style.display = isChecklistLocked ? "none" : "inline-flex";
    }

    if (bb) {
      if ($("#ll-handover-elec")) $("#ll-handover-elec").textContent = bb.chiSoDienBanDau ?? 0;
      if ($("#ll-handover-water")) $("#ll-handover-water").textContent = bb.chiSoNuocBanDau ?? 0;
      if ($("#ll-handover-notes")) $("#ll-handover-notes").textContent = bb.ghiChuHienTrang || "Không có ghi chú thêm.";
      if ($("#ll-handover-status")) {
        $("#ll-handover-status").className = bb.sinhVienDaKyXacNhan ? "badge badge-available" : "badge badge-pending";
        $("#ll-handover-status").textContent = bb.sinhVienDaKyXacNhan
          ? (bb.chuTroDaKyXacNhan ? "Hai bên đã ký xác nhận bàn giao" : "Người thuê đã xác nhận bàn giao")
          : "Chờ người thuê xác nhận";
      }

      if (checklistWrap) {
        const items = (window.TSV && typeof TSV.normalizeHandoverChecklist === "function")
          ? TSV.normalizeHandoverChecklist(bb.danhSachThietBiJson)
          : [];
        if (Array.isArray(items) && items.length > 0) {
          checklistWrap.innerHTML = items.map(it => `
            <div class="card p-2 t-xs row-between" style="background:#fff">
              <span><strong>${esc(it.ten || "")}</strong>${it.tinhTrang ? ` — <span class="t-muted">${esc(it.tinhTrang)}</span>` : ""}</span>
              <span class="badge ${it.dat !== false ? "badge-available" : "badge-pending"}">${it.dat !== false ? "Đạt" : "Lưu ý"}</span>
            </div>
          `).join("");
        } else {
          checklistWrap.innerHTML = `<div class="t-xs t-muted" style="grid-column:1/-1">Chưa có danh mục chi tiết.</div>`;
        }
      }

      const photosWrap = $("#ll-handover-photos");
      if (photosWrap) {
        photosWrap.innerHTML = "";
        let photos = [];
        if (bb.hinhAnhBanGiaoJson) {
          try {
            photos = typeof bb.hinhAnhBanGiaoJson === "string" ? JSON.parse(bb.hinhAnhBanGiaoJson) : bb.hinhAnhBanGiaoJson;
          } catch {}
        }
        if (Array.isArray(photos) && photos.length > 0) {
          photos.forEach(u => {
            const resolvedUrl = img(u);
            const card = document.createElement("div");
            card.className = "card card-inset p-1";
            card.innerHTML = `<img src="${esc(resolvedUrl)}" alt="Ảnh bàn giao" style="width:100%;height:120px;object-fit:cover;border-radius:4px;cursor:pointer">`;
            card.querySelector("img").onclick = () => window.open(resolvedUrl, "_blank");
            photosWrap.appendChild(card);
          });
        } else {
          photosWrap.innerHTML = `<div class="t-xs t-muted p-3 text-center" style="grid-column:1/-1">Chưa có ảnh bàn giao hiện trạng đính kèm.</div>`;
        }
      }
    } else {
      if ($("#ll-handover-elec")) $("#ll-handover-elec").textContent = "0";
      if ($("#ll-handover-water")) $("#ll-handover-water").textContent = "0";
      if ($("#ll-handover-notes")) $("#ll-handover-notes").textContent = "Chưa lập biên bản.";
      if ($("#ll-handover-status")) $("#ll-handover-status").textContent = "Chưa có biên bản";
      if ($("#ll-handover-photos")) $("#ll-handover-photos").innerHTML = `<div class="t-xs t-muted p-3 text-center" style="grid-column:1/-1">Chưa có ảnh bàn giao hiện trạng.</div>`;
    }

    // Part 4: Yêu cầu trả phòng & Biên bản thanh lý
    const part4Wrap = $("#ll-part4-content");
    if (part4Wrap) {
      const tl = contract.bienBanThanhLy;
      const yc = contract.yeuCauTraPhong;
      if (tl) {
        const elecUsed = Math.max(0, Number(tl.chiSoDienCuoi || 0) - Number(tl.chiSoDienBanDau || 0));
        const waterUsed = Math.max(0, Number(tl.chiSoNuocCuoi || 0) - Number(tl.chiSoNuocBanDau || 0));
        part4Wrap.innerHTML = `
          <div class="card card-inset p-4">
            <div class="row-between mb-3" style="flex-wrap:wrap;gap:8px">
              <strong class="t-small"><i data-lucide="receipt" class="i-sm"></i>Biên bản thanh lý hợp đồng &amp; Hoàn trả tiền đặt cọc</strong>
              <span class="badge badge-available">Đã thanh lý ngày ${fmtDateVN(tl.ngayThanhLy)}</span>
            </div>
            <div class="grid grid-2 mb-3" style="gap:12px;font-size:var(--fs-sm)">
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
            <div class="grid grid-2 mb-3" style="gap:10px;font-size:var(--fs-sm)">
              <div>Tiền đặt cọc ban đầu: <strong>${fmtVND(tl.tienDatCocBanDau ?? contract.tienDatCoc ?? 0)}</strong></div>
              <div>Khấu trừ sửa chữa / vệ sinh: <strong>${fmtVND(tl.phiKhauTruKhac || 0)}</strong> ${tl.lyDoKhauTru ? `(${esc(tl.lyDoKhauTru)})` : ""}</div>
              <div style="grid-column:1/-1;padding-top:8px;border-top:1px dashed var(--c-border)">
                Số tiền cọc hoàn trả người thuê: <strong style="color:var(--c-success);font-size:16px">${fmtVND(tl.tienCocHoanLai || 0)}</strong>
                ${Number(tl.soTienSinhVienCanDongThem || 0) > 0 ? `<span class="t-xs" style="color:var(--c-error);margin-left:8px">(Người thuê cần đóng thêm: ${fmtVND(tl.soTienSinhVienCanDongThem)})</span>` : ""}
              </div>
              ${tl.soTaiKhoanHoanCoc ? `<div style="grid-column:1/-1" class="t-xs t-muted">Tài khoản nhận hoàn cọc của sinh viên: <strong>${esc(tl.tenNganHangHoanCoc || "")} — STK: ${esc(tl.soTaiKhoanHoanCoc)} (${esc(tl.tenChuTaiKhoanHoanCoc || "")})</strong></div>` : ""}
            </div>
            <p class="t-xs t-muted mb-3">Ghi chú thanh lý: <em>${esc(tl.ghiChuThanhLy || "Hai bên đã kiểm tra phòng và hoàn tất nghĩa vụ tài chính.")}</em></p>
            <div>
              <button type="button" class="btn btn-accent btn-sm" id="btn-ll-part4-print-liq">
                <i data-lucide="printer"></i>In riêng Biên bản thanh lý trả phòng (Trống chữ ký)
              </button>
            </div>
          </div>
        `;
        const btnPrintLiq = $("#btn-ll-part4-print-liq", part4Wrap);
        if (btnPrintLiq) btnPrintLiq.onclick = () => TSV.printContractDossier(contract, "liquidation");
      } else if (contract.trangThai === "DaKy" && contract.chuTroDaKy) {
        part4Wrap.innerHTML = `
          ${(contract.coYeuCauTraPhong && yc) ? `
            <div class="card p-4" style="background:#FFFBEB;border:1.5px solid #FCD34D">
              <div class="row-between mb-2" style="flex-wrap:wrap;gap:8px">
                <strong style="color:#92400E"><i data-lucide="door-open" class="i-sm"></i>Người thuê đã gửi yêu cầu trả phòng &amp; chấm dứt hợp đồng</strong>
                <span class="badge badge-pending">Dự kiến trả: ${fmtDateVN(yc.ngayTraPhongDuKien)}</span>
              </div>
              <div class="t-small stack-xs" style="color:#78350F">
                <div>Lý do trả phòng: <strong>${esc(yc.lyDoTraPhong || "--")}</strong></div>
                <div>Tài khoản nhận hoàn cọc: <strong>${yc.soTaiKhoanNhanCoc ? `${esc(yc.tenNganHang || "Ngân hàng")} — STK: ${esc(yc.soTaiKhoanNhanCoc)} (${esc(yc.tenChuTaiKhoan || "")})` : "Chưa cung cấp STK"}</strong></div>
                ${yc.ghiChuThem ? `<div>Ghi chú từ người thuê: <em>${esc(yc.ghiChuThem)}</em></div>` : ""}
              </div>
            </div>
          ` : `
            <div class="card card-inset p-4">
              <strong class="t-small" style="display:block;margin-bottom:4px">Hợp đồng đang trong thời gian thuê hiệu lực</strong>
              <p class="t-xs t-muted mb-0">Sinh viên hiện đang thuê bình thường và chưa gửi yêu cầu trả phòng trên hệ thống. Khi sinh viên thao tác gửi yêu cầu trả phòng, bạn sẽ nhận được thông báo để tiến hành nghiệm thu, chốt công tơ và hoàn cọc.</p>
            </div>
          `}
          <div>
            ${yc && yc.dangChoXuLy ? `
              <button type="button" class="btn btn-primary" id="btn-ll-part4-open-checkout">
                <i data-lucide="receipt"></i>Tiến hành kiểm tra công tơ &amp; Lập biên bản thanh lý trả phòng
              </button>
            ` : `
              <button type="button" class="btn btn-secondary" disabled title="Chỉ mở được khi sinh viên gửi yêu cầu trả phòng trên hệ thống" style="opacity:0.65;cursor:not-allowed">
                <i data-lucide="clock"></i>Chờ sinh viên gửi yêu cầu trả phòng
              </button>
            `}
          </div>
        `;
        const btnOpenCo = $("#btn-ll-part4-open-checkout", part4Wrap);
        if (btnOpenCo) {
          btnOpenCo.onclick = () => {
            contractModal.close();
            openCheckoutModal(contract.phongTroId, contract.id);
          };
        }
      } else {
        part4Wrap.innerHTML = `
          <div class="card card-inset p-4 text-center t-muted">
            Hợp đồng chưa ký hoàn tất 2 bên nên chưa phát sinh thủ tục thanh lý trả phòng.
          </div>
        `;
      }
    }

    // Button Sign State
    const btnSign = $("#btn-landlord-sign-contract");
    const btnReqBc = $("#btn-landlord-req-blockchain");
    const studentDone3Steps = Boolean(contract.soCCCD && contract.daKySo && bb?.sinhVienDaKyXacNhan);

    if (btnReqBc) {
      if (contract.daNiemPhongBlockchain) {
        btnReqBc.style.display = "inline-flex";
        btnReqBc.disabled = true;
        btnReqBc.className = "btn btn-success";
        btnReqBc.innerHTML = `<i data-lucide="shield-check"></i>Đã chứng thực điện tử`;
      } else if (contract.yeuCauNiemPhongBlockchain) {
        btnReqBc.style.display = "inline-flex";
        btnReqBc.disabled = true;
        btnReqBc.className = "btn btn-secondary";
        btnReqBc.innerHTML = `<i data-lucide="clock"></i>Đã gửi yêu cầu (Chờ Admin duyệt)`;
      } else if (contract.chuTroDaKy && contract.trangThai === "DaKy") {
        btnReqBc.style.display = "inline-flex";
        btnReqBc.disabled = false;
        btnReqBc.className = "btn btn-accent";
        btnReqBc.innerHTML = `<i data-lucide="shield-check"></i>Gửi yêu cầu chứng thực hợp đồng`;
      } else {
        btnReqBc.style.display = "none";
      }
    }

    if (btnSign) {
      if (contract.trangThai === "DaChamDut") {
        btnSign.disabled = true;
        btnSign.innerHTML = `<i data-lucide="archive"></i>Hợp đồng đã thanh lý (Lưu trữ)`;
        btnSign.className = "btn btn-secondary";
      } else if (contract.chuTroDaKy) {
        btnSign.disabled = true;
        btnSign.innerHTML = `<i data-lucide="check-circle-2"></i>Đã ký xác nhận hoàn tất`;
        btnSign.className = "btn btn-success";
      } else if (!studentDone3Steps) {
        btnSign.disabled = true;
        btnSign.innerHTML = `<i data-lucide="clock"></i>Chờ người thuê hoàn tất đủ 3 biểu mẫu`;
        btnSign.className = "btn btn-secondary";
      } else {
        btnSign.disabled = false;
        btnSign.innerHTML = `<i data-lucide="file-signature"></i>Ký xác nhận hợp đồng &amp; Bàn giao`;
        btnSign.className = "btn btn-primary";
      }
    }

    contractModal.showModal();
    refreshIcons();
  }

  // Wire Landlord Sign Button Click
  const btnLandlordSign = $("#btn-landlord-sign-contract");
  if (btnLandlordSign) {
    btnLandlordSign.onclick = async () => {
      if (!activeContractId) return;

      const dateOv = collectLandlordModalDateOverrides();
      const periodLabel = dateOv
        ? `${fmtDateVN(dateOv.ngayBatDau)} → ${fmtDateVN(dateOv.ngayKetThuc)}`
        : `${fmtDateVN(activeContractDetail?.ngayBatDau)} → ${fmtDateVN(activeContractDetail?.ngayKetThuc)}`;

      const ok = await confirm({
        title: "Ký xác nhận hợp đồng & Biên bản bàn giao?",
        message: `Bạn xác nhận đã kiểm tra đầy đủ Tờ khai CT01, Hợp đồng điện tử (Thời hạn: ${periodLabel}) và Biên bản bàn giao phòng do người thuê tạo.\n\nSau khi bạn ký xác nhận, hợp đồng sẽ chính thức có hiệu lực pháp lý và phòng sẽ chuyển sang mục 'Phòng đang cho thuê'.`,
        confirmText: "Ký xác nhận ngay",
        cancelText: "Xem lại",
        tone: "primary"
      });
      if (!ok) return;

      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          if (dateOv && !activeContractDetail?.chuTroDaKy) {
            await TSV_API.ChuTro.capNhatThoiHanHopDong(activeContractId, dateOv);
          }

          const res = await TSV_API.ChuTro.kyHopDong(activeContractId);
          toast({
            type: "success",
            title: "Ký xác nhận thành công!",
            msg: res?.thongBao || "Hợp đồng đã có đủ chữ ký hai bên và chính thức có hiệu lực!"
          });

          if (activeContractDetail) {
            activeContractDetail.chuTroDaKy = true;
            activeContractDetail.trangThai = "DaKy";
            if (dateOv) {
              activeContractDetail.ngayBatDau = dateOv.ngayBatDau;
              activeContractDetail.ngayKetThuc = dateOv.ngayKetThuc;
              activeContractDetail.ngayDongTienHangThang = dateOv.ngayDongTienHangThang;
            }
            if (activeContractDetail.bienBanBanGiao) {
              activeContractDetail.bienBanBanGiao.chuTroDaKyXacNhan = true;
            }
          }

          if ($("#ll-contract-dates-editor")) {
            $("#ll-contract-dates-editor").style.display = "none";
            $("#ll-contract-dates-editor").innerHTML = "";
          }
          btnLandlordSign.disabled = true;
          btnLandlordSign.innerHTML = `<i data-lucide="check-circle-2"></i>Đã ký xác nhận hoàn tất`;
          btnLandlordSign.className = "btn btn-success";
          if ($("#ll-stamp-a")) {
            $("#ll-stamp-a").innerHTML = `<span class="badge badge-available"><i data-lucide="shield-check" class="i-xs"></i>Chủ trọ đã ký xác nhận điện tử</span>`;
          }
          refreshIcons();

          await Promise.all([loadRooms(), loadContracts(), loadRentedRooms()]);
        }
      } catch (err) {
        toast({
          type: "error",
          title: "Không thể ký hợp đồng",
          msg: err.message || "Vui lòng kiểm tra tiến độ hoàn tất hồ sơ của người thuê."
        });
      }
    };
  }

  // Wire Landlord Request Blockchain Notarization (Tải tệp PDF lên để niêm phong)
  const btnReqBlockchain = $("#btn-landlord-req-blockchain");
  const dialogUploadPdf = $("#dialog-landlord-upload-pdf");
  const formUploadPdf = $("#form-landlord-upload-pdf");
  const inpContractPdf = $("#inp-contract-pdf-file");
  const dropzonePdf = $("#dropzone-contract-pdf");
  const lblPdfName = $("#lbl-pdf-filename");
  const lblPdfSize = $("#lbl-pdf-filesize");
  const boxHashPreview = $("#pdf-preview-hash-box");
  const lblHashPreview = $("#lbl-pdf-hash-preview");
  const btnSubmitPdf = $("#btn-submit-pdf-upload");

  let selectedPdfFile = null;

  function resetPdfUploadForm() {
    selectedPdfFile = null;
    if (inpContractPdf) inpContractPdf.value = "";
    if (lblPdfName) lblPdfName.textContent = "Kéo thả tệp PDF vào đây hoặc bấm để chọn tệp";
    if (lblPdfSize) lblPdfSize.textContent = "Hỗ trợ tệp định dạng .PDF dung lượng tối đa 20MB";
    if (boxHashPreview) boxHashPreview.style.display = "none";
    if (btnSubmitPdf) btnSubmitPdf.disabled = true;
  }

  async function handlePdfFileSelected(file) {
    if (!file) return;
    if (!file.name.toLowerCase().endsWith(".pdf")) {
      toast({ type: "error", title: "Tệp không hợp lệ", msg: "Hệ thống chỉ chấp nhận tệp hợp đồng định dạng .PDF!" });
      return;
    }
    if (file.size > 20 * 1024 * 1024) {
      toast({ type: "error", title: "Tệp quá lớn", msg: "Dung lượng tệp PDF không được vượt quá 20MB!" });
      return;
    }

    selectedPdfFile = file;
    if (lblPdfName) lblPdfName.textContent = file.name;
    const sizeKb = (file.size / 1024).toFixed(1);
    const sizeMb = (file.size / (1024 * 1024)).toFixed(2);
    if (lblPdfSize) lblPdfSize.textContent = `Dung lượng: ${file.size > 1024 * 1024 ? sizeMb + ' MB' : sizeKb + ' KB'}`;

    // Tính toán mã băm cryptographic nhanh bằng CryptoSubtle để xem trước
    try {
      const buffer = await file.arrayBuffer();
      const hashBuffer = await crypto.subtle.digest("SHA-256", buffer);
      const hashHex = "0x" + Array.from(new Uint8Array(hashBuffer)).map(b => b.toString(16).padStart(2, '0')).join('');
      if (lblHashPreview) lblHashPreview.textContent = hashHex;
      if (boxHashPreview) boxHashPreview.style.display = "block";
    } catch {
      if (boxHashPreview) boxHashPreview.style.display = "none";
    }

    if (btnSubmitPdf) btnSubmitPdf.disabled = false;
    refreshIcons();
  }

  if (dropzonePdf && inpContractPdf) {
    dropzonePdf.onclick = () => inpContractPdf.click();
    inpContractPdf.onchange = (e) => {
      if (e.target.files && e.target.files[0]) {
        handlePdfFileSelected(e.target.files[0]);
      }
    };

    dropzonePdf.ondragover = (e) => { e.preventDefault(); dropzonePdf.style.borderColor = "#0284c7"; dropzonePdf.style.background = "#f0f9ff"; };
    dropzonePdf.ondragleave = (e) => { e.preventDefault(); dropzonePdf.style.borderColor = "var(--c-border)"; dropzonePdf.style.background = "var(--c-surface)"; };
    dropzonePdf.ondrop = (e) => {
      e.preventDefault();
      dropzonePdf.style.borderColor = "var(--c-border)";
      dropzonePdf.style.background = "var(--c-surface)";
      if (e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files[0]) {
        handlePdfFileSelected(e.dataTransfer.files[0]);
      }
    };
  }

  if (btnReqBlockchain) {
    btnReqBlockchain.onclick = () => {
      if (!activeContractId || !activeContractDetail) return;
      resetPdfUploadForm();
      if (dialogUploadPdf) dialogUploadPdf.showModal();
      refreshIcons();
    };
  }

  if (formUploadPdf) {
    formUploadPdf.onsubmit = async (e) => {
      e.preventDefault();
      if (!activeContractId || !selectedPdfFile) {
        toast({ type: "warning", title: "Chưa chọn tệp", msg: "Vui lòng chọn tệp PDF hợp đồng cần niêm phong." });
        return;
      }

      try {
        btnSubmitPdf.disabled = true;
        btnSubmitPdf.innerHTML = `<i data-lucide="loader-2" class="spin"></i>Đang tải tệp &amp; gửi yêu cầu...`;
        refreshIcons();

        const res = await TSV_API.ChuTro.yeuCauNiemPhongBlockchain(activeContractId, selectedPdfFile);

        toast({
          type: "success",
          title: "Đã gửi tệp PDF yêu cầu niêm phong!",
          msg: res?.thongBao || "Tệp PDF và mã băm đã được gửi tới Ban Quản trị để thẩm định."
        });

        if (dialogUploadPdf) dialogUploadPdf.close();

        activeContractDetail.yeuCauNiemPhongBlockchain = true;
        activeContractDetail.duongDanFilePdf = res?.duongDanFilePdf;
        activeContractDetail.tepPdfTenGoc = res?.tepPdfTenGoc;
        activeContractDetail.blockchainDataHash = res?.blockchainDataHash;

        btnReqBlockchain.className = "btn btn-secondary";
        btnReqBlockchain.innerHTML = `<i data-lucide="clock"></i>Đã gửi tệp (Chờ Admin duyệt)`;
        refreshIcons();
        await loadContracts();
      } catch (err) {
        toast({
          type: "error",
          title: "Không thể gửi yêu cầu",
          msg: err.message || "Vui lòng thử lại sau."
        });
        btnSubmitPdf.disabled = false;
        btnSubmitPdf.innerHTML = `<i data-lucide="send"></i>Gửi yêu cầu tới Ban Quản trị`;
        refreshIcons();
      }
    };
  }

  // Wire Print Contract Button Click
  const btnLandlordPrint = $("#btn-landlord-print-contract");
  if (btnLandlordPrint) {
    btnLandlordPrint.onclick = () => {
      if (!activeContractDetail) return;
      const mode = $("#sel-landlord-print-mode")?.value || "all";
      const ov = collectLandlordModalDateOverrides() || {};
      TSV.printContractDossier({ ...activeContractDetail, ...ov }, mode);
    };
  }

  // Wire Handover Checklist Customization
  const btnLlEditChecklist = $("#btn-ll-edit-checklist");
  const dialogEditHandover = $("#dialog-edit-handover-checklist");
  const formEditHandover = $("#form-edit-handover-checklist");
  const containerEditItems = $("#ll-edit-checklist-items");
  const btnAddHandoverItem = $("#btn-add-handover-item");

  const DEFAULT_HANDOVER_ITEMS = [
    { ten: "Chìa khóa phòng & thẻ cổng", tinhTrang: "Đủ bộ, hoạt động tốt", dat: true },
    { ten: "Hệ thống đèn chiếu sáng & ổ cắm", tinhTrang: "Hoạt động bình thường", dat: true },
    { ten: "Quạt / Máy điều hòa", tinhTrang: "Hoạt động tốt", dat: true },
    { ten: "Thiết bị vệ sinh, vòi sen, lavabo", tinhTrang: "Không rò rỉ, sạch sẽ", dat: true },
    { ten: "Cửa chính, cửa sổ & chốt khóa", tinhTrang: "Chắc chắn, an toàn", dat: true },
    { ten: "Tường, trần, nền gạch", tinhTrang: "Nguyên vẹn", dat: true }
  ];

  function createChecklistRowHtml(item = {}) {
    const ten = item.ten ?? item.Ten ?? item.name ?? "";
    const tinhTrang = item.tinhTrang ?? item.TinhTrang ?? item.note ?? "";
    return `
      <div class="row handover-edit-row" style="gap:8px;align-items:center">
        <input type="text" class="input input-sm inp-item-name" style="flex:1" placeholder="Tên trang thiết bị" value="${esc(ten)}">
        <input type="text" class="input input-sm inp-item-status" style="flex:1" placeholder="Tình trạng (ví dụ: Tốt, Mới...)" value="${esc(tinhTrang)}">
        <button type="button" class="btn btn-ghost btn-icon btn-xs btn-remove-item" title="Xóa thiết bị" style="color:var(--c-danger);flex-shrink:0">
          <i data-lucide="trash-2" class="i-xs"></i>
        </button>
      </div>
    `;
  }

  function bindChecklistRowEvents() {
    if (!containerEditItems) return;
    $$(".btn-remove-item", containerEditItems).forEach(btn => {
      btn.onclick = () => {
        const row = btn.closest(".handover-edit-row");
        if (row) row.remove();
      };
    });
  }

  if (btnAddHandoverItem) {
    btnAddHandoverItem.onclick = () => {
      if (!containerEditItems) return;
      const div = document.createElement("div");
      div.innerHTML = createChecklistRowHtml({ ten: "", tinhTrang: "Hoạt động tốt" });
      const newRow = div.firstElementChild;
      containerEditItems.appendChild(newRow);
      bindChecklistRowEvents();
      refreshIcons();
      newRow.querySelector(".inp-item-name")?.focus();
    };
  }

  if (btnLlEditChecklist) {
    btnLlEditChecklist.onclick = () => {
      if (!activeContractId || !activeContractDetail) {
        toast({ type: "warning", title: "Chưa chọn hợp đồng", msg: "Không tìm thấy thông tin hợp đồng." });
        return;
      }
      const bb = activeContractDetail.bienBanBanGiao;
      if (activeContractDetail.chuTroDaKy || activeContractDetail.trangThai !== "ChoKy" || bb?.sinhVienDaKyXacNhan || bb?.chuTroDaKyXacNhan) {
        toast({ type: "warning", title: "Đã khóa chỉnh sửa", msg: "Biên bản bàn giao đã được người thuê hoặc chủ trọ ký xác nhận." });
        return;
      }
      let items = (window.TSV && typeof TSV.normalizeHandoverChecklist === "function")
        ? TSV.normalizeHandoverChecklist(bb?.danhSachThietBiJson)
        : [];
      if (!Array.isArray(items) || items.length === 0) {
        items = DEFAULT_HANDOVER_ITEMS;
      }

      if (containerEditItems) {
        containerEditItems.innerHTML = items.map(it => createChecklistRowHtml(it)).join("");
        bindChecklistRowEvents();
      }

      if (dialogEditHandover) dialogEditHandover.showModal();
      refreshIcons();
    };
  }

  if (formEditHandover) {
    formEditHandover.onsubmit = async (e) => {
      e.preventDefault();
      if (!activeContractId || !activeContractDetail) return;
      const bbCur = activeContractDetail.bienBanBanGiao;
      if (activeContractDetail.chuTroDaKy || activeContractDetail.trangThai !== "ChoKy" || bbCur?.sinhVienDaKyXacNhan || bbCur?.chuTroDaKyXacNhan) {
        toast({ type: "warning", title: "Đã khóa chỉnh sửa", msg: "Biên bản bàn giao đã được ký xác nhận, không thể lưu thay đổi." });
        if (dialogEditHandover) dialogEditHandover.close();
        return;
      }

      const items = [];
      $$("#ll-edit-checklist-items .handover-edit-row").forEach(row => {
        const ten = row.querySelector(".inp-item-name")?.value.trim();
        const tinhTrang = row.querySelector(".inp-item-status")?.value.trim() || "";
        if (ten) {
          items.push({ ten, tinhTrang, dat: true });
        }
      });

      if (items.length === 0) {
        toast({ type: "warning", title: "Danh mục trống", msg: "Vui lòng nhập ít nhất 1 thiết bị bàn giao." });
        return;
      }

      const btnSave = $("#btn-save-handover-checklist");
      try {
        if (btnSave) {
          btnSave.disabled = true;
          btnSave.innerHTML = `<i data-lucide="loader-2" class="spin"></i>Đang lưu...`;
          refreshIcons();
        }

        const res = await TSV_API.ChuTro.capNhatThietBiBanGiao(activeContractId, items);
        toast({
          type: "success",
          title: "Cập nhật thành công!",
          msg: res?.thongBao || "Đã lưu danh mục thiết bị bàn giao phòng."
        });

        if (dialogEditHandover) dialogEditHandover.close();

        if (!activeContractDetail.bienBanBanGiao) {
          activeContractDetail.bienBanBanGiao = {};
        }
        activeContractDetail.bienBanBanGiao.danhSachThietBiJson = JSON.stringify(items);

        // Re-render checklist in Part 3
        const checklistWrap = $("#ll-handover-checklist");
        if (checklistWrap) {
          checklistWrap.innerHTML = items.map(it => `
            <div class="card p-2 t-xs row-between" style="background:#fff">
              <span><strong>${esc(it.ten || "")}</strong>${it.tinhTrang ? ` — <span class="t-muted">${esc(it.tinhTrang)}</span>` : ""}</span>
              <span class="badge ${it.dat !== false ? "badge-available" : "badge-pending"}">${it.dat !== false ? "Đạt" : "Lưu ý"}</span>
            </div>
          `).join("");
        }
      } catch (err) {
        toast({
          type: "error",
          title: "Không thể cập nhật danh mục",
          msg: err.message || "Vui lòng thử lại sau."
        });
      } finally {
        if (btnSave) {
          btnSave.disabled = false;
          btnSave.innerHTML = `<i data-lucide="save"></i>Lưu danh mục`;
          refreshIcons();
        }
      }
    };
  }

  // Quick Status Modal Form
  if ($("#quick-status-form")) {
    $("#quick-status-form").onsubmit = async (e) => {
      e.preventDefault();
      const newStatus = $("#sel-quick-status").value;
      const r = roomsData.find(x => x.id === editingRoomId);
      if (r) {
        try {
          if (window.TSV_API && TSV_API.isAuthenticated()) {
            const statusCode = newStatus === "available" ? 1 : (newStatus === "rented" ? 2 : 3);
            await TSV_API.ChuTro.doiTrangThaiPhong(editingRoomId, statusCode);
          }
        } catch (err) {
          toast({ type: "error", title: "Lỗi đổi trạng thái", msg: err.message });
          return;
        }
        r.status = newStatus;
        statusModal.close();
        updateCounts();
        renderTable();
        await loadRentedRooms();
        toast({ type: "success", title: "Cập nhật thành công", msg: `Phòng ${r.id} đã chuyển sang trạng thái mới.` });
      }
    };
  }

  // ==================== LANDLORD MESSENGER-STYLE DIRECT CHAT ====================
  function isLlTicketResolved(t) {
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

  function formatLlCountdown(targetDate, soGiayConLai) {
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

  function getFilteredLandlordChats() {
    if (activeLlChatFilter === "open") return landlordChats.filter(t => !isLlTicketResolved(t));
    if (activeLlChatFilter === "resolved") return landlordChats.filter(t => isLlTicketResolved(t));
    return landlordChats;
  }

  function buildLandlordChatMessagesHtml(t) {
    const isDirectChannel = String(t.phanLoai || "").includes("Trao đổi trực tiếp") || String(t.maPhieu || "").startsWith("TN-");
    const attachImg = t.anhDinhKemUrl ? img(t.anhDinhKemUrl) : "";
    const createdTime = formatChatTime(t.createdAt);
    const tenantName = t.hoTenSinhVien || "Người thuê";

    let html = "";
    if (isDirectChannel) {
      html += `
        <div class="tsv-msg tsv-msg--system">
          <div class="tsv-msg__bubble">
            Kênh nhắn tin trực tiếp với người thuê ${esc(tenantName)} — Phòng ${esc(t.phongTroId || "")}
          </div>
        </div>
      `;
    } else {
      html += `
        <div class="tsv-msg tsv-msg--theirs">
          <span class="avatar avatar-sm is-sage">${esc(initialsFromName(tenantName))}</span>
          <div class="tsv-msg__body">
            <div class="tsv-msg__bubble">
              <div class="t-xs" style="font-weight:700;color:var(--c-primary);margin-bottom:2px">${esc(tenantName)} · Gửi phản ánh</div>
              <strong style="display:block;margin-bottom:3px">📋 ${esc(t.tieuDe || "Phản ánh sự cố")}</strong>
              <div>${esc(t.moTa || "")}</div>
              ${attachImg ? `<img src="${esc(attachImg)}" class="tsv-msg__img" alt="Ảnh hiện trường" onclick="window.open('${esc(attachImg)}','_blank')">` : ""}
            </div>
            <div class="tsv-msg__meta">${esc(createdTime)}</div>
          </div>
        </div>
      `;
    }

    const comments = Array.isArray(t.danhSachBinhLuan) ? t.danhSachBinhLuan : [];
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

      const isMine = b.vaiTroNguoiGui === "ChuTro";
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
        const senderRole = (b.vaiTroNguoiGui === "QuanTriVien" || b.vaiTroNguoiGui === "Admin") ? "Quản trị viên" : "Người thuê";
        html += `
          <div class="tsv-msg tsv-msg--theirs">
            <span class="avatar avatar-sm is-sage">${esc(initialsFromName(b.hoTenNguoiGui || tenantName))}</span>
            <div class="tsv-msg__body">
              <div class="tsv-msg__bubble">
                <div class="t-xs" style="font-weight:700;color:var(--c-primary);margin-bottom:2px">
                  ${esc(b.hoTenNguoiGui || tenantName)} · ${esc(senderRole)}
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

  function renderLandlordChatThreads() {
    const wrap = $("#ll-chat-threads");
    if (!wrap) return;

    const filtered = getFilteredLandlordChats();
    if (!filtered.length) {
      wrap.innerHTML = `
        <div class="p-6 text-center state">
          <div class="state__icon" style="width:44px;height:44px;margin:0 auto 8px auto"><i data-lucide="inbox"></i></div>
          <strong class="t-small" style="display:block;margin-bottom:4px">Chưa có tin nhắn / phản ánh</strong>
          <p class="t-xs t-muted mb-0">Bạn có thể bấm "Nhắn tin người thuê" ở mục Phòng đang cho thuê để chủ động trò chuyện với sinh viên.</p>
        </div>
      `;
      refreshIcons();
      return;
    }

    wrap.innerHTML = filtered.map(t => {
      const resolved = isLlTicketResolved(t);
      const isActive = t.id === selectedLlChatId;
      const tenantName = t.hoTenSinhVien || "Người thuê";
      const code = t.maPhieu || ("PA-" + String(t.id || "").substring(0, 6));
      const comments = Array.isArray(t.danhSachBinhLuan) ? t.danhSachBinhLuan : [];
      const lastComment = comments.length > 0 ? comments[comments.length - 1] : null;
      const previewPrefix = lastComment
        ? (lastComment.vaiTroNguoiGui === "ChuTro" ? "Bạn: " : `${tenantName}: `)
        : `${tenantName}: `;
      const previewBody = lastComment ? (lastComment.noiDung || "📷 Hình ảnh") : (t.moTa || t.tieuDe || "");
      const lastTime = formatChatTime(lastComment?.createdAt || t.updatedAt || t.createdAt);
      const isUrgent = t.mucDo === "NghiemTrong" || t.mucDo === "KhanCap" || String(t.mucDo || "").includes("Khẩn");

      return `
        <div class="tsv-chat-thread ${isActive ? "is-active" : ""}" data-ll-select-chat="${esc(t.id)}">
          <div class="tsv-chat-thread__avatar">
            ${esc(initialsFromName(tenantName))}
            <span class="tsv-online-dot"></span>
          </div>
          <div class="tsv-chat-thread__body">
            <div class="tsv-chat-thread__top">
              <span class="tsv-chat-thread__name">${esc(tenantName)} · <code style="font-size:11px">${esc(t.phongTroId || "")}</code></span>
              <span class="tsv-chat-thread__time">${esc(lastTime)}</span>
            </div>
            <div class="t-xs t-strong t-truncate" style="color:var(--c-text)">${esc(t.tieuDe || "Trao đổi trực tiếp")}</div>
            <div class="tsv-chat-thread__sub">${esc(previewPrefix + previewBody)}</div>
            <div class="tsv-chat-thread__tags">
              <span class="badge badge-neutral" style="font-size:10px;padding:1px 6px">#${esc(code)}</span>
              ${isUrgent && !resolved ? `<span class="badge badge-error" style="font-size:10px;padding:1px 6px">Khẩn cấp</span>` : ""}
              <span class="badge ${resolved ? "badge-available" : "badge-pending"}" style="font-size:10px;padding:1px 6px">
                ${resolved ? "Đã xong" : (t.trangThai === "Moi" ? "Mới nhận" : "Đang trao đổi")}
              </span>
            </div>
          </div>
        </div>
      `;
    }).join("");

    $$("[data-ll-select-chat]", wrap).forEach(el => {
      el.onclick = () => {
        selectedLlChatId = el.dataset.llSelectChat;
        llRenderedChatSig = "";
        $("#ll-messenger-box")?.classList.add("is-thread-open");
        renderLandlordChatThreads();
        renderLandlordChatMain(false);
      };
    });

    refreshIcons();
  }

  function renderLandlordChatMain(silent = false) {
    const mainEl = $("#ll-chat-main");
    if (!mainEl) return;

    const ticket = landlordChats.find(x => x.id === selectedLlChatId);
    if (!ticket) {
      llRenderedChatSig = "";
      mainEl.innerHTML = `
        <div class="state" style="margin:auto;padding:32px">
          <div class="state__icon"><i data-lucide="messages-square"></i></div>
          <h3>Chọn hội thoại người thuê</h3>
          <p class="t-muted" style="max-width:420px;margin:0 auto">
            Khi sinh viên gửi phản ánh bất cập hoặc bạn bấm <strong>"Nhắn tin người thuê"</strong> ở thẻ Phòng đang cho thuê, nội dung trao đổi trực tiếp sẽ mở ngay tại đây.
          </p>
        </div>
      `;
      refreshIcons();
      return;
    }

    const comments = Array.isArray(ticket.danhSachBinhLuan) ? ticket.danhSachBinhLuan : [];
    const lastCommentId = comments.length ? comments[comments.length - 1].id : "";
    const sig = `${ticket.id}|${ticket.trangThai}|${comments.length}|${lastCommentId}|${llChatPhotoUrl}`;

    if (silent && sig === llRenderedChatSig) {
      return;
    }

    const existingInput = $("#ll-chat-input");
    const isTypingNow = silent && existingInput && (document.activeElement === existingInput || existingInput.value.trim().length > 0);
    if (isTypingNow && $("#ll-chat-stream") && llRenderedChatSig.startsWith(ticket.id + "|")) {
      llRenderedChatSig = sig;
      const streamEl = $("#ll-chat-stream");
      streamEl.innerHTML = buildLandlordChatMessagesHtml(ticket);
      streamEl.scrollTop = streamEl.scrollHeight;
      return;
    }

    const preservedDraft = existingInput && llRenderedChatSig.startsWith(ticket.id + "|") ? existingInput.value : "";
    llRenderedChatSig = sig;

    const resolved = isLlTicketResolved(ticket);
    const isLiquidated = !!ticket.thoiGianTuDongXoa;
    const tenantName = ticket.hoTenSinhVien || "Người thuê";
    const tenantPhone = ticket.soDienThoaiSinhVien || "";
    const code = ticket.maPhieu || ("PA-" + String(ticket.id || "").substring(0, 6));
    const isDirectChannel = String(ticket.phanLoai || "").includes("Trao đổi trực tiếp") || String(ticket.maPhieu || "").startsWith("TN-");
    const attachImg = ticket.anhDinhKemUrl ? img(ticket.anhDinhKemUrl) : "";

    const quickReplies = [
      "Chủ trọ đã nhận thông tin, sẽ ghé kiểm tra sớm nhé!",
      "Chiều nay thợ sẽ qua sửa, em có ở phòng không?",
      "Đã khắc phục xong, em kiểm tra lại giúp cô/chú nhé!",
      "Cảm ơn em đã báo kịp thời nhé!"
    ];

    mainEl.innerHTML = `
      <div class="tsv-chat-header">
        <div class="tsv-chat-header__partner">
          <button type="button" class="btn btn-ghost btn-icon btn-sm tsv-chat-back-btn" id="btn-ll-chat-back" title="Danh sách hội thoại">
            <i data-lucide="arrow-left"></i>
          </button>
          <div class="tsv-chat-thread__avatar" style="width:40px;height:40px;font-size:13px">
            ${esc(initialsFromName(tenantName))}
            <span class="tsv-online-dot"></span>
          </div>
          <div>
            <div class="row" style="gap:8px;align-items:center;flex-wrap:wrap">
              <strong style="font-size:15px">${esc(tenantName)}</strong>
              <code class="code">${esc(ticket.phongTroId || "")}</code>
              <span class="badge ${isLiquidated ? "badge-neutral" : (resolved ? "badge-available" : "badge-pending")}" style="font-size:11px">
                ${isLiquidated ? "Đã thanh lý (Chỉ đọc)" : (resolved ? "Đã giải quyết" : (ticket.trangThai === "Moi" ? "Mới nhận" : "Đang xử lý"))}
              </span>
            </div>
            <div class="t-xs t-muted">
              #${esc(code)} · ${esc(ticket.tieuDePhong || "")}
              ${tenantPhone ? ` · SĐT: <strong>${esc(tenantPhone)}</strong>` : ""}
            </div>
          </div>
        </div>
        <div class="row-wrap" style="gap:6px">
          <button type="button" class="btn btn-ghost btn-sm" id="btn-ll-chat-open-hd" title="Xem hợp đồng phòng này">
            <i data-lucide="file-text"></i>Hợp đồng
          </button>
          ${!isDirectChannel && !isLiquidated ? (!resolved ? `
            <button type="button" class="btn btn-success btn-sm" id="btn-ll-mark-resolved">
              <i data-lucide="circle-check"></i>Đã khắc phục xong
            </button>
          ` : `
            <button type="button" class="btn btn-secondary btn-sm" id="btn-ll-reopen-ticket">
              <i data-lucide="rotate-ccw"></i>Mở lại xử lý
            </button>
          `) : ""}
        </div>
      </div>

      ${isLiquidated ? `
        <div class="tsv-chat-countdown-bar" style="background:#FFFBEB;color:#92400E;padding:9px 16px;border-bottom:1px solid #FDE68A;font-size:12.5px;display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:8px">
          <div class="row" style="gap:8px;align-items:center">
            <i data-lucide="clock" class="i-sm" style="color:#D97706"></i>
            <span>Phòng đã hoàn tất thanh lý. Toàn bộ tin nhắn &amp; ảnh phòng này sẽ tự động xóa sau:</span>
          </div>
          <strong id="ll-chat-countdown-timer" style="color:#B45309;font-family:monospace;font-size:13.5px">${formatLlCountdown(ticket.thoiGianTuDongXoa, ticket.soGiayConLai)}</strong>
        </div>
      ` : ""}

      ${!isDirectChannel ? `
        <div class="tsv-chat-pinned">
          <div class="tsv-chat-pinned__info">
            <div class="row" style="gap:6px;margin-bottom:2px;flex-wrap:wrap">
              <span class="badge badge-neutral" style="font-size:10.5px"><i data-lucide="wrench" class="i-xs"></i>${esc(ticket.phanLoai || "Sự cố phòng")}</span>
              <span class="t-xs t-muted">Gửi ngày ${fmtDateVN(ticket.createdAt)}</span>
            </div>
            <strong class="t-small" style="display:block;color:var(--c-text)">${esc(ticket.tieuDe || "")}</strong>
          </div>
          ${attachImg ? `<img src="${esc(attachImg)}" class="tsv-chat-pinned__thumb" alt="Ảnh hiện trường" onclick="window.open('${esc(attachImg)}','_blank')">` : ""}
        </div>
      ` : ""}

      <div class="tsv-chat-stream" id="ll-chat-stream">
        ${buildLandlordChatMessagesHtml(ticket)}
      </div>

      ${isLiquidated ? `
        <div class="p-2 t-xs t-muted" style="text-align:center;background:var(--c-bg-subtle,#F9FAFB);border-top:1px solid var(--c-border)">
          🔒 Kênh trao đổi đã đóng sau khi thanh lý phòng. Lịch sử được lưu tạm thời để đối soát trong 24h.
        </div>
      ` : `
        <div class="tsv-chat-quick-bar">
          ${quickReplies.map(q => `<button type="button" class="tsv-quick-chip" data-ll-quick="${esc(q)}">${esc(q)}</button>`).join("")}
        </div>
      `}

      ${llChatPhotoUrl && !isLiquidated ? `
        <div class="tsv-chat-attach-preview">
          <img src="${esc(img(llChatPhotoUrl))}" alt="Ảnh đính kèm">
          <span class="t-xs t-strong" style="flex:1">Đã đính kèm ảnh: ${esc(llChatPhotoName || "Ảnh phản hồi")}</span>
          <button type="button" class="btn btn-ghost btn-sm text-error" id="btn-ll-remove-chat-photo"><i data-lucide="x"></i>Bỏ ảnh</button>
        </div>
      ` : ""}

      <form class="tsv-chat-composer" id="form-ll-chat-send">
        <button type="button" class="btn btn-secondary btn-icon" id="btn-ll-pick-chat-photo" title="Đính kèm hình ảnh" ${isLiquidated ? "disabled style='opacity:0.4;pointer-events:none'" : ""}>
          <i data-lucide="image-plus"></i>
        </button>
        <textarea id="ll-chat-input" rows="1" ${isLiquidated ? 'disabled placeholder="Cuộc trò chuyện đang trong chế độ chỉ đọc để đối soát và sẽ tự động xóa sau 24 giờ."' : `placeholder="Nhập tin nhắn gửi ${esc(tenantName)}... (Nhấn Enter để gửi, Shift+Enter xuống dòng)"`}>${isLiquidated ? "" : esc(preservedDraft)}</textarea>
        <button type="submit" class="btn btn-primary" id="btn-ll-send-msg" style="height:40px;padding:0 16px" ${isLiquidated ? "disabled style='opacity:0.4;pointer-events:none'" : ""}>
          <i data-lucide="send"></i>Gửi
        </button>
      </form>
    `;

    const streamEl = $("#ll-chat-stream");
    if (streamEl) streamEl.scrollTop = streamEl.scrollHeight;

    if ($("#btn-ll-chat-back")) {
      $("#btn-ll-chat-back").onclick = () => $("#ll-messenger-box")?.classList.remove("is-thread-open");
    }
    if ($("#btn-ll-chat-open-hd")) {
      $("#btn-ll-chat-open-hd").onclick = () => openContractModalByRoom(ticket.phongTroId);
    }
    if ($("#btn-ll-mark-resolved")) {
      $("#btn-ll-mark-resolved").onclick = () => updateLandlordTicketStatus(ticket.id, "DaGiaiQuyet");
    }
    if ($("#btn-ll-reopen-ticket")) {
      $("#btn-ll-reopen-ticket").onclick = () => updateLandlordTicketStatus(ticket.id, "DangXuLy");
    }
    if ($("#btn-ll-pick-chat-photo")) {
      $("#btn-ll-pick-chat-photo").onclick = () => $("#inp-ll-chat-photo")?.click();
    }
    if ($("#btn-ll-remove-chat-photo")) {
      $("#btn-ll-remove-chat-photo").onclick = () => {
        llChatPhotoUrl = "";
        llChatPhotoName = "";
        llRenderedChatSig = "";
        renderLandlordChatMain(false);
      };
    }

    $$("[data-ll-quick]", mainEl).forEach(chip => {
      chip.onclick = () => {
        const inp = $("#ll-chat-input");
        if (!inp) return;
        inp.value = chip.dataset.llQuick || "";
        inp.focus();
      };
    });

    const chatInp = $("#ll-chat-input");
    if (chatInp) {
      chatInp.addEventListener("keydown", (ev) => {
        if (ev.key === "Enter" && !ev.shiftKey) {
          ev.preventDefault();
          $("#form-ll-chat-send")?.requestSubmit();
        }
      });
    }

    const chatForm = $("#form-ll-chat-send");
    if (chatForm) {
      chatForm.onsubmit = async (ev) => {
        ev.preventDefault();
        await sendLandlordChatMessage(ticket.id);
      };
    }

    if (llCountdownTimerId) {
      clearInterval(llCountdownTimerId);
      llCountdownTimerId = null;
    }
    if (isLiquidated && ticket.thoiGianTuDongXoa) {
      llCountdownTimerId = setInterval(() => {
        const el = $("#ll-chat-countdown-timer");
        if (!el) {
          clearInterval(llCountdownTimerId);
          llCountdownTimerId = null;
          return;
        }
        const txt = formatLlCountdown(ticket.thoiGianTuDongXoa);
        el.textContent = txt;
        if (txt.includes("Hết hạn")) {
          clearInterval(llCountdownTimerId);
          llCountdownTimerId = null;
          loadLandlordChats(false);
        }
      }, 1000);
    }

    refreshIcons();
  }

  async function sendLandlordChatMessage(ticketId) {
    if (isSendingLlMsg || !ticketId) return;
    const inp = $("#ll-chat-input");
    const text = inp?.value.trim() || "";
    const photo = llChatPhotoUrl || null;
    if (!text && !photo) return;

    isSendingLlMsg = true;
    const sendBtn = $("#btn-ll-send-msg");
    if (sendBtn) sendBtn.disabled = true;

    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        await TSV_API.ChuTro.themBinhLuanPhanAnh(ticketId, {
          noiDung: text || "📷 Đã gửi một hình ảnh",
          anhDinhKemUrl: photo
        });
        if (inp) inp.value = "";
        llChatPhotoUrl = "";
        llChatPhotoName = "";
        llRenderedChatSig = "";
        await loadLandlordChats(false);
        setTimeout(() => $("#ll-chat-input")?.focus(), 50);
      }
    } catch (err) {
      toast({ type: "error", title: "Không gửi được tin nhắn", msg: err.message });
    } finally {
      isSendingLlMsg = false;
      if (sendBtn) sendBtn.disabled = false;
    }
  }

  async function updateLandlordTicketStatus(ticketId, newStatus) {
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        await TSV_API.ChuTro.capNhatTrangThaiPhanAnh(ticketId, {
          trangThai: newStatus,
          ghiChu: newStatus === "DaGiaiQuyet"
            ? "Chủ trọ đã xác nhận khắc phục xong sự cố."
            : "Chủ trọ đã mở lại phiếu để tiếp tục hỗ trợ."
        });
        llRenderedChatSig = "";
        await Promise.all([loadLandlordChats(false), loadRentedRooms()]);
        toast({
          type: "success",
          title: newStatus === "DaGiaiQuyet" ? "Đã đánh dấu khắc phục xong!" : "Đã mở lại cuộc trò chuyện!"
        });
      }
    } catch (err) {
      toast({ type: "error", title: "Lỗi cập nhật trạng thái", msg: err.message });
    }
  }

  async function openLandlordDirectChatByRoom(phongTroId) {
    if (!phongTroId) return;
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.ChuTro.moTroChuyenNguoiThue({ phongTroId });
        const conv = res?.duLieu || res;
        const convId = res?.id || conv?.id;
        if (convId) selectedLlChatId = convId;
        activeLlChatFilter = "all";
        $$("#ll-chat-filter-tabs button").forEach(b => b.classList.toggle("is-active", b.dataset.llChatFilter === "all"));
        llRenderedChatSig = "";
        await loadLandlordChats(false);
        $("#ll-messenger-box")?.classList.add("is-thread-open");
        $("#chat-section")?.scrollIntoView({ behavior: "smooth", block: "start" });
        setTimeout(() => $("#ll-chat-input")?.focus(), 200);
      }
    } catch (err) {
      toast({
        type: "warning",
        title: "Chưa thể mở trò chuyện",
        msg: err.message || "Phòng này hiện chưa có người thuê đang hiệu lực."
      });
    }
  }

  async function loadLandlordChats(silent = false) {
    try {
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const res = await TSV_API.ChuTro.getPhanAnhs({ trangThai: "TatCa" });
        const list = res?.duLieu || res?.DuLieu || (Array.isArray(res) ? res : []);
        landlordChats = Array.isArray(list) ? list : [];

        const allC = landlordChats.length;
        const openC = landlordChats.filter(t => !isLlTicketResolved(t)).length;
        const doneC = landlordChats.filter(t => isLlTicketResolved(t)).length;

        if ($("#ll-chat-count-all")) $("#ll-chat-count-all").textContent = allC;
        if ($("#ll-chat-count-open")) $("#ll-chat-count-open").textContent = openC;
        if ($("#ll-chat-count-done")) $("#ll-chat-count-done").textContent = doneC;
        if ($("#head-chat-open-count")) $("#head-chat-open-count").textContent = openC;
        if ($("#rented-kpi-issues")) $("#rented-kpi-issues").textContent = `${openC} mục`;

        const filtered = getFilteredLandlordChats();
        if (!selectedLlChatId || !landlordChats.some(x => x.id === selectedLlChatId)) {
          selectedLlChatId = filtered[0]?.id || landlordChats[0]?.id || null;
        }

        renderLandlordChatThreads();
        renderLandlordChatMain(silent);
        return;
      }
    } catch (err) {
      if (!silent) console.warn("Lỗi tải hội thoại chủ trọ:", err);
    }

    if (!silent) {
      renderLandlordChatThreads();
      renderLandlordChatMain(false);
    }
  }

  const inpLlChatPhoto = $("#inp-ll-chat-photo");
  if (inpLlChatPhoto) {
    inpLlChatPhoto.onchange = async () => {
      const file = inpLlChatPhoto.files && inpLlChatPhoto.files[0];
      if (!file) return;
      toast({ type: "info", title: "Đang tải ảnh đính kèm...", msg: file.name });
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const res = await TSV_API.ChuTro.uploadAnh(file);
          const url = res?.duLieu?.[0] || res?.DuLieu?.[0] || (Array.isArray(res) ? res[0] : null);
          if (url) {
            llChatPhotoUrl = url;
            llChatPhotoName = file.name;
            llRenderedChatSig = "";
            renderLandlordChatMain(false);
            $("#ll-chat-input")?.focus();
          }
        }
      } catch (err) {
        toast({ type: "error", title: "Lỗi tải ảnh", msg: err.message });
      }
      inpLlChatPhoto.value = "";
    };
  }

  $$("#ll-chat-filter-tabs button").forEach(btn => {
    btn.onclick = () => {
      $$("#ll-chat-filter-tabs button").forEach(b => b.classList.toggle("is-active", b === btn));
      activeLlChatFilter = btn.dataset.llChatFilter || "all";
      llRenderedChatSig = "";
      renderLandlordChatThreads();
      const filtered = getFilteredLandlordChats();
      if (!filtered.some(x => x.id === selectedLlChatId)) {
        selectedLlChatId = filtered[0]?.id || null;
      }
      renderLandlordChatMain(false);
    };
  });

  // Room Tab switcher
  if (tabs) {
    tabs.addEventListener("click", async e => {
      const btn = e.target.closest("button");
      if (btn) {
        tabs.querySelectorAll("button").forEach(b => {
          b.classList.remove("is-active");
          b.setAttribute("aria-selected", "false");
        });
        btn.classList.add("is-active");
        btn.setAttribute("aria-selected", "true");
        activeFilter = btn.dataset.statusFilter;
        if (activeFilter === "trash") {
          await loadTrashRooms();
        }
        renderTable();
      }
    });
  }

  // Contract Tab switcher
  if (contractTabs) {
    contractTabs.addEventListener("click", e => {
      const btn = e.target.closest("button");
      if (btn) {
        contractTabs.querySelectorAll("button").forEach(b => {
          b.classList.remove("is-active");
          b.setAttribute("aria-selected", "false");
        });
        btn.classList.add("is-active");
        btn.setAttribute("aria-selected", "true");
        activeContractFilter = btn.dataset.contractFilter;
        renderContractsTable();
      }
    });
  }

  // Filter events
  if ($("#room-search")) $("#room-search").oninput = (e) => { searchQuery = e.target.value.trim().toLowerCase(); renderTable(); };
  if ($("#room-type-filter")) $("#room-type-filter").onchange = (e) => { activeType = e.target.value; renderTable(); };
  if ($("#room-sort")) $("#room-sort").onchange = (e) => { activeSort = e.target.value; renderTable(); };

  await Promise.all([
    loadContracts(),
    loadRooms(),
    loadTrashRooms(),
    loadRentedRooms(),
    loadLandlordChats(false)
  ]);

  // Tự động đồng bộ tin nhắn mới mỗi 4.5 giây
  setInterval(() => {
    if (!document.hidden && $("#chat-section")) {
      loadLandlordChats(true);
    }
  }, 4500);

  function syncSectionHashScroll() {
    const h = window.location.hash;
    $$(".sidebar__link").forEach(link => {
      const href = link.getAttribute("href") || "";
      if (h && href.endsWith(h)) {
        link.setAttribute("aria-current", "page");
      } else if (!h && href === "landlord-rooms.html") {
        link.setAttribute("aria-current", "page");
      } else if (href.startsWith("landlord-rooms.html")) {
        link.removeAttribute("aria-current");
      }
    });

    if (h === "#contracts-section" || h === "#rented-section" || h === "#chat-section") {
      setTimeout(() => {
        $(h)?.scrollIntoView({ behavior: "smooth", block: "start" });
      }, 120);
    }
  }

  window.addEventListener("hashchange", syncSectionHashScroll);

  const checkoutRoomParam = urlParams.get("checkoutRoom");
  if (checkoutRoomParam) {
    setTimeout(() => {
      openCheckoutModal(checkoutRoomParam.trim());
    }, 180);
  } else if (window.location.hash) {
    syncSectionHashScroll();
  }

  async function openLandlordRenewModal(hdId) {
    let hd = contractsData.find(x => x.id === hdId);
    if (!hd) {
      try {
        const res = await TSV_API.ChuTro.getChiTietHopDong(hdId);
        hd = res?.duLieu || res;
      } catch (err) {
        toast({ type: "error", title: "Không tải được hợp đồng", msg: err.message });
        return;
      }
    }
    if (!hd) return;

    let dlg = document.getElementById("modal-landlord-renew-dynamic");
    if (!dlg) {
      dlg = document.createElement("dialog");
      dlg.id = "modal-landlord-renew-dynamic";
      dlg.className = "modal";
      dlg.style.maxWidth = "520px";
      dlg.innerHTML = `
        <div class="modal-head">
          <div class="row" style="gap:10px">
            <span class="icon-tile is-accent"><i data-lucide="calendar-plus"></i></span>
            <div>
              <h3 class="h3 mb-0">Gia hạn hợp đồng thuê phòng</h3>
              <p class="t-xs t-muted mb-0" id="ll-renew-subtitle"></p>
            </div>
          </div>
          <button type="button" class="btn btn-ghost btn-sm" id="ll-renew-close"><i data-lucide="x"></i></button>
        </div>
        <form id="ll-renew-form" class="modal-body stack" style="gap:14px">
          <div id="ll-renew-student-req" class="p-3 card" style="display:none;background:#EEF2FF;border:1px solid #A5B4FC;font-size:13px;color:#312E81"></div>
          <div class="p-3 card" style="background:var(--c-surface-variant);font-size:12px">
            Hệ thống sẽ tạo <strong>hợp đồng gia hạn kế thừa (#HD-...-GH1)</strong> ở trạng thái <strong>Chờ ký</strong> để hai bên ký xác nhận lại. Hợp đồng cũ, hóa đơn cũ và chứng thực Blockchain cũ sẽ được bảo toàn nguyên vẹn.
          </div>
          <div class="field">
            <label class="label">Thời hạn gia hạn thêm (tháng)</label>
            <select class="select" id="ll-renew-months">
              <option value="3">3 tháng</option>
              <option value="6" selected>6 tháng</option>
              <option value="12">12 tháng (1 năm)</option>
              <option value="custom">Tự chọn ngày kết thúc mới</option>
            </select>
          </div>
          <div class="field" id="ll-renew-date-wrap" style="display:none">
            <label class="label">Ngày kết thúc mới</label>
            <input type="date" class="input" id="ll-renew-enddate">
          </div>
          <div class="field">
            <label class="label">Giá thuê tháng mới (VNĐ — để trống nếu giữ nguyên)</label>
            <input type="number" min="0" step="50000" class="input" id="ll-renew-price">
          </div>
          <div class="field">
            <label class="label">Ghi chú / Phản hồi</label>
            <textarea class="textarea" id="ll-renew-note" rows="2" placeholder="Ghi chú gia hạn hoặc lý do nếu từ chối..."></textarea>
          </div>
          <div class="modal-foot" style="padding:0;border:0;justify-content:flex-end;gap:8px;flex-wrap:wrap">
            <button type="button" class="btn btn-ghost btn-sm" id="ll-renew-cancel">Đóng</button>
            <button type="button" class="btn btn-ghost btn-sm t-error" id="ll-renew-reject" style="display:none;color:var(--c-error)">
              <i data-lucide="x-circle"></i>Từ chối yêu cầu
            </button>
            <button type="submit" class="btn btn-primary btn-sm">
              <i data-lucide="check-circle"></i>Xác nhận gia hạn &amp; Tạo HĐ mới
            </button>
          </div>
        </form>
      `;
      document.body.appendChild(dlg);
      dlg.querySelector("#ll-renew-close").onclick = () => dlg.close();
      dlg.querySelector("#ll-renew-cancel").onclick = () => dlg.close();
      dlg.querySelector("#ll-renew-months").onchange = (ev) => {
        dlg.querySelector("#ll-renew-date-wrap").style.display = ev.target.value === "custom" ? "block" : "none";
      };
    }

    const req = hd.yeuCauGiaHan;
    const hasPendingReq = Boolean(hd.coYeuCauGiaHan || req?.dangChoXuLy);
    dlg.querySelector("#ll-renew-subtitle").textContent = `HĐ #${hd.maHopDong || hd.id} · ${hd.hoTenSinhVien || "Sinh viên"} · Hết hạn: ${fmtDateVN(hd.ngayKetThuc)}`;
    const reqBox = dlg.querySelector("#ll-renew-student-req");
    const rejectBtn = dlg.querySelector("#ll-renew-reject");
    const monthsSel = dlg.querySelector("#ll-renew-months");
    const dateWrap = dlg.querySelector("#ll-renew-date-wrap");
    const endDateInp = dlg.querySelector("#ll-renew-enddate");
    const priceInp = dlg.querySelector("#ll-renew-price");
    const noteInp = dlg.querySelector("#ll-renew-note");

    priceInp.value = hd.giaThueThang ? String(hd.giaThueThang) : "";
    noteInp.value = "";

    if (hasPendingReq && req) {
      reqBox.style.display = "block";
      reqBox.innerHTML = `<strong>Yêu cầu của Sinh viên:</strong> Xin gia hạn đến <strong>${fmtDateVN(req.ngayKetThucDeXuat)}</strong>${req.soThangGiaHan ? ` (${req.soThangGiaHan} tháng)` : ""}${req.ghiChuSinhVien ? `<br>Ghi chú: <em>${esc(req.ghiChuSinhVien)}</em>` : ""}`;
      rejectBtn.style.display = "inline-flex";
      if (req.soThangGiaHan && ["3", "6", "12"].includes(String(req.soThangGiaHan))) {
        monthsSel.value = String(req.soThangGiaHan);
        dateWrap.style.display = "none";
      } else if (req.ngayKetThucDeXuat) {
        monthsSel.value = "custom";
        dateWrap.style.display = "block";
        endDateInp.value = String(req.ngayKetThucDeXuat).slice(0, 10);
      }
    } else {
      reqBox.style.display = "none";
      rejectBtn.style.display = "none";
      monthsSel.value = "6";
      dateWrap.style.display = "none";
      endDateInp.value = "";
    }

    rejectBtn.onclick = async () => {
      try {
        await TSV_API.ChuTro.giaHanHopDong(hd.id, {
          chapNhan: false,
          ghiChu: noteInp.value.trim() || "Chủ trọ chưa đồng ý gia hạn."
        });
        dlg.close();
        await Promise.all([loadContracts(), loadRentedRooms()]);
        toast({ type: "info", title: "Đã từ chối yêu cầu gia hạn", msg: "Thông báo từ chối đã được cập nhật cho Sinh viên." });
      } catch (err) {
        toast({ type: "error", title: "Lỗi xử lý", msg: err.message });
      }
    };

    dlg.querySelector("#ll-renew-form").onsubmit = async (ev) => {
      ev.preventDefault();
      const mVal = monthsSel.value;
      const endVal = endDateInp.value;
      if (mVal === "custom" && !endVal) {
        toast({ type: "warning", title: "Thiếu ngày kết thúc", msg: "Vui lòng chọn ngày kết thúc mới." });
        return;
      }
      try {
        const res = await TSV_API.ChuTro.giaHanHopDong(hd.id, {
          chapNhan: true,
          soThangGiaHan: mVal === "custom" ? null : Number(mVal),
          ngayKetThucMoi: mVal === "custom" ? endVal : null,
          giaThueMoi: priceInp.value ? Number(priceInp.value) : null,
          ghiChu: noteInp.value.trim() || null
        });
        dlg.close();
        await Promise.all([loadContracts(), loadRentedRooms()]);
        toast({
          type: "success",
          title: `Đã tạo hợp đồng gia hạn #${res?.maHopDongMoi || ""}`,
          msg: res?.thongBao || "Hợp đồng gia hạn mới đang ở trạng thái Chờ ký."
        });
      } catch (err) {
        toast({ type: "error", title: "Lỗi gia hạn hợp đồng", msg: err.message });
      }
    };

    dlg.showModal();
    refreshIcons();
  }

  refreshIcons();
})();
