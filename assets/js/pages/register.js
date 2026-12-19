(function () {
      const { $, validateForm, toast } = TSV;

      const pwInput = $("#reg-pw");
      const meter = $("#pw-meter");
      const strengthText = $("#pw-strength-text");

      // Password strength meter logic
      pwInput.addEventListener("input", () => {
        const val = pwInput.value;
        let score = 0;
        if (val.length >= 6) score++;
        if (val.length >= 8) score++;
        if (/[A-Z]/.test(val) && /[0-9]/.test(val)) score++;
        if (/[^A-Za-z0-9]/.test(val)) score++;

        meter.dataset.level = score;
        const labels = ["Chưa nhập", "Yếu (cần thêm số hoặc chữ hoa)", "Trung bình", "Khá mạnh", "Rất an toàn!"];
        strengthText.textContent = `Độ mạnh mật khẩu: ${labels[score]}`;
      });

      // Role in query params
      const urlParams = new URLSearchParams(window.location.search);
      if (urlParams.get("role") === "landlord") {
        $("#role-landlord").checked = true;
      }

      // Submit
      const form = $("#register-form");
      const btnSubmit = $("#btn-submit-reg");

      form.onsubmit = async (e) => {
        e.preventDefault();
        if (!validateForm(form)) return;

        const hoTen = $("#reg-name").value.trim();
        const email = $("#reg-email").value.trim();
        const soDienThoai = $("#reg-phone").value.trim();
        const matKhau = $("#reg-pw").value;
        const isLandlord = form.querySelector('input[name="role"]:checked')?.value === "landlord";
        const vaiTro = isLandlord ? "ChuTro" : "SinhVien";

        btnSubmit.classList.add("is-loading");
        btnSubmit.disabled = true;

        try {
          const res = await TSV_API.Auth.register({
            hoTen,
            email,
            soDienThoai,
            matKhau,
            vaiTro
          });

          toast({
            type: "success",
            title: "Đăng ký tài khoản thành công!",
            msg: `Chào mừng ${res.nguoiDung.hoTen} gia nhập Trọ Sinh Viên.`
          });

          setTimeout(() => {
            if (res.nguoiDung.vaiTro === "ChuTro") {
              window.location.href = "landlord-dashboard.html";
            } else {
              window.location.href = "student-dashboard.html";
            }
          }, 800);
        } catch (err) {
          toast({
            type: "error",
            title: "Đăng ký không thành công",
            msg: err.message || "Vui lòng kiểm tra lại thông tin đăng ký."
          });
        } finally {
          btnSubmit.classList.remove("is-loading");
          btnSubmit.disabled = false;
        }
      };
    })();