(() => {
    const minutes = Number.parseInt(document.body.dataset.idleMinutes || "15", 10);
    const timeout = Math.min(Math.max(minutes, 1), 480) * 60_000;
    let timer;
    const arm = () => {
        window.clearTimeout(timer);
        timer = window.setTimeout(() => window.location.assign("/session-expired"), timeout);
    };
    ["pointerdown", "keydown", "touchstart"].forEach(name =>
        window.addEventListener(name, arm, { passive: true }));
    arm();
})();
