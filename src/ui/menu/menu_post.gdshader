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

void fragment() {
  vec2 uv = SCREEN_UV;
  vec2 screen = uv;
  if (cinematic) {
    vec2 artwork_size = vec2(textureSize(art_texture, 0));
    float art_aspect = artwork_size.x / artwork_size.y;
    float screen_aspect = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
    vec2 cover = min(vec2(screen_aspect / art_aspect, art_aspect / screen_aspect), vec2(1.0));
    screen = (uv - 0.5) * cover * mix(1.0, 0.976, motion) + 0.5 + cursor * vec2(0.008, 0.006);
  }

  float sidelight = smoothstep(0.14, 0.77, uv.x);
  float lod = pause_view ? mix(2.4, 0.8, sidelight) : 0.0;
  vec3 col = cinematic ? texture(art_texture, screen).rgb : textureLod(screen_tex, screen, lod).rgb;
  vec2 shift = (screen - 0.5) * ca * motion;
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
  float shadow = pause_view ? mix(0.9, 0.38, sidelight) : mix(0.56, 0.04, sidelight);
  vec3 ink = vec3(0.024, 0.036, 0.047);
  col = mix(col, ink, 1.0 - (1.0 - shadow) * (1.0 - floor_shade));
  col = mix(col, ink, dim);
  if (cinematic && motion > 0.0) {
    col += dust(uv) * vec3(0.26, 0.19, 0.11) * sidelight;
  }

  float noise = hash(floor(FRAGCOORD.xy) + floor(time * 16.0) * 23.1);
  col += (noise - 0.5) * grain * motion * 0.26;
  COLOR = vec4(max(col, vec3(0.0)), 1.0);
}
