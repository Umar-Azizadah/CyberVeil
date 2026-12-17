// Soft pools of local light under the portals and vents. Limit the peak
// near a bulb so the impact flash and attack tells stay distinct.
half3 ChamberLight(float3 world, float4 screen, half3 normal, half3 view)
{
    half3 glow = 0;
    #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData = (InputData)0;
        inputData.positionWS = world;
        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(screen);
        uint count = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(count)
            Light lamp = GetAdditionalLight(lightIndex, world);
            half face = saturate(.18 + .82 * dot(normal, lamp.direction));
            half spec = pow(saturate(dot(normal, SafeNormalize(view + lamp.direction))), 28);
            glow += lamp.color * lamp.distanceAttenuation * (face + 1.45 * spec);
        LIGHT_LOOP_END
    #endif
    return glow / (1 + .65 * glow);
}
