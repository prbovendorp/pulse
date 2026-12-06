const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');
const root = path.resolve(__dirname, '..');

async function checkContentScript() {
    let clock = 0;
    let interval;
    let callback;
    let videos = [];
    const reports = [];
    const video = {
        currentSrc: 'test-video', paused: false, ended: false, readyState: 4,
        getBoundingClientRect: () => ({ left: 0, top: 0, right: 640, bottom: 360 }),
        requestVideoFrameCallback: fn => { callback = fn; return 1; },
        cancelVideoFrameCallback: () => {}
    };
    const document = { visibilityState: 'visible', fullscreenElement: null,
        querySelectorAll: () => videos, addEventListener: () => {} };
    const context = vm.createContext({
        document, performance: { now: () => clock }, innerWidth: 1920, innerHeight: 1080,
        getComputedStyle: () => ({ visibility: 'visible', display: 'block', opacity: '1' }),
        setInterval: fn => { interval = fn; },
        chrome: { runtime: { sendMessage: message => { reports.push(message); return Promise.resolve(); } } }
    });
    vm.runInContext(fs.readFileSync(path.join(root, 'extension/video.js'), 'utf8'), context);
    assert.equal(reports.at(-1).hasVideo, false);
    videos = [video];
    clock = 1000;
    interval();
    callback(clock, { presentedFrames: 10 });
    clock = 2000;
    interval();
    callback(clock, { presentedFrames: 40 });
    clock = 3000;
    interval();
    assert.equal(reports.at(-1).fps, 30);
    callback(3033, { presentedFrames: 41, presentationTime: 3033 });
    callback(3066, { presentedFrames: 42, presentationTime: 3066 });
    clock = 3500;
    interval();
    assert.ok(reports.at(-1).frameTimes.some(point => point.Milliseconds === 33));
    video.paused = true;
    clock = 4000;
    interval();
    assert.equal(reports.at(-1).fps, 0);
    assert.equal(reports.at(-1).frameTimes.length, 0);
    videos = [];
    clock = 5000;
    interval();
    assert.equal(reports.at(-1).hasVideo, false);
    document.visibilityState = 'hidden';
    const count = reports.length;
    interval();
    assert.equal(reports.length, count);
    console.log('OK: Extensão mede 30 quadros/s, pausa, remoção de vídeo e aba oculta.');
}

async function checkBackground() {
    let clock = 1000;
    let activeTab = { id: 1, windowId: 10 };
    let focused = true;
    const handlers = {};
    const reports = [];
    const event = name => ({ addListener: fn => { handlers[name] = fn; } });
    const context = vm.createContext({
        Date: { now: () => clock },
        chrome: {
            runtime: {
                connectNative: () => ({ postMessage: message => reports.push(message), onDisconnect: event('disconnect') }),
                onMessage: event('message'), onStartup: event('startup'), onInstalled: event('installed')
            },
            tabs: { query: async () => [activeTab], onActivated: event('activated'),
                onRemoved: event('removed'), onUpdated: event('updated') },
            windows: { get: async () => ({ focused }), onFocusChanged: event('focus') }
        }
    });
    vm.runInContext(fs.readFileSync(path.join(root, 'extension/background.js'), 'utf8'), context);
    const flush = async () => { for (let i = 0; i < 5; i++) await new Promise(resolve => setImmediate(resolve)); };
    const sample = { type: 'pulso-video-sample', hasVideo: true, fps: 30, paused: false, area: 100, fullscreen: false,
        frameTimes: [{ AgeSeconds: 0.1, Milliseconds: 33.3 }], videoSource: '1' };
    handlers.message(sample, { tab: { id: 1 }, frameId: 0 });
    await flush();
    assert.equal(reports.at(-1).VideoFps, 30);
    assert.equal(reports.at(-1).FrameTimes[0].Milliseconds, 33.3);
    assert.equal(reports.at(-1).VideoSource, '1:0:1');
    clock += 1000;
    handlers.message({ ...sample, fps: 60, fullscreen: true }, { tab: { id: 1 }, frameId: 1 });
    await flush();
    assert.equal(reports.at(-1).VideoFps, 60);
    clock += 1000;
    activeTab = { id: 2, windowId: 10 };
    handlers.activated();
    await flush();
    assert.equal(reports.at(-1).HasVideo, false);
    handlers.message({ ...sample, fps: 120 }, { tab: { id: 1 }, frameId: 0 });
    clock += 1000;
    handlers.activated();
    await flush();
    assert.equal(reports.at(-1).HasVideo, false);
    focused = false;
    handlers.focus();
    await flush();
    assert.equal(reports.at(-1).Focused, false);
    console.log('OK: Aba ativa, vídeo em iframe/fullscreen, isolamento entre abas e foco do navegador.');
}

(async () => {
    await checkContentScript();
    await checkBackground();
})().catch(error => { console.error(error); process.exitCode = 1; });
