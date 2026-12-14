(() => {
    // Keep the real ticket link keyboard-accessible; extend normal clicks to its row.
    document.querySelectorAll(".recent-ticket-table .recent-ticket-clickable").forEach(row => {
        row.addEventListener("click", event => {
            if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            if (event.target.closest("a, button, input, select, textarea, label, [role='button']")) return;
            if (window.getSelection()?.toString()) return;
            const link = row.querySelector("a.recent-ticket-title");
            if (link) link.click();
        });
    });


    const dataElement = document.getElementById("analytics-data");
    const errorElement = document.getElementById("analytics-chart-error");
    const activityCanvas = document.getElementById("activityChart");
    const statusCanvas = document.getElementById("statusChart");

    if (!dataElement || !activityCanvas || !statusCanvas) return;

    if (typeof Chart === "undefined") {
        if (errorElement) errorElement.hidden = false;
        return;
    }

    let data;
    try {
        data = JSON.parse(dataElement.textContent || "{}");
    } catch {
        if (errorElement) errorElement.hidden = false;
        return;
    }

    const palette = {
        "New": "#3978bd",
        "In Progress": "#2696a8",
        "Awaiting User Response": "#d69b32",
        "Resolved": "#34866b",
        "Closed": "#718096",
        "Cancelled": "#9aa4b2"
    };

    const commonOptions = {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
            legend: {
                labels: {
                    color: "#53647b",
                    usePointStyle: true,
                    pointStyle: "circle",
                    boxWidth: 8,
                    padding: 16,
                    font: { size: 11 }
                }
            }
        }
    };

    try {
        new Chart(activityCanvas, {
            type: "line",
            data: {
                labels: data.labels || [],
                datasets: [
                    {
                        label: "Submitted",
                        data: data.submitted || [],
                        borderColor: "#3978bd",
                        backgroundColor: "rgba(57, 120, 189, .10)",
                        fill: true,
                        tension: .3,
                        pointRadius: 2,
                        pointHoverRadius: 4,
                        borderWidth: 2
                    },
                    {
                        label: "Resolved",
                        data: data.resolved || [],
                        borderColor: "#34866b",
                        backgroundColor: "transparent",
                        tension: .3,
                        pointRadius: 2,
                        pointHoverRadius: 4,
                        borderWidth: 2
                    }
                ]
            },
            options: {
                ...commonOptions,
                interaction: { mode: "index", intersect: false },
                scales: {
                    y: {
                        beginAtZero: true,
                        ticks: { precision: 0, color: "#718096" },
                        grid: { color: "#edf1f5" }
                    },
                    x: {
                        grid: { display: false },
                        ticks: { color: "#718096", maxTicksLimit: 8, maxRotation: 0 }
                    }
                }
            }
        });

        const statuses = Array.isArray(data.statuses) ? data.statuses : [];
        const hasStatuses = statuses.some(item => Number(item.count) > 0);

        new Chart(statusCanvas, {
            type: "doughnut",
            data: {
                labels: hasStatuses ? statuses.map(item => item.label) : ["No tickets"],
                datasets: [{
                    data: hasStatuses ? statuses.map(item => Number(item.count)) : [1],
                    backgroundColor: hasStatuses
                        ? statuses.map(item => palette[item.label] || "#a3afbf")
                        : ["#e8edf3"],
                    borderWidth: 0,
                    hoverOffset: hasStatuses ? 4 : 0
                }]
            },
            options: {
                ...commonOptions,
                cutout: "68%",
                plugins: {
                    legend: {
                        position: "bottom",
                        labels: {
                            color: "#53647b",
                            usePointStyle: true,
                            pointStyle: "circle",
                            boxWidth: 8,
                            padding: 14,
                            font: { size: 10 }
                        }
                    },
                    tooltip: { enabled: hasStatuses }
                }
            }
        });
    } catch {
        if (errorElement) errorElement.hidden = false;
    }
})();
