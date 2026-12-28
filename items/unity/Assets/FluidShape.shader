// See-through shell for placing the shape. The studio eye icon hides it, the liquid still collides.
// The plugin hands over the Fluid Holes. Where one cuts the shell, it is left out, with a line around the opening. The far side only shows its lines, to tell a hole from a pit.
Shader "CUMPASS/Fluid Shape" { Properties { _Color("Colour", Color) = (1,.55,.15,1) _Whole("Not cut by holes", Float) = 0 _Fill("Fill", Float) = .16 _Lines("Lines", Float) = 1 }
 CGINCLUDE
  #include "UnityCG.cginc"
  half4 _Color; float _Whole, _Fill, _Lines; float _CumpassHoleCount; float4x4 _CumpassHoles[32];   // from the world into the hole, 10 cm wide; first of the last row: 0 cylinder, 1 cube, 2 ball
  struct v2f {float4 pos:SV_POSITION; half3 n:TEXCOORD0; float3 w:TEXCOORD1; float2 e:TEXCOORD2; float4 screenPos:TEXCOORD3;};
  v2f v(appdata_base i){v2f o; o.pos=UnityObjectToClipPos(i.vertex);
   // Smooth radial wall normals only. Caps and box corners keep their bevel-free edges.
   float3 radial=float3(i.vertex.x,0,i.vertex.z);
   radial/=max(length(radial),1e-6);
   float alignment=dot(radial,i.normal);
   if (abs(i.normal.y)<.001 && abs(alignment)>.99) i.normal=radial*sign(alignment);
   o.n=UnityObjectToWorldNormal(i.normal);
   o.w=mul(unity_ObjectToWorld,i.vertex).xyz; o.e=i.texcoord.xy;
   o.screenPos=ComputeGrabScreenPos(o.pos); return o;}
  // Pixels from here to the nearest opening, less than 0 inside one.
  float Pixels(float3 w) {
   float3 dx=ddx(w), dy=ddy(w); float near=1e6;
   // At the outline of a ball the surface runs away from the eye and the steps between pixels get huge: no more than 5 times those of a surface facing it.
   float most=10/(_ScreenParams.y*abs(UNITY_MATRIX_P._m11))*(unity_OrthoParams.w>.5 ? 1 : dot(w-_WorldSpaceCameraPos,-UNITY_MATRIX_V[2].xyz));
   if (_Whole < .5) for (int k=0; k<(int)_CumpassHoleCount; k++) {
    float4x4 m=_CumpassHoles[k]; float3 p=mul(m,float4(w,1)).xyz, x=mul((float3x3)m,dx), y=mul((float3x3)m,dy); float kind=m[3].x; float3 a=abs(p)-.0501, g;   // the side of the hole that is nearest, and how far. One level with the shell counts as cut
    float d; if (kind<.5) { float l=max(length(p.xz),1e-6); d=l-.05; g=float3(p.x,0,p.z)/l; if (a.y>d) { d=a.y; g=float3(0,1,0); } }
    else if (kind<1.5) { d=max(a.x,max(a.y,a.z)); g=a.x==d ? float3(1,0,0) : a.y==d ? float3(0,1,0) : float3(0,0,1); }
    else { float l=max(length(p),1e-6); d=l-.05; g=p/l; }
    near=min(near,d/max(min(length(float2(dot(g,x),dot(g,y))),length(mul(g,(float3x3)m))*most),1e-7)); }
   return near; }
  float Facing(v2f i) {
   float3 eye=unity_OrthoParams.w>.5 ? UNITY_MATRIX_V[2].xyz : normalize(UnityWorldSpaceViewDir(i.w));
   return dot(normalize(i.n),eye);
  }
  float Edge(v2f i) {
   float2 x=ddx(i.e), y=ddy(i.e);
   float2 e=min(i.e,1-i.e)/max(sqrt(x*x+y*y),1e-6);
   float a=Facing(i);
   float silhouette=.5*abs(a)/max(length(float2(ddx(a),ddy(a))),1e-5);
   return _Lines>.5 ? min(min(e.x,e.y),silhouette) : 1e6;
  }
  half3 Dye() { return _Color.rgb*lerp(half3(1,.72,.12),half3(.12,.64,1),_Whole); }
  half4 Outline(half4 face, float e, float d) {
   half3 ink=lerp(Dye()*.38,_Color.rgb,saturate(e-.95));
   face=lerp(face,half4(ink,1),saturate(4.1-e));
   // Mark the cut on the remaining material only.
   half3 cut=lerp(half3(.01,.04,.09),half3(.84,.98,1),saturate(d-1.85));
   return lerp(face,half4(cut,1),saturate(5.3-d));
  }
  half4 FarSide(v2f i):SV_Target {
   float d=Pixels(i.w), e=Edge(i);
   clip(d);
   half4 c=half4(Dye()*.62,.74*saturate(2.1-e));
   c=lerp(c,half4(.02,.26,.52,.84),saturate(2.8-d));
   clip(c.a-.001);
   return c;
  }
  sampler2D _LookBackground;
  half4 NearSide(v2f i):SV_Target {
   float d=Pixels(i.w), e=Edge(i);
   float grazing=1-saturate(abs(Facing(i)));
   half3 bg=tex2Dproj(_LookBackground,UNITY_PROJ_COORD(i.screenPos)).rgb;
   // With a neutral background x, the transmitted term k*x/(1+b*x)
   // still rises through the liquid highlights instead of levelling off at 1.
   float peak=max(0,max(bg.r,max(bg.g,bg.b)));
   float light=saturate(dot(normalize(i.n),float3(-.48,.8,-.36)));
   half3 tint=Dye()*(.79+.17*light);
   float transmission=(.82+.05*light-.09*grazing)/(1+1.34*peak);
   tint.g*=lerp(.9,1.0,_Whole);
   tint+=.28*smoothstep(2.5,6,peak);
   half4 face=half4(tint,saturate((1-transmission)*_Color.a*_Fill/.16));
   clip(d);
   return Outline(face,e,d);
  }
 ENDCG
 SubShader {
  Tags {"Queue"="Transparent+1600" "RenderType"="Transparent" "IgnoreProjector"="True"}
  ZWrite Off
  Blend SrcAlpha OneMinusSrcAlpha
  GrabPass { "_LookBackground" }
  Pass {
   Cull Front
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex v
   #pragma fragment FarSide
   ENDCG
  }
  Pass {
   Cull Back
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex v
   #pragma fragment NearSide
   ENDCG
  }
 }
}
