// Polls /api/monitoring/metrics and /api/system/health every few seconds
// and updates the control-center digital displays and LEDs in place, so
// the dashboard behaves like a live operations console rather than a
// static snapshot that needs a full page reload.
(function () {
  'use strict';

  async function refreshMetrics() {
    try {
      const res = await fetch('/api/monitoring/metrics', { headers: { Accept: 'application/json' } });
      if (!res.ok) return;
      const m = await res.json();

      setText('[data-metric="totalJobs"]', m.totalJobs);
      setText('[data-metric="completedJobs"]', m.completedJobs);
      setText('[data-metric="failedJobs"]', m.failedJobs);
      setText('[data-metric="activeWorkers"]', m.activeWorkers);
      setText('[data-metric="queueDepth"]', m.totalQueueDepth);
      setText('[data-metric="jobsPerMinute"]', Math.round(m.jobsPerMinute));
      setText('[data-metric="avgExecutionMs"]', Math.round(m.averageExecutionMs));
      setText('[data-metric="p95ExecutionMs"]', Math.round(m.p95ExecutionMs));
    } catch (e) {
      console.error('Metrics refresh failed', e);
    }
  }

  async function refreshHealth() {
    try {
      const res = await fetch('/api/system/health', { headers: { Accept: 'application/json' } });
      const items = await res.json();
      items.forEach((h) => {
        const el = document.querySelector(`[data-health="${h.name}"]`);
        if (!el) return;
        el.classList.toggle('online', h.online);
        el.classList.toggle('offline', !h.online);
        const label = el.querySelector('.label-text');
        if (label) label.textContent = h.online ? 'ONLINE' : 'OFFLINE';
      });
    } catch (e) {
      console.error('Health refresh failed', e);
    }
  }

  function setText(selector, value) {
    document.querySelectorAll(selector).forEach((el) => { el.textContent = value; });
  }

  document.addEventListener('DOMContentLoaded', () => {
    refreshMetrics();
    refreshHealth();
    setInterval(refreshMetrics, 5000);
    setInterval(refreshHealth, 8000);
  });
})();
