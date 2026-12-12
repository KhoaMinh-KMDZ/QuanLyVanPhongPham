(() => {
    "use strict";

    const reduced = matchMedia("(prefers-reduced-motion: reduce)");

    // Đóng menu Danh mục / dropdown dạng <details class="menu"> khi bấm chuột ra vùng ngoài hoặc nhấn Esc
    document.addEventListener("click", event => {
        document.querySelectorAll("details.menu[open]").forEach(menu => {
            if (!menu.contains(event.target)) menu.removeAttribute("open");
        });
    });
    document.addEventListener("keydown", event => {
        if (event.key !== "Escape") return;
        document.querySelectorAll("details.menu[open]").forEach(menu => menu.removeAttribute("open"));
    });

    // Mega-Menu Danh mục 2 cột: rê chuột hoặc bấm danh mục cha bên trái -> hiện danh mục con bên phải
    document.querySelectorAll("[data-mega-menu]").forEach(menu => {
        const parents = [...menu.querySelectorAll("[data-mega-parent]")];
        const panes = [...menu.querySelectorAll("[data-mega-pane]")];
        if (parents.length === 0) return;

        function activate(parentId) {
            parents.forEach(btn => {
                const active = btn.dataset.megaParent === parentId;
                btn.classList.toggle("is-active", active);
                btn.setAttribute("aria-selected", active ? "true" : "false");
            });
            panes.forEach(pane => {
                pane.hidden = pane.dataset.megaPane !== parentId;
            });
        }

        parents.forEach(btn => {
            btn.addEventListener("pointerenter", event => {
                if (event.pointerType === "mouse") activate(btn.dataset.megaParent);
            });
            btn.addEventListener("focus", () => activate(btn.dataset.megaParent));
            btn.addEventListener("click", event => {
                event.preventDefault();
                event.stopPropagation();
                activate(btn.dataset.megaParent);
            });
        });

        menu.addEventListener("toggle", () => {
            if (menu.open && !parents.some(btn => btn.classList.contains("is-active"))) {
                activate(parents[0].dataset.megaParent);
            }
        });

        menu.querySelectorAll("a[href]").forEach(link => {
            link.addEventListener("click", () => menu.removeAttribute("open"));
        });
    });

    function bindSwipe(target, step) {
        let start;
        target.addEventListener("pointerdown", event => {
            if (event.pointerType === "touch" && event.isPrimary) start = event.clientX;
        });
        target.addEventListener("pointerup", event => {
            if (start === undefined || !event.isPrimary) return;
            const distance = event.clientX - start;
            start = undefined;
            if (Math.abs(distance) >= 42) step(distance < 0 ? 1 : -1);
        });
        target.addEventListener("pointercancel", () => { start = undefined; });
    }

    const hero = document.querySelector("[data-hero]");
    const carousel = hero?.querySelector("[data-carousel]");
    if (carousel) {
        const photos = carousel.querySelector(".hero-photos");
        const slides = [...carousel.querySelectorAll("[data-slide]")];
        let active = 0;
        let timer;

        function show(index) {
            active = (index + slides.length) % slides.length;
            slides.forEach((slide, i) => slide.classList.toggle("current", i === active));
        }

        function setTimer() {
            clearInterval(timer);
            if (reduced.matches || document.hidden || slides.length < 2) return;
            timer = setInterval(() => {
                if (!carousel.matches(":hover, :focus-within")) show(active + 1);
            }, 6100);
        }

        bindSwipe(photos, direction => { show(active + direction); setTimer(); });
        document.addEventListener("visibilitychange", setTimer);
        reduced.addEventListener("change", setTimer);
        setTimer();

        hero.addEventListener("pointermove", event => {
            if (reduced.matches || event.pointerType !== "mouse") return;
            const rect = hero.getBoundingClientRect();
            hero.style.setProperty("--mx", ((event.clientX - rect.left) / rect.width - .5) * 18 + "px");
            hero.style.setProperty("--my", ((event.clientY - rect.top) / rect.height - .5) * 14 + "px");
        });
        hero.addEventListener("pointerleave", () => {
            hero.style.removeProperty("--mx");
            hero.style.removeProperty("--my");
        });
    }

    if ("IntersectionObserver" in window && !reduced.matches) {
        const observer = new IntersectionObserver(entries => entries.forEach(entry => {
            if (!entry.isIntersecting) return;
            entry.target.classList.add("revealed");
            observer.unobserve(entry.target);
        }), { threshold: .12 });
        document.querySelectorAll("[data-reveal]").forEach(element => observer.observe(element));
    }

    document.querySelectorAll(".product-image img").forEach(photo => {
        if (photo.complete) return;
        const frame = photo.closest(".product-image");
        if (!frame) return;
        const finish = () => frame.classList.remove("is-loading");
        photo.addEventListener("load", finish, { once: true });
        photo.addEventListener("error", finish, { once: true });
        frame.classList.add("is-loading");
    });

    // Bộ ảnh chi tiết sản phẩm: mũi tên trái/phải, thu nhỏ, hover zoom & lightbox phóng to
    document.querySelectorAll("[data-gallery]").forEach(gallery => {
        const links = [...gallery.querySelectorAll("[data-gallery-link]")];
        const main = gallery.querySelector("[data-gallery-main]");
        const stage = gallery.querySelector("[data-zoom-stage]") || main?.parentElement;
        const position = gallery.querySelector("[data-gallery-position]");
        const caption = gallery.querySelector("[data-gallery-caption]");
        const lightbox = document.getElementById("gallery-lightbox");
        let active = 0;

        function show(index, scroll = true, variantCaption = null) {
            if (links.length === 0 || !main) return;
            active = (index + links.length) % links.length;
            const current = links[active];
            const thumbImg = current.querySelector("img");
            main.src = current.href;
            if (thumbImg) main.alt = variantCaption ? ("Phân loại " + variantCaption) : thumbImg.alt;
            if (caption) {
                if (variantCaption) {
                    caption.textContent = "Phân loại: " + variantCaption;
                    caption.hidden = false;
                } else {
                    caption.hidden = true;
                }
            }
            if (position) position.textContent = (active + 1) + " / " + links.length;
            const highlightIdx = active >= 4 ? 3 : active;
            links.forEach((link, i) => {
                if (i === highlightIdx) link.setAttribute("aria-current", "true");
                else link.removeAttribute("aria-current");
            });
            if (scroll && !current.hidden) current.scrollIntoView({ block: "nearest", inline: "nearest", behavior: reduced.matches ? "auto" : "smooth" });
        }

        let openLightboxFn = null;

        // Đồng bộ chính xác chỉ số Gallery khi khách bấm chọn Phân loại hàng
        gallery.addEventListener("gallery:select", event => {
            const detail = event.detail || {};
            const targetIdx = Number(detail.index);
            if (!Number.isNaN(targetIdx) && links.length > 0) {
                show(targetIdx, false, detail.captionText || null);
            } else if (main && detail.fallbackSrc) {
                main.src = detail.fallbackSrc;
                if (caption && detail.captionText) {
                    caption.textContent = "Phân loại: " + detail.captionText;
                    caption.hidden = false;
                }
            }
        });

        if (links.length > 0) {
            links.forEach((link, i) => link.addEventListener("click", event => {
                if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
                event.preventDefault();
                if (link.dataset.openAllGallery === "true") {
                    // Nếu khách đang xem ảnh thuộc nhóm ẩn (>= ảnh thứ 4), mở đúng ảnh đang chọn; ngược lại mở từ ảnh thứ 4
                    if (active < 3) show(i, false);
                    if (openLightboxFn) openLightboxFn();
                    return;
                }
                show(i);
            }));
            gallery.querySelectorAll("[data-gallery-step]").forEach(button => {
                button.addEventListener("click", event => {
                    event.stopPropagation();
                    show(active + Number(button.dataset.galleryStep));
                });
            });
            if (stage) bindSwipe(stage, direction => show(active + direction));
            show(0, false);
        }

        // Hover zoom mượt trên ảnh chính
        if (stage && main && !reduced.matches) {
            stage.addEventListener("pointermove", event => {
                if (event.pointerType !== "mouse") return;
                if (event.target.closest("button") || event.target.closest(".pdetail-fav-overlay")) {
                    stage.classList.remove("is-zooming");
                    return;
                }
                const rect = stage.getBoundingClientRect();
                const x = Math.max(0, Math.min(100, ((event.clientX - rect.left) / rect.width) * 100));
                const y = Math.max(0, Math.min(100, ((event.clientY - rect.top) / rect.height) * 100));
                main.style.transformOrigin = x + "% " + y + "%";
                stage.classList.add("is-zooming");
            });
            stage.addEventListener("pointerleave", () => {
                stage.classList.remove("is-zooming");
                main.style.transformOrigin = "center center";
            });
        }

        // Lightbox phóng to toàn màn hình + thanh thumbnail đầy đủ khi bấm +N
        if (lightbox && main) {
            const lbImg = lightbox.querySelector("[data-lightbox-img]");
            const lbCaption = lightbox.querySelector("[data-lightbox-caption]");
            const lbThumbs = [...lightbox.querySelectorAll("[data-lightbox-index]")];
            const syncLightbox = () => {
                if (lbImg) {
                    lbImg.src = main.currentSrc || main.src;
                    lbImg.alt = main.alt || "";
                }
                if (lbCaption) {
                    const posText = links.length > 1 ? "(" + (active + 1) + "/" + links.length + ") " : "";
                    lbCaption.textContent = posText + (caption && !caption.hidden ? caption.textContent + " · " : "") + (main.alt || "");
                }
                lbThumbs.forEach(tb => {
                    const isCur = Number(tb.dataset.lightboxIndex) === active;
                    tb.classList.toggle("is-active", isCur);
                    if (isCur) tb.scrollIntoView({ block: "nearest", inline: "center", behavior: reduced.matches ? "auto" : "smooth" });
                });
            };
            const openLightbox = () => {
                syncLightbox();
                if (lightbox.showModal) lightbox.showModal();
                else lightbox.setAttribute("open", "");
            };
            openLightboxFn = openLightbox;

            lbThumbs.forEach(tb => {
                tb.addEventListener("click", () => {
                    show(Number(tb.dataset.lightboxIndex), false);
                    syncLightbox();
                });
            });

            gallery.querySelectorAll("[data-gallery-zoom]").forEach(btn => {
                btn.addEventListener("click", event => {
                    event.stopPropagation();
                    openLightbox();
                });
            });
            main.addEventListener("click", openLightbox);

            lightbox.querySelectorAll("[data-lightbox-close]").forEach(btn => {
                btn.addEventListener("click", () => {
                    if (lightbox.close) lightbox.close();
                    else lightbox.removeAttribute("open");
                });
            });
            lightbox.querySelectorAll("[data-lightbox-step]").forEach(btn => {
                btn.addEventListener("click", () => {
                    if (links.length > 1) {
                        show(active + Number(btn.dataset.lightboxStep), false);
                        syncLightbox();
                    }
                });
            });
            lightbox.addEventListener("click", event => {
                if (event.target === lightbox && lightbox.close) lightbox.close();
            });
        }
    });

    // Thanh trượt ngang "Gợi ý sản phẩm" (tối đa 10 SP, tự ẩn mũi tên khi tới đầu/cuối)
    document.querySelectorAll("[data-suggest-carousel]").forEach(section => {
        const track = section.querySelector("[data-carousel-track]");
        const prevBtn = section.querySelector("[data-carousel-prev]");
        const nextBtn = section.querySelector("[data-carousel-next]");
        if (!track || !prevBtn || !nextBtn) return;

        function getStepSize() {
            const firstSlide = track.querySelector(".suggest-carousel-slide");
            if (!firstSlide) return 280;
            const style = window.getComputedStyle(track);
            const gap = parseFloat(style.columnGap || style.gap) || 16;
            return firstSlide.getBoundingClientRect().width + gap;
        }

        function updateArrows() {
            const maxScroll = Math.max(0, track.scrollWidth - track.clientWidth);
            prevBtn.hidden = track.scrollLeft <= 4;
            nextBtn.hidden = maxScroll <= 4 || track.scrollLeft >= maxScroll - 4;
        }

        prevBtn.addEventListener("click", () => {
            track.scrollBy({ left: -getStepSize(), behavior: reduced.matches ? "auto" : "smooth" });
        });
        nextBtn.addEventListener("click", () => {
            track.scrollBy({ left: getStepSize(), behavior: reduced.matches ? "auto" : "smooth" });
        });

        track.addEventListener("scroll", updateArrows, { passive: true });
        window.addEventListener("resize", updateArrows, { passive: true });
        updateArrows();
        setTimeout(updateArrows, 250);
    });

    // Thu gọn / Mở rộng danh sách đánh giá (> 5 đánh giá mặc định ẩn)
    document.querySelectorAll("[data-toggle-more-reviews]").forEach(btn => {
        btn.addEventListener("click", () => {
            const section = btn.closest(".detail-reviews") || document;
            const extras = [...section.querySelectorAll("[data-extra-review]")];
            const expanded = btn.getAttribute("aria-expanded") === "true";
            const next = !expanded;
            extras.forEach(el => { el.hidden = !next; });
            btn.setAttribute("aria-expanded", String(next));
            const total = btn.dataset.total || "";
            const label = btn.querySelector("span");
            const icon = btn.querySelector("i");
            if (label) label.textContent = next ? "Thu gọn đánh giá" : "Xem tất cả đánh giá (" + total + ")";
            if (icon) icon.className = next ? "bi bi-chevron-up" : "bi bi-chevron-down";
        });
    });

    const backToTop = document.querySelector("[data-back-to-top]");
    if (backToTop) {
        const updateBackToTop = () => { backToTop.hidden = scrollY < 460; };
        addEventListener("scroll", updateBackToTop, { passive: true });
        updateBackToTop();
        backToTop.addEventListener("click", () => {
            window.scrollTo({ top: 0, behavior: reduced.matches ? "auto" : "smooth" });
        });
    }

    const dialog = document.querySelector(".confirm-dialog");
    if (dialog) {
        let pending;
        let confirmedForm;
        document.addEventListener("submit", event => {
            const form = event.target;
            if (!form.matches("[data-confirm]") || form === confirmedForm) return;
            if (!dialog.showModal) {
                if (!window.confirm(form.dataset.confirm)) event.preventDefault();
                return;
            }

            event.preventDefault();
            if (dialog.open) return;
            pending = { form, button: event.submitter };
            dialog.returnValue = "";
            dialog.querySelector("[data-confirm-message]").textContent = form.dataset.confirm;
            dialog.showModal();
        });
        dialog.addEventListener("close", () => {
            const submission = pending;
            pending = null;
            if (dialog.returnValue !== "confirm" || !submission?.form.isConnected) return;

            confirmedForm = submission.form;
            try { submission.form.requestSubmit(submission.button || undefined); }
            finally { confirmedForm = null; }
        });
    }

    const success = document.querySelector("[data-order-success]");
    if (success && !reduced.matches) {
        const colors = ["#ef7b45", "#102c46", "#48896d", "#e4a838"];
        const pieces = document.createDocumentFragment();
        for (let i = 0; i < 30; i++) {
            const angle = Math.PI * 2 * i / 30;
            const distance = 70 + Math.random() * 145;
            const piece = document.createElement("span");
            piece.className = "confetti-piece";
            piece.setAttribute("aria-hidden", "true");
            piece.style.setProperty("--x", Math.cos(angle) * distance + "px");
            piece.style.setProperty("--y", Math.sin(angle) * distance + "px");
            piece.style.setProperty("--turn", (Math.random() * 720 - 360) + "deg");
            piece.style.setProperty("--color", colors[i % colors.length]);
            piece.style.setProperty("--delay", (i % 6) * 22 + "ms");
            piece.addEventListener("animationend", () => piece.remove(), { once: true });
            pieces.append(piece);
        }
        success.append(pieces);
    }
})();
