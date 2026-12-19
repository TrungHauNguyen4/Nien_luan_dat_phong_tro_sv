(function () {
      const { toast, confirm } = TSV;
      const emailCb = document.getElementById("pref-email-notif");
      const smsCb = document.getElementById("pref-sms-notif");
      const pushCb = document.getElementById("pref-push-notif");

      async function loadNotifSettings() {
        if (!window.TSV_API?.isAuthenticated() || !window.TSV_API?.ThongBao) return;
        try {
          const res = await TSV_API.ThongBao.getCaiDat();
          const d = res?.duLieu;
          if (d) {
            if (emailCb) emailCb.checked = !!d.nhanThongBaoEmail;
            if (smsCb) smsCb.checked = !!d.nhanThongBaoSms;
            if (pushCb) pushCb.checked = d.nhanThongBaoDay !== false;
          }
        } catch {}
      }

      async function saveNotifSettings() {
        if (!window.TSV_API?.isAuthenticated() || !window.TSV_API?.ThongBao) {
          toast({ type: "success", title: "Đã lưu cài đặt!", timeout: 2000 });
          return;
        }
        try {
          await TSV_API.ThongBao.capNhatCaiDat({
            nhanThongBaoEmail: emailCb ? emailCb.checked : true,
            nhanThongBaoSms: smsCb ? smsCb.checked : true,
            nhanThongBaoDay: pushCb ? pushCb.checked : true,
            chiNhanTinKhanCap: false
          });
          toast({ type: "success", title: "Đã lưu cài đặt thông báo!", timeout: 2000 });
        } catch (err) {
          toast({ type: "error", title: "Không thể lưu cài đặt", msg: err.message || "Vui lòng thử lại." });
        }
      }

      [emailCb, smsCb, pushCb].forEach(el => {
        if (el) el.onchange = saveNotifSettings;
      });

      document.querySelectorAll("select").forEach(el => {
        el.onchange = () => {
          toast({ type: "success", title: "Đã lưu cài đặt!", timeout: 2000 });
        };
      });

      loadNotifSettings();

      document.getElementById("btn-delete-account").onclick = async () => {
        const ok = await confirm({
          title: "Xác nhận xóa tài khoản vĩnh viễn?",
          message: "Toàn bộ thông tin tài khoản và dữ liệu phòng của bạn sẽ bị xóa khỏi hệ thống. Thao tác này không thể phục hồi.",
          confirmText: "Tôi chắc chắn, xóa tài khoản",
          cancelText: "Hủy bỏ",
          tone: "danger"
        });
        if (ok) {
          try {
            if (typeof TSV_API !== "undefined" && TSV_API.getToken()) {
              await TSV_API.Auth.deleteAccount();
            } else {
              localStorage.clear();
            }
            toast({ type: "success", title: "Đã xóa tài khoản thành công!", msg: "Đang quay về trang đăng nhập..." });
            setTimeout(() => {
              window.location.href = "login.html";
            }, 1200);
          } catch (err) {
            toast({ type: "error", title: "Không thể xóa tài khoản", msg: err.message || "Vui lòng thử lại sau." });
          }
        }
      };
    })();