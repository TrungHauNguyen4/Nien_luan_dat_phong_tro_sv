(function () {
  const { $, validateForm, toast, refreshIcons } = TSV;

  const viewStep1 = $("#view-step1");
  const viewStep2 = $("#view-step2");
  const viewStep3 = $("#view-step3");

  const formStep1 = $("#form-step1");
  const btnSubmitStep1 = $("#btn-submit-step1");
  const emailInput = $("#forgot-email");

  const formStep2 = $("#form-step2");
  const btnSubmitStep2 = $("#btn-submit-step2");
  const otpInput = $("#inp-otp");
  const newPassInput = $("#inp-new-pass");
  const confirmPassInput = $("#inp-confirm-pass");
  const otpDemoVal = $("#otp-demo-val");
  const step2EmailLabel = $("#step2-email-label");

  const btnBackStep1 = $("#btn-back-step1");
  const btnResendOtp = $("#btn-resend-otp");
  const resendCountdown = $("#resend-countdown");
  const btnToggleNewPw = $("#btn-toggle-new-pw");

  const pwMeter = $("#pw-meter-forgot");
  const pwHint = $("#pw-hint-forgot");

  let currentEmail = "";
  let resendTimer = null;
  let remainingSeconds = 60;

  // Toggle ẩn/hiện mật khẩu
  if (btnToggleNewPw && newPassInput) {
    btnToggleNewPw.onclick = () => {
      const isPass = newPassInput.type === "password";
      newPassInput.type = isPass ? "text" : "password";
      btnToggleNewPw.innerHTML = `<i data-lucide="${isPass ? 'eye-off' : 'eye'}"></i>`;
      refreshIcons();
    };
  }

  // Đo độ mạnh mật khẩu mới
  if (newPassInput && pwMeter && pwHint) {
    newPassInput.addEventListener("input", () => {
      const val = newPassInput.value;
      let score = 0;
      if (val.length >= 6) score++;
      if (val.length >= 8) score++;
      if (/[A-Z]/.test(val) && /[0-9]/.test(val)) score++;
      if (/[^A-Za-z0-9]/.test(val)) score++;

      pwMeter.dataset.level = score;
      const labels = ["Chưa nhập", "Mật khẩu yếu", "Trung bình", "Khá an toàn", "Rất mạnh!"];
      pwHint.textContent = `Độ mạnh: ${labels[score]}`;
    });
  }

  // Bộ đếm thời gian gửi lại mã OTP
  function startResendCountdown() {
    if (resendTimer) clearInterval(resendTimer);
    remainingSeconds = 60;
    if (btnResendOtp) {
      btnResendOtp.disabled = true;
      btnResendOtp.style.opacity = "0.6";
      btnResendOtp.innerHTML = `<i data-lucide="rotate-cw"></i>Gửi lại mã OTP (<span id="resend-countdown">${remainingSeconds}</span>s)`;
    }

    resendTimer = setInterval(() => {
      remainingSeconds--;
      const cdEl = $("#resend-countdown");
      if (cdEl) cdEl.textContent = remainingSeconds;

      if (remainingSeconds <= 0) {
        clearInterval(resendTimer);
        resendTimer = null;
        if (btnResendOtp) {
          btnResendOtp.disabled = false;
          btnResendOtp.style.opacity = "1";
          btnResendOtp.innerHTML = `<i data-lucide="rotate-cw"></i>Gửi lại mã OTP`;
          refreshIcons();
        }
      }
    }, 1000);
    refreshIcons();
  }

  // BƯỚC 1: Gửi yêu cầu OTP qua Email
  if (formStep1) {
    formStep1.onsubmit = async (e) => {
      e.preventDefault();
      if (!validateForm(formStep1)) return;

      const email = emailInput.value.trim();
      btnSubmitStep1.classList.add("is-loading");

      try {
        let res = null;
        if (window.TSV_API) {
          res = await TSV_API.Auth.forgotPassword(email);
        }

        currentEmail = email;
        step2EmailLabel.textContent = email;

        // Cập nhật mã OTP demo hiển thị trực quan
        if (res && res.maOtpDemo) {
          otpDemoVal.textContent = res.maOtpDemo;
        } else {
          otpDemoVal.textContent = "123456";
        }

        // Chuyển sang Bước 2
        viewStep1.style.display = "none";
        viewStep2.style.display = "block";
        viewStep3.style.display = "none";

        startResendCountdown();

        toast({
          type: "success",
          title: "Đã tạo mã xác thực OTP!",
          msg: `Mã OTP đã được cấp. Bạn có 10 phút để đặt lại mật khẩu.`
        });

        if (otpInput) {
          setTimeout(() => otpInput.focus(), 150);
        }
      } catch (err) {
        toast({
          type: "error",
          title: "Không thể cấp OTP",
          msg: err.message || "Không tìm thấy tài khoản với email này."
        });
      } finally {
        btnSubmitStep1.classList.remove("is-loading");
        refreshIcons();
      }
    };
  }

  // Nút gửi lại mã OTP ở Bước 2
  if (btnResendOtp) {
    btnResendOtp.onclick = async () => {
      if (remainingSeconds > 0) return;
      if (!currentEmail) return;

      btnResendOtp.disabled = true;
      try {
        if (window.TSV_API) {
          const res = await TSV_API.Auth.forgotPassword(currentEmail);
          if (res && res.maOtpDemo) {
            otpDemoVal.textContent = res.maOtpDemo;
          }
        }
        startResendCountdown();
        toast({
          type: "info",
          title: "Đã gửi lại mã OTP",
          msg: "Mã xác thực mới đã được cập nhật thành công."
        });
      } catch (err) {
        btnResendOtp.disabled = false;
        toast({
          type: "error",
          title: "Lỗi gửi lại mã",
          msg: err.message || "Vui lòng thử lại sau."
        });
      }
    };
  }

  // Quay lại Bước 1
  if (btnBackStep1) {
    btnBackStep1.onclick = () => {
      viewStep2.style.display = "none";
      viewStep1.style.display = "block";
      viewStep3.style.display = "none";
      refreshIcons();
    };
  }

  // BƯỚC 2: Xác thực OTP & Đổi mật khẩu mới
  if (formStep2) {
    formStep2.onsubmit = async (e) => {
      e.preventDefault();
      if (!validateForm(formStep2)) return;

      const otp = otpInput.value.trim();
      const newPass = newPassInput.value;
      const confirmPass = confirmPassInput.value;

      if (otp.length !== 6) {
        toast({ type: "warning", title: "Mã OTP chưa đủ 6 số", msg: "Vui lòng nhập đầy đủ 6 chữ số mã OTP." });
        otpInput.focus();
        return;
      }

      if (newPass !== confirmPass) {
        toast({ type: "warning", title: "Mật khẩu không khớp", msg: "Mật khẩu xác nhận phải trùng khớp với mật khẩu mới." });
        confirmPassInput.focus();
        return;
      }

      btnSubmitStep2.classList.add("is-loading");

      try {
        if (window.TSV_API) {
          await TSV_API.Auth.resetPassword(currentEmail, otp, newPass);
        }

        if (resendTimer) clearInterval(resendTimer);

        // Chuyển sang Bước 3: Thành công
        viewStep1.style.display = "none";
        viewStep2.style.display = "none";
        viewStep3.style.display = "flex";

        toast({
          type: "success",
          title: "Đổi mật khẩu thành công!",
          msg: "Bạn có thể đăng nhập bằng mật khẩu mới ngay bây giờ."
        });
      } catch (err) {
        toast({
          type: "error",
          title: "Xác thực thất bại",
          msg: err.message || "Mã OTP không chính xác hoặc đã hết hạn."
        });
      } finally {
        btnSubmitStep2.classList.remove("is-loading");
        refreshIcons();
      }
    };
  }

  refreshIcons();
})();
