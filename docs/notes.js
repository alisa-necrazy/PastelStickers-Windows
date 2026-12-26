const desk = document.querySelector('.desk');
const cards = [...document.querySelectorAll('.note')];
const hint = document.querySelector('.hint');
let layer = 3;
let active = null;
const limit = (x, min, max) => Math.min(max, Math.max(min, x));

function move(card, x, y) {
  const box = card.offsetParent.getBoundingClientRect();
  const buttons = document.querySelector('.intro .download').getBoundingClientRect();
  const tx = card.offsetLeft + card.offsetWidth / 2;
  const ty = card.offsetTop + card.offsetHeight / 2;
  const hw = card.offsetWidth / 2, hh = card.offsetHeight / 2;
  let cx = limit(x + tx, hw + 6, box.width - hw - 6);
  let cy = limit(y + ty, hh + 12, box.height - hh - 12);
  // Keep the link accessible even if a note is released on top of it.
  const above = buttons.top - box.top - hh - 18;
  const below = buttons.bottom - box.top + hh + 18;
  if (cx + hw > buttons.left - box.left - 10 && cx - hw < buttons.right - box.left + 10 &&
      cy > above && cy < below) {
    if (cy < (above + below) / 2 || below > box.height - hh - 12) cy = above;
    else cy = below;
  }
  card.style.setProperty('--dx', (cx - tx) + 'px');
  card.style.setProperty('--dy', (cy - ty) + 'px');
  hint.style.opacity = '0';
}

function coords(card) {
  return ['--dx', '--dy'].map(key => parseFloat(card.style.getPropertyValue(key)) || 0);
}
function release(e) {
  if (!active || active.pointer !== e.pointerId) return;
  active.card.classList.remove('drag');
  active = null;
}
for (const card of cards) {
  card.addEventListener('pointerdown', e => {
    if (active || e.button !== 0 || e.target.closest('label')) return;
    const [dx,dy] = coords(card);
    active = {card, pointer:e.pointerId, x:e.clientX - dx, y:e.clientY - dy};
    card.setPointerCapture(e.pointerId);
    card.classList.add('drag');
    card.style.zIndex = ++layer;
  });
  card.addEventListener('pointermove', e => {
    if (active?.pointer === e.pointerId && active.card === card)
      move(card, e.clientX - active.x, e.clientY - active.y);
  });
  for (const event of ['pointerup','pointercancel','lostpointercapture']) card.addEventListener(event, release);
  card.addEventListener('keydown', e => {
    if (e.target !== card) return;
    const [x,y] = coords(card);
    const step = e.shiftKey ? 40 : 12;
    const next = {ArrowUp:[x,y-step],ArrowDown:[x,y+step],ArrowLeft:[x-step,y],ArrowRight:[x+step,y],Escape:[0,0]}[e.key];
    if (next) {
      e.preventDefault();
      card.style.zIndex = ++layer;
      move(card, ...next);
    }
  });
}
let width = desk.offsetWidth;
window.addEventListener('resize', () => {
  if (width === desk.offsetWidth) return;
  width = desk.offsetWidth;
  for (const card of cards) {
    card.style.removeProperty('--dx');
    card.style.removeProperty('--dy');
    card.style.removeProperty('z-index');
  }
  hint.style.opacity = '';
});

const options = document.querySelectorAll('[data-view]');
const views = document.querySelectorAll('figure');
options.forEach((button, index) => {
  button.addEventListener('click', () => {
    options.forEach((other, i) => other.setAttribute('aria-pressed', String(index === i)));
    views.forEach((view, i) => view.hidden = index !== i);
  });
});

