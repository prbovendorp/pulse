(() => {
    "use strict";

    let selectedVideo = null;
    let callbackId = null;
    let lastFrames = null;
    let frameCounter = null;
    let lastSampleTime = performance.now();
    let lastFrameTimestamp = null;
    let frameTimes = [];
    let videoGeneration = 0;

    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    function selectVideo(video) {
        if (video === selectedVideo) {
            return;
        }

        if (selectedVideo && callbackId !== null) {
            selectedVideo.cancelVideoFrameCallback?.(callbackId);
        }

        selectedVideo = video;
        callbackId = null;
        lastFrames = null;
        frameCounter = null;
        lastSampleTime = performance.now();
        lastFrameTimestamp = null;
        frameTimes = [];
        videoGeneration++;

        if (video?.requestVideoFrameCallback) {
            const captureFrame = (callbackTime, metadata) => {
                if (selectedVideo !== video) {
                    return;
                }

                frameCounter = metadata.presentedFrames;
                const presentedAt = Number.isFinite(metadata.presentationTime) ? metadata.presentationTime : callbackTime;
                if (!video.paused && !video.ended && lastFrameTimestamp !== null && presentedAt > lastFrameTimestamp) {
                    frameTimes.push({ time: presentedAt, milliseconds: presentedAt - lastFrameTimestamp });
                    if (frameTimes.length > 20000) {
                        frameTimes.splice(0, frameTimes.length - 20000);
                    }
                }
                lastFrameTimestamp = presentedAt;
                callbackId = video.requestVideoFrameCallback(captureFrame);
            };
            callbackId = video.requestVideoFrameCallback(captureFrame);
        }
    }

    function visibleArea(video) {
        const rectangle = video.getBoundingClientRect();
        const style = getComputedStyle(video);

        if (style.visibility === "hidden" || style.display === "none" || Number(style.opacity) === 0) {
            return 0;
        }

        const width = Math.max(0, Math.min(rectangle.right, innerWidth) - Math.max(rectangle.left, 0));
        const height = Math.max(0, Math.min(rectangle.bottom, innerHeight) - Math.max(rectangle.top, 0));
        return width * height;
    }

    function sample() {
        if (document.visibilityState !== "visible") {
            selectVideo(null);
            return;
        }

        const candidates = [...document.querySelectorAll("video")]
            .map(video => ({ video, area: visibleArea(video) }))
            .filter(item => item.area > 0 && (item.video.currentSrc || item.video.srcObject))
            .sort((first, second) => {
                const firstPlaying = !first.video.paused && !first.video.ended;
                const secondPlaying = !second.video.paused && !second.video.ended;
                return Number(secondPlaying) - Number(firstPlaying) || second.area - first.area;
            });

        const candidate = candidates[0];
        selectVideo(candidate?.video ?? null);
        const now = performance.now();
        const elapsed = (now - lastSampleTime) / 1000;
        let fps = null;
        let paused = false;

        if (selectedVideo) {
            paused = selectedVideo.paused || selectedVideo.ended;

            if (paused) {
                fps = 0;
                frameTimes = [];
                lastFrameTimestamp = null;
            } else if (selectedVideo.requestVideoFrameCallback) {
                if (frameCounter !== null && lastFrames !== null && frameCounter >= lastFrames && elapsed > 0) {
                    fps = (frameCounter - lastFrames) / elapsed;
                } else if (selectedVideo.readyState < 3) {
                    fps = 0;
                }
            }
        }

        lastFrames = frameCounter;
        lastSampleTime = now;

        const buckets = new Map();
        frameTimes = frameTimes.filter(point => point.time >= now - 10000);
        for (const point of frameTimes) {
            const age = (now - point.time) / 1000;
            if (age < 0 || age > 10) continue;
            const key = Math.floor(age * 10);
            const bucket = buckets.get(key) ?? { min: point, max: point };
            if (point.milliseconds < bucket.min.milliseconds) bucket.min = point;
            if (point.milliseconds > bucket.max.milliseconds) bucket.max = point;
            buckets.set(key, bucket);
        }
        const reduced = [...new Set([...buckets.values()].flatMap(bucket => [bucket.min, bucket.max]))]
            .sort((first, second) => first.time - second.time)
            .map(point => ({ AgeSeconds: Math.round(now - point.time) / 1000,
                Milliseconds: Math.round(point.milliseconds * 1000) / 1000 }));

        // No page text, URL, video image or audio leaves this content script.
        chrome.runtime.sendMessage({
            type: "pulso-video-sample",
            hasVideo: Boolean(selectedVideo),
            fps,
            paused,
            area: candidate?.area ?? 0,
            fullscreen: Boolean(document.fullscreenElement),
            frameTimes: reduced,
            videoSource: String(videoGeneration)
        }).catch(() => {
            // The extension can be reloaded while this document is still open.
        });
    }

    setInterval(sample, 500);
    document.addEventListener("visibilitychange", sample);
    document.addEventListener("fullscreenchange", sample);
    sample();
})();
