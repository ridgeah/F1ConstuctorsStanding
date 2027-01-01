import test from "node:test";
import assert from "node:assert/strict";
import {
    PRESETS,
    prefersReducedMotion,
    staggerDelay,
    shouldSkipSync,
    isIgnorableHashChange,
    capAnimatedRows,
    lightsOutTimeline
} from "../../src/F1Constructors.Web/wwwroot/js/gridline-motion.js";

test("reduced motion follows the media query", () => {
    assert.equal(prefersReducedMotion({ matches: true }), true);
    assert.equal(prefersReducedMotion({ matches: false }), false);
    assert.equal(prefersReducedMotion(null), false);
});

test("stagger delay is capped", () => {
    assert.equal(staggerDelay(0, 40, 240), 0);
    assert.equal(staggerDelay(3, 40, 240), 0.12);
    assert.equal(staggerDelay(20, 40, 240), 0.24);
});

test("sync skips an unchanged identifier", () => {
    assert.equal(shouldSkipSync("home|2026|ready", "home|2026|ready"), true);
    assert.equal(shouldSkipSync("home|2026|ready", "home|2026|loading"), false);
    assert.equal(shouldSkipSync("", "home"), false);
});

test("skip-link hash does not count as a page change", () => {
    assert.equal(isIgnorableHashChange("/drivers", "/drivers", "#main"), true);
    assert.equal(isIgnorableHashChange("/drivers", "/constructors", "#main"), false);
});

test("row entrance animates at most twelve rows", () => {
    assert.equal(capAnimatedRows(25), 12);
    assert.equal(capAnimatedRows(4), 4);
});

test("lights-out sequence stays within 1.2 seconds", () => {
    const timeline = lightsOutTimeline();
    assert.equal(timeline.totalMs, 1200);
    assert.ok(timeline.offMs < timeline.totalMs);
    assert.equal(PRESETS.page, 0.22);
});
