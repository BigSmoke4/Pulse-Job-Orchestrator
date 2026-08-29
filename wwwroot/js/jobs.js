// Job list/detail page behavior: client-side filter form auto-submit.
(function () {
  'use strict';
  document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('[data-autosubmit]').forEach((el) => {
      el.addEventListener('change', () => el.closest('form')?.submit());
    });
  });
})();
