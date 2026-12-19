(async function () {
      const { data: D, $, $$, ic, esc, img, refreshIcons, fmtShort, badge, minutesAgo, toast, confirm } = TSV;

      let inquiries = [];
      let activeFilter = "";

      // TrangThaiLienHe enum C#: Moi = 1, DangXuLy = 2, DaPhanHoi = 3, DaDong = 4
      function mapInquiryStatusToUi(rawStatus, chuTroConfirmed) {
        const st = String(rawStatus ?? "").toLowerCase();
        let s = "new";
        if (st.includes("dadong") || st.includes("dong") || st === "4") s = "closed";
        else if (st.includes("daphanhoi") || st === "3") s = "replied";
        else if (st.includes("dangxuly") || st === "2") s = "processing";
        else s = "new";

        if (chuTroConfirmed && s !== "closed") s = "replied";
        return s;
      }

      function mapUiStatusToEnum(uiStatus) {
        if (uiStatus === "processing") return 2;
        if (uiStatus === "replied") return 3;
        if (uiStatus === "closed") return 4;
        return 1; // Moi
      }

      // Load from Web API
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const res = await TSV_API.ChuTro.getYeuCauLienHe();
          const items = Array.isArray(res) ? res : (res?.danhSach || res?.duLieu || []);
          if (items && items.length) {
            inquiries = items.map(item => {
              const name = item.hoTenNguoiLienHe || item.hoTenNguoiGui || "Khách thuê";
              const isConfirmed = Boolean(item.chuTroDaXacNhanLich || String(item.trangThai ?? "").toLowerCase().includes("daphanhoi") || item.trangThai === 3);
              const s = mapInquiryStatusToUi(item.trangThai, isConfirmed);

              return {
                id: item.id,
                name: name,
                phone: item.soDienThoai || "",
                email: item.email || "",
                time: item.khungGioHen || item.khungGioLienHe || "Linh hoạt",
                ngayDuKienDonVao: item.ngayDuKienDonVao || null,
                roomId: item.phongTroId,
                roomTitle: item.tieuDePhong || item.phongTroId,
                roomImg: item.hinhAnhPhong || null,
                status: s,
                chuTroDaXacNhanLich: isConfirmed,
                sinhVienDaXacNhanLich: Boolean(item.sinhVienDaXacNhanLich),
                thoiGianHenChinhThuc: item.thoiGianHenChinhThuc,
                ghiChuNoiBo: item.ghiChuNoiBoChuTro || "",
                sentAt: item.ngayGui || null,
                initials: name.substring(0, 2).toUpperCase(),
                msg: item.loiNhan || item.ghiChu || "Chưa có lời nhắn kèm theo."
              };
            });
          }
        }
      } catch (err) {
        console.warn("Lỗi tải yêu cầu liên hệ từ API:", err);
      }

      let selectedId = inquiries[0]?.id || null;

      // Check if URL has ?id=
      const urlParams = new URLSearchParams(window.location.search);
      if (urlParams.get("id")) selectedId = urlParams.get("id");

      const listContainer = $("#inbox-list");
      const detailContainer = $("#inbox-detail");
      const tabs = $("#inquiry-status-tabs");

      function updateCounts() {
        const newCount = inquiries.filter(i => i.status === "new").length;
        const closedCount = inquiries.filter(i => i.status === "closed").length;
        $("#count-all-inq").textContent = inquiries.length;
        $("#count-new-inq").textContent = newCount;
        $("#count-proc-inq").textContent = inquiries.filter(i => i.status === "processing").length;
        $("#count-rep-inq").textContent = inquiries.filter(i => i.status === "replied").length;
        $("#count-cls-inq").textContent = closedCount;
        if ($("#head-new-inq-badge")) {
          $("#head-new-inq-badge").innerHTML = `<i data-lucide="sparkle"></i>${newCount} yêu cầu mới cần xử lý`;
          refreshIcons();
        }

        const btnClean = $("#btn-clean-closed");
        const countClean = $("#clean-closed-count");
        if (btnClean && countClean) {
          countClean.textContent = closedCount;
          if (closedCount > 0) {
            btnClean.style.display = "inline-flex";
          } else {
            btnClean.style.display = "none";
          }
        }
      }

      function filterInquiries() {
        if (!activeFilter) return inquiries;
        return inquiries.filter(i => i.status === activeFilter);
      }

      async function deleteInquiryById(id, name) {
        const ok = await confirm({
          title: "Xóa thông tin cuộc hẹn?",
          message: `Bạn có chắc chắn muốn xóa vĩnh viễn cuộc hẹn của "${name || "khách thuê"}" (Mã: ${id}) khỏi hệ thống?\n\nThao tác này giúp giải phóng dữ liệu trong CSDL để tối ưu bộ nhớ và không thể hoàn tác.`,
          confirmText: "Xóa vĩnh viễn",
          cancelText: "Hủy bỏ",
          tone: "danger"
        });
        if (!ok) return;

        try {
          if (window.TSV_API && TSV_API.isAuthenticated()) {
            await TSV_API.ChuTro.xoaYeuCauLienHe(id);
          }
        } catch (err) {
          console.warn("API xoaYeuCauLienHe error:", err);
        }

        inquiries = inquiries.filter(i => i.id !== id);
        const remaining = filterInquiries();
        selectedId = remaining[0]?.id || inquiries[0]?.id || null;

        updateCounts();
        renderInbox();
        toast({
          type: "success",
          title: "Đã xóa thông tin cuộc hẹn!",
          msg: "Dữ liệu cuộc hẹn đã được xóa khỏi hệ thống để tối ưu bộ nhớ."
        });
      }

      function renderInbox() {
        const list = filterInquiries();

        if (list.length === 0) {
          listContainer.innerHTML = `
            <div class="p-6 text-center state">
              <div class="state__icon"><i data-lucide="inbox"></i></div>
              <h3>Hộp thư trống</h3>
              <p>Không có yêu cầu nào thuộc trạng thái này.</p>
            </div>
          `;
          detailContainer.innerHTML = `<div class="p-6 text-center t-muted">Chọn một yêu cầu để xem chi tiết</div>`;
          refreshIcons();
          return;
        }

        // Render list pane
        listContainer.innerHTML = list.map(inq => {
          const isSelected = inq.id === selectedId;
          const isReturnReq = String(inq.id || "").startsWith("YCTP-") || String(inq.msg || "").includes("[YÊU CẦU TRẢ PHÒNG");
          const isConfirmed = inq.chuTroDaXacNhanLich || inq.status === "replied";
          return `
            <button type="button" class="inbox__item ${inq.status === "new" ? "is-new" : ""}" data-inq-id="${inq.id}" aria-selected="${isSelected}">
              <span class="avatar avatar-sm is-accent">${inq.initials}</span>
              <div class="grow" style="min-width:0">
                <div class="row-between mb-1">
                  <strong>${esc(inq.name)}</strong>
                  <span class="t-xs t-muted">${minutesAgo(inq.sentAt)}</span>
                </div>
                <div class="t-xs t-strong t-truncate mb-1">${esc(inq.roomTitle || inq.roomId)}</div>
                <div class="t-xs t-muted t-truncate">${esc(inq.msg)}</div>
                <div class="mt-2 row-between">
                  <span class="t-xs t-muted"><i data-lucide="clock" class="i-sm"></i>${esc(inq.time)}</span>
                  <div class="row" style="gap:6px;align-items:center">
                    ${isReturnReq && inq.status !== "closed" ? `
                      <span class="badge badge-pending"><i data-lucide="door-open" class="i-sm"></i>Báo trả phòng</span>
                    ` : (isConfirmed ? `
                      <span class="badge badge-available"><i data-lucide="check-circle" class="i-sm"></i>Đã xác nhận</span>
                    ` : badge(inq.status))}
                    ${inq.status === "closed" ? `
                      <span class="btn-quick-del t-error" data-quick-del-id="${inq.id}" title="Xóa để tối ưu bộ nhớ" style="cursor:pointer;display:inline-flex;align-items:center;padding:2px">
                        <i data-lucide="trash-2" style="width:14px;height:14px"></i>
                      </span>
                    ` : ""}
                  </div>
                </div>
              </div>
            </button>
          `;
        }).join("");

        // Attach click on items
        $$("[data-inq-id]").forEach(btn => {
          btn.onclick = () => {
            selectedId = btn.dataset.inqId;
            $("#inbox-container").classList.add("show-detail");
            renderInbox();
          };
        });

        // Attach quick delete click
        $$(".btn-quick-del").forEach(btn => {
          btn.onclick = (e) => {
            e.stopPropagation();
            const id = btn.dataset.quickDelId;
            const target = inquiries.find(i => i.id === id);
            deleteInquiryById(id, target?.name);
          };
        });

        // Render reading pane
        const activeInq = inquiries.find(i => i.id === selectedId) || list[0];
        if (activeInq) {
          selectedId = activeInq.id;
          const isReturnReq = String(activeInq.id || "").startsWith("YCTP-") || String(activeInq.msg || "").includes("[YÊU CẦU TRẢ PHÒNG");
          const isConfirmed = activeInq.chuTroDaXacNhanLich || activeInq.status === "replied";

          detailContainer.innerHTML = `
            <div class="row-between mb-4 pb-3" style="border-bottom:1px solid var(--c-border)">
              <div class="row" style="gap:12px">
                <button type="button" class="btn btn-ghost btn-icon hide-desktop" id="btn-back-inbox" aria-label="Quay lại danh sách"><i data-lucide="arrow-left"></i></button>
                <span class="avatar avatar-lg is-accent">${activeInq.initials}</span>
                <div>
                  <h2 class="h3 mb-1">${esc(activeInq.name)}</h2>
                  <span class="t-xs t-muted">${isReturnReq ? "Thông báo trả phòng mã:" : "Yêu cầu liên hệ mã:"} <code class="code">${esc(activeInq.id)}</code></span>
                </div>
              </div>
              <div class="row" style="gap:8px">
                <label class="sr-only" for="sel-inq-status">Đổi trạng thái</label>
                <select class="select input-sm" id="sel-inq-status" style="width:auto">
                  <option value="new" ${activeInq.status === "new" ? "selected" : ""}>Mới nhận</option>
                  <option value="processing" ${activeInq.status === "processing" ? "selected" : ""}>Đang xử lý</option>
                  <option value="replied" ${activeInq.status === "replied" ? "selected" : ""}>${isReturnReq ? "Đã tiếp nhận" : "Đã xác nhận hẹn"}</option>
                  <option value="closed" ${activeInq.status === "closed" ? "selected" : ""}>Đã đóng</option>
                </select>
                <button type="button" class="btn btn-ghost btn-sm" id="btn-delete-inq-top" title="Xóa thông báo này để tối ưu bộ nhớ" style="color:var(--c-error)">
                  <i data-lucide="trash-2"></i><span class="hide-mobile">Xóa</span>
                </button>
              </div>
            </div>

            <!-- Banner for cancelled / closed appointments -->
            ${activeInq.status === "closed" ? `
              <div class="card p-3 mb-4" style="background:#FFF1F2;border:1px solid #FECDD3;border-radius:6px">
                <div class="row-between" style="flex-wrap:wrap;gap:10px">
                  <div class="row" style="gap:10px">
                    <i data-lucide="trash-2" style="color:var(--c-error);width:20px;height:20px;flex-shrink:0"></i>
                    <div>
                      <strong style="color:var(--c-error);display:block;font-size:13px">${isReturnReq ? "Yêu cầu trả phòng này đã hoàn tất thanh lý / đã đóng" : "Cuộc hẹn này đã ở trạng thái Đã đóng / Đã hủy"}</strong>
                      <span class="t-xs t-muted">Bạn có thể xóa vĩnh viễn thông báo này để giải phóng và tối ưu bộ nhớ hệ thống.</span>
                    </div>
                  </div>
                  <button type="button" class="btn btn-sm" id="btn-delete-inq-banner" style="background:var(--c-error);color:#fff;border:none">
                    <i data-lucide="trash-2"></i>Xóa để tối ưu bộ nhớ
                  </button>
                </div>
              </div>
            ` : ""}

            <!-- Appointment Confirmation OR Room Return Action Card -->
            ${activeInq.status !== "closed" ? (isReturnReq ? `
              <div class="card p-4 mb-4" style="background:#FFFBEB;border:1.5px solid #FCD34D;border-radius:8px">
                <div class="row-between" style="flex-wrap:wrap;gap:12px;align-items:center">
                  <div class="row" style="gap:12px;align-items:center">
                    <div style="background:#FEF3C7;color:#D97706;width:40px;height:40px;border-radius:8px;display:flex;align-items:center;justify-content:center;flex-shrink:0">
                      <i data-lucide="door-open" style="width:22px;height:22px"></i>
                    </div>
                    <div>
                      <strong style="font-size:14px;color:#92400E;display:block">Khách thuê gửi yêu cầu trả phòng &amp; thanh lý hợp đồng</strong>
                      <span class="t-xs" style="color:#78350F">Hãy kiểm tra hiện trạng phòng, chốt chỉ số công tơ điện nước cuối kỳ và hoàn trả tiền đặt cọc cho sinh viên.</span>
                    </div>
                  </div>
                  <a href="landlord-rooms.html?checkoutRoom=${encodeURIComponent(activeInq.roomId)}#contracts-section" class="btn btn-accent btn-sm">
                    <i data-lucide="receipt"></i>Mở biên bản thanh lý &amp; Trả phòng
                  </a>
                </div>
              </div>
            ` : (isConfirmed ? `
              <div class="card p-3 mb-4" style="background:#ECFDF5;border:1.5px solid #6EE7B7;border-radius:8px">
                <div class="row-between" style="flex-wrap:wrap;gap:12px;align-items:center">
                  <div class="row" style="gap:12px;align-items:center">
                    <div style="background:#D1FAE5;color:#059669;width:38px;height:38px;border-radius:8px;display:flex;align-items:center;justify-content:center;flex-shrink:0">
                      <i data-lucide="check-circle-2" style="width:22px;height:22px"></i>
                    </div>
                    <div>
                      <strong style="font-size:14px;color:#065F46;display:block">Chủ trọ đã xác nhận lịch hẹn xem phòng</strong>
                      <span class="t-xs t-muted">Đã đồng ý đón tiếp vào: <strong style="color:var(--c-text)">${esc(activeInq.thoiGianHenChinhThuc ? new Date(activeInq.thoiGianHenChinhThuc).toLocaleString("vi-VN") : activeInq.time)}</strong></span>
                      <div class="mt-1 t-xs" style="color:#065F46">
                        Sau khi gặp mặt và thỏa thuận trực tiếp, người thuê có thể tự tạo hồ sơ hợp đồng trên trang Sinh viên hoặc bạn bấm <strong>Khởi tạo hồ sơ hợp đồng</strong> bên dưới.
                      </div>
                    </div>
                  </div>
                  <div class="row" style="gap:8px;flex-wrap:wrap">
                    <button type="button" class="btn btn-primary btn-sm" data-create-contract-inq="1">
                      <i data-lucide="file-signature"></i>Khởi tạo hồ sơ hợp đồng
                    </button>
                    <button type="button" class="btn btn-secondary btn-sm" id="btn-unconfirm-appointment" style="color:var(--c-muted)" title="Chuyển lại về trạng thái Đang xử lý">
                      <i data-lucide="undo-2"></i>Hủy xác nhận
                    </button>
                  </div>
                </div>
              </div>
            ` : `
              <div class="card p-3 mb-4" style="background:#F0FDF4;border:1.5px solid #86EFAC;border-radius:8px">
                <div class="row-between" style="flex-wrap:wrap;gap:12px;align-items:center">
                  <div class="row" style="gap:12px;align-items:center">
                    <div style="background:#DCFCE7;color:#16A34A;width:38px;height:38px;border-radius:8px;display:flex;align-items:center;justify-content:center;flex-shrink:0">
                      <i data-lucide="calendar-check" style="width:22px;height:22px"></i>
                    </div>
                    <div>
                      <div class="row" style="gap:8px;align-items:center">
                        <strong style="font-size:14px;color:#15803D">Sinh viên hẹn xem phòng: ${esc(activeInq.time)}</strong>
                        <span class="badge badge-pending">Chờ bạn xác nhận</span>
                      </div>
                      <span class="t-xs t-muted">Bấm nút bên cạnh để xác nhận đón tiếp sinh viên xem phòng đúng khung giờ này.</span>
                    </div>
                  </div>
                  <button type="button" class="btn btn-sm" id="btn-confirm-appointment" style="background:#16A34A;color:#fff;font-weight:600;padding:8px 18px;border:none;border-radius:6px;box-shadow:0 2px 4px rgba(22,163,74,0.25);cursor:pointer">
                    <i data-lucide="check-circle-2"></i>Xác nhận lịch hẹn
                  </button>
                </div>
              </div>
            `)) : ""}

            <!-- Contact Details Box -->
            <div class="grid grid-3 mb-4" style="gap:12px">
              <div class="card card-inset p-3" style="padding:10px 14px">
                <span class="t-xs t-muted" style="display:block">Số điện thoại</span>
                <strong class="t-small">${esc(activeInq.phone || "Chưa cung cấp")}</strong>
              </div>
              <div class="card card-inset p-3" style="padding:10px 14px">
                <span class="t-xs t-muted" style="display:block">Địa chỉ Email</span>
                <strong class="t-small t-truncate" style="display:block">${esc(activeInq.email || "Chưa cung cấp")}</strong>
              </div>
              <div class="card card-inset p-3" style="padding:10px 14px">
                <span class="t-xs t-muted" style="display:block">${isReturnReq ? "Ngày dự kiến trả phòng" : "Khung giờ hẹn & Ngày dọn vào"}</span>
                <strong class="t-small">${esc(activeInq.time)}</strong>
                ${(!isReturnReq && activeInq.ngayDuKienDonVao) ? `<span class="t-xs t-muted" style="display:block;margin-top:2px">Dự kiến dọn vào: <strong>${TSV.fmtDateVN(activeInq.ngayDuKienDonVao)}</strong></span>` : ""}
              </div>
            </div>

            <!-- Selected Room Summary -->
            <div class="card card-flat mb-4 row p-3" style="padding:12px;gap:14px">
              <img src="${img(activeInq.roomImg || 1)}" alt="" style="width:80px;height:60px;object-fit:cover;border-radius:3px">
              <div class="grow" style="min-width:0">
                <span class="t-xs t-label">Phòng trọ</span>
                <strong class="t-small t-truncate" style="display:block">${esc(activeInq.roomTitle || activeInq.roomId)}</strong>
                <span class="t-xs t-muted">Mã phòng: <code class="code">${esc(activeInq.roomId)}</code></span>
              </div>
              <a href="room-detail.html?id=${encodeURIComponent(activeInq.roomId)}" class="btn btn-secondary btn-sm" target="_blank">
                <i data-lucide="external-link"></i>Xem phòng
              </a>
            </div>

            <!-- Letter / Note Paper Message -->
            <div class="mb-4">
              <label class="label mb-2" style="display:block"><i data-lucide="message-square" class="i-sm"></i>${isReturnReq ? "Nội dung yêu cầu trả phòng & thông tin nhận hoàn cọc:" : "Lời nhắn từ sinh viên:"}</label>
              <div class="message-paper">
                ${esc(activeInq.msg)}
              </div>
            </div>

            <!-- Actions Row -->
            <div class="row-wrap mb-4 pb-4" style="border-bottom:1px dashed var(--c-border);gap:10px;align-items:center">
              ${isReturnReq ? `
                ${activeInq.status !== "closed" ? `
                  <a href="landlord-rooms.html?checkoutRoom=${encodeURIComponent(activeInq.roomId)}#contracts-section" class="btn btn-accent">
                    <i data-lucide="receipt"></i>Kiểm tra công tơ &amp; Thanh lý trả phòng
                  </a>
                ` : ""}
              ` : (isConfirmed ? `
                <button type="button" class="btn btn-secondary" disabled style="background:#ECFDF5;color:#059669;border-color:#A7F3D0">
                  <i data-lucide="check-circle"></i>Đã xác nhận hẹn
                </button>
                <button type="button" class="btn btn-primary" data-create-contract-inq="1" style="background:var(--c-accent);border-color:var(--c-accent)">
                  <i data-lucide="file-signature"></i>Chốt thuê &amp; Khởi tạo hợp đồng
                </button>
              ` : `
                <button type="button" class="btn" id="btn-confirm-appointment-row" style="background:#16A34A;color:#fff;font-weight:600">
                  <i data-lucide="calendar-check"></i>Xác nhận lịch hẹn
                </button>
              `)}
              ${activeInq.phone ? `
                <div class="badge badge-neutral" style="font-size:13px;padding:6px 12px;gap:6px;border:1px solid var(--c-border)">
                  <i data-lucide="phone" class="i-xs"></i>
                  <span>SĐT sinh viên: <strong style="color:var(--c-text)">${esc(activeInq.phone)}</strong></span>
                </div>
              ` : ""}
              <button type="button" class="btn btn-ghost" id="btn-delete-inq-action" style="color:var(--c-error);margin-left:auto">
                <i data-lucide="trash-2"></i>Xóa cuộc hẹn này
              </button>
            </div>

            <!-- Landlord internal notes -->
            <div>
              <label class="label mb-2" for="txt-internal-notes"><i data-lucide="notebook-pen" class="i-sm"></i>Ghi chú nội bộ của chủ trọ <span class="opt">(chỉ bạn nhìn thấy)</span></label>
              <textarea class="textarea" id="txt-internal-notes" rows="3" placeholder="Ví dụ: Đã gặp trực tiếp lúc 15h, thống nhất thuê từ đầu tháng...">${esc(activeInq.ghiChuNoiBo || "")}</textarea>
              <div class="row-between mt-2">
                <span class="t-xs t-muted">Ghi chú giúp bạn theo dõi lịch sử tư vấn cho từng khách thuê.</span>
                <button type="button" class="btn btn-secondary btn-sm" id="btn-save-notes">Lưu ghi chú</button>
              </div>
            </div>
          `;

          // Handle change status select
          $("#sel-inq-status").onchange = async (e) => {
            const newSt = e.target.value;
            const statusCode = mapUiStatusToEnum(newSt);
            const shouldConfirm = newSt === "replied";
            try {
              if (window.TSV_API && TSV_API.isAuthenticated()) {
                await TSV_API.ChuTro.capNhatYeuCauLienHe(activeInq.id, {
                  trangThai: statusCode,
                  chuTroDaXacNhanLich: shouldConfirm,
                  ghiChuNoiBoChuTro: $("#txt-internal-notes")?.value || ""
                });
              }
            } catch (err) {
              console.error("API capNhatYeuCauLienHe error:", err);
              toast({ type: "error", title: "Lỗi cập nhật trạng thái!", msg: err.message || "Không thể cập nhật vào CSDL" });
              return;
            }
            activeInq.status = newSt;
            activeInq.chuTroDaXacNhanLich = shouldConfirm;
            updateCounts();
            renderInbox();
            toast({ type: "success", title: "Đã cập nhật trạng thái yêu cầu!" });
          };

          // Handle Confirm Appointment
          async function handleConfirmAppointment() {
            const ok = await confirm({
              title: "Xác nhận lịch hẹn xem phòng?",
              message: `Bạn đồng ý đón tiếp sinh viên "${activeInq.name}" vào khung giờ:\n\n📅 "${activeInq.time}"\n📍 Phòng: ${activeInq.roomTitle || activeInq.roomId}\n\nSau khi xác nhận và gặp mặt trực tiếp ngoài thực tế, hai bên có thể tiến hành tạo và ký hợp đồng thuê phòng.`,
              confirmText: "Xác nhận lịch hẹn",
              cancelText: "Xem lại",
              tone: "accent"
            });
            if (!ok) return;

            try {
              if (window.TSV_API && TSV_API.isAuthenticated()) {
                await TSV_API.ChuTro.capNhatYeuCauLienHe(activeInq.id, {
                  trangThai: 3, // DaPhanHoi
                  chuTroDaXacNhanLich: true,
                  ghiChuNoiBoChuTro: $("#txt-internal-notes")?.value || ""
                });
              }
            } catch (err) {
              console.error("API capNhatYeuCauLienHe error:", err);
              toast({ type: "error", title: "Lỗi lưu xác nhận!", msg: err.message || "Không thể lưu vào hệ thống." });
              return;
            }

            activeInq.status = "replied";
            activeInq.chuTroDaXacNhanLich = true;

            updateCounts();
            renderInbox();
            toast({
              type: "success",
              title: "Đã xác nhận lịch hẹn xem phòng!",
              msg: `Đã thông báo xác nhận lịch hẹn đến sinh viên ${activeInq.name}.`
            });
          }

          // Handle Unconfirm Appointment
          async function handleUnconfirmAppointment() {
            const ok = await confirm({
              title: "Hủy xác nhận lịch hẹn này?",
              message: `Bạn có muốn chuyển trạng thái cuộc hẹn của "${activeInq.name}" trở lại "Đang xử lý"?`,
              confirmText: "Hủy xác nhận",
              cancelText: "Giữ nguyên",
              tone: "danger"
            });
            if (!ok) return;

            try {
              if (window.TSV_API && TSV_API.isAuthenticated()) {
                await TSV_API.ChuTro.capNhatYeuCauLienHe(activeInq.id, {
                  trangThai: 2, // DangXuLy
                  chuTroDaXacNhanLich: false,
                  ghiChuNoiBoChuTro: $("#txt-internal-notes")?.value || ""
                });
              }
            } catch (err) {
              console.error("API capNhatYeuCauLienHe error:", err);
              toast({ type: "error", title: "Lỗi hủy xác nhận!", msg: err.message || "Không thể cập nhật." });
              return;
            }

            activeInq.status = "processing";
            activeInq.chuTroDaXacNhanLich = false;

            updateCounts();
            renderInbox();
            toast({
              type: "info",
              title: "Đã chuyển lại trạng thái Đang xử lý"
            });
          }

          if ($("#btn-confirm-appointment")) $("#btn-confirm-appointment").onclick = handleConfirmAppointment;
          if ($("#btn-confirm-appointment-row")) $("#btn-confirm-appointment-row").onclick = handleConfirmAppointment;
          if ($("#btn-unconfirm-appointment")) $("#btn-unconfirm-appointment").onclick = handleUnconfirmAppointment;

          $$("[data-create-contract-inq]").forEach(btn => {
            btn.onclick = async () => {
              const terms = await TSV.openContractTermsPrompt({
                title: `Khởi tạo hợp đồng thuê: ${activeInq.roomTitle || activeInq.roomId}`,
                subtitle: `Người thuê: ${activeInq.name} (${activeInq.phone}). Vui lòng kiểm tra ngày bắt đầu nhận phòng và thời hạn hợp đồng.`,
                defaultStartDate: activeInq.ngayDuKienDonVao || null,
                defaultMonths: 6,
                defaultPayDay: 5
              });
              if (!terms) return;

              try {
                if (window.TSV_API && TSV_API.isAuthenticated()) {
                  const res = await TSV_API.ChuTro.taoHopDong({
                    phongTroId: activeInq.roomId,
                    yeuCauLienHeId: activeInq.id,
                    ngayBatDau: terms.ngayBatDau,
                    ngayKetThuc: terms.ngayKetThuc,
                    thoiHanThang: terms.thoiHanThang,
                    ngayDongTienHangThang: terms.ngayDongTienHangThang,
                    danhSachThietBi: terms.danhSachThietBi
                  });
                  toast({
                    type: "success",
                    title: "Đã khởi tạo hồ sơ hợp đồng!",
                    msg: res?.thongBao || "Chờ người thuê hoàn tất 3 biểu mẫu trước khi bạn ký xác nhận."
                  });
                  setTimeout(() => {
                    window.location.href = "landlord-rooms.html#contracts-section";
                  }, 1200);
                }
              } catch (err) {
                toast({ type: "error", title: "Không thể khởi tạo hợp đồng", msg: err.message || "Vui lòng kiểm tra lại tài khoản của sinh viên." });
              }
            };
          });

          // Delete actions
          if ($("#btn-delete-inq-top")) {
            $("#btn-delete-inq-top").onclick = () => deleteInquiryById(activeInq.id, activeInq.name);
          }
          if ($("#btn-delete-inq-banner")) {
            $("#btn-delete-inq-banner").onclick = () => deleteInquiryById(activeInq.id, activeInq.name);
          }
          if ($("#btn-delete-inq-action")) {
            $("#btn-delete-inq-action").onclick = () => deleteInquiryById(activeInq.id, activeInq.name);
          }



          $("#btn-save-notes").onclick = async () => {
            const notes = $("#txt-internal-notes")?.value || "";
            try {
              if (window.TSV_API && TSV_API.isAuthenticated()) {
                const statusCode = mapUiStatusToEnum(activeInq.status);
                await TSV_API.ChuTro.capNhatYeuCauLienHe(activeInq.id, {
                  trangThai: statusCode,
                  chuTroDaXacNhanLich: activeInq.chuTroDaXacNhanLich,
                  ghiChuNoiBoChuTro: notes
                });
                activeInq.ghiChuNoiBo = notes;
              }
            } catch (err) {
              console.warn("API capNhatYeuCauLienHe error:", err);
              toast({ type: "error", title: "Lỗi lưu ghi chú", msg: err.message || "Không thể lưu ghi chú." });
              return;
            }
            toast({ type: "success", title: "Đã lưu ghi chú nội bộ vào hệ thống!" });
          };

          $("#btn-back-inbox")?.addEventListener("click", () => {
            $("#inbox-container").classList.remove("show-detail");
          });
        }

        refreshIcons();
      }

      // Batch Clean-up handler
      const btnClean = $("#btn-clean-closed");
      if (btnClean) {
        btnClean.onclick = async () => {
          const closedCount = inquiries.filter(i => i.status === "closed").length;
          if (closedCount === 0) {
            toast({ type: "info", title: "Không có cuộc hẹn nào đã đóng cần dọn dẹp." });
            return;
          }

          const ok = await confirm({
            title: "Dọn dẹp cuộc hẹn đã đóng / đã hủy?",
            message: `Bạn có chắc chắn muốn xóa TẤT CẢ ${closedCount} cuộc hẹn đã đóng / đã hủy?\n\nThao tác này sẽ giải phóng và dọn sạch dữ liệu cũ khỏi cơ sở dữ liệu để tối ưu bộ nhớ lưu trữ.`,
            confirmText: `Dọn dẹp ${closedCount} cuộc hẹn`,
            cancelText: "Hủy bỏ",
            tone: "danger"
          });
          if (!ok) return;

          try {
            if (window.TSV_API && TSV_API.isAuthenticated()) {
              await TSV_API.ChuTro.donDepYeuCauDaDong();
            }
          } catch (err) {
            console.warn("API donDepYeuCauDaDong error:", err);
          }

          inquiries = inquiries.filter(i => i.status !== "closed");
          const remaining = filterInquiries();
          selectedId = remaining[0]?.id || inquiries[0]?.id || null;

          updateCounts();
          renderInbox();
          toast({
            type: "success",
            title: `Đã dọn dẹp ${closedCount} cuộc hẹn đã đóng!`,
            msg: "Bộ nhớ cơ sở dữ liệu đã được tối ưu hóa thành công."
          });
        };
      }

      // Tabs
      tabs.addEventListener("click", e => {
        const btn = e.target.closest("button");
        if (btn) {
          $$("#inquiry-status-tabs button").forEach(b => {
            b.classList.remove("is-active");
            b.setAttribute("aria-selected", "false");
          });
          btn.classList.add("is-active");
          btn.setAttribute("aria-selected", "true");
          activeFilter = btn.dataset.status;
          renderInbox();
        }
      });

      updateCounts();
      renderInbox();
    })();