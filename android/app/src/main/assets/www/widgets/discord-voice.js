// The voice settings that open on a tap on a name in a Discord widget (its "voice" option): for someone else, how loud
// you hear them and muting them for yourself; for your own name, your microphone, output and voice processing.
import { api, h, haptic, t, toast } from '../main.js';

/** Whether a tap on this member opens anything: the agent reports voice settings only while the option is on. */
export const hasVoicePanel = (data, member) => {
  const voice = data?.voiceControl && data.snapshot?.voice;
  return !!voice && (member.id === voice.self || voice.users.some((u) => u.id === member.id));
};

/** Makes the element of a member open that member's voice settings. */
export function voiceTap(el, data, member, post) {
  if (!hasVoicePanel(data, member)) return el;
  el.classList.add('dcv-tap');
  el.setAttribute('role', 'button');
  el.addEventListener('click', (e) => { e.stopPropagation(); haptic(); openVoicePanel(data, member, post); });
  return el;
}

function openVoicePanel(first, member, post) {
  document.querySelector('.session-backdrop')?.click();
  const body = h('div', 'dcv-body');
  const close = h('button', 'session-close', '✕');
  close.setAttribute('aria-label', t('panel.close'));
  const backdrop = h('div', 'session-backdrop',
    h('div', 'session-panel', h('div', 'session-panel-head', h('span'), close), h('h2', null, member.name), body));
  const done = () => backdrop.remove();
  close.addEventListener('click', done);
  backdrop.addEventListener('click', (e) => { if (e.target === backdrop) done(); });

  let data = first, busy = false;
  // one change at a time; the settings shown afterwards are the ones Discord reports
  const send = async (action, value, user) => {
    if (busy) return;
    busy = true;
    haptic();
    await post(`${action}?value=${encodeURIComponent(value)}${user ? '&channel=' + encodeURIComponent(user) : ''}`);
    try { data = await api('/discord'); } catch (_) { toast(t('panel.pcNoAnswer'), 'err'); }
    busy = false;
    if (backdrop.isConnected) render();
  };
  const slider = (label, value, max, change) => {
    const out = h('span', 'dcv-val', Math.round(value) + '%');
    const input = h('input');
    input.type = 'range'; input.min = 0; input.max = max; input.value = Math.round(value);
    const paint = () => { input.style.setProperty('--p', (input.value / max) * 100 + '%'); out.textContent = input.value + '%'; };
    paint();
    input.addEventListener('input', paint);
    input.addEventListener('change', () => change(input.value));
    return h('div', 'dcv-row', h('span', 'dcv-label', label), h('div', 'dcv-slide', input, out));
  };
  const toggle = (label, on, change) => {
    const b = h('button', 'dcv-toggle' + (on ? ' on' : ''), h('span', null, label), h('span', 'dcv-knob'));
    b.setAttribute('aria-pressed', String(on));
    b.addEventListener('click', () => change(!on));
    return b;
  };
  const choice = (label, list, current, change) => {
    const select = h('select', null, ...list.map((d) => {
      const o = h('option', null, d.name);
      o.value = d.id; o.selected = d.id === current;
      return o;
    }));
    select.addEventListener('change', () => change(select.value));
    return h('label', 'dcv-row', h('span', 'dcv-label', label), select);
  };

  const render = () => {
    const v = data?.voiceControl && data.snapshot?.voice;
    const user = v && v.users.find((u) => u.id === member.id);
    if (v && member.id === v.self) {
      body.replaceChildren(
        slider(t('w.discord.micVolume'), v.inputVolume, 100, (x) => send('inputvolume', x)),
        slider(t('w.discord.outVolume'), v.outputVolume, 200, (x) => send('outputvolume', x)),
        choice(t('w.discord.micDevice'), v.inputs, v.inputDevice, (x) => send('inputdevice', x)),
        choice(t('w.discord.outDevice'), v.outputs, v.outputDevice, (x) => send('outputdevice', x)),
        toggle(t('w.discord.noise'), v.noiseSuppression, (x) => send('noise', x)),
        toggle(t('w.discord.echo'), v.echoCancellation, (x) => send('echo', x)),
        toggle(t('w.discord.gain'), v.automaticGain, (x) => send('gain', x)));
    } else if (user) {
      body.replaceChildren(
        slider(t('w.discord.userVolume'), user.volume, 200, (x) => send('uservolume', x, user.id)),
        toggle(t('w.discord.userMute'), user.muted, (x) => send('usermute', x, user.id)));
    } else done(); // they left the call, or the option went off
  };
  document.body.appendChild(backdrop);
  render();
}
