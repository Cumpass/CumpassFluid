// Writes the three corners of every triangle an object draws into one pixel of three pictures. Whatever the game can draw, skinned or not, readable or not, comes out in world space.
Shader "Hidden/CumpassFluidMesh" { SubShader { Pass { Cull Off ZWrite Off ZTest Always Blend Off
CGPROGRAM
#pragma target 5.0
#pragma vertex vert
#pragma geometry geom
#pragma fragment frag
#include "UnityCG.cginc"
float _TriStart; float2 _CatchSize;
struct V { float3 w : TEXCOORD0; };
struct F { float4 pos : SV_POSITION; nointerpolation float3 a : TEXCOORD0; nointerpolation float3 b : TEXCOORD1; nointerpolation float3 c : TEXCOORD2; };
struct O { float4 a : SV_Target0; float4 b : SV_Target1; float4 c : SV_Target2; };
V vert(float4 v : POSITION) { V o; o.w = mul(unity_ObjectToWorld,v).xyz; return o; }
[maxvertexcount(1)] void geom(triangle V t[3], uint id : SV_PrimitiveID, inout PointStream<F> s) {
    uint n = id+(uint)_TriStart, w = (uint)_CatchSize.x; float2 p = (float2(n%w,n/w)+.5)/_CatchSize; bool mirrored = determinant((float3x3)unity_ObjectToWorld) < 0;   // or its inside would count as its outside
    F o; o.pos = float4(p.x*2-1,1-p.y*2,.5,1); o.a = t[0].w; o.b = mirrored ? t[2].w : t[1].w; o.c = mirrored ? t[1].w : t[2].w; s.Append(o); }
O frag(F i) { O o; o.a = float4(i.a,1); o.b = float4(i.b,1); o.c = float4(i.c,1); return o; }
ENDCG }
// Counts the triangles of one draw: the highest number + 1 stays in its pixel. Objects the game has joined into one mesh do not tell their own number.
Pass { Cull Off ZWrite Off ZTest Always Blend One One BlendOp Max
CGPROGRAM
#pragma target 5.0
#pragma vertex vert
#pragma geometry geom
#pragma fragment frag
#include "UnityCG.cginc"
float _TriStart; float2 _CatchSize;
struct F { float4 pos : SV_POSITION; nointerpolation float n : TEXCOORD0; };
float4 vert(float4 v : POSITION) : SV_POSITION { return v; }
[maxvertexcount(1)] void geom(triangle float4 t[3] : SV_POSITION, uint id : SV_PrimitiveID, inout PointStream<F> s) { F o; o.pos = float4((_TriStart+.5)/_CatchSize.x*2-1,0,.5,1); o.n = id+1; s.Append(o); }
float4 frag(F i) : SV_Target { return i.n; }
ENDCG } } }
