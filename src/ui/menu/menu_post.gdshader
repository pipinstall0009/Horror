shader_type canvas_item;

uniform float time = 0.0;
uniform float grain = 0.06;
uniform float vignette = 0.55;
uniform float ca = 0.0016;
uniform float dim = 0.0;
uniform float motion = 1.0;
uniform float exposure = 1.0;
uniform bool late_evening = false;
uniform bool cinematic = false;
uniform bool pause_view = false;
uniform bool camera_feed = false;
uniform float camera_zoom = 1.0;
uniform vec2 cursor = vec2(0.0);
uniform vec3 tint = vec3(1.0);
uniform sampler2D art_texture : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;

float hash(vec2 p) {
  return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float window_glow(vec2 uv) {
  vec2 offset = (uv - vec2(0.866, 0.507)) / vec2(0.15, 0.22);
  return exp(-3.6 * dot(offset, offset));
}

void fragment() {
  vec2 uv = SCREEN_UV;
  vec2 screen = uv;
  if (cinematic) {
    vec2 artwork_size = vec2(textureSize(art_texture, 0));
    float art_aspect = artwork_size.x / artwork_size.y;
    float screen_aspect = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
    vec2 cover = min(vec2(screen_aspect / art_aspect, art_aspect / screen_aspect), vec2(1.0));
    vec2 shift = cursor * vec2(0.009, 0.007) * motion;
    screen = (uv - 0.5) * cover * 0.974 + 0.5 + shift;
    vec2 anchor = (vec2(0.75, 0.53) - 0.5) * cover + 0.5;
    screen = anchor + (screen - anchor) / camera_zoom;
  }

  float sidelight = smoothstep(0.14, 0.77, uv.x);
  float lod = pause_view ? mix(2.4, 0.8, sidelight) : 0.0;
  vec3 col = cinematic ? texture(art_texture, screen).rgb : textureLod(screen_tex, screen, lod).rgb;
  float aberration = ca * 0.35;
  vec2 shift = (screen - 0.5) * aberration * motion;
  if (ca * motion > 0.0) {
    if (cinematic) {
      col.r = texture(art_texture, screen + shift).r;
      col.b = texture(art_texture, screen - shift).b;
    } else {
      col.r = textureLod(screen_tex, screen + shift, lod).r;
      col.b = textureLod(screen_tex, screen - shift, lod).b;
    }
  }

  float edge = 1.0 - smoothstep(0.22, 0.8, length((uv - 0.5) * vec2(1.12, 0.92)));
  col *= mix(1.0, edge, vignette * 0.56);
  col *= tint * exposure;
  float floor_shade = smoothstep(0.68, 1.0, uv.y) * 0.56;
  float shadow = pause_view ? mix(0.9, 0.38, sidelight) : mix(0.57, 0.0, sidelight);
  if (camera_feed) {
    shadow *= 0.18;
  }
  vec3 ink = vec3(0.026, 0.029, 0.022);
  col = mix(col, ink, 1.0 - (1.0 - shadow) * (1.0 - floor_shade));
  col = mix(col, ink, dim);
  if (cinematic) {
    // Keep the warm kitchen as a landmark when the sky darkens.
    float warmth = smoothstep(0.02, 0.24, col.r - col.b);
    float evening = late_evening ? 1.0 : 0.0;
    col *= mix(vec3(1.0), vec3(0.67, 0.76, 0.94), evening * (1.0 - warmth));
    float cloud = sin(screen.x * 9.0 + screen.y * 13.0 + time * 0.14);
    col *= 1.0 + cloud * motion * 0.055 * (1.0 - smoothstep(0.02, 0.29, screen.y));
    float light = window_glow(screen) * (0.018 + sin(time * 0.82) * motion * 0.006);
    col += vec3(1.0, 0.65, 0.31) * light;
  }

  float noise = hash(floor(FRAGCOORD.xy) + floor(time * 16.0) * 23.1);
  col += (noise - 0.5) * grain * motion * 0.26;
  COLOR = vec4(max(col, vec3(0.0)), 1.0);
}
