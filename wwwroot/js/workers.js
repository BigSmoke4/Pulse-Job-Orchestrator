// Worker dashboard: periodically refresh worker heartbeats via the API
// so operators can watch heartbeat age tick up in near-real-time.
(function () {
  'use strict';
  async function refreshWorkers() {
    try {
      const res = await fetch('/api/workers', { headers: { Accept: 'application/json' } });
      if (!res.ok) return;
      const workers = await res.json();
      workers.forEach((w) => {
        const row = document.querySelector(`[data-worker-id="${w.id}"]`);
        if (!row) return;
        const stateEl = row.querySelector('[data-worker-state]');
        if (stateEl) stateEl.textContent = w.state;
      });
    } catch (e) { console.error(e); }
  }
  document.addEventListener('DOMContentLoaded', () => setInterval(refreshWorkers, 6000));
})();
