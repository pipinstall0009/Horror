shader_type canvas_item;

uniform sampler2D shot : source_color, filter_linear_mipmap, repeat_disable;
uniform float shot_position = 0.0;
uniform float shot_intensity = 0.0;
uniform float motion = 1.0;

float grain(vec2 pixel) {
  vec3 p = fract(pixel.xyx * 0.1031);
  p += dot(p, p.yzx + 33.33);
  return fract((p.x + p.y) * p.z);
}

void fragment() {
  vec2 size = vec2(textureSize(shot, 0));
  float image_aspect = size.x / max(size.y, 1.0);
  float display_aspect = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
  vec2 fit = min(vec2(display_aspect / image_aspect, image_aspect / display_aspect), vec2(1.0));
  float move = (1.0 - pow(1.0 - shot_position, 2.0)) * motion;
  vec2 uv = (UV - 0.5) * fit * (1.0 - move * 0.07) + 0.5 + vec2(0.019, -0.003) * move;
  vec3 scene = texture(shot, uv).rgb;
  float left = smoothstep(0.02, 0.75, UV.x);
  float vignette = 1.0 - smoothstep(0.33, 0.85, length((UV - 0.5) * vec2(1.06, 1.0)));
  float mattes = smoothstep(0.018, 0.087, min(UV.y, 1.0 - UV.y));
  float warm = smoothstep(0.015, 0.19, scene.r - scene.b);
  vec3 grade = mix(vec3(0.74, 0.88, 0.94), vec3(1.09, 0.90, 0.72), warm);
  scene = pow(max(scene, vec3(0.0)), vec3(1.27)) * grade;
  scene *= mix(0.31, 1.0, left) * mix(0.49, 1.0, vignette) * mattes;
  float noise = (grain(floor(FRAGCOORD.xy)) - 0.5) * 0.014;
  COLOR = vec4(vec3(0.009, 0.012, 0.015) + max(scene + noise, vec3(0.0)) * shot_intensity, 1.0);
}
