(function () {
    const key = "gessec-theme";
    const preferred = () => window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
    const apply = theme => document.documentElement.dataset.theme = theme;
    apply(localStorage.getItem(key) || preferred());
    window.gessecTheme = {
        toggle: function () {
            const next = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
            localStorage.setItem(key, next);
            apply(next);
        }
    };
    let previousFocus = null;
    let activeModal = null;
    const trapFocus = event => {
        if (event.key !== "Tab" || !activeModal) return;
        const items = [...activeModal.querySelectorAll('button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), a[href], [tabindex]:not([tabindex="-1"])')];
        if (!items.length) { event.preventDefault(); activeModal.focus(); return; }
        const first = items[0], last = items[items.length - 1];
        if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
        else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
    };
    window.gessecUi = {
        getScrollY: () => window.scrollY,
        restoreScrollY: value => window.scrollTo({ top: value, behavior: "instant" }),
        openModal: panel => {
            previousFocus = document.activeElement;
            activeModal = panel;
            document.body.classList.add("modal-open");
            panel?.focus();
            document.addEventListener("keydown", trapFocus);
        },
        closeModal: () => {
            document.body.classList.remove("modal-open");
            document.removeEventListener("keydown", trapFocus);
            previousFocus?.focus?.();
            previousFocus = null;
            activeModal = null;
        }
    };
})();
