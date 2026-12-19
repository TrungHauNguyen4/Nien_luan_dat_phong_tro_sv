(function () {
      const { data: D, roomCard, $, $$, ic, refreshIcons, fmtVND, fmtShort, fmtKm, badge, store, toast, img } = TSV;

      const emptyCont = $("#compare-empty");
      const tableCard = $("#compare-table-card");
      const headRow = $("#compare-head-row");
      const tbody = $("#compare-body");
      const countEl = $("#compare-room-count");

      function initCompare() {
        renderTable();
      }

      async function renderTable() {
        const compareIds = store.compare();
        let rooms = [];

        try {
          if (window.TSV_API && compareIds.length > 0) {
            const res = await TSV_API.PhongTro.soSanh(compareIds);
            const list = res?.duLieu?.danhSachPhong || res?.duLieu?.DanhSachPhong || res?.danhSachPhong || res?.DanhSachPhong || (Array.isArray(res) ? res : []);
            if (Array.isArray(list) && list.length) {
              rooms = list.map(r => TSV.normalizeRoom(r));
            }
          }
        } catch (e) {
          console.warn("Lỗi tải dữ liệu so sánh phòng từ API:", e);
        }

        // Fallback: nếu API chưa tải được nhưng store.compare() có ID
        if (rooms.length === 0 && compareIds.length > 0) {
          try {
            if (window.TSV_API) {
              const fetchPromises = compareIds.map(id => TSV_API.PhongTro.getChiTiet(id).catch(() => null));
              const fetched = await Promise.all(fetchPromises);
              rooms = fetched.filter(Boolean).map(r => TSV.normalizeRoom(r));
            }
          } catch (e) {
            console.warn("Lỗi nạp phòng so sánh fallback theo ID:", e);
          }
        }

        if (rooms.length === 0) {
          emptyCont.style.display = "flex";
          tableCard.style.display = "none";
          $("#btn-add-room").style.display = "none";
          $("#btn-clear-all").style.display = "none";
          return;
        }

        emptyCont.style.display = "none";
        tableCard.style.display = "block";
        $("#btn-add-room").style.display = rooms.length < 4 ? "inline-flex" : "none";
        $("#btn-clear-all").style.display = "inline-flex";
        countEl.textContent = `Đang so sánh ${rooms.length}/4 phòng`;

        // Find min price for badge
        const minPrice = Math.min(...rooms.map(r => r.price));
        const maxArea = Math.max(...rooms.map(r => r.area));
        const showAddCol = rooms.length < 4;

        // 1. Build Header with Room Media & Actions
        headRow.innerHTML = `
          <th style="width:200px">
            <span class="t-label">Tiêu chí so sánh</span>
            <div class="t-xs t-muted mt-1">Đang so sánh ${rooms.length}/4 phòng</div>
          </th>
          ${rooms.map(r => `
            <th class="compare-col">
              <button type="button" class="btn btn-ghost btn-icon remove" data-remove-cmp="${r.id}" aria-label="Xóa phòng ${r.title} khỏi so sánh" data-tooltip="Bỏ so sánh">
                <i data-lucide="x"></i>
              </button>
              <img src="${img((r.images && r.images[0]) || 1)}" alt="">
              <div class="mt-2">
                <span class="t-label">${r.type}</span>
                <h3 class="h4 t-clamp-2 mt-1 mb-2"><a href="room-detail.html?id=${r.id}">${r.title}</a></h3>
                <div class="row-wrap" style="gap:6px">
                  <a class="btn btn-primary btn-sm grow" href="room-detail.html?id=${r.id}">Chi tiết</a>
                  <a class="btn btn-accent btn-sm" href="contact-room.html?id=${r.id}">Đặt lịch</a>
                </div>
              </div>
            </th>
          `).join("")}
          ${showAddCol ? `
            <th class="compare-col" style="border:2px dashed var(--c-border);border-radius:var(--r-md);background:var(--c-bg-subtle);vertical-align:middle;text-align:center;padding:24px 16px;cursor:pointer" id="col-add-more">
              <div style="display:flex;flex-direction:column;align-items:center;gap:10px">
                <span class="icon-tile is-accent"><i data-lucide="plus"></i></span>
                <strong>Thêm phòng đối đầu</strong>
                <span class="t-xs t-muted">Chọn thêm phòng trọ khác để so sánh song song</span>
                <button type="button" class="btn btn-secondary btn-sm mt-2"><i data-lucide="plus"></i>Chọn phòng</button>
              </div>
            </th>
          ` : ''}
        `;

        // 2. Build rows
        const rows = [
          {
            label: "Giá thuê / tháng",
            render: r => {
              const isBest = r.price === minPrice && rooms.length > 1;
              return `<span class="t-price">${fmtShort(r.price)}</span>${isBest ? '<span class="best"><i data-lucide="check" class="i-sm"></i>Giá thấp nhất</span>' : ''}`;
            }
          },
          {
            label: "Diện tích",
            render: r => {
              const isBest = r.area === maxArea && rooms.length > 1;
              return `<strong>${r.area} m²</strong>${isBest ? '<span class="best"><i data-lucide="maximize" class="i-sm"></i>Rộng nhất</span>' : ''}`;
            }
          },
          {
            label: "Giá trên mỗi m²",
            render: r => {
              const p = Math.round(r.price / r.area);
              return `<span class="t-num">${fmtVND(p)}</span> /m²`;
            }
          },
          {
            label: "Khu vực & Quận",
            render: r => `<span>P. ${r.ward}, ${r.district}</span>`
          },
          {
            label: "Gần trường học",
            render: r => {
              const sc = D.schools.find(s => s.id === r.school);
              return `<span>${sc ? sc.name : "--"} <strong>(${fmtKm(r.distance)})</strong></span>`;
            }
          },
          {
            label: "Tình trạng phòng",
            render: r => badge(r.status)
          },
          {
            label: "Tiền đặt cọc",
            render: r => `${r.deposit} tháng tiền nhà`
          },
          {
            label: "Tiền điện sinh hoạt",
            render: r => `${fmtVND(r.costs?.electric || 3800)} /kWh`
          },
          {
            label: "Tiền nước sinh hoạt",
            render: r => `${fmtVND(r.costs?.water || 20000)} /khối`
          },
          {
            label: "Internet / Wi-Fi",
            render: r => r.costs?.internet === 0 ? '<span class="t-success">Miễn phí</span>' : fmtVND(r.costs?.internet || 80000)
          },
          {
            label: "Chi phí dịch vụ khác",
            render: r => r.costs?.service === 0 ? '<span class="t-muted">Không phát sinh</span>' : `${fmtVND(r.costs?.service || 50000)} /tháng`
          }
        ];

        // Add Amenity Rows
        Object.entries(D.amenities).forEach(([k, item]) => {
          rows.push({
            label: `<span class="row" style="gap:6px"><i data-lucide="${item.icon}" class="i-sm"></i>${item.label}</span>`,
            render: r => {
              const has = r.amenities.includes(k);
              return has 
                ? `<span class="yes"><i data-lucide="check" class="i-sm"></i>Có sẵn</span>` 
                : `<span class="no"><i data-lucide="minus" class="i-sm"></i>Không</span>`;
            }
          });
        });

        tbody.innerHTML = rows.map(row => `
          <tr>
            <th scope="row">${row.label}</th>
            ${rooms.map(r => `<td>${row.render(r)}</td>`).join("")}
            ${showAddCol ? `<td style="background:var(--c-bg-subtle);text-align:center;color:var(--c-muted);font-style:italic">--</td>` : ''}
          </tr>
        `).join("");

        // Attach delete events
        $$("[data-remove-cmp]").forEach(btn => {
          btn.onclick = () => {
            store.toggleCompare(btn.dataset.removeCmp);
            TSV.updateCounters();
            toast({ type: "info", title: "Đã bỏ phòng khỏi danh sách so sánh" });
            renderTable();
          };
        });

        const colAdd = $("#col-add-more");
        if (colAdd) {
          colAdd.onclick = () => { $("#btn-add-room").click(); };
        }

        refreshIcons();
      }

      $("#btn-clear-all").onclick = () => {
        sessionStorage.setItem("tsv_cmp_cleared", "1");
        store.setCompare([]);
        TSV.updateCounters();
        renderTable();
      };


      // Populate Modal "Add Room"
      const addModal = $("#add-room-dialog");
      const addGrid = $("#available-to-add-grid");
      $("#btn-add-room").onclick = async () => {
        const currentIds = store.compare();
        let available = [];
        try {
          if (window.TSV_API) {
            const res = await TSV_API.PhongTro.timKiem({ soLuong: 20 });
            if (res && res.danhSach) {
              available = res.danhSach
                .map(r => TSV.normalizeRoom(r))
                .filter(r => !currentIds.includes(r.id));
            }
          }
        } catch (e) {
          console.warn("Lỗi tải phòng để so sánh:", e);
        }

        if (available.length === 0) {
          addGrid.innerHTML = `<p class="t-muted" style="grid-column:1/-1">Không còn phòng nào khác trong CSDL để thêm.</p>`;
        } else {
          addGrid.innerHTML = available.map(r => `
            <div class="card card-flat row p-3" style="padding:10px;gap:12px">
              <img src="${img((r.images && r.images[0]) || 1)}" alt="" style="width:70px;height:55px;object-fit:cover;border-radius:3px">
              <div class="grow" style="min-width:0">
                <strong class="t-small t-truncate" style="display:block">${r.title}</strong>
                <span class="t-price t-small">${fmtShort(r.price)}</span> · <span class="t-xs t-muted">${r.area} m²</span>
              </div>
              <button type="button" class="btn btn-secondary btn-sm" data-select-add="${r.id}"><i data-lucide="plus"></i>Chọn</button>
            </div>
          `).join("");

          $$("[data-select-add]").forEach(b => {
            b.onclick = () => {
              store.toggleCompare(b.dataset.selectAdd);
              TSV.updateCounters();
              addModal.close();
              renderTable();
            };
          });
        }
        refreshIcons();
        addModal.showModal();
      };

      initCompare();
    })();