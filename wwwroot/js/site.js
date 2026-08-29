// App-wide bootstrapping: highlights the active nav link and wires up
// confirm-before-submit for destructive actions (cancel job, delete queue).
(function () {
  'use strict';

  function highlightActiveNav() {
    const path = window.location.pathname.toLowerCase();
    document.querySelectorAll('.nav-link').forEach((link) => {
      const href = (link.getAttribute('href') || '').toLowerCase();
      if (href && path.startsWith(href) && href !== '/') {
        link.classList.add('active');
      }
    });
  }

  function confirmDestructiveForms() {
    document.querySelectorAll('form[data-confirm]').forEach((form) => {
      form.addEventListener('submit', (e) => {
        if (!window.confirm(form.getAttribute('data-confirm'))) {
          e.preventDefault();
        }
      });
    });
  }

  document.addEventListener('DOMContentLoaded', () => {
    highlightActiveNav();
    confirmDestructiveForms();
  });
})();
