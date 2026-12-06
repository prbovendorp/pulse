"use strict";

const hostName = "com.pulso.browser";
const frameSamples = new Map();
let nativePort = null;
let retryAfter = 0;
let lastPublish = 0;
let publishing = false;
let lastNativeError = null;

// Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
function connectHost() {
    if (nativePort || Date.now() < retryAfter) {
        return;
    }

    try {
        nativePort = chrome.runtime.connectNative(hostName);
        nativePort.onDisconnect.addListener(() => {
            lastNativeError = chrome.runtime.lastError?.message ?? "Ponte desconectada";
            nativePort = null;
            retryAfter = Date.now() + 3000;
        });
    } catch {
        nativePort = null;
        retryAfter = Date.now() + 3000;
    }
}

async function publish(force = false) {
    if (publishing || (!force && Date.now() - lastPublish < 400)) {
        return;
    }

    publishing = true;

    try {
        const tabs = await chrome.tabs.query({ active: true, lastFocusedWindow: true });
        const tab = tabs[0];

        if (!tab) {
            return;
        }

        const browserWindow = await chrome.windows.get(tab.windowId);
        const now = Date.now();

        for (const [key, sample] of frameSamples) {
            if (now - sample.receivedAt > 2500) {
                frameSamples.delete(key);
            }
        }

        const candidates = [...frameSamples.values()]
            .filter(sample => sample.tabId === tab.id && sample.hasVideo)
            .sort((first, second) => Number(second.fullscreen) - Number(first.fullscreen) ||
                Number(first.paused) - Number(second.paused) || second.area - first.area);
        const video = candidates[0];
        connectHost();

        if (nativePort) {
            nativePort.postMessage({
                Version: 1,
                Focused: browserWindow.focused,
                HasVideo: Boolean(video),
                Paused: video?.paused ?? false,
                VideoFps: video?.fps ?? null,
                FrameTimes: (video?.frameTimes ?? []).map(point => ({ ...point,
                    AgeSeconds: point.AgeSeconds + Math.max(0, now - video.receivedAt) / 1000 }))
                    .filter(point => point.AgeSeconds <= 10),
                VideoSource: video ? `${video.tabId}:${video.frameId}:${video.videoSource}` : ""
            });
            lastPublish = now;
            lastNativeError = null;
        }
    } finally {
        publishing = false;
    }
}

chrome.runtime.onMessage.addListener((message, sender) => {
    if (message?.type !== "pulso-video-sample" || !sender.tab || !Number.isFinite(message.area)) {
        return;
    }

    const fps = message.fps === null || (Number.isFinite(message.fps) && message.fps >= 0 && message.fps <= 2000)
        ? message.fps : null;
    frameSamples.set(`${sender.tab.id}:${sender.frameId}`, {
        tabId: sender.tab.id,
        frameId: sender.frameId,
        receivedAt: Date.now(),
        hasVideo: message.hasVideo === true,
        paused: message.paused === true,
        fullscreen: message.fullscreen === true,
        area: Math.max(0, message.area),
        fps,
        frameTimes: Array.isArray(message.frameTimes) ? message.frameTimes.slice(0, 200)
            .filter(point => Number.isFinite(point.AgeSeconds) && point.AgeSeconds >= 0 && point.AgeSeconds <= 10 &&
                Number.isFinite(point.Milliseconds) && point.Milliseconds > 0 && point.Milliseconds <= 10000) : [],
        videoSource: String(message.videoSource ?? "").slice(0, 32)
    });
    void publish().catch(() => {});
});

chrome.tabs.onActivated.addListener(() => { void publish(true).catch(() => {}); });
chrome.tabs.onRemoved.addListener(tabId => {
    for (const [key, sample] of frameSamples) {
        if (sample.tabId === tabId) {
            frameSamples.delete(key);
        }
    }
});
chrome.tabs.onUpdated.addListener((tabId, changes) => {
    if (changes.status === "loading") {
        for (const [key, sample] of frameSamples) {
            if (sample.tabId === tabId) {
                frameSamples.delete(key);
            }
        }
        void publish(true).catch(() => {});
    }
});
chrome.windows.onFocusChanged.addListener(() => { void publish(true).catch(() => {}); });
chrome.runtime.onStartup.addListener(connectHost);
chrome.runtime.onInstalled.addListener(connectHost);
