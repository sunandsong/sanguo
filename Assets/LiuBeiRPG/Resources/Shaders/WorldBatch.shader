// 世界层的合批贴片（World.BeginBatch / EndBatch）：雨、花瓣、落叶、扬尘、灯光这类成百上千的小片，
// 拼成一个网格一次画完（原来一片一个 draw call）。颜色走顶点色；混合方式按材质设：普通透明 / 叠加光。
Shader "LiuBeiRPG/WorldBatch"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _SrcBlend ("Src", Float) = 5
        _DstBlend ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend [_SrcBlend] [_DstBlend]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct appdata { float4 pos : POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            v2f vert (appdata i) { v2f o; o.pos = UnityObjectToClipPos(i.pos); o.uv = i.uv; o.col = i.col; return o; }
            fixed4 frag (v2f i) : SV_Target { return tex2D(_MainTex, i.uv) * i.col; }
            ENDCG
        }
    }
}
