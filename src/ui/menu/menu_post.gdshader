shader_type canvas_item;

uniform float time = 0.0;
uniform float grain = 0.06;
uniform float vignette = 0.55;
uniform float ca = 0.0016;
uniform float scanline = 0.05;
uniform float dim = 0.0;
uniform float motion = 1.0;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;

float hash(vec2 p) {
  return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void fragment() {
  vec2 uv = SCREEN_UV;
  vec2 dir = uv - 0.5;
  float amt = ca * motion;
  float r = texture(screen_tex, uv + dir * amt).r;
  float g = texture(screen_tex, uv).g;
  float b = texture(screen_tex, uv - dir * amt).b;
  vec3 col = vec3(r, g, b);
  float n = hash(uv * vec2(1920.0, 1080.0) + fract(time) * 100.0);
  col += (n - 0.5) * grain * motion;
  float v = smoothstep(0.95, 0.25, length(dir) * (1.0 + vignette));
  col *= mix(1.0, v, vignette);
  col *= 1.0 - scanline * motion * (0.5 + 0.5 * sin(uv.y * 900.0 + time * 8.0));
  col = mix(col, vec3(0.02, 0.03, 0.035), dim);
  COLOR = vec4(col, 1.0);
}