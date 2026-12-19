(async function () {
      const { data: D, $, $$, ic, refreshIcons, fmtShort, badge, validateForm, toast, img } = TSV;

      const urlParams = new URLSearchParams(window.location.search);
      let roomId = urlParams.get("id");
      let room = null;
      try {
        if (window.TSV_API && roomId) {
          const apiRoom = await TSV_API.PhongTro.getChiTiet(roomId);
          const rawRoom = apiRoom?.duLieu || apiRoom;
          if (rawRoom && rawRoom.id) room = TSV.normalizeRoom(rawRoom);
        }
      } catch (e) {
        console.warn("Lỗi tải thông tin phòng liên hệ:", e);
      }
      if (!room) {
        document.querySelector("main").innerHTML = `
          <div class="container py-8">
            <div class="state" style="padding:60px 20px;text-align:center">
              <div class="state__icon"><i data-lucide="door-closed"></i></div>
              <h2>Không tìm thấy phòng trọ này</h2>
              <p>Phòng trọ không tồn tại trong CSDL để gửi liên hệ.</p>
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
        initials: (room.owner.name.split(" ").slice(-1)[0] || "CT").substring(0, 2).toUpperCase()
      } : { name: "Chủ trọ", phone: "0900 000 000", initials: "CT" };

      // Populate summary aside
      $("#sum-room-img").src = img((room.images && room.images[0]) || 1);
      $("#sum-room-price").innerHTML = `${fmtShort(room.price)}<small>/tháng</small>`;
      $("#sum-room-type").textContent = room.type;
      $("#sum-room-status").innerHTML = badge(room.status);
      $("#sum-room-title").textContent = room.title;
      $("#sum-room-loc").textContent = `${room.ward}, ${room.district}`;
      $("#sum-landlord-avatar").textContent = landlord.initials;
      $("#sum-landlord-name").textContent = landlord.name;
      $("#sum-room-link").href = `room-detail.html?id=${room.id}`;

      // Tự điền thông tin nếu đã đăng nhập
      if (window.TSV_API && TSV_API.isAuthenticated()) {
        const u = TSV_API.getUser();
        if (u) {
          if ($("#inp-name") && u.hoTen) $("#inp-name").value = u.hoTen;
          if ($("#inp-phone") && u.soDienThoai) $("#inp-phone").value = u.soDienThoai;
          if ($("#inp-email") && u.email) $("#inp-email").value = u.email;
        }
      }

      // Set default move date to next week
      const nextWeek = new Date();
      nextWeek.setDate(nextWeek.getDate() + 7);
      $("#inp-date").value = nextWeek.toISOString().split("T")[0];

      // Default sample message
      $("#inp-msg").value = `Chào ${landlord.name}, em là sinh viên đang tìm phòng. Em rất thích phòng này và muốn hẹn ${landlord.name} cho em xem phòng trực tiếp trong tuần này được không ạ?`;

      // Handle form submission
      const form = $("#contact-form");
      const btnSubmit = $("#btn-submit-contact");

      if (room.status === "rented") {
        if (btnSubmit) {
          btnSubmit.disabled = true;
          btnSubmit.style.opacity = "0.6";
          btnSubmit.style.cursor = "not-allowed";
          btnSubmit.innerHTML = `${ic("lock")}Phòng đã có người thuê`;
        }
        const warnBox = document.createElement("div");
        warnBox.className = "card p-3 mb-4";
        warnBox.style.cssText = "background:#FFFBEB;border:1px solid #FCD34D;color:#92400E;font-size:13.5px;display:flex;align-items:center;gap:8px";
        warnBox.innerHTML = `${ic("lock")}<strong>Thông báo:</strong> Phòng trọ này hiện đã có người thuê với hợp đồng hiệu lực. Hệ thống tạm ngưng nhận yêu cầu đặt lịch mới.`;
        if (form) {
          form.prepend(warnBox);
          form.querySelectorAll("input, select, textarea").forEach(el => el.disabled = true);
        }
      }

      form.onsubmit = async (e) => {
        e.preventDefault();
        const valid = validateForm(form);
        if (!valid) return;

        btnSubmit.classList.add("is-loading");

        const chosenTime = form.querySelector('input[name="preferredTime"]:checked')?.value || "Bất kỳ lúc nào";
        const peopleCount = parseInt($("#inp-people")?.value || "1", 10);
        const payload = {
          hoTen: $("#inp-name").value.trim(),
          soDienThoai: $("#inp-phone").value.trim(),
          email: $("#inp-email")?.value.trim() || "",
          truongHoc: $("#inp-school")?.value.trim() || "",
          ngayHen: $("#inp-date").value ? new Date($("#inp-date").value) : null,
          soNguoiO: isNaN(peopleCount) ? 1 : peopleCount,
          khungGio: chosenTime,
          ghiChu: $("#inp-msg").value.trim()
        };

        let reqCode = "";
        try {
          if (!window.TSV_API) throw new Error("Chưa kết nối máy chủ API.");
          const apiRes = await TSV_API.PhongTro.datLichHen(room.id, payload);
          if (apiRes && apiRes.thanhCong === false) {
            throw new Error(apiRes.thongBao || "Không thể gửi yêu cầu đặt lịch hẹn.");
          }
          reqCode = apiRes?.maYeuCau || apiRes?.MaYeuCau || apiRes?.duLieu?.id || "LH-MOI";
        } catch (err) {
          console.error("API datLichHen error:", err);
          btnSubmit.classList.remove("is-loading");
          toast({
            type: "error",
            title: "Gửi lịch hẹn thất bại",
            msg: err.message || "Không thể kết nối máy chủ. Vui lòng kiểm tra lại thông tin và thử lại."
          });
          return;
        }

        btnSubmit.classList.remove("is-loading");
        
        // Switch to Success State View
        $("#contact-view").style.display = "none";
        const succView = $("#contact-success");
        succView.style.display = "flex";

        if ($("#succ-req-code")) $("#succ-req-code").textContent = reqCode;
        $("#succ-landlord").textContent = landlord.name;
        $("#succ-room-name").textContent = room.title;
        $("#succ-name").textContent = payload.hoTen;
        $("#succ-phone").textContent = payload.soDienThoai;
        $("#succ-time").textContent = chosenTime;

        window.scrollTo({ top: 100, behavior: "smooth" });
        refreshIcons();

        toast({
          type: "success",
          title: "Đã ghi nhận yêu cầu liên hệ",
          msg: "Thông tin đã được lưu vào CSDL hệ thống và chuyển đến chủ trọ."
        });
      };

      refreshIcons();
    })();