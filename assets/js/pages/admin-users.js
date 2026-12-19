(async function () {
      const { data: D, $, $$, ic, refreshIcons, badge, toast, confirm } = TSV;



      function normalizeRole(r) {
        if (!r) return "tenant";
        const s = String(r).toLowerCase();
        if (s.includes("sinhvien") || s === "tenant") return "tenant";
        if (s.includes("chutro") || s === "landlord") return "landlord";
        if (s.includes("quantri") || s === "admin") return "admin";
        return "tenant";
      }

      function normalizeStatus(u) {
        if (u.trangThaiTaiKhoan === 0 || u.status === "locked") return "locked";
        if (u.trangThaiTaiKhoan === 2 || u.status === "pending") return "pending";
        return "active";
      }

      let users = [];
      let activeRole = "";
      let activeStatus = "";
      let searchQuery = "";

      const tbody = $("#users-table-body");
      const roleTabs = $("#user-role-tabs");
      const createModal = $("#create-user-dialog");

      async function loadUsers() {
        let loadedFromApi = false;
        if (typeof TSV_API !== "undefined") {
          try {
            const res = await TSV_API.Admin.getNguoiDungs({ pageSize: 100 });
            if (res && res.thanhCong && Array.isArray(res.duLieu)) {
              users = res.duLieu.map(u => ({
                id: u.id,
                name: u.hoTen,
                email: u.email,
                phone: u.soDienThoai || "--",
                role: normalizeRole(u.vaiTro),
                status: normalizeStatus(u),
                trangThaiTaiKhoan: u.trangThaiTaiKhoan,
                joined: u.createdAt ? new Date(u.createdAt).toLocaleDateString('vi-VN') : 'Hôm nay',
                initials: (u.hoTen || "ND").split(" ").map(w => w[0]).slice(-2).join("").toUpperCase(),
                soPhong: u.soPhongDangSoHuu || 0
              }));
              loadedFromApi = true;
            }
          } catch (err) {
            console.warn("Lỗi tải API người dùng:", err);
          }
        }

        if (!users) users = [];

        updateCounts();
        renderUsers();
      }

      function updateCounts() {
        $("#count-users-all").textContent = users.length;
        $("#count-users-tenant").textContent = users.filter(u => u.role === "tenant").length;
        $("#count-users-landlord").textContent = users.filter(u => u.role === "landlord").length;
        $("#count-users-admin").textContent = users.filter(u => u.role === "admin").length;
      }

      function filterUsers() {
        return users.filter(u => {
          if (activeRole && u.role !== activeRole) return false;
          if (activeStatus && u.status !== activeStatus) return false;
          if (searchQuery) {
            const hit = u.id.toLowerCase().includes(searchQuery) ||
                        u.name.toLowerCase().includes(searchQuery) ||
                        u.email.toLowerCase().includes(searchQuery);
            if (!hit) return false;
          }
          return true;
        });
      }

      function renderUsers() {
        const list = filterUsers();
        $("#user-table-summary").textContent = `Hiển thị ${list.length} trong số ${users.length} tài khoản`;

        if (list.length === 0) {
          tbody.innerHTML = `
            <tr>
              <td colspan="6" style="text-align:center;padding:var(--s-8)">
                <div class="state">
                  <div class="state__icon"><i data-lucide="user-x"></i></div>
                  <h3>Không tìm thấy người dùng</h3>
                  <p>Không có kết quả nào thỏa mãn bộ lọc hiện tại.</p>
                </div>
              </td>
            </tr>
          `;
          refreshIcons();
          return;
        }

        const roleLabels = {
          tenant: '<span class="badge badge-neutral"><i data-lucide="graduation-cap" class="i-sm"></i>Sinh viên</span>',
          landlord: '<span class="badge badge-pending"><i data-lucide="store" class="i-sm"></i>Chủ trọ</span>',
          admin: '<span class="badge badge-rejected"><i data-lucide="shield" class="i-sm"></i>Quản trị viên</span>'
        };

        tbody.innerHTML = list.map(u => {
          const isLocked = u.status === "locked";
          const statusBadge = isLocked 
            ? '<span class="badge badge-rejected"><i data-lucide="lock" class="i-sm"></i>Đã khóa</span>'
            : (u.status === "pending" ? '<span class="badge badge-pending"><i data-lucide="clock" class="i-sm"></i>Chờ xác minh</span>' : '<span class="badge badge-available"><i data-lucide="check" class="i-sm"></i>Hoạt động</span>');

          return `
            <tr>
              <td data-label="Người dùng">
                <div class="row" style="gap:10px">
                  <span class="avatar avatar-sm ${u.role === 'admin' ? 'is-wood' : (u.role === 'landlord' ? 'is-accent' : '')}">${u.initials}</span>
                  <div>
                    <code class="code">${u.id}</code>
                    <strong style="display:block">${u.name}</strong>
                    ${u.phone && u.phone !== '--' ? `<span class="t-xs t-muted">${u.phone}</span>` : ''}
                  </div>
                </div>
              </td>
              <td data-label="Email">${u.email}</td>
              <td data-label="Vai trò">
                ${roleLabels[u.role] || u.role}
                ${u.soPhong > 0 ? `<div class="t-xs t-muted mt-1">${u.soPhong} phòng</div>` : ''}
              </td>
              <td data-label="Trạng thái">${statusBadge}</td>
              <td data-label="Tham gia" class="t-xs t-muted">${u.joined}</td>
              <td data-label="Thao tác" class="cell-actions" style="text-align:right">
                ${u.role !== 'admin' ? `
                  <div class="row" style="gap:4px;justify-content:flex-end">
                    <button type="button" class="btn btn-ghost btn-sm" data-edit-user="${u.id}" title="Chỉnh sửa thông tin">
                      <i data-lucide="pencil"></i>Sửa
                    </button>
                    <button type="button" class="btn btn-ghost btn-sm ${isLocked ? 't-success' : 't-warning'}" data-toggle-lock="${u.id}" title="${isLocked ? 'Mở khóa' : 'Khóa tài khoản'}">
                      <i data-lucide="${isLocked ? 'unlock' : 'lock'}"></i>${isLocked ? 'Mở khóa' : 'Khóa'}
                    </button>
                    <button type="button" class="btn btn-ghost btn-sm t-error" data-delete-user="${u.id}" title="Xóa tài khoản khỏi hệ thống">
                      <i data-lucide="trash-2"></i>Xóa
                    </button>
                  </div>
                ` : '<span class="t-xs t-muted">Toàn quyền</span>'}
              </td>
            </tr>
          `;
        }).join("");

        // Handle Edit User
        $$("[data-edit-user]").forEach(btn => {
          btn.onclick = () => {
            const uid = btn.dataset.editUser;
            const u = users.find(x => x.id === uid);
            if (!u) return;

            $("#edit-user-id").value = u.id;
            $("#edit-user-name").value = u.name;
            $("#edit-user-email").value = u.email;
            $("#edit-user-phone").value = u.phone === "--" ? "" : u.phone;
            $("#edit-user-role").value = u.role;
            $("#edit-user-password").value = "";

            $("#edit-user-dialog").showModal();
            refreshIcons();
          };
        });

        // Handle Delete User
        $$("[data-delete-user]").forEach(btn => {
          btn.onclick = async () => {
            const uid = btn.dataset.deleteUser;
            const u = users.find(x => x.id === uid);
            if (!u) return;

            const ok = await confirm({
              title: `Xác nhận xóa tài khoản ${u.name}?`,
              message: `Tài khoản ${u.name} (${u.email}) sẽ bị xóa khỏi hệ thống. Các tin đăng liên quan sẽ được tự động hạ gỡ. Thao tác này không thể phục hồi.`,
              confirmText: "Xác nhận xóa",
              cancelText: "Hủy bỏ",
              tone: "danger",
              icon: "trash-2"
            });

            if (ok) {
              try {
                if (typeof TSV_API !== "undefined") {
                  await TSV_API.Admin.xoaNguoiDung(uid);
                }
                users = users.filter(x => x.id !== uid);
                updateCounts();
                renderUsers();
                toast({ type: "success", title: "Đã xóa người dùng thành công!", msg: `Tài khoản ${u.name} đã được gỡ bỏ.` });
              } catch (err) {
                toast({ type: "error", title: "Lỗi xóa người dùng", msg: err.message });
              }
            }
          };
        });

        // Toggle Lock/Unlock confirmation
        $$("[data-toggle-lock]").forEach(btn => {
          btn.onclick = async () => {
            const uid = btn.dataset.toggleLock;
            const u = users.find(x => x.id === uid);
            if (!u) return;
            const willLock = u.status !== "locked";

            const ok = await confirm({
              title: willLock ? `Khóa tài khoản ${u.name}?` : `Mở khóa tài khoản ${u.name}?`,
              message: willLock 
                ? "Tài khoản bị khóa sẽ không thể đăng nhập hoặc thực hiện thao tác trên nền tảng."
                : "Người dùng sẽ có thể đăng nhập và tiếp tục sử dụng dịch vụ bình thường.",
              confirmText: willLock ? "Khóa tài khoản" : "Mở khóa",
              cancelText: "Hủy",
              tone: willLock ? "danger" : "sage",
              icon: willLock ? "lock" : "unlock"
            });

            if (ok) {
              try {
                if (typeof TSV_API !== "undefined") {
                  await TSV_API.Admin.doiTrangThaiUser(uid, willLock ? 0 : 1);
                }
                u.status = willLock ? "locked" : "active";
                u.trangThaiTaiKhoan = willLock ? 0 : 1;
                renderUsers();
                toast({ type: "success", title: "Cập nhật tài khoản thành công!", msg: `${willLock ? 'Đã khóa' : 'Đã mở khóa'} tài khoản ${u.name}.` });
              } catch (err) {
                toast({ type: "error", title: "Lỗi cập nhật", msg: err.message });
              }
            }
          };
        });

        refreshIcons();
      }

      // Handle Edit User Form Submit
      $("#edit-user-form").onsubmit = async (e) => {
        e.preventDefault();
        const uid = $("#edit-user-id").value;
        const name = $("#edit-user-name").value.trim();
        const email = $("#edit-user-email").value.trim();
        const phone = $("#edit-user-phone").value.trim();
        const role = $("#edit-user-role").value;
        const pass = $("#edit-user-password").value.trim();

        if (!name || !email) return;

        const roleMap = {
          tenant: "SinhVien",
          landlord: "ChuTro",
          admin: "QuanTri"
        };

        try {
          if (typeof TSV_API !== "undefined") {
            const payload = {
              hoTen: name,
              email: email,
              soDienThoai: phone || null,
              vaiTro: roleMap[role] || "SinhVien"
            };
            if (pass) payload.matKhauMoi = pass;

            await TSV_API.Admin.suaNguoiDung(uid, payload);
          }

          const u = users.find(x => x.id === uid);
          if (u) {
            u.name = name;
            u.email = email;
            u.phone = phone || "--";
            u.role = role;
          }

          $("#edit-user-dialog").close();
          updateCounts();
          renderUsers();
          toast({ type: "success", title: "Cập nhật thông tin thành công!", msg: `Đã lưu hồ sơ người dùng ${name}.` });
        } catch (err) {
          toast({ type: "error", title: "Lỗi cập nhật", msg: err.message });
        }
      };

      // Create User Modal
      $("#create-user-form").onsubmit = async (e) => {
        e.preventDefault();
        const name = $("#new-user-name").value.trim();
        const email = $("#new-user-email").value.trim();
        const phone = $("#new-user-phone") ? $("#new-user-phone").value.trim() : "";
        const role = $("#new-user-role").value;

        if (!name || !email) return;

        const roleMap = {
          tenant: "SinhVien",
          landlord: "ChuTro",
          admin: "QuanTri"
        };

        try {
          if (typeof TSV_API !== "undefined") {
            const res = await TSV_API.Admin.taoNguoiDung({
              hoTen: name,
              email: email,
              soDienThoai: phone || "0900000000",
              vaiTro: roleMap[role] || "SinhVien",
              matKhau: "123456"
            });
            toast({ type: "success", title: "Đã tạo tài khoản thành công!", msg: `Mật khẩu mặc định: 123456` });
          } else {
            const initials = name.split(" ").map(w => w[0]).slice(-2).join("").toUpperCase();
            const newId = `U00${users.length + 1}`;
            users.unshift({
              id: newId,
              name,
              email,
              phone: phone || "--",
              role,
              status: "active",
              trangThaiTaiKhoan: 1,
              joined: "Hôm nay",
              initials: initials || "ND",
              soPhong: 0
            });
            toast({ type: "success", title: "Đã tạo tài khoản người dùng mới!" });
          }

          createModal.close();
          $("#create-user-form").reset();
          await loadUsers();
        } catch (err) {
          toast({ type: "error", title: "Lỗi tạo tài khoản", msg: err.message });
        }
      };

      // Role tabs
      roleTabs.addEventListener("click", e => {
        const btn = e.target.closest("button");
        if (btn) {
          $$("#user-role-tabs button").forEach(b => {
            b.classList.remove("is-active");
            b.setAttribute("aria-selected", "false");
          });
          btn.classList.add("is-active");
          btn.setAttribute("aria-selected", "true");
          activeRole = btn.dataset.roleFilter;
          renderUsers();
        }
      });

      $("#user-search").oninput = (e) => {
        searchQuery = e.target.value.trim().toLowerCase();
        renderUsers();
      };

      $("#user-status-filter").onchange = (e) => {
        activeStatus = e.target.value;
        renderUsers();
      };

      await loadUsers();
    })();