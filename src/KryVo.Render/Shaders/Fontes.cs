namespace KryVo.Render;

/// <summary>
/// Código GLSL. A cena é desenhada em luz LINEAR (HDR); o passe de pós-processo faz tonemap e converte para sRGB.
/// Por isso as cores (sRGB) são convertidas com pow(c, 2.2) ao entrar nos shaders de malha e sprite.
/// </summary>
static class Fontes
{
    public const int MaxPontuais = 8;

    public const string MainVS = """
        #version 330 core
        layout(location=0) in vec3 a_pos; layout(location=1) in vec3 a_nrm;
        uniform mat4 u_model, u_view, u_proj, u_lightVP;
        out vec3 v_world; out vec3 v_nrm; out vec4 v_shadow;
        void main(){
          vec4 w = u_model * vec4(a_pos,1.0);
          v_world = w.xyz;
          v_nrm = mat3(transpose(inverse(u_model))) * a_nrm;
          v_shadow = u_lightVP * w;
          gl_Position = u_proj * u_view * w;
        }
        """;

    public const string MainFS = """
        #version 330 core
        in vec3 v_world; in vec3 v_nrm; in vec4 v_shadow;
        uniform vec4 u_color; uniform float u_shine, u_emit; uniform bool u_unlit;
        uniform vec3 u_cam, u_ambient; uniform float u_fogDensity; uniform vec3 u_fogColor;
        uniform bool u_hasDir, u_hasShadow; uniform vec3 u_dirToLight, u_dirCol;
        uniform int u_nPoint; uniform vec3 u_pPos[8]; uniform vec3 u_pCol[8]; uniform float u_pRange[8];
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

        void main(){
          vec3 albedo = pow(u_color.rgb, vec3(2.2));
          vec3 lit = albedo;
          if (!u_unlit) {
            vec3 N = normalize(v_nrm), V = normalize(u_cam - v_world);
            lit = pow(u_ambient, vec3(2.2)) * (0.65 + 0.35 * N.y) * albedo;
            if (u_hasDir) {
              vec3 L = u_dirToLight; float ndl = max(dot(N,L),0.0);
              float sh = u_hasShadow ? shadowAt(ndl) : 1.0;
              float spec = pow(max(dot(N,normalize(L+V)),0.0), u_shine) * step(0.0, ndl);
              lit += (albedo * ndl + vec3(spec) * 0.35) * u_dirCol * sh;
            }
            for (int i=0; i<u_nPoint; i++) {
              vec3 d = u_pPos[i] - v_world; float dist = length(d); vec3 L = d / max(dist,1e-4);
              float att = clamp(1.0 - (dist*dist)/(u_pRange[i]*u_pRange[i]), 0.0, 1.0); att *= att;
              float ndl = max(dot(N,L),0.0);
              float spec = pow(max(dot(N,normalize(L+V)),0.0), u_shine) * step(0.0, ndl);
              lit += (albedo * ndl + vec3(spec) * 0.35) * u_pCol[i] * att;
            }
          }
          lit += albedo * u_emit;
          float f = clamp(1.0 - exp(-u_fogDensity * length(u_cam - v_world)), 0.0, 1.0);
          lit = mix(lit, pow(u_fogColor, vec3(2.2)), f);
          o = vec4(lit, u_color.a);
        }
        """;

    public const string DepthVS = """
        #version 330 core
        layout(location=0) in vec3 a_pos; uniform mat4 u_model, u_lightVP;
        void main(){ gl_Position = u_lightVP * u_model * vec4(a_pos,1.0); }
        """;
    public const string DepthFS = """
        #version 330 core
        void main(){}
        """;

    public const string LineVS = """
        #version 330 core
        layout(location=0) in vec3 a_pos; layout(location=1) in vec3 a_col;
        uniform mat4 u_view, u_proj; out vec3 v_col;
        void main(){ v_col = a_col; gl_Position = u_proj * u_view * vec4(a_pos,1.0); }
        """;
    public const string LineFS = """
        #version 330 core
        in vec3 v_col; out vec4 o; void main(){ o = vec4(v_col,1.0); }
        """;

    public const string SpriteVS = """
        #version 330 core
        layout(location=0) in vec3 a_pos; layout(location=2) in vec2 a_uv;
        uniform mat4 u_model, u_view, u_proj; out vec2 v_uv; out vec3 v_world;
        void main(){ v_uv = a_uv; vec4 w = u_model * vec4(a_pos,1.0); v_world = w.xyz; gl_Position = u_proj * u_view * w; }
        """;

    // Sprites iluminados: ambiente + sol + luzes pontuais (normal fixa virada para a câmera: +Z).
    public const string SpriteFS = """
        #version 330 core
        in vec2 v_uv; in vec3 v_world;
        uniform sampler2D u_tex; uniform vec4 u_color; uniform float u_emit; uniform bool u_lit;
        uniform vec3 u_ambient; uniform bool u_hasDir; uniform vec3 u_dirToLight, u_dirCol;
        uniform int u_nPoint; uniform vec3 u_pPos[8]; uniform vec3 u_pCol[8]; uniform float u_pRange[8];
        out vec4 o;
        void main(){
          vec4 t = texture(u_tex, v_uv) * u_color;
          if (t.a < 0.01) discard;
          vec3 albedo = pow(t.rgb, vec3(2.2));
          vec3 lit = albedo;
          if (u_lit) {
            const vec3 N = vec3(0.0, 0.0, 1.0);
            vec3 l = pow(u_ambient, vec3(2.2));
            if (u_hasDir) l += u_dirCol * (0.55 + 0.45 * max(dot(N, u_dirToLight), 0.0));
            for (int i=0; i<u_nPoint; i++) {
              vec3 d = u_pPos[i] - v_world; float dist = length(d);
              float att = clamp(1.0 - (dist*dist)/(u_pRange[i]*u_pRange[i]), 0.0, 1.0); att *= att;
              l += u_pCol[i] * att * (0.6 + 0.4 * max(dot(N, d / max(dist,1e-4)), 0.0));
            }
            lit = albedo * l;
          }
          lit += albedo * u_emit;
          o = vec4(lit, t.a);
        }
        """;

    // ---------------- pós-processamento ----------------
    public const string TelaCheiaVS = """
        #version 330 core
        out vec2 v_uv;
        void main(){ vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); v_uv = p; gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0); }
        """;

    public const string BrilhoFS = """
        #version 330 core
        in vec2 v_uv; uniform sampler2D u_tex; uniform float u_limiar; out vec4 o;
        void main(){
          vec3 c = texture(u_tex, v_uv).rgb;
          float br = max(max(c.r, c.g), c.b);
          o = vec4(c * (max(br - u_limiar, 0.0) / max(br, 1e-4)), 1.0);
        }
        """;

    public const string BlurFS = """
        #version 330 core
        in vec2 v_uv; uniform sampler2D u_tex; uniform vec2 u_dir; out vec4 o;
        const float w[5] = float[](0.227027, 0.1945946, 0.1216216, 0.054054, 0.016216);
        void main(){
          vec3 r = texture(u_tex, v_uv).rgb * w[0];
          for (int i = 1; i < 5; i++) { r += texture(u_tex, v_uv + u_dir * i).rgb * w[i]; r += texture(u_tex, v_uv - u_dir * i).rgb * w[i]; }
          o = vec4(r, 1.0);
        }
        """;

    public const string CompostoFS = """
        #version 330 core
        in vec2 v_uv; uniform sampler2D u_cena, u_bloom;
        uniform bool u_pos, u_tonemap; uniform float u_exposicao, u_bloomInt, u_vinheta, u_sat, u_contraste;
        out vec4 o;
        vec3 aces(vec3 x){ return clamp((x*(2.51*x+0.03))/(x*(2.43*x+0.59)+0.14), 0.0, 1.0); }
        void main(){
          vec3 c = texture(u_cena, v_uv).rgb;
          if (u_pos) {
            c += texture(u_bloom, v_uv).rgb * u_bloomInt;
            c *= u_exposicao;
            c = u_tonemap ? aces(c) : clamp(c, 0.0, 1.0);
            c = pow(c, vec3(1.0 / 2.2));
            float l = dot(c, vec3(0.299, 0.587, 0.114));
            c = mix(vec3(l), c, u_sat);
            c = (c - 0.5) * u_contraste + 0.5;
            c *= 1.0 - u_vinheta * smoothstep(0.25, 0.85, length(v_uv - 0.5) * 1.2);
          } else {
            c = pow(clamp(c, 0.0, 1.0), vec3(1.0 / 2.2));
          }
          o = vec4(clamp(c, 0.0, 1.0), 1.0);
        }
        """;
}
