(() => {
    "use strict";

    const THEME_KEY = "gvp_theme";
    const LEGACY_KEY = "gvp_admin_theme";
    const root = document.documentElement;
    const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
    const buttons = [...document.querySelectorAll("[data-theme-toggle]")];

    function getCurrentTheme() {
        return root.getAttribute("data-theme") === "dark"
            || root.getAttribute("data-admin-theme") === "dark"
            ? "dark"
            : "light";
    }

    function syncButtons(theme) {
        const isDark = theme === "dark";
        const label = isDark ? "Chuyển sang giao diện sáng" : "Chuyển sang giao diện tối";
        buttons.forEach(btn => {
            btn.setAttribute("aria-pressed", String(isDark));
            btn.setAttribute("aria-label", label);
            btn.setAttribute("title", label);
        });
    }

    function applyTheme(theme) {
        if (theme === "dark") {
            root.setAttribute("data-theme", "dark");
            root.setAttribute("data-admin-theme", "dark");
        } else {
            root.removeAttribute("data-theme");
            root.removeAttribute("data-admin-theme");
        }
        try {
            localStorage.setItem(THEME_KEY, theme);
            localStorage.setItem(LEGACY_KEY, theme);
        } catch { }
        syncButtons(theme);
        window.dispatchEvent(new CustomEvent("admin-theme-change", { detail: { theme } }));
    }

    syncButtons(getCurrentTheme());

    buttons.forEach(btn => {
        btn.addEventListener("click", () => {
            const nextTheme = getCurrentTheme() === "dark" ? "light" : "dark";
            const supportsVT = typeof document.startViewTransition === "function";

            if (!supportsVT || reducedMotion.matches) {
                applyTheme(nextTheme);
                return;
            }

            const rect = btn.getBoundingClientRect();
            const x = rect.left + rect.width / 2;
            const y = rect.top + rect.height / 2;
            const endRadius = Math.hypot(
                Math.max(x, window.innerWidth - x),
                Math.max(y, window.innerHeight - y)
            );

            const transition = document.startViewTransition(() => {
                applyTheme(nextTheme);
            });

            transition.ready.then(() => {
                document.documentElement.animate(
                    {
                        clipPath: [
                            `circle(0px at ${x}px ${y}px)`,
                            `circle(${endRadius}px at ${x}px ${y}px)`
                        ]
                    },
                    {
                        duration: 500,
                        easing: "cubic-bezier(.22, 1, .36, 1)",
                        pseudoElement: "::view-transition-new(root)"
                    }
                );
            }).catch(() => { });
        });
    });

    // Đồng bộ khi người dùng đổi Sáng/Tối ở tab khác cùng trình duyệt
    window.addEventListener("storage", event => {
        if (event.key !== THEME_KEY && event.key !== LEGACY_KEY) return;
        const theme = event.newValue === "dark" ? "dark" : "light";
        if (theme !== getCurrentTheme()) applyTheme(theme);
    });
})();
