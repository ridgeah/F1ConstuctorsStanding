import test from "node:test";
import assert from "node:assert/strict";
import {
    prefersReducedMotion,
    fallbackColour,
    comparisonColour,
    coloursAreSimilar,
    shouldRetryLibraryLoad,
    destroy,
    resize
} from "../../src/F1Constructors.Web/wwwroot/js/gridline-charts.js";

test("reduced motion follows the media query", () => {
    assert.equal(prefersReducedMotion({ matches: true }), true);
    assert.equal(prefersReducedMotion({ matches: false }), false);
    assert.equal(prefersReducedMotion(null), false);
});

test("low-contrast team colours fall back to text", () => {
    assert.equal(fallbackColour("#10151d", "#10151d", "#f4f7fb", "#8b95a7"), "#8b95a7");
    assert.equal(fallbackColour("#3671c6", "#10151d", "#f4f7fb", "#8b95a7"), "#3671c6");
});

test("similar comparison colours use the light fallback", () => {
    assert.equal(coloursAreSimilar("#3671c6", "#3a74c8"), true);
    assert.equal(comparisonColour("#3671c6", "#3671c6", "#10151d", "#f4f7fb"), "#f4f7fb");
});

test("library load can be retried after a failure", () => {
    assert.equal(shouldRetryLibraryLoad(true), true);
    assert.equal(shouldRetryLibraryLoad(false), false);
});

test("destroy is safe when no chart is attached", () => {
    destroy("missing-canvas");
});

test("resize is safe when no chart is attached", () => {
    resize("missing-canvas");
});
