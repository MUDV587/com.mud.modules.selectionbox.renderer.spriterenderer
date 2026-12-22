Shader "MUD/SelectionBox/SpriteOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _RectSize ("Rect Size (local)", Vector) = (100,100,0,0)
        _StrokeWidth ("Stroke Width (local)", Float) = 2
        _DashLength ("Dash Length (local)", Float) = 8
        _GapLength ("Gap Length (local)", Float) = 4
        _DashOffset ("Dash Offset (local)", Float) = 0
        _LineMode ("Line Mode (0 solid, 1 dashed, 2 dotted)", Float) = 0
        _CornerRadius ("Corner Radius (local)", Float) = 0
        _DashShape ("Dash Shape (0 basic, 1 rounded)", Float) = 0
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        ZTest LEqual
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Packages/com.mud.modules.selectionbox.core/Runtime/Shaders/SelectionBoxOutline.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _RectSize;
            float _StrokeWidth;
            float _DashLength;
            float _GapLength;
            float _DashOffset;
            float _LineMode;
            float _CornerRadius;
            float _DashShape;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 color = IN.color;
                color.a *= SelectionBoxOutlineAlpha(IN.texcoord, _RectSize.xy, _StrokeWidth, _CornerRadius, _LineMode, _DashLength, _GapLength, _DashOffset, _DashShape);
                return color;
            }
            ENDCG
        }
    }
}
