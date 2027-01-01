const MOTION_URL = "https://cdn.jsdelivr.net/npm/motion@15.1.0/+esm";

export const PRESETS = {
    fast: 0.16,
    base: 0.24,
    large: 0.42,
    page: 0.22,
    pitBoard: 0.32,
    rows: 0.28,
    reveal: 0.32,
    count: 0.6,
    favourite: 0.18,
    lift: 0.2,
    lights: 1.2,
    easeOut: [0.22, 1, 0.36, 1]
};

export function prefersReducedMotion(media) {
    const query = media ?? (typeof matchMedia === "function" ? matchMedia("(prefers-reduced-motion: reduce)") : null);
    return Boolean(query && query.matches);
}

export function staggerDelay(index, stepMs, maxMs) {
    const step = Number(stepMs) || 0;
    const max = Number(maxMs) || 0;
    return Math.min(Math.max(0, index) * step, max) / 1000;
}

export function shouldSkipSync(previousKey, nextKey) {
    return Boolean(previousKey) && previousKey === nextKey;
}

export function isIgnorableHashChange(previousPath, nextPath, nextHash) {
    return previousPath === nextPath && nextHash === "#main";
}

export function capAnimatedRows(count, max = 12) {
    return Math.max(0, Math.min(count, max));
}

export function lightsOutTimeline() {
    return {
        onMs: [0, 140, 280, 420, 560],
        offMs: 780,
        settleMs: 900,
        totalMs: 1200
    };
}

let motionPromise;
export function loadMotion() {
    motionPromise ??= import(MOTION_URL);
    return motionPromise;
}

const animated = new WeakMap();
const running = new Set();
let motionApi = null;
let lastSyncKey = "";
let lastPath = "";
let reducedQuery = null;
let hoverQuery = null;
let started = false;
let detailsBound = false;
let favBound = false;
const flipSnapshots = new Map();
const revealStops = [];
const liftCleanups = [];

function remember(element, key) {
    animated.set(element, key);
}

function seen(element, key) {
    return animated.get(element) === key;
}

function track(animation) {
    if (!animation) {
        return animation;
    }
    running.add(animation);
    const done = () => running.delete(animation);
    if (typeof animation.finished?.then === "function") {
        animation.finished.then(done, done);
    } else if (typeof animation.then === "function") {
        animation.then(done, done);
    }
    return animation;
}

function stopAll() {
    for (const animation of running) {
        try {
            animation.stop?.();
            animation.cancel?.();
        } catch {
            // Animation may already have finished.
        }
    }
    running.clear();
}

function setFinal(element) {
    if (!element || !element.style) {
        return;
    }
    element.style.opacity = "1";
    element.style.transform = "none";
    element.style.clipPath = "none";
}

function showAllFinal() {
    document.querySelectorAll("[data-motion], [data-motion-lift], [data-count], .page-enter, .start-light, .speed-lines").forEach(setFinal);
    document.querySelectorAll("[data-count]").forEach((node) => {
        const finalValue = node.getAttribute("data-count-final");
        if (finalValue) {
            node.textContent = finalValue;
        }
    });
}

function reduced() {
    return prefersReducedMotion(reducedQuery);
}

async function motion() {
    if (motionApi) {
        return motionApi;
    }
    motionApi = await loadMotion();
    return motionApi;
}

function animateSafe(element, keyframes, options) {
    if (!element || reduced() || !motionApi?.animate) {
        setFinal(element);
        return null;
    }
    return track(motionApi.animate(element, keyframes, options));
}

function sessionFlag(name) {
    try {
        return sessionStorage.getItem(name);
    } catch {
        return sessionFlag.memory?.[name] ?? null;
    }
}

function setSessionFlag(name, value) {
    try {
        sessionStorage.setItem(name, value);
    } catch {
        sessionFlag.memory ??= {};
        sessionFlag.memory[name] = value;
    }
}

function playPageEnter() {
    const page = document.querySelector(".page-enter");
    if (!page) {
        return;
    }
    if (reduced()) {
        setFinal(page);
        return;
    }
    animateSafe(page, { y: [8, 0] }, { duration: PRESETS.page, ease: PRESETS.easeOut });
    const clear = () => {
        page.style.transform = "";
        page.style.opacity = "";
    };
    window.setTimeout(clear, PRESETS.page * 1000 + 40);
}

function playLightsOut(key) {
    const hero = document.querySelector("[data-motion='lights-out']");
    if (!hero) {
        return;
    }
    const lights = hero.querySelectorAll(".start-light");
    const content = hero.querySelector(".hero-copy") ?? hero;
    const lines = hero.querySelector(".speed-lines");
    if (reduced() || sessionFlag("gridline.lights-out") === "1") {
        lights.forEach((light) => light.classList.remove("is-on"));
        setFinal(content);
        if (lines) {
            setFinal(lines);
        }
        return;
    }
    setSessionFlag("gridline.lights-out", "1");
    const timeline = lightsOutTimeline();
    lights.forEach((light, index) => {
        light.classList.remove("is-on");
        window.setTimeout(() => light.classList.add("is-on"), timeline.onMs[index] ?? 0);
    });
    window.setTimeout(() => lights.forEach((light) => light.classList.remove("is-on")), timeline.offMs);
    animateSafe(content, { opacity: [0.72, 1], y: [10, 0] }, { duration: 0.28, delay: timeline.settleMs / 1000, ease: PRESETS.easeOut });
    if (lines) {
        animateSafe(lines, { opacity: [0, 0.55], x: [-18, 0] }, { duration: 0.4, ease: PRESETS.easeOut });
    }
    remember(hero, key);
}

function playPitBoard(key) {
    const nodes = [...document.querySelectorAll("[data-motion='pit-board']")];
    nodes.forEach((node, index) => {
        if (seen(node, key)) {
            return;
        }
        remember(node, key);
        if (reduced()) {
            setFinal(node);
            return;
        }
        animateSafe(
            node,
            { x: [-20, 0] },
            { duration: PRESETS.pitBoard, delay: staggerDelay(index, 40, 240), ease: PRESETS.easeOut }
        );
    });
}

function playRows(key) {
    document.querySelectorAll("[data-motion='rows']").forEach((table) => {
        const rows = [...table.querySelectorAll("tbody tr, .mini-standings li, .fav-list li")];
        const limit = capAnimatedRows(rows.length, 12);
        rows.forEach((row, index) => {
            if (seen(row, key)) {
                return;
            }
            remember(row, key);
            if (index >= limit || reduced()) {
                setFinal(row);
                return;
            }
            animateSafe(
                row,
                { x: [-12, 0] },
                { duration: PRESETS.rows, delay: staggerDelay(index, 30, 330), ease: PRESETS.easeOut }
            );
        });
    });
}

function playReveal(key) {
    const nodes = [...document.querySelectorAll("[data-motion='reveal']")];
    nodes.forEach((node) => {
        if (seen(node, key)) {
            return;
        }
        if (reduced() || !motionApi?.inView) {
            remember(node, key);
            setFinal(node);
            return;
        }
        const stop = motionApi.inView(node, () => {
            if (seen(node, key)) {
                return;
            }
            remember(node, key);
            animateSafe(node, { y: [12, 0] }, { duration: PRESETS.reveal, ease: PRESETS.easeOut });
        }, { amount: 0.2 });
        if (typeof stop === "function") {
            revealStops.push(stop);
        }
    });
}

function playCounts(key) {
    document.querySelectorAll("[data-count]").forEach((node) => {
        const finalText = node.getAttribute("data-count-final") ?? node.textContent ?? "";
        const target = Number(node.getAttribute("data-count"));
        const from = Number(node.getAttribute("data-count-from") ?? "0");
        const decimals = Number(node.getAttribute("data-count-decimals") ?? "0");
        if (!Number.isFinite(target)) {
            node.textContent = finalText;
            return;
        }
        const countKey = `${key}:${finalText}`;
        if (seen(node, countKey)) {
            node.textContent = finalText;
            return;
        }
        remember(node, countKey);
        if (reduced() || !motionApi?.animate) {
            node.textContent = finalText;
            return;
        }
        const animation = track(motionApi.animate(from, target, {
            duration: PRESETS.count,
            ease: PRESETS.easeOut,
            onUpdate: (value) => {
                node.textContent = decimals > 0 ? value.toFixed(decimals) : String(Math.round(value));
            }
        }));
        const finish = () => {
            node.textContent = finalText;
        };
        if (animation?.finished) {
            animation.finished.then(finish, finish);
        } else {
            window.setTimeout(finish, PRESETS.count * 1000 + 40);
        }
    });
}

function bindLift(key) {
    liftCleanups.splice(0).forEach((stop) => stop());
    const canHover = hoverQuery?.matches ?? false;
    document.querySelectorAll("[data-motion-lift]").forEach((card) => {
        if (reduced()) {
            setFinal(card);
            return;
        }
        const layer = card.querySelector(".lift-layer");
        const enter = () => {
            animateSafe(card, { y: -4 }, { duration: PRESETS.lift, ease: PRESETS.easeOut });
            if (layer) {
                animateSafe(layer, { opacity: [0, 1] }, { duration: PRESETS.lift });
            }
        };
        const leave = () => {
            animateSafe(card, { y: 0 }, { duration: PRESETS.lift, ease: PRESETS.easeOut });
            if (layer) {
                animateSafe(layer, { opacity: 0 }, { duration: PRESETS.lift });
            }
        };
        const down = () => animateSafe(card, { scale: 0.98 }, { duration: PRESETS.fast, ease: PRESETS.easeOut });
        const up = () => animateSafe(card, { scale: 1 }, { duration: PRESETS.fast, ease: PRESETS.easeOut });
        if (canHover) {
            card.addEventListener("pointerenter", enter);
            card.addEventListener("pointerleave", leave);
        }
        card.addEventListener("focusin", enter);
        card.addEventListener("focusout", leave);
        card.addEventListener("pointerdown", down);
        card.addEventListener("pointerup", up);
        card.addEventListener("pointercancel", up);
        liftCleanups.push(() => {
            card.removeEventListener("pointerenter", enter);
            card.removeEventListener("pointerleave", leave);
            card.removeEventListener("focusin", enter);
            card.removeEventListener("focusout", leave);
            card.removeEventListener("pointerdown", down);
            card.removeEventListener("pointerup", up);
            card.removeEventListener("pointercancel", up);
        });
        remember(card, key);
    });
}

function playPodium(key) {
    const places = [...document.querySelectorAll("[data-motion='podium'] .podium-place")];
    if (places.length === 0) {
        return;
    }
    const order = [".p3", ".p2", ".p1"];
    order.forEach((selector, index) => {
        const place = document.querySelector(`[data-motion='podium'] ${selector}`);
        if (!place || seen(place, key)) {
            return;
        }
        remember(place, key);
        if (reduced()) {
            setFinal(place);
            return;
        }
        animateSafe(place, { y: [18, 0] }, { duration: 0.28, delay: index * 0.16, ease: PRESETS.easeOut });
    });
}

function playTab(key) {
    const panel = document.querySelector("[data-motion='tab']");
    if (!panel || seen(panel, key)) {
        return;
    }
    remember(panel, key);
    if (reduced()) {
        setFinal(panel);
        return;
    }
    animateSafe(panel, { y: [8, 0] }, { duration: 0.2, ease: PRESETS.easeOut });
}

function bindDetails() {
    if (detailsBound) {
        return;
    }
    detailsBound = true;
    document.addEventListener("toggle", onDetailsToggle, true);
}

function onDetailsToggle(event) {
    const details = event.target;
    if (!(details instanceof HTMLDetailsElement) || !details.classList.contains("round-sessions") || !details.open) {
        return;
    }
    const list = details.querySelector(".session-list");
    if (!list || reduced()) {
        setFinal(list);
        return;
    }
    animateSafe(list, { y: [8, 0] }, { duration: PRESETS.base, ease: PRESETS.easeOut });
}

function bindFavourites() {
    if (favBound) {
        return;
    }
    favBound = true;
    document.addEventListener("click", onFavouriteClick, true);
}

function onFavouriteClick(event) {
    const button = event.target instanceof Element ? event.target.closest(".fav") : null;
    if (!button || reduced()) {
        return;
    }
    animateSafe(button, { scale: [1, 1.12, 1] }, { duration: PRESETS.favourite, ease: PRESETS.easeOut });
}

function disposeDetached() {
    revealStops.splice(0).forEach((stop) => {
        try {
            stop();
        } catch {
            // Observer already disconnected.
        }
    });
}

function onReducedChange() {
    if (reduced()) {
        stopAll();
        showAllFinal();
    }
}

export async function start() {
    if (started) {
        return true;
    }
    started = true;
    reducedQuery = window.matchMedia("(prefers-reduced-motion: reduce)");
    hoverQuery = window.matchMedia("(hover: hover)");
    reducedQuery.addEventListener?.("change", onReducedChange);
    bindDetails();
    bindFavourites();
    motion().catch(() => {
        motionApi = null;
    });
    return true;
}

export async function sync(key) {
    const nextKey = String(key ?? "");
    if (shouldSkipSync(lastSyncKey, nextKey)) {
        return;
    }
    lastSyncKey = nextKey;
    disposeDetached();
    try {
        await start();
        if (!motionApi) {
            await Promise.race([
                motion().catch(() => null),
                new Promise((resolve) => window.setTimeout(resolve, 300))
            ]);
        }
    } catch {
        motionApi = null;
    }
    if (reduced()) {
        showAllFinal();
        return;
    }
    playPageEnter();
    playLightsOut(nextKey);
    playPitBoard(nextKey);
    playRows(nextKey);
    playReveal(nextKey);
    playCounts(nextKey);
    playPodium(nextKey);
    playTab(nextKey);
    bindLift(nextKey);
}

export function captureFlip(listId) {
    const root = document.querySelector(`[data-motion-list='${listId}']`);
    if (!root) {
        return;
    }
    const positions = {};
    root.querySelectorAll("[data-motion-key]").forEach((row) => {
        positions[row.getAttribute("data-motion-key")] = row.getBoundingClientRect().top;
    });
    flipSnapshots.set(listId, positions);
}

export function playFlip(listId) {
    const previous = flipSnapshots.get(listId);
    flipSnapshots.delete(listId);
    const root = document.querySelector(`[data-motion-list='${listId}']`);
    if (!root || !previous || reduced()) {
        return;
    }
    const rows = [...root.querySelectorAll("[data-motion-key]")];
    const deltas = rows.map((row) => {
        const key = row.getAttribute("data-motion-key");
        const nextTop = row.getBoundingClientRect().top;
        const prevTop = previous[key];
        return { row, delta: prevTop == null ? null : prevTop - nextTop };
    });
    deltas.forEach(({ row, delta }) => {
        if (delta == null) {
            animateSafe(row, { x: [-12, 0] }, { duration: PRESETS.base, ease: PRESETS.easeOut });
            return;
        }
        if (Math.abs(delta) < 1) {
            return;
        }
        const animation = animateSafe(row, { y: [delta, 0] }, { type: "spring", visualDuration: 0.35, bounce: 0 });
        if (!animation) {
            setFinal(row);
        }
    });
}

export async function playExit(selector) {
    const node = document.querySelector(selector);
    if (!node || reduced()) {
        return;
    }
    const animation = animateSafe(node, { opacity: [1, 0], x: [0, -12] }, { duration: PRESETS.fast, ease: PRESETS.easeOut });
    try {
        await Promise.race([
            animation?.finished ?? Promise.resolve(),
            new Promise((resolve) => window.setTimeout(resolve, 160))
        ]);
    } catch {
        // Always allow the caller to remove the item.
    }
}

export function routeKey() {
    return `${location.pathname}|${location.search}`;
}

export function notePath() {
    lastPath = location.pathname + location.search;
}

export function shouldAnimateNavigation() {
    const path = location.pathname + location.search;
    const hash = location.hash;
    const ignore = isIgnorableHashChange(lastPath.split("|")[0] ?? lastPath, location.pathname, hash)
        || (lastPath === path && hash === "#main");
    lastPath = path;
    return !ignore;
}

export function focusSelector(selector) {
    const node = document.querySelector(selector);
    if (node) {
        node.focus();
    }
}

export function resetForTests() {
    lastSyncKey = "";
    started = false;
    motionApi = null;
}
