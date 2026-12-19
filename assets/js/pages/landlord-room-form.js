(async function () {
      const { data: D, $, $$, ic, esc, refreshIcons, createMap, validateForm, toast, confirm, img } = TSV;

      let isDirty = false;
      let selectedPhotos = []; // Không dùng mock ảnh khi tạo mới

      const form = $("#room-form");
      const wardSelect = $("#sel-ward");
      const districtInput = $("#sel-district");
      const schoolSelect = $("#sel-near-school");
      const amenGrid = $("#amenity-pick-grid");
      const photoGrid = $("#photo-preview-grid");

      // Check edit mode via URL params (?id=P001)
      const urlParams = new URLSearchParams(window.location.search);
      const editId = urlParams.get("id");
      const isEditMode = Boolean(editId);
      let existingRoom = null;

      // 1. Tải danh mục động (Khu vực, Trường học, Tiện ích) từ API thật
      let dbAreas = [];
      let dbSchools = [];
      let dbAmenities = [];

      try {
        if (window.TSV_API) {
          const [resAreas, resSchools, resAmenities] = await Promise.allSettled([
            TSV_API.DanhMuc.getKhuVuc(),
            TSV_API.DanhMuc.getTruongHoc(),
            TSV_API.DanhMuc.getTienIch()
          ]);
          if (resAreas.status === "fulfilled") {
            const v = resAreas.value;
            dbAreas = Array.isArray(v) ? v : (v?.duLieu || v?.DuLieu || []);
          }
          if (resSchools.status === "fulfilled") {
            const v = resSchools.value;
            dbSchools = Array.isArray(v) ? v : (v?.duLieu || v?.DuLieu || []);
          }
          if (resAmenities.status === "fulfilled") {
            const v = resAmenities.value;
            dbAmenities = Array.isArray(v) ? v : (v?.duLieu || v?.DuLieu || []);
          }
        }
      } catch (err) {
        console.warn("Không tải được danh mục từ API:", err);
      }

      const customWardInput = $("#inp-custom-ward");

      // Populate wardSelect: luôn cho phép chọn khu vực có sẵn hoặc tự nhập khu vực khác
      const customOptionHtml = '<option value="__custom__">-- Khác (Tự nhập Phường/Xã hoặc lấy từ bản đồ) --</option>';
      if (!dbAreas || dbAreas.length === 0) {
        wardSelect.innerHTML = '<option value="">-- Chọn hoặc tự nhập khu vực --</option>' + customOptionHtml;
      } else {
        wardSelect.innerHTML = '<option value="">-- Chọn Phường / Xã / Khu vực --</option>' +
          dbAreas.map(a => {
            const areaLabel = a.tenPhuong || a.name;
            const subLabel = a.quanHuyen || a.tinhThanh || "";
            return `<option value="${a.id}" data-name="${areaLabel}" data-district="${a.quanHuyen || ''}" data-province="${a.tinhThanh || ''}">${areaLabel} ${subLabel ? `(${subLabel})` : ''}</option>`;
          }).join("") + customOptionHtml;
      }

      // Tự động cập nhật Quận / Huyện / Tỉnh thành khi chọn Phường / Xã hoặc mở chế độ tự nhập
      wardSelect.onchange = () => {
        const opt = wardSelect.options[wardSelect.selectedIndex];
        if (wardSelect.value === "__custom__") {
          if (customWardInput) customWardInput.style.display = "block";
          if (districtInput) {
            districtInput.readOnly = false;
            districtInput.placeholder = "VD: TP. Cao Lãnh - Đồng Tháp";
          }
          return;
        }
        if (customWardInput) customWardInput.style.display = "none";
        if (districtInput) {
          districtInput.readOnly = true;
          districtInput.placeholder = "Tự động theo khu vực hoặc tự nhập";
        }
        if (opt && opt.value) {
          const d = opt.dataset.district || "";
          const p = opt.dataset.province || "";
          if (districtInput) {
            districtInput.value = [d, p].filter(Boolean).join(" - ") || d || p || "";
          }
        } else {
          if (districtInput) districtInput.value = "";
        }
      };

      // Populate schoolSelect: KHÔNG sử dụng mock data fallback nếu CSDL trống
      if (!dbSchools || dbSchools.length === 0) {
        schoolSelect.innerHTML = '<option value="">-- Chưa có dữ liệu trường học (Vui lòng cấu hình tại trang Quản trị) --</option>';
      } else {
        schoolSelect.innerHTML = '<option value="">-- Chọn Trường học gần nhất --</option>' +
          dbSchools.map(s => {
            const code = s.tenVietTat || s.short ? ` (${s.tenVietTat || s.short})` : '';
            return `<option value="${s.id}">${s.tenTruong || s.name}${code}</option>`;
          }).join("");
      }

      // 2. Tải thông tin phòng cần sửa từ API Chủ trọ (nếu ở chế độ chỉnh sửa)
      if (isEditMode && window.TSV_API && TSV_API.isAuthenticated()) {
        try {
          const res = await TSV_API.ChuTro.getChiTietPhong(editId);
          existingRoom = res?.duLieu || res;
        } catch (e) {
          console.warn("Lỗi tải thông tin phòng cần sửa từ API Chủ trọ:", e);
        }
      }

      // 3. Populate Amenities: Chỉ lấy tiện ích khi sửa phòng, tạo mới không tích sẵn mock data
      const activeAmenitySet = new Set();
      if (existingRoom) {
        if (Array.isArray(existingRoom.danhSachTienIchIds)) {
          existingRoom.danhSachTienIchIds.forEach(x => x && activeAmenitySet.add(String(x).toLowerCase()));
        }
        if (Array.isArray(existingRoom.danhSachTienIch)) {
          existingRoom.danhSachTienIch.forEach(x => {
            if (x?.id) activeAmenitySet.add(String(x.id).toLowerCase());
            if (x?.maTienIch) activeAmenitySet.add(String(x.maTienIch).toLowerCase());
            if (x?.tenTienIch) activeAmenitySet.add(String(x.tenTienIch).toLowerCase());
          });
        }
        if (Array.isArray(existingRoom.amenities)) {
          existingRoom.amenities.forEach(x => x && activeAmenitySet.add(String(x).toLowerCase()));
        }
      }

      const amenityListToRender = dbAmenities.length > 0 ? dbAmenities.map(a => ({
        id: a.id,
        slug: a.maTienIch || a.id,
        label: a.tenTienIch,
        icon: a.iconName || "check"
      })) : Object.entries(D.amenities).map(([k, item]) => ({ id: k, slug: k, label: item.label, icon: item.icon }));

      amenGrid.innerHTML = amenityListToRender.map(item => {
        const isChecked = activeAmenitySet.has(String(item.id).toLowerCase()) ||
                          activeAmenitySet.has(String(item.slug).toLowerCase()) ||
                          activeAmenitySet.has(String(item.label).toLowerCase());
        return `
          <div class="role-option">
            <input type="checkbox" id="am-${item.slug}" name="amenities" value="${item.id}" ${isChecked ? "checked" : ""}>
            <label for="am-${item.slug}">
              <i data-lucide="${item.icon}"></i>
              <strong>${item.label}</strong>
            </label>
          </div>
        `;
      }).join("");

      let isCodeValid = true;
      let codeDebounceTimer = null;

      async function checkRoomCode(code) {
        if (isEditMode) return true;
        const trimmed = (code || "").trim();
        const indicator = $("#room-code-indicator");
        const hint = $("#room-code-hint");

        if (!trimmed || trimmed.length < 3) {
          if (indicator) indicator.style.display = "none";
          if (hint) {
            hint.textContent = "Mã phòng duy nhất trong danh sách phòng của bạn.";
            hint.style.color = "var(--c-muted)";
          }
          isCodeValid = false;
          return false;
        }

        if (indicator) {
          indicator.style.display = "flex";
          indicator.innerHTML = `<i data-lucide="loader" class="i-sm" style="animation:spin 1s linear infinite;color:var(--c-muted)"></i>`;
          refreshIcons();
        }

        try {
          if (window.TSV_API && TSV_API.isAuthenticated()) {
            const res = await TSV_API.ChuTro.kiemTraMaPhong(trimmed);
            if (res && res.hopLe) {
              isCodeValid = true;
              if (indicator) indicator.innerHTML = `<i data-lucide="circle-check" class="i-sm" style="color:var(--c-success)"></i>`;
              if (hint) {
                hint.textContent = res.thongBao || "Mã phòng hợp lệ và sẵn sàng sử dụng!";
                hint.style.color = "var(--c-success)";
              }
            } else {
              isCodeValid = false;
              if (indicator) indicator.innerHTML = `<i data-lucide="circle-alert" class="i-sm" style="color:var(--c-error)"></i>`;
              if (hint) {
                hint.textContent = (res?.thongBao || "Mã phòng này đã tồn tại.") + (res?.maGoiY ? ` (Gợi ý: ${res.maGoiY})` : "");
                hint.style.color = "var(--c-error)";
              }
            }
          }
        } catch (e) {
          if (indicator) indicator.style.display = "none";
        }
        refreshIcons();
        return isCodeValid;
      }

      async function loadSuggestedCode() {
        if (isEditMode) return;
        if ($("#inp-room-id")?.value?.trim()) return;
        try {
          if (window.TSV_API && TSV_API.isAuthenticated()) {
            const res = await TSV_API.ChuTro.getMaPhongTiepTheo();
            const ma = res?.maGoiY || (res?.duLieu && res.duLieu.maGoiY);
            if (ma && !$("#inp-room-id")?.value?.trim()) {
              $("#inp-room-id").value = ma;
              await checkRoomCode(ma);
            }
          }
        } catch (e) {
          console.warn("Không lấy được mã phòng gợi ý:", e);
        }
      }

      // 4. Nạp đầy đủ 7 nhóm thông tin nếu ở chế độ Chỉnh sửa
      if (isEditMode) {
        const displayCode = existingRoom?.maPhong || editId;
        $("#page-heading-form").textContent = `Chỉnh sửa phòng: ${displayCode}`;
        $("#form-mode-title").textContent = `Chỉnh sửa ${displayCode}`;
        $("#inp-room-id").value = displayCode;
        $("#inp-room-id").readOnly = true;
        if ($("#btn-auto-code")) $("#btn-auto-code").style.display = "none";

        if (existingRoom) {
          // Nhóm 1: Cơ bản
          if (existingRoom.tieuDe || existingRoom.title) $("#inp-room-title").value = existingRoom.tieuDe || existingRoom.title;
          if (existingRoom.loaiPhong || existingRoom.type) $("#sel-room-type").value = existingRoom.loaiPhong || existingRoom.type;
          if (existingRoom.sucChuaToiDa || existingRoom.maxPeople) $("#inp-max-people").value = String(existingRoom.sucChuaToiDa || existingRoom.maxPeople);

          // Nhóm 2: Giá & Chi phí
          if (existingRoom.giaThue || existingRoom.price) $("#inp-price").value = existingRoom.giaThue || existingRoom.price;
          if (existingRoom.dienTich || existingRoom.area) $("#inp-area").value = existingRoom.dienTich || existingRoom.area;
          if (existingRoom.tienCoc !== undefined) {
            $("#sel-deposit").value = existingRoom.tienCoc === 0 ? "0" : (existingRoom.tienCoc > (existingRoom.giaThue || 0) ? "2" : "1");
          }
          if (existingRoom.giaDienKwh !== undefined) $("#inp-cost-electric").value = existingRoom.giaDienKwh;
          if (existingRoom.giaNuocKhoi !== undefined) $("#inp-cost-water").value = existingRoom.giaNuocKhoi;
          if (existingRoom.phiInternetThang !== undefined) $("#inp-cost-net").value = existingRoom.phiInternetThang;
          if (existingRoom.phiDichVuThang !== undefined) $("#inp-cost-service").value = existingRoom.phiDichVuThang;

          // Nhóm 3: Địa chỉ & Vị trí
          if (existingRoom.khuVucId) {
            wardSelect.value = existingRoom.khuVucId;
          } else if (existingRoom.tenPhuong || existingRoom.ward) {
            const wardName = (existingRoom.tenPhuong || existingRoom.ward).toLowerCase();
            const foundOpt = Array.from(wardSelect.options).find(o => o.dataset.name?.toLowerCase() === wardName || o.text.toLowerCase().includes(wardName));
            if (foundOpt) wardSelect.value = foundOpt.value;
          }
          wardSelect.onchange?.();
          if (existingRoom.quanHuyen && districtInput && !districtInput.value) {
            districtInput.value = existingRoom.quanHuyen;
          }

          if (existingRoom.diaChiChiTiet || existingRoom.address) $("#inp-address").value = existingRoom.diaChiChiTiet || existingRoom.address;
          if (existingRoom.truongHocId) schoolSelect.value = existingRoom.truongHocId;
          if (existingRoom.khoangCachTruongKm !== undefined) $("#inp-distance").value = existingRoom.khoangCachTruongKm;

          // Nhóm 6: Album ảnh
          if (existingRoom.danhSachHinhAnh && existingRoom.danhSachHinhAnh.length > 0) {
            selectedPhotos = existingRoom.danhSachHinhAnh.map(h => typeof h === "string" ? h : (h.duongDanAnh || h.url || h));
          } else if (existingRoom.images && existingRoom.images.length > 0) {
            selectedPhotos = [...existingRoom.images];
          }

          // Nhóm 7: Mô tả & Quy định
          if (existingRoom.moTa || existingRoom.description) {
            $("#ta-desc").value = existingRoom.moTa || existingRoom.description;
          }
          if (existingRoom.thoiHanHopDongToiThieuThang) {
            const inpContract = $("#inp-min-contract");
            if (inpContract) inpContract.value = existingRoom.thoiHanHopDongToiThieuThang;
          }
          if (existingRoom.quyDinhGioGiac) {
            const inpCurfew = $("#inp-curfew");
            if (inpCurfew) inpCurfew.value = existingRoom.quyDinhGioGiac;
          }

          // Nhóm 1: Trạng thái phòng & Tin đăng
          const rawSt = String(existingRoom.trangThaiPhong ?? existingRoom.status ?? "").toLowerCase();
          const isActuallyRented = rawSt === "2" || rawSt.includes("dachothue") || rawSt.includes("rented");
          if (isActuallyRented) {
            if ($("#st-rented")) $("#st-rented").checked = true;
            if ($("#st-avail")) $("#st-avail").checked = false;
          } else {
            if ($("#st-avail")) $("#st-avail").checked = true;
            if ($("#st-rented")) $("#st-rented").checked = false;
          }

          const listingSt = existingRoom.trangThaiTinDang;
          if (listingSt === 5 || listingSt === "5" || listingSt === "stopped" || listingSt === "paused" || String(listingSt).toLowerCase().includes("tamdung") || String(listingSt).toLowerCase().includes("taman")) {
            const rPaused = $("#pub-paused");
            if (rPaused) rPaused.checked = true;
          } else {
            const rActive = $("#pub-active");
            if (rActive) rActive.checked = true;
          }

          // Thời hạn tin đăng
          if (existingRoom.soNgayHienThi && $("#sel-listing-duration")) {
            $("#sel-listing-duration").value = String(existingRoom.soNgayHienThi);
          }

          // Cảnh báo tin bị từ chối
          const isRejected = listingSt === 3 || listingSt === "3" || String(listingSt).toLowerCase().includes("tuchoi") || Boolean(existingRoom.lyDoTuChoi);
          const alertRej = $("#alert-room-rejected");
          if (alertRej) {
            if (isRejected) {
              alertRej.style.display = "block";
              if ($("#text-reject-reason")) $("#text-reject-reason").textContent = existingRoom.lyDoTuChoi || "Thông tin không đạt tiêu chuẩn phê duyệt";
              const wrapGuide = $("#wrap-reject-guide");
              const textGuide = $("#text-reject-guide");
              if (existingRoom.ghiChuHuongDanSuaDoi) {
                if (wrapGuide) wrapGuide.style.display = "block";
                if (textGuide) textGuide.textContent = existingRoom.ghiChuHuongDanSuaDoi;
              } else if (wrapGuide) {
                wrapGuide.style.display = "none";
              }
            } else {
              alertRej.style.display = "none";
            }
          }
        }
      } else {
        loadSuggestedCode();
      }

      // Quản lý khóa thông số khi phòng Đã có người thuê
      const stAvail = $("#st-avail");
      const stRented = $("#st-rented");
      const alertLocked = $("#alert-rented-locked");
      const wrapPublish = $("#wrapper-publish-options");

      function updateStatusLockState() {
        const rawSt = String(existingRoom?.trangThaiPhong ?? existingRoom?.status ?? "").toLowerCase();
        const isRentedByData = rawSt === "2" || rawSt.includes("dachothue") || rawSt.includes("rented");
        const isRented = (stRented && stRented.checked) || isRentedByData;

        if (alertLocked) alertLocked.style.display = isRented ? "block" : "none";
        if (wrapPublish) wrapPublish.style.display = isRented ? "none" : "block";

        if (isRented) {
          if (stAvail) {
            stAvail.checked = false;
            stAvail.disabled = true;
          }
          if (stRented) {
            stRented.checked = true;
            stRented.disabled = true;
          }
        } else {
          if (stAvail) stAvail.disabled = false;
          if (stRented) stRented.disabled = false;
        }

        // Làm mờ và vô hiệu hóa tất cả các nút Lưu phòng trọ và Lưu bản nháp (trên đỉnh và thanh cố định dưới đáy)
        const saveBtns = [
          $("#btn-submit-top"),
          $("#btn-submit-bottom"),
          $("#btn-draft-top"),
          $("#btn-draft-bottom"),
          $("#btn-submit-room")
        ].filter(Boolean);

        saveBtns.forEach(btn => {
          btn.disabled = isRented;
          if (isRented) {
            btn.style.opacity = "0.45";
            btn.style.filter = "grayscale(85%)";
            btn.style.cursor = "not-allowed";
            btn.style.pointerEvents = "none";
            btn.title = "Phòng đang có người thuê với hợp đồng hiệu lực. Nút lưu đã bị làm mờ để tránh thay đổi thông tin.";
          } else {
            btn.style.opacity = "";
            btn.style.filter = "";
            btn.style.cursor = "";
            btn.style.pointerEvents = "";
            btn.title = "";
          }
        });

        // Khóa hoặc mở khóa tất cả các trường từ Section 2 đến Section 7
        const formSections = $$("#room-form section:not(#sec-status)");
        formSections.forEach(sec => {
          sec.style.opacity = isRented ? "0.65" : "1";
          sec.style.pointerEvents = isRented ? "none" : "auto";
          sec.querySelectorAll("input, select, textarea, button").forEach(input => {
            input.disabled = isRented;
          });
        });
      }

      if (stAvail) stAvail.addEventListener("change", () => { isDirty = true; updateStatusLockState(); });
      if (stRented) stRented.addEventListener("change", () => { isDirty = true; updateStatusLockState(); });
      updateStatusLockState();

      const inpRoomId = $("#inp-room-id");
      if (inpRoomId) {
        inpRoomId.addEventListener("input", (e) => {
          isDirty = true;
          clearTimeout(codeDebounceTimer);
          codeDebounceTimer = setTimeout(() => {
            checkRoomCode(e.target.value);
          }, 350);
        });
      }

      const btnAutoCode = $("#btn-auto-code");
      if (btnAutoCode) {
        btnAutoCode.onclick = async () => {
          toast({ type: "info", title: "Đang sinh mã mới..." });
          await loadSuggestedCode();
          toast({ type: "success", title: "Đã chọn mã khả dụng!", msg: `Mã: ${$("#inp-room-id").value}` });
        };
      }

      // Render Photo Previews với TSV.img chuẩn hóa URL
      function renderPhotos() {
        photoGrid.innerHTML = selectedPhotos.map((photo, idx) => {
          const raw = (typeof photo === "object" && photo) ? (photo.duongDanAnh || photo.url || photo.duongDan) : photo;
          const src = TSV.img(raw);
          return `
            <div class="photo-item">
              <img src="${src}" alt="Ảnh phòng ${idx + 1}" onerror="this.onerror=null;this.src='assets/img/room-1.jpg'">
              ${idx === 0 ? '<span class="badge badge-accent cover">Ảnh bìa</span>' : ''}
              <button type="button" class="btn btn-ghost btn-icon" data-del-photo="${idx}" aria-label="Xóa ảnh"><i data-lucide="trash-2"></i></button>
            </div>
          `;
        }).join("");

        $$("[data-del-photo]").forEach(btn => {
          btn.onclick = () => {
            selectedPhotos.splice(+btn.dataset.delPhoto, 1);
            isDirty = true;
            renderPhotos();
          };
        });
        refreshIcons();
      }
      renderPhotos();

      // Real Photo Upload & Dropzone Handling
      const dropzone = $("#photo-dropzone");
      const fileInput = $("#file-photo-input");

      async function handleFiles(files) {
        if (!files || !files.length) return;
        const validFiles = Array.from(files).filter(f => f.type.startsWith("image/"));
        if (!validFiles.length) {
          toast({ type: "error", title: "Tệp không hợp lệ", msg: "Vui lòng chọn tệp hình ảnh (JPG, PNG, WebP)." });
          return;
        }

        toast({ type: "info", title: "Đang tải ảnh...", msg: `Đang xử lý ${validFiles.length} ảnh.` });

        try {
          if (window.TSV_API && TSV_API.isAuthenticated()) {
            const res = await TSV_API.ChuTro.uploadAnh(validFiles);
            const urls = res?.duLieu || res?.data || [];
            if (urls.length) {
              urls.forEach(u => selectedPhotos.push(u));
              isDirty = true;
              renderPhotos();
              toast({ type: "success", title: "Tải ảnh thành công!", msg: `Đã nạp ${urls.length} ảnh thực tế vào phòng.` });
              return;
            }
          }
        } catch (err) {
          console.warn("Upload qua API thất bại, chuyển sang đọc Base64:", err);
        }

        // Fallback đọc DataURL trực tiếp (hỗ trợ preview mượt mà)
        let loaded = 0;
        validFiles.forEach(file => {
          const reader = new FileReader();
          reader.onload = (e) => {
            selectedPhotos.push(e.target.result);
            loaded++;
            if (loaded === validFiles.length) {
              isDirty = true;
              renderPhotos();
              toast({ type: "success", title: "Đã thêm ảnh", msg: `Đã nạp ${loaded} ảnh vào album phòng.` });
            }
          };
          reader.readAsDataURL(file);
        });
      }

      dropzone.onclick = () => fileInput.click();
      dropzone.ondragover = (e) => { e.preventDefault(); dropzone.classList.add("is-drag"); };
      dropzone.ondragleave = () => dropzone.classList.remove("is-drag");
      dropzone.ondrop = (e) => {
        e.preventDefault();
        dropzone.classList.remove("is-drag");
        if (e.dataTransfer && e.dataTransfer.files) {
          handleFiles(e.dataTransfer.files);
        }
      };
      fileInput.onchange = () => {
        if (fileInput.files) {
          handleFiles(fileInput.files);
          fileInput.value = "";
        }
      };

      // Real Leaflet Map Picker & Distance Calculation
      function calcHaversineKm(lat1, lon1, lat2, lon2) {
        const R = 6371;
        const dLat = (lat2 - lat1) * Math.PI / 180;
        const dLon = (lon2 - lon1) * Math.PI / 180;
        const a = Math.sin(dLat/2) * Math.sin(dLat/2) +
                  Math.cos(lat1 * Math.PI / 180) * Math.cos(lat2 * Math.PI / 180) *
                  Math.sin(dLon/2) * Math.sin(dLon/2);
        const c = 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1-a));
        return Math.round(R * c * 10) / 10;
      }

      let pinLat = existingRoom?.viDo || 10.0299;
      let pinLng = existingRoom?.kinhDo || 105.7706;

      const coordLatEl = $("#coord-lat");
      const coordLngEl = $("#coord-lng");
      if (coordLatEl) coordLatEl.textContent = pinLat.toFixed(4);
      if (coordLngEl) coordLngEl.textContent = pinLng.toFixed(4);
      const lnkGgInit = $("#lnk-preview-ggmap");
      if (lnkGgInit) {
        lnkGgInit.href = `https://www.google.com/maps/search/?api=1&query=${pinLat},${pinLng}`;
      }

      function updateDistanceToSchool() {
        const selectedSchoolId = schoolSelect?.value;
        if (!selectedSchoolId) return;
        const schoolObj = dbSchools.find(s => s.id === selectedSchoolId);
        if (schoolObj && schoolObj.viDo && schoolObj.kinhDo) {
          const dist = calcHaversineKm(pinLat, pinLng, schoolObj.viDo, schoolObj.kinhDo);
          if ($("#inp-distance")) {
            $("#inp-distance").value = dist;
          }
        }
      }

      const mapEl = $("#map-picker");
      let leafletMap = null;
      let mapMarker = null;

      function updateCoords(lat, lng) {
        pinLat = lat;
        pinLng = lng;
        if (coordLatEl) coordLatEl.textContent = pinLat.toFixed(4);
        if (coordLngEl) coordLngEl.textContent = pinLng.toFixed(4);
        const lnkGg = $("#lnk-preview-ggmap");
        if (lnkGg) {
          lnkGg.href = `https://www.google.com/maps/search/?api=1&query=${pinLat},${pinLng}`;
        }
        isDirty = true;
        updateDistanceToSchool();
        refreshIcons();
      }

      // Khi chọn trường đại học -> Tự động chuyển khung nhìn bản đồ (flyTo) và tính khoảng cách
      schoolSelect.addEventListener("change", () => {
        const selectedSchoolId = schoolSelect?.value;
        if (!selectedSchoolId) return;
        const schoolObj = dbSchools.find(s => s.id === selectedSchoolId);
        if (schoolObj && schoolObj.viDo && schoolObj.kinhDo) {
          if (leafletMap) {
            leafletMap.flyTo([schoolObj.viDo, schoolObj.kinhDo], 15, { duration: 1.2 });
            if (mapMarker) {
              mapMarker.setLatLng([schoolObj.viDo, schoolObj.kinhDo]);
              updateCoords(schoolObj.viDo, schoolObj.kinhDo);
              if ($("#inp-distance")) $("#inp-distance").value = "0.0";
            }
          }
        } else {
          updateDistanceToSchool();
        }
      });

      // 1. Tiện ích Mở tìm kiếm trực tiếp trên Google Maps
      const btnOpenGgSearch = $("#btn-open-google-search");
      if (btnOpenGgSearch) {
        btnOpenGgSearch.onclick = () => {
          const addressVal = $("#inp-address")?.value.trim();
          const wardOpt = wardSelect.options[wardSelect.selectedIndex];
          const wardName = wardOpt && wardOpt.value ? (wardOpt.dataset.name || "") : "";
          const districtName = wardOpt && wardOpt.value ? (wardOpt.dataset.district || "") : "";
          const provinceName = wardOpt && wardOpt.value ? (wardOpt.dataset.province || "Cần Thơ") : "Cần Thơ";

          const parts = [addressVal, wardName, districtName, provinceName].filter(Boolean);
          const query = parts.length ? parts.join(", ") : "Cần Thơ";
          const url = `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(query)}`;
          window.open(url, "_blank");
          toast({ type: "info", title: "Đã mở Google Maps", msg: "Bạn có thể nhấp chuột phải vào địa điểm trên Google Maps -> Chọn sao chép tọa độ rồi dán vào ô bên dưới." });
        };
      }

      // 2. Tiện ích Dán tọa độ trực tiếp từ Google Maps
      const btnApplyCoords = $("#btn-apply-coords");
      const inpPasteCoords = $("#inp-paste-coords");

      function parseCoordinates(inputStr) {
        if (!inputStr) return null;
        const str = inputStr.trim();

        // 1. Dạng tọa độ địa điểm chính xác từ URL Google Maps: !3d10.420976!4d105.641601
        const matchData3d = str.match(/!3d(-?\d+\.\d+)!4d(-?\d+\.\d+)/);
        if (matchData3d) {
          const lat = parseFloat(matchData3d[1]);
          const lng = parseFloat(matchData3d[2]);
          if (!isNaN(lat) && !isNaN(lng) && lat >= -90 && lat <= 90 && lng >= -180 && lng <= 180) {
            return { lat, lng };
          }
        }

        // 2. Dạng link Google Maps: ...@10.4197661,105.6431562... hoặc ?q=10.4197661,105.6431562
        const matchAt = str.match(/@(-?\d+\.\d+),(-?\d+\.\d+)/);
        if (matchAt) {
          const lat = parseFloat(matchAt[1]);
          const lng = parseFloat(matchAt[2]);
          if (!isNaN(lat) && !isNaN(lng) && lat >= -90 && lat <= 90 && lng >= -180 && lng <= 180) {
            return { lat, lng };
          }
        }

        const matchQ = str.match(/[?&]q=(-?\d+\.\d+),(-?\d+\.\d+)/);
        if (matchQ) {
          const lat = parseFloat(matchQ[1]);
          const lng = parseFloat(matchQ[2]);
          if (!isNaN(lat) && !isNaN(lng) && lat >= -90 && lat <= 90 && lng >= -180 && lng <= 180) {
            return { lat, lng };
          }
        }

        // 3. Dạng văn bản: "10.4197661, 105.6431562" hoặc "10.4197661 105.6431562"
        const matchCoords = str.match(/(-?\d+\.\d+)[,\s]+(-?\d+\.\d+)/);
        if (matchCoords) {
          const lat = parseFloat(matchCoords[1]);
          const lng = parseFloat(matchCoords[2]);
          if (!isNaN(lat) && !isNaN(lng) && lat >= -90 && lat <= 90 && lng >= -180 && lng <= 180) {
            return { lat, lng };
          }
        }

        return null;
      }

      async function reverseGeocodeFromCoords(lat, lng, forceAddress = false) {
        try {
          const res = await fetch(`https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat=${encodeURIComponent(lat)}&lon=${encodeURIComponent(lng)}&accept-language=vi`);
          if (!res.ok) return;
          const data = await res.json();
          const addr = data?.address || {};

          const wardName = addr.suburb || addr.quarter || addr.village || addr.town || addr.hamlet || "";
          const districtName = addr.city_district || addr.county || addr.town || addr.city || "";
          const provinceName = addr.state || (addr.city && addr.city !== districtName ? addr.city : "") || "";

          if (wardName) {
            const normWard = wardName.toLowerCase();
            const matchedOpt = Array.from(wardSelect.options).find(o => {
              if (!o.value || o.value === "__custom__") return false;
              const n = (o.dataset.name || "").toLowerCase();
              return n && (n === normWard || normWard.includes(n) || n.includes(normWard));
            });

            if (matchedOpt) {
              wardSelect.value = matchedOpt.value;
              wardSelect.onchange?.();
            } else {
              wardSelect.value = "__custom__";
              wardSelect.onchange?.();
              if (customWardInput) customWardInput.value = wardName;
              if (districtInput) {
                districtInput.value = [districtName, provinceName].filter(Boolean).join(" - ");
              }
            }
          } else if (districtName || provinceName) {
            wardSelect.value = "__custom__";
            wardSelect.onchange?.();
            if (districtInput) {
              districtInput.value = [districtName, provinceName].filter(Boolean).join(" - ");
            }
          }

          const addrInp = $("#inp-address");
          if (addrInp && (forceAddress || !addrInp.value.trim())) {
            const road = [addr.house_number, addr.road].filter(Boolean).join(" ").trim();
            if (road) addrInp.value = road;
            else if (data?.display_name) {
              addrInp.value = data.display_name.split(",").slice(0, 2).join(", ").trim();
            }
          }
        } catch (err) {
          console.warn("Reverse geocoding không khả dụng:", err);
        }
      }

      const btnReverseGeocode = $("#btn-reverse-geocode");
      if (btnReverseGeocode) {
        btnReverseGeocode.onclick = async () => {
          btnReverseGeocode.disabled = true;
          await reverseGeocodeFromCoords(pinLat, pinLng, true);
          btnReverseGeocode.disabled = false;
          toast({ type: "info", title: "Đã cập nhật địa chỉ theo ghim bản đồ", msg: "Bạn có thể giữ nguyên hoặc chỉnh lại tên riêng nhà trọ." });
        };
      }

      if (btnApplyCoords && inpPasteCoords) {
        btnApplyCoords.onclick = () => {
          const raw = inpPasteCoords.value.trim();
          if (!raw) {
            toast({ type: "warning", title: "Chưa có tọa độ", msg: "Vui lòng dán tọa độ hoặc link Google Maps vào ô nhập." });
            inpPasteCoords.focus();
            return;
          }

          const parsed = parseCoordinates(raw);
          if (!parsed) {
            toast({ type: "error", title: "Định dạng không hợp lệ", msg: "Không tìm thấy cặp số tọa độ (Vĩ độ, Kinh độ) hợp lệ trong nội dung dán." });
            return;
          }

          if (leafletMap && mapMarker) {
            leafletMap.flyTo([parsed.lat, parsed.lng], 16, { duration: 1.2 });
            mapMarker.setLatLng([parsed.lat, parsed.lng]);
            updateCoords(parsed.lat, parsed.lng);
            reverseGeocodeFromCoords(parsed.lat, parsed.lng, false);
            toast({ type: "success", title: "Đã ghim vị trí từ Google Maps thành công!", msg: `Tọa độ: ${parsed.lat.toFixed(6)}, ${parsed.lng.toFixed(6)}` });
          } else {
            updateCoords(parsed.lat, parsed.lng);
            reverseGeocodeFromCoords(parsed.lat, parsed.lng, false);
          }
        };

        // Hỗ trợ tự động áp dụng ngay khi Paste
        inpPasteCoords.addEventListener("paste", () => {
          setTimeout(() => {
            if (btnApplyCoords) btnApplyCoords.click();
          }, 100);
        });
      }

      if (typeof L !== "undefined" && mapEl) {
        leafletMap = L.map(mapEl).setView([pinLat, pinLng], 15);

        // Các lớp bản đồ nền tảng Google Maps
        const googleRoadmap = L.tileLayer('https://{s}.google.com/vt/lyrs=m&x={x}&y={y}&z={z}', {
          maxZoom: 20,
          subdomains: ['mt0', 'mt1', 'mt2', 'mt3'],
          attribution: '&copy; Google Maps'
        });

        const googleSatellite = L.tileLayer('https://{s}.google.com/vt/lyrs=y&x={x}&y={y}&z={z}', {
          maxZoom: 20,
          subdomains: ['mt0', 'mt1', 'mt2', 'mt3'],
          attribution: '&copy; Google Maps Satellite'
        });

        const osmLayer = L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
          maxZoom: 19,
          attribution: '&copy; OpenStreetMap'
        });

        googleRoadmap.addTo(leafletMap);

        L.control.layers({
          "Google Maps (Đường bộ)": googleRoadmap,
          "Google Maps (Vệ tinh)": googleSatellite,
          "OpenStreetMap": osmLayer
        }, null, { position: 'topright' }).addTo(leafletMap);

        const customPinIcon = L.divIcon({
          className: "leaflet-custom-pin",
          html: `<div style="background:#dc2626;color:#fff;width:34px;height:34px;border-radius:50%;display:flex;align-items:center;justify-content:center;box-shadow:0 3px 10px rgba(0,0,0,0.35);border:2px solid #fff;font-size:16px"><i data-lucide="map-pin" style="width:18px;height:18px"></i></div>`,
          iconSize: [34, 34],
          iconAnchor: [17, 34]
        });

        mapMarker = L.marker([pinLat, pinLng], { draggable: true, icon: customPinIcon }).addTo(leafletMap);

        mapMarker.on("dragend", (e) => {
          const pos = e.target.getLatLng();
          updateCoords(pos.lat, pos.lng);
          reverseGeocodeFromCoords(pos.lat, pos.lng, false);
        });

        leafletMap.on("click", (e) => {
          mapMarker.setLatLng(e.latlng);
          updateCoords(e.latlng.lat, e.latlng.lng);
          reverseGeocodeFromCoords(e.latlng.lat, e.latlng.lng, false);
        });

        // Add markers for all schools with School Code Badge
        dbSchools.forEach(s => {
          if (s.viDo && s.kinhDo) {
            const scIcon = L.divIcon({
              className: "leaflet-school-pin",
              html: `<div style="background:#2563eb;color:#fff;padding:2px 7px;border-radius:10px;font-size:11px;font-weight:700;box-shadow:0 2px 6px rgba(0,0,0,0.3);border:1px solid #fff;white-space:nowrap">${s.tenVietTat || s.short || s.tenTruong}</div>`,
              iconAnchor: [15, 10]
            });
            const schoolLabel = `${s.tenTruong}${s.tenVietTat ? ` (${s.tenVietTat})` : ''}`;
            L.marker([s.viDo, s.kinhDo], { icon: scIcon }).addTo(leafletMap).bindTooltip(schoolLabel);
          }
        });

        setTimeout(() => { leafletMap.invalidateSize(); refreshIcons(); }, 400);
      } else {
        createMap(mapEl, {
          rooms: [{ id: editId || "NEW", title: "Vị trí đang chọn", price: 2000000, viDo: pinLat, kinhDo: pinLng, status: "available", images: [1] }],
          legend: false
        });
      }

      // Track Form Changes (Dirty state)
      function markDirty() {
        isDirty = true;
        const hint = $("#unsaved-hint");
        if (hint && !hint.textContent.includes("chưa được lưu")) {
          hint.innerHTML = `<i data-lucide="circle-alert" class="i-sm" style="vertical-align:middle;margin-right:2px"></i>Thay đổi chưa được lưu`;
          refreshIcons();
        }
      }
      form.addEventListener("input", markDirty);
      form.addEventListener("change", markDirty);

      // Side Navigation Highlighting on Scroll
      const sections = $$(".form-section");
      const navLinks = $$("#form-nav-links a");

      window.addEventListener("scroll", () => {
        let current = "";
        sections.forEach(sec => {
          const top = sec.offsetTop - 120;
          if (window.scrollY >= top) current = sec.getAttribute("id");
        });
        navLinks.forEach(link => {
          link.classList.toggle("is-active", link.dataset.secTarget === current);
        });
      });

      // Handle Form Submit
      form.onsubmit = async (e) => {
        e.preventDefault();
        const valid = validateForm(form);
        if (!valid) {
          toast({ type: "error", title: "Thông tin chưa hợp lệ", msg: "Vui lòng kiểm tra lại các trường được đánh dấu đỏ." });
          return;
        }

        const roomCode = isEditMode ? editId : $("#inp-room-id")?.value.trim();
        if (!isEditMode) {
          if (!roomCode) {
            toast({ type: "error", title: "Thiếu mã phòng", msg: "Vui lòng nhập mã phòng hoặc bấm 'Tự tạo mã'." });
            $("#inp-room-id")?.focus();
            return;
          }
          if (!isCodeValid) {
            toast({ type: "error", title: "Mã phòng không hợp lệ hoặc đã tồn tại", msg: "Vui lòng kiểm tra lại mã phòng hoặc bấm 'Tự tạo mã' để lấy mã mới." });
            $("#inp-room-id")?.focus();
            return;
          }
        }

        const isCustomWard = wardSelect.value === "__custom__";
        const selectedWardOpt = wardSelect.options[wardSelect.selectedIndex];
        let selectedWardId = isCustomWard ? null : (wardSelect.value || null);
        let selectedWardName = "";
        let selectedDistrict = "";
        let selectedProvince = "";

        if (isCustomWard) {
          selectedWardName = customWardInput?.value.trim() || "";
          if (!selectedWardName) {
            toast({ type: "warning", title: "Thiếu thông tin Phường / Xã", msg: "Vui lòng nhập tên Phường / Xã hoặc bấm 'Lấy địa chỉ từ ghim'." });
            customWardInput?.focus();
            return;
          }
          const rawDist = (districtInput?.value || "").trim();
          const distParts = rawDist.split(/\s*[-,]\s*/).filter(Boolean);
          selectedDistrict = distParts[0] || "";
          selectedProvince = distParts.slice(1).join(", ") || "";
        } else {
          selectedWardName = selectedWardOpt ? (selectedWardOpt.dataset.name || selectedWardOpt.text) : "";
          selectedDistrict = selectedWardOpt ? (selectedWardOpt.dataset.district || "") : (districtInput?.value.trim() || "");
          selectedProvince = selectedWardOpt ? (selectedWardOpt.dataset.province || "") : "";
        }

        const selectedAmenities = $$('input[name="amenities"]:checked').map(cb => cb.value);
        const formattedPhotos = selectedPhotos.map(p => typeof p === "string" ? p : `assets/img/room-${p}.jpg`);

        const price = parseFloat($("#inp-price").value) || 0;
        const depositMultiplier = parseFloat($("#sel-deposit")?.value || "1");
        const depositAmount = price * depositMultiplier;

        const payload = {
          maPhong: roomCode,
          id: isEditMode ? editId : undefined,
          tieuDe: $("#inp-room-title").value.trim(),
          loaiPhong: $("#sel-room-type").value,
          sucChuaToiDa: parseInt($("#inp-max-people")?.value || "2"),
          tangLau: 1,
          giaThue: price,
          dienTich: parseFloat($("#inp-area").value) || 0,
          tienCoc: depositAmount,
          giaDienKwh: parseFloat($("#inp-cost-electric")?.value || "0") || 0,
          giaNuocKhoi: parseFloat($("#inp-cost-water")?.value || "0") || 0,
          phiInternetThang: parseFloat($("#inp-cost-net")?.value || "0") || 0,
          phiDichVuThang: parseFloat($("#inp-cost-service")?.value || "0") || 0,
          khuVucId: selectedWardId,
          tenPhuong: selectedWardName,
          quanHuyen: selectedDistrict,
          tinhThanh: selectedProvince,
          diaChiChiTiet: $("#inp-address")?.value.trim() || "",
          truongHocId: schoolSelect.value || null,
          khoangCachTruongKm: parseFloat($("#inp-distance")?.value || "0") || 0,
          kinhDo: pinLng,
          viDo: pinLat,
          tienIchIds: selectedAmenities,
          danhSachTienIchIds: selectedAmenities,
          danhSachHinhAnh: formattedPhotos,
          moTa: $("#ta-desc")?.value.trim() || "",
          thoiHanHopDongToiThieuThang: parseInt($("#inp-min-contract")?.value || "6") || 6,
          quyDinhGioGiac: $("#inp-curfew")?.value?.trim() || "Tự do 24/7",
          trangThaiPhong: $("#st-rented")?.checked ? 2 : 1,
          soNgayHienThi: parseInt($("#sel-listing-duration")?.value || "30") || 30,
          guiDuyetNgay: $("#st-rented")?.checked ? false : ($("#pub-active") ? $("#pub-active").checked : true)
        };

        try {
          if (window.TSV_API && TSV_API.isAuthenticated()) {
            if (isEditMode) {
              const rawSt = String(existingRoom?.trangThaiPhong ?? existingRoom?.status ?? "").toLowerCase();
              const isRentedCheck = rawSt === "2" || rawSt.includes("dachothue") || rawSt.includes("rented") || $("#st-rented")?.checked;
              if (existingRoom && isRentedCheck) {
                toast({
                  type: "error",
                  title: "Phòng đang có người thuê",
                  msg: "Phòng trọ này hiện đang có hợp đồng thuê có hiệu lực. Bạn không được phép chỉnh sửa thông tin phòng."
                });
                return;
              }
              const res = await TSV_API.ChuTro.suaPhongTro(editId, payload);
              if (res && res.thanhCong === false) {
                toast({
                  type: "error",
                  title: "Lỗi cập nhật phòng",
                  msg: res.thongBao || "Không thể lưu cập nhật phòng trọ."
                });
                return;
              }
            } else {
              const res = await TSV_API.ChuTro.taoPhongTro(payload);
              if (res && res.thanhCong === false) {
                toast({
                  type: "error",
                  title: "Lỗi tạo phòng",
                  msg: (res.thongBao || "Không thể tạo phòng trọ") + (res.maGoiY ? ` (Gợi ý mã: ${res.maGoiY})` : "")
                });
                return;
              }
            }
          }
        } catch (err) {
          console.warn("API phong tro submit error:", err);
          toast({ type: "error", title: "Lỗi kết nối", msg: err.message || "Không thể lưu thông tin phòng." });
          return;
        }

        isDirty = false;
        clearRoomDraft();
        const banner = $("#room-draft-banner");
        if (banner) banner.remove();
        toast({
          type: "success",
          title: existingRoom ? "Đã cập nhật phòng thành công!" : "Đã tạo phòng mới thành công!",
          msg: "Thông tin phòng và tin đăng đã được lưu vào hệ thống."
        });

        setTimeout(() => {
          window.location.href = "landlord-rooms.html";
        }, 1200);
      };

      // Unsaved changes guard
      async function confirmLeave() {
        if (!isDirty) return true;
        return await confirm({
          title: "Rời khỏi biểu mẫu?",
          message: "Các thông tin bạn vừa chỉnh sửa chưa được lưu lại. Bạn có chắc chắn muốn thoát?",
          confirmText: "Rời khỏi",
          cancelText: "Tiếp tục chỉnh sửa",
          tone: "danger"
        });
      }

      $("#btn-cancel-top").onclick = async () => {
        if (await confirmLeave()) window.location.href = "landlord-rooms.html";
      };
      $("#btn-cancel-bottom").onclick = $("#btn-cancel-top").onclick;

      // --- LOGIC LƯU VÀ KHÔI PHỤC BẢN NHÁP PHÒNG TRỌ ---
      function getDraftKey() {
        const user = window.TSV_API && window.TSV_API.getUser();
        const userId = user?.id || user?.Id || "guest";
        return `tsv_room_draft_${userId}`;
      }

      function clearRoomDraft() {
        localStorage.removeItem(getDraftKey());
      }

      function renderDraftBanner(draft) {
        const formLayout = $(".form-layout");
        if (!formLayout) return;

        let banner = $("#room-draft-banner");
        if (!banner) {
          banner = document.createElement("div");
          banner.className = "alert alert-warning mb-4";
          banner.id = "room-draft-banner";
          formLayout.parentNode.insertBefore(banner, formLayout);
        }

        const dateStr = draft.savedAt ? new Date(draft.savedAt).toLocaleString("vi-VN") : "trước đó";
        banner.innerHTML = `
          <i data-lucide="file-clock" class="i-md" style="color:var(--c-accent-700);flex-shrink:0"></i>
          <div style="flex:1">
            <div class="alert-title" style="color:var(--c-accent-700)">Đã tự động khôi phục bản nháp phòng trọ</div>
            <p class="t-small mb-2" style="color:var(--c-text)">
              Dữ liệu biểu mẫu đã được khôi phục từ bản nháp bạn đã lưu vào lúc <strong>${dateStr}</strong>
              ${draft.tieuDe ? `(Tiêu đề: <em>"${esc(draft.tieuDe)}"</em>)` : ""}.
            </p>
            <div class="row" style="gap:8px">
              <button type="button" class="btn btn-secondary btn-sm" id="btn-discard-draft" style="color:var(--c-error)">
                <i data-lucide="trash-2"></i>Xóa bản nháp &amp; Làm mới
              </button>
            </div>
          </div>
        `;
        refreshIcons();

        $("#btn-discard-draft").onclick = async () => {
          clearRoomDraft();
          banner.remove();
          form.reset();
          selectedPhotos = [];
          renderPhotos();
          if (districtInput) districtInput.value = "";
          updateCoords(10.0299, 105.7706);
          if (leafletMap && mapMarker) {
            mapMarker.setLatLng([10.0299, 105.7706]);
            leafletMap.setView([10.0299, 105.7706], 15);
          }
          await loadSuggestedCode();
          isDirty = false;
          const h = $("#unsaved-hint");
          if (h) {
            h.innerHTML = `<i data-lucide="circle-alert" class="i-sm" style="vertical-align:middle;margin-right:2px"></i>Thay đổi chưa được lưu`;
            refreshIcons();
          }
          toast({ type: "info", title: "Đã xóa bản nháp", msg: "Biểu mẫu đã được làm mới sạch sẽ." });
        };
      }

      function saveRoomDraft() {
        const draftKey = getDraftKey();
        const selectedWardId = wardSelect?.value || "";
        const selectedAmenities = $$('input[name="amenities"]:checked').map(cb => cb.value);
        const publishMode = $("#pub-paused")?.checked ? "paused" : "active";

        const draftData = {
          id: $("#inp-room-id")?.value?.trim() || "",
          tieuDe: $("#inp-room-title")?.value?.trim() || "",
          loaiPhong: $("#sel-room-type")?.value || "Phòng trọ",
          sucChuaToiDa: $("#inp-max-people")?.value || "2",
          tangLau: $("#sel-floor")?.value || "Trệt",
          publishMode: publishMode,
          soNgayHienThi: $("#sel-listing-duration")?.value || "30",
          giaThue: $("#inp-price")?.value || "",
          dienTich: $("#inp-area")?.value || "",
          depositMultiplier: $("#sel-deposit")?.value || "1",
          giaDienKwh: $("#inp-cost-electric")?.value || "",
          giaNuocKhoi: $("#inp-cost-water")?.value || "",
          phiInternetThang: $("#inp-cost-net")?.value || "",
          phiDichVuThang: $("#inp-cost-service")?.value || "",
          khuVucId: selectedWardId,
          quanHuyen: districtInput?.value || "",
          diaChiChiTiet: $("#inp-address")?.value?.trim() || "",
          pasteCoords: $("#inp-paste-coords")?.value?.trim() || "",
          truongHocId: schoolSelect?.value || "",
          khoangCachTruongKm: $("#inp-distance")?.value || "",
          kinhDo: pinLng,
          viDo: pinLat,
          tienIchIds: selectedAmenities,
          selectedPhotos: selectedPhotos,
          moTa: $("#ta-desc")?.value?.trim() || "",
          thoiHanHopDongToiThieuThang: $("#inp-min-contract")?.value || "6",
          quyDinhGioGiac: $("#inp-curfew")?.value?.trim() || "Tự do 24/7",
          savedAt: new Date().toISOString()
        };

        try {
          localStorage.setItem(draftKey, JSON.stringify(draftData));
          isDirty = false;
          const timeStr = new Date().toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit", second: "2-digit" });
          toast({
            type: "success",
            title: "Đã lưu bản nháp thành công",
            msg: `Dữ liệu biểu mẫu đã được lưu vào bản nháp lúc ${timeStr}. Bạn có thể an tâm quay lại tiếp tục soạn bất kỳ lúc nào.`
          });

          // Cập nhật nhãn trạng thái ở thanh dưới đáy
          const hint = $("#unsaved-hint");
          if (hint) {
            hint.innerHTML = `<i data-lucide="circle-check" class="i-sm t-success" style="vertical-align:middle;margin-right:2px"></i><span class="t-success">Đã lưu bản nháp lúc ${timeStr}</span>`;
            refreshIcons();
          }

          // Cập nhật/hiển thị thanh thông báo trên đầu
          renderDraftBanner(draftData);
        } catch (e) {
          toast({ type: "error", title: "Lỗi lưu bản nháp", msg: e.message });
        }
      }

      async function applyDraftData(draft) {
        if (!draft) return;
        if (draft.id && $("#inp-room-id")) {
          $("#inp-room-id").value = draft.id;
          await checkRoomCode(draft.id);
        }
        if (draft.tieuDe && $("#inp-room-title")) $("#inp-room-title").value = draft.tieuDe;
        if (draft.loaiPhong && $("#sel-room-type")) $("#sel-room-type").value = draft.loaiPhong;
        if (draft.sucChuaToiDa && $("#inp-max-people")) $("#inp-max-people").value = draft.sucChuaToiDa;
        if (draft.tangLau && $("#sel-floor")) $("#sel-floor").value = draft.tangLau;

        if (draft.publishMode) {
          if (draft.publishMode === "paused" && $("#pub-paused")) $("#pub-paused").checked = true;
          else if ($("#pub-active")) $("#pub-active").checked = true;
        }

        if (draft.soNgayHienThi && $("#sel-listing-duration")) {
          $("#sel-listing-duration").value = draft.soNgayHienThi;
        }

        if (draft.giaThue !== undefined && draft.giaThue !== null && $("#inp-price")) $("#inp-price").value = draft.giaThue;
        if (draft.dienTich !== undefined && draft.dienTich !== null && $("#inp-area")) $("#inp-area").value = draft.dienTich;
        if (draft.depositMultiplier && $("#sel-deposit")) $("#sel-deposit").value = draft.depositMultiplier;
        if (draft.giaDienKwh !== undefined && draft.giaDienKwh !== null && $("#inp-cost-electric")) $("#inp-cost-electric").value = draft.giaDienKwh;
        if (draft.giaNuocKhoi !== undefined && draft.giaNuocKhoi !== null && $("#inp-cost-water")) $("#inp-cost-water").value = draft.giaNuocKhoi;
        if (draft.phiInternetThang !== undefined && draft.phiInternetThang !== null && $("#inp-cost-net")) $("#inp-cost-net").value = draft.phiInternetThang;
        if (draft.phiDichVuThang !== undefined && draft.phiDichVuThang !== null && $("#inp-cost-service")) $("#inp-cost-service").value = draft.phiDichVuThang;

        if (draft.khuVucId && wardSelect) {
          wardSelect.value = draft.khuVucId;
          wardSelect.onchange?.();
        }
        if (draft.quanHuyen && districtInput) districtInput.value = draft.quanHuyen;
        if (draft.diaChiChiTiet && $("#inp-address")) $("#inp-address").value = draft.diaChiChiTiet;
        if (draft.pasteCoords && $("#inp-paste-coords")) $("#inp-paste-coords").value = draft.pasteCoords;
        if (draft.truongHocId && schoolSelect) {
          schoolSelect.value = draft.truongHocId;
        }

        if (draft.viDo && draft.kinhDo) {
          updateCoords(draft.viDo, draft.kinhDo);
          if (leafletMap && mapMarker) {
            mapMarker.setLatLng([draft.viDo, draft.kinhDo]);
            leafletMap.setView([draft.viDo, draft.kinhDo], 15);
          }
        }
        // Gán khoảng cách sau updateCoords để không bị tính lại đè mất dữ liệu đã lưu
        if (draft.khoangCachTruongKm !== undefined && draft.khoangCachTruongKm !== null && $("#inp-distance")) {
          $("#inp-distance").value = draft.khoangCachTruongKm;
        }

        if (draft.moTa && $("#ta-desc")) $("#ta-desc").value = draft.moTa;
        if (draft.thoiHanHopDongToiThieuThang && $("#inp-min-contract")) $("#inp-min-contract").value = draft.thoiHanHopDongToiThieuThang;
        if (draft.quyDinhGioGiac && $("#inp-curfew")) $("#inp-curfew").value = draft.quyDinhGioGiac;

        if (Array.isArray(draft.tienIchIds)) {
          $$('input[name="amenities"]').forEach(cb => {
            cb.checked = draft.tienIchIds.includes(cb.value);
          });
        }

        if (Array.isArray(draft.selectedPhotos) && draft.selectedPhotos.length > 0) {
          selectedPhotos = [...draft.selectedPhotos];
          renderPhotos();
        }

        isDirty = false;
        refreshIcons();
      }

      async function checkAndRestoreDraft() {
        if (isEditMode) return;
        const draftKey = getDraftKey();
        const raw = localStorage.getItem(draftKey);
        if (!raw) {
          await loadSuggestedCode();
          return;
        }

        let draft = null;
        try {
          draft = JSON.parse(raw);
        } catch (e) {
          await loadSuggestedCode();
          return;
        }
        if (!draft) {
          await loadSuggestedCode();
          return;
        }

        // Tự động khôi phục dữ liệu bản nháp vào biểu mẫu
        await applyDraftData(draft);

        // Hiển thị banner thông báo bản nháp
        renderDraftBanner(draft);

        // Cập nhật nhãn trạng thái dưới đáy
        const timeStr = draft.savedAt ? new Date(draft.savedAt).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit", second: "2-digit" }) : "";
        const hint = $("#unsaved-hint");
        if (hint && timeStr) {
          hint.innerHTML = `<i data-lucide="circle-check" class="i-sm t-success" style="vertical-align:middle;margin-right:2px"></i><span class="t-success">Đã nạp bản nháp lúc ${timeStr}</span>`;
          refreshIcons();
        }
      }

      $("#btn-draft-top").onclick = saveRoomDraft;
      $("#btn-draft-bottom").onclick = saveRoomDraft;

      window.addEventListener("beforeunload", (e) => {
        if (isDirty) {
          e.preventDefault();
          e.returnValue = "";
        }
      });

      await checkAndRestoreDraft();
      refreshIcons();
    })();