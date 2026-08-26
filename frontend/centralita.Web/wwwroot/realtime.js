window.centralitaRealtime = (() => {
    let context = null;
    return {
        enable: async () => {
            context ??= new (window.AudioContext || window.webkitAudioContext)();
            await context.resume();
            return true;
        },
        alert: () => {
            if (!context || context.state !== "running") return false;
            const oscillator = context.createOscillator();
            const gain = context.createGain();
            oscillator.frequency.value = 880;
            gain.gain.setValueAtTime(0.12, context.currentTime);
            gain.gain.exponentialRampToValueAtTime(0.001, context.currentTime + 0.25);
            oscillator.connect(gain); gain.connect(context.destination);
            oscillator.start(); oscillator.stop(context.currentTime + 0.25);
            return true;
        }
    };
})();
