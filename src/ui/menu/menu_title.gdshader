shader_type canvas_item;

varying vec2 glyph_position;

float fleck(vec2 cell) {
  vec3 p = fract(vec3(cell.xyx) * 0.1031);
  p += dot(p, p.yzx + 33.33);
  return fract((p.x + p.y) * p.z);
}

void vertex() {
  glyph_position = VERTEX;
}

void fragment() {
  vec2 p = glyph_position;
  float fine = fleck(floor(p * 1.4));
  float pits = step(0.86, fleck(floor(p * vec2(0.75, 0.59))));
  float scratches = step(0.978, fleck(floor(p * vec2(1.6, 0.09))));
  float cut = clamp(pits * (0.32 + fine * 0.50) + scratches * 0.48, 0.0, 0.93);
  COLOR.rgb *= mix(0.93, 1.0, fine);
  COLOR.a *= 1.0 - cut * 0.22;
}
