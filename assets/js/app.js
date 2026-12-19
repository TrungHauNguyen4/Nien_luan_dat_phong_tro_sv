/* ==========================================================================
   TRỌ SINH VIÊN — CORE UI (dùng chung cho mọi trang)
   - Render header / footer / sidebar / topbar
   - Helpers: định dạng giá, badge trạng thái, Room Card
   - Tương tác: toast, confirm modal, dropdown, drawer, yêu thích, so sánh
   ========================================================================== */
(function () {
  const D = window.TSV_DATA || {
    amenities: {
      wifi: { label: "Wi-Fi", icon: "wifi" },
      ac: { label: "Điều hòa", icon: "air-vent" },
      parking: { label: "Chỗ để xe", icon: "bike" },
      wc: { label: "WC riêng", icon: "bath" },
      kitchen: { label: "Bếp riêng", icon: "cooking-pot" },
      heater: { label: "Máy nước nóng", icon: "thermometer" },
      washer: { label: "Máy giặt", icon: "washing-machine" },
      freehour: { label: "Giờ giấc tự do", icon: "clock" },
      security: { label: "Camera an ninh", icon: "cctv" },
      loft: { label: "Gác lửng", icon: "layers" },
      fridge: { label: "Tủ lạnh", icon: "refrigerator" },
      balcony: { label: "Ban công", icon: "sun" }
    },
    schools: [],
    areas: [],
    types: ["Phòng trọ", "Chung cư mini", "Ở ghép", "Nhà nguyên căn"],
    landlords: [],
    rooms: [],
    listings: [],
    inquiries: [],
    users: [],
    reports: []
  };
  window.TSV_DATA = D;
  const LS_FAV = "tsv_favorites";
  const LS_CMP = "tsv_compare";
  const MAX_COMPARE = 4;

  const $ = (s, el = document) => el.querySelector(s);
  const $$ = (s, el = document) => Array.from(el.querySelectorAll(s));
  const ic = (name, cls = "") => `<i data-lucide="${name}"${cls ? ` class="${cls}"` : ""} aria-hidden="true"></i>`;
  const esc = (s) => String(s ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));

  /* ---------- Định dạng ---------- */
  const fmtVND = (n) => (n || 0).toLocaleString("vi-VN") + " đ";
  const fmtShort = (n) => {
    if (n >= 1e6) return (Math.round(n / 1e5) / 10).toLocaleString("vi-VN") + " triệu";
    return Math.round(n / 1000).toLocaleString("vi-VN") + " nghìn";
  };
  const fmtTag = (n) => (n >= 1e6 ? (Math.round(n / 1e5) / 10).toLocaleString("vi-VN") + " tr" : Math.round(n / 1000) + "k");
  const fmtWard = (w) => {
    if (!w) return "--";
    let s = String(w).trim();
    s = s.replace(/^P\.?\s*Phường\s+/i, "Phường ");
    if (/^(phường|p\.|xã|thị trấn)\s+/i.test(s)) return s;
    return `Phường ${s}`;
  };
  const fmtKm = (val) => {
    if (val === null || val === undefined || isNaN(val)) return "~ 1.0 km";
    const n = Number(val);
    if (n >= 50) {
      return (n / 1000).toFixed(1) + " km";
    }
    return (Math.round(n * 10) / 10).toFixed(1) + " km";
  };
  const timeAgo = (val) => {
    if (!val) return "Mới đăng";
    let ts = null;
    if (val instanceof Date) {
      ts = val.getTime();
    } else if (typeof val === "number") {
      ts = val > 10000 ? val : Date.now() - val * 86400000;
    } else if (typeof val === "string") {
      const parsed = new Date(val).getTime();
      if (!isNaN(parsed)) ts = parsed;
    }
    if (!ts) return "Mới đăng";

    const diffMs = Date.now() - ts;
    if (diffMs < 60000) return "Vừa xong";
    const minutes = Math.floor(diffMs / 60000);
    if (minutes < 60) return `${minutes} phút trước`;
    const hours = Math.floor(diffMs / 3600000);
    if (hours < 24) return `${hours} giờ trước`;
    const days = Math.floor(diffMs / 86400000);
    if (days === 1) return "Hôm qua";
    if (days < 30) return `${days} ngày trước`;
    return fmtDateVN(val, `${days} ngày trước`);
  };
  const minutesAgo = (val) => {
    if (!val && val !== 0) return "Vừa xong";
    if (typeof val === "number") {
      if (val < 1) return "Vừa xong";
      if (val < 60) return `${Math.round(val)} phút trước`;
      const hours = Math.floor(val / 60);
      if (hours < 24) return `${hours} giờ trước`;
      return `${Math.floor(hours / 24)} ngày trước`;
    }
    return timeAgo(val);
  };
  const qs = (k) => new URLSearchParams(location.search).get(k);

  /* ---------- Xử lý Ngày tháng chuẩn giờ địa phương Việt Nam (không lệch -1 ngày UTC) ---------- */
  function parseLocalDate(val) {
    if (!val) return null;
    if (val instanceof Date) return isNaN(val.getTime()) ? null : val;
    if (typeof val === "string") {
      const s = val.trim();
      // Nếu là chuỗi ngày lịch YYYY-MM-DD (hoặc YYYY-MM-DDTHH:mm:ss không có Z/+offset) -> lấy đúng Năm/Tháng/Ngày theo lịch
      const m = s.match(/^(\d{4})-(\d{2})-(\d{2})(?:[T\s](\d{2}):(\d{2})(?::(\d{2}))?)?$/);
      if (m) {
        return new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3]), Number(m[4] || 0), Number(m[5] || 0), Number(m[6] || 0));
      }
      const dmy = s.match(/^(\d{1,2})\/(\d{1,2})\/(\d{4})$/);
      if (dmy) {
        return new Date(Number(dmy[3]), Number(dmy[2]) - 1, Number(dmy[1]));
      }
    }
    const d = new Date(val);
    return isNaN(d.getTime()) ? null : d;
  }

  function toInputDate(val) {
    const d = parseLocalDate(val);
    if (!d) return "";
    const yyyy = d.getFullYear();
    const mm = String(d.getMonth() + 1).padStart(2, "0");
    const dd = String(d.getDate()).padStart(2, "0");
    return `${yyyy}-${mm}-${dd}`;
  }

  function fmtDateVN(val, fallback = "--") {
    const d = parseLocalDate(val);
    if (!d) return fallback;
    const dd = String(d.getDate()).padStart(2, "0");
    const mm = String(d.getMonth() + 1).padStart(2, "0");
    const yyyy = d.getFullYear();
    return `${dd}/${mm}/${yyyy}`;
  }

  function addMonthsInputDate(inputYmd, months) {
    const d = parseLocalDate(inputYmd) || new Date();
    const targetMonth = d.getMonth() + Number(months || 6);
    const out = new Date(d.getFullYear(), targetMonth, d.getDate());
    return toInputDate(out);
  }

  function normalizeHandoverChecklist(raw) {
    let arr = raw;
    if (typeof raw === "string") {
      try { arr = JSON.parse(raw); } catch { arr = []; }
    }
    if (!Array.isArray(arr)) return [];
    return arr
      .filter(it => it && typeof it === "object")
      .map(it => ({
        ten: String(it.ten ?? it.Ten ?? it.name ?? it.Name ?? "").trim(),
        tinhTrang: String(it.tinhTrang ?? it.TinhTrang ?? it.note ?? it.Note ?? "").trim(),
        dat: it.dat !== undefined ? it.dat !== false : (it.Dat !== undefined ? it.Dat !== false : true)
      }));
  }

  function openContractTermsPrompt({
    title = "Thiết lập thời hạn & kỳ thanh toán Hợp đồng",
    subtitle = "Kiểm tra và chọn ngày bắt đầu nhận phòng, thời hạn thuê trước khi khởi tạo bộ 3 biểu mẫu hợp đồng.",
    defaultStartDate = null,
    defaultMonths = 6,
    defaultPayDay = 5,
    defaultChecklist = null
  } = {}) {
    return new Promise((resolve) => {
      const todayYmd = toInputDate(new Date());
      let startYmd = defaultStartDate ? toInputDate(defaultStartDate) : todayYmd;
      if (!startYmd) startYmd = todayYmd;
      const initMonths = Number(defaultMonths) > 0 ? Number(defaultMonths) : 6;
      const initEndYmd = addMonthsInputDate(startYmd, initMonths);

      let currentChecklist = Array.isArray(defaultChecklist) && defaultChecklist.length > 0
        ? defaultChecklist.map(x => ({ ...x }))
        : [
            { ten: "Chìa khóa phòng & thẻ cổng", tinhTrang: "Đủ bộ, hoạt động tốt", dat: true },
            { ten: "Hệ thống đèn chiếu sáng & ổ cắm", tinhTrang: "Hoạt động bình thường", dat: true },
            { ten: "Quạt / Máy điều hòa", tinhTrang: "Hoạt động tốt", dat: true },
            { ten: "Thiết bị vệ sinh, vòi sen, lavabo", tinhTrang: "Không rò rỉ, sạch sẽ", dat: true },
            { ten: "Cửa chính, cửa sổ & chốt khóa", tinhTrang: "Chắc chắn, an toàn", dat: true },
            { ten: "Tường, trần, nền gạch", tinhTrang: "Nguyên vẹn", dat: true }
          ];

      const dlg = document.createElement("dialog");
      dlg.className = "modal";
      dlg.style.maxWidth = "600px";
      dlg.style.width = "95%";
      dlg.innerHTML = `
        <form method="dialog" id="tsv-contract-terms-form">
          <div class="modal__header">
            <span class="icon-tile is-accent">${ic("calendar-check-2")}</span>
            <div>
              <h2>${esc(title)}</h2>
              <p>${esc(subtitle)}</p>
            </div>
            <button class="btn btn-ghost btn-icon modal__close" type="button" data-terms-cancel aria-label="Đóng">${ic("x")}</button>
          </div>
          <div class="modal__body stack" style="gap:14px">
            <div class="grid grid-2" style="gap:12px">
              <div class="field">
                <label class="label" for="ct-start-date">Ngày bắt đầu thuê (nhận phòng) <span class="req">*</span></label>
                <input class="input" type="date" id="ct-start-date" value="${esc(startYmd)}" required>
              </div>
              <div class="field">
                <label class="label" for="ct-term-months">Thời hạn thuê hợp đồng <span class="req">*</span></label>
                <select class="select" id="ct-term-months">
                  <option value="3" ${initMonths === 3 ? "selected" : ""}>3 tháng</option>
                  <option value="6" ${initMonths === 6 ? "selected" : ""}>6 tháng (1 học kỳ)</option>
                  <option value="9" ${initMonths === 9 ? "selected" : ""}>9 tháng (1 năm học)</option>
                  <option value="12" ${initMonths === 12 ? "selected" : ""}>12 tháng (1 năm)</option>
                  <option value="24" ${initMonths === 24 ? "selected" : ""}>24 tháng (2 năm)</option>
                  <option value="0" ${![3, 6, 9, 12, 24].includes(initMonths) ? "selected" : ""}>Tùy chỉnh ngày kết thúc</option>
                </select>
              </div>
            </div>
            <div class="grid grid-2" style="gap:12px">
              <div class="field">
                <label class="label" for="ct-end-date">Ngày kết thúc hợp đồng <span class="req">*</span></label>
                <input class="input" type="date" id="ct-end-date" value="${esc(initEndYmd)}" required>
              </div>
              <div class="field">
                <label class="label" for="ct-pay-day">Ngày đóng tiền định kỳ hàng tháng</label>
                <select class="select" id="ct-pay-day">
                  ${[1, 5, 10, 15, 20, 25].map(day => `<option value="${day}" ${Number(defaultPayDay || 5) === day ? "selected" : ""}>Từ ngày 01 đến ngày ${String(day).padStart(2, "0")} hàng tháng</option>`).join("")}
                </select>
              </div>
            </div>
            <div class="card card-inset p-3" style="background:var(--c-accent-50);border-color:var(--c-accent-200)">
              <div class="row-between" style="flex-wrap:wrap;gap:8px">
                <span class="t-xs t-strong" style="color:var(--c-accent-900)">Kỳ hạn hiển thị trên hợp đồng:</span>
                <strong id="ct-preview-range" style="color:var(--c-accent-800);font-size:14px">${fmtDateVN(startYmd)} → ${fmtDateVN(initEndYmd)}</strong>
              </div>
            </div>

            <!-- Tùy chỉnh Checklist bàn giao thiết bị -->
            <div class="field mt-1">
              <div class="row-between mb-1" style="align-items:center">
                <label class="label mb-0" style="font-weight:700;display:flex;align-items:center;gap:6px">
                  ${ic("clipboard-check", "i-sm")}Danh mục thiết bị bàn giao phòng
                  <span class="badge badge-neutral" id="ct-checklist-count">6 mục</span>
                </label>
                <button type="button" class="btn btn-secondary btn-xs" id="ct-btn-add-item" style="padding:3px 8px;font-size:11px">
                  ${ic("plus", "i-xs")}Thêm thiết bị
                </button>
              </div>
              <p class="t-xs t-muted mb-2">Tùy chỉnh danh sách trang thiết bị thực tế để người thuê kiểm tra khi nhận phòng.</p>
              <div id="ct-checklist-container" class="stack-xs" style="max-height:180px;overflow-y:auto;border:1px solid var(--c-border);border-radius:8px;padding:8px;background:var(--c-surface)">
              </div>
            </div>
          </div>
          <div class="modal__footer">
            <button class="btn btn-secondary" type="button" data-terms-cancel>Hủy bỏ</button>
            <button class="btn btn-primary" type="submit" id="ct-btn-confirm">
              ${ic("file-signature")}Xác nhận &amp; Khởi tạo hợp đồng
            </button>
          </div>
        </form>
      `;
      document.body.appendChild(dlg);
      refreshIcons();

      const inpStart = dlg.querySelector("#ct-start-date");
      const selMonths = dlg.querySelector("#ct-term-months");
      const inpEnd = dlg.querySelector("#ct-end-date");
      const selPay = dlg.querySelector("#ct-pay-day");
      const previewEl = dlg.querySelector("#ct-preview-range");

      const renderChecklistRows = () => {
        const wrap = dlg.querySelector("#ct-checklist-container");
        const countBadge = dlg.querySelector("#ct-checklist-count");
        if (countBadge) countBadge.textContent = `${currentChecklist.length} mục`;
        if (!wrap) return;
        if (currentChecklist.length === 0) {
          wrap.innerHTML = `<div class="t-xs t-muted text-center p-2">Chưa có thiết bị nào. Bấm '+ Thêm thiết bị' để thêm.</div>`;
          return;
        }
        wrap.innerHTML = currentChecklist.map((it, idx) => `
          <div class="row" style="gap:6px;align-items:center;margin-bottom:4px" data-idx="${idx}">
            <input type="text" class="input input-sm ct-inp-name" value="${esc(it.ten || '')}" placeholder="Tên thiết bị..." style="flex:1.5;min-width:0;font-size:12px;padding:4px 8px" required>
            <input type="text" class="input input-sm ct-inp-status" value="${esc(it.tinhTrang || '')}" placeholder="Hiện trạng..." style="flex:1.2;min-width:0;font-size:12px;padding:4px 8px">
            <button type="button" class="btn btn-ghost btn-icon btn-xs ct-btn-del" title="Xóa món này" style="color:var(--c-error);flex-shrink:0">
              ${ic("trash-2", "i-xs")}
            </button>
          </div>
        `).join("");
        refreshIcons();

        wrap.querySelectorAll(".ct-inp-name").forEach((inp, idx) => {
          inp.onchange = () => { if (currentChecklist[idx]) currentChecklist[idx].ten = inp.value.trim(); };
        });
        wrap.querySelectorAll(".ct-inp-status").forEach((inp, idx) => {
          inp.onchange = () => { if (currentChecklist[idx]) currentChecklist[idx].tinhTrang = inp.value.trim(); };
        });
        wrap.querySelectorAll(".ct-btn-del").forEach((btn, idx) => {
          btn.onclick = () => {
            currentChecklist.splice(idx, 1);
            renderChecklistRows();
          };
        });
      };

      renderChecklistRows();

      const btnAdd = dlg.querySelector("#ct-btn-add-item");
      if (btnAdd) {
        btnAdd.onclick = () => {
          currentChecklist.push({ ten: "", tinhTrang: "Hoạt động tốt", dat: true });
          renderChecklistRows();
          const wrap = dlg.querySelector("#ct-checklist-container");
          const inputs = wrap.querySelectorAll(".ct-inp-name");
          if (inputs.length) inputs[inputs.length - 1].focus();
        };
      }

      const syncPreview = () => {
        if (previewEl) {
          previewEl.textContent = `${fmtDateVN(inpStart.value)} → ${fmtDateVN(inpEnd.value)}`;
        }
      };

      const recalcEndFromMonths = () => {
        const m = Number(selMonths.value);
        if (m > 0 && inpStart.value) {
          inpEnd.value = addMonthsInputDate(inpStart.value, m);
        }
        syncPreview();
      };

      inpStart.addEventListener("change", recalcEndFromMonths);
      selMonths.addEventListener("change", recalcEndFromMonths);
      inpEnd.addEventListener("change", () => {
        selMonths.value = "0";
        syncPreview();
      });

      let resultPayload = null;
      dlg.querySelectorAll("[data-terms-cancel]").forEach(btn => {
        btn.onclick = () => dlg.close();
      });

      dlg.querySelector("#tsv-contract-terms-form").addEventListener("submit", (e) => {
        e.preventDefault();
        if (!inpStart.value || !inpEnd.value || inpEnd.value <= inpStart.value) {
          toast({
            type: "warning",
            title: "Ngày hợp đồng chưa hợp lệ",
            msg: "Ngày kết thúc hợp đồng phải lớn hơn ngày bắt đầu thuê."
          });
          return;
        }

        // Thu thập danh mục thiết bị
        const finalChecklist = [];
        const wrap = dlg.querySelector("#ct-checklist-container");
        if (wrap) {
          wrap.querySelectorAll("[data-idx]").forEach(row => {
            const name = row.querySelector(".ct-inp-name")?.value.trim();
            const status = row.querySelector(".ct-inp-status")?.value.trim() || "Hoạt động tốt";
            if (name) {
              finalChecklist.push({ ten: name, tinhTrang: status, dat: true });
            }
          });
        }

        resultPayload = {
          ngayBatDau: inpStart.value,
          ngayKetThuc: inpEnd.value,
          thoiHanThang: Number(selMonths.value) || 0,
          ngayDongTienHangThang: Number(selPay.value) || 5,
          danhSachThietBi: finalChecklist.length ? finalChecklist : currentChecklist
        };
        dlg.close();
      });

      dlg.addEventListener("close", () => {
        dlg.remove();
        resolve(resultPayload);
      });

      dlg.showModal();
    });
  }

  /* ---------- Tra cứu ---------- */
  const room = (id) => D.rooms.find((r) => r.id === id);
  const school = (id) => D.schools.find((s) => s.id === id);
  const landlord = (id) => D.landlords.find((l) => l.id === id);
  const img = (n) => {
    if (!n) return "assets/img/room-1.jpg";
    if (typeof n === "string") {
      if (n.startsWith("data:") || n.startsWith("http://") || n.startsWith("https://") || n.startsWith("blob:")) return n;
      const apiBase = (window.TSV_API && window.TSV_API.BASE_URL) ? window.TSV_API.BASE_URL.replace(/\/api\/?$/i, "") : "http://localhost:5000";
      if (n.startsWith("/uploads/")) return `${apiBase}${n}`;
      if (n.startsWith("uploads/")) return `${apiBase}/${n}`;
      if (n.includes("/") || n.includes(".")) return n;
    }
    return `assets/img/room-${n}.jpg`;
  };

  function mapRoomStatus(st) {
    if (st === undefined || st === null) return "available";
    const s = String(st).toLowerCase();
    if (s.includes("dachothue") || s === "rented" || s === "2") return "rented";
    if (s.includes("dangsuachua") || s === "maintenance" || s === "suachua" || s === "3") return "maintenance";
    if (s.includes("conphong") || s === "available" || s === "1" || s === "0") return "available";
    if (s.includes("choduyet") || s === "pending") return "pending";
    if (s.includes("stopped") || s === "tamdung") return "stopped";
    return "available";
  }

  function mapListingStatus(st) {
    if (st === undefined || st === null) return null;
    const s = String(st).toLowerCase();
    if (s.includes("danghienthi") || s === "active" || s === "2") return "active";
    if (s.includes("choduyet") || s === "pending" || s === "1") return "pending";
    if (s.includes("tamdung") || s.includes("taman") || s === "stopped" || s === "5") return "stopped";
    if (s.includes("hethan") || s === "expired" || s === "4") return "expired";
    if (s.includes("tuchoi") || s === "rejected" || s === "3") return "rejected";
    return "active";
  }

  function normalizeRoom(r) {
    if (!r) return null;
    const isDto = "tieuDe" in r || "giaThue" in r;
    if (!isDto) return r;
    const rawStatus = r.trangThaiPhong ?? r.trangThai;
    return {
      id: r.id,
      maPhong: r.maPhong || r.id,
      title: r.tieuDe || "",
      description: r.moTa || "",
      price: r.giaThue || 0,
      area: r.dienTich || 0,
      deposit: r.tienCoc || 0,
      type: r.loaiPhong || "Phòng trọ",
      ward: r.tenPhuong || "",
      district: r.quanHuyen || "",
      province: r.tinhThanh || "",
      address: r.diaChiChiTiet || "",
      schoolId: r.truongHocId || null,
      schoolName: r.tenTruongHoc || r.truongHocGanNhat || "",
      school: r.truongHocId || r.truongHocGanNhat || "ctu",
      distance: r.khoangCachTruongKm ?? r.khoangCachDenTruongChonKm ?? 1.0,
      status: mapRoomStatus(rawStatus),
      rawStatus: rawStatus,
      views: r.luotXem || 0,
      posted: (r.ngayDang || r.ngayTao) ? new Date(r.ngayDang || r.ngayTao).getTime() : null,
      tinDangId: r.tinDangId,
      trangThaiTinDang: r.trangThaiTinDang,
      images: (r.danhSachHinhAnh && r.danhSachHinhAnh.length)
        ? r.danhSachHinhAnh.map(h => typeof h === "string" ? h : (h?.duongDanAnh || h))
        : (r.hinhAnhChinh ? [r.hinhAnhChinh] : ["assets/img/room-1.jpg"]),
      amenities: (r.danhSachTienIch && r.danhSachTienIch.length)
        ? r.danhSachTienIch.map(t => (typeof t === "string" ? t : (t.maTienIch || t.id)))
        : (r.danhSachTienIchIds || []),
      amenityObjects: r.danhSachTienIch || [],
      maxPeople: r.sucChuaToiDa || 2,
      sucChuaToiDa: r.sucChuaToiDa || 2,
      tangLau: r.tangLau || 1,
      minContract: r.thoiHanHopDongToiThieuThang || 6,
      curfew: r.quyDinhGioGiac || "Tự do 24/7",
      costs: r.chiPhi ? {
        elec: r.chiPhi.giaDienKwh,
        water: r.chiPhi.giaNuocKhoi,
        net: r.chiPhi.phiInternetThang,
        service: r.chiPhi.phiDichVuThang
      } : { elec: 3500, water: 15000, net: 100000, service: 50000 },
      lat: r.viDo,
      lng: r.kinhDo,
      viDo: r.viDo,
      kinhDo: r.kinhDo,
      owner: r.chuTro ? {
        id: r.chuTro.id,
        name: r.chuTro.hoTen,
        phone: r.chuTro.soDienThoai,
        avatar: r.chuTro.anhDaiDien
      } : { name: "Chủ trọ", phone: "0900000000" }
    };
  }

  /* ---------- Badge trạng thái: màu + icon + chữ ---------- */
  const STATUS = {
    available: ["badge-available", "circle-check", "Còn phòng"],
    rented: ["badge-rented", "key-round", "Đã cho thuê"],
    pending: ["badge-pending", "clock-3", "Chờ duyệt"],
    rejected: ["badge-rejected", "circle-x", "Bị từ chối"],
    expired: ["badge-expired", "hourglass", "Hết hạn"],
    active: ["badge-active", "radio", "Đang hiển thị"],
    stopped: ["badge-expired", "pause", "Tạm ẩn"],
    draft: ["badge-neutral", "file-pen", "Bản nháp"],
    new: ["badge-pending", "sparkle", "Mới"],
    processing: ["badge-active", "loader", "Đang xử lý"],
    replied: ["badge-available", "reply", "Đã phản hồi"],
    closed: ["badge-expired", "archive", "Đã đóng"],
    locked: ["badge-rejected", "lock", "Đã khóa"],
    u_active: ["badge-available", "circle-check", "Hoạt động"],
    u_pending: ["badge-pending", "clock-3", "Chờ xác minh"],
    maintenance: ["badge-neutral", "wrench", "Đang sửa chữa"]
  };
  const badge = (key, extra = "") => {
    const s = STATUS[key] || ["badge-neutral", "circle", key];
    return `<span class="badge ${s[0]} ${extra}">${ic(s[1])}${s[2]}</span>`;
  };
  const demoBadge = (txt = "Dữ liệu mẫu") => `<span class="badge badge-demo" title="Dữ liệu minh họa, chưa kết nối hệ thống thật">${txt}</span>`;

  /* ---------- BẢO MẬT & ROUTE GUARD (Chặn truy cập trái phép) ---------- */
  (function enforceRouteGuard() {
    if (!window.TSV_API) return;
    const path = (window.location.pathname || "").toLowerCase();
    const isAuth = TSV_API.isAuthenticated();
    const role = TSV_API.getUserRole();

    const isStudentPage = path.includes("student-dashboard") || path.includes("student-");
    const isLandlordPage = path.includes("landlord-");
    const isAdminPage = path.includes("admin-");
    const isProtectedProfile = path.includes("account-profile") || path.includes("change-password");

    if (isStudentPage || isLandlordPage || isAdminPage || isProtectedProfile) {
      if (!isAuth) {
        window.location.replace(`login.html?redirect=${encodeURIComponent(location.pathname + location.search)}`);
        return;
      }
      if (isStudentPage && role !== "SinhVien") {
        alert("Khu vực này chỉ dành cho tài khoản Sinh viên.");
        window.location.replace("index.html");
        return;
      }
      if (isLandlordPage && role !== "ChuTro") {
        alert("Khu vực này chỉ dành cho tài khoản Chủ trọ.");
        window.location.replace("index.html");
        return;
      }
      if (isAdminPage && role !== "QuanTri") {
        alert("Khu vực này chỉ dành cho Quản trị viên hệ thống.");
        window.location.replace("index.html");
        return;
      }
    }
  })();

  /* ---------- Lưu trữ cục bộ: yêu thích & so sánh phân tách theo tài khoản ---------- */
  function getCompareKey() {
    if (typeof window.TSV_API !== "undefined" && TSV_API.isAuthenticated && TSV_API.isAuthenticated()) {
      const user = TSV_API.getUser();
      if (user) {
        // Chỉ tài khoản Sinh viên mới sử dụng tính năng so sánh phòng trọ
        if (user.vaiTro !== "SinhVien") return null;
        return `tsv_compare_${user.id}`;
      }
    }
    return "tsv_compare_guest";
  }

  function getFavKey() {
    if (typeof window.TSV_API !== "undefined" && TSV_API.isAuthenticated && TSV_API.isAuthenticated()) {
      const user = TSV_API.getUser();
      if (user && user.id) {
        return `tsv_favs_${user.id}`;
      }
    }
    return LS_FAV;
  }

  // Dọn dẹp key cũ không an toàn từ phiên bản trước
  try {
    if (localStorage.getItem("tsv_compare")) {
      localStorage.removeItem("tsv_compare");
    }
  } catch { }

  const read = (k) => {
    if (!k) return [];
    try {
      return JSON.parse(localStorage.getItem(k)) || [];
    } catch {
      return [];
    }
  };
  const write = (k, v) => {
    if (!k) return;
    try { localStorage.setItem(k, JSON.stringify(v)); } catch { }
  };
  const store = {
    favs: () => read(getFavKey()),
    isFav: (id) => read(getFavKey()).includes(id),
    toggleFav(id) {
      const k = getFavKey();
      const f = read(k); const i = f.indexOf(id);
      i >= 0 ? f.splice(i, 1) : f.push(id); write(k, f); return i < 0;
    },
    compare: () => {
      const k = getCompareKey();
      return k ? read(k) : [];
    },
    inCompare: (id) => {
      const k = getCompareKey();
      return k ? read(k).includes(id) : false;
    },
    toggleCompare(id) {
      const k = getCompareKey();
      if (!k) {
        toast({ type: "info", title: "Tính năng so sánh", msg: "Tính năng so sánh phòng chỉ áp dụng cho tài khoản sinh viên và người tìm trọ." });
        return null;
      }
      const c = read(k); const i = c.indexOf(id);
      if (i >= 0) { c.splice(i, 1); write(k, c); return false; }
      if (c.length >= MAX_COMPARE) { toast({ type: "warning", title: "Đã đủ " + MAX_COMPARE + " phòng", msg: "Bỏ bớt một phòng trước khi thêm phòng mới vào so sánh." }); return null; }
      c.push(id); write(k, c); return true;
    },
    setCompare: (arr) => {
      const k = getCompareKey();
      if (k) write(k, arr);
    },
    clearCompare: () => {
      const k = getCompareKey();
      if (k) write(k, []);
    }
  };

  /* ---------- ROOM CARD (component dùng chung) ---------- */
  function roomCard(raw, opt = {}) {
    const r = normalizeRoom(raw);
    if (!r) return "";
    const sc = school(r.school);
    const fav = store.isFav(r.id);
    const cmp = store.inCompare(r.id);
    const rawAmen = (r.amenityObjects && r.amenityObjects.length) ? r.amenityObjects : (r.amenities || []);
    const am = rawAmen.slice(0, 3).map((a) => {
      if (typeof a === "object" && a) {
        const icon = a.iconName || D.amenities[a.maTienIch]?.icon || "check";
        const label = a.tenTienIch || D.amenities[a.maTienIch]?.label || a.maTienIch || "Tiện ích";
        return `<span class="tag-amenity">${ic(icon)}${esc(label)}</span>`;
      }
      const amObj = D.amenities[a] || { icon: "check", label: a };
      return `<span class="tag-amenity">${ic(amObj.icon)}${esc(amObj.label)}</span>`;
    }).join("");
    const more = rawAmen.length > 3 ? `<span class="tag-amenity">+${rawAmen.length - 3}</span>` : "";
    return `
    <article class="room-card ${opt.row ? "room-card--row" : ""}" data-room="${r.id}">
      <div class="room-card__media">
        <img src="${img((r.images && r.images[0]) || 1)}" alt="Ảnh phòng: ${esc(r.title)}" loading="lazy" width="400" height="300">
        <div class="room-card__status">${badge(r.status, "badge-solid")}</div>
        <div class="room-card__fav" style="display:flex;flex-direction:column;gap:8px">
          <button type="button" class="btn-fav" data-fav="${r.id}" aria-pressed="${fav}" aria-label="Lưu phòng yêu thích" data-tooltip="${fav ? "Bỏ lưu" : "Lưu yêu thích"}">${ic("heart")}</button>
          <button type="button" class="btn-fav" data-compare="${r.id}" aria-pressed="${cmp}" aria-label="Thêm vào so sánh" data-tooltip="${cmp ? "Bỏ so sánh" : "Thêm so sánh"}">${ic("git-compare-arrows")}</button>
        </div>
        <span class="price-tag">${fmtTag(r.price)}<small>/tháng</small></span>
      </div>
      <div class="room-card__body">
        <div class="row-between" style="gap:8px"><span class="t-label">${esc(r.type)}</span>${r.demo ? demoBadge("Demo") : ""}</div>
        <h3 class="room-card__title t-clamp-2"><a href="room-detail.html?id=${r.id}">${esc(r.title)}</a></h3>
        <div class="room-card__loc">${ic("map-pin", "i-sm")}<span class="t-truncate">P. ${esc(r.ward)}, ${esc(r.district)}</span></div>
        <div class="room-card__meta">
          <span>${ic("ruler")}${r.area} m²</span>
          ${(r.schoolName || sc) ? `<span>${ic("graduation-cap")}${fmtKm(r.distance)} · ${esc(r.schoolName || sc?.short)}</span>` : ""}
        </div>
        <div class="room-card__amen">${am}${more}</div>
        <div class="room-card__footer">
          <span class="room-card__time" title="${timeAgo(r.posted)} · ${r.views || 0} lượt xem">${ic("clock", "i-sm")}${timeAgo(r.posted)} · ${ic("eye", "i-sm")}${r.views || 0}</span>
          <a class="btn btn-secondary btn-sm" href="room-detail.html?id=${r.id}">Xem chi tiết ${ic("arrow-right")}</a>
        </div>
      </div>
    </article>`;
  }
  const skeletonCard = () => `
    <div class="card skeleton-card" aria-hidden="true" style="overflow:hidden">
      <div class="skeleton skeleton-img"></div>
      <div style="padding:16px 20px 20px">
        <div class="skeleton skeleton-line" style="width:35%"></div>
        <div class="skeleton skeleton-line" style="width:90%;height:16px"></div>
        <div class="skeleton skeleton-line" style="width:60%"></div>
        <div class="skeleton skeleton-line" style="width:75%"></div>
      </div>
    </div>`;

  /* ---------- HEADER / FOOTER CÔNG KHAI ---------- */
  const LOGO = (light) => `
    <a class="logo ${light ? "logo--light" : ""}" href="index.html" aria-label="Trọ Sinh Viên – Trang chủ">
      <img src="assets/img/logo.jpg" alt="Logo" style="height:38px;width:auto;object-fit:contain">
      <span class="logo__text"><span class="logo__name">TRỌ SINH VIÊN</span><span class="logo__tag">Tìm phòng gần trường</span></span>
    </a>`;

  function getNavItems(user) {
    const nav = [
      ["home", "index.html", "Trang chủ", "house"],
      ["rooms", "rooms.html", "Tìm phòng", "search"],
      ["map", "rooms.html?view=map", "Bản đồ", "map"],
      ["compare", "compare.html", "So sánh", "git-compare-arrows"],
      ["verify", "verify-contract.html", "Tra cứu Hợp đồng", "shield-check"]
    ];

    if (user) {
      if (user.vaiTro === "SinhVien") {
        nav.push(["student", "student-dashboard.html", "Góc sinh viên", "graduation-cap"]);
      } else if (user.vaiTro === "ChuTro") {
        nav.push(["landlord", "landlord-dashboard.html", "Dành cho chủ trọ", "store"]);
      } else if (user.vaiTro === "QuanTri") {
        nav.push(["admin", "admin-dashboard.html", "Quản trị hệ thống", "shield"]);
      }
    }
    return nav;
  }

  function resolveActiveNav(el) {
    const urlParams = new URLSearchParams(window.location.search);
    const path = (window.location.pathname || "").toLowerCase();

    // Explicit view=map check
    if (urlParams.get("view") === "map") {
      return "map";
    }
    if (el && el.dataset.active) {
      if (el.dataset.active === "rooms" && urlParams.get("view") === "map") return "map";
      return el.dataset.active;
    }
    if (path.endsWith("rooms.html") || path.includes("/rooms")) return "rooms";
    if (path.endsWith("compare.html")) return "compare";
    if (path.includes("student")) return "student";
    if (path.includes("landlord")) return "landlord";
    if (path.includes("admin")) return "admin";
    if (path.endsWith("index.html") || path.endsWith("/") || path === "") return "home";

    return document.body.dataset.page || "home";
  }

  /* ---------- Render Avatar Helper (Ảnh đại diện thật hoặc Chữ viết tắt) ---------- */
  function renderUserAvatar(u, sizeClass = "avatar-sm") {
    if (!u) return `<span class="avatar ${sizeClass}">--</span>`;
    const initials = esc(u.tenVietTat || (u.hoTen ? u.hoTen.split(" ").map(w => w[0]).slice(-2).join("").toUpperCase() : "ND"));
    const avatarClass = (u.vaiTro === "QuanTri" || u.role === "admin") ? "is-wood" : "is-accent";
    if (u.anhDaiDien) {
      const src = esc(img(u.anhDaiDien));
      return `<img src="${src}" class="avatar ${sizeClass}" alt="${esc(u.hoTen || 'Avatar')}" style="object-fit:cover;border-radius:50%" onerror="this.onerror=null;this.replaceWith(Object.assign(document.createElement('span'),{className:'avatar ${sizeClass} ${avatarClass}',textContent:'${initials}'}))">`;
    }
    return `<span class="avatar ${sizeClass} ${avatarClass}">${initials}</span>`;
  }

  function renderHeader(el) {
    const active = resolveActiveNav(el);
    const isAuth = window.TSV_API && window.TSV_API.isAuthenticated();
    const user = isAuth ? window.TSV_API.getUser() : null;
    const navItems = getNavItems(user);

    const links = navItems.map(([k, h, t]) => `<a href="${h}" ${k === active ? 'aria-current="page"' : ""}>${t}</a>`).join("");
    const mlinks = navItems.map(([k, h, t, i]) => `<a href="${h}" ${k === active ? 'aria-current="page"' : ""}>${ic(i)}${t}</a>`).join("");

    let authActions = `
      <a class="btn btn-secondary hide-mobile" href="login.html">Đăng nhập</a>
      <a class="btn btn-primary hide-mobile" href="register.html">Đăng ký</a>
    `;

    let mobileAuth = `
      <a class="btn btn-secondary grow" href="login.html">Đăng nhập</a>
      <a class="btn btn-primary grow" href="register.html">Đăng ký</a>
    `;

    if (isAuth && user) {
      const roleName = user.vaiTro === "QuanTri" ? "Quản trị viên" : user.vaiTro === "ChuTro" ? "Chủ trọ" : "Sinh viên";
      const dashUrl = user.vaiTro === "QuanTri" ? "admin-dashboard.html" : user.vaiTro === "ChuTro" ? "landlord-dashboard.html" : "student-dashboard.html";
      const initials = user.tenVietTat || (user.hoTen ? user.hoTen.slice(0, 2).toUpperCase() : "ND");
      const avatarClass = user.vaiTro === "QuanTri" ? "is-wood" : "is-accent";

      authActions = `
        <div class="dropdown hide-mobile">
          <button class="user-chip" data-dropdown-toggle aria-haspopup="true" aria-expanded="false">
            ${renderUserAvatar(user, "avatar-sm")}
            <div style="text-align:left"><strong>${esc(user.hoTen)}</strong><span>${roleName}</span></div>${ic("chevron-down", "i-sm")}
          </button>
          <div class="dropdown__menu" role="menu">
            <a class="dropdown__item" href="${dashUrl}" role="menuitem">${ic("layout-dashboard")}Bảng điều khiển</a>
            <a class="dropdown__item" href="account-profile.html" role="menuitem">${ic("user-round")}Hồ sơ cá nhân</a>
            <a class="dropdown__item" href="change-password.html" role="menuitem">${ic("key-round")}Đổi mật khẩu</a>
            <div class="dropdown__sep"></div>
            <a class="dropdown__item is-danger" href="#" data-logout role="menuitem">${ic("log-out")}Đăng xuất</a>
          </div>
        </div>
      `;

      mobileAuth = `
        <a class="btn btn-secondary grow" href="${dashUrl}">${ic("layout-dashboard")}Bảng điều khiển</a>
        <a class="btn btn-ghost grow is-danger" href="#" data-logout>${ic("log-out")}Đăng xuất</a>
      `;
    }

    el.outerHTML = `
      <a class="skip-link" href="#main">Bỏ qua điều hướng</a>
      <header class="site-header">
        <div class="container">
          ${LOGO()}
          <nav class="site-nav" aria-label="Điều hướng chính">${links}</nav>
          <div class="site-header__actions">
            <a class="btn btn-ghost btn-icon compare-pill" href="compare.html" aria-label="Danh sách so sánh" data-tooltip="So sánh phòng">${ic("git-compare-arrows")}<span class="count" data-compare-count hidden>0</span></a>
            <a class="btn btn-ghost btn-icon compare-pill hide-mobile" href="account-profile.html#saved" aria-label="Phòng đã lưu" data-tooltip="Phòng đã lưu">${ic("heart")}<span class="count" data-fav-count hidden>0</span></a>
            ${authActions}
            <button class="btn btn-secondary btn-icon menu-toggle" type="button" data-drawer-open="mobile-nav" aria-label="Mở menu" aria-controls="mobile-nav">${ic("menu")}</button>
          </div>
        </div>
      </header>
      <div class="drawer-backdrop" data-drawer-close></div>
      <aside class="drawer drawer--right" id="mobile-nav" aria-label="Menu" aria-hidden="true">
        <div class="drawer__header">${LOGO()}<button class="btn btn-ghost btn-icon" data-drawer-close aria-label="Đóng menu">${ic("x")}</button></div>
        <nav class="drawer__body mobile-nav" aria-label="Điều hướng di động">${mlinks}
          <hr>
          <a href="account-profile.html#saved">${ic("heart")}Phòng đã lưu</a>
        </nav>
        <div class="drawer__footer">${mobileAuth}</div>
      </aside>`;
  }

  function renderFooter(el) {
    el.outerHTML = `
      <footer class="site-footer">
        <div class="container">
          <div class="footer-grid">
            <div>
              ${LOGO(true)}
              <p style="margin-top:16px;max-width:320px">Nền tảng giúp sinh viên tìm, so sánh và liên hệ thuê phòng trọ minh bạch; giúp chủ trọ đăng tin và quản lý phòng thuận tiện.</p>
              <p class="t-xs" style="opacity:.7">Dự án Niên luận Công nghệ phần mềm.</p>
            </div>
            <div><h3>Khám phá & Dịch vụ</h3><ul>
              <li><a href="rooms.html">Tìm phòng trọ</a></li>
              <li><a href="rooms.html?view=map">Xem trên bản đồ</a></li>
              <li><a href="compare.html">So sánh phòng</a></li>
              <li><a href="verify-contract.html">Tra cứu &amp; Giám định Hợp đồng</a></li>
              <li><a href="login.html">Đăng nhập hệ thống</a></li>
              <li><a href="register.html">Đăng ký thành viên</a></li></ul></div>
            <div><h3>Hỗ trợ</h3><ul>
              <li><a href="index.html#huong-dan">Hướng dẫn tìm phòng</a></li><li><a href="listing-rules.html">Quy định đăng tin</a></li>
              <li><a href="faq.html">Câu hỏi thường gặp</a></li><li><a href="report-guide.html">Báo cáo vi phạm</a></li></ul></div>
            <div><h3>Liên hệ</h3><ul class="footer-contact">
              <li>${ic("map-pin")}<span>783 Phạm Hữu Lầu, Phường 6, thành phố Cao Lãnh, tỉnh Đồng Tháp</span></li>
              <li>${ic("mail")}<span>nguyentrunghau3754@gmail.com</span></li>
              <li>${ic("phone")}<span>SĐT: 0354231031</span></li>
              <li>${ic("clock")}<span>8:00 – 21:00, Thứ 2 – Chủ nhật</span></li></ul></div>
          </div>
          <div class="footer-bottom"><span>© 2026 Trọ Sinh Viên · Nền tảng Đặt phòng trọ Sinh viên Đồng Tháp</span><span><a href="terms.html">Điều khoản</a> · <a href="privacy.html">Chính sách bảo mật</a></span></div>
        </div>
      </footer>
      <div class="compare-tray" data-compare-tray hidden></div>`;
  }

  /* ---------- APP SHELL: SIDEBAR + TOPBAR ---------- */
  const SIDEBARS = {
    landlord: {
      role: ["Chủ trọ", "Chủ trọ", "CT"],
      groups: [
        ["Quản lý", [
          ["dashboard", "landlord-dashboard.html", "Tổng quan", "layout-dashboard"],
          ["rooms", "landlord-rooms.html", "Quản lý phòng", "door-open"],
          ["rented-rooms", "landlord-rooms.html#rented-section", "Phòng đang cho thuê", "key-round"],
          ["tenant-chat", "landlord-rooms.html#chat-section", "Phản ánh & Nhắn tin", "messages-square"],
          ["contracts", "landlord-rooms.html#contracts-section", "Hợp đồng thuê", "file-signature"],
          ["room-form", "landlord-room-form.html", "Thêm phòng", "square-plus"],
          ["listings", "landlord-listings.html", "Tin đăng", "megaphone"],
          ["inquiries", "landlord-inquiries.html", "Yêu cầu liên hệ", "inbox"],
          ["stats", "landlord-stats.html", "Thống kê & Excel", "chart-column"],
          ["notices", "landlord-notices.html", "Bảng tin xóm trọ", "bell"],
          ["blockchain-verify", "verify-contract.html", "Tra cứu Hợp đồng", "shield-check"]
        ]],
        ["Tài khoản", [
          ["profile", "account-profile.html?role=landlord", "Hồ sơ cá nhân", "user-round"],
          ["settings", "account-settings.html?role=landlord", "Cài đặt", "settings"]
        ]]
      ]
    },
    admin: {
      role: ["Quản trị viên", "Quản trị viên", "QT"],
      groups: [
        ["Hệ thống", [
          ["dashboard", "admin-dashboard.html", "Tổng quan", "layout-dashboard"],
          ["users", "admin-users.html", "Người dùng", "users"],
          ["moderation", "admin-moderation.html", "Kiểm duyệt tin", "shield-check"],
          ["reports", "admin-moderation.html?tab=reports", "Tin bị báo cáo", "flag"],
          ["data", "admin-data.html", "Dữ liệu hệ thống", "database"],
          ["blockchain-verify", "verify-contract.html", "Cổng Blockchain Sepolia", "shield-check"]
        ]],
        ["Tài khoản", [
          ["profile", "account-profile.html?role=admin", "Hồ sơ cá nhân", "user-round"],
          ["settings", "account-settings.html?role=admin", "Cài đặt", "settings"]
        ]]
      ]
    },
    student: {
      role: ["Sinh viên", "Sinh viên", "SV"],
      groups: [
        ["Không gian thuê trọ", [
          ["dashboard", "student-dashboard.html", "Tổng quan", "layout-dashboard"],
          ["procedures", "student-dashboard.html?tab=procedures", "Thủ tục nhận phòng", "file-text"],
          ["contracts-archive", "student-dashboard.html?tab=procedures#student-contracts-archive", "Lưu trữ hợp đồng", "archive"],
          ["reports", "student-dashboard.html?tab=reports", "Phản ánh & Nhắn tin", "messages-square"],
          ["notices", "student-notices.html", "Bảng tin xóm trọ", "bell"],
          ["blockchain-verify", "verify-contract.html", "Tra cứu Hợp đồng", "shield-check"]
        ]],
        ["Tìm kiếm & Yêu thích", [
          ["inquiries", "student-dashboard.html?tab=inquiries", "Lịch hẹn xem phòng", "calendar-check"],
          ["saved", "account-profile.html#saved", "Phòng đã lưu", "heart"],
          ["compare", "compare.html", "Bảng so sánh", "git-compare-arrows"]
        ]],
        ["Khám phá", [
          ["rooms", "rooms.html", "Tìm phòng trọ", "search"],
          ["map", "rooms.html?view=map", "Bản đồ khu vực", "map"]
        ]],
        ["Tài khoản", [
          ["profile", "account-profile.html?role=student", "Hồ sơ cá nhân", "user-round"],
          ["settings", "account-settings.html?role=student", "Cài đặt", "settings"]
        ]]
      ]
    }
  };

  function renderSidebar(el) {
    const isAuth = window.TSV_API && window.TSV_API.isAuthenticated();
    const user = isAuth ? window.TSV_API.getUser() : null;

    let roleKey = el.dataset.sidebar || "landlord";
    if (user) {
      roleKey = user.vaiTro === "QuanTri" ? "admin" : user.vaiTro === "ChuTro" ? "landlord" : "student";
    }

    const cfg = SIDEBARS[roleKey] || SIDEBARS.landlord;
    const roleTitle = user ? (user.vaiTro === "QuanTri" ? "Quản trị viên" : user.vaiTro === "ChuTro" ? "Chủ trọ" : "Sinh viên") : cfg.role[0];
    const userName = user ? user.hoTen : cfg.role[1];
    const initials = user ? (user.tenVietTat || user.hoTen.slice(0, 2).toUpperCase()) : cfg.role[2];

    let active = el.dataset.active;
    const urlParams = new URLSearchParams(window.location.search);
    const tabParam = urlParams.get("tab");
    if (tabParam) active = tabParam;
    else if (urlParams.get("view") === "map") active = "map";

    const groups = cfg.groups.map(([g, items]) => `<div class="sidebar__group">${g}</div>` + items.map(([k, h, t, i, n]) =>
      `<a class="sidebar__link" href="${h}" ${k === active ? 'aria-current="page"' : ""}>${ic(i)}<span>${t}</span>${n ? `<span class="badge-count" aria-label="${n} mục mới">${n}</span>` : ""}</a>`).join("")).join("");

    el.id = "app-sidebar";
    el.setAttribute("aria-label", "Điều hướng " + roleTitle);
    el.innerHTML = `
      <div class="sidebar__brand">${LOGO(true)}</div>
      <div class="sidebar__role">${renderUserAvatar(user, "avatar-sm")}<div><span style="opacity:.7">${roleTitle}</span><strong>${esc(userName)}</strong></div></div>
      <nav class="sidebar__nav">${groups}</nav>
      <div class="sidebar__foot">
        <a href="index.html">${ic("globe")}Về trang công khai</a>
        <a href="#" data-logout>${ic("log-out")}Đăng xuất</a>
      </div>`;
    el.insertAdjacentHTML("afterend", `<div class="drawer-backdrop" data-sidebar-close></div>`);
  }

  function renderTopbar(el) {
    const isAuth = window.TSV_API && window.TSV_API.isAuthenticated();
    const user = isAuth ? window.TSV_API.getUser() : null;

    let roleKey = el.dataset.role || "landlord";
    if (user) {
      roleKey = user.vaiTro === "QuanTri" ? "admin" : user.vaiTro === "ChuTro" ? "landlord" : "student";
    }

    const cfg = SIDEBARS[roleKey] || SIDEBARS.landlord;
    const roleTitle = user ? (user.vaiTro === "QuanTri" ? "Quản trị viên" : user.vaiTro === "ChuTro" ? "Chủ trọ" : "Sinh viên") : cfg.role[0];
    const userName = user ? user.hoTen : cfg.role[1];
    const initials = user ? (user.tenVietTat || user.hoTen.slice(0, 2).toUpperCase()) : cfg.role[2];

    el.innerHTML = `
      <button class="btn btn-secondary btn-icon sidebar-toggle" type="button" data-sidebar-open aria-label="Mở thanh điều hướng" aria-controls="app-sidebar">${ic("panel-left")}</button>
      <p class="topbar__title">${esc(el.dataset.title || "")}</p>
      <div class="input-group topbar__search">${ic("search")}<input class="input input-sm" type="search" placeholder="${roleKey === "admin" ? "Tìm người dùng, tin đăng…" : "Tìm phòng, tin đăng, người liên hệ…"}" aria-label="Tìm kiếm nhanh"></div>
      <div class="topbar__actions" style="${el.dataset.title ? "" : "margin-left:auto"}">
        <div class="dropdown">
          <button class="btn btn-ghost btn-icon compare-pill" data-dropdown-toggle aria-haspopup="true" aria-expanded="false" aria-label="Thông báo">${ic("bell")}<span class="icon-count" data-notif-count hidden>0</span></button>
          <div class="dropdown__menu" role="menu" style="min-width:300px">
            <div class="dropdown__label">Thông báo hệ thống</div>
            <a class="dropdown__item" href="${roleKey === "admin" ? "admin-moderation.html" : (roleKey === "landlord" ? "landlord-inquiries.html" : "student-dashboard.html?tab=reports")}" role="menuitem">${ic("inbox")}<span>Xem tin nhắn & công việc mới</span></a>
          </div>
        </div>
        <div class="dropdown">
          <button class="user-chip" data-dropdown-toggle aria-haspopup="true" aria-expanded="false">
            ${renderUserAvatar(user, "avatar-sm")}
            <div style="text-align:left"><strong>${esc(userName)}</strong><span>${roleTitle}</span></div>${ic("chevron-down", "i-sm")}
          </button>
          <div class="dropdown__menu" role="menu">
            <a class="dropdown__item" href="account-profile.html?role=${roleKey}" role="menuitem">${ic("user-round")}Hồ sơ cá nhân</a>
            <a class="dropdown__item" href="account-settings.html?role=${roleKey}" role="menuitem">${ic("settings")}Cài đặt tài khoản</a>
            <a class="dropdown__item" href="change-password.html" role="menuitem">${ic("key-round")}Đổi mật khẩu</a>
            <div class="dropdown__sep"></div>
            <a class="dropdown__item is-danger" href="#" data-logout role="menuitem">${ic("log-out")}Đăng xuất</a>
          </div>
        </div>
      </div>`;

    setupTopbarNotifications(el, roleKey, user);
  }

  const NOTIF_ICON_MAP = {
    HopDong: "file-signature",
    LichHen: "calendar-check",
    PhanAnh: "messages-square",
    TinDang: "shield-alert",
    XomTro: "bell-ring",
    HeThong: "bell"
  };

  function formatNotifTime(iso) {
    if (!iso) return "";
    const d = new Date(iso);
    if (isNaN(d.getTime())) return "";
    const diffMin = Math.floor((Date.now() - d.getTime()) / 60000);
    if (diffMin < 1) return "Vừa xong";
    if (diffMin < 60) return `${diffMin} phút trước`;
    const diffHour = Math.floor(diffMin / 60);
    if (diffHour < 24) return `${diffHour} giờ trước`;
    return d.toLocaleDateString("vi-VN");
  }

  function loadSignalRScript() {
    if (window.signalR) return Promise.resolve(window.signalR);
    if (window.__tsvSignalRPromise) return window.__tsvSignalRPromise;
    window.__tsvSignalRPromise = new Promise((resolve) => {
      const s = document.createElement("script");
      s.src = "https://cdnjs.cloudflare.com/ajax/libs/microsoft-signalr/8.0.7/signalr.min.js";
      s.async = true;
      s.onload = () => resolve(window.signalR || null);
      s.onerror = () => resolve(null);
      document.head.appendChild(s);
    });
    return window.__tsvSignalRPromise;
  }

  async function setupTopbarNotifications(topbarEl, roleKey, user) {
    const countBadge = topbarEl.querySelector("[data-notif-count]");
    const dropdownMenu = countBadge?.closest(".dropdown")?.querySelector(".dropdown__menu");
    if (!countBadge || !dropdownMenu) return;

    if (!window.TSV_API || !window.TSV_API.isAuthenticated() || !window.TSV_API.ThongBao) {
      countBadge.hidden = true;
      return;
    }

    async function renderNotifDropdown() {
      try {
        const res = await window.TSV_API.ThongBao.getDanhSach({ page: 1, pageSize: 10 });
        const items = Array.isArray(res?.duLieu) ? res.duLieu : [];
        const unreadCount = Number(res?.soChuaDoc ?? items.filter(n => !n.daDoc).length);

        if (unreadCount > 0) {
          countBadge.hidden = false;
          countBadge.textContent = unreadCount > 9 ? "9+" : String(unreadCount);
          countBadge.style.background = "var(--c-error, #dc2626)";
          countBadge.style.color = "#ffffff";
          countBadge.style.fontWeight = "bold";
        } else {
          countBadge.hidden = true;
        }

        if (items.length > 0) {
          dropdownMenu.innerHTML = `
            <div class="dropdown__label" style="display:flex;justify-content:space-between;align-items:center;gap:8px;padding:10px 14px;border-bottom:1px solid var(--c-border)">
              <span>Thông báo ${unreadCount > 0 ? `<span class="badge badge-accent" style="font-size:11px;margin-left:4px">${unreadCount} chưa đọc</span>` : ""}</span>
              ${unreadCount > 0 ? `<button type="button" class="btn btn-ghost btn-sm" data-mark-all-read style="padding:2px 6px;font-size:11px;height:auto">Đọc tất cả</button>` : ""}
            </div>
            <div class="dropdown__notif-list" style="max-height:360px;overflow-y:auto">
              ${items.map(n => {
                const iconName = NOTIF_ICON_MAP[n.loai] || "bell";
                const href = n.duongDan || (roleKey === "admin" ? "admin-moderation.html" : (roleKey === "landlord" ? "landlord-dashboard.html" : "student-dashboard.html"));
                return `
                  <a class="dropdown__item" href="${esc(href)}" data-notif-id="${esc(n.id)}" data-notif-read="${n.daDoc ? "1" : "0"}" style="padding:10px 14px;border-bottom:1px solid var(--c-border);display:flex;align-items:flex-start;gap:10px;text-decoration:none;${n.daDoc ? "opacity:0.75" : "background:var(--c-primary-50, #fefaf4)"}">
                    <span class="icon-tile ${n.daDoc ? "" : "is-accent"}" style="width:32px;height:32px;flex-shrink:0;border-radius:8px">${ic(iconName, "i-sm")}</span>
                    <div style="flex:1;min-width:0">
                      <div style="display:flex;justify-content:space-between;gap:6px;align-items:center">
                        <strong style="font-size:13px;color:var(--c-text)">${esc(n.tieuDe)}</strong>
                        ${!n.daDoc ? '<span style="width:7px;height:7px;border-radius:50%;background:var(--c-accent, #d97706);flex-shrink:0"></span>' : ""}
                      </div>
                      <p class="t-xs t-muted mb-0" style="white-space:normal;line-height:1.35;margin:2px 0">${esc(n.noiDung)}</p>
                      <span class="t-xs t-muted" style="font-size:11px">${esc(formatNotifTime(n.createdAt))}</span>
                    </div>
                  </a>
                `;
              }).join("")}
            </div>
          `;

          const btnMarkAll = dropdownMenu.querySelector("[data-mark-all-read]");
          if (btnMarkAll) {
            btnMarkAll.addEventListener("click", async (e) => {
              e.preventDefault();
              e.stopPropagation();
              await window.TSV_API.ThongBao.docTatCa().catch(() => null);
              await renderNotifDropdown();
            });
          }

          dropdownMenu.querySelectorAll("[data-notif-id]").forEach(el => {
            el.addEventListener("click", async (e) => {
              const id = el.getAttribute("data-notif-id");
              const isRead = el.getAttribute("data-notif-read") === "1";
              const targetHref = el.getAttribute("href");
              if (id && !isRead) {
                e.preventDefault();
                await window.TSV_API.ThongBao.danhDauDaDoc(id).catch(() => null);
                window.location.href = targetHref;
              }
            });
          });
        } else {
          dropdownMenu.innerHTML = `
            <div class="dropdown__label" style="padding:10px 14px;border-bottom:1px solid var(--c-border)">Thông báo hệ thống</div>
            <div style="padding:20px 16px;text-align:center;color:var(--c-text-muted)">
              <i data-lucide="check-circle" style="width:28px;height:28px;margin:0 auto 8px;opacity:0.6;display:block;color:var(--c-success)"></i>
              <p class="t-small mb-0" style="margin:0">Bạn chưa có thông báo mới nào.</p>
            </div>
          `;
        }
        refreshIcons();
      } catch (err) {
        console.warn("Lỗi tải thông báo chuông Topbar:", err);
      }
    }

    await renderNotifDropdown();

    // Kết nối SignalR realtime (fallback polling 60s nếu không kết nối được)
    let pollTimer = setInterval(() => {
      if (document.visibilityState === "visible") renderNotifDropdown();
    }, 60000);

    try {
      const sr = await loadSignalRScript();
      const token = window.TSV_API.getToken ? window.TSV_API.getToken() : null;
      const base = (window.TSV_API.BASE_URL || "http://localhost:5000/api").replace(/\/api\/?$/i, "");
      if (sr && token && !window.__tsvNotifHub) {
        const conn = new sr.HubConnectionBuilder()
          .withUrl(`${base}/hubs/notifications`, { accessTokenFactory: () => token })
          .withAutomaticReconnect()
          .build();
        conn.on("thongBaoMoi", (payload) => {
          renderNotifDropdown();
          if (payload?.tieuDe) {
            toast({ type: "info", title: payload.tieuDe, msg: payload.noiDung || "" });
          }
        });
        await conn.start();
        window.__tsvNotifHub = conn;
        clearInterval(pollTimer);
      }
    } catch {
      // Giữ fallback polling 60s
    }
  }

  /* ---------- TOAST ---------- */
  function toast({ type = "info", title = "", msg = "", timeout = 4500 } = {}) {
    let region = $(".toast-region");
    if (!region) { region = document.createElement("div"); region.className = "toast-region"; region.setAttribute("role", "status"); region.setAttribute("aria-live", "polite"); document.body.appendChild(region); }
    const icon = { success: "circle-check", error: "circle-x", warning: "triangle-alert", info: "info" }[type];
    const t = document.createElement("div");
    t.className = `toast toast-${type}`;
    t.innerHTML = `${ic(icon)}<div><div class="toast__title">${esc(title)}</div>${msg ? `<div class="toast__msg">${esc(msg)}</div>` : ""}</div><button class="toast__close" aria-label="Đóng thông báo">${ic("x", "i-sm")}</button>`;
    region.appendChild(t); refreshIcons();
    const close = () => { t.classList.add("is-leaving"); setTimeout(() => t.remove(), 220); };
    t.querySelector(".toast__close").onclick = close;
    if (timeout) setTimeout(close, timeout);
  }

  /* ---------- CONFIRM MODAL (Promise) ---------- */
  function confirmDialog({ title = "Xác nhận thao tác", message = "", confirmText = "Xác nhận", cancelText = "Hủy", tone = "primary", icon = "circle-help", input = null, allowHtml = false } = {}) {
    return new Promise((resolve) => {
      const dlg = document.createElement("dialog");
      dlg.className = "modal";
      const toneIcon = tone === "danger" ? "icon-tile is-error" : tone === "accent" ? "icon-tile is-accent" : "icon-tile";
      const safeMsg = allowHtml ? message : esc(message);
      dlg.innerHTML = `
        <form method="dialog">
          <div class="modal__header"><span class="${toneIcon}">${ic(icon)}</span><div><h2>${esc(title)}</h2><p>${safeMsg}</p></div></div>
          ${input ? `<div class="modal__body"><div class="field"><label class="label" for="cfm-input">${esc(input.label)}${input.required ? '<span class="req">*</span>' : ""}</label>
            <textarea class="textarea" id="cfm-input" rows="3" placeholder="${esc(input.placeholder || "")}"></textarea>
            <span class="error-msg">${ic("circle-alert", "i-sm")}Vui lòng nhập ${esc(input.label.toLowerCase())}.</span></div></div>` : `<div style="height:12px"></div>`}
          <div class="modal__footer">
            <button class="btn btn-secondary" value="cancel" type="submit">${esc(cancelText)}</button>
            <button class="btn ${tone === "danger" ? "btn-danger" : tone === "accent" ? "btn-accent" : tone === "sage" ? "btn-sage" : "btn-primary"}" value="ok" type="submit" data-ok>${esc(confirmText)}</button>
          </div>
        </form>`;
      document.body.appendChild(dlg); refreshIcons();
      const ok = dlg.querySelector("[data-ok]");
      ok.addEventListener("click", (e) => {
        if (input && input.required) {
          const ta = dlg.querySelector("#cfm-input");
          if (!ta.value.trim()) { e.preventDefault(); ta.closest(".field").classList.add("is-invalid"); ta.focus(); return; }
        }
      });
      dlg.addEventListener("close", () => {
        const val = dlg.returnValue === "ok";
        const text = input ? dlg.querySelector("#cfm-input").value.trim() : undefined;
        dlg.remove(); resolve(input ? (val ? text : null) : val);
      });
      dlg.showModal();
    });
  }

  /* ---------- Compare tray & counters ---------- */
  function updateCounters() {
    const isAuth = typeof window.TSV_API !== "undefined" && TSV_API.isAuthenticated && TSV_API.isAuthenticated();
    const userRole = isAuth ? TSV_API.getUserRole() : null;
    const isNonStudentAccount = userRole && userRole !== "SinhVien"; // Chủ trọ & Quản trị viên

    const compareList = isNonStudentAccount ? [] : store.compare();
    const c = compareList.length, f = store.favs().length;

    $$("[data-compare-count]").forEach((e) => {
      if (isNonStudentAccount) {
        e.textContent = 0;
        e.hidden = true;
      } else {
        e.textContent = c;
        e.hidden = !c;
      }
    });
    $$("[data-fav-count]").forEach((e) => { e.textContent = f; e.hidden = !f; });

    const tray = $("[data-compare-tray]");
    if (tray) {
      if (isNonStudentAccount || !c || document.body.dataset.page === "compare") {
        tray.hidden = true;
        return;
      }
      const thumbs = compareList.map((id) => room(id)).filter(Boolean).map((r) => `<img src="${img(r.images[0])}" alt="${esc(r.title)}">`).join("");
      tray.hidden = false;
      tray.innerHTML = `<div class="compare-tray__thumbs">${thumbs}</div><div class="compare-tray__text"><strong>${c} phòng</strong> trong danh sách so sánh <span class="t-muted t-xs">(tối đa ${MAX_COMPARE})</span></div>
        <button class="btn btn-ghost btn-sm" data-compare-clear>Xóa hết</button><a class="btn btn-primary btn-sm" href="compare.html">${ic("git-compare-arrows")}So sánh ngay</a>`;
      refreshIcons();
    }
  }

  /* ---------- Drawer helpers ---------- */
  let lastFocus = null;
  function openDrawer(id) {
    const d = document.getElementById(id); if (!d) return;
    lastFocus = document.activeElement;
    d.classList.add("is-open"); d.setAttribute("aria-hidden", "false");
    const bd = d.previousElementSibling?.classList.contains("drawer-backdrop") ? d.previousElementSibling : $(".drawer-backdrop");
    bd && bd.classList.add("is-open");
    document.body.style.overflow = "hidden";
    setTimeout(() => (d.querySelector("button, a, input, select") || d).focus(), 50);
  }
  function closeDrawers() {
    $$(".drawer.is-open").forEach((d) => { d.classList.remove("is-open"); d.setAttribute("aria-hidden", "true"); });
    $$(".drawer-backdrop.is-open").forEach((b) => b.classList.remove("is-open"));
    $("#app-sidebar")?.classList.remove("is-open");
    document.body.style.overflow = "";
    lastFocus && lastFocus.focus && lastFocus.focus();
  }

  /* ---------- Delegated events ---------- */
  document.addEventListener("click", (e) => {
    const t = e.target;
    const fav = t.closest("[data-fav]");
    if (fav) {
      e.preventDefault();
      const roomId = fav.dataset.fav;
      const on = store.toggleFav(roomId);
      $$(`[data-fav="${roomId}"]`).forEach((b) => { b.setAttribute("aria-pressed", on); if (b.dataset.tooltip) b.dataset.tooltip = on ? "Bỏ lưu" : "Lưu yêu thích"; });
      updateCounters();

      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const syncPromise = on
          ? TSV_API.PhongTro.themYeuThich(roomId)
          : TSV_API.PhongTro.xoaYeuThich(roomId);
        syncPromise.catch((err) => {
          console.warn("Lỗi đồng bộ yêu thích lên API:", err);
        });
      }

      // Nếu đang ở màn hình danh sách yêu thích và người dùng bấm bỏ lưu
      const savedGrid = fav.closest("#saved-rooms-grid, #student-saved-grid");
      if (savedGrid && !on) {
        const card = fav.closest(".room-card");
        if (card) {
          card.style.transition = "opacity 0.25s, transform 0.25s";
          card.style.opacity = "0";
          card.style.transform = "scale(0.95)";
          setTimeout(() => {
            card.remove();
            const remaining = savedGrid.querySelectorAll(".room-card").length;
            const cntBadge = document.querySelector("#count-saved-favs");
            if (cntBadge) cntBadge.textContent = remaining;
            const statFav = document.querySelector("#stat-fav-count");
            if (statFav) statFav.textContent = remaining;
            if (remaining === 0) {
              if (savedGrid.id === "saved-rooms-grid") {
                savedGrid.innerHTML = `
                  <div class="state" style="grid-column:1/-1">
                    <div class="state__icon"><i data-lucide="heart-off"></i></div>
                    <h3>Bạn chưa lưu phòng trọ nào</h3>
                    <p>Khi duyệt danh sách phòng, hãy nhấn vào biểu tượng trái tim để lưu lại các phòng ưng ý tại đây.</p>
                    <a href="rooms.html" class="btn btn-primary mt-2"><i data-lucide="search"></i>Khám phá phòng trọ ngay</a>
                  </div>
                `;
                const btnClr = document.querySelector("#btn-clear-favs");
                if (btnClr) btnClr.style.display = "none";
              } else {
                savedGrid.innerHTML = `<p class="t-muted" style="grid-column:1/-1">Bạn chưa lưu phòng trọ nào.</p>`;
              }
              if (window.lucide) window.lucide.createIcons();
            }
          }, 250);
        }
      }

      toast({
        type: on ? "success" : "info",
        title: on ? "Đã lưu vào yêu thích" : "Đã bỏ khỏi yêu thích",
        msg: window.TSV_API && TSV_API.isAuthenticated() ? "Đã đồng bộ với tài khoản của bạn." : "Đã lưu trên trình duyệt này.",
        timeout: 2500
      });
      return;
    }
    const cmp = t.closest("[data-compare]");
    if (cmp) {
      e.preventDefault();
      const on = store.toggleCompare(cmp.dataset.compare);
      if (on === null) return;
      $$(`[data-compare="${cmp.dataset.compare}"]`).forEach((b) => { b.setAttribute("aria-pressed", on); if (b.dataset.tooltip) b.dataset.tooltip = on ? "Bỏ so sánh" : "Thêm so sánh"; });
      updateCounters(); return;
    }
    const cmpClear = t.closest("[data-compare-clear]");
    if (cmpClear) {
      e.preventDefault();
      store.clearCompare();
      $$("[data-compare]").forEach((b) => {
        b.setAttribute("aria-pressed", "false");
        if (b.dataset.tooltip) b.dataset.tooltip = "Thêm so sánh";
      });
      updateCounters();
      toast({ type: "info", title: "Đã xóa danh sách so sánh", timeout: 2000 });
      return;
    }
    if (t.closest("[data-logout]")) {
      e.preventDefault();
      if (window.TSV_API) {
        window.TSV_API.Auth.logout();
      } else {
        localStorage.clear();
        window.location.href = "login.html";
      }
      return;
    }

    const dd = t.closest("[data-dropdown-toggle]");
    $$(".dropdown.is-open").forEach((d) => { if (!dd || d !== dd.parentElement) { d.classList.remove("is-open"); d.querySelector("[data-dropdown-toggle]")?.setAttribute("aria-expanded", "false"); } });
    if (dd) { const p = dd.parentElement; const open = p.classList.toggle("is-open"); dd.setAttribute("aria-expanded", open); e.preventDefault(); return; }

    const od = t.closest("[data-drawer-open]"); if (od) { openDrawer(od.dataset.drawerOpen); return; }
    if (t.closest("[data-drawer-close]")) { closeDrawers(); return; }
    if (t.closest("[data-sidebar-open]")) { $("#app-sidebar").classList.add("is-open"); $("[data-sidebar-close]")?.classList.add("is-open"); return; }
    if (t.closest("[data-sidebar-close]")) { closeDrawers(); return; }

    const mo = t.closest("[data-modal-open]"); if (mo) { document.getElementById(mo.dataset.modalOpen)?.showModal(); return; }
    const mc = t.closest("[data-modal-close]"); if (mc) { mc.closest("dialog")?.close(); return; }
  });
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape") {
      closeDrawers();
      $$(".dropdown.is-open").forEach((d) => d.classList.remove("is-open"));
    }
  });

  /* ---------- Form validation helper ---------- */
  function parseValidateNumber(raw) {
    const s = String(raw ?? "").trim().replace(/\s+/g, "");
    if (!s) return NaN;
    // Chỉ bỏ dấu chấm phân cách hàng nghìn dạng 1.000.000, giữ nguyên số thập phân như 20.5 hoặc 3.5
    const normalized = /^\-?\d{1,3}(\.\d{3})+$/.test(s) ? s.replace(/\./g, "") : s.replace(",", ".");
    return Number(normalized);
  }

  function validateForm(form) {
    let firstBad = null;
    $$("[data-validate]", form).forEach((inp) => {
      const field = inp.closest(".field"); const rules = inp.dataset.validate.split("|"); let ok = true;
      const v = (inp.type === "checkbox" ? (inp.checked ? "1" : "") : inp.value).trim();
      for (const r of rules) {
        if (r === "required" && !v) ok = false;
        if (r === "email" && v && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v)) ok = false;
        if (r === "phone" && v) {
          const cleanPhone = v.replace(/[\s.-]/g, "");
          if (!/^(0|\+84)[0-9]{9,10}$/.test(cleanPhone)) ok = false;
        }
        if (r.startsWith("min:") && v && v.length < +r.slice(4)) ok = false;
        if (r === "num" && v && Number.isNaN(parseValidateNumber(v))) ok = false;
        if (r === "positive" && v) {
          const n = parseValidateNumber(v);
          if (Number.isNaN(n) || n <= 0) ok = false;
        }
        if (r.startsWith("match:") && v !== ($("#" + r.slice(6), form)?.value || "")) ok = false;
      }
      if (ok && v) {
        const maxLen = inp.getAttribute("maxlength");
        if (maxLen && v.length > Number(maxLen)) ok = false;
        if (inp.type === "number" || rules.includes("num") || rules.includes("positive")) {
          const n = parseValidateNumber(v);
          const minAttr = inp.getAttribute("min");
          const maxAttr = inp.getAttribute("max");
          if (Number.isNaN(n)) ok = false;
          if (minAttr !== null && minAttr !== "" && n < Number(minAttr)) ok = false;
          if (maxAttr !== null && maxAttr !== "" && n > Number(maxAttr)) ok = false;
        }
      }
      field && field.classList.toggle("is-invalid", !ok);
      inp.setAttribute("aria-invalid", !ok);
      if (!ok && !firstBad) firstBad = inp;
    });
    if (firstBad) firstBad.focus();
    return !firstBad;
  }
  document.addEventListener("input", (e) => {
    const f = e.target.closest(".field.is-invalid"); if (f) { f.classList.remove("is-invalid"); e.target.removeAttribute("aria-invalid"); }
  });

  function refreshIcons() { if (window.lucide) window.lucide.createIcons({ attrs: { "stroke-width": 1.9 } }); }

  /* ---------- TRÌNH IN HỒ SƠ HỢP ĐỒNG BẢO MẬT (ĐỂ TRỐNG CHỮ KÝ & HÌNH ẢNH) ---------- */
  function printContractDossier(hd, mode = "all") {
    if (!hd) {
      toast({ type: "warning", title: "Chưa có dữ liệu hợp đồng", msg: "Vui lòng chọn hoặc tải hợp đồng trước khi in." });
      return;
    }

    let container = document.getElementById("tsv-print-container");
    if (!container) {
      container = document.createElement("div");
      container.id = "tsv-print-container";
      document.body.appendChild(container);
    }

    const fmtDate = (d) => d ? fmtDateVN(d, "....../....../..........") : "....../....../..........";
    const tenantName = hd.hoTenKhaiBao || hd.hoTenSinhVien || "........................................";
    const tenantPhone = hd.soDienThoaiSinhVien || "........................";
    const landlordName = hd.hoTenChuTro || "........................................";
    const landlordPhone = hd.soDienThoaiChuTro || "........................";
    const roomTitle = hd.tieuDePhong || "Phòng trọ";
    const roomAddr = hd.diaChiPhong || "........................................................";
    let contractCode = hd.maHopDong || hd.id || "................";
    const rawMaPhong = hd.maPhong || "";
    if (contractCode.length > 25 && rawMaPhong) {
      contractCode = contractCode.replace(new RegExp("[0-9a-f]{20,}", "i"), rawMaPhong);
    }
    const displayRoomCode = rawMaPhong || (hd.phongTroId && hd.phongTroId.length > 25 ? hd.phongTroId.substring(0, 8) : (hd.phongTroId || "..."));
    const startStr = fmtDate(hd.ngayBatDau);
    const endStr = fmtDate(hd.ngayKetThuc);
    const rentStr = fmtVND(hd.giaThueThang || 0);
    const depositStr = fmtVND(hd.tienDatCoc || 0);
    const elecPrice = fmtVND(hd.donGiaDienThoaThuan || 3500);
    const waterPrice = fmtVND(hd.donGiaNuocThoaThuan || 15000);
    const netPriceStr = hd.phiInternetThang > 0 ? fmtVND(hd.phiInternetThang) + "/tháng" : "Miễn phí";
    const servicePriceStr = hd.phiDichVuThang > 0 ? fmtVND(hd.phiDichVuThang) + "/tháng" : "Đã bao gồm";
    const payDay = String(hd.ngayDongTienHangThang || 5).padStart(2, "0");
    const today = new Date();
    const dateLine = `Ngày ${String(today.getDate()).padStart(2, "0")} tháng ${String(today.getMonth() + 1).padStart(2, "0")} năm ${today.getFullYear()}`;

    const bb = hd.bienBanBanGiao || {};
    const checklist = normalizeHandoverChecklist(bb.danhSachThietBiJson);

    const headerHtml = `
      <div style="text-align:center;margin-bottom:14px">
        <div style="font-weight:700;font-size:12pt;text-transform:uppercase">CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM</div>
        <div style="font-weight:700;font-size:11.5pt;text-decoration:underline;margin-bottom:10px">Độc lập - Tự do - Hạnh phúc</div>
      </div>`;

    const ct01Html = `
      <section class="tsv-print-doc">
        ${headerHtml}
        <div style="text-align:center;margin-bottom:14px">
          <div style="font-size:14pt;font-weight:700;text-transform:uppercase">TỜ KHAI THÔNG TIN NGƯỜI THUÊ &amp; ĐĂNG KÝ TẠM TRÚ</div>
          <div style="font-size:10.5pt;font-style:italic">(Kèm theo Hợp đồng thuê trọ số: ${esc(contractCode)})</div>
        </div>

        <p style="margin:6px 0"><strong>1. Thông tin định danh người thuê:</strong></p>
        <table>
          <tbody>
            <tr>
              <th style="width:32%">Họ và tên người thuê</th>
              <td>${esc(tenantName)}</td>
              <th style="width:22%">Giới tính</th>
              <td>${esc(hd.gioiTinh || "........")}</td>
            </tr>
            <tr>
              <th>Ngày, tháng, năm sinh</th>
              <td>${hd.ngaySinh ? fmtDate(hd.ngaySinh) : "....../....../.........."}</td>
              <th>Số CCCD / Định danh</th>
              <td>${esc(hd.soCCCD || "........................")}</td>
            </tr>
            <tr>
              <th>Số điện thoại liên hệ</th>
              <td>${esc(tenantPhone)}</td>
              <th>Mã số sinh viên</th>
              <td>${esc(hd.maSoSinhVien || "................")}</td>
            </tr>
            <tr>
              <th>Trường / Đơn vị công tác</th>
              <td colspan="3">${esc(hd.tenTruong || "........................................................")}${hd.lopKhoa ? ` — Lớp/Khoa: ${esc(hd.lopKhoa)}` : ""}</td>
            </tr>
            <tr>
              <th>Hộ khẩu thường trú</th>
              <td colspan="3">${esc(hd.hoKhauThuongTru || "................................................................................")}</td>
            </tr>
            <tr>
              <th>Nơi đăng ký tạm trú</th>
              <td colspan="3">${esc(roomTitle)} — ${esc(roomAddr)}</td>
            </tr>
            <tr>
              <th>Người liên hệ khẩn cấp</th>
              <td>${esc(hd.nguoiLienHeKhanCap || hd.hoTenNguoiLienHeKhanCap || "................................")}</td>
              <th>SĐT người thân</th>
              <td>${esc(hd.sdtPhuHuynh || hd.sdtNguoiLienHeKhanCap || "........................")}</td>
            </tr>
          </tbody>
        </table>

        <p style="margin:8px 0 4px"><strong>2. Hồ sơ giấy tờ tùy thân đối chiếu:</strong></p>
        <div class="tsv-print-privacy-box">
          [Phần hình ảnh CCCD mặt trước, mặt sau và Thẻ sinh viên được để trống khi in nhằm đảm bảo bảo mật thông tin cá nhân — Đối chiếu bản gốc/hồ sơ lưu trữ điện tử]
        </div>

        <p style="margin:8px 0">Tôi xin cam đoan những thông tin kê khai trên là đúng sự thật và chấp hành nghiêm chỉnh quy định về đăng ký tạm trú tại địa phương.</p>

        <div class="tsv-print-sign-grid">
          <div class="tsv-print-sign-box">
            <div style="font-weight:700">XÁC NHẬN CỦA CHỦ NHÀ TRỌ</div>
            <div style="font-size:10.5pt;font-style:italic">(Ký và ghi rõ họ tên)</div>
            <div class="tsv-print-sign-space"></div>
            <div>${esc(landlordName)}</div>
          </div>
          <div class="tsv-print-sign-box">
            <div style="font-size:10.5pt;font-style:italic">${dateLine}</div>
            <div style="font-weight:700">NGƯỜI KÊ KHAI</div>
            <div style="font-size:10.5pt;font-style:italic">(Ký và ghi rõ họ tên)</div>
            <div class="tsv-print-sign-space"></div>
            <div>${esc(tenantName)}</div>
          </div>
        </div>
      </section>`;

    const isSealed = Boolean(hd.daNiemPhongBlockchain || hd.blockchainTxHash || hd.blockchainDataHash);
    const dataHash = hd.blockchainDataHash || "";
    const txHash = hd.blockchainTxHash || "";
    const verifyUrl = `${window.location.origin}/verify-contract.html?hash=${encodeURIComponent(dataHash)}`;
    const qrImgUrl = isSealed && dataHash ? `https://api.qrserver.com/v1/create-qr-code/?size=150x150&data=${encodeURIComponent(verifyUrl)}` : "";

    const blockchainSealHtml = isSealed ? `
      <div style="margin-top:18px;padding:12px 16px;border:2px solid #0284c7;background:#f0f9ff;border-radius:8px;display:flex;align-items:center;justify-content:space-between;page-break-inside:avoid">
        <div style="flex:1;padding-right:12px;font-size:9.5pt;color:#1e293b;line-height:1.4">
          <div style="font-weight:700;color:#0369a1;font-size:10.5pt;text-transform:uppercase;margin-bottom:3px;display:flex;align-items:center;gap:6px">
            🛡️ CHỨNG NHẬN HỢP ĐỒNG ĐIỆN TỬ ĐÃ ĐƯỢC XÁC THỰC &amp; NIÊM PHONG SỐ
          </div>
          <div>Mã bảo mật văn bản: <code style="font-family:monospace;font-weight:700;color:#0369a1">${esc(dataHash ? (dataHash.substring(0, 18) + '...' + dataHash.substring(dataHash.length - 10)) : '--')}</code></div>
          <div>Mã số biên nhận lưu trữ: <code style="font-family:monospace">${esc(txHash ? (txHash.substring(0, 16) + '...' + txHash.substring(txHash.length - 8)) : '--')}</code> · Thứ tự lưu trữ: #${hd.blockchainBlockNumber || '--'}</div>
          <div style="font-size:8.5pt;color:#64748b;margin-top:3px">
            Văn bản đã được số hóa và niêm phong bảo mật trên hệ thống Trọ Sinh Viên. Mọi hành vi can thiệp hoặc sửa đổi nội dung đều làm mất hiệu lực xác thực của văn bản.
          </div>
        </div>
        ${qrImgUrl ? `
          <div style="text-align:center;min-width:96px">
            <img src="${qrImgUrl}" alt="Mã QR tra cứu" style="width:78px;height:78px;display:block;margin:0 auto;border:1px solid #94a3b8;border-radius:4px" />
            <div style="font-size:7.5pt;color:#0369a1;font-weight:700;margin-top:2px">Quét để xác thực</div>
          </div>
        ` : ''}
      </div>
    ` : '';

    const contractHtml = `
      <section class="tsv-print-doc ${mode === "all" ? "tsv-print-page-break" : ""}">
        ${headerHtml}
        <div style="text-align:center;margin-bottom:14px">
          <div style="font-size:15pt;font-weight:700;text-transform:uppercase">HỢP ĐỒNG THUÊ PHÒNG TRỌ</div>
          <div style="font-size:11pt">Mã hợp đồng: <strong>${esc(contractCode)}</strong></div>
        </div>

        <p style="margin:6px 0">Hôm nay, ${dateLine.toLowerCase()}, chúng tôi gồm có:</p>
        <p style="margin:6px 0"><strong>BÊN CHO THUÊ (BÊN A):</strong> Ông/Bà <strong>${esc(landlordName)}</strong> — Điện thoại: <strong>${esc(landlordPhone)}</strong>.<br>
        Là chủ sở hữu / quản lý hợp pháp phòng trọ: <strong>${esc(roomTitle)}</strong> tại địa chỉ: <strong>${esc(roomAddr)}</strong>.</p>

        <p style="margin:6px 0"><strong>BÊN THUÊ PHÒNG (BÊN B):</strong> Ông/Bà <strong>${esc(tenantName)}</strong> — Số CCCD: <strong>${esc(hd.soCCCD || "........................")}</strong> — Điện thoại: <strong>${esc(tenantPhone)}</strong>.<br>
        Hộ khẩu thường trú: ${esc(hd.hoKhauThuongTru || "........................................................................")}.</p>

        <p style="margin:8px 0 4px">Sau khi bàn bạc và thỏa thuận trực tiếp, hai bên thống nhất ký kết Hợp đồng thuê phòng trọ với các điều khoản sau:</p>

        <p style="margin:6px 0"><strong>Điều 1. Đối tượng và thời hạn thuê:</strong><br>
        Bên A đồng ý cho Bên B thuê phòng trọ <strong>${esc(roomTitle)}</strong> (Mã phòng: <strong>${esc(displayRoomCode)}</strong>${hd.dienTich > 0 ? ` — Diện tích: <strong>${hd.dienTich} m²</strong>` : ""}) tại địa chỉ nêu trên để lưu trú và học tập.<br>
        Thời hạn thuê từ ngày <strong>${startStr}</strong> đến hết ngày <strong>${endStr}</strong>.</p>

        <p style="margin:6px 0"><strong>Điều 2. Giá thuê, tiền đặt cọc và phương thức thanh toán:</strong></p>
        <table>
          <tbody>
            <tr>
              <th style="width:28%">Giá thuê phòng/tháng</th>
              <td><strong>${esc(rentStr)}</strong></td>
              <th style="width:28%">Tiền đặt cọc giữ phòng</th>
              <td><strong>${esc(depositStr)}</strong></td>
            </tr>
            <tr>
              <th>Đơn giá điện thỏa thuận</th>
              <td>${esc(elecPrice)} / kWh</td>
              <th>Đơn giá nước thỏa thuận</th>
              <td>${esc(waterPrice)} / m³</td>
            </tr>
            <tr>
              <th>Phí Internet/Wifi</th>
              <td>${esc(netPriceStr)}</td>
              <th>Phí dịch vụ chung/vệ sinh</th>
              <td>${esc(servicePriceStr)}</td>
            </tr>
            <tr>
              <th>Ngày thanh toán định kỳ</th>
              <td colspan="3">Từ ngày 01 đến ngày <strong>${payDay}</strong> hàng tháng (tiền mặt hoặc chuyển khoản).</td>
            </tr>
          </tbody>
        </table>
        <p style="margin:4px 0;font-size:11pt">Tiền đặt cọc được hoàn trả cho Bên B khi chấm dứt hợp đồng đúng hạn (báo trước tối thiểu 30 ngày), đã thanh toán đủ công nợ điện nước và bàn giao nguyên trạng tài sản phòng.</p>

        <p style="margin:6px 0"><strong>Điều 3. Trách nhiệm và cam kết nội quy chung:</strong><br>
        - Bên A đảm bảo quyền sử dụng phòng ổn định, an toàn kỹ thuật điện nước và hỗ trợ thủ tục đăng ký tạm trú cho Bên B.<br>
        - Bên B cam kết sử dụng phòng đúng mục đích, giữ gìn vệ sinh chung, an toàn phòng cháy chữa cháy, an ninh trật tự, tuân thủ giờ giấc (${esc(hd.quyDinhGioGiac || "Tự do ra vào 24/7")}), không tự ý cải tạo kết cấu hoặc sang nhượng phòng khi chưa có sự đồng ý của Bên A.</p>

        <p style="margin:6px 0">Hợp đồng được lập thành 02 bản có giá trị pháp lý như nhau, mỗi bên giữ 01 bản để thực hiện.</p>

        <div class="tsv-print-sign-grid">
          <div class="tsv-print-sign-box">
            <div style="font-weight:700">ĐẠI DIỆN BÊN A (CHỦ TRỌ)</div>
            <div style="font-size:10.5pt;font-style:italic">(Ký và ghi rõ họ tên)</div>
            <div class="tsv-print-sign-space"></div>
            <div>${esc(landlordName)}</div>
          </div>
          <div class="tsv-print-sign-box">
            <div style="font-weight:700">ĐẠI DIỆN BÊN B (NGƯỜI THUÊ)</div>
            <div style="font-size:10.5pt;font-style:italic">(Ký và ghi rõ họ tên)</div>
            <div class="tsv-print-sign-space"></div>
            <div>${esc(tenantName)}</div>
          </div>
        </div>
        ${blockchainSealHtml}
      </section>`;

    const checklistRows = checklist.length
      ? checklist.map((item, idx) => `
          <tr>
            <td style="text-align:center;width:44px">${idx + 1}</td>
            <td>${esc(item.ten || item.name || "")}</td>
            <td>${esc(item.tinhTrang || item.note || "")}</td>
            <td style="width:120px">${item.dat !== false ? "Đạt / Đầy đủ" : "Cần kiểm tra"}</td>
          </tr>`).join("")
      : `<tr><td colspan="4" style="text-align:center;font-style:italic"> Bàn giao trang thiết bị cơ bản theo hiện trạng thực tế của phòng. </td></tr>`;

    const handoverHtml = `
      <section class="tsv-print-doc ${mode === "all" ? "tsv-print-page-break" : ""}">
        ${headerHtml}
        <div style="text-align:center;margin-bottom:14px">
          <div style="font-size:14pt;font-weight:700;text-transform:uppercase">BIÊN BẢN BÀN GIAO PHÒNG &amp; CHỈ SỐ ĐIỆN NƯỚC BAN ĐẦU</div>
          <div style="font-size:10.5pt;font-style:italic">(Phụ lục đính kèm Hợp đồng số: ${esc(contractCode)} — Phòng: ${esc(roomTitle)})</div>
        </div>

        <p style="margin:6px 0"><strong>1. Chốt chỉ số đồng hồ điện, nước tại thời điểm nhận phòng:</strong></p>
        <table>
          <tbody>
            <tr>
              <th style="width:32%">Chỉ số công tơ Điện ban đầu</th>
              <td><strong>${bb.chiSoDienBanDau ?? 0}</strong> kWh</td>
              <th style="width:32%">Chỉ số đồng hồ Nước ban đầu</th>
              <td><strong>${bb.chiSoNuocBanDau ?? 0}</strong> m³</td>
            </tr>
          </tbody>
        </table>

        <p style="margin:8px 0 4px"><strong>2. Danh mục kiểm tra tài sản &amp; trang thiết bị bàn giao:</strong></p>
        <table>
          <thead>
            <tr>
              <th style="width:44px;text-align:center">STT</th>
              <th>Hạng mục thiết bị / Tài sản</th>
              <th>Ghi chú tình trạng</th>
              <th style="width:120px">Xác nhận</th>
            </tr>
          </thead>
          <tbody>${checklistRows}</tbody>
        </table>

        <p style="margin:6px 0"><strong>3. Ghi chú hiện trạng bổ sung:</strong> ${esc(bb.ghiChuHienTrang || "Không có ghi chú phát sinh.")}</p>

        <p style="margin:8px 0 4px"><strong>4. Hình ảnh hiện trạng phòng &amp; đồng hồ điện nước:</strong></p>
        <div class="tsv-print-privacy-box">
          [Phần hình ảnh hiện trạng phòng và mặt đồng hồ điện nước được để trống khi in nhằm đảm bảo bảo mật — Lưu trữ trên hồ sơ điện tử]
        </div>

        <div class="tsv-print-sign-grid">
          <div class="tsv-print-sign-box">
            <div style="font-weight:700">BÊN BÀN GIAO (CHỦ TRỌ)</div>
            <div style="font-size:10.5pt;font-style:italic">(Ký và ghi rõ họ tên)</div>
            <div class="tsv-print-sign-space"></div>
            <div>${esc(landlordName)}</div>
          </div>
          <div class="tsv-print-sign-box">
            <div style="font-weight:700">BÊN NHẬN BÀN GIAO (NGƯỜI THUÊ)</div>
            <div style="font-size:10.5pt;font-style:italic">(Ký và ghi rõ họ tên)</div>
            <div class="tsv-print-sign-space"></div>
            <div>${esc(tenantName)}</div>
          </div>
        </div>
      </section>`;

    const tl = hd.bienBanThanhLy || null;
    const tlDateStr = tl?.ngayThanhLy ? fmtDate(tl.ngayThanhLy) : fmtDate(today);
    const tlElecStart = tl?.chiSoDienBanDau ?? bb.chiSoDienBanDau ?? 0;
    const tlElecEnd = tl?.chiSoDienCuoi ?? tlElecStart;
    const tlElecUsed = Math.max(0, Number(tlElecEnd) - Number(tlElecStart));
    const tlElecUnit = fmtVND(tl?.donGiaDien ?? hd.donGiaDienThoaThuan ?? 3500);
    const tlElecCost = fmtVND(tl?.tienDienPhatSinh ?? 0);

    const tlWaterStart = tl?.chiSoNuocBanDau ?? bb.chiSoNuocBanDau ?? 0;
    const tlWaterEnd = tl?.chiSoNuocCuoi ?? tlWaterStart;
    const tlWaterUsed = Math.max(0, Number(tlWaterEnd) - Number(tlWaterStart));
    const tlWaterUnit = fmtVND(tl?.donGiaNuoc ?? hd.donGiaNuocThoaThuan ?? 15000);
    const tlWaterCost = fmtVND(tl?.tienNuocPhatSinh ?? 0);

    const tlOtherDed = fmtVND(tl?.phiKhauTruKhac ?? 0);
    const tlOtherReason = tl?.lyDoKhauTru || "Không phát sinh";
    const tlInitDeposit = fmtVND(tl?.tienDatCocBanDau ?? hd.tienDatCoc ?? 0);
    const tlRefund = fmtVND(tl?.tienCocHoanLai ?? 0);
    const tlExtraDue = Number(tl?.soTienSinhVienCanDongThem || 0);
    const tlBankInfo = (tl?.soTaiKhoanHoanCoc || hd.yeuCauTraPhong?.soTaiKhoanNhanCoc)
      ? `${tl?.tenNganHangHoanCoc || hd.yeuCauTraPhong?.tenNganHang || "Ngân hàng"} — STK: ${tl?.soTaiKhoanHoanCoc || hd.yeuCauTraPhong?.soTaiKhoanNhanCoc} (${tl?.tenChuTaiKhoanHoanCoc || hd.yeuCauTraPhong?.tenChuTaiKhoan || tenantName})`
      : "Thanh toán trực tiếp bằng tiền mặt / chuyển khoản theo thỏa thuận";

    const liquidationHtml = `
      <section class="tsv-print-doc ${mode === "all" ? "tsv-print-page-break" : ""}">
        ${headerHtml}
        <div style="text-align:center;margin-bottom:14px">
          <div style="font-size:14pt;font-weight:700;text-transform:uppercase">BIÊN BẢN THANH LÝ HỢP ĐỒNG &amp; BÀN GIAO TRẢ PHÒNG</div>
          <div style="font-size:10.5pt;font-style:italic">(Chấm dứt Hợp đồng thuê trọ số: ${esc(contractCode)} — Ngày lập: ${esc(tlDateStr)})</div>
        </div>

        <p style="margin:6px 0">Hôm nay, ${dateLine.toLowerCase()}, tại phòng trọ <strong>${esc(roomTitle)}</strong> (${esc(roomAddr)}), chúng tôi gồm:</p>
        <p style="margin:4px 0"><strong>BÊN CHO THUÊ (BÊN A):</strong> Ông/Bà <strong>${esc(landlordName)}</strong> — Điện thoại: <strong>${esc(landlordPhone)}</strong>.</p>
        <p style="margin:4px 0"><strong>BÊN THUÊ PHÒNG (BÊN B):</strong> Ông/Bà <strong>${esc(tenantName)}</strong> — Số CCCD: <strong>${esc(hd.soCCCD || "........................")}</strong> — Điện thoại: <strong>${esc(tenantPhone)}</strong>.</p>

        <p style="margin:8px 0 4px"><strong>1. Chốt chỉ số công tơ điện, nước cuối kỳ khi bàn giao trả phòng:</strong></p>
        <table>
          <thead>
            <tr>
              <th>Hạng mục</th>
              <th style="text-align:center">Chỉ số đầu</th>
              <th style="text-align:center">Chỉ số cuối</th>
              <th style="text-align:center">Sử dụng</th>
              <th style="text-align:right">Đơn giá</th>
              <th style="text-align:right">Thành tiền</th>
            </tr>
          </thead>
          <tbody>
            <tr>
              <td>Điện sinh hoạt (kWh)</td>
              <td style="text-align:center">${tlElecStart}</td>
              <td style="text-align:center"><strong>${tlElecEnd}</strong></td>
              <td style="text-align:center">${tlElecUsed} kWh</td>
              <td style="text-align:right">${esc(tlElecUnit)}</td>
              <td style="text-align:right"><strong>${esc(tlElecCost)}</strong></td>
            </tr>
            <tr>
              <td>Nước sinh hoạt (m³)</td>
              <td style="text-align:center">${tlWaterStart}</td>
              <td style="text-align:center"><strong>${tlWaterEnd}</strong></td>
              <td style="text-align:center">${tlWaterUsed} m³</td>
              <td style="text-align:right">${esc(tlWaterUnit)}</td>
              <td style="text-align:right"><strong>${esc(tlWaterCost)}</strong></td>
            </tr>
          </tbody>
        </table>

        <p style="margin:8px 0 4px"><strong>2. Đối soát tiền đặt cọc &amp; chi phí khấu trừ:</strong></p>
        <table>
          <tbody>
            <tr>
              <th style="width:38%">Tiền đặt cọc ban đầu của Bên B</th>
              <td><strong>${esc(tlInitDeposit)}</strong></td>
            </tr>
            <tr>
              <th>Khấu trừ sửa chữa / vệ sinh khác</th>
              <td><strong>${esc(tlOtherDed)}</strong> — Lý do: ${esc(tlOtherReason)}</td>
            </tr>
            <tr>
              <th>Số tiền đặt cọc Bên A hoàn trả lại cho Bên B</th>
              <td><strong style="font-size:12pt">${esc(tlRefund)}</strong>${tlExtraDue > 0 ? ` <em>(Bên B cần thanh toán bổ sung thêm: ${esc(fmtVND(tlExtraDue))})</em>` : ""}</td>
            </tr>
            <tr>
              <th>Phương thức hoàn trả tiền cọc</th>
              <td>${esc(tlBankInfo)}</td>
            </tr>
          </tbody>
        </table>

        <p style="margin:6px 0"><strong>3. Xác nhận bàn giao tài sản &amp; chấm dứt hợp đồng:</strong><br>
        ${esc(tl?.ghiChuThanhLy || "Hai bên đã kiểm tra thực tế hiện trạng phòng trọ, trang thiết bị, hoàn tất bàn giao chìa khóa và thanh toán đầy đủ mọi nghĩa vụ tài chính.")}<br>
        Kể từ thời điểm ký biên bản này, Hợp đồng thuê phòng số <strong>${esc(contractCode)}</strong> chính thức chấm dứt hiệu lực, không bên nào còn khiếu nại gì thêm.</p>

        <div class="tsv-print-sign-grid">
          <div class="tsv-print-sign-box">
            <div style="font-weight:700">ĐẠI DIỆN BÊN CHO THUÊ (BÊN A)</div>
            <div style="font-size:10.5pt;font-style:italic">(Ký và ghi rõ họ tên)</div>
            <div class="tsv-print-sign-space"></div>
            <div>${esc(landlordName)}</div>
          </div>
          <div class="tsv-print-sign-box">
            <div style="font-weight:700">ĐẠI DIỆN BÊN THUÊ (BÊN B)</div>
            <div style="font-size:10.5pt;font-style:italic">(Ký và ghi rõ họ tên)</div>
            <div class="tsv-print-sign-space"></div>
            <div>${esc(tenantName)}</div>
          </div>
        </div>
      </section>`;

    if (mode === "ct01") container.innerHTML = ct01Html;
    else if (mode === "contract") container.innerHTML = contractHtml;
    else if (mode === "handover") container.innerHTML = handoverHtml;
    else if (mode === "liquidation") container.innerHTML = liquidationHtml;
    else container.innerHTML = ct01Html + contractHtml + handoverHtml + ((hd.trangThai === "DaChamDut" || tl) ? liquidationHtml : "");

    document.body.classList.add("tsv-printing-mode");
    const cleanup = () => {
      document.body.classList.remove("tsv-printing-mode");
      window.removeEventListener("afterprint", cleanup);
    };
    window.addEventListener("afterprint", cleanup);
    setTimeout(() => {
      window.print();
      setTimeout(cleanup, 600);
    }, 80);
  }

  /* ---------- Init ---------- */
  async function init() {
    $$("[data-site-header]").forEach(renderHeader);
    $$("[data-site-footer]").forEach(renderFooter);
    $$("[data-sidebar]").forEach(renderSidebar);
    $$("[data-topbar]").forEach(renderTopbar);
    updateCounters();
    refreshIcons();

    // Kết nối thanh tìm kiếm nhanh trên Topbar
    $$(".topbar__search input").forEach((inp) => {
      inp.addEventListener("keydown", (e) => {
        if (e.key === "Enter") {
          const q = inp.value.trim();
          if (!q) return;
          const role = window.TSV_API?.getUserRole?.();
          if (role === "ChuTro") {
            window.location.href = `landlord-rooms.html?q=${encodeURIComponent(q)}`;
          } else if (role === "QuanTri") {
            window.location.href = `admin-moderation.html?q=${encodeURIComponent(q)}`;
          } else {
            window.location.href = `rooms.html?q=${encodeURIComponent(q)}`;
          }
        }
      });
    });

    // Tự động đồng bộ danh sách phòng yêu thích từ CSDL khi người dùng đăng nhập
    if (window.TSV_API && TSV_API.isAuthenticated()) {
      try {
        const res = await TSV_API.PhongTro.getYeuThichIds();
        const ids = Array.isArray(res) ? res : (res?.duLieu || res?.DuLieu || []);
        if (Array.isArray(ids)) {
          write(getFavKey(), ids);
          updateCounters();
          $$("[data-fav]").forEach((b) => {
            const has = ids.includes(b.dataset.fav);
            b.setAttribute("aria-pressed", has);
            if (b.dataset.tooltip) b.dataset.tooltip = has ? "Bỏ lưu" : "Lưu yêu thích";
          });
        }
      } catch (e) {
        console.warn("Lỗi tải ID phòng yêu thích từ server:", e);
      }
    }

    // Hợp nhất danh sách so sánh từ phiên khách (nếu có) vào tài khoản sinh viên vừa đăng nhập
    if (window.TSV_API && TSV_API.isAuthenticated()) {
      const curUser = TSV_API.getUser();
      if (curUser && curUser.vaiTro === "SinhVien") {
        try {
          const guestList = read("tsv_compare_guest");
          if (guestList && guestList.length > 0) {
            const userKey = `tsv_compare_${curUser.id}`;
            const userList = read(userKey);
            const merged = Array.from(new Set([...userList, ...guestList])).slice(0, MAX_COMPARE);
            write(userKey, merged);
            localStorage.removeItem("tsv_compare_guest");
          }
        } catch { }
      }
      updateCounters();
    }
  }
  document.readyState === "loading" ? document.addEventListener("DOMContentLoaded", init) : init();

  window.TSV = {
    $, $$, ic, esc, fmtVND, fmtShort, fmtTag, fmtKm, fmtWard, timeAgo, minutesAgo, qs,
    parseLocalDate, toInputDate, fmtDateVN, addMonthsInputDate, normalizeHandoverChecklist, openContractTermsPrompt,
    room, school, landlord, img, badge, demoBadge, STATUS, renderAvatar: renderUserAvatar,
    mapRoomStatus, mapListingStatus, printContractDossier,
    normalizeRoom, store, roomCard, skeletonCard, toast, confirm: confirmDialog, validateForm, refreshIcons, updateCounters, openDrawer, closeDrawers, data: D
  };
})();
