(() => {
    "use strict";

    // 1. Nút hiện/ẩn mật khẩu (chỉ kích hoạt khi có JS để tránh nút chết khi tắt JS)
    document.querySelectorAll("[data-password-toggle]").forEach(btn => {
        const input = document.getElementById(btn.dataset.passwordToggle);
        if (!input) return;
        btn.hidden = false;
        btn.addEventListener("click", () => {
            const show = input.type === "password";
            input.type = show ? "text" : "password";
            btn.setAttribute("aria-pressed", String(show));
            btn.setAttribute("aria-label", show ? "Ẩn mật khẩu" : "Hiện mật khẩu");
            const icon = btn.querySelector("i");
            if (icon) {
                icon.classList.toggle("bi-eye", !show);
                icon.classList.toggle("bi-eye-slash", show);
            }
            input.focus({ preventScroll: true });
        });
    });

    // 2. Quy tắc mật khẩu thời gian thực (khớp chính sách server: 8–128 ký tự) & kiểm tra khớp
    document.querySelectorAll("[data-pw-source]").forEach(source => {
        const form = source.form;
        if (!form) return;
        const ruleMin = form.querySelector('[data-pw-rule="min8"]');
        const ruleMax = form.querySelector('[data-pw-rule="max128"]');
        const confirm = form.querySelector("[data-pw-confirm]");
        const matchEl = form.querySelector("[data-pw-match-status]");

        const setRuleState = (el, ok, touched) => {
            if (!el) return;
            el.classList.toggle("is-valid", ok);
            el.classList.toggle("is-invalid", !ok && touched);
            const icon = el.querySelector("i");
            if (icon) {
                icon.className = ok
                    ? "bi bi-check-circle-fill"
                    : (touched ? "bi bi-x-circle" : "bi bi-circle");
            }
        };

        const sync = () => {
            const val = source.value;
            const touched = val.length > 0;
            setRuleState(ruleMin, val.length >= 8, touched);
            setRuleState(ruleMax, val.length > 0 && val.length <= 128, touched);

            if (confirm && matchEl) {
                const cval = confirm.value;
                if (!cval) {
                    matchEl.textContent = "";
                    matchEl.classList.remove("is-valid", "is-invalid");
                } else if (cval === val) {
                    matchEl.textContent = "Mật khẩu xác nhận đã khớp.";
                    matchEl.classList.add("is-valid");
                    matchEl.classList.remove("is-invalid");
                } else {
                    matchEl.textContent = "Mật khẩu xác nhận chưa khớp.";
                    matchEl.classList.add("is-invalid");
                    matchEl.classList.remove("is-valid");
                }
            }
        };

        source.addEventListener("input", sync);
        if (confirm) confirm.addEventListener("input", sync);
        sync();
    });
})();
