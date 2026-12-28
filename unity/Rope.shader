// The rope: a round skin around the points, shaded like the liquid. An ordinary object, so it gets and throws the shadows of the scene.
Shader "Hidden/CumpassRope" { SubShader { Tags { "Queue"="AlphaTest+50" "RenderType"="Opaque" } Cull Back
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 struct Ring { float3 x; float r; float3 u; float len; }; StructuredBuffer<Ring> _Ring; float _N, _Radius, _Ds;
 struct one { float3 x, u; float r; };
 one get(int i) { one o = (one)0; int n = (int)_N; if (i < 0 || i >= n) { Ring a = (Ring)0, b = a; if (i < 0) { a = _Ring[0]; b = _Ring[1]; } else { a = _Ring[n-1]; b = _Ring[n-2]; } o.x = 2*a.x-b.x; o.u = a.u; o.r = a.r; return o; } Ring c = _Ring[i]; o.x = c.x; o.u = c.u; o.r = c.r; return o; }
 // v = (place along the rope counted in points, angle, way around the rounded end -1..1)
 void skin(float3 v, out float3 w, out float3 n, out float3 along) { int i = (int)min(floor(v.x),_N-2); float f = v.x-i, f2 = f*f, f3 = f2*f; float4 k = float4((1-f)*(1-f)*(1-f),4-6*f2+3*f3,1+3*f+3*f2-3*f3,f3)/6, d = float4(-(1-f)*(1-f),3*f2-4*f,1+2*f-3*f2,f2)/2;
  one a = get(i-1), b = get(i), c = get(i+1), e = get(i+2); float3 x = a.x*k.x+b.x*k.y+c.x*k.z+e.x*k.w, t = normalize(a.x*d.x+b.x*d.y+c.x*d.z+e.x*d.w), u = a.u*k.x+b.u*k.y+c.u*k.z+e.u*k.w; float r = a.r*k.x+b.r*k.y+c.r*k.z+e.r*k.w; u = normalize(u-t*dot(u,t)); float3 s = cross(t,u); float sn, cs; sincos(v.y,sn,cs); float3 o = u*cs+s*sn; sincos(v.z*1.5708,sn,cs); n = o*cs+t*sn; w = x+n*r; along = t; }
 float4 _Tint, _Surf; float3 _Deep, _Sun, _SunCol; float _Clear, _Glow, _Linear;   // the looks as in CumpassFluid.shader
 float3 sky(float3 d) { float3 c = lerp(float3(.16,.17,.19), float3(.62,.67,.74), smoothstep(-.2,1,d.y)); float3 s = normalize(float3(-.5,.75,-.45)); float2 a = float2(dot(d,normalize(cross(s,float3(0,1,0)))), d.y-s.y); c += 2.6*smoothstep(.30,.22,abs(a.x))*smoothstep(.22,.15,abs(a.y))*step(0,dot(d,s)); return c; }
 float3 lit(float3 c, float3 add) { return c+min(add,max(0,1-c)); }
 ENDCG
 GrabPass { "_RopeScene" }
 Pass { Tags { "LightMode"="ForwardBase" }
  CGPROGRAM
  #pragma target 5.0
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_fwdbase nolightmap
  sampler2D _RopeScene;
  struct v2f { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float3 t:TEXCOORD2; SHADOW_COORDS(3) };
  struct appdata { float4 vertex:POSITION; };
  v2f vert(appdata v) { v2f o; skin(v.vertex.xyz,o.w,o.n,o.t); v.vertex = mul(unity_WorldToObject,float4(o.w,1)); o.pos = mul(UNITY_MATRIX_VP,float4(o.w,1)); TRANSFER_SHADOW(o); return o; }
  float3 col(float3 w) { float4 g = ComputeGrabScreenPos(mul(UNITY_MATRIX_VP,float4(w,1))); float3 c = tex2Dlod(_RopeScene,float4(saturate(g.xy/g.w),0,0)).rgb; return _Linear > .5 ? LinearToGammaSpace(c) : c; }
  float4 frag(v2f i):SV_Target {
   float3 N = normalize(i.n), V = normalize(_WorldSpaceCameraPos-i.w), L = _Sun, T = normalize(i.t); UNITY_LIGHT_ATTENUATION(at,i,i.w); float3 sun = _SunCol*lerp(.45,1,at);
   float t = 2*_Radius*saturate(dot(N,V))/max(.35,sqrt(1-dot(V,T)*dot(V,T))); float wrap = saturate(dot(N,L)*.5+.5); wrap *= lerp(.75,1,at);
   float3 back = col(i.w-V*t-N*min(t*1.2,.04)*_Surf.w*.5), absb = exp(-(1-_Tint.rgb)*t*_Tint.a*36), body = _Tint.rgb*(.46+.66*wrap*wrap*sun); float milk = 1-exp(-t*_Tint.a*60), full = saturate((_Tint.a-1)*.5);
   float3 c = lerp(back*absb,body,lerp(milk*.9,1-exp(-t*350),full)); float fr = .04+.96*pow(1-saturate(dot(N,V)),5), hi = pow(saturate(dot(N,normalize(L+V))),_Surf.y)*_Surf.x*lerp(.1,1,at);
   if (_Clear > .02) { float ior = 1+.18*_Surf.w; float3 d = refract(-V,N,1/ior); float len = 2*_Radius*saturate(-dot(d,N))/max(.35,sqrt(1-dot(d,T)*dot(d,T))); float3 m = N*_Radius+d*len; m = normalize(m-T*dot(m,T)); float3 o = refract(d,-m,ior); if (dot(o,o) < .01) o = d; float3 b = col(i.w+d*len+o*.12);
     float thin = (1-exp(-len*_Tint.a*100))*.85, thick = (1-exp(-len*_Tint.a*11))*.7; float3 filter = lerp(lerp(1,_Tint.rgb,thin),_Deep,thick); float3 k = b*filter+filter*(1-exp(-len*_Tint.a*45))*(.10+.42*wrap*sun+saturate(1-dot(b,1)*.8)*thick); k += filter*pow(saturate(dot(o,L)),6)*.35*sun; c = lerp(c,k,_Clear); }
   c = lerp(c,sky(reflect(-V,N)),saturate(fr*1.1*_Surf.z)); c = lit(c,hi*1.5*sun)+_Tint.rgb*_Glow*milk;
   return float4(_Linear > .5 ? GammaToLinearSpace(max(c,0)) : c,1); }
  ENDCG }
 Pass { Tags { "LightMode"="ShadowCaster" }
  CGPROGRAM
  #pragma target 5.0
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_shadowcaster
  float4 vert(float4 v:POSITION):SV_POSITION { float3 w, n, t; skin(v.xyz,w,n,t); return UnityApplyLinearShadowBias(mul(UNITY_MATRIX_VP,float4(w,1))); }
  float4 frag():SV_Target { return 0; }
  ENDCG }
 } }
