(async function () {
  const { data: D, $, $$, ic, refreshIcons, fmtShort, fmtVND, fmtDateVN, badge, toast, confirm, timeAgo, img, esc } = TSV;

  let pendingListings = [];
  let reports = [];
  let contracts = [];
  let activeListingId = null;
  let activeContractId = null;
  let activeContractDetail = null;

  // Handle tab switching
  const urlParams = new URLSearchParams(window.location.search);
  let currentTab = urlParams.get("tab") === "reports" ? "reports" : (urlParams.get("tab") === "contracts" ? "contracts" : "pending");
  const targetParamId = urlParams.get("id");

  const viewPending = $("#view-pending");
  const viewReports = $("#view-reports");
  const viewContracts = $("#view-contracts");
  const pListCont = $("#pending-list");
  const pInspectCont = $("#pending-inspect-pane");
  const contractsListCont = $("#contracts-list");
  const contractsInspectPane = $("#contracts-inspect-pane");
  const rBody = $("#reports-table-body");
  const rejectModal = $("#reject-dialog");
  const bcConfirmDialog = $("#blockchain-confirm-dialog");
  const selContractsFilter = $("#sel-contracts-filter");

  function updateCounts() {
    if ($("#count-pending-mod")) $("#count-pending-mod").textContent = pendingListings.length;
    if ($("#count-reports-mod")) $("#count-reports-mod").textContent = reports.length;
    if ($("#count-contracts-mod")) $("#count-contracts-mod").textContent = contracts.length;
  }

  async function loadDataFromApi() {
    if (typeof TSV_API !== "undefined") {
      try {
        const [pRes, rRes, cRes] = await Promise.all([
          TSV_API.Admin.getTinKiemDuyet({ trangThai: "ChoDuyet" }),
          TSV_API.Admin.getBaoCaoViPham(false),
          TSV_API.Admin.getHopDongBlockchain()
        ]);

        if (pRes && pRes.thanhCong && Array.isArray(pRes.duLieu)) {
          pendingListings = pRes.duLieu;
        }
        if (rRes && rRes.thanhCong && Array.isArray(rRes.duLieu)) {
          reports = rRes.duLieu;
        }
        if (cRes && cRes.thanhCong && Array.isArray(cRes.duLieu)) {
          contracts = cRes.duLieu;
        }
      } catch (err) {
        console.warn("Lỗi gọi API Kiểm duyệt:", err);
      }
    }

    // Dữ liệu lấy trực tiếp từ CSDL qua Web API, không dùng mock data giả
    if (!pendingListings) pendingListings = [];
    if (!reports) reports = [];
    if (!contracts) contracts = [];

    if (targetParamId) {
      activeListingId = targetParamId;
    } else {
      activeListingId = pendingListings[0]?.id || null;
    }

    if (!activeContractId && contracts.length > 0) {
      activeContractId = contracts[0].id;
    }

    updateCounts();
    switchTab(currentTab);
  }

  function switchTab(tab) {
    currentTab = tab;
    $$("#mod-tabs button").forEach(b => {
      const isAct = b.dataset.modTab === tab;
      b.classList.toggle("is-active", isAct);
      b.setAttribute("aria-selected", isAct ? "true" : "false");
    });

    if (tab === "pending") {
      viewPending.style.display = "grid";
      viewReports.style.display = "none";
      if (viewContracts) viewContracts.style.display = "none";
      renderPending();
    } else if (tab === "reports") {
      viewPending.style.display = "none";
      viewReports.style.display = "block";
      if (viewContracts) viewContracts.style.display = "none";
      renderReports();
    } else if (tab === "contracts") {
      viewPending.style.display = "none";
      viewReports.style.display = "none";
      if (viewContracts) viewContracts.style.display = "block";
      switchContractsSubView(currentContractsSubView);
    }
  }

  function renderPending() {
    if (pendingListings.length === 0) {
      pListCont.innerHTML = `<p class="t-muted p-4 text-center">Không còn tin nào chờ duyệt.</p>`;
      pInspectCont.innerHTML = `
            <div class="state">
              <div class="state__icon"><i data-lucide="check-check"></i></div>
              <h3>Đã hoàn tất kiểm duyệt</h3>
              <p>Toàn bộ tin đăng trong hàng đợi đã được xử lý xong.</p>
            </div>
          `;
      refreshIcons();
      return;
    }

    // Left queue list
    pListCont.innerHTML = pendingListings.map(l => {
      const isSel = l.id === activeListingId;
      return `
            <div class="card card-flat p-3 ${isSel ? 'border-primary' : ''}" style="padding:10px 12px;cursor:pointer;${isSel ? 'border-color:var(--c-primary);box-shadow:var(--sh-2)' : ''}" data-sel-pending="${l.id}">
              <div class="row-between mb-1">
                <code class="code">${l.id}</code>
                <span class="badge badge-pending">Chờ duyệt</span>
              </div>
              <strong class="t-small t-truncate" style="display:block">${l.tieuDePhong || l.id}</strong>
              <div class="t-xs t-muted mt-1 row-between">
                <span>Phòng: ${l.phongTroId || l.id} · P. ${l.tenPhuong || ''}</span>
                <span class="t-price">${fmtShort(l.giaThue || 0)}</span>
              </div>
            </div>
          `;
    }).join("");

    $$("[data-sel-pending]").forEach(b => {
      b.onclick = () => {
        activeListingId = b.dataset.selPending;
        renderPending();
      };
    });

    // Right inspection pane
    const activeItem = pendingListings.find(l => l.id === activeListingId) || pendingListings[0];
    if (activeItem) {
      activeListingId = activeItem.id;
      const imgs = (activeItem.danhSachHinhAnh && activeItem.danhSachHinhAnh.length > 0)
        ? activeItem.danhSachHinhAnh
        : [1, 2];

      pInspectCont.innerHTML = `
            <div class="row-between mb-4 pb-3" style="border-bottom:1px solid var(--c-border)">
              <div>
                <span class="eyebrow">Chi tiết tin đăng</span>
                <h2 class="h3 mb-1">${activeItem.tieuDePhong || activeItem.id}</h2>
                <span class="t-xs t-muted">Mã tin: <code class="code">${activeItem.id}</code> · Mã phòng: <code class="code">${activeItem.phongTroId}</code> · Phường: <strong>${activeItem.tenPhuong || '--'}</strong></span>
              </div>
              <div class="row">
                <button type="button" class="btn btn-secondary btn-sm" id="btn-reject-trigger" style="color:var(--c-error)">
                  <i data-lucide="circle-x"></i>Từ chối duyệt
                </button>
                <button type="button" class="btn btn-primary btn-sm" id="btn-approve-trigger">
                  <i data-lucide="check"></i>Phê duyệt tin này
                </button>
              </div>
            </div>

            <!-- Photos to inspect -->
            <label class="label mb-2" style="display:block">Hình ảnh thực tế cần kiểm tra (${imgs.length} ảnh)</label>
            <div class="mod-gallery mb-4">
              ${imgs.map(u => `
                <img src="${img(u)}" alt="Ảnh kiểm duyệt">
              `).join("")}
            </div>

            <!-- Key specs -->
            <div class="grid grid-4 mb-4" style="gap:12px">
              <div class="card card-inset p-3" style="padding:10px 14px">
                <span class="t-xs t-muted" style="display:block">Giá thuê</span>
                <strong class="t-price">${fmtVND(activeItem.giaThue || 0)} /th</strong>
              </div>
              <div class="card card-inset p-3" style="padding:10px 14px">
                <span class="t-xs t-muted" style="display:block">Diện tích</span>
                <strong>${activeItem.dienTich || '--'} m²</strong>
              </div>
              <div class="card card-inset p-3" style="padding:10px 14px">
                <span class="t-xs t-muted" style="display:block">Thời hạn đăng</span>
                <strong class="t-primary">${activeItem.soNgayHienThi || 30} ngày</strong>
              </div>
              <div class="card card-inset p-3" style="padding:10px 14px">
                <span class="t-xs t-muted" style="display:block">Chủ trọ đăng tin</span>
                <strong>${activeItem.hoTenChuTro || 'Chủ trọ'}</strong>
                <span class="t-xs t-muted" style="display:block">${activeItem.soDienThoaiChuTro || ''}</span>
              </div>
            </div>

            <!-- Description -->
            <div class="mb-4">
              <label class="label mb-1" style="display:block">Địa chỉ &amp; Tiện ích:</label>
              <div class="card card-inset p-3" style="padding:12px">
                <p class="t-body mb-2"><strong>Địa chỉ chi tiết:</strong> ${activeItem.diaChiChiTiet || 'Đang cập nhật'}</p>
                <div class="tags">
                  ${(activeItem.tienIch || []).map(ti => `<span class="tag"><i data-lucide="check" class="i-xs t-success"></i>${ti}</span>`).join("")}
                </div>
              </div>
            </div>

            <!-- Safety checklist -->
            <div class="card card-inset p-3" style="padding:12px">
              <label class="label mb-2" style="display:block"><i data-lucide="check-square" class="i-sm"></i>Danh mục kiểm tra tiêu chuẩn trước khi duyệt:</label>
              <ul class="checklist t-small">
                <li class="row"><i data-lucide="check" class="t-success i-sm"></i> Ảnh thật, không dính logo watermark lạ</li>
                <li class="row"><i data-lucide="check" class="t-success i-sm"></i> Giá thuê phù hợp với mức giá sàn khu vực (${fmtShort(activeItem.giaThue || 0)})</li>
                <li class="row"><i data-lucide="check" class="t-success i-sm"></i> Thông tin chủ trọ đã xác thực qua số điện thoại</li>
              </ul>
            </div>
          `;

      // Approve
      $("#btn-approve-trigger").onclick = async () => {
        const duration = activeItem.soNgayHienThi || 30;
        const ok = await confirm({
          title: "Xác nhận duyệt tin đăng này?",
          message: `Tin đăng sẽ lập tức được xuất bản công khai ra ngoài trang chủ và danh sách tìm kiếm cho sinh viên với thời hạn ${duration} ngày theo đề xuất của chủ trọ.`,
          confirmText: `Duyệt công khai (${duration} ngày)`,
          cancelText: "Hủy",
          tone: "sage"
        });
        if (ok) {
          try {
            if (typeof TSV_API !== "undefined") {
              await TSV_API.Admin.pheDuyetTin(activeItem.id, duration);
            }
            pendingListings = pendingListings.filter(x => x.id !== activeItem.id);
            activeListingId = pendingListings[0]?.id || null;
            updateCounts();
            renderPending();
            toast({ type: "success", title: "Đã phê duyệt tin thành công!", msg: `Tin ${activeItem.id} đã công khai (${duration} ngày).` });
          } catch (err) {
            toast({ type: "error", title: "Lỗi phê duyệt", msg: err.message });
          }
        }
      };

      // Reject
      $("#btn-reject-trigger").onclick = () => {
        $("#reject-listing-title").textContent = `Tin ${activeItem.id} (Phòng ${activeItem.phongTroId})`;
        rejectModal.showModal();
      };
    }

    refreshIcons();
  }

  // Handle Reject Form Submit
  $("#reject-form").onsubmit = async (e) => {
    e.preventDefault();
    const reason = $("#sel-reject-reason").value;
    const note = $("#ta-reject-note").value.trim();

    try {
      if (typeof TSV_API !== "undefined") {
        await TSV_API.Admin.tuChoiTin(activeListingId, {
          lyDoTuChoi: reason,
          ghiChuHuongDanSuaDoi: note
        });
      }
      pendingListings = pendingListings.filter(x => x.id !== activeListingId);
      activeListingId = pendingListings[0]?.id || null;
      rejectModal.close();
      updateCounts();
      renderPending();

      toast({
        type: "warning",
        title: "Đã từ chối tin đăng",
        msg: "Thông báo kèm lý do từ chối đã được gửi đến chủ trọ."
      });
    } catch (err) {
      toast({ type: "error", title: "Lỗi từ chối tin", msg: err.message });
    }
  };

  // Render Reports Queue View
  function renderReports() {
    if (reports.length === 0) {
      rBody.innerHTML = `<tr><td colspan="6" class="text-center p-6 t-muted">Không có tin đăng nào bị báo cáo vi phạm.</td></tr>`;
      refreshIcons();
      return;
    }

    rBody.innerHTML = reports.map(rep => {
      return `
            <tr>
              <td>
                <div class="row" style="gap:10px">
                  <code class="code">${rep.id}</code>
                  <div>
                    <strong class="t-truncate" style="display:block;max-width:240px">
                      <a href="room-detail.html?id=${rep.phongTroId}" target="_blank">${rep.tieuDePhong || rep.phongTroId}</a>
                    </strong>
                    <span class="t-xs t-muted">Mã phòng: ${rep.phongTroId}</span>
                  </div>
                </div>
              </td>
              <td>${rep.hoTenNguoiBaoCao || 'Người thuê'}</td>
              <td>
                <span class="t-error t-strong">${rep.lyDo}</span>
                ${rep.moTaChiTiet ? `<p class="t-xs t-muted mb-0">${rep.moTaChiTiet}</p>` : ''}
              </td>
              <td><span class="badge badge-rejected">1 phản ánh</span></td>
              <td class="t-xs t-muted">${rep.createdAt ? new Date(rep.createdAt).toLocaleDateString('vi-VN') : '--'}</td>
              <td class="cell-actions" style="text-align:right">
                <button type="button" class="btn btn-secondary btn-sm" data-dismiss-rep="${rep.id}" title="Bác bỏ vì báo cáo sai">Bác bỏ</button>
                <button type="button" class="btn btn-danger btn-sm" data-takedown-rep="${rep.id}" title="Gỡ tin vi phạm khỏi web">
                  <i data-lucide="trash-2"></i>Gỡ tin ngay
                </button>
              </td>
            </tr>
          `;
    }).join("");

    $$("[data-dismiss-rep]").forEach(btn => {
      btn.onclick = async () => {
        const repId = btn.dataset.dismissRep;
        try {
          if (typeof TSV_API !== "undefined") {
            await TSV_API.Admin.xuLyBaoCaoViPham(repId, {
              ketQuaXuLy: "Bác bỏ do báo cáo không chính xác",
              goTinDang: false
            });
          }
          reports = reports.filter(r => r.id !== repId);
          updateCounts();
          renderReports();
          toast({ type: "info", title: "Đã bác bỏ báo cáo vi phạm" });
        } catch (err) {
          toast({ type: "error", title: "Lỗi xử lý", msg: err.message });
        }
      };
    });

    $$("[data-takedown-rep]").forEach(btn => {
      btn.onclick = async () => {
        const repId = btn.dataset.takedownRep;
        const ok = await confirm({
          title: "Xác nhận gỡ tin đăng vi phạm?",
          message: "Tin đăng này sẽ lập tức bị gỡ khỏi trang tìm kiếm và chuyển sang trạng thái đã hạ.",
          confirmText: "Gỡ tin vi phạm",
          cancelText: "Hủy",
          tone: "danger"
        });
        if (ok) {
          try {
            if (typeof TSV_API !== "undefined") {
              await TSV_API.Admin.xuLyBaoCaoViPham(repId, {
                ketQuaXuLy: "Đã gỡ tin do vi phạm tiêu chuẩn cộng đồng",
                goTinDang: true
              });
            }
            reports = reports.filter(r => r.id !== repId);
            updateCounts();
            renderReports();
            toast({ type: "success", title: "Đã gỡ tin đăng vi phạm thành công!" });
          } catch (err) {
            toast({ type: "error", title: "Lỗi gỡ tin", msg: err.message });
          }
        }
      };
    });

    refreshIcons();
  }

  /* ========================================================
   * VIEW 3: KIỂM DUYỆT & NIÊM PHONG HỢP ĐỒNG BLOCKCHAIN (SEPOLIA)
   * ======================================================== */
  async function renderContracts() {
    if (!contractsListCont || !contractsInspectPane) return;

    const filterVal = selContractsFilter ? selContractsFilter.value : "";
    let filtered = contracts;
    if (filterVal) {
      filtered = contracts.filter(c => c.trangThaiKiemDuyet === filterVal);
    }

    if (filtered.length === 0) {
      contractsListCont.innerHTML = `<p class="t-muted p-4 text-center">Không có hợp đồng nào trong danh mục này.</p>`;
      contractsInspectPane.innerHTML = `
            <div class="state" style="padding:40px 20px;text-align:center">
              <div class="state__icon" style="background:#e0f2fe;color:#0284c7;width:56px;height:56px;border-radius:14px;margin:0 auto 16px;display:flex;align-items:center;justify-content:center">
                <i data-lucide="shield-check" style="width:32px;height:32px"></i>
              </div>
              <h3 style="font-size:1.15rem;margin-bottom:8px">Hàng đợi Blockchain trống</h3>
              <p class="t-muted">Hiện không có hợp đồng nào gửi yêu cầu niêm phong phù hợp với bộ lọc.</p>
            </div>
          `;
      refreshIcons();
      return;
    }

    // Nếu hợp đồng đang chọn không nằm trong danh sách lọc, chọn hợp đồng đầu tiên
    if (!filtered.some(c => c.id === activeContractId)) {
      activeContractId = filtered[0].id;
    }

    // Render danh sách bên trái
    contractsListCont.innerHTML = filtered.map(c => {
      const isSel = c.id === activeContractId;
      let badgeHtml = `<span class="badge badge-warning">Chờ duyệt</span>`;
      if (c.daNiemPhongBlockchain) {
        badgeHtml = `<span class="badge badge-success"><i data-lucide="shield-check" class="i-xs"></i>Đã niêm phong</span>`;
      } else if (c.adminDaDuyetNiemPhong) {
        badgeHtml = `<span class="badge badge-available"><i data-lucide="check" class="i-xs"></i>Đã duyệt (Chờ ký)</span>`;
      }

      return `
            <div class="card card-flat p-3 ${isSel ? 'border-primary' : ''}" style="padding:12px;cursor:pointer;margin-bottom:8px;border-radius:8px;${isSel ? 'border:2px solid #0284c7;background:#f0f9ff;box-shadow:var(--sh-2)' : 'border:1px solid var(--c-border)'}" data-sel-contract="${c.id}">
              <div class="row-between mb-1" style="display:flex;justify-content:space-between;align-items:center">
                <code class="code" style="font-weight:700">${esc(c.maHopDong || c.id)}</code>
                ${badgeHtml}
              </div>
              <strong class="t-small t-truncate" style="display:block;margin:4px 0">${esc(c.tenPhong || 'Phòng trọ')}</strong>
              <div class="t-xs t-muted" style="line-height:1.4">
                <div>Chủ trọ: <strong>${esc(c.tenChuTro || '--')}</strong></div>
                <div>Sinh viên: <strong>${esc(c.tenSinhVien || '--')}</strong></div>
              </div>
              <div class="t-xs mt-2 row-between" style="display:flex;justify-content:space-between;padding-top:6px;border-top:1px dashed var(--c-border)">
                <span class="t-muted">${timeAgo(c.ngayYeuCauNiemPhong || c.createdAt)}</span>
                <span style="font-weight:700;color:var(--c-accent-700)">${fmtShort(c.giaThueThang || 0)}</span>
              </div>
            </div>
          `;
    }).join("");

    // Gắn sự kiện chọn hợp đồng
    $$("[data-sel-contract]").forEach(el => {
      el.onclick = () => {
        activeContractId = el.dataset.selContract;
        renderContracts();
      };
    });

    // Tải chi tiết hồ sơ hợp đồng bên phải
    await loadAndRenderContractDetail(activeContractId);
    refreshIcons();
  }

  async function loadAndRenderContractDetail(id) {
    if (!id) return;
    contractsInspectPane.innerHTML = `
          <div style="padding:60px 20px;text-align:center">
            <i data-lucide="loader-2" class="spin" style="width:36px;height:36px;color:#0284c7;margin-bottom:12px"></i>
            <p class="t-muted">Đang tải hồ sơ hợp đồng xuất bản...</p>
          </div>
        `;
    refreshIcons();

    try {
      const res = await TSV_API.Admin.getChiTietHopDongBlockchain(id);
      if (res && res.thanhCong && res.duLieu) {
        activeContractDetail = res.duLieu;
        renderContractDossierView(res.duLieu);
      } else {
        contractsInspectPane.innerHTML = `<div class="p-4 t-error text-center">Không thể tải thông tin hồ sơ hợp đồng này.</div>`;
      }
    } catch (err) {
      contractsInspectPane.innerHTML = `<div class="p-4 t-error text-center">Lỗi tải hồ sơ: ${esc(err.message)}</div>`;
    }
    refreshIcons();
  }

  function renderContractDossierView(d) {
    const fmtD = (iso) => iso ? TSV.fmtDateVN(iso) : '--/--/----';
    const bb = d.bienBanBanGiao || {};

    let pdfBannerHtml = "";
    if (d.duongDanFilePdf) {
      const fileName = d.tepPdfTenGoc || "HopDong_ThueTro.pdf";
      const sizeStr = d.tepPdfDungLuong ? ` (${(d.tepPdfDungLuong / 1024).toFixed(1)} KB)` : "";
      const resolvedPdfUrl = (window.TSV && TSV.img) ? TSV.img(d.duongDanFilePdf) : d.duongDanFilePdf;
      pdfBannerHtml = `
        <div class="card card-inset p-3 mb-3" style="background:#f0fdf4;border:1.5px solid #86efac;border-radius:10px">
          <div class="row-between" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px">
            <div class="row" style="gap:10px;align-items:center">
              <i data-lucide="file-check-2" style="color:#16a34a;width:26px;height:26px"></i>
              <div>
                <strong>Tệp PDF hợp đồng do Chủ trọ tải lên:</strong> <span class="t-small t-strong" style="color:#15803d">${esc(fileName)}${sizeStr}</span>
                <span class="t-xs t-muted" style="display:block">Mã băm cryptographic tệp: <code style="word-break:break-all;color:#0284c7;font-weight:700">${esc(d.blockchainDataHash || '--')}</code></span>
              </div>
            </div>
            <a href="${resolvedPdfUrl}" target="_blank" rel="noopener noreferrer" class="btn btn-secondary btn-sm" style="display:inline-flex;align-items:center;gap:6px">
              <i data-lucide="download" class="i-xs"></i>Xem / Tải tệp PDF gốc
            </a>
          </div>
        </div>
      `;
    }

    // Thanh thao tác phía trên (Action Bar)
    let actionsHtml = "";
    if (d.daNiemPhongBlockchain) {
      actionsHtml = `
            <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap">
              <span class="badge badge-success" style="padding:6px 12px;font-size:0.85rem">
                <i data-lucide="shield-check" class="i-xs"></i> Đã niêm phong On-Chain
              </span>
              ${d.blockchainTxHash ? `
                <a href="https://sepolia.etherscan.io/tx/${d.blockchainTxHash}" target="_blank" class="btn btn-outline btn-sm" style="display:inline-flex;align-items:center;gap:6px;color:#0284c7;border-color:#0284c7">
                  <i data-lucide="external-link" class="i-xs"></i>Xem trên Sepolia Etherscan (Block #${d.blockchainBlockNumber || '--'})
                </a>
              ` : ""}
              <button type="button" class="btn btn-accent btn-sm" id="btn-admin-print-sealed">
                <i data-lucide="printer" class="i-xs"></i>In hợp đồng kèm Con dấu &amp; QR
              </button>
            </div>
          `;
    } else if (d.adminDaDuyetNiemPhong) {
      // Giai đoạn: Admin đã duyệt -> NÚT NIÊM PHONG SÁNG LÊN
      actionsHtml = `
            <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap">
              <span class="badge badge-available" style="padding:6px 12px;font-size:0.85rem">
                <i data-lucide="check" class="i-xs"></i> Hồ sơ đã được duyệt
              </span>
              <button type="button" class="btn btn-primary" id="btn-admin-seal-blockchain" style="background:#0284c7;border-color:#0284c7;box-shadow:0 0 16px rgba(2,132,199,0.5);display:inline-flex;align-items:center;gap:8px;font-weight:700">
                <i data-lucide="key" class="i-sm"></i>⚡ Niêm phong Blockchain (Sepolia)
              </button>
            </div>
          `;
    } else {
      // Giai đoạn: Chờ duyệt -> Nút Duyệt sáng, Nút Niêm phong bị mờ (Disabled)
      actionsHtml = `
            <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap">
              <button type="button" class="btn btn-success" id="btn-admin-approve-contract" style="display:inline-flex;align-items:center;gap:6px">
                <i data-lucide="check-circle-2" class="i-sm"></i>Duyệt hồ sơ hợp đồng
              </button>
              <button type="button" class="btn btn-secondary" id="btn-admin-seal-blockchain" disabled style="opacity:0.5;cursor:not-allowed;display:inline-flex;align-items:center;gap:6px" title="Cần duyệt hồ sơ trước khi niêm phong">
                <i data-lucide="shield-check" class="i-sm"></i>Niêm phong Blockchain (Chờ duyệt)
              </button>
            </div>
          `;
    }

    contractsInspectPane.innerHTML = `
          <!-- Header & Action Bar -->
          <div class="row-between mb-4 pb-3" style="display:flex;justify-content:space-between;align-items:flex-start;border-bottom:1px solid var(--c-border);flex-wrap:wrap;gap:12px">
            <div>
              <span class="eyebrow" style="color:#0284c7;font-weight:700">Thẩm định hồ sơ Hợp đồng điện tử</span>
              <h2 class="h3 mb-1" style="margin:2px 0 4px">${esc(d.tieuDePhong || d.maPhong)}</h2>
              <span class="t-xs t-muted">Mã hợp đồng: <strong style="color:var(--c-text)">${esc(d.maHopDong)}</strong> · Gửi yêu cầu lúc: <strong>${fmtD(d.ngayYeuCauNiemPhong)}</strong></span>
            </div>
            ${actionsHtml}
          </div>

          ${pdfBannerHtml}

          <!-- Bản xuất hồ sơ tài liệu Hợp đồng (Dossier Preview Layout) -->
          <div class="card p-4" style="background:#fafafa;border:1.5px solid var(--c-border);border-radius:10px;font-family:'Times New Roman',Times,serif;font-size:12pt;line-height:1.6;color:#1e293b">
            <!-- Quốc hiệu & Tiêu ngữ -->
            <div style="text-align:center;margin-bottom:16px">
              <div style="font-weight:700;font-size:12pt;text-transform:uppercase">CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM</div>
              <div style="font-weight:700;font-size:11.5pt;text-decoration:underline">Độc lập - Tự do - Hạnh phúc</div>
            </div>

            <!-- Tên văn bản -->
            <div style="text-align:center;margin-bottom:18px">
              <div style="font-size:15pt;font-weight:700;text-transform:uppercase">HỢP ĐỒNG THUÊ PHÒNG TRỌ ĐIỆN TỬ</div>
              <div style="font-size:10.5pt;font-style:italic">(Mã số hợp đồng: <strong>${esc(d.maHopDong)}</strong> — Ngày ký kết: ${fmtD(d.ngayKy)})</div>
            </div>

            <!-- Thông tin 2 bên -->
            <div style="margin-bottom:12px">
              <p style="margin:4px 0"><strong>BÊN CHO THUÊ (BÊN A):</strong></p>
              <p style="margin:2px 0 2px 14px">- Họ và tên: <strong>${esc(d.hoTenChuTro)}</strong> — Số điện thoại: <strong>${esc(d.soDienThoaiChuTro || '--')}</strong></p>
              <p style="margin:2px 0 2px 14px">- Email: ${esc(d.emailChuTro || '--')}</p>
            </div>

            <div style="margin-bottom:16px">
              <p style="margin:4px 0"><strong>BÊN THUÊ PHÒNG (BÊN B):</strong></p>
              <p style="margin:2px 0 2px 14px">- Họ và tên: <strong>${esc(d.hoTenSinhVien)}</strong> — Số CCCD: <strong>${esc(d.soCCCD || 'Chưa cung cấp')}</strong></p>
              <p style="margin:2px 0 2px 14px">- Số điện thoại: <strong>${esc(d.soDienThoaiSinhVien || '--')}</strong> — Hộ khẩu: ${esc(d.hoKhauThuongTru || '--')}</p>
            </div>

            <!-- Điều khoản 1 -->
            <div style="margin-bottom:12px">
              <p style="margin:4px 0"><strong>Điều 1. Đối tượng và thời hạn thuê phòng:</strong><br>
              Bên A đồng ý cho Bên B thuê phòng trọ: <strong>${esc(d.tieuDePhong || d.maPhong)}</strong> (Mã phòng: <strong>${esc(d.maPhong)}</strong>${d.dienTich > 0 ? ` — Diện tích: ${d.dienTich} m²` : ''}) tại địa chỉ: <em>${esc(d.diaChiPhong || 'Theo thỏa thuận')}</em>.<br>
              Thời hạn thuê từ ngày <strong>${fmtD(d.ngayBatDau)}</strong> đến hết ngày <strong>${fmtD(d.ngayKetThuc)}</strong>.
              </p>
            </div>

            <!-- Điều khoản 2 -->
            <div style="margin-bottom:16px">
              <p style="margin:4px 0"><strong>Điều 2. Chi phí thuê và phương thức thanh toán:</strong></p>
              <table style="width:100%;border-collapse:collapse;margin:8px 0;font-size:11pt">
                <tr style="border:1px solid #cbd5e1">
                  <td style="padding:6px 10px;background:#f1f5f9;font-weight:700;width:30%">Giá thuê phòng hàng tháng:</td>
                  <td style="padding:6px 10px;font-weight:700;color:#0284c7">${fmtVND(d.giaThueThang || 0)} / tháng</td>
                  <td style="padding:6px 10px;background:#f1f5f9;font-weight:700;width:25%">Tiền đặt cọc giữ phòng:</td>
                  <td style="padding:6px 10px;font-weight:700">${fmtVND(d.tienDatCoc || 0)}</td>
                </tr>
                <tr style="border:1px solid #cbd5e1">
                  <td style="padding:6px 10px;background:#f1f5f9">Đơn giá điện thỏa thuận:</td>
                  <td style="padding:6px 10px">${fmtVND(d.donGiaDienThoaThuan || 3500)} / kWh</td>
                  <td style="padding:6px 10px;background:#f1f5f9">Đơn giá nước thỏa thuận:</td>
                  <td style="padding:6px 10px">${fmtVND(d.donGiaNuocThoaThuan || 15000)} / m³</td>
                </tr>
                <tr style="border:1px solid #cbd5e1">
                  <td style="padding:6px 10px;background:#f1f5f9">Kỳ hạn thanh toán:</td>
                  <td style="padding:6px 10px" colspan="3">Từ ngày 01 đến ngày <strong>${d.ngayDongTienHangThang || 5}</strong> hàng tháng.</td>
                </tr>
              </table>
            </div>

            <!-- Chỉ số bàn giao ban đầu -->
            <div style="margin-bottom:16px;background:#f8fafc;border:1px dashed #cbd5e1;border-radius:8px;padding:10px 14px">
              <p style="margin:0 0 6px;font-weight:700">Biên bản chỉ số bàn giao ban đầu:</p>
              <div style="display:flex;gap:24px;font-size:11pt">
                <div>Chỉ số công tơ Điện ban đầu: <strong>${bb.chiSoDienBanDau ?? 0} kWh</strong></div>
                <div>Chỉ số đồng hồ Nước ban đầu: <strong>${bb.chiSoNuocBanDau ?? 0} m³</strong></div>
              </div>
              <p style="margin:4px 0 0;font-size:10.5pt;font-style:italic">Ghi chú hiện trạng: ${esc(bb.ghiChuHienTrang || 'Đầy đủ trang thiết bị theo hiện trạng thực tế.')}</p>
            </div>

            <!-- Chữ ký xác nhận điện tử -->
            <div style="display:grid;grid-template-columns:1fr 1fr;gap:20px;text-align:center;margin-top:20px;padding-top:14px;border-top:1px solid #cbd5e1">
              <div>
                <div style="font-weight:700">ĐẠI DIỆN BÊN A (CHỦ TRỌ)</div>
                <div style="font-size:10pt;font-style:italic">(Đã ký xác nhận điện tử)</div>
                <div style="margin:14px 0;color:#16a34a;font-weight:700;font-size:13pt;font-family:'Segoe Script',cursive">
                  ${esc(d.hoTenChuTro)}
                </div>
                <div style="font-size:9.5pt;color:#64748b">Ký ngày: ${fmtD(d.ngayKy)}</div>
              </div>
              <div>
                <div style="font-weight:700">ĐẠI DIỆN BÊN B (NGƯỜI THUÊ)</div>
                <div style="font-size:10pt;font-style:italic">(Đã ký xác nhận điện tử)</div>
                <div style="margin:14px 0;color:#0284c7;font-weight:700;font-size:13pt;font-family:'Segoe Script',cursive">
                  ${esc(d.hoTenSinhVien)}
                </div>
                <div style="font-size:9.5pt;color:#64748b">Ký ngày: ${fmtD(d.ngayKy)}</div>
              </div>
            </div>
          </div>
        `;

    // Gắn sự kiện: 1. Duyệt hợp đồng
    const btnApprove = $("#btn-admin-approve-contract");
    if (btnApprove) {
      btnApprove.onclick = async () => {
        try {
          btnApprove.disabled = true;
          btnApprove.innerHTML = `<i data-lucide="loader-2" class="spin"></i>Đang duyệt...`;
          refreshIcons();

          const res = await TSV_API.Admin.duyetHopDongBlockchain(d.id);
          toast({
            type: "success",
            title: "Đã duyệt hồ sơ hợp đồng!",
            msg: "Hồ sơ hợp lệ. Nút Niêm phong Blockchain đã sáng lên, sẵn sàng để ký số."
          });

          // Cập nhật trạng thái cục bộ
          d.adminDaDuyetNiemPhong = true;
          const idx = contracts.findIndex(c => c.id === d.id);
          if (idx !== -1) {
            contracts[idx].adminDaDuyetNiemPhong = true;
            contracts[idx].trangThaiKiemDuyet = "DaDuyet";
          }
          updateCounts();
          renderContractDossierView(d);
        } catch (err) {
          toast({
            type: "error",
            title: "Không thể duyệt hồ sơ",
            msg: err.message || "Vui lòng thử lại sau."
          });
          btnApprove.disabled = false;
          btnApprove.innerHTML = `<i data-lucide="check-circle-2"></i>Duyệt hồ sơ hợp đồng`;
          refreshIcons();
        }
      };
    }

    // Gắn sự kiện: 2. Nhấn nút Niêm phong Blockchain -> Mở Hộp thoại của trang
    const btnSeal = $("#btn-admin-seal-blockchain");
    if (btnSeal && !btnSeal.disabled) {
      btnSeal.onclick = () => {
        if (!bcConfirmDialog) return;

        // Điền dữ liệu đối soát vào Modal của trang
        if ($("#bc-modal-code")) $("#bc-modal-code").textContent = d.maHopDong || '--';
        if ($("#bc-modal-room")) $("#bc-modal-room").textContent = d.tieuDePhong || d.maPhong || '--';
        if ($("#bc-modal-landlord")) $("#bc-modal-landlord").textContent = d.hoTenChuTro || '--';
        if ($("#bc-modal-tenant")) $("#bc-modal-tenant").textContent = d.hoTenSinhVien || '--';
        if ($("#bc-modal-rent")) $("#bc-modal-rent").textContent = `${fmtVND(d.giaThueThang || 0)} / tháng`;
        if ($("#bc-modal-deposit")) $("#bc-modal-deposit").textContent = fmtVND(d.tienDatCoc || 0);
        if ($("#bc-modal-hash")) $("#bc-modal-hash").textContent = d.blockchainDataHash || '--';

        // Mở hộp thoại của trang (In-Page Modal)
        bcConfirmDialog.showModal();
        refreshIcons();
      };
    }

    // Gắn sự kiện in ấn
    const btnPrint = $("#btn-admin-print-sealed");
    if (btnPrint) {
      btnPrint.onclick = () => {
        TSV.printContractDossier(d, "all");
      };
    }
  }

  // Xử lý xác nhận ký On-Chain từ Hộp thoại của trang (#blockchain-confirm-dialog)
  const btnConfirmSealAction = $("#btn-confirm-seal-action");
  if (btnConfirmSealAction) {
    btnConfirmSealAction.onclick = async () => {
      if (!activeContractDetail) return;
      try {
        btnConfirmSealAction.disabled = true;
        btnConfirmSealAction.innerHTML = `<i data-lucide="loader-2" class="spin"></i>Đang ký số ECDSA &amp; gửi Sepolia...`;
        refreshIcons();

        const res = await TSV_API.Admin.niemPhongHopDongBlockchain(activeContractDetail.id);

        toast({
          type: "success",
          title: "Niêm phong Blockchain thành công!",
          msg: `Hợp đồng đã được lưu vĩnh viễn trên Ethereum Sepolia (Block #${res?.blockNumber || '--'})!`
        });

        if (bcConfirmDialog) bcConfirmDialog.close();

        // Cập nhật trạng thái
        activeContractDetail.daNiemPhongBlockchain = true;
        activeContractDetail.blockchainTxHash = res?.transactionHash;
        activeContractDetail.blockchainDataHash = res?.dataHash;
        activeContractDetail.blockchainBlockNumber = res?.blockNumber;
        activeContractDetail.blockchainTimestamp = res?.timestamp;

        const idx = contracts.findIndex(c => c.id === activeContractDetail.id);
        if (idx !== -1) {
          contracts[idx].daNiemPhongBlockchain = true;
          contracts[idx].trangThaiKiemDuyet = "DaNiemPhong";
          contracts[idx].blockchainTxHash = res?.transactionHash;
        }

        btnConfirmSealAction.disabled = false;
        btnConfirmSealAction.innerHTML = `<i data-lucide="key" class="i-sm"></i><span>Xác nhận Ký &amp; Niêm phong On-Chain</span>`;

        updateCounts();
        renderContracts();
      } catch (err) {
        toast({
          type: "error",
          title: "Ký số Blockchain thất bại",
          msg: err.message || "Vui lòng kiểm tra lại kết nối mạng Sepolia hoặc số dư ví Admin."
        });
        btnConfirmSealAction.disabled = false;
        btnConfirmSealAction.innerHTML = `<i data-lucide="key" class="i-sm"></i><span>Xác nhận Ký &amp; Niêm phong On-Chain</span>`;
        refreshIcons();
      }
    };
  }

  /* ========================================================
   * VIEW 4: SƠ ĐỒ CÂY HỢP ĐỒNG BLOCKCHAIN THEO CHỦ TRỌ
   * ======================================================== */
  let treeData = null;
  let currentContractsSubView = "queue"; // "queue" hoặc "tree"

  function switchContractsSubView(mode) {
    currentContractsSubView = mode;
    $$("#seg-contracts-view button").forEach(b => {
      b.classList.toggle("is-active", b.dataset.bcSubview === mode);
    });

    const queueEl = $("#subview-contracts-queue");
    const treeEl = $("#subview-contracts-tree");
    if (queueEl) queueEl.style.display = mode === "queue" ? "grid" : "none";
    if (treeEl) treeEl.style.display = mode === "tree" ? "block" : "none";

    if (mode === "tree") {
      loadBlockchainTree();
    } else {
      renderContracts();
    }
    refreshIcons();
  }

  async function loadBlockchainTree() {
    const container = $("#blockchain-tree-container");
    if (!container) return;

    try {
      container.innerHTML = `
        <div class="card p-6 text-center">
          <i data-lucide="loader-2" class="spin i-lg" style="margin:0 auto 12px;color:var(--c-primary);display:block"></i>
          <p class="t-muted mb-0">Đang tải sơ đồ cây phân cấp Hợp đồng Blockchain...</p>
        </div>
      `;
      refreshIcons();

      const res = await TSV_API.Admin.getCayHopDongBlockchain();
      if (res && res.thanhCong && res.duLieu) {
        treeData = res.duLieu;
      } else {
        treeData = {
          tongSoChuTro: 0,
          tongSoSinhVien: 0,
          tongSoHopDong: 0,
          tongSoHopDongDaNiemPhong: 0,
          danhSachChuTro: []
        };
      }

      if ($("#stat-tree-landlords")) $("#stat-tree-landlords").textContent = treeData.tongSoChuTro || 0;
      if ($("#stat-tree-students")) $("#stat-tree-students").textContent = treeData.tongSoSinhVien || 0;
      if ($("#stat-tree-contracts")) $("#stat-tree-contracts").textContent = treeData.tongSoHopDong || 0;
      if ($("#stat-tree-sealed")) $("#stat-tree-sealed").textContent = treeData.tongSoHopDongDaNiemPhong || 0;

      renderBlockchainTreeList();
    } catch (err) {
      container.innerHTML = `
        <div class="card p-6 text-center state--danger">
          <i data-lucide="alert-circle" class="i-lg mb-2" style="color:var(--c-danger);margin:0 auto;display:block"></i>
          <h4>Không thể tải sơ đồ cây Blockchain</h4>
          <p class="t-muted mb-0">${esc(err.message || "Vui lòng thử lại sau.")}</p>
        </div>
      `;
      refreshIcons();
    }
  }

  function renderBlockchainTreeList() {
    const container = $("#blockchain-tree-container");
    if (!container || !treeData) return;

    const safeFmtDate = (iso) => (iso && window.TSV && TSV.fmtDateVN) ? TSV.fmtDateVN(iso) : (iso ? String(iso).slice(0, 10) : "--/--/----");
    const query = $("#inp-tree-search")?.value.trim().toLowerCase() || "";
    let landlords = treeData.danhSachChuTro || [];

    if (query) {
      landlords = landlords.filter(ct => {
        const ctMatch = (ct.hoTen || "").toLowerCase().includes(query) || (ct.soDienThoai || "").includes(query);
        const svMatch = (ct.danhSachSinhVien || []).some(sv =>
          (sv.hoTen || "").toLowerCase().includes(query) ||
          (sv.soDienThoai || "").includes(query) ||
          (sv.soCCCD || "").includes(query) ||
          (sv.danhSachHopDong || []).some(h =>
            (h.maHopDong || "").toLowerCase().includes(query) ||
            (h.tieuDePhong || "").toLowerCase().includes(query) ||
            (h.blockchainTxHash || "").toLowerCase().includes(query)
          )
        );
        return ctMatch || svMatch;
      });
    }

    if (landlords.length === 0) {
      container.innerHTML = `
        <div class="card p-6 text-center">
          <div class="state__icon" style="background:#f1f5f9;color:#64748b;width:54px;height:54px;border-radius:14px;margin:0 auto 12px;display:flex;align-items:center;justify-content:center">
            <i data-lucide="folder-search" style="width:28px;height:28px"></i>
          </div>
          <h4>Không tìm thấy Hợp đồng nào</h4>
          <p class="t-muted mb-0">Không có dữ liệu phù hợp với từ khóa "${esc(query)}".</p>
        </div>
      `;
      refreshIcons();
      return;
    }

    container.innerHTML = landlords.map((ct, ctIdx) => {
      const initials = (ct.hoTen || "CT").split(" ").map(w => w[0]).join("").slice(0, 2).toUpperCase();
      const hasSealed = ct.soHopDongDaNiemPhong > 0;

      const studentsHtml = (ct.danhSachSinhVien || []).map(sv => {
        const svInitials = (sv.hoTen || "SV").split(" ").map(w => w[0]).join("").slice(0, 2).toUpperCase();

        const contractsHtml = (sv.danhSachHopDong || []).map(hd => {
          const isSealed = hd.daNiemPhongBlockchain;
          const pdfUrl = hd.duongDanFilePdf ? ((window.TSV && TSV.img) ? TSV.img(hd.duongDanFilePdf) : hd.duongDanFilePdf) : "";
          const txShort = hd.blockchainTxHash ? `${hd.blockchainTxHash.substring(0, 10)}...${hd.blockchainTxHash.substring(hd.blockchainTxHash.length - 8)}` : "";

          let statusBadge = "";
          if (isSealed) {
            statusBadge = `<span class="badge badge-success"><i data-lucide="shield-check" class="i-xs"></i>Đã niêm phong Sepolia</span>`;
          } else if (hd.adminDaDuyetNiemPhong) {
            statusBadge = `<span class="badge badge-available"><i data-lucide="check" class="i-xs"></i>Admin đã duyệt (Chờ ký)</span>`;
          } else if (hd.yeuCauNiemPhongBlockchain) {
            statusBadge = `<span class="badge badge-warning"><i data-lucide="clock" class="i-xs"></i>Chờ Admin duyệt</span>`;
          } else {
            statusBadge = `<span class="badge badge-neutral">Đã ký 2 bên</span>`;
          }

          return `
            <div class="card p-3 mb-2" style="background:#fff;border:1px solid var(--c-border);border-radius:10px">
              <div class="row-between" style="display:flex;justify-content:space-between;align-items:flex-start;flex-wrap:wrap;gap:10px">
                <div style="flex:1;min-width:260px">
                  <div class="row" style="gap:8px;align-items:center;margin-bottom:4px">
                    <code class="code" style="font-weight:700">#${esc(hd.maHopDong || hd.id)}</code>
                    ${statusBadge}
                  </div>
                  <strong style="font-size:14px;display:block;color:var(--c-text)">${esc(hd.tieuDePhong || "Phòng trọ")}</strong>
                  <span class="t-xs t-muted" style="display:block">${esc(hd.diaChiPhong || "")} · Thời hạn: ${safeFmtDate(hd.ngayBatDau)} → ${safeFmtDate(hd.ngayKetThuc)}</span>
                  <div class="t-xs mt-1">
                    Giá thuê: <strong style="color:var(--c-accent-700)">${fmtVND(hd.giaThueThang)}/tháng</strong> · Tiền cọc: <strong>${fmtVND(hd.tienDatCoc)}</strong>
                  </div>

                  ${isSealed ? `
                    <div class="card card-inset p-2 mt-2" style="background:#f8fafc;border:1px dashed #94a3b8;border-radius:8px">
                      <div class="t-xs">
                        <div class="row" style="gap:6px;align-items:center;flex-wrap:wrap">
                          <span class="t-muted">TxHash:</span>
                          <code style="color:#0284c7;font-weight:700" title="${esc(hd.blockchainTxHash)}">${esc(txShort)}</code>
                          <button type="button" class="btn btn-ghost btn-icon btn-xs" data-copy-tx="${esc(hd.blockchainTxHash)}" title="Sao chép TxHash">
                            <i data-lucide="copy" class="i-xs"></i>
                          </button>
                          <a href="https://sepolia.etherscan.io/tx/${hd.blockchainTxHash}" target="_blank" rel="noopener" class="t-xs t-link" style="margin-left:auto">
                            Etherscan Sepolia <i data-lucide="external-link" class="i-xs" style="vertical-align:middle"></i>
                          </a>
                        </div>
                        ${hd.blockchainDataHash ? `
                          <div class="mt-1" style="font-size:11px;color:#64748b;word-break:break-all">
                            Data Hash (Keccak-256): <code>${esc(hd.blockchainDataHash)}</code>
                          </div>
                        ` : ""}
                        <div class="t-xs t-muted mt-1">
                          Khối (Block): <strong>#${hd.blockchainBlockNumber || '--'}</strong> · Ký On-Chain: <span>${timeAgo(hd.blockchainTimestamp || hd.createdAt)}</span>
                        </div>
                      </div>
                    </div>
                  ` : ""}
                </div>

                <div class="row" style="gap:6px;align-items:center;flex-wrap:wrap">
                  ${pdfUrl ? `
                    <a href="${pdfUrl}" target="_blank" rel="noopener noreferrer" class="btn btn-secondary btn-sm" title="Tải tệp PDF hợp đồng gốc">
                      <i data-lucide="download" class="i-xs"></i>Tệp PDF gốc
                    </a>
                  ` : ""}
                  <button type="button" class="btn btn-primary btn-sm" data-tree-inspect="${esc(hd.id)}" title="Xem toàn bộ hồ sơ hợp đồng điện tử">
                    <i data-lucide="eye" class="i-xs"></i>Xem hồ sơ
                  </button>
                  ${isSealed ? `
                    <a href="verify-contract.html?hash=${encodeURIComponent(hd.blockchainDataHash || hd.blockchainTxHash || '')}" target="_blank" class="btn btn-ghost btn-sm" title="Kiểm tra tính toàn vẹn trên Blockchain">
                      <i data-lucide="shield-check" class="i-xs"></i>Tra cứu
                    </a>
                  ` : ""}
                </div>
              </div>
            </div>
          `;
        }).join("");

        return `
          <div class="tree-student-node p-3 mb-2" style="background:#f8fafc;border-left:3px solid var(--c-primary);border-radius:8px">
            <div class="row-between mb-2" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px">
              <div class="row" style="gap:8px;align-items:center">
                <span class="avatar avatar-sm is-primary" style="font-size:11px">${esc(svInitials)}</span>
                <div>
                  <strong style="font-size:14px;display:block">${esc(sv.hoTen || "Sinh viên")}</strong>
                  <span class="t-xs t-muted">
                    SĐT: <strong>${esc(sv.soDienThoai || "--")}</strong>
                    ${sv.soCCCD ? ` · CCCD: <strong>${esc(sv.soCCCD)}</strong>` : ""}
                    ${sv.tenTruong ? ` · ${esc(sv.tenTruong)}` : ""}
                    ${sv.lopKhoa ? ` (${esc(sv.lopKhoa)})` : ""}
                  </span>
                </div>
              </div>
              <span class="badge badge-neutral" style="font-size:11px">
                ${(sv.danhSachHopDong || []).length} Hợp đồng
              </span>
            </div>
            <div class="tree-contracts-wrap pl-2">
              ${contractsHtml}
            </div>
          </div>
        `;
      }).join("");

      return `
        <div class="tree-landlord-card card p-0 mb-3" style="overflow:hidden;border:1px solid var(--c-border);box-shadow:0 2px 6px rgba(0,0,0,0.03)" data-landlord-idx="${ctIdx}">
          <div class="tree-landlord-header p-3 row-between" style="cursor:pointer;background:#fff;border-bottom:1px solid var(--c-border);user-select:none;transition:background 0.15s">
            <div class="row" style="gap:12px;align-items:center">
              <button type="button" class="btn btn-ghost btn-icon btn-xs btn-tree-toggle" style="pointer-events:none">
                <i data-lucide="chevron-down" class="i-sm transition-transform tree-chevron"></i>
              </button>
              <span class="avatar is-accent" style="width:38px;height:38px;font-size:13px">${esc(initials)}</span>
              <div>
                <strong style="font-size:15px;display:block;color:var(--c-text)">${esc(ct.hoTen || "Chủ trọ")}</strong>
                <span class="t-xs t-muted">
                  SĐT: <strong>${esc(ct.soDienThoai || "--")}</strong>
                  ${ct.email ? ` · ${esc(ct.email)}` : ""}
                </span>
              </div>
            </div>
            <div class="row" style="gap:8px;align-items:center">
              <span class="badge badge-accent" style="font-size:11.5px">
                <i data-lucide="users" class="i-xs"></i>${(ct.danhSachSinhVien || []).length} Sinh viên
              </span>
              <span class="badge ${hasSealed ? "badge-success" : "badge-neutral"}" style="font-size:11.5px">
                <i data-lucide="shield-check" class="i-xs"></i>${ct.soHopDongDaNiemPhong} / ${ct.tongSoHopDong} Đã niêm phong
              </span>
            </div>
          </div>
          <div class="tree-landlord-body p-3" style="background:#fff">
            ${studentsHtml.length > 0 ? studentsHtml : `<div class="p-3 t-muted t-xs text-center">Chưa có hợp đồng nào.</div>`}
          </div>
        </div>
      `;
    }).join("");

    refreshIcons();

    // Gắn sự kiện click mở rộng / thu gọn từng Chủ trọ
    $$(".tree-landlord-header", container).forEach(hdr => {
      hdr.onclick = () => {
        const card = hdr.closest(".tree-landlord-card");
        const body = card?.querySelector(".tree-landlord-body");
        const chevron = card?.querySelector(".tree-chevron");
        if (body) {
          const isHidden = body.style.display === "none";
          body.style.display = isHidden ? "block" : "none";
          if (chevron) {
            chevron.style.transform = isHidden ? "rotate(0deg)" : "rotate(-90deg)";
          }
        }
      };
    });

    // Gắn sự kiện sao chép TxHash
    $$("[data-copy-tx]", container).forEach(btn => {
      btn.onclick = (e) => {
        e.stopPropagation();
        navigator.clipboard.writeText(btn.dataset.copyTx);
        toast({ type: "success", title: "Đã sao chép TxHash!", msg: btn.dataset.copyTx });
      };
    });

    // Gắn sự kiện click "Xem hồ sơ" từ node hợp đồng -> Chuyển sang xem ở chế độ Queue
    $$("[data-tree-inspect]", container).forEach(btn => {
      btn.onclick = (e) => {
        e.stopPropagation();
        const hdId = btn.dataset.treeInspect;
        activeContractId = hdId;
        switchContractsSubView("queue");
      };
    });
  }

  // Gắn sự kiện chuyển đổi Subview giữa Hàng đợi và Sơ đồ Cây
  $$("#seg-contracts-view button").forEach(btn => {
    btn.onclick = () => {
      switchContractsSubView(btn.dataset.bcSubview);
    };
  });

  if ($("#inp-tree-search")) {
    $("#inp-tree-search").oninput = () => renderBlockchainTreeList();
  }

  if ($("#btn-tree-expand-all")) {
    $("#btn-tree-expand-all").onclick = () => {
      $$(".tree-landlord-body").forEach(b => b.style.display = "block");
      $$(".tree-chevron").forEach(c => c.style.transform = "rotate(0deg)");
    };
  }

  if ($("#btn-tree-collapse-all")) {
    $("#btn-tree-collapse-all").onclick = () => {
      $$(".tree-landlord-body").forEach(b => b.style.display = "none");
      $$(".tree-chevron").forEach(c => c.style.transform = "rotate(-90deg)");
    };
  }

  if ($("#btn-tree-refresh")) {
    $("#btn-tree-refresh").onclick = () => loadBlockchainTree();
  }

  // Gắn sự kiện bộ lọc hợp đồng
  if (selContractsFilter) {
    selContractsFilter.onchange = () => renderContracts();
  }

  // Tab switcher click
  $("#mod-tabs").addEventListener("click", e => {
    const btn = e.target.closest("button");
    if (btn) switchTab(btn.dataset.modTab);
  });

  await loadDataFromApi();
})();