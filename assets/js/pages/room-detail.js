(async function () {
      const { data: D, roomCard, $, $$, ic, esc, refreshIcons, createMap, fmtVND, fmtShort, fmtKm, badge, store, toast, timeAgo, img } = TSV;

      // Get Room by ID
      const urlParams = new URLSearchParams(window.location.search);
      const roomId = urlParams.get("id");
      let room = null;
      if (!roomId) {
        document.querySelector("main").innerHTML = `
          <div class="container py-8">
            <div class="state" style="padding:60px 20px;text-align:center">
              <div class="state__icon"><i data-lucide="door-closed"></i></div>
              <h2>Chưa chọn phòng trọ</h2>
              <p>Vui lòng chọn một phòng trọ từ danh sách để xem chi tiết.</p>
              <a href="rooms.html" class="btn btn-primary mt-3"><i data-lucide="arrow-left"></i>Xem danh sách phòng</a>
            </div>
          </div>
        `;
        refreshIcons();
        return;
      }
      try {
        if (window.TSV_API) {
          const apiRoom = await TSV_API.PhongTro.getChiTiet(roomId);
          if (apiRoom) {
            room = TSV.normalizeRoom(apiRoom);
          }
        }
      } catch (e) {
        console.warn("Lỗi tải chi tiết phòng:", e);
      }
      if (!room) {
        document.querySelector("main").innerHTML = `
          <div class="container py-8">
            <div class="state" style="padding:60px 20px;text-align:center">
              <div class="state__icon"><i data-lucide="door-closed"></i></div>
              <h2>Không tìm thấy phòng trọ này</h2>
              <p>Phòng trọ không tồn tại trong CSDL hoặc đã bị ngừng hiển thị.</p>
              <a href="rooms.html" class="btn btn-primary mt-3"><i data-lucide="arrow-left"></i>Quay lại danh sách phòng</a>
            </div>
          </div>
        `;
        refreshIcons();
        return;
      }

      const landlord = room.owner && room.owner.name ? {
        name: room.owner.name,
        phone: room.owner.phone || "0900 000 000",
        initials: (room.owner.name.split(" ").slice(-1)[0] || "CT").substring(0, 2).toUpperCase(),
        joined: 2024,
        rooms: 1
      } : { name: "Chủ trọ", phone: "0900 000 000", initials: "CT", joined: 2024, rooms: 1 };
      const primarySchool = (D.schools || []).find(s => s.id === room.school);

      // Set Document Title
      document.title = `${room.title} — Trọ Sinh Viên`;
      $("#bc-room-title").textContent = room.title;

      // Gallery setup
      const gallery = $("#room-gallery");
      const imgUrls = (room.images && room.images.length) ? room.images.map(img) : ["assets/img/room-1.jpg"];
      let activeLbIdx = 0;

      gallery.innerHTML = `
        <button type="button" data-img-idx="0" aria-label="Phóng to ảnh chính">
          <img src="${imgUrls[0]}" alt="Ảnh chính phòng: ${room.title}">
        </button>
        ${imgUrls.slice(1, 3).map((u, i) => `
          <button type="button" data-img-idx="${i + 1}" aria-label="Xem ảnh ${i + 2}">
            <img src="${u}" alt="Ảnh ${i + 2}">
            ${i === 1 && imgUrls.length > 2 ? `<span class="badge badge-solid gallery__more"><i data-lucide="images"></i>Xem tất cả ${imgUrls.length} ảnh</span>` : ""}
          </button>
        `).join("")}
      `;

      // Lightbox handling
      const lbDialog = $("#lightbox-dialog");
      const lbImg = $("#lightbox-img");
      const lbCap = $("#lightbox-caption");

      function openLightbox(idx) {
        activeLbIdx = idx;
        lbImg.src = imgUrls[activeLbIdx];
        lbCap.textContent = `Ảnh ${activeLbIdx + 1} / ${imgUrls.length}`;
        lbDialog.showModal();
        refreshIcons();
      }

      gallery.addEventListener("click", (e) => {
        const btn = e.target.closest("[data-img-idx]");
        if (btn) openLightbox(+btn.dataset.imgIdx);
      });

      $("#btn-lb-prev").onclick = () => {
        activeLbIdx = (activeLbIdx - 1 + imgUrls.length) % imgUrls.length;
        openLightbox(activeLbIdx);
      };
      $("#btn-lb-next").onclick = () => {
        activeLbIdx = (activeLbIdx + 1) % imgUrls.length;
        openLightbox(activeLbIdx);
      };

      // Populate Main Info
      const addrParts = [];
      const seenAddr = new Set();
      [room.address, room.ward, room.district, room.province].forEach(part => {
        const clean = (part || "").trim();
        if (!clean) return;
        const lower = clean.toLowerCase();
        if (seenAddr.has(lower)) return;
        // Tránh lặp nếu địa chỉ chi tiết đã chứa tên phường/quận
        if (addrParts.length > 0 && addrParts[0].toLowerCase().includes(lower)) return;
        seenAddr.add(lower);
        addrParts.push(clean);
      });
      const fullAddress = addrParts.join(", ") || "Đang cập nhật địa chỉ";

      $("#detail-title").textContent = room.title;
      $("#detail-address").innerHTML = `<i data-lucide="map-pin" class="i-sm"></i><span>${esc(fullAddress)}</span>`;
      $("#code-display").textContent = room.id;
      $("#room-posted-time").innerHTML = `<i data-lucide="clock" class="i-sm" style="vertical-align:middle;margin-right:3px"></i>Đăng ${timeAgo(room.posted)} &nbsp;·&nbsp; <i data-lucide="eye" class="i-sm" style="vertical-align:middle;margin-right:3px"></i>${room.views || room.luotXem || 0} lượt xem`;

      $("#room-badges").innerHTML = `
        <span class="t-label">${room.type}</span>
        ${badge(room.status)}
      `;

      $("#fact-area").textContent = `${room.area} m²`;
      $("#fact-type").textContent = room.type;
      $("#fact-deposit").textContent = room.deposit > 12 ? fmtVND(room.deposit) : `${room.deposit} tháng`;
      $("#fact-people").textContent = `Tối đa ${room.maxPeople || room.sucChuaToiDa || 2} người`;

      // Description & Rules (Dynamic from Database)
      const descEl = $("#detail-desc");
      if (room.description && room.description.trim()) {
        const paragraphs = room.description.split("\n").filter(p => p.trim());
        descEl.innerHTML = paragraphs.map(p => `<p>${esc(p)}</p>`).join("");
      } else {
        descEl.innerHTML = `<p class="t-muted">Chủ trọ chưa cập nhật mô tả chi tiết cho phòng này.</p>`;
      }

      const rulesEl = $("#detail-rules-list");
      const minContractText = room.minContract ? `Hợp đồng thuê tối thiểu ${room.minContract} tháng.` : "Hợp đồng thuê linh hoạt.";
      const curfewText = room.curfew ? `Quy định giờ giấc: ${room.curfew}.` : "Giờ giấc tự do 24/7.";
      rulesEl.innerHTML = `
        <li class="row"><i data-lucide="check" class="t-success i-sm"></i> <span>${minContractText}</span></li>
        <li class="row"><i data-lucide="clock" class="t-primary i-sm"></i> <span>${curfewText}</span></li>
        <li class="row"><i data-lucide="check" class="t-success i-sm"></i> <span>Giữ gìn vệ sinh chung lối đi và khu vực để xe.</span></li>
        <li class="row"><i data-lucide="ban" class="t-error i-sm"></i> <span>Nghiêm cấm gây ồn ào sau 23:00 và tuân thủ an toàn PCCC.</span></li>
      `;

      // Price Formatting
      const priceFmt = fmtVND(room.price);
      $("#detail-price").innerHTML = `${fmtShort(room.price)}<small>/tháng</small>`;
      $("#mobile-price").innerHTML = `${fmtShort(room.price)}<small>/th</small>`;
      const priceM2 = Math.round(room.price / room.area);
      $("#price-per-m2").textContent = `${Math.round(priceM2 / 1000)}k đ/m²`;
      $("#side-status").innerHTML = badge(room.status);

      // Contact Buttons
      const isRented = room.status === "rented";
      const contactUrl = `contact-room.html?id=${room.id}`;
      if (isRented) {
        $("#btn-contact-main").removeAttribute("href");
        $("#btn-contact-main").classList.add("btn-disabled");
        $("#btn-contact-main").style.pointerEvents = "none";
        $("#btn-contact-main").style.opacity = "0.75";
        $("#btn-contact-main").style.background = "var(--c-neutral-400, #9CA3AF)";
        $("#btn-contact-main").innerHTML = `<i data-lucide="lock" class="i-sm"></i> Phòng đã có người thuê`;

        $("#mobile-contact-link").removeAttribute("href");
        $("#mobile-contact-link").classList.add("btn-disabled");
        $("#mobile-contact-link").style.pointerEvents = "none";
        $("#mobile-contact-link").style.opacity = "0.75";
        $("#mobile-contact-link").style.background = "var(--c-neutral-400, #9CA3AF)";
        $("#mobile-contact-link").innerHTML = `<i data-lucide="lock" class="i-sm"></i> Đã thuê`;
      } else {
        $("#btn-contact-main").href = contactUrl;
        $("#mobile-contact-link").href = contactUrl;
      }

      // Transparent Costs Table
      const costsTable = $("#costs-table-body");
      const c = room.costs || {};
      const elecVal = c.elec ?? c.electric ?? 3500;
      const waterVal = c.water ?? 20000;
      const netVal = c.net ?? c.internet ?? 0;
      const servVal = c.service ?? 0;
      costsTable.innerHTML = `
        <tr>
          <td><strong>Tiền điện</strong></td>
          <td class="t-price">${fmtVND(elecVal)} <small>/kWh</small></td>
          <td>Theo công tơ điện riêng từng phòng</td>
          <td>Ghi chỉ số ngày đầu tháng</td>
        </tr>
        <tr>
          <td><strong>Tiền nước</strong></td>
          <td class="t-price">${fmtVND(waterVal)} <small>/khối</small></td>
          <td>Theo đồng hồ nước riêng</td>
          <td>Nước máy thành phố sạch sẽ</td>
        </tr>
        <tr>
          <td><strong>Internet / Wi-Fi</strong></td>
          <td>${netVal === 0 ? '<span class="badge badge-available">Miễn phí</span>' : `<strong>${fmtVND(netVal)}</strong> /tháng`}</td>
          <td>${netVal === 0 ? 'Đã bao gồm trong chi phí' : 'Cáp quang tốc độ cao'}</td>
          <td>Sử dụng không giới hạn</td>
        </tr>
        <tr>
          <td><strong>Phí dịch vụ &amp; Rác</strong></td>
          <td>${servVal === 0 ? '<span class="badge badge-available">Đã bao gồm</span>' : `<strong>${fmtVND(servVal)}</strong> /tháng`}</td>
          <td>${servVal === 0 ? 'Đã bao gồm trong tiền phòng' : 'Vệ sinh hành lang & thu gom rác'}</td>
          <td>Đóng kèm tiền nhà định kỳ hàng tháng</td>
        </tr>
      `;

      // Amenities List
      const amenContainer = $("#detail-amenities");
      const roomAmenSet = new Set();
      (room.amenities || []).forEach(a => {
        if (typeof a === "string") {
          roomAmenSet.add(a.toLowerCase());
          roomAmenSet.add(a.replace(/^ti-/, "").toLowerCase());
        }
      });
      (room.amenityObjects || []).forEach(o => {
        if (o.id) { roomAmenSet.add(o.id.toLowerCase()); roomAmenSet.add(o.id.replace(/^ti-/, "").toLowerCase()); }
        if (o.maTienIch) { roomAmenSet.add(o.maTienIch.toLowerCase()); roomAmenSet.add(o.maTienIch.replace(/^ti-/, "").toLowerCase()); }
        if (o.tenTienIch) { roomAmenSet.add(o.tenTienIch.toLowerCase()); }
      });

      amenContainer.innerHTML = Object.entries(D.amenities).map(([key, item]) => {
        const hasIt = roomAmenSet.has(key.toLowerCase()) || 
                      roomAmenSet.has(item.label.toLowerCase()) ||
                      (item.keywords && item.keywords.some(k => roomAmenSet.has(k.toLowerCase())));
        return `
          <div class="amenity-item ${hasIt ? "" : "is-off"}">
            <i data-lucide="${item.icon}"></i>
            <span>${item.label}</span>
          </div>
        `;
      }).join("");

      // Landlord Info
      $("#landlord-avatar").textContent = landlord.initials;
      $("#landlord-name").textContent = landlord.name;
      $("#landlord-joined").textContent = `Chủ trọ từ năm ${landlord.joined}`;
      $("#landlord-phone").textContent = landlord.phone;
      $("#landlord-rooms-count").textContent = `${landlord.rooms} phòng`;

      // Real Leaflet & Google Maps Embed Components
      const mapEl = $("#detail-map");
      const roomLat = room.lat || room.viDo || 10.0299;
      const roomLng = room.lng || room.kinhDo || 105.7706;

      // 1. Google Maps Embed Iframe URL & Action Buttons
      const ggIframe = $("#ggmap-iframe");
      if (ggIframe) {
        ggIframe.src = `https://www.google.com/maps?q=${roomLat},${roomLng}&hl=vi&z=16&output=embed`;
      }
      const btnOpenGg = $("#btn-open-ggmap");
      if (btnOpenGg) {
        btnOpenGg.href = `https://www.google.com/maps/search/?api=1&query=${roomLat},${roomLng}`;
      }
      const btnDirGg = $("#btn-directions-ggmap");
      if (btnDirGg) {
        btnDirGg.href = `https://www.google.com/maps/dir/?api=1&destination=${roomLat},${roomLng}`;
      }

      // 2. Tab switching between Google Maps Embed and Radius Map
      const tabGgmap = $("#tab-ggmap");
      const tabRadius = $("#tab-radius");
      const ggCont = $("#ggmap-embed-container");
      const radiusCont = $("#detail-map-wrapper");
      let detailMap = null;

      if (tabGgmap && tabRadius && ggCont && radiusCont) {
        tabGgmap.onclick = () => {
          tabGgmap.className = "btn btn-sm btn-primary";
          tabRadius.className = "btn btn-sm btn-secondary";
          ggCont.style.display = "block";
          radiusCont.style.display = "none";
        };
        tabRadius.onclick = () => {
          tabRadius.className = "btn btn-sm btn-primary";
          tabGgmap.className = "btn btn-sm btn-secondary";
          ggCont.style.display = "none";
          radiusCont.style.display = "block";
          if (detailMap) {
            setTimeout(() => { detailMap.invalidateSize(); }, 200);
          }
        };
      }

      // 3. Leaflet Radius Map with Google Maps TileLayers
      if (typeof L !== "undefined" && mapEl) {
        detailMap = L.map(mapEl).setView([roomLat, roomLng], 15);

        const googleRoadmap = L.tileLayer('https://{s}.google.com/vt/lyrs=m&x={x}&y={y}&z={z}', {
          maxZoom: 20,
          subdomains: ['mt0', 'mt1', 'mt2', 'mt3'],
          attribution: '&copy; Google Maps'
        });
        const googleSatellite = L.tileLayer('https://{s}.google.com/vt/lyrs=y&x={x}&y={y}&z={z}', {
          maxZoom: 20,
          subdomains: ['mt0', 'mt1', 'mt2', 'mt3'],
          attribution: '&copy; Google Maps'
        });

        googleRoadmap.addTo(detailMap);

        L.control.layers({
          "Google Maps (Đường bộ)": googleRoadmap,
          "Google Maps (Vệ tinh)": googleSatellite
        }, null, { position: 'topright' }).addTo(detailMap);

        const roomPinIcon = L.divIcon({
          className: "leaflet-room-pin",
          html: `<div style="background:#dc2626;color:#fff;width:38px;height:38px;border-radius:50%;display:flex;align-items:center;justify-content:center;box-shadow:0 3px 12px rgba(220,38,38,0.45);border:2px solid #fff;font-size:18px"><i data-lucide="home" style="width:20px;height:20px"></i></div>`,
          iconSize: [38, 38],
          iconAnchor: [19, 38]
        });

        const rMarker = L.marker([roomLat, roomLng], { icon: roomPinIcon }).addTo(detailMap);
        rMarker.bindPopup(`<strong>${esc(room.title)}</strong><br>${fmtVND(room.price)}/tháng<br><small>${esc(fullAddress)}</small>`).openPopup();

        // Markers các trường đại học lân cận (Ưu tiên lấy từ CSDL SQL Server)
        let liveSchools = [];
        try {
          if (window.TSV_API) {
            const sRes = await TSV_API.DanhMuc.getTruongHoc();
            const sList = Array.isArray(sRes) ? sRes : (sRes?.duLieu || sRes?.DuLieu || []);
            if (sList && sList.length) {
              liveSchools = sList.map(s => ({
                id: s.id,
                name: s.tenTruong,
                short: s.tenVietTat || s.tenTruong,
                viDo: s.viDo,
                kinhDo: s.kinhDo
              }));
            }
          }
        } catch (e) {
          console.warn("Lỗi tải danh mục trường học cho bản đồ:", e);
        }
        if (!liveSchools.length) liveSchools = D.schools || [];

        liveSchools.forEach(s => {
          if (s.viDo && s.kinhDo) {
            const scIcon = L.divIcon({
              className: "leaflet-school-pin",
              html: `<div style="background:#2563eb;color:#fff;padding:3px 8px;border-radius:12px;font-size:11px;font-weight:700;box-shadow:0 2px 8px rgba(0,0,0,0.25);border:1px solid #fff;white-space:nowrap">${s.short || s.name}</div>`,
              iconAnchor: [15, 12]
            });
            const schoolLabel = `${s.name}${s.short ? ` (${s.short})` : ''}`;
            L.marker([s.viDo, s.kinhDo], { icon: scIcon }).addTo(detailMap).bindTooltip(schoolLabel);
          }
        });

        setTimeout(() => { detailMap.invalidateSize(); refreshIcons(); }, 350);
      } else {
        createMap(mapEl, {
          rooms: [room],
          legend: false
        });
      }


      // Favorite & Compare buttons
      const btnFav = $("#btn-fav-detail");
      const btnMobFav = $("#mobile-fav-btn");
      const btnCmp = $("#btn-compare-detail");

      function updateActionStates() {
        const isFav = store.isFav(room.id);
        const isCmp = store.inCompare(room.id);
        if (btnFav) {
          btnFav.classList.toggle("btn-accent", isFav);
          btnFav.querySelector("span").textContent = isFav ? "Đã lưu yêu thích" : "Lưu phòng";
        }
        if (btnMobFav) {
          btnMobFav.classList.toggle("btn-accent", isFav);
        }
        if (btnCmp) {
          btnCmp.classList.toggle("btn-sage", isCmp);
          btnCmp.querySelector("span").textContent = isCmp ? "Đã trong so sánh" : "Thêm vào so sánh";
        }
      }

      btnFav.onclick = () => {
        const on = store.toggleFav(room.id);
        if (window.TSV_API && TSV_API.isAuthenticated()) {
          const syncPromise = on
            ? TSV_API.PhongTro.themYeuThich(room.id)
            : TSV_API.PhongTro.xoaYeuThich(room.id);
          syncPromise.catch(e => console.warn("Lỗi lưu yêu thích:", e));
        }
        toast({ 
          type: on ? "success" : "info", 
          title: on ? "Đã lưu vào danh sách yêu thích" : "Đã bỏ khỏi yêu thích",
          msg: window.TSV_API && TSV_API.isAuthenticated() ? "Đã đồng bộ vào tài khoản của bạn." : ""
        });
        updateActionStates();
        TSV.updateCounters();
      };
      btnMobFav.onclick = btnFav.onclick;

      btnCmp.onclick = () => {
        const on = store.toggleCompare(room.id);
        if (on !== null) {
          toast({ type: on ? "success" : "info", title: on ? "Đã thêm vào bảng so sánh" : "Đã bỏ khỏi bảng so sánh" });
          updateActionStates();
          TSV.updateCounters();
        }
      };

      updateActionStates();

      // Similar Rooms from API
      try {
        if (window.TSV_API) {
          const simRes = await TSV_API.PhongTro.timKiem({ soLuong: 4 });
          if (simRes && simRes.danhSach) {
            const list = simRes.danhSach.filter(r => r.id !== room.id).slice(0, 3);
            if (list.length) {
              $("#similar-rooms-grid").innerHTML = list.map(r => roomCard(r)).join("");
            } else {
              $("#similar-rooms-grid").innerHTML = `<p class="t-muted">Chưa có phòng tương tự khác.</p>`;
            }
          }
        }
      } catch (e) {
        $("#similar-rooms-grid").innerHTML = `<p class="t-muted">Không tải được gợi ý phòng.</p>`;
      }

      // Report Dialog
      const reportModal = $("#report-dialog");
      $("#btn-report-room").onclick = () => { reportModal.showModal(); };
      $("#report-form").onsubmit = async (e) => {
        e.preventDefault();
        const selEl = $("#report-reason");
        const reasonCode = selEl.value;
        const reasonText = selEl.options[selEl.selectedIndex]?.text || reasonCode;
        const details = $("#report-details").value.trim();
        if (!reasonCode) return;

        const btnSubmit = $("#btn-submit-report");
        btnSubmit.disabled = true;
        btnSubmit.textContent = "Đang gửi...";

        try {
          if (window.TSV_API) {
            await TSV_API.PhongTro.baoCaoViPham(room.id, {
              phongTroId: room.id,
              lyDo: reasonText,
              moTaChiTiet: details
            });
          }
          reportModal.close();
          $("#report-form").reset();
          toast({
            type: "success",
            title: "Đã gửi báo cáo vi phạm",
            msg: "Đội ngũ quản trị viên sẽ kiểm tra và xác minh tin đăng này trong thời gian sớm nhất."
          });
        } catch (err) {
          toast({
            type: "error",
            title: "Không thể gửi báo cáo",
            msg: err.message || "Đã có lỗi xảy ra khi gửi báo cáo vi phạm."
          });
        } finally {
          btnSubmit.disabled = false;
          btnSubmit.textContent = "Gửi báo cáo";
        }
      };

      refreshIcons();
    })();