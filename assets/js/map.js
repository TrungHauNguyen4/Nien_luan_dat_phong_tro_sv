/* ==========================================================================
   BẢN ĐỒ TƯƠNG TÁC PHÒNG TRỌ (LEAFLET 1.9.4 & OPENSTREETMAP / GOOGLE MAPS)
   - Tích hợp Leaflet bản đồ địa lý thực tế tại Cần Thơ (tọa độ GPS WGS84 thật).
   - Ghim các phòng trọ với bong bóng giá tiền và popup chi tiết.
   - Ghim các trường Đại học tại Cần Thơ theo tọa độ thực.
   ========================================================================== */
(function () {
  const { ic, esc, img, fmtTag, fmtShort, fmtKm, fmtVND, badge, school } = window.TSV;

  // --- 1. KHỞI TẠO BẢN ĐỒ LEAFLET THỰC TẾ ---
  function createLeafletMap(el, opts = {}) {
    const state = {
      active: null,
      rooms: opts.rooms || []
    };

    el.innerHTML = "";
    el.classList.add("map");
    el.style.position = "relative";
    el.style.minHeight = "480px";

    // Div chứa bản đồ Leaflet
    const mapDiv = document.createElement("div");
    mapDiv.style.width = "100%";
    mapDiv.style.height = "100%";
    mapDiv.style.minHeight = "480px";
    mapDiv.style.borderRadius = "var(--radius-lg, 12px)";
    mapDiv.style.overflow = "hidden";
    el.appendChild(mapDiv);

    // Chú giải bản đồ
    if (opts.legend !== false) {
      const legendDiv = document.createElement("div");
      legendDiv.className = "map__legend";
      legendDiv.style.position = "absolute";
      legendDiv.style.bottom = "12px";
      legendDiv.style.left = "12px";
      legendDiv.style.zIndex = "1000";
      legendDiv.style.background = "rgba(255,255,255,0.92)";
      legendDiv.style.backdropFilter = "blur(4px)";
      legendDiv.style.padding = "8px 12px";
      legendDiv.style.borderRadius = "8px";
      legendDiv.style.boxShadow = "0 2px 10px rgba(0,0,0,0.15)";
      legendDiv.style.fontSize = "11.5px";
      legendDiv.innerHTML = `
        <div style="display:flex;align-items:center;gap:12px;flex-wrap:wrap">
          <span style="display:inline-flex;align-items:center;gap:4px"><i style="display:inline-block;width:12px;height:12px;background:#ffffff;border:2px solid #b45309;border-radius:3px"></i>Phòng còn trống</span>
          <span style="display:inline-flex;align-items:center;gap:4px"><i style="display:inline-block;width:12px;height:12px;background:#64748b;border-radius:3px"></i>Phòng đã thuê</span>
          <span style="display:inline-flex;align-items:center;gap:4px"><i style="display:inline-block;width:12px;height:12px;background:#2563eb;border-radius:3px"></i>Trường Đại học</span>
        </div>
      `;
      el.appendChild(legendDiv);
    }

    // Khởi tạo Leaflet Map tại Cần Thơ
    const leafletMap = L.map(mapDiv, {
      zoomControl: true,
      scrollWheelZoom: true
    }).setView([10.0299, 105.7706], 14);

    // Lớp bản đồ OpenStreetMap (mặc định chính thức) và Carto Voyager
    const openStreetMap = L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      attribution: '&copy; OpenStreetMap contributors'
    });

    const cartoVoyager = L.tileLayer('https://{s}.basemaps.cartocdn.com/rastertiles/voyager/{z}/{x}/{y}{r}.png', {
      maxZoom: 20,
      attribution: '&copy; OpenStreetMap &copy; CARTO'
    });

    openStreetMap.addTo(leafletMap);

    L.control.layers({
      "OpenStreetMap": openStreetMap,
      "Bản đồ sáng (Carto)": cartoVoyager
    }, null, { position: 'topright' }).addTo(leafletMap);

    const roomsLayer = L.layerGroup().addTo(leafletMap);
    const schoolsLayer = L.layerGroup().addTo(leafletMap);

    function getRoomLatLng(r, idx) {
      const lat = parseFloat(r.viDo ?? r.lat);
      const lng = parseFloat(r.kinhDo ?? r.lng);
      if (!isNaN(lat) && !isNaN(lng) && lat > 8 && lat < 12 && lng > 104 && lng < 108) {
        return [lat, lng];
      }
      // Phân bổ xung quanh trung tâm Ninh Kiều Cần Thơ theo vị trí phòng
      const baseLat = 10.0305;
      const baseLng = 105.7715;
      const offsetLat = (((idx % 7) - 3) * 0.0038);
      const offsetLng = ((((idx * 3) % 7) - 3) * 0.0042);
      return [baseLat + offsetLat, baseLng + offsetLng];
    }

    function createPopupContent(r) {
      const isRented = r.status === "rented" || r.rawStatus === 2 || r.rawStatus === "DaChoThue";
      const sc = r.schoolName ? ` · Gần ${esc(r.schoolName)}` : "";
      const firstImg = (r.images && r.images.length) ? r.images[0] : (r.hinhAnhChinh || 1);
      const imgSrc = img(firstImg);

      return `
        <div style="width:230px;font-family:sans-serif;font-size:12.5px;line-height:1.45">
          <img src="${imgSrc}" alt="${esc(r.title)}" style="width:100%;height:120px;object-fit:cover;border-radius:8px;margin-bottom:8px" onerror="this.onerror=null;this.src='assets/img/room-1.jpg'">
          <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:4px">
            <strong style="color:var(--c-accent-700, #b45309);font-size:14.5px">${fmtVND(r.price)}<span style="font-size:11px;font-weight:normal;color:#6b7280">/tháng</span></strong>
            <span class="badge ${isRented ? "badge-neutral" : "badge-available"}" style="font-size:10.5px">${isRented ? "Đã thuê" : "Còn trống"}</span>
          </div>
          <div style="font-weight:600;margin-bottom:4px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;font-size:13px" title="${esc(r.title)}">${esc(r.title)}</div>
          <div style="color:#64748b;font-size:11.5px;margin-bottom:10px">${r.area || 20} m² · P. ${esc(r.ward || "Xuân Khánh")}${sc}</div>
          <a href="room-detail.html?id=${encodeURIComponent(r.id)}" class="btn btn-primary btn-sm" style="display:block;text-align:center;padding:6px 0;text-decoration:none;border-radius:6px;font-weight:600;font-size:12px">Xem chi tiết phòng</a>
        </div>
      `;
    }

    function renderRoomPins(rooms) {
      roomsLayer.clearLayers();
      if (!Array.isArray(rooms) || rooms.length === 0) return;

      const bounds = [];

      rooms.forEach((r, idx) => {
        const latlng = getRoomLatLng(r, idx);
        bounds.push(latlng);
        const isRented = r.status === "rented" || r.rawStatus === 2 || r.rawStatus === "DaChoThue";
        const isActive = state.active === r.id;
        const tagText = fmtTag(r.price);

        const bg = isActive ? "var(--c-accent-700, #b45309)" : (isRented ? "#64748b" : "#ffffff");
        const textColor = (isActive || isRented) ? "#ffffff" : "#1e293b";
        const borderColor = isActive ? "#ffffff" : (isRented ? "#94a3b8" : "var(--c-primary, #b45309)");

        const icon = L.divIcon({
          className: "tsv-leaflet-pin",
          html: `
            <div style="background:${bg};color:${textColor};border:2px solid ${borderColor};padding:3px 8px;border-radius:18px;font-size:11.5px;font-weight:700;box-shadow:0 3px 10px rgba(0,0,0,0.22);white-space:nowrap;display:flex;align-items:center;gap:3px;cursor:pointer">
              ${isRented ? `<i data-lucide="key-round" style="width:12px;height:12px"></i>` : ""}
              <span>${tagText}</span>
            </div>
          `,
          iconSize: [62, 26],
          iconAnchor: [31, 13]
        });

        const marker = L.marker(latlng, { icon }).addTo(roomsLayer);
        marker.bindPopup(createPopupContent(r));

        marker.on("click", () => {
          state.active = r.id;
          if (opts.onSelect) opts.onSelect(r.id);
        });
      });

      if (bounds.length > 0 && opts.fitBounds !== false) {
        try {
          leafletMap.fitBounds(L.latLngBounds(bounds), { padding: [40, 40], maxZoom: 16 });
        } catch (e) {}
      }

      if (window.TSV && TSV.refreshIcons) TSV.refreshIcons();
    }

    function renderSchools(schoolsOverride) {
      schoolsLayer.clearLayers();
      if (opts.showSchools === false) return;
      const schools = schoolsOverride || opts.schools || (window.TSV && window.TSV.data && window.TSV.data.schools) || [];
      schools.forEach(s => {
        const sLat = parseFloat(s.viDo ?? s.lat);
        const sLng = parseFloat(s.kinhDo ?? s.lng);
        if (isNaN(sLat) || isNaN(sLng) || (sLat === 0 && sLng === 0)) return;

        const shortCode = s.short || s.tenVietTat || "";
        const fullLabel = s.name || s.tenTruong || shortCode || "Trường Đại học";
        const pinLabel = shortCode || fullLabel;

        const sIcon = L.divIcon({
          className: "tsv-school-pin",
          iconSize: null,
          html: `
            <div style="width:max-content;transform:translate(-50%, -125%);background:#2563eb;color:#ffffff;padding:4px 10px;border-radius:14px;font-size:11.5px;font-weight:700;box-shadow:0 3px 10px rgba(37,99,235,0.45);border:2px solid #ffffff;white-space:nowrap;display:inline-flex;align-items:center;gap:5px;position:relative">
              <i data-lucide="graduation-cap" style="width:13px;height:13px;flex-shrink:0"></i>
              <span>${esc(pinLabel)}</span>
              <span style="position:absolute;bottom:-6px;left:50%;transform:translateX(-50%);width:0;height:0;border-left:5px solid transparent;border-right:5px solid transparent;border-top:6px solid #2563eb"></span>
            </div>
          `
        });

        const scMarker = L.marker([sLat, sLng], { icon: sIcon, zIndexOffset: 1200 }).addTo(schoolsLayer);
        scMarker.bindTooltip(`${esc(fullLabel)}${shortCode && shortCode !== fullLabel ? ` (${esc(shortCode)})` : ""}`);
      });
      if (window.TSV && TSV.refreshIcons) TSV.refreshIcons();
    }

    renderSchools();
    renderRoomPins(state.rooms);

    setTimeout(() => {
      leafletMap.invalidateSize();
    }, 200);

    return {
      setRooms(newRooms) {
        state.rooms = newRooms || [];
        renderRoomPins(state.rooms);
      },
      setSchools(newSchools) {
        opts.schools = newSchools || [];
        renderSchools(opts.schools);
      },
      select(id) {
        state.active = id;
        renderRoomPins(state.rooms);
      },
      highlight(id) {
        this.select(id);
      },
      getLeafletInstance() {
        return leafletMap;
      }
    };
  }

  // --- 2. API CHÍNH KHỞI TẠO BẢN ĐỒ ---
  window.TSV.createMap = function (el, opts = {}) {
    if (!el) return null;
    if (typeof L !== "undefined") {
      return createLeafletMap(el, opts);
    }

    // Thông báo nếu môi trường trình duyệt chưa nạp được thư viện Leaflet
    el.innerHTML = `
      <div style="display:flex;align-items:center;justify-content:center;height:100%;min-height:360px;background:var(--c-neutral-100,#f1f5f9);border-radius:12px;color:var(--c-muted,#64748b);text-align:center;padding:24px">
        <div>
          <i data-lucide="map-pin-off" style="width:36px;height:36px;margin:0 auto 12px;display:block"></i>
          <p style="font-weight:600;margin-bottom:6px">Không thể tải bản đồ trực tuyến</p>
          <p style="font-size:12px;margin-bottom:12px">Vui lòng kiểm tra kết nối mạng để hiển thị bản đồ địa lý Leaflet &amp; OpenStreetMap.</p>
          <button type="button" class="btn btn-secondary btn-sm" onclick="window.location.reload()"><i data-lucide="refresh-cw"></i>Tải lại trang</button>
        </div>
      </div>
    `;
    if (window.TSV && TSV.refreshIcons) TSV.refreshIcons();
    return null;
  };
})();
