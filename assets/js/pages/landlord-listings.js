(async function () {
      const { data: D, $, $$, ic, refreshIcons, badge, toast, confirm, timeAgo } = TSV;
      const esc = TSV.esc || ((s) => String(s ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c])));


      let listings = [];
      let activeStatus = "";
      let searchQuery = "";
      let currentExtendId = null;

      const tbody = $("#listings-table-body");
      const extendModal = $("#extend-dialog");

      // Load from Web API
      try {
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const res = await TSV_API.ChuTro.getTinDangs();
          const items = Array.isArray(res) ? res : (res?.danhSach || res?.duLieu || []);
          if (items && items.length) {
            listings = items.map(td => {
              const s = TSV.mapListingStatus(td.trangThai) || "stopped";
              const sPhong = td.trangThaiPhong ? TSV.mapRoomStatus(td.trangThaiPhong) : "available";

              return {
                id: td.id,
                roomId: td.phongTroId,
                maPhong: td.maPhong || "",
                title: td.tieuDePhong || "Tin phòng trọ",
                ward: td.tenPhuong || td.diaChiPhong || "",
                area: td.dienTich || 0,
                price: td.giaThue || 0,
                image: td.hinhAnhChinh || 1,
                status: s,
                statusPhong: sPhong,
                views: td.luotXem || 0,
                postedDays: td.ngayDang || td.ngayDuyet ? new Date(td.ngayDang || td.ngayDuyet).getTime() : Date.now(),
                expiresInDays: td.soNgayConLai || 30,
                daDuocDuyet: Boolean(td.daDuocDuyet),
                lyDoTuChoi: td.lyDoTuChoi || "",
                ghiChuHuongDanSuaDoi: td.ghiChuHuongDanSuaDoi || ""
              };
            });
          }
        }
      } catch (err) {
        console.warn("Lỗi tải tin đăng từ API:", err);
      }

      // Check URL query parameters (e.g. ?id=...)
      try {
        const urlParams = new URLSearchParams(window.location.search);
        const queryId = urlParams.get("id");
        if (queryId) {
          const match = listings.find(x => x.id === queryId || x.roomId === queryId);
          if (match) {
            searchQuery = match.id;
            const searchInput = $("#listing-search");
            if (searchInput) searchInput.value = match.id;
          }
        }
      } catch (e) {
        console.warn("Lỗi đọc tham số URL:", e);
      }

      function updateCounts() {
        $("#count-all-listings").textContent = listings.length;
        $("#count-active").textContent = listings.filter(l => l.status === "active").length;
        $("#count-pending").textContent = listings.filter(l => l.status === "pending").length;
        $("#count-expired").textContent = listings.filter(l => l.status === "expired").length;
        $("#count-stopped").textContent = listings.filter(l => l.status === "stopped").length;
        if ($("#count-rejected")) $("#count-rejected").textContent = listings.filter(l => l.status === "rejected").length;
      }

      function filterListings() {
        return listings.filter(l => {
          if (activeStatus && l.status !== activeStatus) return false;
          if (searchQuery) {
            const q = searchQuery.toLowerCase();
            const hit = l.id.toLowerCase().includes(q) ||
                        (l.maPhong && l.maPhong.toLowerCase().includes(q)) ||
                        (l.roomId && l.roomId.toLowerCase().includes(q)) ||
                        (l.title && l.title.toLowerCase().includes(q));
            if (!hit) return false;
          }
          return true;
        });
      }

      function renderListings() {
        const list = filterListings();
        $("#listing-summary-text").textContent = `Hiển thị ${list.length} trong số ${listings.length} tin`;

        if (list.length === 0) {
          tbody.innerHTML = `
            <tr>
              <td colspan="7" style="text-align:center;padding:var(--s-8)">
                <div class="state">
                  <div class="state__icon"><i data-lucide="megaphone-off"></i></div>
                  <h3>Không tìm thấy tin đăng</h3>
                  <p>Không có tin nào thuộc nhóm trạng thái này.</p>
                </div>
              </td>
            </tr>
          `;
          refreshIcons();
          return;
        }

        tbody.innerHTML = list.map(l => {
          let expHtml = '<span class="t-muted">Không áp dụng</span>';
          if (l.status === "active") {
            expHtml = l.expiresInDays <= 5 
              ? `<span class="t-error t-strong"><i data-lucide="hourglass" class="i-sm"></i>Còn ${l.expiresInDays} ngày</span>`
              : `<span>Còn ${l.expiresInDays} ngày</span>`;
          } else if (l.status === "expired") {
            expHtml = `<span class="badge badge-expired">Đã hết hạn</span>`;
          } else if (l.status === "pending") {
            expHtml = `<span class="t-muted"><i data-lucide="clock" class="i-xs"></i> Chờ duyệt</span>`;
          } else if (l.status === "rejected") {
            expHtml = `<span class="badge badge-rejected">Bị từ chối</span>`;
          }

          let rejectBox = "";
          if (l.status === "rejected" && (l.lyDoTuChoi || l.ghiChuHuongDanSuaDoi)) {
            rejectBox = `
              <div class="p-2 mt-2" style="background:#FEF2F2;border:1px solid #FECACA;border-radius:var(--r-sm);font-size:12px;color:#991B1B">
                <div class="row" style="gap:4px;align-items:flex-start">
                  <i data-lucide="circle-x" class="i-xs" style="flex-shrink:0;margin-top:2px"></i>
                  <div><strong>Lý do từ chối:</strong> ${l.lyDoTuChoi || "Không đạt tiêu chuẩn kiểm duyệt"}</div>
                </div>
                ${l.ghiChuHuongDanSuaDoi ? `<div class="mt-1" style="color:#7F1D1D;font-style:italic"><strong>Hướng dẫn sửa:</strong> ${l.ghiChuHuongDanSuaDoi}</div>` : ""}
              </div>
            `;
          }

          let actionsHtml = "";
          if (l.status === "active") {
            actionsHtml = `
              <button type="button" class="btn btn-secondary btn-sm" data-extend-id="${l.id}" title="Gia hạn thời gian hiển thị">
                <i data-lucide="calendar-plus"></i>Gia hạn
              </button>
              <button type="button" class="btn btn-ghost btn-sm" data-toggle-stop="${l.id}" title="Tạm ẩn tin đăng">
                <i data-lucide="pause"></i>Tạm dừng
              </button>
            `;
          } else if (l.status === "expired") {
            actionsHtml = `
              <button type="button" class="btn btn-accent btn-sm" data-extend-id="${l.id}" title="Gia hạn lại để tiếp tục hiển thị">
                <i data-lucide="calendar-plus"></i>Gia hạn lại
              </button>
              <a href="landlord-room-form.html?id=${encodeURIComponent(l.roomId)}" class="btn btn-ghost btn-sm" title="Sửa thông tin phòng">
                <i data-lucide="file-pen"></i>Sửa phòng
              </a>
            `;
          } else if (l.status === "pending") {
            actionsHtml = `
              <a href="landlord-room-form.html?id=${encodeURIComponent(l.roomId)}" class="btn btn-secondary btn-sm" title="Chỉnh sửa thông tin phòng đang chờ duyệt">
                <i data-lucide="file-pen"></i>Sửa phòng
              </a>
              <button type="button" class="btn btn-ghost btn-sm" data-cancel-pending="${l.id}" title="Hủy gửi duyệt và đưa về Tạm ngừng">
                <i data-lucide="x"></i>Hủy duyệt
              </button>
            `;
          } else if (l.status === "rejected") {
            actionsHtml = `
              <a href="landlord-room-form.html?id=${encodeURIComponent(l.roomId)}" class="btn btn-primary btn-sm" title="Xem lý do và chỉnh sửa thông tin phòng để gửi duyệt lại">
                <i data-lucide="file-pen-line"></i>Sửa &amp; Duyệt lại
              </a>
              <button type="button" class="btn btn-secondary btn-sm" data-resubmit-id="${l.id}" title="Gửi duyệt lại nguyên trạng vào hàng đợi kiểm duyệt">
                <i data-lucide="send"></i>Gửi duyệt lại
              </button>
            `;
          } else if (l.status === "stopped") {
            if (l.daDuocDuyet) {
              actionsHtml = `
                <button type="button" class="btn btn-secondary btn-sm" data-extend-id="${l.id}" title="Gia hạn thời gian hiển thị">
                  <i data-lucide="calendar-plus"></i>Gia hạn
                </button>
                <button type="button" class="btn btn-ghost btn-sm" data-toggle-stop="${l.id}" title="Kích hoạt hiển thị lại">
                  <i data-lucide="play"></i>Bật lại
                </button>
              `;
            } else {
              actionsHtml = `
                <a href="landlord-room-form.html?id=${encodeURIComponent(l.roomId)}" class="btn btn-secondary btn-sm" title="Chỉnh sửa thông tin phòng">
                  <i data-lucide="file-pen"></i>Sửa phòng
                </a>
                <button type="button" class="btn btn-primary btn-sm" data-resubmit-id="${l.id}" title="Gửi tin vào hàng đợi kiểm duyệt của Quản trị viên">
                  <i data-lucide="send"></i>Gửi duyệt
                </button>
              `;
            }
          }

          const shortTinId = l.id.length > 8 ? `#T-${l.id.substring(0, 6).toUpperCase()}` : l.id;
          const displayRoom = l.maPhong ? `Phòng ${l.maPhong}` : (l.roomId.length > 8 ? `Phòng #${l.roomId.substring(0, 6).toUpperCase()}` : l.roomId);

          return `
            <tr>
              <td data-label="Mã & Tiêu đề">
                <div class="row" style="gap:8px;align-items:flex-start">
                  <code class="code" style="font-size:11px;padding:2px 6px;white-space:nowrap" title="Mã tin CSDL: ${esc(l.id)}">${esc(shortTinId)}</code>
                  <div style="flex:1;min-width:0">
                    <strong class="t-truncate" style="display:block;max-width:260px">
                      <a href="room-detail.html?id=${encodeURIComponent(l.roomId)}" title="${esc(l.title)}">${esc(l.title)}</a>
                    </strong>
                    <span class="t-xs t-muted">${l.ward ? `P. ${esc(l.ward)} · ` : ""}${l.area} m²</span>
                    ${rejectBox}
                  </div>
                </div>
              </td>
              <td data-label="Phòng liên kết">
                <strong style="color:var(--c-text);display:block;font-size:13px">${esc(displayRoom)}</strong>
                <span class="t-xs t-muted" style="display:block;margin-top:2px">${badge(l.statusPhong || "available")}</span>
              </td>
              <td data-label="Trạng thái tin">${badge(l.status)}</td>
              <td data-label="Ngày đăng" class="t-xs t-muted">${timeAgo(l.postedDays)}</td>
              <td data-label="Thời hạn">${expHtml}</td>
              <td data-label="Lượt xem" class="t-num"><strong>${l.views || 0}</strong></td>
              <td data-label="Thao tác" class="cell-actions" style="text-align:right">
                <div class="row" style="justify-content:flex-end;gap:6px">
                  ${actionsHtml}
                </div>
              </td>
            </tr>
          `;
        }).join("");

        // Attach events
        $$("[data-extend-id]").forEach(btn => {
          btn.onclick = () => {
            currentExtendId = btn.dataset.extendId;
            const l = listings.find(x => x.id === currentExtendId);
            $("#extend-listing-title").textContent = `Tin ${l.id} (Phòng ${l.roomId})`;
            extendModal.showModal();
          };
        });

        $$("[data-toggle-stop]").forEach(btn => {
          btn.onclick = async () => {
            const id = btn.dataset.toggleStop;
            const l = listings.find(x => x.id === id);
            const willStop = l.status === "active";
            const ok = await confirm({
              title: willStop ? "Tạm ngừng hiển thị tin?" : "Kích hoạt hiển thị lại tin?",
              message: willStop 
                ? "Tin đăng sẽ tạm thời không xuất hiện trên kết quả tìm kiếm cho đến khi bạn bật lại."
                : "Tin đăng sẽ tiếp tục xuất hiện công khai trên trang web.",
              confirmText: willStop ? "Tạm dừng" : "Kích hoạt",
              cancelText: "Hủy",
              tone: willStop ? "accent" : "sage"
            });
            if (ok) {
              try {
                if (window.TSV_API && TSV_API.isAuthenticated()) {
                  // TrangThaiTinDang: DangHienThi = 2, TamDung = 5
                  const res = await TSV_API.ChuTro.doiTrangThaiTin(id, willStop ? 5 : 2);
                  if (res && res.thanhCong === false) {
                    toast({ type: "error", title: "Không thể đổi trạng thái", msg: res.thongBao || "Thao tác không thành công." });
                    return;
                  }
                }
                l.status = willStop ? "stopped" : "active";
                updateCounts();
                renderListings();
                toast({ type: "success", title: "Cập nhật trạng thái tin thành công!" });
              } catch (err) {
                console.warn("API doiTrangThaiTin error:", err);
                toast({ type: "error", title: "Không thể đổi trạng thái", msg: err.message || "Lỗi cập nhật trạng thái tin đăng." });
              }
            }
          };
        });

        // Gửi duyệt / Gửi duyệt lại
        $$("[data-resubmit-id]").forEach(btn => {
          btn.onclick = async () => {
            const id = btn.dataset.resubmitId;
            const l = listings.find(x => x.id === id);
            const ok = await confirm({
              title: "Gửi tin đăng vào hàng đợi kiểm duyệt?",
              message: "Tin đăng sẽ được chuyển đến Quản trị viên để kiểm duyệt lại trước khi xuất bản công khai.",
              confirmText: "Gửi duyệt ngay",
              cancelText: "Hủy",
              tone: "primary"
            });
            if (ok) {
              try {
                if (window.TSV_API && TSV_API.isAuthenticated()) {
                  const res = await TSV_API.ChuTro.doiTrangThaiTin(id, 1); // 1 = ChoDuyet
                  if (res && res.thanhCong === false) {
                    toast({ type: "error", title: "Không thể gửi duyệt", msg: res.thongBao });
                    return;
                  }
                }
                l.status = "pending";
                l.lyDoTuChoi = null;
                l.ghiChuHuongDanSuaDoi = null;
                updateCounts();
                renderListings();
                toast({ type: "success", title: "Đã gửi duyệt thành công!", msg: "Tin đăng đã được đưa vào hàng đợi kiểm duyệt của Quản trị viên." });
              } catch (err) {
                toast({ type: "error", title: "Lỗi gửi duyệt", msg: err.message });
              }
            }
          };
        });

        // Hủy yêu cầu duyệt (rút tin về tạm ngừng)
        $$("[data-cancel-pending]").forEach(btn => {
          btn.onclick = async () => {
            const id = btn.dataset.cancelPending;
            const l = listings.find(x => x.id === id);
            const ok = await confirm({
              title: "Rút yêu cầu kiểm duyệt?",
              message: "Tin đăng sẽ được rút khỏi hàng đợi kiểm duyệt và chuyển về trạng thái Tạm ngừng.",
              confirmText: "Rút tin",
              cancelText: "Để lại",
              tone: "accent"
            });
            if (ok) {
              try {
                if (window.TSV_API && TSV_API.isAuthenticated()) {
                  await TSV_API.ChuTro.doiTrangThaiTin(id, 5); // 5 = TamDung
                }
                l.status = "stopped";
                updateCounts();
                renderListings();
                toast({ type: "info", title: "Đã rút tin", msg: "Tin đăng đã chuyển sang Tạm ngừng." });
              } catch (err) {
                toast({ type: "error", title: "Lỗi rút tin", msg: err.message });
              }
            }
          };
        });

        refreshIcons();
      }

      $("#extend-form").onsubmit = async (e) => {
        e.preventDefault();
        const days = +$("#sel-extend-days").value;
        const l = listings.find(x => x.id === currentExtendId);
        if (l) {
          try {
            if (window.TSV_API && TSV_API.isAuthenticated()) {
              await TSV_API.ChuTro.giaHanTin(currentExtendId, days);
            }
          } catch (err) {
            console.warn("API giaHanTin error:", err);
          }
          l.status = "active";
          l.expiresInDays = (l.expiresInDays > 0 ? l.expiresInDays : 0) + days;
          extendModal.close();
          updateCounts();
          renderListings();
          toast({ type: "success", title: "Đã gia hạn thành công!", msg: `Tin ${l.id} đã được cộng thêm ${days} ngày hiển thị.` });
        }
      };

      // Tabs
      $("#listing-status-tabs").addEventListener("click", e => {
        const btn = e.target.closest("button");
        if (btn) {
          $$("#listing-status-tabs button").forEach(b => {
            b.classList.remove("is-active");
            b.setAttribute("aria-selected", "false");
          });
          btn.classList.add("is-active");
          btn.setAttribute("aria-selected", "true");
          activeStatus = btn.dataset.status;
          renderListings();
        }
      });

      $("#listing-search").oninput = (e) => {
        searchQuery = e.target.value.trim().toLowerCase();
        renderListings();
      };

      updateCounts();
      renderListings();
    })();