// Draws the liquid: balls around the drops show where to look, a search along each line of sight finds the smooth surface, then it is shaded like jelly.
Shader "Hidden/CumpassFluid" { Properties { _MainTex("", 2D) = "" {} }
 CGINCLUDE
 #include "UnityCG.cginc"
 struct P { float3 x; float rho; float3 v; float on; float3 c0, c1, c2; float3 bd, bo; };
 StructuredBuffer<P> _P; float4x4 _View, _Proj, _InvView, _LV; float _R, _Pad; float4 _Tan;   // _Tan.xy = tan of half the view angle, .zw = pixel size
 struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 c:TEXCOORD1; float r:TEXCOORD2; };
 static const float2 Q[6] = {float2(-1,-1),float2(1,-1),float2(1,1),float2(-1,-1),float2(1,1),float2(-1,1)};
 float _Ortho, _Ahead, _Cell;
 float3 now(P p) { float3 go = p.v*_Ahead; return p.x+go*min(1,1.5*_Cell/max(length(go),1e-6)); }   // as in Splat
 struct Tap { float3 at; float speed; float3 dir; float radius; float3 vel; float g, tau, stick, drag, breakup; }; StructuredBuffer<Tap> _Taps;
 bool hidden(P p) { if (p.on < .5 || p.rho < 0) return true; Tap t = _Taps[(int)(p.on-.5)]; float3 q = now(p)-t.at-t.vel*_Ahead; float back = -dot(q,t.dir); float3 side = q+t.dir*back; return t.speed > 0 && back > 3.5*_Cell*.5 && dot(side,side) < t.radius*t.radius*1.7; }   // still on its way into view
 v2f ball(uint v:SV_VertexID, uint i:SV_InstanceID) { v2f o; o.uv = Q[v]; o.c = mul(_View, float4(now(_P[i]),1)).xyz; o.r = _R+_Pad*(_Ortho > .5 ? 1 : -o.c.z); float3 e = o.c+float3(o.uv*o.r*1.05,0);   // _Pad widens balls by a few dots when they are drawn small
  o.uv *= 1.05; o.pos = hidden(_P[i]) ? float4(0,0,-1,1) : mul(_Proj, float4(e,1)); return o; }
 float4 depth(v2f i):SV_Target { float r = dot(i.uv,i.uv); clip(1-r); return -(i.c.z+sqrt(1-r)*i.r); }
 float4 far(v2f i):SV_Target { float r = dot(i.uv,i.uv); clip(1-r); return -(i.c.z-sqrt(1-r)*i.r); }
 float4 thick(v2f i):SV_Target { float r = dot(i.uv,i.uv); clip(1-r); return sqrt(1-r)*_R*2; }
 struct f2 { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 // Splash: every fleck is drawn as long as it flies in about 5 thousandths of a second. Thinner than a dot of the screen it gets fainter instead.
 struct Fleck { float3 x; float left; float3 v; float tap; }; StructuredBuffer<Fleck> _Flecks;
 struct f3 { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float light:TEXCOORD1; float tap:TEXCOORD2; };
 f3 fleck(uint v:SV_VertexID, uint i:SV_InstanceID) { f3 o; Fleck f = _Flecks[i]; float luck = frac(f.tap)/.98; o.uv = Q[v]; o.tap = floor(f.tap); float3 x = f.x+f.v*_Ahead, a = mul(_View,float4(x-f.v*lerp(.0012,.0038,luck),1)).xyz, b = mul(_View,float4(x+f.v*lerp(.0012,.0038,luck),1)).xyz, m = (a+b)*.5;
  float dot1 = (_Ortho > .5 ? 1 : max(-m.z,.01))*_Tan.y*2*_Tan.w, real = .0006+.0011*luck*luck, wide = max(real,dot1*.75); float2 along = b.xy-a.xy; float l = length(along); along = l > 1e-6 ? along/l : float2(0,1);
  float3 p = m; p.xy += along*(l*.5+wide)*o.uv.y+float2(-along.y,along.x)*wide*o.uv.x; p.z += (b.z-a.z)*.5*o.uv.y; o.light = min(1,real/wide*1.3)*saturate(f.left*12)*(.35+.65*frac(luck*7.3)); o.pos = f.left <= 0 || -m.z < .02 && _Ortho < .5 ? float4(0,0,-1,1) : mul(UNITY_MATRIX_P,float4(p,1)); return o; }
 StructuredBuffer<int> _Edge; float2 _Around;   // see Edges in the compute shader; _Around = room left around the liquid
 float2 part(float2 q) { float2 a = float2(_Edge[0],_Edge[1])/4096-_Around, b = float2(_Edge[2],_Edge[3])/4096+_Around; return _Edge[2] <= _Edge[0] ? 0 : saturate(lerp(a,b,q)); }
 // Covers the liquid on the screen of the camera itself. Going through its own matrix keeps the picture upright whatever it draws into.
 f2 place(float2 u) { f2 o; float z = _ProjectionParams.y*2; o.uv = u; o.pos = mul(UNITY_MATRIX_P, float4((u*2-1)*_Tan.xy*(_Ortho > .5 ? 1 : z), -z, 1)); return o; }
 f2 screen(uint v:SV_VertexID) { return place(part(Q[v]*.5+.5)); }
 f2 everywhere(uint v:SV_VertexID) { return place(Q[v]*.5+.5); }
 sampler2D _MainTex, _Fluid, _Thick, _Scene, _LightD; sampler2D_float _CameraDepthTexture; float _Linear; float4 _SunCol;
 // The look of the liquid at the place that is being drawn, set by look().
 static float4 _Tint, _Surf; static float3 _Deep; static float _Clear, _Glow, _Shade;   // _Surf = highlight strength, highlight sharpness, reflection, bending of the view behind
 float2 _Step; float3 _Sun; float4 _LB; float _Wide;
 float reach(float z) { return _Wide/((_Ortho > .5 ? 1 : z)*_Tan.y*2*_Tan.w); }   // the same width on the liquid at any distance, in dots
 float4 soft(f2 i):SV_Target { float z = tex2D(_Fluid,i.uv).r, px = z > 50 ? 2.5 : clamp(reach(z)*.14, 1, 14), s = 0, w = 0, sn, cs; px *= _Step.x; sincos(_Step.y, sn, cs); for (int a = -4; a <= 4; a++) for (int b = -4; b <= 4; b++) { float g = exp(-(a*a+b*b)/8.0); float2 t = float2(a*cs-b*sn, a*sn+b*cs); s += tex2Dlod(_MainTex,float4(i.uv+t*px*_Tan.zw,0,0)).r*g; w += g; } return s/w; }
 float3 eye(float2 uv, float z) { return float3((uv*2-1)*_Tan.xy*(_Ortho > .5 ? 1 : z), -z); }
 float metres(float r) { if (_Ortho < .5) return LinearEyeDepth(r); 
 #if defined(UNITY_REVERSED_Z)
  r = 1-r;
 #endif
  return lerp(_ProjectionParams.y,_ProjectionParams.z,r); }
 float sceneD(float2 uv) { return metres(tex2Dlod(_CameraDepthTexture,float4(uv,0,0)).r); }
 float4 keep(f2 i):SV_Target { return tex2Dlod(_CameraDepthTexture,float4(i.uv,0,0)).r; }
 // The scene without the liquid. _CameraDepthTexture already has the liquid in it when the colours are drawn.
 sampler2D_float _Behind; float behind(float2 uv) { return metres(tex2Dlod(_Behind,float4(uv,0,0)).r); }
 float hard(float z) { float4 c = mul(_Proj,float4(0,0,-z,1)); return c.z/c.w; }
 float3 col(float2 uv) { float3 c = tex2Dlod(_Scene,float4(uv,0,0)).rgb; return _Linear > .5 ? LinearToGammaSpace(c) : c; }
 float3 sky(float3 d) { float3 c = lerp(float3(.16,.17,.19), float3(.62,.67,.74), smoothstep(-.2,1,d.y)); float3 s = normalize(float3(-.5,.75,-.45)); float2 a = float2(dot(d,normalize(cross(s,float3(0,1,0)))), d.y-s.y); c += 2.6*smoothstep(.30,.22,abs(a.x))*smoothstep(.22,.15,abs(a.y))*step(0,dot(d,s)); return c; }
 // The shadow sets in slowly with the depth: a puddle is just about deep enough for one, and a sharp start would show the rows of drops as stripes on the floor below it.
 // Seen from the light the picture is coarse, but its dots are weighed by how near they are, so no squares show from close by.
 float _Dots;
 float shadow(float3 w) { float3 l = mul(_LV,float4(w,1)).xyz; float2 u = l.xy/_LB.x*.5+.5; float2 g = u*_Dots-.5, c = floor(g), f = g-c; float s = 0, all = 0; for (int a = -2; a <= 3; a++) for (int b = -2; b <= 3; b++) { float2 d = (float2(a,b)-f)/3; d = saturate(1-d*d); d *= d; float k = d.x*d.y; all += k; float t = saturate((-l.z-_R*2-tex2Dlod(_LightD,float4((c+float2(a,b)+.5)/_Dots,0,0)).r)/(_R*2)); s += k*t*t*(3-2*t); } return 1-s/all; }
 // With the surface worked out at half size, a dot just outside takes the distance of its nearest neighbour, so the outline stays soft.
 float _Half; float Z(float2 uv) { float z = tex2Dlod(_Fluid,float4(uv,0,0)).r; [branch] if (_Half > .5 && z > 50) for (int k = 0; k < 4; k++) z = min(z, tex2Dlod(_Fluid,float4(uv+(float2(k&1,k>>1)*2-1)*_Tan.zw,0,0)).r); return z; }
 // ---- the surface ----
 // The liquid is a cloud of fullness in a 3D grid. Its surface is where the fullness crosses LEVEL. Looking it up with a cubic curve hides the cells.
 #define LEVEL .4
 sampler3D _Field; float3 _FieldAt, _FieldN; StructuredBuffer<uint> _Map;
 // Fullness at a place given in cells. Stored in bricks, see Field in the compute shader. -1 = no liquid anywhere near.
 // x = the shape, y = the same evened out, which gives calm light.
 float2 brick(float3 g) { int3 c = (int3)floor(g), n = (int3)_FieldN; if (any(c < 0) || any(c >= n)) return -1; int3 b = c>>2; n >>= 2; uint s = _Map[b.x+n.x*(b.y+n.y*b.z)]; if (s == 0) return -1; return tex3Dlod(_Field,float4((float3(s%64,(s/64)%64,s/4096)*5+g-(float3)(b*4)+.5)/float3(320,320,60),0)).rg; }
 sampler2D _Far;
 float2 both(float3 w) {
  float3 g = (w-_FieldAt)/_Cell, i = floor(g), f = g-i, f2 = f*f, f3 = f2*f, w0 = (1-f)*(1-f)*(1-f)/6, w1 = (4-6*f2+3*f3)/6, w3 = f3/6, s1 = w3+(1+3*f+3*f2-3*f3)/6, s0 = w0+w1; float3 a = i-1+w1/s0, b = i+1+w3/s1;
  #define T(x,y,z) max(brick(float3(x,y,z)),0)
  return lerp(lerp(lerp(T(b.x,b.y,b.z),T(a.x,b.y,b.z),s0.x),lerp(T(b.x,a.y,b.z),T(a.x,a.y,b.z),s0.x),s0.y), lerp(lerp(T(b.x,b.y,a.z),T(a.x,b.y,a.z),s0.x),lerp(T(b.x,a.y,a.z),T(a.x,a.y,a.z),s0.x),s0.y), s0.z); }
 float full3(float3 w) { return both(w).x; }
 float calm(float3 w) { return both(w).y; }
 float rough(float3 w) { return brick((w-_FieldAt)/_Cell).x; }   // quick look, good enough to skip empty space
 float3 slope(float3 w, float h) { return float3(calm(w+float3(h,0,0))-calm(w-float3(h,0,0)), calm(w+float3(0,h,0))-calm(w-float3(0,h,0)), calm(w+float3(0,0,h))-calm(w-float3(0,0,h)))/(2*h); }
 float3 at(float2 uv, float z) { return mul(_InvView,float4(eye(uv,z),1)).xyz; }
 f2 whole(uint v:SV_VertexID) { f2 o; o.uv = Q[v]*.5+.5; o.pos = float4(Q[v].x,-Q[v].y,0,1); return o; }
 f2 window(uint v:SV_VertexID) { f2 o; o.uv = part(Q[v]*.5+.5); o.pos = float4(o.uv.x*2-1,1-o.uv.y*2,0,1); return o; }
 struct surface { float z:SV_Target0; float4 n:SV_Target1; };   // distance (100 = nothing) and direction, with the covered share of the pixel in w
 surface march(f2 i) {
  surface o; o.z = 100; o.n = 0; float z = tex2D(_MainTex,i.uv).r-_Cell, end = tex2D(_Far,i.uv).r+_Cell; if (z > 50) return o;
  float k = 1/length(eye(i.uv,2)-eye(i.uv,1)), old = z, best = 0, bestZ = z; bool hit = false;   // k = depth gained per metre along the line of sight
  [loop] for (int n = 0; n < 160 && z < end; n++) { float3 w = at(i.uv,z); float f = rough(w); if (f < .08) { old = z; z += k*_Cell*(f < 0 ? 4 : 1); continue; } f = full3(w); if (f > LEVEL) { hit = true; break; } if (f > best) { best = f; bestZ = z; } old = z; z += k*_Cell*clamp((LEVEL-f)*2,.3,.8); }
  if (hit) { float a = old, b = z, fb = full3(at(i.uv,b)), fa = full3(at(i.uv,a)); [loop] for (int m = 0; m < 3; m++) { float c = lerp(a,b,clamp((LEVEL-fa)/max(fb-fa,1e-5),.05,.95)), f = full3(at(i.uv,c)); if (f > LEVEL) { b = c; fb = f; } else { a = c; fa = f; } } z = lerp(a,b,saturate((LEVEL-fa)/max(fb-fa,1e-5))); } else { if (best < LEVEL*.5) return o; z = bestZ; }
  float3 g = slope(at(i.uv,z),_Cell*.8); float l = max(length(g),1e-4), cover = 1;
  if (!hit) { float dot1 = (_Ortho > .5 ? 1 : z)*_Tan.y*2*_Tan.w; cover = saturate(1+(best-LEVEL)/(l*dot1)); if (cover <= .02) return o; }   // the line just misses: part of the pixel is still liquid
  o.z = z; o.n = float4(normalize(mul((float3x3)_View,-g/l)),cover); return o; }
 sampler2D _Normal; float3 facing(float2 uv, float z) { float4 s = 0; s = tex2Dlod(_Normal,float4(uv,0,0)); float3 n = s.w > 1e-4 ? normalize(s.xyz) : float3(0,0,1); n.z = max(n.z,.05); return normalize(n); }
 float rim(float2 uv) { return tex2D(_Normal,uv).w; }
 float onlyDepth(f2 i):SV_Depth { float z = Z(i.uv); if (z > 50 || rim(i.uv) < .4) discard; return hard(z); }
 // ---- looks ----
 // Every tap has its own look. Where liquids of several taps meet, the looks are mixed by their shares. _Tint colours the thin parts of clear jelly, _Deep the thick ones.
 float4 _KTint[8], _KDeep[8], _KSurf[8], _KMore[8]; float _Mixed, _Only, _Rays; sampler3D _ShareA, _ShareB;
 bool shares(float3 w, out float s[8]) {
  float4 a = 0, b = 0; float3 g = (w-_FieldAt)/_Cell; int3 c = (int3)floor(g), n = (int3)_FieldN;
  if (all(c >= 0) && all(c < n)) { int3 k = c>>2; n >>= 2; uint p = _Map[k.x+n.x*(k.y+n.y*k.z)]; if (p) { float4 u = float4((float3(p%64,(p/64)%64,p/4096)*5+g-(float3)(k*4)+.5)/float3(320,320,60),0); a = tex3Dlod(_ShareA,u); b = tex3Dlod(_ShareB,u); } }
  float sum = dot(a+b,1), d = 1/max(sum,1e-4); s[0] = a.x*d; s[1] = a.y*d; s[2] = a.z*d; s[3] = a.w*d; s[4] = b.x*d; s[5] = b.y*d; s[6] = b.z*d; s[7] = b.w*d; return sum > .02; }
 void look(float3 w) {
  int o = (int)_Only; float4 t = _KTint[o], d = _KDeep[o], u = _KSurf[o], m = _KMore[o]; float s[8];
  [branch] if (_Mixed > .5) { if (shares(w,s)) { t = d = u = m = 0; for (int i = 0; i < 8; i++) { t += _KTint[i]*s[i]; d += _KDeep[i]*s[i]; u += _KSurf[i]*s[i]; m += _KMore[i]*s[i]; } } }
  _Tint = t; _Deep = d.rgb; _Clear = d.w; _Surf = u; _Glow = m.x; _Shade = m.y; }
 // ---- clear jelly ----
 float3 onScreen(float3 w) { float3 e = mul(_View,float4(w,1)).xyz; return float3(e.xy/(_Tan.xy*(_Ortho > .5 ? 1 : max(-e.z,1e-3)))*.5+.5, -e.z); }   // place on the screen, distance
 // What a ray sees after it has left the liquid. Only things on the screen can be found, a made-up studio light fills in the rest.
 float3 seen(float3 w, float3 d, float3 plain) {   // plain = the scene straight behind, keeps the brightness right where nothing is found
  float s = .004, last = 0; float3 u = onScreen(w+d*_Cell*12);
  // Some studio floors and items leave no depth, so a ray can miss what is plainly there. Then the picture a short way along the ray is used.
  float3 guess = lerp(all(abs(u.xy-.5) < .5) ? col(u.xy) : plain, sky(d), .12);
  [loop] for (int n = 0; n < 26; n++) { u = onScreen(w+d*s); if (any(abs(u.xy-.5) > .5) || u.z <= 0) return guess; float b = behind(u.xy); if (u.z > b && u.z-b < (s-last)*1.5+.03) { [loop] for (int m = 0; m < 6; m++) { float h = (last+s)*.5; u = onScreen(w+d*h); if (u.z > behind(u.xy)) s = h; else last = h; } return col(onScreen(w+d*s).xy); } last = s; s = s*1.28+.004; }
  return guess; }
 // Follows the view through the liquid: bent on the way in, bounced or bent again at the far side.
 static float3 _End;   // where the last ray left the liquid
 float3 through(float3 w, float3 d, float3 N, float z0, float3 plain, out float len, out float3 glint) {
  float ior = 1+.18*_Surf.w, st = _Cell*.7; float3 t = refract(d,N,1/ior); len = 0; glint = 0; w -= N*_Cell*.4;
  [loop] for (int b = 0; b < 3; b++) {
   bool left = false; float was = -st;   // how far the floor was behind the ray one step ago, below 0 = still in front of it
   [loop] for (int n = 0; n < 44; n++) { w += t*st; len += st; _End = w-t*st; float3 u = onScreen(w);
    [branch] if (_Mixed > .5 && (n&3) == 3) { float h[8]; if (shares(w,h)) { float4 e = 0; for (int i = 0; i < 8; i++) e += float4(_KTint[i].rgb,_KDeep[i].w)*h[i]; if (e.w < .5) return e.rgb*.85; } }   // milky liquid of another tap
    float s = behind(u.xy); float gap = u.z-s; if (gap > 0 && gap < st*4 && s > z0-.02 && all(abs(u.xy-.5) < .5)) { len -= st*saturate(gap/max(gap-min(was,0),1e-6)); return col(u.xy); } was = gap;   // counted in whole steps the depth would show as stripes
    if (rough(w) < LEVEL) { left = true; break; } }
   if (!left) return plain*.8;
   float3 a = w-t*st, c = w; [loop] for (int m = 0; m < 4; m++) { float3 h = (a+c)*.5; if (full3(h) > LEVEL) a = h; else c = h; } len -= length(w-c); w = c;
   float3 g = -normalize(slope(w,_Cell*1.3)+1e-5), o = refract(t,-g,ior); float3 r = reflect(t,-g);
   if (dot(o,o) > .01) { float f = .03+.97*pow(1-saturate(dot(o,g)),5); glint += sky(r)*f*.6+pow(saturate(dot(o,_Sun)),40)*_SunCol.rgb; return seen(w,o,plain)*(1-f); }
   t = r; w = a-g*_Cell*.3; }
  return plain*.8; }
 float4 cast(f2 i):SV_Target { float sd = sceneD(i.uv); if (sd > _ProjectionParams.z*.9) discard; float3 w = mul(_InvView,float4(eye(i.uv,sd),1)).xyz;
  float3 l = mul(_LV,float4(w,1)).xyz; float2 u = l.xy/_LB.x*.5+.5; if (any(u < float2(_Edge[4],_Edge[5])/4096-.01) || any(u > float2(_Edge[6],_Edge[7])/4096+.01)) discard; float s = 1-shadow(w); float near = 100; float2 best = 0; if (s <= 0) discard;
  [branch] if (_Mixed > .5) for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) { float2 o = float2(x,y)/_Dots; float r = tex2Dlod(_LightD,float4(u+o,0,0)).r; if (r < near) { near = r; best = o; } }   // whose shadow is it?
  float4x4 back = transpose(_LV); look(w+_Sun*(-l.z-near-_Cell*.7)+mul((float3x3)back,float3(best*2*_LB.x,0))); s *= _Shade; float3 c = 1-s*lerp(float3(.50,.44,.42), 1-lerp(_Tint.rgb,_Deep,.4)*.85, _Clear); return float4(_Linear > .5 ? GammaToLinearSpace(c) : c, 1); }
 // A highlight ends at white. Brighter than that looks the same, but the bloom of the studio would turn it into a glaring grid. Glow may still go beyond.
 // Coloured glass before black is black. A thick part gets some light of its own there, so the chosen colour can still be seen.
 float own(float3 back) { return saturate(1-dot(back,1)*.8); }
 float3 lit(float3 c, float3 add) { return c+min(add,max(0,1-c)); }
 float4 shade(f2 i, out float deep:SV_Depth):SV_Target {
  float z = Z(i.uv), edge = rim(i.uv); if (z > 50 || edge <= 0) discard; deep = hard(z); float3 sc = col(i.uv);
  float3 p = eye(i.uv,z), n = facing(i.uv,z); float3 N = mul((float3x3)_InvView,n), V = _Ortho > .5 ? normalize(mul((float3x3)_InvView,float3(0,0,1))) : -normalize(mul((float3x3)_InvView,p)), L = _Sun; look(mul(_InvView,float4(p,1)).xyz-N*_Cell*.7); float t = tex2D(_Thick,i.uv).r*.32;
  float2 ru = i.uv-n.xy*min(t*1.6,.05)*_Surf.w; float3 back = col(ru); if (sceneD(ru) < z-.004) back = sc;
  float3 absb = exp(-(1-_Tint.rgb)*t*_Tint.a*60); float wrap = saturate(dot(N,L)*.5+.5); float3 body = _Tint.rgb*(.46+.66*wrap*wrap*_SunCol.rgb); float milk = 1-exp(-t*_Tint.a*22);
  // From opacity 1 up to the highest, 3, the view behind goes away. Below, a share of it always stays.
  float full = saturate((_Tint.a-1)*.5), cover = lerp(milk*.72, 1-exp(-t*350), full); float3 c = lerp(back*absb, body, cover); float fr = .04+.96*pow(1-saturate(dot(N,V)),5); c = lerp(c, sky(reflect(-V,N)), saturate(fr*1.1*_Surf.z)); c = lit(c, pow(saturate(dot(N,normalize(L+V))),_Surf.y)*1.4*_Surf.x*_SunCol.rgb); c += _Tint.rgb*_Glow*milk;
  [branch] if (_Clear > .02) {
   float3 milky = c; float4 tint = _Tint; float3 dark = _Deep; float clear = _Clear, len = 0; float3 glint = 0, b = 0, w = mul(_InvView,float4(p,1)).xyz; float dot1 = (_Ortho > .5 ? 1 : z)*_Tan.y*2*_Tan.w;
   int rays = (int)_Rays;
   [loop] for (int k = 0; k < rays; k++) { float l; float3 g, q = w+mul((float3x3)_InvView,rays < 2 ? 0 : float3(k ? .25 : -.25,k ? .2 : -.2,0))*dot1; b += through(q, -V, -normalize(slope(q,_Cell)+1e-5), z, sc, l, g)/rays; len += l/rays; glint += g/rays; }   // two rays a dot look calmer, bent light is full of fine detail
   [branch] if (_Mixed > .5) { float4 surf = _Surf; float glow = _Glow; look(_End); _Tint = (tint+_Tint)/2; _Deep = (dark+_Deep)/2; _Surf = surf; _Glow = glow; }   // colour of both ends of the way through
   len *= .008/_Cell;   // big drops make big lumps, those must not turn opaque
   float thin = (1-exp(-len*_Tint.a*100))*.85, thick = (1-exp(-len*_Tint.a*11))*.7; float3 filter = lerp(lerp(1,_Tint.rgb,thin),_Deep,thick);
   c = lit(b*filter, glint*filter)+filter*(1-exp(-len*_Tint.a*45))*(.10+.42*wrap*_SunCol.rgb+own(b)*thick);   // the second part is a little light scattered inside
   c = lerp(c, sky(reflect(-V,N))*1.15, saturate(fr*1.1*_Surf.z)); c = lit(c, pow(saturate(dot(N,normalize(L+V))),_Surf.y)*1.6*_Surf.x*_SunCol.rgb)+filter*_Glow*thick; c = lerp(milky, c, clear); }
  c = lerp(sc, c, edge);
  return float4(_Linear > .5 ? GammaToLinearSpace(max(c,0)) : c, 1); }
 float4 glint(f3 i):SV_Target { float r = dot(i.uv*float2(1,.9),i.uv); clip(1-r); float a = (1-r)*(1-r)*i.light; float3 c = lerp(float3(1,1,1),_KTint[(int)(i.tap+.5)].rgb,.25)*(.55+.45*_SunCol.rgb); return float4(_Linear > .5 ? GammaToLinearSpace(c) : c, a*.8); }
 ENDCG
 SubShader { Cull Off ZWrite Off ZTest Always
  Pass { BlendOp Min Blend One One
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex ball
   #pragma fragment depth
   ENDCG }
  Pass { Blend One One
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex ball
   #pragma fragment thick
   ENDCG }
  Pass { BlendOp Max Blend One One
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex ball
   #pragma fragment far
   ENDCG }
  Pass { 
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex window
   #pragma fragment soft
   ENDCG }
  Pass { ZTest LEqual ZWrite On ColorMask 0
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex screen
   #pragma fragment onlyDepth
   ENDCG }
  Pass { Blend DstColor Zero, Zero One
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex everywhere
   #pragma fragment cast
   ENDCG }
  Pass { ZTest LEqual ZWrite On
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex screen
   #pragma fragment shade
   ENDCG }
  Pass {
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex window
   #pragma fragment march
   ENDCG }
  Pass {
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex whole
   #pragma fragment keep
   ENDCG }
  Pass { ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex fleck
   #pragma fragment glint
   ENDCG }
 } }
