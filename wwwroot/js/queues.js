// Queue management page: same auto-submit filter helper pattern as jobs.js,
// kept as its own module per the centralized-JS-per-concern convention.
(function () {
  'use strict';
  document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('[data-confirm-pause]').forEach((btn) => {
      btn.addEventListener('click', (e) => {
        if (!window.confirm('Pause this queue? In-flight jobs will finish, no new jobs will be dispatched.')) {
          e.preventDefault();
        }
      });
    });
  });
})();
