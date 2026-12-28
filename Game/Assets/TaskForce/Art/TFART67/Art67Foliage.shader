// Task Force original visual vertex wrapper; uses installed URP Lit lighting/alpha/shadow functions.
// Small opaque/alpha-test foliage subset only, no package edits or production support claim.
Shader "TaskForce/Art67/FoliageStudy"
{
    Properties
    {
        [MainTexture] _BaseMap("Surface", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Cutoff("Cutout", Range(0,1)) = .5
        _Smoothness("Smoothness", Range(0,1)) = .5
        _SmoothnessTextureChannel("Smoothness source", Float) = 0
        _Metallic("Metallic", Range(0,1)) = 0
        _MetallicGlossMap("Metal smoothness", 2D) = "white" {}
        _SpecColor("Specular", Color) = (.2,.2,.2,1)
        _SpecGlossMap("Specular", 2D) = "white" {}
        _BumpScale("Normal strength", Float) = 1
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _OcclusionStrength("Occlusion", Range(0,1)) = 1
        _OcclusionMap("Occlusion", 2D) = "white" {}
        _EmissionColor("Emission", Color) = (0,0,0,0)
        _EmissionMap("Emission", 2D) = "white" {}
        _Parallax("Parallax", Float) = .005
        _ParallaxMap("Height", 2D) = "black" {}
        _DetailMask("Detail mask", 2D) = "white" {}
        _DetailAlbedoMapScale("Detail scale", Float) = 1
        _DetailAlbedoMap("Detail albedo", 2D) = "linearGrey" {}
        _DetailNormalMapScale("Detail normal strength", Float) = 1
        _DetailNormalMap("Detail normal", 2D) = "bump" {}
        [HideInInspector] _ClearCoatMask("Coat", Float) = 0
        [HideInInspector] _ClearCoatSmoothness("Coat smoothness", Float) = 0
        [HideInInspector] _Surface("Surface mode", Float) = 0
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _AlphaClip("Alpha clip", Float) = 0
        [HideInInspector] _AlphaToMask("Alpha coverage", Float) = 0
        [HideInInspector] _ReceiveShadows("Receive shadows", Float) = 1
        [HideInInspector] _SpecularHighlights("Specular highlights", Float) = 1
        [HideInInspector] _EnvironmentReflections("Reflections", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "UniversalMaterialType"="Lit" }
        Pass
        {
            Name "Art67Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull] ZWrite On Blend One Zero AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Art67Forward
            #pragma fragment LitPassFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #include "Art67Wind.hlsl"
            Varyings Art67Forward(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS.xyz = Art67FoliagePosition(input.positionOS.xyz);
                return LitPassVertex(input);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Art67Shadow"
            Tags { "LightMode"="ShadowCaster" }
            Cull [_Cull] ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Art67Shadow
            #pragma fragment ShadowPassFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            #include "Art67Wind.hlsl"
            Varyings Art67Shadow(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS.xyz = Art67FoliagePosition(input.positionOS.xyz);
                return ShadowPassVertex(input);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Art67Depth"
            Tags { "LightMode"="DepthOnly" }
            Cull [_Cull] ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Art67Depth
            #pragma fragment DepthOnlyFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            #include "Art67Wind.hlsl"
            Varyings Art67Depth(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.position.xyz = Art67FoliagePosition(input.position.xyz);
                return DepthOnlyVertex(input);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Art67DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            Cull [_Cull] ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Art67Normals
            #pragma fragment DepthNormalsFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            #include "Art67Wind.hlsl"
            Varyings Art67Normals(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS.xyz = Art67FoliagePosition(input.positionOS.xyz);
                return DepthNormalsVertex(input);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
