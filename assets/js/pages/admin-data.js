(async function () {
      const { data: D, $, $$, ic, refreshIcons, toast, confirm } = TSV;



      let schools = [];
      let areas = [];
      let amenities = [];

      const catTabs = $("#cat-tabs");
      const catSchools = $("#cat-schools");
      const catAmenities = $("#cat-amenities");
      const catAreas = $("#cat-areas");

      function updateCounts() {
        $("#count-schools").textContent = schools.length;
        $("#count-amenities").textContent = amenities.length;
        $("#count-areas").textContent = areas.length;
      }

      async function loadMasterData() {
        if (typeof TSV_API !== "undefined") {
          // 1. Tải Trường học (Admin API -> Fallback sang Public API)
          try {
            const sRes = await TSV_API.Admin.getTruongHocs();
            const sList = Array.isArray(sRes) ? sRes : (sRes?.duLieu || []);
            if (sList && sList.length) {
              schools = sList.map(s => ({
                id: s.id,
                name: s.tenTruong || s.id,
                short: s.tenVietTat || s.id,
                address: s.diaChi || "",
                lat: s.viDo ?? 10.03,
                lng: s.kinhDo ?? 105.77
              }));
            } else {
              schools = [];
            }
          } catch (e) {
            try {
              const sRes = await TSV_API.DanhMuc.getTruongHoc();
              const sList = Array.isArray(sRes) ? sRes : (sRes?.duLieu || []);
              schools = (sList || []).map(s => ({
                id: s.id,
                name: s.tenTruong || s.id,
                short: s.tenVietTat || s.id,
                address: s.diaChi || "",
                lat: s.viDo ?? 10.03,
                lng: s.kinhDo ?? 105.77
              }));
            } catch (err2) {
              console.warn("Lỗi tải danh mục trường học:", err2);
              schools = [];
            }
          }

          // 2. Tải Tiện ích (Admin API -> Fallback sang Public API)
          try {
            const aRes = await TSV_API.Admin.getTienIchs();
            const aList = Array.isArray(aRes) ? aRes : (aRes?.duLieu || []);
            if (aList && aList.length) {
              amenities = aList.map(a => ({
                id: a.id,
                label: a.tenTienIch || a.id,
                code: a.maTienIch || a.id,
                icon: a.iconName || "check"
              }));
            } else {
              amenities = [];
            }
          } catch (e) {
            try {
              const aRes = await TSV_API.DanhMuc.getTienIch();
              const aList = Array.isArray(aRes) ? aRes : (aRes?.duLieu || []);
              amenities = (aList || []).map(a => ({
                id: a.id,
                label: a.tenTienIch || a.id,
                code: a.maTienIch || a.id,
                icon: a.iconName || "check"
              }));
            } catch (err2) {
              console.warn("Lỗi tải danh mục tiện ích:", err2);
              amenities = [];
            }
          }

          // 3. Tải Khu vực (Admin API -> Fallback sang Public API)
          try {
            const arRes = await TSV_API.Admin.getKhuVucs();
            const arList = Array.isArray(arRes) ? arRes : (arRes?.duLieu || []);
            if (arList && arList.length) {
              areas = arList.map(ar => ({
                id: ar.id,
                name: ar.tenPhuong || ar.id,
                district: ar.quanHuyen || "",
                province: ar.tinhThanh || "Cần Thơ"
              }));
            } else {
              areas = [];
            }
          } catch (e) {
            try {
              const arRes = await TSV_API.DanhMuc.getKhuVuc();
              const arList = Array.isArray(arRes) ? arRes : (arRes?.duLieu || []);
              areas = (arList || []).map(ar => ({
                id: ar.id,
                name: ar.tenPhuong || ar.id,
                district: ar.quanHuyen || "",
                province: ar.tinhThanh || "Cần Thơ"
              }));
            } catch (err2) {
              console.warn("Lỗi tải danh mục khu vực:", err2);
              areas = [];
            }
          }
        }

        if (!schools) schools = [];
        if (!areas) areas = [];
        if (!amenities) amenities = [];

        updateCounts();
        renderSchools();
        renderAmenities();
        renderAreas();
      }

      function renderSchools() {
        $("#schools-table-body").innerHTML = schools.map(s => `
          <tr>
            <td><code class="code">${s.id}</code></td>
            <td>
              <strong>${s.name}</strong>
              ${s.address ? `<div class="t-xs t-muted" style="margin-top:2px">${s.address}</div>` : ''}
            </td>
            <td><span class="badge badge-neutral">${s.short}</span></td>
            <td><code>${s.lat ? `${s.lat.toFixed(4)}, ${s.lng.toFixed(4)}` : `X: ${s.x}%, Y: ${s.y}%`}</code></td>
            <td class="cell-actions" style="text-align:right">
              <button type="button" class="btn btn-ghost btn-icon" data-edit-school="${s.id}" title="Sửa trường"><i data-lucide="pencil"></i></button>
              <button type="button" class="btn btn-ghost btn-icon" data-del-school="${s.id}" style="color:var(--c-error)" title="Xóa trường"><i data-lucide="trash-2"></i></button>
            </td>
          </tr>
        `).join("");

        $$("[data-edit-school]").forEach(b => {
          b.onclick = () => {
            const sid = b.dataset.editSchool;
            const item = schools.find(s => s.id === sid);
            if (item) openDataDialog("school", "edit", item);
          };
        });

        $$("[data-del-school]").forEach(b => {
          b.onclick = async () => {
            const sid = b.dataset.delSchool;
            const ok = await confirm({
              title: "Xác nhận xóa trường học?",
              message: "Xóa trường học sẽ ảnh hưởng đến khoảng cách của các phòng trọ đang liên kết. Hãy chắc chắn trước khi xóa.",
              confirmText: "Xóa trường",
              cancelText: "Hủy",
              tone: "danger"
            });
            if (ok) {
              try {
                if (typeof TSV_API !== "undefined") {
                  await TSV_API.Admin.xoaTruongHoc(sid);
                }
                schools = schools.filter(s => s.id !== sid);
                updateCounts();
                renderSchools();
                toast({ type: "success", title: "Đã xóa trường học thành công!" });
              } catch (err) {
                toast({ type: "error", title: "Lỗi xóa trường học", msg: err.message });
              }
            }
          };
        });
        refreshIcons();
      }

      function renderAmenities() {
        $("#amenities-table-body").innerHTML = amenities.map(a => `
          <tr>
            <td><code class="code">${a.id}</code></td>
            <td><span class="icon-tile is-sage" style="width:34px;height:34px">${ic(a.icon, "i-sm")}</span></td>
            <td>
              <strong>${a.label}</strong>
              <div class="t-xs t-muted" style="margin-top:2px">Mã: <code>${a.code || a.id}</code></div>
            </td>
            <td><span class="badge badge-available">Đang áp dụng</span></td>
            <td class="cell-actions" style="text-align:right">
              <button type="button" class="btn btn-ghost btn-icon" data-edit-amenity="${a.id}" title="Sửa tiện ích"><i data-lucide="pencil"></i></button>
              <button type="button" class="btn btn-ghost btn-icon" data-del-amenity="${a.id}" style="color:var(--c-error)" title="Xóa tiện ích"><i data-lucide="trash-2"></i></button>
            </td>
          </tr>
        `).join("");

        $$("[data-edit-amenity]").forEach(b => {
          b.onclick = () => {
            const aid = b.dataset.editAmenity;
            const item = amenities.find(a => a.id === aid);
            if (item) openDataDialog("amenity", "edit", item);
          };
        });

        $$("[data-del-amenity]").forEach(b => {
          b.onclick = async () => {
            const aid = b.dataset.delAmenity;
            const ok = await confirm({
              title: "Xác nhận xóa tiện ích?",
              message: "Tiện ích này sẽ không còn xuất hiện trong bộ lọc tìm kiếm và bảng kê chi tiết phòng.",
              confirmText: "Xóa tiện ích",
              cancelText: "Hủy",
              tone: "danger"
            });
            if (ok) {
              try {
                if (typeof TSV_API !== "undefined") {
                  await TSV_API.Admin.xoaTienIch(aid);
                }
                amenities = amenities.filter(a => a.id !== aid);
                updateCounts();
                renderAmenities();
                toast({ type: "success", title: "Đã xóa tiện ích thành công!" });
              } catch (err) {
                toast({ type: "error", title: "Lỗi xóa tiện ích", msg: err.message });
              }
            }
          };
        });
        refreshIcons();
      }

      function renderAreas() {
        $("#areas-table-body").innerHTML = areas.map(ar => `
          <tr>
            <td><code class="code">${ar.id}</code></td>
            <td><strong>${ar.name}</strong></td>
            <td>${ar.district || '<span class="t-muted">—</span>'}</td>
            <td>${ar.province || 'Cần Thơ'}</td>
            <td class="cell-actions" style="text-align:right">
              <button type="button" class="btn btn-ghost btn-icon" data-edit-area="${ar.id}" title="Sửa khu vực"><i data-lucide="pencil"></i></button>
              <button type="button" class="btn btn-ghost btn-icon" data-del-area="${ar.id}" style="color:var(--c-error)" title="Xóa khu vực"><i data-lucide="trash-2"></i></button>
            </td>
          </tr>
        `).join("");

        $$("[data-edit-area]").forEach(b => {
          b.onclick = () => {
            const aid = b.dataset.editArea;
            const item = areas.find(a => a.id === aid);
            if (item) openDataDialog("area", "edit", item);
          };
        });

        $$("[data-del-area]").forEach(b => {
          b.onclick = async () => {
            const aid = b.dataset.delArea;
            const ok = await confirm({
              title: "Xác nhận xóa khu vực?",
              message: "Khu vực này sẽ không còn xuất hiện trong thanh tìm kiếm.",
              confirmText: "Xóa khu vực",
              cancelText: "Hủy",
              tone: "danger"
            });
            if (ok) {
              try {
                if (typeof TSV_API !== "undefined") {
                  await TSV_API.Admin.xoaKhuVuc(aid);
                }
                areas = areas.filter(a => a.id !== aid);
                updateCounts();
                renderAreas();
                toast({ type: "success", title: "Đã xóa khu vực thành công!" });
              } catch (err) {
                toast({ type: "error", title: "Lỗi xóa khu vực", msg: err.message });
              }
            }
          };
        });
        refreshIcons();
      }

      // Tab click
      catTabs.addEventListener("click", e => {
        const btn = e.target.closest("button");
        if (btn) {
          $$("#cat-tabs button").forEach(b => {
            b.classList.remove("is-active");
            b.setAttribute("aria-selected", "false");
          });
          btn.classList.add("is-active");
          btn.setAttribute("aria-selected", "true");

          const cat = btn.dataset.cat;
          catSchools.style.display = cat === "schools" ? "block" : "none";
          catAmenities.style.display = cat === "amenities" ? "block" : "none";
          catAreas.style.display = cat === "areas" ? "block" : "none";
        }
      });

      // Quick add & edit modal logic
      const dataDialog = $("#data-input-dialog");
      const dataForm = $("#form-data-input");
      const dataTitle = $("#data-input-title");
      const dataDesc = $("#data-input-desc");
      const btnCloseDataDialog = $("#btn-close-data-dialog");
      const btnCancelDataDialog = $("#btn-cancel-data-dialog");
      const btnSubmitDataDialog = $("#btn-submit-data-dialog");

      const fSchool = $("#fields-school");
      const fAmenity = $("#fields-amenity");
      const fArea = $("#fields-area");

      let currentAddType = null;
      let currentMode = "add"; // "add" | "edit"
      let currentEditId = null;

      const openDataDialog = (type, mode = "add", item = null) => {
        currentAddType = type;
        currentMode = mode;
        currentEditId = item ? item.id : null;

        // Reset manual flags
        delete $("#inp-school-short").dataset.manual;
        delete $("#inp-amenity-code").dataset.manual;

        if (mode === "edit" && item) {
          if (type === "school") {
            dataTitle.textContent = `Chỉnh sửa trường học (${item.short})`;
            dataDesc.textContent = `Cập nhật thông tin mã định danh ${item.id}`;
            $("#inp-school-name").value = item.name;
            $("#inp-school-short").value = item.short;
            $("#inp-school-short").dataset.manual = "true";
            $("#inp-school-address").value = item.address || "";
            $("#inp-school-lat").value = item.lat || 10.4578;
            $("#inp-school-lng").value = item.lng || 105.6324;
          } else if (type === "amenity") {
            dataTitle.textContent = `Chỉnh sửa tiện ích (${item.label})`;
            dataDesc.textContent = `Cập nhật thông tin mã định danh ${item.id}`;
            $("#inp-amenity-name").value = item.label;
            $("#inp-amenity-code").value = item.code || item.id;
            $("#inp-amenity-code").dataset.manual = "true";
            $("#inp-amenity-icon").value = item.icon || "check";
          } else if (type === "area") {
            dataTitle.textContent = `Chỉnh sửa khu vực (${item.name})`;
            dataDesc.textContent = `Cập nhật thông tin mã định danh ${item.id}`;
            $("#inp-area-ward").value = item.name;
            $("#inp-area-district").value = item.district || "";
            $("#inp-area-city").value = item.province || "Cần Thơ";
          }
          btnSubmitDataDialog.innerHTML = `<i data-lucide="check"></i>Lưu thay đổi`;
        } else {
          // Mode ADD
          dataForm.reset();
          if (type === "school") {
            dataTitle.textContent = "Thêm trường đại học mới";
            dataDesc.textContent = "Bổ sung cơ sở đào tạo vào hệ thống mốc bản đồ và bán kính";
            $("#inp-school-lat").value = 10.4578;
            $("#inp-school-lng").value = 105.6324;
          } else if (type === "amenity") {
            dataTitle.textContent = "Thêm tiện ích phòng trọ";
            dataDesc.textContent = "Bổ sung tiện nghi dùng để phân loại và lọc phòng trọ";
            $("#inp-amenity-icon").value = "check";
          } else if (type === "area") {
            dataTitle.textContent = "Thêm Phường / Xã mới";
            dataDesc.textContent = "Bổ sung địa bàn hành chính phục vụ tìm kiếm phòng trọ";
            $("#inp-area-city").value = "TP. Cần Thơ";
          }
          btnSubmitDataDialog.innerHTML = `<i data-lucide="plus"></i>Xác nhận thêm`;
        }

        // Toggle category fields
        fSchool.style.display = type === "school" ? "block" : "none";
        fAmenity.style.display = type === "amenity" ? "block" : "none";
        fArea.style.display = type === "area" ? "block" : "none";

        // Toggle required attributes to match active form
        $("#inp-school-name").required = (type === "school");
        $("#inp-school-short").required = (type === "school");
        $("#inp-amenity-name").required = (type === "amenity");
        $("#inp-amenity-code").required = (type === "amenity");
        $("#inp-area-ward").required = (type === "area");

        dataDialog.showModal();
        if (type === "school") $("#inp-school-name").focus();
        else if (type === "amenity") $("#inp-amenity-name").focus();
        else if (type === "area") $("#inp-area-ward").focus();

        refreshIcons();
      };

      const closeDataDialog = () => {
        dataDialog.close();
        dataForm.reset();
        currentEditId = null;
        currentMode = "add";
      };

      if (btnCloseDataDialog) btnCloseDataDialog.onclick = closeDataDialog;
      if (btnCancelDataDialog) btnCancelDataDialog.onclick = closeDataDialog;

      // Auto slug/short name generator
      $("#inp-school-name").oninput = (e) => {
        if (currentMode === "edit") return;
        const val = e.target.value.trim();
        const shortInp = $("#inp-school-short");
        if (val && !shortInp.dataset.manual) {
          const words = val.split(/\s+/).filter(w => w.length > 0);
          if (words.length > 1) {
            shortInp.value = words.map(w => w[0]).join("").toUpperCase();
          }
        }
      };
      $("#inp-school-short").onchange = () => { $("#inp-school-short").dataset.manual = "true"; };

      $("#inp-amenity-name").oninput = (e) => {
        if (currentMode === "edit") return;
        const val = e.target.value.trim();
        const codeInp = $("#inp-amenity-code");
        if (val && !codeInp.dataset.manual) {
          codeInp.value = val.toLowerCase()
            .normalize("NFD").replace(/[\u0300-\u036f]/g, "")
            .replace(/[đĐ]/g, "d")
            .replace(/[^a-z0-9]+/g, "-")
            .replace(/^-+|-+$/g, "");
        }
      };
      $("#inp-amenity-code").onchange = () => { $("#inp-amenity-code").dataset.manual = "true"; };

      $("#btn-add-school").onclick = () => {
        openDataDialog("school", "add");
      };

      $("#btn-add-amenity").onclick = () => {
        openDataDialog("amenity", "add");
      };

      $("#btn-add-area").onclick = () => {
        openDataDialog("area", "add");
      };

      dataForm.onsubmit = async (e) => {
        e.preventDefault();

        try {
          if (currentAddType === "school") {
            const name = $("#inp-school-name").value.trim();
            const shortName = $("#inp-school-short").value.trim() || name;
            const addr = $("#inp-school-address").value.trim() || "TP. Cần Thơ";
            const lat = parseFloat($("#inp-school-lat").value) || 10.4578;
            const lng = parseFloat($("#inp-school-lng").value) || 105.6324;

            if (currentMode === "edit" && currentEditId) {
              if (typeof TSV_API !== "undefined") {
                await TSV_API.Admin.suaTruongHoc(currentEditId, {
                  tenTruong: name,
                  tenVietTat: shortName,
                  diaChi: addr,
                  viDo: lat,
                  kinhDo: lng
                });
              } else {
                const item = schools.find(s => s.id === currentEditId);
                if (item) {
                  item.name = name; item.short = shortName; item.address = addr; item.lat = lat; item.lng = lng;
                }
              }
              toast({ type: "success", title: "Đã cập nhật trường đại học thành công!" });
            } else {
              if (typeof TSV_API !== "undefined") {
                await TSV_API.Admin.taoTruongHoc({
                  tenTruong: name,
                  tenVietTat: shortName,
                  diaChi: addr,
                  viDo: lat,
                  kinhDo: lng
                });
              } else {
                schools.push({ id: `th-${Date.now().toString().slice(-4)}`, name, short: shortName, address: addr, lat, lng });
              }
              toast({ type: "success", title: "Đã thêm trường đại học mới!" });
            }

          } else if (currentAddType === "amenity") {
            const name = $("#inp-amenity-name").value.trim();
            const code = $("#inp-amenity-code").value.trim() || ("ti-" + Date.now().toString().slice(-4));
            const icon = $("#inp-amenity-icon").value || "check";

            if (currentMode === "edit" && currentEditId) {
              if (typeof TSV_API !== "undefined") {
                await TSV_API.Admin.suaTienIch(currentEditId, {
                  tenTienIch: name,
                  maTienIch: code,
                  iconName: icon
                });
              } else {
                const item = amenities.find(a => a.id === currentEditId);
                if (item) { item.label = name; item.code = code; item.icon = icon; }
              }
              toast({ type: "success", title: "Đã cập nhật tiện ích thành công!" });
            } else {
              if (typeof TSV_API !== "undefined") {
                await TSV_API.Admin.taoTienIch({
                  tenTienIch: name,
                  maTienIch: code,
                  iconName: icon
                });
              } else {
                amenities.push({ id: `ti-${Date.now().toString().slice(-4)}`, label: name, code, icon });
              }
              toast({ type: "success", title: "Đã thêm tiện ích phòng mới!" });
            }

          } else if (currentAddType === "area") {
            const ward = $("#inp-area-ward").value.trim();
            const dist = $("#inp-area-district").value.trim();
            const city = $("#inp-area-city").value.trim() || "Cần Thơ";

            if (currentMode === "edit" && currentEditId) {
              if (typeof TSV_API !== "undefined") {
                await TSV_API.Admin.suaKhuVuc(currentEditId, {
                  tenPhuong: ward,
                  quanHuyen: dist,
                  tinhThanh: city
                });
              } else {
                const item = areas.find(a => a.id === currentEditId);
                if (item) { item.name = ward; item.district = dist; item.province = city; }
              }
              toast({ type: "success", title: "Đã cập nhật khu vực thành công!" });
            } else {
              if (typeof TSV_API !== "undefined") {
                await TSV_API.Admin.taoKhuVuc({
                  tenPhuong: ward,
                  quanHuyen: dist,
                  tinhThanh: city
                });
              } else {
                areas.push({ id: `kv-${Date.now().toString().slice(-4)}`, name: ward, district: dist, province: city });
              }
              toast({ type: "success", title: "Đã thêm đơn vị hành chính mới!" });
            }
          }

          closeDataDialog();
          await loadMasterData();
        } catch (err) {
          toast({ type: "error", title: "Lỗi lưu dữ liệu", msg: err.message });
        }
      };

      await loadMasterData();
    })();