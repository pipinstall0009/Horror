shader_type canvas_item;

uniform float time = 0.0;
uniform float grain = 0.06;
uniform float vignette = 0.55;
uniform float ca = 0.0016;
uniform float dim = 0.0;
uniform float motion = 1.0;
uniform float exposure = 1.0;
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

float dust(vec2 uv) {
  vec2 grid = uv * vec2(30.0, 17.0);
  grid += vec2(-time * 0.48, time * 0.28);
  vec2 cell = floor(grid);
  float seed = hash(cell);
  vec2 center = mix(vec2(0.17), vec2(0.83), vec2(seed, hash(cell + 17.3)));
  float mote = 1.0 - smoothstep(0.008, 0.045, length(fract(grid) - center));
  return mote * smoothstep(0.58, 0.98, seed);
}

float halo(vec2 position, vec2 center, vec2 radius) {
  vec2 p = (position - center) / radius;
  return 1.0 - smoothstep(0.0, 1.0, dot(p, p));
}

vec3 corridor_light(vec2 uv) {
  float breathing = mix(0.8, 0.75 + 0.25 * sin(time * 1.17), motion);
  float sweep = sin(time * 0.49) * motion;
  float amber = halo(uv, vec2(0.794, 0.56), vec2(0.092, 0.29));
  float reflection = halo(uv, vec2(0.796, 0.82), vec2(0.045, 0.21));
  float beacon = halo(uv, vec2(0.675, 0.378), vec2(0.047, 0.059));
  float overhead = halo(uv, vec2(0.824, 0.12), vec2(0.115, 0.24));
  float steam = halo(uv, vec2(0.67 + 0.046 * sweep, 0.655 - sweep * 0.024), vec2(0.17, 0.13));
  steam *= 0.45 + 0.55 * sin(uv.x * 32.0 + uv.y * 22.0 + sweep) * sin(uv.x * 23.0 - uv.y * 26.0 + sweep);
  float alarm = pow(max(0.0, sin(time * 1.46 - 0.4)), 4.0);
  return vec3(1.0, 0.37, 0.12) * (amber + reflection * 0.55) * breathing * 0.095
    + vec3(0.86, 0.045, 0.015) * beacon * mix(0.10, 0.055 + alarm * 0.22, motion)
    + vec3(0.17, 0.57, 0.72) * overhead * 0.12
    + vec3(0.34, 0.50, 0.56) * steam * 0.14;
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
    screen = (uv - 0.5) * cover * mix(1.0, 0.974, motion) + 0.5 + shift;
    vec2 anchor = (vec2(0.79, 0.56) - 0.5) * cover + 0.5;
    screen = anchor + (screen - anchor) / camera_zoom;
  }

  float sidelight = smoothstep(0.14, 0.77, uv.x);
  float lod = pause_view ? mix(2.4, 0.8, sidelight) : 0.0;
  vec3 col = cinematic ? texture(art_texture, screen).rgb : textureLod(screen_tex, screen, lod).rgb;
  float aberration = cinematic && !camera_feed ? ca * 0.50 : ca;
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
  float floor_shade = smoothstep(0.68, 1.0, uv.y) * 0.38;
  float shadow = pause_view ? mix(0.9, 0.38, sidelight) : mix(0.43, 0.015, sidelight);
  if (camera_feed) {
    shadow *= 0.18;
  }
  vec3 ink = vec3(0.024, 0.036, 0.047);
  col = mix(col, ink, 1.0 - (1.0 - shadow) * (1.0 - floor_shade));
  col = mix(col, ink, dim);
  if (cinematic) {
    col += corridor_light(screen);
    if (motion > 0.0) {
      float torch = halo(uv, 0.5 + cursor * 0.5, vec2(0.19, 0.24));
      col += dust(uv) * mix(vec3(0.13, 0.20, 0.23), vec3(0.29, 0.19, 0.10), sidelight);
      col += vec3(0.016, 0.029, 0.035) * torch * smoothstep(0.05, 0.5, uv.x);
    }

    if (camera_feed) {
      float scan = step(0.75, fract(FRAGCOORD.y * 0.24));
      col = mix(col, vec3(dot(col, vec3(0.21, 0.72, 0.07))), 0.17);
      col *= 1.0 - scan * 0.15;
    }
  }

  float noise = hash(floor(FRAGCOORD.xy) + floor(time * 16.0) * 23.1);
  col += (noise - 0.5) * grain * motion * 0.26;
  COLOR = vec4(max(col, vec3(0.0)), 1.0);
}
