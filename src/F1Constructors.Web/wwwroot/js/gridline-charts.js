const CHART_URL = "https://cdn.jsdelivr.net/npm/chart.js@4.6.5/+esm";

const charts = new Map();
const observers = new Map();
let chartLib = null;
let loadPromise = null;
let motionQuery = null;

export function prefersReducedMotion(media) {
    const query = media ?? (typeof matchMedia === "function" ? matchMedia("(prefers-reduced-motion: reduce)") : null);
    return Boolean(query && query.matches);
}

export function parseColour(value) {
    if (!value || typeof value !== "string") {
        return null;
    }

    const raw = value.trim().replace("#", "");
    if (!/^[0-9a-fA-F]{6}$/.test(raw)) {
        return null;
    }

    return {
        hex: `#${raw.toLowerCase()}`,
        r: parseInt(raw.slice(0, 2), 16),
        g: parseInt(raw.slice(2, 4), 16),
        b: parseInt(raw.slice(4, 6), 16)
    };
}

export function relativeLuminance(colour) {
    const channel = (part) => {
        const value = part / 255;
        return value <= 0.03928 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
    };
    return 0.2126 * channel(colour.r) + 0.7152 * channel(colour.g) + 0.0722 * channel(colour.b);
}

export function contrastRatio(first, second) {
    const a = relativeLuminance(first);
    const b = relativeLuminance(second);
    const lighter = Math.max(a, b);
    const darker = Math.min(a, b);
    return (lighter + 0.05) / (darker + 0.05);
}

export function coloursAreSimilar(first, second) {
    const a = parseColour(first);
    const b = parseColour(second);
    if (!a || !b) {
        return false;
    }

    const distance = Math.hypot(a.r - b.r, a.g - b.g, a.b - b.b);
    return distance < 48;
}

export function fallbackColour(candidate, background, text, alternate) {
    const parsed = parseColour(candidate);
    const bg = parseColour(background) ?? parseColour("#10151d");
    const fallback = parseColour(text) ?? parseColour("#f4f7fb");
    if (parsed && bg && contrastRatio(parsed, bg) >= 3) {
        return parsed.hex;
    }

    const other = parseColour(alternate);
    if (other && bg && contrastRatio(other, bg) >= 3) {
        return other.hex;
    }

    return fallback?.hex ?? "#f4f7fb";
}

export function comparisonColour(current, comparison, background, text) {
    const chosen = fallbackColour(comparison, background, text, "#f4f7fb");
    if (coloursAreSimilar(current, chosen)) {
        return fallbackColour("#f4f7fb", background, text, "#f0c14b");
    }

    return chosen;
}

export function shouldRetryLibraryLoad(failed) {
    return Boolean(failed);
}

export function cssVar(name, fallback) {
    if (typeof getComputedStyle !== "function" || typeof document === "undefined") {
        return fallback;
    }

    const value = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
    return value || fallback;
}

export async function start() {
    await ensureLibrary();
    watchMotion();
}

export async function render(canvasId, payload) {
    const canvas = document.getElementById(canvasId);
    if (!(canvas instanceof HTMLCanvasElement)) {
        return;
    }

    const library = await ensureLibrary();
    destroy(canvasId);
    const context = canvas.getContext("2d");
    if (!context) {
        return;
    }

    const reduced = prefersReducedMotion();
    const config = buildConfig(library, payload, reduced);
    const chart = new library.Chart(context, config);
    charts.set(canvasId, chart);
    observe(canvasId, canvas);
    chart.resize();
}

export function resize(canvasId) {
    const chart = charts.get(canvasId);
    if (chart) {
        chart.resize();
    }
}

export function destroy(canvasId) {
    const observer = observers.get(canvasId);
    if (observer) {
        observer.disconnect();
        observers.delete(canvasId);
    }

    const existing = charts.get(canvasId);
    if (existing) {
        existing.destroy();
        charts.delete(canvasId);
    }
}

function observe(canvasId, canvas) {
    if (typeof ResizeObserver !== "function") {
        return;
    }

    const previous = observers.get(canvasId);
    if (previous) {
        previous.disconnect();
    }

    const observer = new ResizeObserver(() => resize(canvasId));
    observer.observe(canvas.parentElement ?? canvas);
    observers.set(canvasId, observer);
}

export function destroyAll() {
    for (const id of [...charts.keys()]) {
        destroy(id);
    }
}

export function focus(elementId) {
    const element = document.getElementById(elementId);
    if (element) {
        element.focus({ preventScroll: true });
    }
}

export function reveal(elementId, instant) {
    const element = document.getElementById(elementId);
    if (!element) {
        return;
    }

    element.scrollIntoView({
        block: "start",
        behavior: instant || prefersReducedMotion() ? "auto" : "smooth"
    });
    element.focus();
}

async function ensureLibrary() {
    if (chartLib) {
        return chartLib;
    }

    if (!loadPromise) {
        loadPromise = import(CHART_URL).then((mod) => {
            const Chart = mod.Chart;
            Chart.register(
                mod.LineController,
                mod.BarController,
                mod.LineElement,
                mod.BarElement,
                mod.PointElement,
                mod.LinearScale,
                mod.CategoryScale,
                mod.Tooltip,
                mod.Legend
            );
            chartLib = mod;
            return mod;
        }).catch((error) => {
            loadPromise = null;
            chartLib = null;
            throw error;
        });
    }

    return loadPromise;
}

function watchMotion() {
    if (typeof matchMedia !== "function" || motionQuery) {
        return;
    }

    motionQuery = matchMedia("(prefers-reduced-motion: reduce)");
    const refresh = () => {
        for (const chart of charts.values()) {
            chart.options.animation = prefersReducedMotion() ? false : chart.options.animation;
            chart.update("none");
        }
    };
    if (typeof motionQuery.addEventListener === "function") {
        motionQuery.addEventListener("change", refresh);
    }
}

function buildConfig(library, payload, reduced) {
    const text = cssVar("--text", "#f4f7fb");
    const muted = cssVar("--muted", "#b7c0ce");
    const line = cssVar("--line", "#2c3648");
    const background = cssVar("--bg-elevated", "#10151d");
    const font = "Source Sans 3, Segoe UI, sans-serif";
    const mobile = Boolean(payload?.mobile) || (typeof window !== "undefined" && window.innerWidth < 768);
    const animation = reduced || payload?.animate === false ? false : { duration: 240 };

    if (payload?.kind === "tyres") {
        return tyreConfig(payload, { text, muted, line, background, font, mobile, animation });
    }

    if (payload?.kind === "pits") {
        return pitConfig(payload, { text, muted, line, background, font, mobile, animation });
    }

    return lapConfig(payload, { text, muted, line, background, font, mobile, animation });
}

function lapConfig(payload, theme) {
    const series = payload.series ?? [];
    const labels = payload.labels ?? [];
    const datasets = series.map((item, index) => {
        const colour = item.comparison
            ? comparisonColour(series[0]?.colour, item.colour, theme.background, theme.text)
            : fallbackColour(item.colour, theme.background, theme.text, cssVar("--team", "#8b95a7"));
        return {
            label: item.label,
            data: item.values,
            borderColor: colour,
            backgroundColor: colour,
            borderWidth: item.comparison ? 2 : 3,
            borderDash: item.comparison ? [7, 4] : [],
            spanGaps: false,
            tension: 0,
            pointRadius: item.radii,
            pointStyle: item.styles,
            pointBackgroundColor: item.pointColours,
            pointBorderColor: item.pointBorders,
            pointBorderWidth: item.pointBorderWidths,
            order: item.comparison ? 1 : 0
        };
    });

    return {
        type: "line",
        data: { labels, datasets },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            animation: theme.animation,
            interaction: { mode: "nearest", intersect: true },
            plugins: {
                legend: {
                    display: true,
                    labels: { color: theme.text, font: { family: theme.font }, boxWidth: 12 }
                },
                tooltip: {
                    callbacks: {
                        label(context) {
                            const point = series[context.datasetIndex]?.meta?.[context.dataIndex];
                            return point?.tooltip ?? context.formattedValue;
                        }
                    }
                }
            },
            scales: {
                x: {
                    title: { display: true, text: theme.mobile ? "Lap" : "Lap number", color: theme.muted, font: { family: theme.font } },
                    ticks: { color: theme.muted, maxTicksLimit: theme.mobile ? 8 : 14, font: { family: theme.font } },
                    grid: { color: theme.line }
                },
                y: {
                    title: { display: true, text: theme.mobile ? "Time (s)" : "Lap time (s)", color: theme.muted, font: { family: theme.font } },
                    ticks: { color: theme.muted, maxTicksLimit: theme.mobile ? 5 : 8, font: { family: theme.font } },
                    grid: { color: theme.line },
                    beginAtZero: false
                }
            }
        }
    };
}

function tyreConfig(payload, theme) {
    const rows = payload.rows ?? [];
    return {
        type: "bar",
        data: {
            labels: payload.labels ?? [],
            datasets: (payload.datasets ?? []).map((item) => ({
                label: item.label,
                data: item.data,
                backgroundColor: item.colour,
                borderColor: item.border ?? item.colour,
                borderWidth: 1,
                borderSkipped: false,
                barPercentage: 0.8,
                categoryPercentage: 0.9
            }))
        },
        options: {
            indexAxis: "y",
            responsive: true,
            maintainAspectRatio: false,
            animation: theme.animation,
            plugins: {
                legend: {
                    display: true,
                    labels: {
                        color: theme.text,
                        font: { family: theme.font },
                        filter(item, data) {
                            return data.datasets.findIndex((dataset) => dataset.label === item.text) === item.datasetIndex;
                        }
                    }
                },
                tooltip: {
                    callbacks: {
                        label(context) {
                            const row = rows[context.dataIndex];
                            return row?.tooltip ?? context.dataset.label;
                        }
                    }
                }
            },
            scales: {
                x: {
                    title: { display: true, text: theme.mobile ? "Lap" : "Lap number", color: theme.muted, font: { family: theme.font } },
                    ticks: { color: theme.muted, maxTicksLimit: theme.mobile ? 6 : 12, font: { family: theme.font } },
                    grid: { color: theme.line }
                },
                y: {
                    ticks: { color: theme.text, font: { family: theme.font } },
                    grid: { color: theme.line }
                }
            }
        }
    };
}

function pitConfig(payload, theme) {
    return {
        type: "bar",
        data: {
            labels: payload.labels ?? [],
            datasets: (payload.series ?? []).map((item) => {
                const colour = item.comparison
                    ? comparisonColour(payload.series[0]?.colour, item.colour, theme.background, theme.text)
                    : fallbackColour(item.colour, theme.background, theme.text, cssVar("--team", "#8b95a7"));
                return {
                    label: item.label,
                    data: item.values,
                    backgroundColor: colour,
                    borderColor: item.comparison ? theme.text : colour,
                    borderWidth: item.comparison ? 2 : 1
                };
            })
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            animation: theme.animation,
            plugins: {
                legend: {
                    display: true,
                    labels: { color: theme.text, font: { family: theme.font } }
                },
                tooltip: {
                    callbacks: {
                        label(context) {
                            const point = payload.series?.[context.datasetIndex]?.meta?.[context.dataIndex];
                            return point?.tooltip ?? `${context.dataset.label}: ${context.formattedValue}`;
                        }
                    }
                }
            },
            scales: {
                x: {
                    title: { display: true, text: theme.mobile ? "Lap" : "Lap number", color: theme.muted, font: { family: theme.font } },
                    ticks: { color: theme.muted, maxTicksLimit: theme.mobile ? 8 : 14, font: { family: theme.font } },
                    grid: { color: theme.line }
                },
                y: {
                    title: { display: true, text: theme.mobile ? "Pit-lane (s)" : "Pit-lane time (s)", color: theme.muted, font: { family: theme.font } },
                    ticks: { color: theme.muted, font: { family: theme.font } },
                    grid: { color: theme.line },
                    beginAtZero: true
                }
            }
        }
    };
}
