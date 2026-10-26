// Renderizador WebGL2: forward shading Blinn-Phong, 1 luz direcional com shadow map (PCF 3x3),
// até 8 luzes pontuais, tonemapping, e passes de linhas (grid/gizmos) com e sem teste de profundidade.
import { M, V, hexToRgb } from './math.js';
import { MESHES } from './meshes.js';

const MAX_POINT = 8, SHADOW_SIZE = 2048;

const MAIN_VS = `#version 300 es
layout(location=0) in vec3 a_pos; layout(location=1) in vec3 a_nrm;
uniform mat4 u_model, u_vp, u_lightVP;
out vec3 v_world; out vec3 v_nrm; out vec4 v_shadow;
void main(){
  vec4 w = u_model * vec4(a_pos,1.0);
  v_world = w.xyz;
  v_nrm = mat3(transpose(inverse(u_model))) * a_nrm;
  v_shadow = u_lightVP * w;
  gl_Position = u_vp * w;
}`;

const MAIN_FS = `#version 300 es
precision highp float; precision highp sampler2D;
in vec3 v_world; in vec3 v_nrm; in vec4 v_shadow;
uniform vec3 u_color; uniform float u_shine; uniform bool u_unlit;
uniform vec3 u_cam, u_ambient;
uniform bool u_hasDir, u_hasShadow; uniform vec3 u_dirToLight, u_dirCol;
uniform int u_nPoint; uniform vec3 u_pPos[${MAX_POINT}]; uniform vec3 u_pCol[${MAX_POINT}]; uniform float u_pRange[${MAX_POINT}];
uniform sampler2D u_shadow;
out vec4 o;

float shadowAt(float ndl){
  vec3 p = v_shadow.xyz / v_shadow.w * 0.5 + 0.5;
  if (p.z > 1.0 || p.x < 0.0 || p.x > 1.0 || p.y < 0.0 || p.y > 1.0) return 1.0;
  float bias = max(0.002 * (1.0 - ndl), 0.0005);
  vec2 ts = 1.0 / vec2(textureSize(u_shadow, 0));
  float s = 0.0;
  for (int x=-1; x<=1; x++) for (int y=-1; y<=1; y++)
    s += (p.z - bias > texture(u_shadow, p.xy + vec2(x,y)*ts).r) ? 0.0 : 1.0;
  return s / 9.0;
}
vec3 filmic(vec3 c){ vec3 x = max(vec3(0.0), c - 0.004); return (x*(6.2*x+0.5))/(x*(6.2*x+1.7)+0.06); } // já em sRGB

void main(){
  if (u_unlit) { o = vec4(u_color, 1.0); return; }
  vec3 albedo = pow(u_color, vec3(2.2));
  vec3 N = normalize(v_nrm), V = normalize(u_cam - v_world);
  vec3 lit = pow(u_ambient, vec3(2.2)) * (0.65 + 0.35 * N.y) * albedo;
  if (u_hasDir) {
    vec3 L = u_dirToLight; float ndl = max(dot(N,L),0.0);
    float sh = u_hasShadow ? shadowAt(ndl) : 1.0;
    vec3 H = normalize(L+V);
    float spec = pow(max(dot(N,H),0.0), u_shine) * step(0.0, ndl);
    lit += (albedo * ndl + vec3(spec) * 0.35) * u_dirCol * sh;
  }
  for (int i=0; i<u_nPoint; i++) {
    vec3 d = u_pPos[i] - v_world; float dist = length(d); vec3 L = d / max(dist,1e-4);
    float att = clamp(1.0 - (dist*dist)/(u_pRange[i]*u_pRange[i]), 0.0, 1.0); att *= att;
    float ndl = max(dot(N,L),0.0);
    float spec = pow(max(dot(N,normalize(L+V)),0.0), u_shine) * step(0.0, ndl);
    lit += (albedo * ndl + vec3(spec) * 0.35) * u_pCol[i] * att;
  }
  o = vec4(filmic(lit), 1.0);
}`;

const DEPTH_VS = `#version 300 es
layout(location=0) in vec3 a_pos; uniform mat4 u_model, u_lightVP;
void main(){ gl_Position = u_lightVP * u_model * vec4(a_pos,1.0); }`;
const DEPTH_FS = `#version 300 es
precision mediump float; out vec4 o; void main(){ o = vec4(1.0); }`;

const LINE_VS = `#version 300 es
layout(location=0) in vec3 a_pos; layout(location=1) in vec3 a_col; uniform mat4 u_vp; out vec3 v_col;
void main(){ v_col = a_col; gl_Position = u_vp * vec4(a_pos,1.0); }`;
const LINE_FS = `#version 300 es
precision mediump float; in vec3 v_col; out vec4 o; void main(){ o = vec4(v_col,1.0); }`;

/** Acumulador de segmentos coloridos (mundo). */
export class Lines {
  constructor() { this.d = []; }
  add(a, b, c) { this.d.push(a[0], a[1], a[2], c[0], c[1], c[2], b[0], b[1], b[2], c[0], c[1], c[2]); }
  circle(ctr, u, v, r, c, n = 40) {
    let prev = null;
    for (let i = 0; i <= n; i++) {
      const t = i / n * Math.PI * 2, cs = Math.cos(t) * r, sn = Math.sin(t) * r;
      const p = [ctr[0] + u[0] * cs + v[0] * sn, ctr[1] + u[1] * cs + v[1] * sn, ctr[2] + u[2] * cs + v[2] * sn];
      if (prev) this.add(prev, p, c);
      prev = p;
    }
  }
  box(world, h, c) {
    const P = [];
    for (const x of [-1, 1]) for (const y of [-1, 1]) for (const z of [-1, 1]) P.push(M.point(world, [x * h[0], y * h[1], z * h[2]]));
    for (const [a, b] of [[0, 1], [2, 3], [4, 5], [6, 7], [0, 2], [1, 3], [4, 6], [5, 7], [0, 4], [1, 5], [2, 6], [3, 7]]) this.add(P[a], P[b], c);
  }
}

export class Renderer {
  constructor(canvas) {
    const gl = canvas.getContext('webgl2', { antialias: true });
    if (!gl) throw new Error('WebGL2 indisponível neste navegador/GPU.');
    this.gl = gl; this.canvas = canvas;
    this.progs = {
      main: this.program(MAIN_VS, MAIN_FS), depth: this.program(DEPTH_VS, DEPTH_FS), line: this.program(LINE_VS, LINE_FS),
    };
    this.ulocs = new Map();
    this.meshes = new Map();
    this.stats = { draws: 0, tris: 0 };

    this.shadowTex = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, this.shadowTex);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.DEPTH_COMPONENT24, SHADOW_SIZE, SHADOW_SIZE, 0, gl.DEPTH_COMPONENT, gl.UNSIGNED_INT, null);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.NEAREST);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.NEAREST);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
    this.shadowFbo = gl.createFramebuffer();
    gl.bindFramebuffer(gl.FRAMEBUFFER, this.shadowFbo);
    gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, this.shadowTex, 0);
    gl.drawBuffers([gl.NONE]); gl.readBuffer(gl.NONE);
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);

    this.lineVao = gl.createVertexArray();
    this.lineBuf = gl.createBuffer();
    gl.bindVertexArray(this.lineVao);
    gl.bindBuffer(gl.ARRAY_BUFFER, this.lineBuf);
    gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 24, 0);
    gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 3, gl.FLOAT, false, 24, 12);
    gl.bindVertexArray(null);
  }

  program(vs, fs) {
    const gl = this.gl, p = gl.createProgram();
    for (const [type, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
      const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s);
      if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error('Shader: ' + gl.getShaderInfoLog(s));
      gl.attachShader(p, s);
    }
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error('Link: ' + gl.getProgramInfoLog(p));
    return p;
  }

  u(prog, name) {
    let m = this.ulocs.get(prog);
    if (!m) this.ulocs.set(prog, m = new Map());
    if (!m.has(name)) m.set(name, this.gl.getUniformLocation(prog, name));
    return m.get(name);
  }

  mesh(name) {
    let m = this.meshes.get(name);
    if (m) return m;
    const gl = this.gl, g = MESHES[name](), vao = gl.createVertexArray();
    gl.bindVertexArray(vao);
    for (const [loc, data] of [[0, g.pos], [1, g.nrm]]) {
      gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
      gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(data), gl.STATIC_DRAW);
      gl.enableVertexAttribArray(loc); gl.vertexAttribPointer(loc, 3, gl.FLOAT, false, 0, 0);
    }
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer());
    gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint16Array(g.idx), gl.STATIC_DRAW);
    gl.bindVertexArray(null);
    this.meshes.set(name, m = { vao, count: g.idx.length });
    return m;
  }

  resize() {
    const dpr = Math.min(window.devicePixelRatio || 1, 2), c = this.canvas;
    const w = Math.max(1, Math.floor(c.clientWidth * dpr)), h = Math.max(1, Math.floor(c.clientHeight * dpr));
    if (c.width !== w || c.height !== h) { c.width = w; c.height = h; }
  }

  drawLines(data, vp, depthTest) {
    if (!data.length) return;
    const gl = this.gl;
    gl.useProgram(this.progs.line);
    gl.uniformMatrix4fv(this.u(this.progs.line, 'u_vp'), false, vp);
    gl.bindVertexArray(this.lineVao);
    gl.bindBuffer(gl.ARRAY_BUFFER, this.lineBuf);
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(data), gl.DYNAMIC_DRAW);
    depthTest ? gl.enable(gl.DEPTH_TEST) : gl.disable(gl.DEPTH_TEST);
    gl.drawArrays(gl.LINES, 0, data.length / 6);
    gl.bindVertexArray(null);
  }

  /** cam: {view, proj, pos}; extras: {depthLines, overlayLines, shadowCenter} */
  render(scene, cam, extras = {}) {
    const gl = this.gl;
    this.resize();
    const vp = M.mul(cam.proj, cam.view);

    const draws = [], points = [];
    let dir = null;
    for (const e of scene.all()) {
      if (!e.activeInHierarchy()) continue;
      const mr = e.get('MeshRenderer'), li = e.get('Light');
      if (mr) draws.push({ model: e.worldMatrix(), mr });
      if (li) {
        const w = e.worldMatrix(), col = hexToRgb(li.color).map((x) => x * li.intensity);
        if (li.kind === 'directional') { if (!dir) dir = { toLight: V.norm(V.mul(M.dir(w, [0, 0, -1]), -1)), col }; }
        else if (points.length < MAX_POINT) points.push({ pos: [w[12], w[13], w[14]], col, range: li.range });
      }
    }

    // --- passe de sombra ---
    let lightVP = M.identity(), hasShadow = false;
    if (dir && scene.settings.shadows) {
      hasShadow = true;
      const c = extras.shadowCenter || [0, 0, 0], R = 22;
      const up = Math.abs(dir.toLight[1]) > 0.99 ? [0, 0, 1] : [0, 1, 0];
      lightVP = M.mul(M.ortho(-R, R, -R, R, 1, 120), M.lookAt(V.add(c, V.mul(dir.toLight, 60)), c, up));
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.shadowFbo);
      gl.viewport(0, 0, SHADOW_SIZE, SHADOW_SIZE);
      gl.clear(gl.DEPTH_BUFFER_BIT);
      gl.enable(gl.DEPTH_TEST); gl.enable(gl.POLYGON_OFFSET_FILL); gl.polygonOffset(2, 4);
      gl.useProgram(this.progs.depth);
      gl.uniformMatrix4fv(this.u(this.progs.depth, 'u_lightVP'), false, lightVP);
      for (const d of draws) {
        if (!d.mr.castShadow || d.mr.unlit) continue;
        const m = this.mesh(d.mr.mesh);
        gl.uniformMatrix4fv(this.u(this.progs.depth, 'u_model'), false, d.model);
        gl.bindVertexArray(m.vao); gl.drawElements(gl.TRIANGLES, m.count, gl.UNSIGNED_SHORT, 0);
      }
      gl.disable(gl.POLYGON_OFFSET_FILL);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    }

    // --- passe principal ---
    gl.viewport(0, 0, this.canvas.width, this.canvas.height);
    const sky = hexToRgb(scene.settings.sky);
    gl.clearColor(sky[0], sky[1], sky[2], 1);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    gl.enable(gl.DEPTH_TEST);

    const P = this.progs.main, u = (n) => this.u(P, n);
    gl.useProgram(P);
    gl.uniformMatrix4fv(u('u_vp'), false, vp);
    gl.uniformMatrix4fv(u('u_lightVP'), false, lightVP);
    gl.uniform3fv(u('u_cam'), cam.pos);
    gl.uniform3fv(u('u_ambient'), hexToRgb(scene.settings.ambient));
    gl.uniform1i(u('u_hasDir'), dir ? 1 : 0);
    gl.uniform1i(u('u_hasShadow'), hasShadow ? 1 : 0);
    if (dir) { gl.uniform3fv(u('u_dirToLight'), dir.toLight); gl.uniform3fv(u('u_dirCol'), dir.col); }
    gl.uniform1i(u('u_nPoint'), points.length);
    if (points.length) {
      gl.uniform3fv(this.u(P, 'u_pPos[0]'), points.flatMap((p) => p.pos));
      gl.uniform3fv(this.u(P, 'u_pCol[0]'), points.flatMap((p) => p.col));
      gl.uniform1fv(this.u(P, 'u_pRange[0]'), points.map((p) => p.range));
    }
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.shadowTex);
    gl.uniform1i(u('u_shadow'), 0);

    this.stats.draws = 0; this.stats.tris = 0;
    for (const d of draws) {
      const m = this.mesh(d.mr.mesh);
      gl.uniformMatrix4fv(u('u_model'), false, d.model);
      gl.uniform3fv(u('u_color'), hexToRgb(d.mr.color));
      gl.uniform1f(u('u_shine'), d.mr.shininess);
      gl.uniform1i(u('u_unlit'), d.mr.unlit ? 1 : 0);
      gl.bindVertexArray(m.vao);
      gl.drawElements(gl.TRIANGLES, m.count, gl.UNSIGNED_SHORT, 0);
      this.stats.draws++; this.stats.tris += m.count / 3;
    }
    gl.bindVertexArray(null);

    // --- linhas ---
    if (extras.depthLines) this.drawLines(extras.depthLines.d, vp, true);
    if (extras.overlayLines) this.drawLines(extras.overlayLines.d, vp, false);
  }
}
