(function () {
      const { $, $$, validateForm, toast } = TSV;

      // Toggle password visibility
      const pwInput = $("#login-pw");
      const btnToggle = $("#btn-toggle-pw");
      if (btnToggle && pwInput) {
        btnToggle.addEventListener("click", (e) => {
          e.preventDefault();
          e.stopPropagation();
          const isPw = pwInput.type === "password";
          pwInput.type = isPw ? "text" : "password";
          btnToggle.setAttribute("aria-label", isPw ? "Ẩn mật khẩu" : "Hiện mật khẩu");
          btnToggle.innerHTML = `<i data-lucide="${isPw ? 'eye-off' : 'eye'}" class="i-sm"></i>`;
          if (window.lucide) {
            window.lucide.createIcons({
              root: btnToggle,
              attrs: { "stroke-width": 1.9 }
            });
          } else if (TSV && TSV.refreshIcons) {
            TSV.refreshIcons();
          }
          pwInput.focus();
        });
      }

      // Submit
      const form = $("#login-form");
      const btnSubmit = $("#btn-submit-login");

      form.onsubmit = async (e) => {
        e.preventDefault();
        if (!validateForm(form)) return;

        const email = $("#login-email").value.trim();
        const matKhau = $("#login-pw").value;

        btnSubmit.classList.add("is-loading");
        btnSubmit.disabled = true;

        try {
          const res = await TSV_API.Auth.login(email, matKhau);
          toast({
            type: "success",
            title: "Đăng nhập thành công!",
            msg: `Xin chào ${res.nguoiDung.hoTen}! Đang chuyển hướng vào bảng điều khiển...`
          });

          const redirectUrl = new URLSearchParams(location.search).get("redirect");
          setTimeout(() => {
            if (redirectUrl) {
              window.location.href = redirectUrl;
              return;
            }
            if (res.nguoiDung.vaiTro === "QuanTri") {
              window.location.href = "admin-dashboard.html";
            } else if (res.nguoiDung.vaiTro === "ChuTro") {
              window.location.href = "landlord-dashboard.html";
            } else {
              window.location.href = "student-dashboard.html";
            }
          }, 700);
        } catch (err) {
          toast({
            type: "error",
            title: "Đăng nhập không thành công",
            msg: err.message || "Vui lòng kiểm tra lại email hoặc mật khẩu."
          });
        } finally {
          btnSubmit.classList.remove("is-loading");
          btnSubmit.disabled = false;
        }
      };
    })();