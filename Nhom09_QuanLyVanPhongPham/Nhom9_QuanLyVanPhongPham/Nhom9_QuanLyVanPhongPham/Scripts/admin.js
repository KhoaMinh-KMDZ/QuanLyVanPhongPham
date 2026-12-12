(() => {
    "use strict";

    // 1. Ngăn kéo sidebar trên điện thoại
    const mq = matchMedia("(max-width: 900px)");
    const sidebar = document.getElementById("admin-sidebar");
    const toggleBtn = document.querySelector("[data-admin-toggle]");
    const backdrop = document.querySelector(".admin-backdrop");
    const closeBtn = sidebar?.querySelector("[data-admin-close]");
    const setMobileOpen = open => {
        if (!sidebar) return;
        const wasOpen = sidebar.classList.contains("is-open"), active = open && mq.matches;
        sidebar.classList.toggle("is-open", active);
        sidebar.inert = mq.matches && !active;
        if (backdrop) backdrop.hidden = !active;
        if (toggleBtn) toggleBtn.setAttribute("aria-expanded", String(active));
        document.body.classList.toggle("admin-menu-open", active);
        if (active && closeBtn) closeBtn.focus();
        else if (wasOpen && mq.matches && toggleBtn) toggleBtn.focus();
    };
    if (sidebar) {
        toggleBtn?.addEventListener("click", () => setMobileOpen(!sidebar.classList.contains("is-open")));
        document.querySelectorAll("[data-admin-close]").forEach(el => el.addEventListener("click", () => setMobileOpen(false)));
        mq.addEventListener("change", () => { setMobileOpen(false); if (!mq.matches) sidebar.inert = false; });
        document.addEventListener("keydown", e => { if (e.key === "Escape" && sidebar.classList.contains("is-open")) setMobileOpen(false); });
        setMobileOpen(false);
    }

    // 2. Hộp xác nhận xóa/hủy & chống gửi trùng form
    const dialog = document.querySelector(".confirm-dialog");
    const msgEl = dialog?.querySelector("[data-confirm-message]");
    const okBtn = dialog?.querySelector("[data-confirm-ok]");
    let pending = null, bypassForm = null;
    const confirmText = (form, btn) => {
        if (btn?.dataset.confirm) return btn.dataset.confirm;
        if (form.dataset.confirmTemplate) {
            const count = form.querySelectorAll('input[name="maDonChon"]:checked').length;
            return form.dataset.confirmTemplate.replace("{count}", String(count));
        }
        return form.dataset.confirm || "";
    };
    dialog?.addEventListener("close", () => {
        const sub = pending; pending = null;
        if (dialog.returnValue !== "confirm" || !sub || !sub.form.isConnected) {
            if (sub?.focus?.isConnected) sub.focus.focus();
            return;
        }
        bypassForm = sub.form;
        try { sub.form.requestSubmit ? sub.form.requestSubmit(sub.btn || undefined) : sub.form.submit(); }
        finally { bypassForm = null; }
    });
    document.addEventListener("submit", e => {
        const form = e.target;
        if (!(form instanceof HTMLFormElement)) return;
        const btn = e.submitter || null;
        if (btn && (btn.name === "xuatCsv" || btn.hasAttribute("data-no-loading"))) return;
        if (form.hasAttribute("data-bulk-order-form") && !form.querySelector('input[name="maDonChon"]:checked')) { e.preventDefault(); return; }
        if (form.dataset.submitting === "1") { e.preventDefault(); return; }
        const text = confirmText(form, btn);
        if (text && form !== bypassForm) {
            if (!dialog?.showModal) { if (!window.confirm(text)) { e.preventDefault(); return; } }
            else {
                e.preventDefault();
                if (dialog.open) return;
                pending = { form, btn, focus: btn || document.activeElement };
                dialog.returnValue = "";
                if (msgEl) msgEl.textContent = text;
                if (okBtn) {
                    const isPrimary = (btn?.dataset.confirmVariant || form.dataset.confirmVariant) === "primary";
                    okBtn.classList.toggle("admin-btn-primary", isPrimary);
                    okBtn.classList.toggle("admin-btn-danger", !isPrimary);
                    okBtn.textContent = btn?.dataset.confirmLabel || form.dataset.confirmLabel || "Xác nhận";
                }
                dialog.showModal();
                return;
            }
        }
        form.dataset.submitting = "1";
    });
    window.addEventListener("pageshow", () => document.querySelectorAll('form[data-submitting="1"]').forEach(f => delete f.dataset.submitting));

    // 3. Giao hàng loạt đơn hàng & đẩy đơn Chờ xác nhận lên đầu khi tick chọn
    const bulkOrders = document.querySelector("[data-bulk-order-form]");
    if (bulkOrders) {
        const tbody = bulkOrders.querySelector("tbody"), origRows = tbody ? [...tbody.children] : [];
        const boxes = [...bulkOrders.querySelectorAll('input[type="checkbox"][name="maDonChon"]:not(:disabled)')];
        const all = bulkOrders.querySelector("[data-select-all-orders]"), clear = bulkOrders.querySelector("[data-clear-order-selection]");
        const countEl = bulkOrders.querySelector("[data-selected-count]"), submit = bulkOrders.querySelector("[data-bulk-submit]");
        const bar = bulkOrders.querySelector("[data-bulk-bar]");
        const reorder = hoist => {
            if (!tbody) return;
            (hoist ? [...origRows].sort((a, b) => Number(!!b.querySelector('input[name="maDonChon"]')) - Number(!!a.querySelector('input[name="maDonChon"]'))) : origRows).forEach(tr => tbody.appendChild(tr));
        };
        const sync = () => {
            const n = boxes.filter(b => b.checked).length;
            if (countEl) countEl.textContent = String(n);
            if (submit) submit.disabled = n === 0;
            if (clear) clear.hidden = n === 0;
            bar?.classList.toggle("has-selection", n > 0);
            if (all) { all.checked = boxes.length > 0 && n === boxes.length; all.indeterminate = n > 0 && n < boxes.length; }
            boxes.forEach(b => b.closest("tr")?.classList.toggle("is-selected", b.checked));
        };
        boxes.forEach(b => b.addEventListener("change", sync));
        all?.addEventListener("change", () => { boxes.forEach(b => { b.checked = all.checked; }); reorder(all.checked); sync(); });
        clear?.addEventListener("click", () => { boxes.forEach(b => { b.checked = false; }); reorder(false); sync(); });
        sync();
    }

    // 4. Thao tác hàng loạt sản phẩm (giữ form="hang-loat-san-pham")
    const bulkProducts = document.getElementById("hang-loat-san-pham");
    if (bulkProducts) {
        const boxes = [...document.querySelectorAll('input[form="hang-loat-san-pham"]')];
        const all = document.querySelector("[data-select-all-products]");
        const count = bulkProducts.querySelector("[data-bulk-product-count]");
        const action = bulkProducts.elements.thaoTac;
        const cat = bulkProducts.querySelector("[data-bulk-product-category]");
        const sync = () => {
            const n = boxes.filter(b => b.checked).length;
            bulkProducts.hidden = n === 0;
            bulkProducts.style.display = n === 0 ? "none" : "";
            if (count) count.textContent = "Đã chọn " + n + " sản phẩm";
            if (all) { all.checked = boxes.length > 0 && n === boxes.length; all.indeterminate = n > 0 && n < boxes.length; }
            if (cat && action) { cat.hidden = action.value !== "chuyen"; bulkProducts.elements.loaiMoi.required = !cat.hidden; }
            boxes.forEach(b => b.closest("tr")?.classList.toggle("is-selected", b.checked));
        };
        all?.addEventListener("change", () => { boxes.forEach(b => { b.checked = all.checked; }); sync(); });
        boxes.forEach(b => b.addEventListener("change", sync));
        action?.addEventListener("change", sync);
        sync();
    }

    // 5. Bảng tùy chọn sản phẩm (Bước 3)
    const opts = document.querySelector("[data-product-options]");
    if (opts) {
        const rows = opts.querySelector("[data-option-rows]"), tpl = opts.querySelector("[data-option-template]");
        const transfer = opts.querySelector("[data-transfer-stock]"), addBtn = opts.querySelector("[data-add-option]");
        const rootStock = document.getElementById("ton-san-pham-goc"), rootInput = document.getElementById("SoLuongTon");
        const stockNote = document.getElementById("ghi-chu-ton-tuy-chon"), hasSaved = opts.dataset.hasExistingOptions === "true";
        const sync = () => {
            [...rows.children].forEach((row, i) => {
                row.querySelectorAll("[name]").forEach(f => { f.name = f.name.replace(/^TuyChon\[\d+\]/, "TuyChon[" + i + "]"); });
                row.querySelectorAll("[data-option-edit]").forEach(f => { f.disabled = row.hidden; if (f.type !== "checkbox") f.required = !row.hidden; });
            });
            const hasActive = rows.querySelector("tr:not([hidden])") !== null;
            rootStock.hidden = hasSaved || hasActive;
            rootInput.required = !rootStock.hidden;
            stockNote.hidden = !rootStock.hidden;
            transfer.hidden = hasSaved || !hasActive || Number(opts.dataset.openingStock) <= 0;
            if (transfer.hidden) transfer.querySelector('input[type="checkbox"]').checked = false;
        };
        addBtn.addEventListener("click", () => {
            const row = tpl.content.firstElementChild.cloneNode(true);
            row.querySelector('[name$=".DonGia"]').value = document.getElementById("DonGia").value;
            rows.appendChild(row); sync(); row.querySelector('[name$=".TenTuyChon"]').focus();
        });
        rows.addEventListener("click", e => {
            const row = e.target.closest("[data-remove-option]")?.closest("[data-option-row]");
            if (!row) return;
            if (row.dataset.saved === "true") { row.querySelector("[data-option-deleted]").value = "true"; row.hidden = true; }
            else row.remove();
            sync(); addBtn.focus();
        });
        sync();
    }

    // 6. Bộ chọn sản phẩm khuyến mãi (Bước 4B)
    const promo = document.querySelector("[data-promo-products]");
    if (promo) {
        const rows = [...promo.querySelectorAll("[data-promo-row]")], search = promo.querySelector("[data-promo-search]");
        const cat = promo.querySelector("[data-promo-category]"), count = promo.querySelector("[data-promo-count]");
        const norm = v => v.toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "").replace(/đ/g, "d");
        const sync = () => {
            const key = norm(search.value.trim());
            rows.forEach(r => {
                const show = (!cat.value || r.dataset.category === cat.value) && norm(r.textContent).includes(key);
                r.hidden = !show; r.style.display = show ? "" : "none";
            });
            count.textContent = "Đã chọn " + rows.filter(r => r.querySelector("input").checked).length + " sản phẩm";
        };
        search.addEventListener("input", sync);
        promo.addEventListener("change", sync);
        promo.querySelector("[data-promo-select-visible]").addEventListener("click", () => {
            rows.filter(r => !r.hidden).forEach(r => { r.querySelector("input").checked = true; }); sync();
        });
        sync();
    }

    // 7. In phiếu, đóng thông báo & đếm ký tự ghi chú
    document.querySelectorAll("[data-print]").forEach(b => b.addEventListener("click", () => window.print()));
    document.querySelectorAll("[data-dismiss-toast]").forEach(b => b.addEventListener("click", () => b.closest("[data-admin-toast]")?.remove()));
    document.querySelectorAll("[data-char-count]").forEach(f => {
        const el = document.getElementById(f.dataset.charCount), max = Number(f.getAttribute("maxlength")) || 500;
        if (!el) return;
        const upd = () => { el.textContent = f.value.length + " / " + max + " ký tự"; el.classList.toggle("is-warn", f.value.length >= max - 30); };
        f.addEventListener("input", upd); upd();
    });
})();
