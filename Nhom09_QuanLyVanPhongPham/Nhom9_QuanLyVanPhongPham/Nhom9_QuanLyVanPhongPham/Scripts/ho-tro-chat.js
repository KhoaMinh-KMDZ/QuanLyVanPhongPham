(() => {
    "use strict";

    function renderMessages(container, messages, perspective, emptyWelcomeHtml) {
        if (!container) return;
        const wasAtBottom = container.scrollHeight - container.scrollTop - container.clientHeight < 60;
        const prevCount = Number(container.dataset.msgCount || 0);
        container.textContent = "";

        if (!messages || messages.length === 0) {
            if (emptyWelcomeHtml) {
                const div = document.createElement("div");
                div.className = "chat-welcome";
                div.textContent = emptyWelcomeHtml;
                container.append(div);
            }
            container.dataset.msgCount = "0";
            return;
        }

        const frag = document.createDocumentFragment();
        messages.forEach(m => {
            if (m.loai === "HeThong") {
                const sys = document.createElement("div");
                sys.className = "chat-system-msg";
                const text = document.createElement("span");
                text.textContent = m.noiDung || "";
                const time = document.createElement("small");
                time.textContent = m.thoiGian || "";
                sys.append(text, time);
                frag.append(sys);
                return;
            }
            const isMe = (perspective === "customer" && m.loai === "KhachHang")
                || (perspective === "staff" && m.loai === "NhanVien");
            const row = document.createElement("div");
            row.className = "chat-bubble-row " + (isMe ? "is-me" : "is-other");
            const bubble = document.createElement("div");
            bubble.className = "chat-bubble";
            if (!isMe && m.tenNguoiGui) {
                const sender = document.createElement("span");
                sender.className = "chat-sender";
                sender.textContent = (m.loai === "NhanVien" ? "NV " : "") + m.tenNguoiGui;
                bubble.append(sender);
            }
            const body = document.createElement("p");
            body.textContent = m.noiDung || "";
            const time = document.createElement("small");
            time.textContent = m.thoiGian || "";
            bubble.append(body, time);
            row.append(bubble);
            frag.append(row);
        });
        container.append(frag);
        container.dataset.msgCount = String(messages.length);
        if (wasAtBottom || messages.length !== prevCount) {
            container.scrollTop = container.scrollHeight;
        }
    }

    function getToken(root) {
        const input = root.querySelector("input[name=__RequestVerificationToken]");
        return input ? input.value : "";
    }

    // 1. Khung chat nổi của khách hàng + Trang /HoTro
    function initCustomerWidget(root, isFullPage) {
        const toggleBtn = root.querySelector("[data-chat-toggle]");
        const closeBtn = root.querySelector("[data-chat-close]");
        const drawer = root.querySelector("[data-chat-drawer]");
        const unreadBadge = root.querySelector("[data-chat-unread]");
        const statusEl = root.querySelector("[data-chat-status]");
        const messagesEl = root.querySelector("[data-chat-messages]");
        const waitingEl = root.querySelector("[data-chat-waiting]");
        const errorEl = root.querySelector("[data-chat-error]");
        const form = root.querySelector("[data-chat-form]");
        const isAuth = isFullPage || root.dataset.isAuth === "true";
        const pollUrl = root.dataset.pollUrl;
        const sendUrl = root.dataset.sendUrl;
        let isOpen = Boolean(isFullPage);
        let timer;

        function setOpen(next) {
            if (!drawer || !toggleBtn) return;
            isOpen = next;
            drawer.hidden = !next;
            toggleBtn.setAttribute("aria-expanded", String(next));
            if (next && isAuth) {
                loadMessages(true);
                const input = form && form.querySelector("input[name=noiDung]");
                if (input && !input.disabled) setTimeout(() => input.focus(), 60);
            }
        }

        if (toggleBtn && drawer) {
            toggleBtn.addEventListener("click", () => setOpen(drawer.hidden));
        }
        if (closeBtn) {
            closeBtn.addEventListener("click", () => setOpen(false));
        }

        if (!isAuth || !pollUrl) return;

        function applyData(data) {
            if (!data) return;
            const waitingForStaff = Boolean(data.dangChoKetNoi) && !data.daKetNoi;
            if (statusEl) {
                statusEl.textContent = data.daKetNoi && data.tenNhanVienPhuTrach
                    ? "Nhân viên " + data.tenNhanVienPhuTrach + " đang hỗ trợ bạn"
                    : (waitingForStaff ? "Vui lòng chờ kết nối tới nhân viên hỗ trợ…" : "Nhắn tin để kết nối nhân viên hỗ trợ");
            }
            if (waitingEl) {
                waitingEl.hidden = !waitingForStaff;
            }
            if (form) {
                const input = form.querySelector("input[name=noiDung]");
                const btn = form.querySelector("button[type=submit]");
                if (input) {
                    input.disabled = waitingForStaff;
                    input.placeholder = waitingForStaff
                        ? "Đang chờ nhân viên tiếp nhận cuộc trò chuyện…"
                        : "Nhập tin nhắn gửi nhân viên…";
                }
                if (btn) btn.disabled = waitingForStaff;
                form.classList.toggle("is-waiting-lock", waitingForStaff);
            }
            if (unreadBadge) {
                const count = Number(data.khachChuaDoc || 0);
                unreadBadge.textContent = String(count);
                unreadBadge.hidden = isOpen || count <= 0;
            }
            if (isOpen || isFullPage) {
                renderMessages(messagesEl, data.tinNhan || [], "customer",
                    "Xin chào! Hãy gửi lời nhắn đầu tiên để yêu cầu hỗ trợ — hệ thống sẽ kết nối bạn với nhân viên Góc Văn Phòng.");
            }
        }

        async function loadMessages(markRead) {
            try {
                const res = await fetch(pollUrl + "?moKhung=" + (markRead ? "true" : "false"), {
                    credentials: "same-origin",
                    cache: "no-store",
                    headers: { "X-Requested-With": "XMLHttpRequest" }
                });
                if (!res.ok) return;
                applyData(await res.json());
            } catch (_) {
                // Giữ nguyên giao diện hiện tại khi tạm mất kết nối
            }
        }

        if (form) {
            form.addEventListener("submit", async event => {
                event.preventDefault();
                const input = form.querySelector("input[name=noiDung]");
                const submitBtn = form.querySelector("button[type=submit]");
                const text = input ? input.value.trim() : "";
                if (!text) return;
                if (errorEl) { errorEl.hidden = true; errorEl.textContent = ""; }
                if (submitBtn) submitBtn.disabled = true;
                try {
                    const body = new URLSearchParams();
                    body.set("__RequestVerificationToken", getToken(form));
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
                    applyData(data.hoiThoai);
                } catch (err) {
                    if (errorEl) {
                        errorEl.textContent = err && err.message ? err.message : "Chưa gửi được tin nhắn. Hãy thử lại.";
                        errorEl.hidden = false;
                    }
                } finally {
                    if (submitBtn) submitBtn.disabled = false;
                    if (input) input.focus();
                }
            });
        }

        loadMessages(isFullPage);
        timer = setInterval(() => {
            if (!document.hidden) loadMessages(isOpen);
        }, 3000);
        window.addEventListener("beforeunload", () => clearInterval(timer));
    }

    const customerFloat = document.querySelector("[data-customer-chat]");
    if (customerFloat) initCustomerWidget(customerFloat, false);

    const customerPage = document.querySelector("[data-customer-chat-page]");
    if (customerPage) initCustomerWidget(customerPage, true);

    // 2. Trang Hỗ trợ khách hàng của Nhân viên (/QuanLyHoTro)
    const staffRoot = document.querySelector("[data-staff-chat]");
    if (staffRoot) {
        const listEl = staffRoot.querySelector("[data-staff-chat-list]");
        const countEl = staffRoot.querySelector("[data-staff-chat-count]");
        const emptyPane = staffRoot.querySelector("[data-staff-empty]");
        const pane = staffRoot.querySelector("[data-staff-pane]");
        const customerEl = staffRoot.querySelector("[data-pane-customer]");
        const metaEl = staffRoot.querySelector("[data-pane-meta]");
        const badgeEl = staffRoot.querySelector("[data-pane-badge]");
        const leaveBtn = staffRoot.querySelector("[data-staff-leave]");
        const messagesEl = staffRoot.querySelector("[data-staff-messages]");
        const errorEl = staffRoot.querySelector("[data-staff-error]");
        const claimBar = staffRoot.querySelector("[data-staff-claim-bar]");
        const claimBtn = staffRoot.querySelector("[data-staff-claim-btn]");
        const lockedBar = staffRoot.querySelector("[data-staff-locked-bar]");
        const lockedText = staffRoot.querySelector("[data-staff-locked-text]");
        const sendForm = staffRoot.querySelector("[data-staff-send-form]");
        const leaveDialog = document.getElementById("staff-leave-dialog");

        const listUrl = staffRoot.dataset.listUrl;
        const detailUrl = staffRoot.dataset.detailUrl;
        const claimUrl = staffRoot.dataset.claimUrl;
        const sendUrl = staffRoot.dataset.sendUrl;
        const leaveUrl = staffRoot.dataset.leaveUrl;

        let activeId = Number(staffRoot.dataset.activeId || 0);

        function showError(msg) {
            if (!errorEl) return;
            errorEl.textContent = msg || "";
            errorEl.hidden = !msg;
        }

        function renderList(items) {
            if (!listEl) return;
            if (countEl) countEl.textContent = String(items.length);
            listEl.textContent = "";
            if (items.length === 0) {
                const empty = document.createElement("div");
                empty.className = "staff-chat-empty-list";
                empty.innerHTML = '<i class="bi bi-inbox" aria-hidden="true"></i><p>Chưa có tin nhắn nào từ khách hàng.</p>';
                listEl.append(empty);
                return;
            }
            const frag = document.createDocumentFragment();
            items.forEach(item => {
                const btn = document.createElement("button");
                btn.type = "button";
                const waiting = !item.maNhanVienPhuTrach;
                btn.className = "staff-chat-item"
                    + (item.maHoiThoai === activeId ? " is-active" : "")
                    + (waiting ? " is-waiting" : "");
                btn.dataset.chatThread = String(item.maHoiThoai);

                const top = document.createElement("div");
                top.className = "staff-chat-item-top";
                const name = document.createElement("strong");
                name.textContent = item.tenKhachHang || "Khách hàng";
                const time = document.createElement("small");
                time.textContent = item.capNhatLuc || "";
                top.append(name, time);

                const preview = document.createElement("p");
                preview.className = "staff-chat-item-preview";
                preview.textContent = item.tinCuoi || "Bắt đầu cuộc trò chuyện";

                const foot = document.createElement("div");
                foot.className = "staff-chat-item-foot";
                const pill = document.createElement("span");
                if (waiting) {
                    pill.className = "staff-status-pill is-waiting";
                    pill.textContent = "Chờ tiếp nhận";
                } else if (item.laCuaToi) {
                    pill.className = "staff-status-pill is-mine";
                    pill.textContent = "Bạn đang hỗ trợ";
                } else {
                    pill.className = "staff-status-pill is-other";
                    pill.textContent = "NV " + (item.tenNhanVienPhuTrach || "");
                }
                foot.append(pill);

                if (item.nhanVienChuaDoc > 0) {
                    const dot = document.createElement("span");
                    dot.className = "staff-unread-dot";
                    dot.textContent = String(item.nhanVienChuaDoc);
                    foot.append(dot);
                }

                btn.append(top, preview, foot);
                btn.addEventListener("click", () => selectThread(item.maHoiThoai));
                frag.append(btn);
            });
            listEl.append(frag);
        }

        function renderThread(data) {
            if (!data) return;
            if (emptyPane) emptyPane.hidden = true;
            if (pane) pane.hidden = false;
            if (customerEl) customerEl.textContent = data.tenKhachHang || "Khách hàng";
            if (metaEl) metaEl.textContent = data.soDienThoaiKhach ? "SĐT: " + data.soDienThoaiKhach : "Khách hàng Góc Văn Phòng";

            const waiting = !data.maNhanVienPhuTrach;
            const isMine = Boolean(data.laCuaToi);

            if (badgeEl) {
                badgeEl.className = "staff-status-pill " + (waiting ? "is-waiting" : (isMine ? "is-mine" : "is-other"));
                badgeEl.textContent = waiting
                    ? "Chờ tiếp nhận"
                    : (isMine ? "Bạn đang phụ trách" : "NV " + data.tenNhanVienPhuTrach + " đang hỗ trợ");
            }
            if (leaveBtn) leaveBtn.hidden = !isMine;
            if (claimBar) claimBar.hidden = !waiting;
            if (sendForm) sendForm.hidden = !isMine;
            if (lockedBar) {
                lockedBar.hidden = waiting || isMine;
                if (!lockedBar.hidden && lockedText) {
                    lockedText.textContent = "Cuộc trò chuyện này đang được nhân viên " + (data.tenNhanVienPhuTrach || "") + " hỗ trợ.";
                }
            }

            renderMessages(messagesEl, data.tinNhan || [], "staff", "Chưa có tin nhắn nào trong cuộc trò chuyện này.");
        }

        async function loadList() {
            try {
                const res = await fetch(listUrl, { credentials: "same-origin", cache: "no-store", headers: { "X-Requested-With": "XMLHttpRequest" } });
                if (!res.ok) return;
                const data = await res.json();
                renderList(data.danhSach || []);
            } catch (_) { }
        }

        async function selectThread(id, isPolling) {
            const changed = id !== activeId;
            activeId = id;
            if (!isPolling) showError("");
            if (changed && messagesEl) {
                messagesEl.dataset.msgCount = "-1";
            }
            listEl.querySelectorAll("[data-chat-thread]").forEach(b => {
                b.classList.toggle("is-active", Number(b.dataset.chatThread) === activeId);
            });
            try {
                const res = await fetch(detailUrl + "/" + id, { credentials: "same-origin", cache: "no-store", headers: { "X-Requested-With": "XMLHttpRequest" } });
                if (!res.ok) return;
                renderThread(await res.json());
            } catch (_) { }
        }

        async function postAction(url, extraParams) {
            showError("");
            const body = new URLSearchParams();
            body.set("__RequestVerificationToken", getToken(staffRoot));
            body.set("id", String(activeId));
            if (extraParams) {
                Object.keys(extraParams).forEach(k => body.set(k, extraParams[k]));
            }
            const res = await fetch(url, {
                method: "POST",
                credentials: "same-origin",
                headers: { "X-Requested-With": "XMLHttpRequest" },
                body
            });
            const data = await res.json();
            if (!res.ok || !data.thanhCong) {
                throw new Error(data.thongBao || "Không thể thực hiện thao tác.");
            }
            renderThread(data.hoiThoai);
            loadList();
        }

        listEl.querySelectorAll("[data-chat-thread]").forEach(btn => {
            btn.addEventListener("click", () => selectThread(Number(btn.dataset.chatThread)));
        });

        if (claimBtn) {
            claimBtn.addEventListener("click", async () => {
                if (!activeId) return;
                claimBtn.disabled = true;
                try {
                    await postAction(claimUrl);
                } catch (err) {
                    showError(err.message);
                } finally {
                    claimBtn.disabled = false;
                }
            });
        }

        if (sendForm) {
            sendForm.addEventListener("submit", async event => {
                event.preventDefault();
                if (!activeId) return;
                const input = sendForm.querySelector("input[name=noiDung]");
                const btn = sendForm.querySelector("button[type=submit]");
                const text = input ? input.value.trim() : "";
                if (!text) return;
                if (btn) btn.disabled = true;
                try {
                    await postAction(sendUrl, { noiDung: text });
                    if (input) input.value = "";
                } catch (err) {
                    showError(err.message);
                } finally {
                    if (btn) btn.disabled = false;
                    if (input) input.focus();
                }
            });
        }

        async function doLeave() {
            if (!activeId) return;
            if (leaveBtn) leaveBtn.disabled = true;
            try {
                await postAction(leaveUrl);
            } catch (err) {
                showError(err.message);
            } finally {
                if (leaveBtn) leaveBtn.disabled = false;
            }
        }

        if (leaveBtn) {
            leaveBtn.addEventListener("click", () => {
                if (!activeId) return;
                if (leaveDialog && leaveDialog.showModal) {
                    leaveDialog.returnValue = "";
                    leaveDialog.showModal();
                } else if (window.confirm("Bạn có chắc chắn muốn thoát đoạn chat này không?")) {
                    doLeave();
                }
            });
        }

        if (leaveDialog) {
            leaveDialog.addEventListener("close", () => {
                if (leaveDialog.returnValue === "confirm") {
                    doLeave();
                }
            });
        }

        if (activeId > 0) {
            selectThread(activeId);
        }

        const staffTimer = setInterval(() => {
            if (document.hidden) return;
            loadList();
            if (activeId > 0) selectThread(activeId, true);
        }, 3000);
        window.addEventListener("beforeunload", () => clearInterval(staffTimer));
    }
})();
