window.gridlineFocusMain = function () {
    const main = document.getElementById("main");
    if (main) {
        main.focus();
    }
};

window.gridlineFocusById = function (id) {
    const element = document.getElementById(id);
    if (element) {
        element.focus({ preventScroll: true });
    }
};

window.gridlineStorage = {
    get(key) {
        try {
            return window.localStorage.getItem(key);
        } catch {
            return null;
        }
    },
    set(key, value) {
        try {
            window.localStorage.setItem(key, value);
        } catch {
            // Storage may be blocked; the in-memory session still works.
        }
    }
};
