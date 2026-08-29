// Shared, reusable behaviors for skeuomorphic controls. Loaded on every
// page via _Layout.cshtml so any Razor view can drop in a .physical-button,
// .toggle-switch, or [data-gauge] element and have it come alive with no
// per-page script required.
(function () {
  'use strict';

  function initPhysicalButtons() {
    document.querySelectorAll('.physical-button').forEach((btn) => {
      btn.addEventListener('mousedown', () => btn.classList.add('is-pressed'));
      btn.addEventListener('mouseup', () => btn.classList.remove('is-pressed'));
      btn.addEventListener('mouseleave', () => btn.classList.remove('is-pressed'));
    });
  }

  function initToggleSwitches() {
    document.querySelectorAll('.toggle-switch[data-toggle-url]').forEach((toggle) => {
      toggle.querySelector('.track')?.addEventListener('click', async () => {
        const url = toggle.getAttribute('data-toggle-url');
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
        toggle.classList.toggle('on');
        try {
          await fetch(url, {
            method: 'POST',
            headers: { 'RequestVerificationToken': token || '' }
          });
        } catch (e) {
          toggle.classList.toggle('on'); // revert on failure
          console.error('Toggle request failed', e);
        }
      });
    });
  }

  function drawGauge(el) {
    const pct = Math.max(0, Math.min(100, Number(el.getAttribute('data-value')) || 0));
    const svgNs = 'http://www.w3.org/2000/svg';
    const size = 120, stroke = 10, r = (size - stroke) / 2;
    const circumference = 2 * Math.PI * r;
    const offset = circumference * (1 - pct / 100);

    let color = 'var(--green)';
    if (pct >= 85) color = 'var(--red)'; else if (pct >= 65) color = 'var(--amber)';

    const svg = document.createElementNS(svgNs, 'svg');
    svg.setAttribute('viewBox', `0 0 ${size} ${size}`);
    svg.setAttribute('width', size);
    svg.setAttribute('height', size);

    const bg = document.createElementNS(svgNs, 'circle');
    bg.setAttribute('cx', size / 2); bg.setAttribute('cy', size / 2); bg.setAttribute('r', r);
    bg.setAttribute('stroke', 'rgba(255,255,255,0.08)'); bg.setAttribute('stroke-width', stroke); bg.setAttribute('fill', 'none');

    const fg = document.createElementNS(svgNs, 'circle');
    fg.setAttribute('cx', size / 2); fg.setAttribute('cy', size / 2); fg.setAttribute('r', r);
    fg.setAttribute('stroke', color); fg.setAttribute('stroke-width', stroke); fg.setAttribute('fill', 'none');
    fg.setAttribute('stroke-linecap', 'round');
    fg.setAttribute('stroke-dasharray', circumference);
    fg.setAttribute('stroke-dashoffset', offset);
    fg.setAttribute('transform', `rotate(-90 ${size / 2} ${size / 2})`);

    svg.appendChild(bg);
    svg.appendChild(fg);

    const dial = el.querySelector('.dial');
    dial.querySelectorAll('svg').forEach((n) => n.remove());
    dial.prepend(svg);
  }

  function initGauges() {
    document.querySelectorAll('[data-gauge]').forEach(drawGauge);
  }

  window.Pulse = window.Pulse || {};
  window.Pulse.refreshGauges = initGauges;

  document.addEventListener('DOMContentLoaded', () => {
    initPhysicalButtons();
    initToggleSwitches();
    initGauges();
  });
})();
