(() => {
    "use strict";

    const toast = document.getElementById("thong-bao-gio");
    const toastMessage = toast ? toast.querySelector("[data-toast-message]") : null;
    const motion = matchMedia("(prefers-reduced-motion: reduce)");
    let timer;
    let adding = false;

    function notify(message, error = false) {
        if (!toast || !toastMessage) return;
        toast.classList.toggle("error", error);
        toast.hidden = false;
        toastMessage.textContent = message;
        const link = toast.querySelector("a");
        if (link) link.hidden = error;
        const icon = toast.querySelector("i");
        if (icon) icon.className = error ? "bi bi-exclamation-circle-fill" : "bi bi-check-circle-fill";
        clearTimeout(timer);
        timer = setTimeout(() => {
            toast.hidden = true;
            toastMessage.textContent = "";
        }, 4200);
    }

    function flyToCart(form, button, badge) {
        const photo = form.closest(".product-card")?.querySelector(".product-image img")
            || form.closest(".details-grid")?.querySelector("[data-gallery-main]");
        if (motion.matches || !photo?.naturalWidth || !badge.animate) return;

        const source = button.getBoundingClientRect();
        const target = badge.getBoundingClientRect();
        const left = source.left + (source.width - 64) / 2;
        const top = source.top - 52;
        const dx = target.left + (target.width - 64) / 2 - left;
        const dy = target.top + (target.height - 64) / 2 - top;
        const tile = new Image();
        tile.className = "cart-flight";
        tile.alt = "";
        tile.src = photo.currentSrc || photo.src;
        Object.assign(tile.style, { width: "64px", height: "64px", left: left + "px", top: top + "px" });
        document.body.append(tile);
        const flight = tile.animate([
            { transform: "scale(1)", opacity: 1 },
            { transform: "translate(" + dx * .5 + "px," + (dy * .5 - 55) + "px) scale(.85)", opacity: 1 },
            { transform: "translate(" + dx + "px," + dy + "px) scale(.18)", opacity: .15 }
        ], { duration: 630, easing: "cubic-bezier(.3,.65,.35,1)" });
        flight.finished.then(() => tile.remove(), () => tile.remove());
    }

    async function refreshMiniCart(soLuong, tongTien) {
        const mini = document.querySelector("[data-cart-preview]");
        if (!mini) return;
        const badge = mini.querySelector("[data-cart-count]");
        if (badge && soLuong !== undefined) {
            badge.textContent = soLuong;
            badge.classList.remove("bump");
            badge.getBoundingClientRect();
            badge.classList.add("bump");
        }
        const miniTotal = mini.querySelector("[data-mini-total]");
        if (miniTotal && tongTien !== undefined) {
            miniTotal.textContent = money(Number(tongTien));
        }
        try {
            const preview = await fetch(mini.dataset.url, { headers: { "X-Requested-With": "XMLHttpRequest" }, cache: "no-store" });
            if (!preview.ok) return;
            const doc = new DOMParser().parseFromString(await preview.text(), "text/html");
            const content = doc.querySelector(".mini-cart");
            if (content) mini.querySelector(".mini-cart").replaceWith(content);
        } catch {
            // Giữ nguyên badge đã cập nhật nếu tải xem nhanh thất bại.
        }
    }

    document.addEventListener("submit", async event => {
        const form = event.target;
        const button = event.submitter;
        if (!form.matches("[data-add-cart]") || !button || button.name === "muaNgay" || !window.fetch)
            return;

        event.preventDefault();
        if (adding) return;
        adding = true;
        button.disabled = true;
        try {
            const headers = { "X-Requested-With": "XMLHttpRequest" };
            const response = await fetch(form.action, { method: "POST", headers, body: new FormData(form) });
            const result = await response.json();
            notify(result.thongBao, !response.ok);
            if (!response.ok) return;

            const mini = document.querySelector("[data-cart-preview]");
            const badge = mini && mini.querySelector("[data-cart-count]");
            if (badge) flyToCart(form, button, badge);
            await refreshMiniCart(result.soLuong, result.tongTien);
        } catch {
            notify("Chưa nhận được xác nhận. Mở giỏ hàng để kiểm tra.", true);
        } finally {
            adding = false;
            button.disabled = false;
        }
    });

    const formatter = new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 2 });
    const money = amount => formatter.format(amount) + " đ";
    const rows = Array.from(document.querySelectorAll("[data-cart-row]"));

    function recalculate() {
        let quantity = 0;
        let total = 0;
        rows.forEach(row => {
            const input = row.querySelector("input[name=soLuong]");
            const saved = Number(row.dataset.quantity);
            const current = input && input.validity.valid ? input.valueAsNumber : saved;
            const unit = Number(row.dataset.unit);
            const lineTotalEl = row.querySelector("[data-line-total]");
            if (input && lineTotalEl) lineTotalEl.textContent = money(unit * current);
            quantity += current;
            total += unit * current;
        });
        const countEl = document.querySelector("[data-cart-page-count]");
        const headingCount = document.querySelector("[data-cart-heading-count]");
        const totalEl = document.querySelector("[data-cart-total]");
        if (countEl) countEl.textContent = quantity;
        if (headingCount) headingCount.textContent = quantity + " sản phẩm";
        if (totalEl) totalEl.textContent = money(total);
    }

    async function syncRowToServer(row, form, input) {
        if (!window.fetch || !form || !input) return;
        const min = Number(input.min) || 1;
        const max = Number(input.max) || 9999;
        let val = Number.isFinite(input.valueAsNumber) ? Math.round(input.valueAsNumber) : min;
        val = Math.max(min, Math.min(max, val));
        input.value = String(val);
        recalculate();

        if (val === Number(row.dataset.quantity)) return;
        try {
            const response = await fetch(form.action, {
                method: "POST",
                credentials: "same-origin",
                headers: { "X-Requested-With": "XMLHttpRequest" },
                body: new URLSearchParams(new FormData(form))
            });
            const data = await response.json();
            if (response.ok && data.thanhCong) {
                row.dataset.quantity = String(data.soLuongDong || val);
                recalculate();
                refreshMiniCart(data.soLuong, data.tongTien);
            } else {
                input.value = row.dataset.quantity;
                recalculate();
                notify(data.thongBao || "Số lượng vượt mức hiện có.", true);
            }
        } catch {
            notify("Chưa đồng bộ được số lượng. Vui lòng thử lại.", true);
        }
    }

    rows.forEach(row => {
        const form = row.querySelector("[data-auto-cart-form]");
        const input = row.querySelector("input[name=soLuong]");
        if (!input || !form) return;
        let saveTimer;

        form.addEventListener("submit", event => {
            event.preventDefault();
            clearTimeout(saveTimer);
            syncRowToServer(row, form, input);
        });

        input.addEventListener("input", () => {
            recalculate();
            clearTimeout(saveTimer);
            saveTimer = setTimeout(() => syncRowToServer(row, form, input), 260);
        });

        input.addEventListener("blur", () => {
            clearTimeout(saveTimer);
            syncRowToServer(row, form, input);
        });

        row.querySelectorAll("[data-quantity-step]").forEach(button => {
            button.hidden = false;
            button.addEventListener("click", () => {
                const min = Number(input.min) || 1;
                const max = Number(input.max) || 9999;
                const current = Number.isFinite(input.valueAsNumber) ? input.valueAsNumber : min;
                const next = Math.max(min, Math.min(max, current + Number(button.dataset.quantityStep)));
                input.value = String(next);
                recalculate();
                clearTimeout(saveTimer);
                syncRowToServer(row, form, input);
            });
        });
    });

    document.querySelectorAll("[data-print]").forEach(button => {
        button.addEventListener("click", () => window.print());
    });
})();
