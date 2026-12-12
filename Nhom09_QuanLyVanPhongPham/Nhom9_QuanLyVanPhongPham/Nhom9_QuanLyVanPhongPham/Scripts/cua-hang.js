(() => {
    "use strict";

    const progressBar = document.getElementById("ajax-progress-bar");
    function setProgress(active) {
        if (!progressBar) return;
        progressBar.classList.toggle("is-active", Boolean(active));
    }

    // Gợi ý tìm kiếm thông minh: hiện ngay khi bấm vào ô hoặc gõ bất kỳ ký tự nào
    const searchForm = document.querySelector("[data-suggest-url]");
    if (searchForm && window.fetch) {
        const input = searchForm.querySelector("input[name=tuKhoa]");
        const panel = document.getElementById("search-suggest-panel");
        const detailBase = searchForm.dataset.detailBase || "/SanPham/ChiTiet";
        const moneyFmt = new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 2 });
        let wait, request;
        let activeIdx = -1;

        function closeSuggest() {
            if (!panel || !input) return;
            panel.hidden = true;
            input.setAttribute("aria-expanded", "false");
            activeIdx = -1;
        }

        function highlightText(name, keyword) {
            const frag = document.createDocumentFragment();
            if (!keyword) {
                frag.append(document.createTextNode(name));
                return frag;
            }
            const idx = name.toLowerCase().indexOf(keyword.toLowerCase());
            if (idx < 0) {
                frag.append(document.createTextNode(name));
                return frag;
            }
            if (idx > 0) frag.append(document.createTextNode(name.slice(0, idx)));
            const mark = document.createElement("mark");
            mark.textContent = name.slice(idx, idx + keyword.length);
            frag.append(mark);
            if (idx + keyword.length < name.length) {
                frag.append(document.createTextNode(name.slice(idx + keyword.length)));
            }
            return frag;
        }

        function renderSuggestions(items, value) {
            if (!panel || !input) return;
            panel.textContent = "";
            activeIdx = -1;

            const header = document.createElement("div");
            header.className = "search-suggest-head";
            header.textContent = value
                ? "Gợi ý sản phẩm chứa \"" + value + "\""
                : "Sản phẩm gợi ý nổi bật";
            panel.append(header);

            if (!items || items.length === 0) {
                const empty = document.createElement("div");
                empty.className = "search-suggest-empty";
                empty.textContent = "Không tìm thấy sản phẩm nào khớp với \"" + value + "\".";
                panel.append(empty);
            } else {
                const list = document.createElement("div");
                list.className = "search-suggest-list";
                items.slice(0, 8).forEach(row => {
                    const id = row.MaSanPham || row.maSanPham;
                    const ten = row.TenSanPham || row.tenSanPham || "";
                    const gia = Number(row.GiaBan != null ? row.GiaBan : row.giaBan);
                    const coTuyChon = Boolean(row.CoTuyChon != null ? row.CoTuyChon : row.coTuyChon);
                    const conHang = Boolean(row.ConHang != null ? row.ConHang : row.conHang);
                    const dvt = row.donViTinh || row.DonViTinh || "";

                    const item = document.createElement("a");
                    item.className = "search-suggest-item";
                    item.setAttribute("role", "option");
                    item.href = detailBase + "/" + id;

                    const icon = document.createElement("i");
                    icon.className = "bi bi-search search-suggest-ico";
                    icon.setAttribute("aria-hidden", "true");

                    const nameWrap = document.createElement("span");
                    nameWrap.className = "search-suggest-name";
                    nameWrap.append(highlightText(ten, value));

                    const meta = document.createElement("span");
                    meta.className = "search-suggest-price" + (conHang ? "" : " is-out");
                    meta.textContent = conHang
                        ? (coTuyChon ? "Từ " : "") + moneyFmt.format(gia) + " đ" + (dvt ? " / " + dvt : "")
                        : "Hết hàng";

                    item.append(icon, nameWrap, meta);
                    list.append(item);
                });
                panel.append(list);

                if (value) {
                    const allLink = document.createElement("a");
                    allLink.className = "search-suggest-all";
                    allLink.href = searchForm.action + "?tuKhoa=" + encodeURIComponent(value);
                    allLink.innerHTML = '<span>Xem tất cả kết quả cho "</span><strong></strong><span>"</span> <i class="bi bi-arrow-right" aria-hidden="true"></i>';
                    allLink.querySelector("strong").textContent = value;
                    panel.append(allLink);
                }
            }

            panel.hidden = false;
            input.setAttribute("aria-expanded", "true");
        }

        async function fetchSuggestions(value) {
            if (request) request.abort();
            const current = new AbortController();
            request = current;
            try {
                const query = value ? "?tuKhoa=" + encodeURIComponent(value) : "";
                const response = await fetch(searchForm.dataset.suggestUrl + query, { signal: current.signal });
                if (!response.ok || current.signal.aborted) return;
                const data = await response.json();
                if (current.signal.aborted || value !== input.value.trim()) return;
                renderSuggestions(data.SanPham || data.sanPham || [], value);
            } catch {
                // Giữ nguyên form tìm kiếm khi API không khả dụng.
            }
        }

        if (input && panel) {
            input.addEventListener("focus", () => {
                clearTimeout(wait);
                fetchSuggestions(input.value.trim());
            });
            input.addEventListener("input", () => {
                clearTimeout(wait);
                const value = input.value.trim();
                wait = setTimeout(() => fetchSuggestions(value), 140);
            });
            input.addEventListener("keydown", event => {
                if (panel.hidden) return;
                const links = [...panel.querySelectorAll(".search-suggest-item, .search-suggest-all")];
                if (event.key === "Escape") {
                    closeSuggest();
                } else if (event.key === "ArrowDown" && links.length > 0) {
                    event.preventDefault();
                    activeIdx = (activeIdx + 1) % links.length;
                    links.forEach((l, i) => l.classList.toggle("is-focused", i === activeIdx));
                } else if (event.key === "ArrowUp" && links.length > 0) {
                    event.preventDefault();
                    activeIdx = (activeIdx - 1 + links.length) % links.length;
                    links.forEach((l, i) => l.classList.toggle("is-focused", i === activeIdx));
                } else if (event.key === "Enter" && activeIdx >= 0 && links[activeIdx]) {
                    event.preventDefault();
                    window.location.href = links[activeIdx].href;
                }
            });
            document.addEventListener("click", event => {
                if (!event.target.closest(".market-search-wrap")) closeSuggest();
            });
            searchForm.addEventListener("submit", () => closeSuggest());
        }
    }

    // Đồng hồ đếm ngược khuyến mãi
    document.querySelectorAll("[data-countdown]").forEach(label => {
        const end = Date.parse(label.dataset.countdown);
        if (!Number.isFinite(end)) return;
        const tick = () => {
            const seconds = Math.max(0, Math.floor((end - Date.now()) / 1000));
            label.textContent = seconds ? Math.floor(seconds / 86400) + " ngày " +
                Math.floor(seconds / 3600) % 24 + " giờ " + Math.floor(seconds / 60) % 60 + " phút " + seconds % 60 + " giây" : "Đã hết hạn";
            if (!seconds) clearInterval(timer);
        };
        const timer = setInterval(tick, 1000);
        tick();
    });

    // =========================================================================
    // 1. LỌC & PHÂN TRANG KHÔNG TẢI LẠI TRANG (/SanPham)
    // =========================================================================
    const catalogSelector = "[data-catalog-root]";
    if (document.querySelector(catalogSelector) && window.fetch && window.DOMParser) {
        let catalogAbort;
        let filterDebounce;

        function buildFormUrl(form) {
            const url = new URL(form.action, window.location.origin);
            const params = new URLSearchParams();
            const fd = new FormData(form);
            fd.forEach((value, key) => {
                const str = String(value).trim();
                if (str !== "") params.append(key, str);
            });
            url.search = params.toString();
            return url.pathname + url.search;
        }

        function updateHeaderActiveNav(urlStr) {
            try {
                const parsed = new URL(urlStr, window.location.origin);
                const isSale = (parsed.searchParams.get("giamGia") || "").toLowerCase() === "true";
                document.querySelectorAll(".shop-nav-link").forEach(link => {
                    const href = link.getAttribute("href") || "";
                    if (link.classList.contains("nav-sale")) {
                        link.classList.toggle("is-active", isSale);
                    } else if (href.toLowerCase().indexOf("/sanpham") >= 0) {
                        link.classList.toggle("is-active", !isSale);
                    }
                });
            } catch (_) { }
        }

        async function loadCatalog(url, options) {
            const opts = options || {};
            const root = document.querySelector(catalogSelector);
            if (!root) return;
            if (catalogAbort) catalogAbort.abort();
            const controller = new AbortController();
            catalogAbort = controller;

            const activeEl = document.activeElement;
            const focusId = activeEl && root.contains(activeEl) && activeEl.id ? activeEl.id : null;
            const selStart = focusId && typeof activeEl.selectionStart === "number" ? activeEl.selectionStart : null;
            const selEnd = focusId && typeof activeEl.selectionEnd === "number" ? activeEl.selectionEnd : null;

            const mainCol = root.querySelector(".cat-main");
            if (mainCol) mainCol.classList.add("is-ajax-loading");
            setProgress(true);

            try {
                const response = await fetch(url, {
                    credentials: "same-origin",
                    headers: { "X-Requested-With": "XMLHttpRequest" },
                    signal: controller.signal
                });
                if (!response.ok || controller.signal.aborted) throw new Error("HTTP " + response.status);
                const html = await response.text();
                if (controller.signal.aborted) return;

                const doc = new DOMParser().parseFromString(html, "text/html");
                const nextRoot = doc.querySelector(catalogSelector);
                if (!nextRoot) {
                    window.location.href = url;
                    return;
                }

                // Giữ trạng thái mở/đóng của các nhóm accordion trong bộ lọc
                const prevOpen = [...root.querySelectorAll(".cat-accordion")].map(d => d.open);
                nextRoot.querySelectorAll(".cat-accordion").forEach((d, idx) => {
                    if (idx < prevOpen.length && prevOpen[idx]) d.open = true;
                });

                root.replaceWith(nextRoot);
                nextRoot.querySelectorAll("[data-reveal]").forEach(el => el.classList.add("revealed"));

                if (doc.title) document.title = doc.title;
                if (!opts.skipPush) {
                    history.pushState({ ajaxCatalog: true, url }, "", url);
                }
                updateHeaderActiveNav(url);

                // Khôi phục con trỏ nếu đang gõ trong ô từ khóa hoặc khoảng giá
                if (focusId) {
                    const nextInput = document.getElementById(focusId);
                    if (nextInput) {
                        nextInput.focus({ preventScroll: true });
                        if (selStart !== null && nextInput.setSelectionRange && nextInput.type !== "number") {
                            try { nextInput.setSelectionRange(selStart, selEnd); } catch (_) { }
                        }
                    }
                } else if (opts.scrollToGrid) {
                    const target = nextRoot.querySelector(".cat-sortbar") || nextRoot;
                    const y = target.getBoundingClientRect().top + window.scrollY - 145;
                    window.scrollTo({ top: Math.max(0, y), behavior: "smooth" });
                }
            } catch (err) {
                if (err && err.name === "AbortError") return;
                const currentMain = document.querySelector(catalogSelector + " .cat-main");
                if (currentMain) currentMain.classList.remove("is-ajax-loading");
                showFavToast(false, "Kết nối tạm gián đoạn. Vui lòng thử bấm lại.");
            } finally {
                if (catalogAbort === controller) {
                    setProgress(false);
                }
            }
        }

        // Bấm các nút danh mục, danh mục con, khoảng giá nhanh, sắp xếp, phân trang, xóa lọc
        document.addEventListener("click", event => {
            if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            const link = event.target.closest(
                "[data-catalog-root] .cat-tile, " +
                "[data-catalog-root] .cat-subchip, " +
                "[data-catalog-root] .cat-price-pill, " +
                "[data-catalog-root] .cat-sort-pill, " +
                "[data-catalog-root] .cat-reset-link, " +
                "[data-catalog-root] .cat-active-clear, " +
                "[data-catalog-root] .paging-link, " +
                "[data-catalog-root] [data-ajax-nav], " +
                ".masthead .category-menu .menu-links a, " +
                ".masthead .shop-nav-link"
            );
            if (!link || !document.querySelector(catalogSelector)) return;
            const href = link.getAttribute("href");
            if (!href) return;
            const parsed = new URL(href, window.location.origin);
            if (parsed.origin !== window.location.origin) return;
            const pathLower = parsed.pathname.toLowerCase();
            if (pathLower !== "/sanpham" && pathLower !== "/sanpham/index") return;

            event.preventDefault();
            const catMenu = link.closest("details.category-menu");
            if (catMenu) catMenu.open = false;
            loadCatalog(parsed.pathname + parsed.search, {
                scrollToGrid: link.dataset.ajaxScroll === "true"
            });
        });

        // Submit form bộ lọc (cả thanh tìm kiếm header khi đang ở trang Sản phẩm)
        document.addEventListener("submit", event => {
            const f = event.target;
            if (!document.querySelector(catalogSelector)) return;
            if (f.id === "loc-san-pham") {
                event.preventDefault();
                clearTimeout(filterDebounce);
                loadCatalog(buildFormUrl(f));
            } else if (f.matches(".market-search")) {
                event.preventDefault();
                loadCatalog(buildFormUrl(f));
            }
        });

        // Tự động lọc mượt ngay khi tick checkbox (giảm giá, còn hàng, thương hiệu, danh mục)
        document.addEventListener("change", event => {
            const form = event.target.closest("#loc-san-pham");
            if (!form) return;
            if (event.target.type === "checkbox") {
                clearTimeout(filterDebounce);
                loadCatalog(buildFormUrl(form));
            }
        });

        // Lọc mượt có trễ nhẹ khi gõ từ khóa hoặc nhập khoảng giá
        document.addEventListener("input", event => {
            const form = event.target.closest("#loc-san-pham");
            if (!form) return;
            if (event.target.id === "catalog-keyword" || event.target.id === "tuGia" || event.target.id === "denGia") {
                clearTimeout(filterDebounce);
                filterDebounce = setTimeout(() => {
                    loadCatalog(buildFormUrl(form));
                }, 420);
            }
        });

        window.addEventListener("popstate", () => {
            if (document.querySelector(catalogSelector)) {
                loadCatalog(window.location.pathname + window.location.search, { skipPush: true });
            }
        });
    }

    // =========================================================================
    // 2. LỌC & PHÂN TRANG KHÔNG TẢI LẠI TRANG (/DonHang)
    // =========================================================================
    const ordersSelector = "[data-orders-ajax-root]";
    if (document.querySelector(ordersSelector) && window.fetch && window.DOMParser) {
        async function loadOrders(url, skipPush) {
            const root = document.querySelector(ordersSelector);
            if (!root) return;
            root.classList.add("is-ajax-loading");
            setProgress(true);
            try {
                const res = await fetch(url, { credentials: "same-origin", headers: { "X-Requested-With": "XMLHttpRequest" } });
                if (!res.ok) throw new Error();
                const doc = new DOMParser().parseFromString(await res.text(), "text/html");
                const next = doc.querySelector(ordersSelector);
                if (next) {
                    root.replaceWith(next);
                    if (!skipPush) history.pushState({ ajaxOrders: true }, "", url);
                }
            } catch (_) {
                root.classList.remove("is-ajax-loading");
            } finally {
                setProgress(false);
            }
        }
        document.addEventListener("change", event => {
            const f = event.target.closest("[data-orders-filter]");
            if (!f) return;
            const u = new URL(f.action, window.location.origin);
            const p = new URLSearchParams(new FormData(f));
            u.search = p.toString();
            loadOrders(u.pathname + u.search, false);
        });
        document.addEventListener("submit", event => {
            const f = event.target.closest("[data-orders-filter]");
            if (!f) return;
            event.preventDefault();
            const u = new URL(f.action, window.location.origin);
            const p = new URLSearchParams(new FormData(f));
            u.search = p.toString();
            loadOrders(u.pathname + u.search, false);
        });
        document.addEventListener("click", event => {
            const link = event.target.closest("[data-orders-ajax-root] .paging a");
            if (!link || event.ctrlKey || event.metaKey || event.shiftKey) return;
            event.preventDefault();
            const u = new URL(link.href, window.location.origin);
            loadOrders(u.pathname + u.search, false);
        });
    }

    // =========================================================================
    // 3. CHI TIẾT SẢN PHẨM: ĐỒNG BỘ PHÂN LOẠI -> ẢNH, GIÁ, TỒN KHO & BỘ ĐẾM
    // =========================================================================
    const detailRoot = document.querySelector("[data-product-detail]");
    if (detailRoot) {
        const mainImg = detailRoot.querySelector("[data-gallery-main]");
        const caption = detailRoot.querySelector("[data-gallery-caption]");
        const priceEl = detailRoot.querySelector("[data-detail-price]");
        const origEl = detailRoot.querySelector("[data-detail-original]");
        const discountEl = detailRoot.querySelector("[data-detail-discount]");
        const stockStatusEl = detailRoot.querySelector("[data-detail-stock-status]");
        const qtyAvailEl = detailRoot.querySelector("[data-detail-qty-avail]");
        const selectedLabel = detailRoot.querySelector("[data-selected-variant-label]");
        const thumbLinks = detailRoot.querySelectorAll("[data-gallery-link]");

        detailRoot.querySelectorAll("input[data-stock]").forEach(radio => {
            radio.addEventListener("change", () => {
                const quantity = radio.form && radio.form.querySelector("input[name=soLuong]");
                const stock = Number(radio.dataset.stock) || 1;
                if (quantity) {
                    quantity.max = String(stock);
                    if (quantity.valueAsNumber > stock) quantity.value = String(stock);
                    if (!Number.isFinite(quantity.valueAsNumber) || quantity.valueAsNumber < 1) quantity.value = "1";
                }
                if (priceEl && radio.dataset.variantPrice) priceEl.textContent = radio.dataset.variantPrice;
                if (origEl) {
                    const orig = radio.dataset.variantOriginal || "";
                    origEl.textContent = orig;
                    origEl.hidden = !orig;
                }
                if (discountEl) {
                    const disc = radio.dataset.variantDiscount || "";
                    discountEl.textContent = disc;
                    discountEl.hidden = !disc;
                }
                if (selectedLabel && radio.dataset.variantName) {
                    selectedLabel.textContent = radio.dataset.variantName;
                    selectedLabel.classList.add("is-chosen");
                }
                if (stockStatusEl) stockStatusEl.textContent = stock > 0 ? "Còn hàng" : "Tạm hết hàng";
                if (mainImg && (radio.dataset.galleryIndex !== undefined || radio.dataset.variantImage)) {
                    const galleryEl = detailRoot.querySelector("[data-gallery]");
                    const targetIdx = radio.dataset.galleryIndex !== undefined ? Number(radio.dataset.galleryIndex) : NaN;
                    if (galleryEl && !Number.isNaN(targetIdx)) {
                        galleryEl.dispatchEvent(new CustomEvent("gallery:select", {
                            detail: {
                                index: targetIdx,
                                captionText: radio.dataset.variantName || "",
                                fallbackSrc: radio.dataset.variantImage || ""
                            }
                        }));
                    } else if (radio.dataset.variantImage) {
                        mainImg.src = radio.dataset.variantImage;
                        mainImg.alt = (radio.dataset.variantName ? "Phân loại " + radio.dataset.variantName : mainImg.alt);
                        if (caption && radio.dataset.variantName) {
                            caption.textContent = "Phân loại: " + radio.dataset.variantName;
                            caption.hidden = false;
                        }
                    }
                    mainImg.classList.remove("is-variant-pop");
                    void mainImg.offsetWidth;
                    mainImg.classList.add("is-variant-pop");
                }
            });
        });

        const stepper = detailRoot.querySelector("[data-detail-stepper]");
        if (stepper) {
            const qtyInput = stepper.querySelector("input[name=soLuong]");
            stepper.querySelectorAll("[data-qty-step]").forEach(btn => {
                btn.addEventListener("click", () => {
                    if (!qtyInput) return;
                    const min = Number(qtyInput.min) || 1;
                    const max = Number(qtyInput.max) || 9999;
                    const cur = Number.isFinite(qtyInput.valueAsNumber) ? qtyInput.valueAsNumber : min;
                    qtyInput.value = String(Math.max(min, Math.min(max, cur + Number(btn.dataset.qtyStep))));
                });
            });
        }
    } else {
        document.querySelectorAll("input[data-stock]").forEach(radio => radio.addEventListener("change", () => {
            const quantity = radio.form && radio.form.querySelector("input[name=soLuong]");
            if (!quantity) return;
            quantity.max = radio.dataset.stock;
            if (quantity.valueAsNumber > Number(quantity.max)) quantity.value = quantity.max;
        }));
    }

    // Xem trước ảnh khi tải lên
    document.querySelectorAll("[data-image-preview]").forEach(input => {
        const preview = document.getElementById(input.dataset.imagePreview);
        if (!preview) return;
        let url;
        input.addEventListener("change", () => {
            if (url) URL.revokeObjectURL(url);
            const file = input.files[0];
            preview.hidden = !file || !["image/jpeg", "image/png"].includes(file.type) || file.size > 2 * 1024 * 1024;
            if (preview.hidden) preview.removeAttribute("src");
            else preview.src = url = URL.createObjectURL(file);
        });
    });

    // =========================================================================
    // 4. SHOPEE VOUCHER PICKER KHÔNG TẢI LẠI TRANG (/DonHang/DatHang)
    // =========================================================================
    if (document.getElementById("checkout-form") && window.fetch && window.DOMParser) {
        async function applyVoucherAjax(code) {
            const form = document.getElementById("checkout-form");
            const dialog = document.getElementById("voucher-modal");
            if (!form) return;
            const codeInput = form.querySelector("#MaGiamGia");
            if (codeInput && typeof code === "string") codeInput.value = code.trim();
            if (dialog && dialog.open && dialog.close) dialog.close();

            const summary = document.querySelector(".checkout-summary-col");
            const voucherSec = form.querySelector(".voucher-section");
            if (summary) summary.classList.add("is-ajax-loading");
            if (voucherSec) voucherSec.classList.add("is-ajax-loading");
            setProgress(true);

            try {
                const fd = new FormData(form);
                fd.set("apDung", "true");
                const res = await fetch(form.action, {
                    method: "POST",
                    credentials: "same-origin",
                    headers: { "X-Requested-With": "XMLHttpRequest" },
                    body: new URLSearchParams(fd)
                });
                if (!res.ok) throw new Error();
                const doc = new DOMParser().parseFromString(await res.text(), "text/html");

                const nextToken = doc.querySelector("#checkout-form input[name=__RequestVerificationToken]");
                const curToken = form.querySelector("input[name=__RequestVerificationToken]");
                if (nextToken && curToken) curToken.value = nextToken.value;

                const nextConfirm = doc.querySelector("#checkout-form input[name=MaXacNhan]");
                const curConfirm = form.querySelector("input[name=MaXacNhan]");
                if (nextConfirm && curConfirm) curConfirm.value = nextConfirm.value;

                const nextVoucher = doc.querySelector(".voucher-section");
                if (nextVoucher && voucherSec) voucherSec.replaceWith(nextVoucher);

                const nextSummary = doc.querySelector(".checkout-summary-col");
                if (nextSummary && summary) summary.replaceWith(nextSummary);

                const nextMobile = doc.querySelector(".checkout-submit-mobile");
                const curMobile = form.querySelector(".checkout-submit-mobile");
                if (nextMobile && curMobile) curMobile.replaceWith(nextMobile);

                const nextModal = doc.getElementById("voucher-modal");
                if (nextModal && dialog) dialog.innerHTML = nextModal.innerHTML;
            } catch (_) {
                if (summary) summary.classList.remove("is-ajax-loading");
                if (voucherSec) voucherSec.classList.remove("is-ajax-loading");
                showFavToast(false, "Chưa áp dụng được mã giảm giá. Hãy thử lại.");
            } finally {
                setProgress(false);
            }
        }

        document.addEventListener("click", event => {
            const openBtn = event.target.closest("[data-open-voucher-modal]");
            if (openBtn) {
                const dialog = document.getElementById("voucher-modal");
                const codeInput = document.querySelector("#checkout-form #MaGiamGia");
                const modalInput = dialog && dialog.querySelector("[data-modal-voucher-input]");
                if (modalInput && codeInput) modalInput.value = codeInput.value || "";
                if (dialog && dialog.showModal) dialog.showModal();
                return;
            }

            const closeBtn = event.target.closest("[data-close-voucher-modal]");
            if (closeBtn) {
                const dialog = document.getElementById("voucher-modal");
                if (dialog && dialog.close) dialog.close();
                return;
            }

            const dialog = document.getElementById("voucher-modal");
            if (dialog && event.target === dialog && dialog.close) {
                dialog.close();
                return;
            }

            const pickBtn = event.target.closest("[data-pick-voucher]");
            if (pickBtn && !pickBtn.disabled) {
                applyVoucherAjax(pickBtn.dataset.pickVoucher);
                return;
            }

            const removeBtn = event.target.closest("[data-remove-voucher]");
            if (removeBtn) {
                applyVoucherAjax("");
                return;
            }

            const manualBtn = event.target.closest("[data-modal-apply-manual]");
            if (manualBtn) {
                const modalInput = document.querySelector("#voucher-modal [data-modal-voucher-input]");
                applyVoucherAjax(modalInput ? modalInput.value : "");
                return;
            }

            const applyBtn = event.target.closest("[data-apply-voucher-btn]");
            if (applyBtn) {
                event.preventDefault();
                const codeInput = document.querySelector("#checkout-form #MaGiamGia");
                applyVoucherAjax(codeInput ? codeInput.value : "");
            }
        });

        document.addEventListener("keydown", event => {
            if (event.key === "Enter" && event.target.matches("[data-modal-voucher-input]")) {
                event.preventDefault();
                applyVoucherAjax(event.target.value);
            }
        });
    }

    // Bật/tắt khung Sửa đánh giá & Phản hồi từ Shop trên trang chi tiết sản phẩm
    document.addEventListener("click", event => {
        const toggleBtn = event.target.closest("[data-toggle-review-box]");
        if (!toggleBtn) return;
        const targetId = toggleBtn.dataset.toggleReviewBox;
        const box = targetId ? document.getElementById(targetId) : null;
        if (!box) return;
        box.hidden = !box.hidden;
        if (!box.hidden) {
            const ta = box.querySelector("textarea");
            if (ta) setTimeout(() => ta.focus(), 40);
        }
    });

    // Hộp thoại Hủy đơn trên trang Chi tiết đơn hàng
    const cancelModal = document.getElementById("cancel-order-modal");
    if (cancelModal) {
        document.querySelectorAll("[data-open-cancel-modal]").forEach(btn => {
            btn.addEventListener("click", () => {
                if (cancelModal.showModal) cancelModal.showModal();
                else cancelModal.setAttribute("open", "");
                const ta = cancelModal.querySelector("textarea[name=lyDo]");
                if (ta) setTimeout(() => ta.focus(), 50);
            });
        });
        cancelModal.querySelectorAll("[data-close-cancel-modal]").forEach(btn => {
            btn.addEventListener("click", () => {
                if (cancelModal.close) cancelModal.close();
                else cancelModal.removeAttribute("open");
            });
        });
        cancelModal.addEventListener("click", event => {
            if (event.target === cancelModal && cancelModal.close) cancelModal.close();
        });
    }

    // =========================================================================
    // 5. THÔNG BÁO BÊN PHẢI KHI BẤM YÊU THÍCH
    // =========================================================================
    let favToastTimer;
    function showFavToast(added, errorText) {
        const toast = document.getElementById("thong-bao-yeu-thich");
        if (!toast) return;
        const msg = toast.querySelector("[data-fav-toast-message]");
        const link = toast.querySelector("[data-fav-toast-link]");
        const icon = toast.querySelector("i");
        toast.classList.toggle("error", Boolean(errorText));
        if (errorText) {
            if (msg) msg.textContent = errorText;
            if (link) link.hidden = true;
            if (icon) icon.className = "bi bi-exclamation-circle-fill";
        } else {
            if (msg) msg.textContent = added
                ? "Đã thêm sản phẩm vào mục yêu thích"
                : "Đã bỏ sản phẩm khỏi mục yêu thích";
            if (link) link.hidden = false;
            if (icon) icon.className = added ? "bi bi-heart-fill" : "bi bi-heart";
        }
        toast.hidden = false;
        clearTimeout(favToastTimer);
        favToastTimer = setTimeout(() => { toast.hidden = true; }, 4500);
    }

    document.addEventListener("submit", async event => {
        const favForm = event.target.closest("[data-yeu-thich]");
        if (!favForm || !window.fetch) return;
        event.preventDefault();
        const button = favForm.querySelector("button");
        const error = favForm.querySelector("[data-loi-yeu-thich]");
        if (button) button.disabled = true;
        if (error) error.textContent = "";
        try {
            const response = await fetch(favForm.action, {
                method: "POST", credentials: "same-origin",
                headers: { "X-Requested-With": "XMLHttpRequest" },
                body: new URLSearchParams(new FormData(favForm))
            });
            if (!response.ok || response.redirected) throw new Error();
            const data = await response.json();
            if (!data.thanhCong) throw new Error();
            if (!data.yeuThich && favForm.dataset.danhSach === "true") {
                const card = favForm.closest(".product-card");
                if (card) card.remove();
                const remaining = document.querySelectorAll(".wishlist-grid .product-card").length;
                const countEl = document.querySelector(".wishlist-count-pill strong");
                if (countEl) countEl.textContent = String(remaining);
                const empty = document.querySelector("[data-yeu-thich-empty]");
                if (empty) empty.hidden = remaining > 0;
                showFavToast(false);
                return;
            }
            document.querySelectorAll("[data-yeu-thich]").forEach(other => {
                if (other.action !== favForm.action) return;
                other.elements.yeuThich.value = String(!data.yeuThich);
                const control = other.querySelector("button");
                if (!control) return;
                control.setAttribute("aria-pressed", String(data.yeuThich));
                control.setAttribute("aria-label", data.yeuThich ? "Bỏ yêu thích" : "Thêm vào yêu thích");
                control.title = data.yeuThich ? "Bỏ yêu thích" : "Thêm vào yêu thích";
                control.classList.toggle("is-active", Boolean(data.yeuThich));
                const icon = control.querySelector("i");
                if (icon) icon.className = data.yeuThich ? "bi bi-heart-fill" : "bi bi-heart";
                else control.textContent = data.yeuThich ? "♥" : "♡";
            });
            showFavToast(Boolean(data.yeuThich));
        } catch (_) {
            if (error) error.textContent = "Chưa cập nhật được yêu thích.";
            showFavToast(false, "Chưa cập nhật được yêu thích. Hãy thử lại.");
        } finally {
            if (button) button.disabled = false;
        }
    });
})();
