(() => {
    "use strict";

    const root = document.querySelector("[data-internal-chat]");
    if (!root) return;

    const toggleBtn = root.querySelector("[data-ichat-toggle]");
    const closeBtn = root.querySelector("[data-ichat-close]");
    const drawer = root.querySelector("[data-ichat-drawer]");
    const unreadEl = root.querySelector("[data-ichat-unread]");
    const messagesEl = root.querySelector("[data-ichat-messages]");
    const errorEl = root.querySelector("[data-ichat-error]");
    const form = root.querySelector("[data-ichat-form]");
    const input = root.querySelector("[data-ichat-input]");
    const mentionMenu = root.querySelector("[data-ichat-mentions]");
    const toastHost = document.querySelector("[data-internal-toast-host]");

    const pollUrl = root.dataset.pollUrl;
    const sendUrl = root.dataset.sendUrl;
    const readUrl = root.dataset.readUrl;
    const myUserId = Number(root.dataset.userId || 0);
    const isAdmin = root.dataset.userRole === "Admin";

    let isOpen = false;
    let members = [];
    let lastNotifiedId = -1;
    let initialized = false;
    let activeToastEl = null;
    let toastHideTimer = null;
    let mentionCandidates = [];
    let mentionIndex = 0;

    function getToken() {
        const el = form && form.querySelector("input[name=__RequestVerificationToken]");
        return el ? el.value : "";
    }

    function showError(msg) {
        if (!errorEl) return;
        errorEl.textContent = msg || "";
        errorEl.hidden = !msg;
    }

    // Tạo nội dung tin nhắn có tô nổi bật các đoạn @tenDangNhap
    function buildMentionFragment(text, isTaggedMe) {
        const frag = document.createDocumentFragment();
        const regex = /@([A-Za-z0-9_.\-]+)/g;
        let lastIndex = 0;
        let match;
        while ((match = regex.exec(text)) !== null) {
            if (match.index > lastIndex) {
                frag.append(document.createTextNode(text.slice(lastIndex, match.index)));
            }
            const span = document.createElement("span");
            span.className = "ichat-mention" + (isTaggedMe ? " is-me-mention" : "");
            span.textContent = match[0];
            frag.append(span);
            lastIndex = regex.lastIndex;
        }
        if (lastIndex < text.length) {
            frag.append(document.createTextNode(text.slice(lastIndex)));
        }
        return frag;
    }

    function renderMessages(list) {
        if (!messagesEl) return;
        const wasAtBottom = messagesEl.scrollHeight - messagesEl.scrollTop - messagesEl.clientHeight < 65;
        const prevCount = Number(messagesEl.dataset.msgCount || -1);
        messagesEl.textContent = "";

        if (!list || list.length === 0) {
            const empty = document.createElement("div");
            empty.className = "ichat-empty";
            empty.textContent = "Chưa có tin nhắn nội bộ nào. Hãy gửi tin nhắn đầu tiên hoặc gõ @ để nhắc tên đồng nghiệp.";
            messagesEl.append(empty);
            messagesEl.dataset.msgCount = "0";
            return;
        }

        const frag = document.createDocumentFragment();
        list.forEach(m => {
            const row = document.createElement("div");
            row.className = "ichat-row " + (m.laCuaToi ? "is-me" : "is-other") + (m.tagToi ? " is-tagged-me" : "");

            const bubble = document.createElement("div");
            bubble.className = "ichat-bubble";

            if (!m.laCuaToi) {
                const sender = document.createElement("div");
                sender.className = "ichat-sender";
                const name = document.createElement("span");
                name.textContent = m.tenNguoiGui || m.tenDangNhapGui || "Nội bộ";
                const role = document.createElement("span");
                role.className = "ichat-role-tag " + (m.laAdminGui ? "is-admin" : "is-staff");
                role.textContent = m.vaiTroGui || "";
                sender.append(name, role);
                bubble.append(sender);
            }

            const body = document.createElement("p");
            body.className = "ichat-body";
            body.append(buildMentionFragment(m.noiDung || "", Boolean(m.tagToi)));

            const time = document.createElement("small");
            time.className = "ichat-time";
            time.textContent = m.thoiGian || "";

            bubble.append(body, time);
            row.append(bubble);
            frag.append(row);
        });

        messagesEl.append(frag);
        messagesEl.dataset.msgCount = String(list.length);
        if (wasAtBottom || list.length !== prevCount) {
            messagesEl.scrollTop = messagesEl.scrollHeight;
        }
    }

    // Toast kiểu Zalo chống chồng lặp: luôn chỉ 1 popup, popup cũ tự mờ dần biến mất nhường chỗ cho popup mới
    function dismissToast(el) {
        if (!el || !el.isConnected) return;
        el.classList.remove("is-visible");
        el.classList.add("is-leaving");
        setTimeout(() => {
            if (el.isConnected) el.remove();
            if (activeToastEl === el) activeToastEl = null;
        }, 240);
    }

    function showZaloToast(msg) {
        if (!toastHost || !msg) return;
        clearTimeout(toastHideTimer);

        const createNewToast = () => {
            toastHost.textContent = "";
            const toast = document.createElement("div");
            toast.className = "zalo-toast" + (msg.tagToi ? " is-tagged" : "");
            toast.setAttribute("role", "status");

            const avatar = document.createElement("span");
            avatar.className = "zalo-toast-avatar";
            avatar.textContent = msg.laAdminGui ? "AD" : "NV";

            const body = document.createElement("div");
            body.className = "zalo-toast-body";

            const top = document.createElement("div");
            top.className = "zalo-toast-top";
            const sender = document.createElement("strong");
            sender.textContent = msg.tenNguoiGui || "Tin nhắn nội bộ";
            top.append(sender);
            if (msg.tagToi) {
                const pill = document.createElement("span");
                pill.className = "zalo-toast-tag-pill";
                pill.textContent = "Nhắc đến bạn";
                top.append(pill);
            }

            const text = document.createElement("p");
            text.className = "zalo-toast-text";
            text.textContent = msg.noiDung || "";

            const time = document.createElement("small");
            time.className = "zalo-toast-time";
            time.textContent = (msg.thoiGian || "") + " · Bấm để mở chat nội bộ";

            body.append(top, text, time);

            const close = document.createElement("button");
            close.type = "button";
            close.className = "zalo-toast-close";
            close.setAttribute("aria-label", "Đóng thông báo");
            close.innerHTML = '<i class="bi bi-x-lg" aria-hidden="true"></i>';
            close.addEventListener("click", event => {
                event.stopPropagation();
                clearTimeout(toastHideTimer);
                dismissToast(toast);
            });

            toast.addEventListener("click", () => {
                clearTimeout(toastHideTimer);
                dismissToast(toast);
                setOpen(true);
            });

            toast.append(avatar, body, close);
            toastHost.append(toast);
            activeToastEl = toast;

            requestAnimationFrame(() => toast.classList.add("is-visible"));
            toastHideTimer = setTimeout(() => dismissToast(toast), 5500);
        };

        // Nếu đang có thông báo cũ, cho mờ dần rồi thay thế bằng thông báo mới (không xếp chồng)
        if (activeToastEl && activeToastEl.isConnected) {
            const oldToast = activeToastEl;
            activeToastEl = null;
            oldToast.classList.remove("is-visible");
            oldToast.classList.add("is-leaving");
            setTimeout(() => {
                if (oldToast.isConnected) oldToast.remove();
                createNewToast();
            }, 220);
        } else {
            createNewToast();
        }
    }

    function updateUnreadBadge(count) {
        if (!unreadEl) return;
        const n = Number(count || 0);
        unreadEl.textContent = String(n);
        unreadEl.hidden = isOpen || n <= 0;
    }

    function applyData(data) {
        if (!data) return;
        members = Array.isArray(data.thanhVien) ? data.thanhVien : [];
        const messages = Array.isArray(data.tinNhan) ? data.tinNhan : [];
        updateUnreadBadge(data.chuaDoc);

        if (isOpen) {
            renderMessages(messages);
        }

        const incoming = messages.filter(m => m.maNguoiGui !== myUserId);
        const latestIncoming = incoming.length > 0 ? incoming[incoming.length - 1] : null;

        if (!initialized) {
            initialized = true;
            // Khi mới tải trang, nếu có tin chưa đọc (đặc biệt tin mới tag mình) thì báo nhẹ 1 lần cho Nhân viên
            if (!isOpen && latestIncoming && latestIncoming.maTinNhan > Number(data.maDaDocTruoc || 0)) {
                lastNotifiedId = latestIncoming.maTinNhan;
                if (!isAdmin || latestIncoming.tagToi) {
                    showZaloToast(latestIncoming);
                }
            } else {
                lastNotifiedId = latestIncoming ? latestIncoming.maTinNhan : 0;
            }
            return;
        }

        if (latestIncoming && latestIncoming.maTinNhan > lastNotifiedId) {
            lastNotifiedId = latestIncoming.maTinNhan;
            if (!isOpen) {
                showZaloToast(latestIncoming);
            }
        }
    }

    async function poll(markRead) {
        try {
            const res = await fetch(pollUrl + "?moKhung=" + (markRead ? "true" : "false"), {
                credentials: "same-origin",
                cache: "no-store",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            });
            if (!res.ok) return;
            applyData(await res.json());
        } catch (_) { }
    }

    function setOpen(next) {
        if (!drawer || !toggleBtn) return;
        isOpen = next;
        drawer.hidden = !next;
        toggleBtn.setAttribute("aria-expanded", String(next));
        if (next) {
            if (activeToastEl) dismissToast(activeToastEl);
            updateUnreadBadge(0);
            poll(true);
            if (input) setTimeout(() => input.focus(), 60);
        } else {
            hideMentionMenu();
        }
    }

    // Gợi ý @tag thành viên trong ô nhập tin nhắn
    function hideMentionMenu() {
        if (mentionMenu) {
            mentionMenu.hidden = true;
            mentionMenu.textContent = "";
        }
        mentionCandidates = [];
        mentionIndex = 0;
    }

    function getMentionQuery() {
        if (!input) return null;
        const pos = input.selectionStart || 0;
        const before = input.value.slice(0, pos);
        const match = before.match(/(^|\s)@([A-Za-z0-9_.\-]*)$/);
        if (!match) return null;
        return {
            query: match[2].toLowerCase(),
            startIndex: pos - match[2].length - 1,
            endIndex: pos
        };
    }

    function insertMention(username) {
        const info = getMentionQuery();
        if (!info || !input) return;
        const val = input.value;
        const inserted = "@" + username + " ";
        input.value = val.slice(0, info.startIndex) + inserted + val.slice(info.endIndex);
        const newPos = info.startIndex + inserted.length;
        input.focus();
        input.setSelectionRange(newPos, newPos);
        hideMentionMenu();
    }

    function renderMentionMenu() {
        const info = getMentionQuery();
        if (!info || !mentionMenu) {
            hideMentionMenu();
            return;
        }

        const pool = [];
        if (isAdmin && members.length > 0) {
            pool.push({ tenDangNhap: "tatca", hoTen: "Tất cả nhân viên", vaiTro: "Nhắc tất cả" });
        }
        members.forEach(m => pool.push(m));

        mentionCandidates = pool.filter(m =>
            !info.query
            || (m.tenDangNhap || "").toLowerCase().includes(info.query)
            || (m.hoTen || "").toLowerCase().includes(info.query)
        );

        if (mentionCandidates.length === 0) {
            hideMentionMenu();
            return;
        }

        mentionIndex = Math.min(mentionIndex, mentionCandidates.length - 1);
        mentionMenu.textContent = "";
        const frag = document.createDocumentFragment();
        mentionCandidates.forEach((m, idx) => {
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = "ichat-mention-opt" + (idx === mentionIndex ? " is-focused" : "");
            btn.setAttribute("role", "option");

            const left = document.createElement("div");
            const strong = document.createElement("strong");
            strong.textContent = "@" + m.tenDangNhap;
            const sub = document.createElement("small");
            sub.textContent = " · " + (m.hoTen || "");
            left.append(strong, sub);

            const role = document.createElement("small");
            role.textContent = m.vaiTro || "";

            btn.append(left, role);
            btn.addEventListener("mousedown", event => {
                event.preventDefault();
                insertMention(m.tenDangNhap);
            });
            frag.append(btn);
        });
        mentionMenu.append(frag);
        mentionMenu.hidden = false;
    }

    if (input) {
        input.addEventListener("input", () => {
            mentionIndex = 0;
            renderMentionMenu();
        });
        input.addEventListener("keydown", event => {
            if (!mentionMenu || mentionMenu.hidden || mentionCandidates.length === 0) return;
            if (event.key === "ArrowDown") {
                event.preventDefault();
                mentionIndex = (mentionIndex + 1) % mentionCandidates.length;
                renderMentionMenu();
            } else if (event.key === "ArrowUp") {
                event.preventDefault();
                mentionIndex = (mentionIndex - 1 + mentionCandidates.length) % mentionCandidates.length;
                renderMentionMenu();
            } else if (event.key === "Enter" || event.key === "Tab") {
                event.preventDefault();
                insertMention(mentionCandidates[mentionIndex].tenDangNhap);
            } else if (event.key === "Escape") {
                event.preventDefault();
                hideMentionMenu();
            }
        });
        input.addEventListener("blur", () => setTimeout(hideMentionMenu, 140));
    }

    if (toggleBtn) toggleBtn.addEventListener("click", () => setOpen(!isOpen));
    if (closeBtn) closeBtn.addEventListener("click", () => setOpen(false));

    if (form) {
        form.addEventListener("submit", async event => {
            event.preventDefault();
            hideMentionMenu();
            const text = input ? input.value.trim() : "";
            if (!text) return;
            showError("");
            const submitBtn = form.querySelector("button[type=submit]");
            if (submitBtn) submitBtn.disabled = true;
            try {
                const body = new URLSearchParams();
                body.set("__RequestVerificationToken", getToken());
                body.set("noiDung", text);
                const res = await fetch(sendUrl, {
                    method: "POST",
                    credentials: "same-origin",
                    headers: { "X-Requested-With": "XMLHttpRequest" },
                    body
                });
                const data = await res.json();
                if (!res.ok || !data.thanhCong) {
                    throw new Error(data.thongBao || "Chưa gửi được tin nhắn.");
                }
                if (input) input.value = "";
                applyData(data.duLieu);
            } catch (err) {
                showError(err && err.message ? err.message : "Chưa gửi được tin nhắn.");
            } finally {
                if (submitBtn) submitBtn.disabled = false;
                if (input) input.focus();
            }
        });
    }

    poll(false);
    const timer = setInterval(() => {
        if (!document.hidden) poll(isOpen);
    }, 3000);
    window.addEventListener("beforeunload", () => clearInterval(timer));
})();
