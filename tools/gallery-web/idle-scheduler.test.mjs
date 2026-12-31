// Run with node tools/gallery-web/idle-scheduler.test.mjs.
import assert from 'node:assert/strict';
import { afterInput } from './idle-scheduler.mjs';

function setup() {
    let now = 0;
    let calls = 0;
    const listeners = new Map();
    const idle = [];
    const timers = [];
    const scope = {
        performance: { now: () => now },
        addEventListener(type, fn, options) {
            assert.ok(options.capture && options.passive);
            listeners.set(type, fn);
        },
        setTimeout(fn, ms) { timers.push({ fn, at: now + ms }); },
    };
    const enqueue = fn => idle.push(fn);
    const request = afterInput(scope, enqueue);
    return {
        input(at, name = 'wheel', buttons = 0) {
            now = at;
            listeners.get(name)({ buttons });
        },
        request(at) {
            now = at;
            request(() => calls++);
        },
        run(at) {
            now = at;
            idle.shift()();
            return calls;
        },
        timer(at) {
            const next = timers.shift();
            assert.equal(next.at, at);
            now = at;
            next.fn();
        },
        done() {
            assert.equal(calls, 1);
            assert.equal(timers.length + idle.length, 0);
        },
    };
}

assert.equal(afterInput({}, null), null);
{
    const t = setup();
    t.request(0);
    t.input(1, 'pointermove'); // hovering does not postpone collection
    assert.equal(t.run(2), 1);
    t.done();
}
for (const input of ['wheel', 'touchmove', 'pointerdown', 'pointermove', 'input', 'keydown']) {
    const t = setup();
    t.request(0);
    t.input(10, input, 1);
    assert.equal(t.run(14), 0);
    t.input(77, input, 1);
    t.timer(135);
    assert.equal(t.run(146), 0);
    t.timer(202);
    assert.equal(t.run(203), 1);
    t.done();
}
{
    const t = setup();
    t.request(0);
    for (let time = 0; time < 850; time += 125) {
        t.input(time);
        assert.equal(t.run(time), 0);
        t.timer(Math.min(time + 125, 850));
    }
    t.input(849);
    assert.equal(t.run(850), 1);
    t.done();
}
console.log('Gallery idle scheduler checks passed.');
