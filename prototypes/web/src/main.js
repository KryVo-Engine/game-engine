import { Renderer } from './renderer.js';
import { Input } from './runtime.js';
import { Editor } from './editor.js';

const canvas = document.getElementById('gl');
let renderer;
try {
  renderer = new Renderer(canvas);
} catch (err) {
  document.body.innerHTML = `<pre style="color:#ff7a2f;padding:24px">Falha ao iniciar a Forja:\n${err.message}</pre>`;
  throw err;
}
const input = new Input();
const editor = new Editor({ canvas, renderer, input });
window.forja = editor; // atalho para depuração no console do navegador

let last = performance.now();
function loop(t) {
  const dt = Math.min((t - last) / 1000, 0.05);
  last = t;
  editor.frame(dt);
  input.endFrame();
  requestAnimationFrame(loop);
}
requestAnimationFrame(loop);
