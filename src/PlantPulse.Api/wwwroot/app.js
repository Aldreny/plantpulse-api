// PlantPulse dashboard: one summary fetch, one series fetch, then live updates from SignalR.
const state = {
    summary: null,
    selectedDeviceId: null,
    minutes: 60,
    series: [],
    alerts: []
};

const byId = (id) => document.getElementById(id);

function formatNumber(value, digits = 1) {
    return value === null || value === undefined ? '-' : Number(value).toFixed(digits);
}

function formatClock(value) {
    if (!value) return '-';
    return new Date(value).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' });
}

function timeAgo(value) {
    if (!value) return 'no data';
    const seconds = Math.max(0, Math.round((Date.now() - new Date(value).getTime()) / 1000));
    if (seconds < 60) return `${seconds}s ago`;
    if (seconds < 3600) return `${Math.round(seconds / 60)}m ago`;
    return `${Math.round(seconds / 3600)}h ago`;
}

async function loadSummary() {
    const response = await fetch('/api/dashboard/summary');
    if (!response.ok) return;
    state.summary = await response.json();
    state.alerts = state.summary.latestAlerts || [];
    if (!state.selectedDeviceId && state.summary.devices.length > 0) {
        const noisy = state.summary.devices.find((device) => device.openAlerts > 0);
        state.selectedDeviceId = (noisy || state.summary.devices[0]).id;
    }
    renderSummary();
    renderDevices();
    renderAlerts();
}

async function loadSeries() {
    if (!state.selectedDeviceId) return;
    const response = await fetch(`/api/dashboard/devices/${state.selectedDeviceId}/series?minutes=${state.minutes}`);
    state.series = response.ok ? await response.json() : [];
    drawChart();
}

function renderSummary() {
    const summary = state.summary;
    if (!summary) return;

    byId('stat-online').textContent = summary.devicesReporting;
    byId('stat-total').textContent = `of ${summary.deviceCount}`;
    byId('stat-open').textContent = summary.openAlerts;
    byId('stat-critical').textContent = summary.criticalAlerts;
    byId('stat-updated').textContent = formatClock(summary.generatedAt);
}

function renderDevices() {
    const list = byId('device-list');
    const summary = state.summary;
    if (!summary) return;

    if (summary.devices.length === 0) {
        list.innerHTML = '<p class="empty">No devices registered yet.</p>';
        return;
    }

    list.innerHTML = summary.devices.map((device) => {
        const running = device.running === null || device.running === undefined
            ? ''
            : `<span class="badge ${device.running ? 'badge-running' : 'badge-stopped'}">${device.running ? 'running' : 'stopped'}</span>`;
        const alertBadge = device.openAlerts > 0 ? `<span class="badge badge-alert">${device.openAlerts} alert</span>` : '';
        const selected = device.id === state.selectedDeviceId ? ' selected' : '';

        return `
            <article class="device${selected}" data-device="${device.id}">
                <div class="device-top">
                    <div>
                        <div class="device-name">${escapeHtml(device.name)}</div>
                        <div class="device-meta">${escapeHtml(device.location)} - ${device.type}</div>
                    </div>
                    <div>${alertBadge}</div>
                </div>
                <div class="device-values">
                    <span><b>${formatNumber(device.temperature)}</b> C</span>
                    <span><b>${formatNumber(device.pressure)}</b> bar</span>
                    ${running}
                    <span>${timeAgo(device.lastReadingAt)}</span>
                </div>
            </article>`;
    }).join('');

    list.querySelectorAll('[data-device]').forEach((element) => {
        element.addEventListener('click', () => {
            state.selectedDeviceId = element.getAttribute('data-device');
            const device = state.summary.devices.find((candidate) => candidate.id === state.selectedDeviceId);
            byId('chart-title').textContent = device ? `${device.name} - temperature` : 'Trend';
            renderDevices();
            loadSeries();
        });
    });

    const selected = summary.devices.find((device) => device.id === state.selectedDeviceId);
    if (selected) {
        byId('chart-title').textContent = `${selected.name} - temperature`;
    }
}

function renderAlerts() {
    const list = byId('alert-list');
    if (state.alerts.length === 0) {
        list.innerHTML = '<p class="empty">No alerts. The plant is quiet.</p>';
        return;
    }

    list.innerHTML = state.alerts.slice(0, 12).map((alert) => {
        const classes = ['alert'];
        if (alert.severity === 'Critical') classes.push('critical');
        if (alert.status === 'Resolved') classes.push('resolved');
        return `
            <article class="${classes.join(' ')}">
                <div class="alert-title">${escapeHtml(alert.ruleName)}</div>
                <div class="alert-meta">${escapeHtml(alert.deviceName)} - ${formatNumber(alert.triggerValue)} at ${formatClock(alert.openedAt)}</div>
                <div class="alert-status">${alert.status} - ${alert.severity}</div>
            </article>`;
    }).join('');
}

function escapeHtml(value) {
    return String(value === null || value === undefined ? '' : value)
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;');
}

function drawChart() {
    const canvas = byId('chart');
    const context = canvas.getContext('2d');
    const ratio = window.devicePixelRatio || 1;
    const width = canvas.clientWidth || 640;
    const height = 320;

    canvas.width = width * ratio;
    canvas.height = height * ratio;
    context.setTransform(ratio, 0, 0, ratio, 0, 0);
    context.clearRect(0, 0, width, height);

    const padding = { top: 18, right: 16, bottom: 28, left: 46 };
    const plotWidth = width - padding.left - padding.right;
    const plotHeight = height - padding.top - padding.bottom;

    const points = state.series.filter((point) => point.temperature !== null && point.temperature !== undefined);
    const limit = 80;

    let minValue = points.length > 0 ? Math.min(...points.map((point) => point.temperature)) : limit - 5;
    let maxValue = points.length > 0 ? Math.max(...points.map((point) => point.temperature)) : limit + 5;

    // Keep the critical line visible when it is near the data, without flattening the trend.
    if (limit >= minValue - 10 && limit <= maxValue + 10) {
        minValue = Math.min(minValue, limit);
        maxValue = Math.max(maxValue, limit);
    }

    if (maxValue - minValue < 6) {
        const middle = (maxValue + minValue) / 2;
        minValue = middle - 3;
        maxValue = middle + 3;
    }

    minValue = Math.floor(minValue - 1);
    maxValue = Math.ceil(maxValue + 1);

    // Fit the x axis to the data we have, with a floor of one minute, so a board that just
    // started does not draw a single squeezed line at the right edge.
    const times = points.map((point) => new Date(point.at).getTime());
    let windowStart = Math.min(...times);
    let windowEnd = Math.max(...times);
    if (windowEnd - windowStart < 60000) {
        const middle = (windowEnd + windowStart) / 2;
        windowStart = middle - 30000;
        windowEnd = middle + 30000;
    }
    const padX = (windowEnd - windowStart) * 0.04;
    windowStart -= padX;
    windowEnd += padX;
    const toX = (at) => {
        const time = new Date(at).getTime();
        const ratio = (time - windowStart) / Math.max(1, windowEnd - windowStart);
        return padding.left + Math.min(1, Math.max(0, ratio)) * plotWidth;
    };
    const toY = (value) => padding.top + plotHeight - ((value - minValue) / (maxValue - minValue)) * plotHeight;

    context.strokeStyle = '#263140';
    context.fillStyle = '#8b98a9';
    context.font = '11px "Segoe UI", sans-serif';
    context.lineWidth = 1;

    const gridLines = 4;
    for (let i = 0; i <= gridLines; i++) {
        const value = minValue + ((maxValue - minValue) * i) / gridLines;
        const y = toY(value);
        context.beginPath();
        context.moveTo(padding.left, y);
        context.lineTo(width - padding.right, y);
        context.stroke();
        context.fillText(`${value.toFixed(0)} C`, 6, y + 4);
    }

    if (points.length === 0) {
        context.fillStyle = '#8b98a9';
        context.fillText('No readings in this window yet.', padding.left + 8, padding.top + 20);
        return;
    }

    // Critical limit line.
    if (limit >= minValue && limit <= maxValue) {
        context.strokeStyle = 'rgba(218, 54, 51, 0.75)';
        context.setLineDash([6, 5]);
        context.beginPath();
        context.moveTo(padding.left, toY(limit));
        context.lineTo(width - padding.right, toY(limit));
        context.stroke();
        context.setLineDash([]);
    }

    // Area under the line.
    const gradient = context.createLinearGradient(0, padding.top, 0, height - padding.bottom);
    gradient.addColorStop(0, 'rgba(47, 129, 247, 0.35)');
    gradient.addColorStop(1, 'rgba(47, 129, 247, 0.02)');

    context.beginPath();
    context.moveTo(toX(points[0].at), toY(points[0].temperature));
    points.forEach((point) => context.lineTo(toX(point.at), toY(point.temperature)));
    context.lineTo(toX(points[points.length - 1].at), height - padding.bottom);
    context.lineTo(toX(points[0].at), height - padding.bottom);
    context.closePath();
    context.fillStyle = gradient;
    context.fill();

    // The line itself.
    context.beginPath();
    points.forEach((point, index) => {
        const x = toX(point.at);
        const y = toY(point.temperature);
        if (index === 0) context.moveTo(x, y); else context.lineTo(x, y);
    });
    context.strokeStyle = '#2f81f7';
    context.lineWidth = 2;
    context.stroke();

    // Latest value marker.
    const last = points[points.length - 1];
    context.beginPath();
    context.arc(toX(last.at), toY(last.temperature), 3.5, 0, Math.PI * 2);
    context.fillStyle = '#2f81f7';
    context.fill();

    context.fillStyle = '#8b98a9';
    context.fillText(formatClock(points[0].at), padding.left, height - 8);
    const endLabel = formatClock(last.at);
    context.fillText(endLabel, width - padding.right - context.measureText(endLabel).width, height - 8);
}

function setConnection(status, text) {
    const dot = byId('connection-dot');
    dot.className = `dot dot-${status}`;
    byId('connection-text').textContent = text;
}

async function start() {
    await loadSummary();
    await loadSeries();

    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/telemetry')
        .withAutomaticReconnect()
        .build();

    connection.on('readings', (readings) => {
        if (!state.summary || !readings || readings.length === 0) return;

        readings.forEach((reading) => {
            const device = state.summary.devices.find((candidate) => candidate.id === reading.deviceId);
            if (device) {
                device.temperature = reading.temperature;
                device.pressure = reading.pressure;
                device.running = reading.running;
                device.lastReadingAt = reading.recordedAt;
                device.lastSeenAt = reading.recordedAt;
            }

            if (reading.deviceId === state.selectedDeviceId) {
                state.series.push({
                    at: reading.recordedAt,
                    temperature: reading.temperature,
                    pressure: reading.pressure,
                    running: reading.running
                });
            }
        });

        const cutoff = Date.now() - state.minutes * 60 * 1000;
        state.series = state.series.filter((point) => new Date(point.at).getTime() >= cutoff);

        state.summary.devicesReporting = state.summary.devices.filter((device) => {
            return device.lastReadingAt && Date.now() - new Date(device.lastReadingAt).getTime() < 5 * 60 * 1000;
        }).length;
        state.summary.generatedAt = new Date().toISOString();

        renderSummary();
        renderDevices();
        drawChart();
    });

    connection.on('alert', (alert) => {
        const existing = state.alerts.findIndex((candidate) => candidate.id === alert.id);
        if (existing >= 0) state.alerts[existing] = alert;
        else state.alerts.unshift(alert);

        const open = state.alerts.filter((candidate) => candidate.status !== 'Resolved');
        state.summary.openAlerts = open.length;
        state.summary.criticalAlerts = open.filter((candidate) => candidate.severity === 'Critical').length;

        renderSummary();
        renderAlerts();
        renderDevices();
    });

    connection.onreconnecting(() => setConnection('wait', 'reconnecting'));
    connection.onreconnected(() => {
        setConnection('live', 'live');
        loadSummary();
    });
    connection.onclose(() => setConnection('down', 'offline'));

    try {
        await connection.start();
        setConnection('live', 'live');
    } catch (error) {
        setConnection('down', 'offline');
    }

    document.querySelectorAll('.range-switch button').forEach((button) => {
        button.addEventListener('click', () => {
            document.querySelectorAll('.range-switch button').forEach((other) => other.classList.remove('active'));
            button.classList.add('active');
            state.minutes = Number(button.getAttribute('data-minutes'));
            loadSeries();
        });
    });

    window.addEventListener('resize', drawChart);

    // Safety net: if the socket drops, keep the board fresh anyway.
    setInterval(async () => {
        if (connection.state !== signalR.HubConnectionState.Connected) {
            await loadSummary();
            await loadSeries();
        }
    }, 30000);
}

start();
