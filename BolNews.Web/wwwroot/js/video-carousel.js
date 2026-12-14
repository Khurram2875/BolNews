(function () {
  'use strict';
  var canHover = window.matchMedia('(hover: hover) and (pointer: fine)').matches;
  var calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches ||
    (navigator.connection && navigator.connection.saveData);
  var playing = null; // { card, frame, timer }
  var finished = null; // card whose preview just ended; it will not restart until the pointer leaves it
  function finish() { if (playing) finished = playing.card; stop(); }

  function stop() {
    if (!playing) return;
    clearTimeout(playing.timer);
    if (playing.frame.pause) { try { playing.frame.pause(); } catch (e) {} }
    if (playing.frame.parentNode) playing.frame.parentNode.removeChild(playing.frame);
    playing = null;
  }

  function start(card, seconds) {
    stop();
    var media = card.querySelector('.bn-vc__media');
    var id = card.getAttribute('data-video-id');
    var file = card.getAttribute('data-media-src');
    if (!media || (!id && !file)) return;
    if (file) {
      // A video from the media library plays in the browser's own player.
      var v = document.createElement('video');
      v.muted = true; v.loop = true; v.playsInline = true; v.autoplay = true; v.controls = false;
      v.setAttribute('aria-hidden', 'true');
      v.setAttribute('tabindex', '-1');
      v.src = file;
      media.appendChild(v);
      var p = v.play(); if (p && p.catch) p.catch(function () { stop(); });
      playing = { card: card, frame: v, timer: setTimeout(finish, seconds * 1000) };
      return;
    }
    var f = document.createElement('iframe');
    f.src = 'https://www.youtube-nocookie.com/embed/' + encodeURIComponent(id) +
      '?autoplay=1&mute=1&controls=0&playsinline=1&rel=0&modestbranding=1&disablekb=1&iv_load_policy=3&origin=' + encodeURIComponent(location.origin);
    f.setAttribute('allow', 'autoplay; encrypted-media');
    f.setAttribute('referrerpolicy', 'strict-origin-when-cross-origin'); // YouTube refuses some embeds that arrive without a referrer
    f.setAttribute('tabindex', '-1');
    f.setAttribute('aria-hidden', 'true');
    f.setAttribute('loading', 'lazy');
    f.title = '';
    media.appendChild(f);
    playing = { card: card, frame: f, timer: setTimeout(finish, seconds * 1000) };
  }

  function init(root) {
    var track = root.querySelector('[data-vc-track]');
    var prev = root.querySelector('[data-vc-prev]');
    var next = root.querySelector('[data-vc-next]');
    if (!track) return;

    function update() {
      var max = track.scrollWidth - track.clientWidth - 1;
      var pos = Math.abs(track.scrollLeft); // negative in some right-to-left browsers
      if (prev) prev.disabled = pos <= 1;
      if (next) next.disabled = pos >= max;
    }
    function step(dir) {
      var rtl = getComputedStyle(track).direction === 'rtl';
      track.scrollBy({ left: dir * (rtl ? -1 : 1) * track.clientWidth * 0.85, behavior: 'smooth' });
    }
    if (prev) prev.addEventListener('click', function () { step(-1); });
    if (next) next.addEventListener('click', function () { step(1); });
    track.addEventListener('scroll', function () { stop(); update(); }, { passive: true });
    window.addEventListener('resize', update);
    update();

    if (root.getAttribute('data-preview') !== '1' || !canHover || calm) return;
    var seconds = parseInt(root.getAttribute('data-preview-seconds'), 10) || 10;
    var wait = null;
    function enter(e) {
      var card = e.target.closest && e.target.closest('.bn-vc__card');
      if (!card || !track.contains(card) || card === finished) return;
      clearTimeout(wait);
      wait = setTimeout(function () { start(card, seconds); }, 250);
    }
    function leave(e) {
      var card = e.target.closest && e.target.closest('.bn-vc__card');
      if (!card) return;
      clearTimeout(wait);
      if (finished === card) finished = null;
      if (playing && playing.card === card) stop();
    }
    track.addEventListener('mouseover', enter);
    track.addEventListener('mouseout', function (e) { if (!e.relatedTarget || !e.target.closest('.bn-vc__card') || !e.target.closest('.bn-vc__card').contains(e.relatedTarget)) leave(e); });
    track.addEventListener('focusin', enter);
    track.addEventListener('focusout', leave);
  }

  document.addEventListener('visibilitychange', function () { if (document.hidden) stop(); });
  function boot() { document.querySelectorAll('[data-video-carousel]').forEach(init); }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot); else boot();
})();
