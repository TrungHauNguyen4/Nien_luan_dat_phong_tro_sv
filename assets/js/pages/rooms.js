(async function () {
      const { data: D, roomCard, $, $$, ic, refreshIcons, createMap, fmtVND } = TSV;

      // DOM Elements
      const filterForm = $("#filter-form");
      const roomsGrid = $("#rooms-grid");
      const resultsContainer = $("#results-view-container");
      const fullMapWrap = $("#full-map-wrap");
      const resultsCountEl = $("#results-count");
      const activeFiltersBar = $("#active-filters-bar");
      const activeChips = $("#active-chips");
      const sortSelect = $("#sort-select");
      const paginationEl = $("#results-pagination");
      const areaSelect = $("#filter-area");
      const schoolSelect = $("#filter-school");
      const typesContainer = $("#filter-types-container");
      const amenitiesContainer = $("#filter-amenities-container");

      let currentView = "grid"; // 'grid', 'split', 'map'
      let splitMapInstance = null;
      let fullMapInstance = null;
      let currentPage = 1;
      const pageSize = 12;
      let dynamicSchools = [];
      let dynamicAreas = [];
      let searchSeq = 0;

      function findSchool(id) {
        if (!id) return null;
        return dynamicSchools.find(s => s.id === id) || D.schools.find(s => s.id === id);
      }
      function getSchoolName(sc) {
        if (!sc) return "";
        return sc.tenTruong || sc.name || sc.tenVietTat || sc.short || "";
      }
      function getSchoolShort(sc) {
        if (!sc) return "";
        return sc.tenVietTat || sc.short || sc.tenTruong || sc.name || "";
      }
      function calcHaversineKm(lat1, lon1, lat2, lon2) {
        const R = 6371; // km
        const dLat = (lat2 - lat1) * Math.PI / 180;
        const dLon = (lon2 - lon1) * Math.PI / 180;
        const a = Math.sin(dLat/2) * Math.sin(dLat/2) +
                  Math.cos(lat1 * Math.PI / 180) * Math.cos(lat2 * Math.PI / 180) *
                  Math.sin(dLon/2) * Math.sin(dLon/2);
        const c = 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1-a));
        return Math.round((R * c) * 10) / 10;
      }

      // Nạp danh mục động từ CSDL qua Web API
      try {
        if (window.TSV_API) {
          const [resAreas, resSchools] = await Promise.allSettled([
            TSV_API.DanhMuc.getKhuVuc(),
            TSV_API.DanhMuc.getTruongHoc()
          ]);
          if (resAreas.status === "fulfilled" && resAreas.value && resAreas.value.length) {
            dynamicAreas = resAreas.value;
            areaSelect.innerHTML = '<option value="">Tất cả khu vực</option>' +
              resAreas.value.map(a => `<option value="${a.id}" data-name="${a.tenPhuong}">P. ${a.tenPhuong} (${a.quanHuyen || "Ninh Kiều"})</option>`).join("");
          } else {
            D.areas.forEach(a => {
              areaSelect.insertAdjacentHTML("beforeend", `<option value="${a.name}" data-name="${a.name}">P. ${a.name} (${a.district})</option>`);
            });
          }

          if (resSchools.status === "fulfilled" && resSchools.value && resSchools.value.length) {
            dynamicSchools = resSchools.value;
            if (window.TSV && window.TSV.data) window.TSV.data.schools = dynamicSchools;
            schoolSelect.innerHTML = '<option value="">Tất cả trường</option>' +
              resSchools.value.map(s => `<option value="${s.id}">${s.tenTruong}</option>`).join("");
          } else {
            dynamicSchools = D.schools;
            D.schools.forEach(s => {
              schoolSelect.insertAdjacentHTML("beforeend", `<option value="${s.id}">${s.name} (${s.short})</option>`);
            });
          }
        }
      } catch (e) {
        console.warn("Không thể kết nối API danh mục:", e);
      }

      D.types.forEach((t, i) => {
        const id = `type-${i}`;
        typesContainer.insertAdjacentHTML("beforeend", `
          <label class="check" for="${id}">
            <input type="checkbox" id="${id}" name="types" value="${t}">
            <span>${t}</span>
          </label>
        `);
      });

      Object.entries(D.amenities).forEach(([k, item]) => {
        const id = `amenity-${k}`;
        amenitiesContainer.insertAdjacentHTML("beforeend", `
          <label class="check" for="${id}">
            <input type="checkbox" id="${id}" name="amenities" value="${k}">
            <span><i data-lucide="${item.icon}" class="i-sm" style="vertical-align:middle;margin-right:4px"></i>${item.label}</span>
          </label>
        `);
      });

      // Parse initial query params from URL
      const urlParams = new URLSearchParams(window.location.search);
      const areaParam = urlParams.get("area");
      if (areaParam) {
        const matchedArea = dynamicAreas.find(a => a.id === areaParam || a.tenPhuong === areaParam);
        areaSelect.value = matchedArea ? matchedArea.id : areaParam;
      }
      if (urlParams.get("school")) schoolSelect.value = urlParams.get("school");
      if (urlParams.get("type")) {
        const t = $(`input[name="types"][value="${urlParams.get("type")}"]`);
        if (t) t.checked = true;
      }
      if (urlParams.get("amenity")) {
        const a = $(`input[name="amenities"][value="${urlParams.get("amenity")}"]`);
        if (a) a.checked = true;
      }
      if (urlParams.get("price")) {
        const [min, max] = urlParams.get("price").split("-");
        if (min) $("#filter-min-price").value = min;
        if (max) $("#filter-max-price").value = max;
      }
      if (urlParams.get("sort")) sortSelect.value = urlParams.get("sort");
      if (urlParams.get("view")) currentView = urlParams.get("view");

      // Xử lý gửi form bộ lọc khi người dùng nhấn nút "Áp dụng bộ lọc" hoặc Enter
      filterForm.addEventListener("submit", (e) => {
        e.preventDefault();
        currentPage = 1;
        updateResults();
      });

      // Nút áp dụng trên mobile drawer
      const mobileApplyBtn = $("#mobile-apply-btn") || $('[data-drawer-close][type="button"].btn-primary');
      if (mobileApplyBtn) {
        mobileApplyBtn.addEventListener("click", () => {
          currentPage = 1;
          updateResults();
        });
      }

      // Khi đổi sắp xếp thì cập nhật lại thứ tự
      sortSelect.addEventListener("change", () => { updateResults(); });

      // Quick price chips: điền giá vào ô nhập và kích hoạt bộ lọc
      $$("[data-quick-price]").forEach(btn => {
        btn.addEventListener("click", () => {
          const [min, max] = btn.dataset.quickPrice.split("-");
          $("#filter-min-price").value = min || "";
          $("#filter-max-price").value = max || "";
          $$("[data-quick-price]").forEach(b => b.classList.remove("chip--active", "is-active"));
          btn.classList.add("chip--active", "is-active");
          currentPage = 1;
          updateResults();
        });
      });

      const resetBottomBtn = $("#reset-desktop-filters-bottom");
      if (resetBottomBtn) resetBottomBtn.onclick = () => { resetFilters(); };
      const mobileResetBtn = $("#mobile-reset-btn");
      if (mobileResetBtn) mobileResetBtn.onclick = () => { resetFilters(); };

      function switchView(view) {
        currentView = view;
        const isMap = view === "map";

        if (isMap) {
          document.title = "Bản đồ phòng trọ sinh viên — Trọ Sinh Viên";
          const breadcrumbCur = $("#breadcrumb-current");
          if (breadcrumbCur) breadcrumbCur.textContent = "Bản đồ phòng trọ";
          $("#page-heading").textContent = "Bản đồ phòng trọ sinh viên";
          resultsContainer.style.display = "none";
          fullMapWrap.style.display = "block";
          paginationEl.style.display = "none";
          if (fullMapInstance && typeof fullMapInstance.getLeafletInstance === "function") {
            setTimeout(() => fullMapInstance.getLeafletInstance()?.invalidateSize(), 150);
          }
        } else {
          document.title = "Danh sách phòng trọ — Tìm kiếm & Lọc — Trọ Sinh Viên";
          const breadcrumbCur = $("#breadcrumb-current");
          if (breadcrumbCur) breadcrumbCur.textContent = "Tìm kiếm phòng trọ";
          resultsContainer.style.display = "block";
          resultsContainer.className = "";
          resultsContainer.innerHTML = `<div class="results-grid" id="rooms-grid"></div>`;
          fullMapWrap.style.display = "none";
          paginationEl.style.display = "flex";
        }
        updateResults();
      }

      function getFilterState() {
        const q = ($("#filter-keyword").value || "").trim().toLowerCase();
        const minPrice = parseFloat($("#filter-min-price").value) || 0;
        const maxPrice = parseFloat($("#filter-max-price").value) || Infinity;
        const ward = areaSelect.value;
        const school = schoolSelect.value;
        const maxDist = parseFloat($("#filter-distance").value) || Infinity;
        const minArea = parseFloat($("#filter-min-area").value) || 0;
        const types = $$('input[name="types"]:checked').map(cb => cb.value);
        const amenities = $$('input[name="amenities"]:checked').map(cb => cb.value);
        const sort = sortSelect.value;

        return { q, minPrice, maxPrice, ward, school, maxDist, minArea, types, amenities, sort };
      }

      function filterAndSortRooms(filters) {
        let results = allRooms.filter(r => {
          if (filters.q) {
            const hitTitle = r.title.toLowerCase().includes(filters.q);
            const hitWard = r.ward.toLowerCase().includes(filters.q);
            if (!hitTitle && !hitWard) return false;
          }
          if (r.price < filters.minPrice) return false;
          if (r.price > filters.maxPrice) return false;
          if (filters.ward && r.ward !== filters.ward) return false;
          if (filters.school) {
            const sc = findSchool(filters.school);
            const scName = getSchoolName(sc).toLowerCase();
            const scShort = getSchoolShort(sc).toLowerCase();
            const rSchoolId = (r.schoolId || "").toLowerCase();
            const rSchool = (r.school || "").toLowerCase();
            const rSchoolName = (r.schoolName || "").toLowerCase();

            const matchSchool = (rSchoolId && rSchoolId === filters.school.toLowerCase()) ||
                                (rSchool && rSchool === filters.school.toLowerCase()) ||
                                (scShort && (rSchool === scShort || rSchoolName.includes(scShort))) ||
                                (scName && (rSchoolName.includes(scName) || scName.includes(rSchoolName)));

            if (filters.maxDist < Infinity) {
              let dist = r.distance;
              const sLat = sc ? (sc.viDo ?? sc.lat) : null;
              const sLng = sc ? (sc.kinhDo ?? sc.lng) : null;
              const rLat = r.lat ?? r.viDo;
              const rLng = r.lng ?? r.kinhDo;
              if (sLat != null && sLng != null && rLat != null && rLng != null) {
                dist = calcHaversineKm(sLat, sLng, rLat, rLng);
              }
              if (dist > filters.maxDist && !matchSchool) return false;
            } else {
              if (!matchSchool) return false;
            }
          }
          if (filters.minArea && r.area < filters.minArea) return false;
          if (filters.types.length && !filters.types.includes(r.type)) return false;
          if (filters.amenities.length) {
            const hasAll = filters.amenities.every(a => r.amenities.includes(a));
            if (!hasAll) return false;
          }
          return true;
        });

        // Sắp xếp
        if (filters.sort === "price-asc") results.sort((a, b) => a.price - b.price);
        else if (filters.sort === "price-desc") results.sort((a, b) => b.price - a.price);
        else if (filters.sort === "area-desc") results.sort((a, b) => b.area - a.area);
        else if (filters.sort === "distance-asc") results.sort((a, b) => a.distance - b.distance);
        else if (filters.sort === "newest") results.sort((a, b) => a.posted - b.posted);
        else results.sort((a, b) => b.views - a.views);

        return results;
      }

      function renderChips(filters) {
        const chips = [];
        if (filters.q) chips.push({ label: `Từ khóa: "${filters.q}"`, clear: () => $("#filter-keyword").value = "" });
        if (filters.minPrice > 0 || filters.maxPrice < Infinity) {
          const txt = `${filters.minPrice > 0 ? fmtVND(filters.minPrice) : "0 đ"} - ${filters.maxPrice < Infinity ? fmtVND(filters.maxPrice) : "vô cùng"}`;
          chips.push({ label: `Giá: ${txt}`, clear: () => { $("#filter-min-price").value = ""; $("#filter-max-price").value = ""; } });
        }
        if (filters.ward) {
          const areaObj = dynamicAreas.find(a => a.id === filters.ward || a.tenPhuong === filters.ward);
          const areaLabel = areaObj ? areaObj.tenPhuong : filters.ward;
          chips.push({ label: `P. ${areaLabel}`, clear: () => areaSelect.value = "" });
        }
        if (filters.school) {
          const sc = findSchool(filters.school);
          const lbl = sc ? (sc.tenTruong || sc.name || sc.tenVietTat || sc.short) : filters.school;
          chips.push({ label: `Gần ${lbl}`, clear: () => { schoolSelect.value = ""; updateResults(); } });
        }
        if (filters.maxDist < Infinity) chips.push({ label: `Trong bán kính ${filters.maxDist} km`, clear: () => $("#filter-distance").value = "" });
        if (filters.minArea) chips.push({ label: `≥ ${filters.minArea} m²`, clear: () => $("#filter-min-area").value = "" });
        filters.types.forEach(t => {
          chips.push({ label: t, clear: () => { const cb = $(`input[name="types"][value="${t}"]`); if (cb) cb.checked = false; } });
        });
        filters.amenities.forEach(a => {
          const am = D.amenities[a];
          chips.push({ label: am ? am.label : a, clear: () => { const cb = $(`input[name="amenities"][value="${a}"]`); if (cb) cb.checked = false; } });
        });

        if (chips.length > 0) {
          activeFiltersBar.style.display = "flex";
          activeChips.innerHTML = chips.map((c, i) => `
            <span class="chip chip-removable">
              ${c.label}
              <button type="button" data-chip-idx="${i}" aria-label="Xóa bộ lọc ${c.label}"><i data-lucide="x"></i></button>
            </span>
          `).join("");
          refreshIcons();

          $$("[data-chip-idx]").forEach(btn => {
            btn.onclick = () => {
              chips[+btn.dataset.chipIdx].clear();
              currentPage = 1;
              updateResults();
            };
          });
        } else {
          activeFiltersBar.style.display = "none";
          activeChips.innerHTML = "";
        }

        const badge = $("#filter-badge");
        if (badge) {
          badge.textContent = chips.length;
          badge.style.display = chips.length ? "inline-block" : "none";
        }
      }

      $("#clear-all-filters").onclick = () => { resetFilters(); };
      $("#reset-desktop-filters").onclick = () => { resetFilters(); };

      function resetFilters() {
        filterForm.reset();
        currentPage = 1;
        updateResults();
      }

      function buildServerParams(filters) {
        const sortMap = {
          "price-asc": "gia_tang",
          "price-desc": "gia_giam",
          "area-desc": "dien_tich_giam",
          "distance-asc": "khoang_cach_tang",
          "newest": "moi_nhat"
        };
        const params = {
          trang: currentView === "map" ? 1 : currentPage,
          soLuong: currentView === "map" ? 100 : pageSize,
          sapXep: sortMap[filters.sort] || "moi_nhat"
        };
        if (filters.q) params.tuKhoa = filters.q;
        if (filters.minPrice > 0) params.giaTu = filters.minPrice;
        if (filters.maxPrice < Infinity) params.giaDen = filters.maxPrice;
        if (filters.minArea > 0) params.dienTichTu = filters.minArea;
        if (filters.ward) params.khuVucId = filters.ward;
        if (filters.school) params.truongHocId = filters.school;
        if (filters.maxDist < Infinity) params.banKinhKm = filters.maxDist;
        if (filters.types.length === 1) params.loaiPhong = filters.types[0];
        if (filters.amenities.length > 0) params.tienIchIds = filters.amenities.join(",");
        return params;
      }

      async function updateResults() {
        const filters = getFilterState();
        renderChips(filters);

        const seq = ++searchSeq;
        let pagedRooms = [];
        let totalCount = 0;
        let totalPages = 1;

        try {
          const res = await TSV_API.PhongTro.timKiem(buildServerParams(filters));
          if (seq !== searchSeq) return;
          if (res && Array.isArray(res.danhSach)) {
            pagedRooms = res.danhSach.map(r => TSV.normalizeRoom(r));
            if (filters.types.length > 1) {
              pagedRooms = pagedRooms.filter(r => filters.types.includes(r.type));
              totalCount = pagedRooms.length;
              totalPages = 1;
            } else {
              totalCount = res.tongSoLuong ?? pagedRooms.length;
              totalPages = res.tongSoTrang || Math.ceil(totalCount / pageSize) || 1;
            }
          }
        } catch (err) {
          if (seq !== searchSeq) return;
          console.warn("Lỗi tìm kiếm phòng:", err);
        }

        const startIdx = (currentPage - 1) * pageSize;
        const results = pagedRooms;

        const schoolObj = findSchool(filters.school);
        const schoolDisplayName = schoolObj ? (schoolObj.tenTruong || schoolObj.name || schoolObj.tenVietTat) : "";
        const areaObj = dynamicAreas.find(a => a.id === filters.ward || a.tenPhuong === filters.ward);
        const wardDisplayName = areaObj ? areaObj.tenPhuong : filters.ward;

        if (currentView === "map") {
          resultsCountEl.textContent = `Tìm thấy ${totalCount} phòng trên bản đồ`;
          $("#page-heading").textContent = wardDisplayName ? `Bản đồ phòng trọ tại P. ${wardDisplayName}` : (schoolDisplayName ? `Bản đồ phòng trọ gần ${schoolDisplayName}` : "Bản đồ phòng trọ sinh viên");
          $("#page-summary").textContent = pagedRooms.length > 0 ? `Hiển thị ${pagedRooms.length} phòng ghim trên bản đồ` : "Không có kết quả";
        } else {
          resultsCountEl.textContent = `Tìm thấy ${totalCount} phòng phù hợp`;
          $("#page-heading").textContent = wardDisplayName ? `Phòng trọ tại P. ${wardDisplayName}` : (schoolDisplayName ? `Phòng trọ gần ${schoolDisplayName}` : "Danh sách phòng trọ");
          $("#page-summary").textContent = totalCount > 0 
            ? `Hiển thị ${startIdx + 1} – ${Math.min(startIdx + pagedRooms.length, totalCount)} trong số ${totalCount} phòng`
            : "Không có kết quả";
        }

        const grid = $("#rooms-grid");
        if (grid) {
          if (pagedRooms.length === 0) {
            grid.innerHTML = `
              <div class="state" style="grid-column:1/-1">
                <div class="state__icon"><i data-lucide="search-x"></i></div>
                <h3>Không tìm thấy phòng phù hợp</h3>
                <p>Không có kết quả nào thỏa mãn tất cả tiêu chí lọc hiện tại. Hãy thử mở rộng tầm giá, đổi khu vực hoặc xóa bớt tiện ích.</p>
                <button type="button" class="btn btn-secondary" id="empty-reset-btn">Đặt lại toàn bộ bộ lọc</button>
              </div>
            `;
            $("#empty-reset-btn")?.addEventListener("click", resetFilters);
          } else {
            grid.innerHTML = pagedRooms.map(r => roomCard(r, { row: currentView === "split" })).join("");
          }
        }

        // Render Pagination Controls
        if (totalPages > 1 && currentView !== "map") {
          paginationEl.innerHTML = `
            <button type="button" class="btn-prev" ${currentPage === 1 ? 'disabled aria-disabled="true"' : ""} aria-label="Trang trước"><i data-lucide="chevron-left"></i></button>
            ${Array.from({ length: totalPages }, (_, i) => i + 1).map(p => `
              <button type="button" class="${p === currentPage ? "is-active" : ""}" ${p === currentPage ? 'aria-current="page"' : ""} data-page-btn="${p}">${p}</button>
            `).join("")}
            <button type="button" class="btn-next" ${currentPage === totalPages ? 'disabled aria-disabled="true"' : ""} aria-label="Trang sau"><i data-lucide="chevron-right"></i></button>
          `;
          $$("[data-page-btn]").forEach(b => {
            b.onclick = () => { currentPage = +b.dataset.pageBtn; updateResults(); window.scrollTo({ top: 180, behavior: "smooth" }); };
          });
          $(".btn-prev", paginationEl).onclick = () => { if (currentPage > 1) { currentPage--; updateResults(); window.scrollTo({ top: 180, behavior: "smooth" }); } };
          $(".btn-next", paginationEl).onclick = () => { if (currentPage < totalPages) { currentPage++; updateResults(); window.scrollTo({ top: 180, behavior: "smooth" }); } };
        } else {
          paginationEl.innerHTML = "";
        }

        // Handle Map Instances
        if (currentView === "split") {
          const splitCont = $("#split-map-container");
          if (splitCont) {
            if (!splitMapInstance) {
              splitMapInstance = createMap(splitCont, {
                rooms: results,
                schools: dynamicSchools,
                onSelect: (roomId) => {
                  const card = $(`[data-room="${roomId}"]`);
                  if (card) card.scrollIntoView({ behavior: "smooth", block: "center" });
                }
              });
            } else {
              if (typeof splitMapInstance.setSchools === "function") splitMapInstance.setSchools(dynamicSchools);
              splitMapInstance.setRooms(results);
            }
          }
        } else if (currentView === "map") {
          const mapEl = $("#full-interactive-map");
          if (mapEl) {
            if (!fullMapInstance) {
              fullMapInstance = createMap(mapEl, {
                rooms: results,
                schools: dynamicSchools,
                onSelect: (roomId) => {}
              });
            } else {
              if (typeof fullMapInstance.setSchools === "function") fullMapInstance.setSchools(dynamicSchools);
              fullMapInstance.setRooms(results);
            }
            if (fullMapInstance && typeof fullMapInstance.getLeafletInstance === "function") {
              setTimeout(() => fullMapInstance.getLeafletInstance()?.invalidateSize(), 150);
            }
          }
        }

        refreshIcons();
      }

      // Clone filters to mobile drawer
      const mobBody = $("#mobile-filter-body");
      if (mobBody) {
        mobBody.innerHTML = filterForm.innerHTML;
        // Sync mobile inputs back to desktop form
        mobBody.addEventListener("input", (e) => {
          const target = e.target;
          const orig = filterForm.querySelector(`[name="${target.name}"]`);
          if (orig) {
            if (target.type === "checkbox") {
              const allMob = Array.from(mobBody.querySelectorAll(`[name="${target.name}"][value="${target.value}"]`));
              const allOrig = Array.from(filterForm.querySelectorAll(`[name="${target.name}"][value="${target.value}"]`));
              allOrig.forEach(cb => cb.checked = target.checked);
            } else {
              orig.value = target.value;
            }
            updateResults();
          }
        });
      }
      $("#mobile-reset-btn").onclick = () => { resetFilters(); if (mobBody) mobBody.innerHTML = filterForm.innerHTML; };

      // Initialize
      switchView(currentView);
    })();