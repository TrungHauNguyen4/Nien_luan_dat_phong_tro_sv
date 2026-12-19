(function () {
      const { $, validateForm, toast } = TSV;

      // Handle role from query parameter
      const urlParams = new URLSearchParams(window.location.search);
      const role = urlParams.get("role") || (typeof TSV_API !== "undefined" ? TSV_API.getUserRole() : "landlord");

      const pwInput = $("#new-pw");
      const meter = $("#pw-meter-change");
      const hint = $("#pw-hint-text");

      pwInput.addEventListener("input", () => {
        const val = pwInput.value;
        let score = 0;
        if (val.length >= 6) score++;
        if (val.length >= 8) score++;
        if (/[A-Z]/.test(val) && /[0-9]/.test(val)) score++;
        if (/[^A-Za-z0-9]/.test(val)) score++;

        meter.dataset.level = score;
        const labels = ["Chưa nhập", "Mật khẩu yếu", "Trung bình", "Khá mạnh", "Rất an toàn!"];
        hint.textContent = `Độ mạnh: ${labels[score]}`;
      });

      const form = $("#change-pw-form");
      const btn = $("#btn-save-pw");

      form.onsubmit = async (e) => {
        e.preventDefault();
        if (!validateForm(form)) return;

        const curPw = $("#cur-pw").value;
        const newPw = $("#new-pw").value;

        btn.classList.add("is-loading");
        try {
          if (typeof TSV_API !== "undefined" && TSV_API.getToken()) {
            await TSV_API.Auth.changePassword(curPw, newPw);
          }
          toast({
            type: "success",
            title: "Đổi mật khẩu thành công!",
            msg: "Mật khẩu tài khoản của bạn đã được cập nhật an toàn."
          });
          form.reset();
          meter.dataset.level = 0;
          hint.textContent = "Độ mạnh mật khẩu mới";
        } catch (err) {
          toast({
            type: "error",
            title: "Lỗi đổi mật khẩu",
            msg: err.message || "Mật khẩu hiện tại không chính xác."
          });
        } finally {
          btn.classList.remove("is-loading");
        }
      };
    })();