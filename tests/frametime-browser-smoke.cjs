const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const http = require('node:http');
const root = path.resolve(__dirname, '..');
process.env.PLAYWRIGHT_BROWSERS_PATH = path.join(root, '.tools/browsers');
const { chromium } = require(path.join(root, '.tools/playwright-core'));

// Isolate the browser and stub only its native port: never use the user's bridge or profile.
async function main() {
    const fixture = path.join(root, '.tools', `frametime-smoke-${Date.now()}`);
    const extension = path.join(fixture, 'extension');
    fs.mkdirSync(extension, { recursive: true });
    for (const file of ['manifest.json', 'video.js', 'background.js']) {
        let source = fs.readFileSync(path.join(root, 'extension', file), 'utf8');
        if (file === 'background.js') source = source.replace('com.pulso.browser', 'com.pulse.smoke.unregistered');
        fs.writeFileSync(path.join(extension, file), source);
    }
    const server = http.createServer((request, response) => {
        response.setHeader('Content-Type', 'text/html');
        response.end(`<!doctype html><html><body>
            <video id="video" muted autoplay width="640" height="360"></video>
            <button id="fullscreen" onclick="video.requestFullscreen()">Fullscreen</button>
            <script>
                const canvas = document.createElement('canvas');
                canvas.width = 640; canvas.height = 360;
                const context = canvas.getContext('2d');
                let frame = 0;
                setInterval(() => {
                    context.fillStyle = 'hsl(' + frame++ + ' 70% 40%)';
                    context.fillRect(0, 0, 640, 360);
                }, 1000 / 30);
                video.srcObject = canvas.captureStream(30);
                video.play();
            </script></body></html>`);
    });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    let browser;
    try {
        browser = await chromium.launchPersistentContext(path.join(fixture, 'profile'), {
            channel: 'chromium', headless: true,
            args: [`--disable-extensions-except=${extension}`, `--load-extension=${extension}`,
                '--autoplay-policy=no-user-gesture-required'],
            viewport: { width: 1280, height: 720 }
        });
        const worker = browser.serviceWorkers()[0] || await browser.waitForEvent('serviceworker');
        await worker.evaluate(() => {
            globalThis.smokeReports = [];
            nativePort?.disconnect?.();
            nativePort = { postMessage(message) { smokeReports.push(message); } };
        });
        const page = await browser.newPage();
        await page.goto(`http://127.0.0.1:${server.address().port}/video`);
        await page.bringToFront();
        async function waitFor(predicate) {
            const deadline = Date.now() + 15000;
            while (Date.now() < deadline) {
                const reports = await worker.evaluate(() => smokeReports);
                const found = reports.find(predicate);
                if (found) return found;
                await new Promise(resolve => setTimeout(resolve, 200));
            }
            throw new Error('Nenhuma amostra de frametime válida no navegador real.');
        }
        const playing = await waitFor(sample => sample.HasVideo && sample.VideoFps > 20 &&
            sample.VideoFps < 40 && sample.FrameTimes.length > 10);
        const durations = playing.FrameTimes.map(point => point.Milliseconds).sort((a, b) => a - b);
        const median = durations[Math.floor(durations.length / 2)];
        assert(median > 20 && median < 50);
        assert(playing.FrameTimes.length <= 200);
        assert(playing.FrameTimes.every(point => point.AgeSeconds >= 0 && point.AgeSeconds <= 10));
        assert(playing.VideoSource.length > 0);
        console.log(`OK: Vídeo Chromium real: ${playing.VideoFps.toFixed(1)} FPS, frametime mediano ${median.toFixed(2)} ms.`);
        await worker.evaluate(() => { smokeReports.length = 0; });
        await page.locator('#fullscreen').click();
        await waitFor(sample => sample.HasVideo && sample.FrameTimes.length > 10);
        await worker.evaluate(() => { smokeReports.length = 0; });
        await page.evaluate(() => document.querySelector('video').pause());
        await waitFor(sample => sample.Paused && sample.VideoFps === 0 && sample.FrameTimes.length === 0);
        await worker.evaluate(() => { smokeReports.length = 0; });
        await page.evaluate(() => document.querySelector('video').remove());
        await waitFor(sample => !sample.HasVideo && sample.FrameTimes.length === 0);
        console.log('OK: Frametime em fullscreen, pausa, remoção e limites do histórico; perfil e ponte reais preservados.');
    } finally {
        await browser?.close();
        await new Promise(resolve => server.close(resolve));
    }
}

main().catch(error => { console.error(error); process.exitCode = 1; });
