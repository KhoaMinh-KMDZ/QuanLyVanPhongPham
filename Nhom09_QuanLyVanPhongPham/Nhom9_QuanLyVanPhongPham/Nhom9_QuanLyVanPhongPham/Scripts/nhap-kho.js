(() => {
    "use strict";

    // 1. Chọn nhiều sản phẩm ngay trên bảng Kho hàng (/KhoHang) -> chuyển sang Tạo phiếu nhập kho
    const tableCheckboxes = [...document.querySelectorAll("[data-kho-check]")];
    const selectAll = document.querySelector("[data-kho-select-all]");
    const bulkBar = document.querySelector("[data-kho-bulk-bar]");
    const bulkCount = document.querySelector("[data-kho-bulk-count]");
    const bulkLink = document.querySelector("[data-kho-bulk-link]");
    const clearBtn = document.querySelector("[data-kho-clear]");

    if (tableCheckboxes.length > 0 && bulkBar && bulkLink) {
        const baseUrl = bulkLink.dataset.baseUrl || bulkLink.getAttribute("href");

        function syncKhoSelection() {
            const ids = tableCheckboxes.filter(cb => cb.checked).map(cb => cb.value);
            tableCheckboxes.forEach(cb => {
                const tr = cb.closest("tr");
                if (tr) tr.classList.toggle("is-selected", cb.checked);
            });
            if (bulkCount) bulkCount.textContent = String(ids.length);
            bulkBar.hidden = ids.length === 0;
            bulkLink.href = ids.length > 0 ? baseUrl + "?ids=" + encodeURIComponent(ids.join(",")) : baseUrl;
            if (selectAll) {
                selectAll.checked = ids.length > 0 && ids.length === tableCheckboxes.length;
                selectAll.indeterminate = ids.length > 0 && ids.length < tableCheckboxes.length;
            }
        }

        tableCheckboxes.forEach(cb => cb.addEventListener("change", syncKhoSelection));
        if (selectAll) {
            selectAll.addEventListener("change", () => {
                tableCheckboxes.forEach(cb => { cb.checked = selectAll.checked; });
                syncKhoSelection();
            });
        }
        if (clearBtn) {
            clearBtn.addEventListener("click", () => {
                tableCheckboxes.forEach(cb => { cb.checked = false; });
                syncKhoSelection();
            });
        }
        syncKhoSelection();
    }

    // 2. Trang Tạo phiếu yêu cầu nhập kho (/KhoHang/TaoPhieuNhap)
    const builder = document.querySelector("[data-restock-builder]");
    if (!builder) return;

    const filterInput = builder.querySelector("[data-restock-filter]");
    const pool = builder.querySelector("[data-restock-pool]");
    const tbody = builder.querySelector("[data-restock-tbody]");
    const emptyEl = builder.querySelector("[data-restock-empty]");
    const countEl = builder.querySelector("[data-restock-selected-count]");
    const form = builder.querySelector("[data-restock-form]");
    const errorEl = builder.querySelector("[data-restock-error]");

    function showErr(msg) {
        if (!errorEl) return;
        errorEl.textContent = msg || "";
        errorEl.hidden = !msg;
    }

    function syncSelectedState() {
        const rows = tbody ? [...tbody.querySelectorAll("tr[data-selected-id]")] : [];
        if (countEl) countEl.textContent = String(rows.length);
        if (emptyEl) emptyEl.hidden = rows.length > 0;
        const selectedIds = new Set(rows.map(r => r.dataset.selectedId));
        if (pool) {
            pool.querySelectorAll("[data-pick-row]").forEach(row => {
                const btn = row.querySelector("[data-pick-add]");
                if (!btn) return;
                const picked = selectedIds.has(row.dataset.id);
                btn.disabled = picked;
                btn.textContent = picked ? "Đã chọn" : "+ Chọn";
            });
        }
    }

    function addProduct(id, name, unit, stock) {
        if (!tbody || tbody.querySelector('tr[data-selected-id="' + id + '"]')) return;
        const tr = document.createElement("tr");
        tr.dataset.selectedId = id;

        const tdProd = document.createElement("td");
        const hidden = document.createElement("input");
        hidden.type = "hidden";
        hidden.name = "maSanPham";
        hidden.value = id;
        const primary = document.createElement("span");
        primary.className = "admin-cell-primary";
        primary.textContent = "#" + id + " · " + name;
        const sub = document.createElement("span");
        sub.className = "admin-cell-sub";
        sub.textContent = "ĐVT: " + (unit || "Cái");
        tdProd.append(hidden, primary, sub);

        const tdStock = document.createElement("td");
        tdStock.className = "is-num";
        tdStock.textContent = String(stock);

        const tdQty = document.createElement("td");
        tdQty.className = "is-num";
        const qty = document.createElement("input");
        qty.type = "number";
        qty.className = "restock-qty-input";
        qty.name = "soLuong";
        qty.value = "20";
        qty.min = "1";
        qty.max = "100000";
        qty.required = true;
        qty.setAttribute("aria-label", "Số lượng nhập cho " + name);
        tdQty.append(qty);

        const tdAct = document.createElement("td");
        tdAct.className = "admin-col-actions";
        const del = document.createElement("button");
        del.type = "button";
        del.className = "admin-icon-btn is-danger";
        del.dataset.pickRemove = id;
        del.title = "Bỏ sản phẩm";
        del.innerHTML = '<i class="bi bi-trash" aria-hidden="true"></i>';
        tdAct.append(del);

        tr.append(tdProd, tdStock, tdQty, tdAct);
        tbody.append(tr);
        showErr("");
        syncSelectedState();
    }

    if (pool) {
        pool.addEventListener("click", event => {
            const btn = event.target.closest("[data-pick-add]");
            if (!btn || btn.disabled) return;
            const row = btn.closest("[data-pick-row]");
            if (!row) return;
            addProduct(row.dataset.id, row.dataset.name, row.dataset.unit, row.dataset.stock);
        });
    }

    if (tbody) {
        tbody.addEventListener("click", event => {
            const btn = event.target.closest("[data-pick-remove]");
            if (!btn) return;
            const tr = btn.closest("tr");
            if (tr) tr.remove();
            syncSelectedState();
        });
    }

    if (filterInput && pool) {
        filterInput.addEventListener("input", () => {
            const q = filterInput.value.trim().toLowerCase();
            pool.querySelectorAll("[data-pick-row]").forEach(row => {
                const hay = row.dataset.search || "";
                row.hidden = q.length > 0 && !hay.includes(q);
            });
        });
    }

    if (form) {
        form.addEventListener("submit", event => {
            const rows = tbody ? tbody.querySelectorAll("tr[data-selected-id]") : [];
            const note = form.querySelector("textarea[name=ghiChu]");
            if (rows.length === 0) {
                event.preventDefault();
                showErr("Vui lòng chọn ít nhất một sản phẩm để tạo phiếu nhập kho.");
                return;
            }
            if (!note || note.value.trim().length === 0) {
                event.preventDefault();
                showErr("Bắt buộc nhập lý do / ghi chú nhập hàng trước khi gửi yêu cầu.");
                if (note) note.focus();
                return;
            }
            showErr("");
        });
    }

    syncSelectedState();
})();
