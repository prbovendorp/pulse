// Isolated Chrome for Testing profile. Run with the overlay closed or before updating it.
// Configure the test executable's native host before running this script.
const assert = require('node:assert/strict');
const path = require('node:path');
const http = require('node:http');
const net = require('node:net');
const root = path.resolve(__dirname, '..');
process.env.PLAYWRIGHT_BROWSERS_PATH = path.join(root, '.tools/browsers');
const { chromium } = require(path.join(root, '.tools/playwright-core'));

async function waitFor(predicate, timeout = 15000) {
    const deadline = Date.now() + timeout;
    while (Date.now() < deadline) {
        const value = predicate();
        if (value) return value;
        await new Promise(resolve => setTimeout(resolve, 200));
    }
    throw new Error('Tempo limite aguardando amostra da extensão.');
}

(async () => {
    const reports = [];
    const sockets = new Set();
    const pipe = net.createServer(socket => {
        sockets.add(socket);
        let bytes = Buffer.alloc(0);
        socket.on('data', chunk => {
            bytes = Buffer.concat([bytes, chunk]);
            if (bytes.length >= 4 && bytes.length >= 4 + bytes.readUInt32LE(0)) {
                reports.push(JSON.parse(bytes.subarray(4, 4 + bytes.readUInt32LE(0)).toString()));
            }
        });
        socket.on('close', () => sockets.delete(socket));
    });
    await new Promise((resolve, reject) => {
        pipe.once('error', reject);
        pipe.listen('\\\\.\\pipe\\Pulso.Browser.v1', resolve);
    });

    const server = http.createServer((request, response) => {
        response.setHeader('Content-Type', 'text/html');
        response.end(`<!doctype html><html><body style="margin:0">
            <video id="video" muted autoplay width="640" height="360"></video>
            <button id="fullscreen" onclick="video.requestFullscreen()">Fullscreen</button>
            <script>
                const canvas = document.createElement('canvas');
                canvas.width = 640; canvas.height = 360;
                const context = canvas.getContext('2d');
                let frame = 0;
                setInterval(() => {
                    context.fillStyle = 'hsl(' + frame++ + ' 70% 40%)';
                    context.fillRect(0,0,640,360);
                }, 1000/30);
                video.srcObject = canvas.captureStream(30);
                video.play();
            </script></body></html>`);
    });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    let browser;

    try {
        const extensionPath = path.join(process.env.LOCALAPPDATA, 'Pulso/Browser/Extension');
        browser = await chromium.launchPersistentContext(path.join(root, `.tools/browser-smoke-profile-${Date.now()}`), {
            channel: 'chromium', headless: true,
            args: [`--disable-extensions-except=${extensionPath}`, `--load-extension=${extensionPath}`,
                '--autoplay-policy=no-user-gesture-required'],
            viewport: { width: 1280, height: 720 }
        });
        const worker = browser.serviceWorkers()[0] || await browser.waitForEvent('serviceworker');
        console.log('Extensão carregada:', worker.url());
        const page = await browser.newPage();
        await page.goto(`http://127.0.0.1:${server.address().port}/video`);
        await page.bringToFront();
        let playing;
        try {
            playing = await waitFor(() => reports.find(sample => sample.HasVideo && sample.VideoFps > 20 && sample.VideoFps < 40));
        } catch (error) {
            console.log('Reports:', reports.slice(-5));
            console.log('Worker:', await worker.evaluate(() => ({ samples: [...frameSamples.values()], connected: Boolean(nativePort), error: typeof lastNativeError === 'undefined' ? 'old script' : lastNativeError })));
            console.log('Video:', await page.evaluate(() => { const v = document.querySelector('video'); return { paused: v.paused, readyState: v.readyState, quality: v.getVideoPlaybackQuality(), visible: document.visibilityState }; }));
            throw error;
        }
        assert(playing.BrowserProcessId > 0 && playing.NativeHostProcessId > 0);
        console.log('OK: Vídeo real de teste recebido pelo host e pipe:', JSON.stringify(playing));
        let start = reports.length;
        await page.locator('#fullscreen').click();
        await waitFor(() => reports.slice(start).find(sample => sample.HasVideo && sample.VideoFps > 20 && sample.VideoFps < 40));
        console.log('OK: Medição continua em fullscreen.');
        start = reports.length;
        await page.evaluate(() => document.querySelector('video').pause());
        await waitFor(() => reports.slice(start).find(sample => sample.HasVideo && sample.Paused && sample.VideoFps === 0));
        console.log('OK: Vídeo pausado retorna 0 FPS.');
        start = reports.length;
        await page.evaluate(() => document.querySelector('video').remove());
        await waitFor(() => reports.slice(start).find(sample => !sample.HasVideo));
        console.log('OK: Remover vídeo libera o fallback para o navegador.');
    } finally {
        await browser?.close();
        await new Promise(resolve => server.close(resolve));
        for (const socket of sockets) socket.destroy();
        await new Promise(resolve => pipe.close(resolve));
    }
})().catch(error => { console.error(error); process.exitCode = 1; });
