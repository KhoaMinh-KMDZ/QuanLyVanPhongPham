(() => {
    "use strict";
    if (!window.Chart) return;

    const formatVnd = value => new Intl.NumberFormat("vi-VN").format(Math.round(Number(value) || 0)) + " đ";
    const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)").matches;
    const charts = [];

    function getThemePalette() {
        const isDark = document.documentElement.getAttribute("data-admin-theme") === "dark";
        return {
            isDark,
            barPrimary: isDark ? "rgba(125, 179, 224, 0.78)" : "rgba(16, 44, 70, 0.84)",
            barMuted: isDark ? "rgba(125, 179, 224, 0.65)" : "rgba(16, 44, 70, 0.78)",
            accent: isDark ? "#e06c3a" : "#bd5122",
            tick: isDark ? "#9eb5ca" : "#586a78",
            legend: isDark ? "#c7d6e4" : "#2c465e",
            grid: isDark ? "rgba(158, 181, 202, 0.14)" : "#edf1f3"
        };
    }

    function applyPaletteToCharts() {
        const p = getThemePalette();
        charts.forEach(item => {
            const chart = item.instance;
            if (item.kind === "revenue") {
                chart.data.datasets[0].backgroundColor = p.barPrimary;
                chart.data.datasets[0].hoverBackgroundColor = p.accent;
                chart.data.datasets[1].borderColor = p.accent;
                chart.data.datasets[1].backgroundColor = p.accent;
                chart.options.plugins.legend.labels.color = p.legend;
            } else if (item.kind === "dashboard") {
                const len = chart.data.datasets[0].data.length;
                chart.data.datasets[0].backgroundColor = chart.data.datasets[0].data.map((_, i) => i === len - 1 ? p.accent : p.barMuted);
                chart.data.datasets[0].hoverBackgroundColor = p.accent;
            }
            chart.options.scales.x.ticks.color = p.tick;
            chart.options.scales.y.ticks.color = p.tick;
            chart.options.scales.y.grid.color = p.grid;
            chart.update("none");
        });
    }

    const p = getThemePalette();

    const revenueCanvas = document.getElementById("bieu-do-doanh-thu");
    if (revenueCanvas) {
        const rows = Array.from(document.querySelectorAll("[data-revenue-value]"));
        const labels = rows.map(row => row.dataset.revenueLabel);
        const amounts = rows.map(row => Number(row.dataset.revenueValue));

        const instance = new window.Chart(revenueCanvas, {
            type: "bar",
            data: {
                labels,
                datasets: [
                    {
                        label: "Tổng thanh toán",
                        data: amounts,
                        backgroundColor: p.barPrimary,
                        hoverBackgroundColor: p.accent,
                        borderRadius: 6,
                        maxBarThickness: 44
                    },
                    {
                        type: "line",
                        label: "Xu hướng",
                        data: amounts,
                        borderColor: p.accent,
                        backgroundColor: p.accent,
                        borderWidth: 2,
                        tension: 0.25,
                        pointRadius: 3,
                        pointHoverRadius: 5
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: reducedMotion ? false : { duration: 220 },
                interaction: { mode: "index", intersect: false },
                plugins: {
                    legend: { position: "bottom", labels: { boxWidth: 12, usePointStyle: true, color: p.legend } },
                    tooltip: {
                        callbacks: {
                            label: ctx => ctx.dataset.label + ": " + formatVnd(ctx.parsed.y)
                        }
                    }
                },
                scales: {
                    x: { grid: { display: false }, ticks: { color: p.tick } },
                    y: {
                        beginAtZero: true,
                        max: amounts.some(v => v > 0) ? undefined : 100000,
                        ticks: { callback: val => formatVnd(val), color: p.tick },
                        grid: { color: p.grid }
                    }
                }
            }
        });
        charts.push({ kind: "revenue", instance });
    }

    const dashboardCanvas = document.getElementById("bieu-do-tong-quan");
    if (dashboardCanvas) {
        const rows = Array.from(document.querySelectorAll("[data-dashboard-value]"));
        const labels = rows.map(row => row.dataset.dashboardLabel);
        const amounts = rows.map(row => Number(row.dataset.dashboardValue));
        const orders = rows.map(row => Number(row.dataset.dashboardOrders || 0));

        const instance = new window.Chart(dashboardCanvas, {
            type: "bar",
            data: {
                labels,
                datasets: [
                    {
                        label: "Doanh thu",
                        data: amounts,
                        backgroundColor: amounts.map((_, i) => i === amounts.length - 1 ? p.accent : p.barMuted),
                        hoverBackgroundColor: p.accent,
                        borderRadius: 6,
                        maxBarThickness: 38
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: reducedMotion ? false : { duration: 220 },
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        callbacks: {
                            label: ctx => formatVnd(ctx.parsed.y) + " (" + (orders[ctx.dataIndex] || 0) + " đơn)"
                        }
                    }
                },
                scales: {
                    x: { grid: { display: false }, ticks: { color: p.tick } },
                    y: {
                        beginAtZero: true,
                        max: amounts.some(v => v > 0) ? undefined : 100000,
                        ticks: { callback: val => formatVnd(val), color: p.tick },
                        grid: { color: p.grid }
                    }
                }
            }
        });
        charts.push({ kind: "dashboard", instance });
    }

    window.addEventListener("admin-theme-change", applyPaletteToCharts);
})();
