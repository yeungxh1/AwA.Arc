// NetWasm's idle collector can take longer than the interval between wheel
// events. Keep using the host scheduler, but give short bursts time to end.
// Nothing overrides requestIdleCallback or disables allocation-driven GC.
export function afterInput(scope, requestIdle) {
    if (!requestIdle) return null;

    const quietMs = 125;
    const maxDelayMs = 850;
    let lastInput = -Infinity;
    const mark = () => { lastInput = scope.performance.now(); };
    const options = { capture: true, passive: true };
    for (const type of ['wheel', 'pointerdown', 'touchmove', 'keydown', 'input'])
        scope.addEventListener(type, mark, options);
    scope.addEventListener('pointermove', event => { if (event.buttons) mark(); }, options);

    return callback => {
        const limit = scope.performance.now() + maxDelayMs;
        function run() {
            // Re-check when the idle slot actually arrives. An input may
            // have started after the request was queued, or during a timer.
            const wait = Math.min(lastInput + quietMs, limit) - scope.performance.now();
            if (wait > 0) scope.setTimeout(() => requestIdle(run), Math.ceil(wait));
            else callback();
        }
        requestIdle(run);
    };
}
