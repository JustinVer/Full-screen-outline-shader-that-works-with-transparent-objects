void EdgeDetection_float(UnityTexture2D OpaqueMask, UnityTexture2D TransparentMask0, UnityTexture2D TransparentMask1, UnityTexture2D TransparentMask2, 
    float2 UV, float2 LineWidth, out float OpaqueEdgeID, out float TransparentEdgeID0, out float TransparentEdgeID1, out float TransparentEdgeID2)
{
    //Saves the values of the pixel
    float2 centerO = SAMPLE_TEXTURE2D(OpaqueMask.tex, OpaqueMask.samplerstate, OpaqueMask.GetTransformedUV(UV)).rg;
    float2 centerT0 = SAMPLE_TEXTURE2D(TransparentMask0.tex, TransparentMask0.samplerstate, TransparentMask0.GetTransformedUV(UV)).rg;
    float2 centerT1 = SAMPLE_TEXTURE2D(TransparentMask1.tex, TransparentMask1.samplerstate, TransparentMask1.GetTransformedUV(UV)).rg;
    float2 centerT2 = SAMPLE_TEXTURE2D(TransparentMask2.tex, TransparentMask2.samplerstate, TransparentMask2.GetTransformedUV(UV)).rg;
    
    OpaqueEdgeID = 0;
    TransparentEdgeID0 = 0;
    TransparentEdgeID1 = 0;
    TransparentEdgeID2 = 0;
    
    float2 uv;
    float2 offsets[4] = { float2(0, -1), float2(0, 1), float2(1, 0), float2(-1, 0)};
    
    //Check all four neighboring pixels
    for (int i = 0; i < 4; i++)
    {
        uv = UV + offsets[i] * LineWidth;
    
        float2 o = SAMPLE_TEXTURE2D(OpaqueMask.tex, OpaqueMask.samplerstate, OpaqueMask.GetTransformedUV(uv)).rg;
        float2 t0 = SAMPLE_TEXTURE2D(TransparentMask0.tex, TransparentMask0.samplerstate, TransparentMask0.GetTransformedUV(uv)).rg;
        float2 t1 = SAMPLE_TEXTURE2D(TransparentMask1.tex, TransparentMask1.samplerstate, TransparentMask1.GetTransformedUV(uv)).rg;
        float2 t2 = SAMPLE_TEXTURE2D(TransparentMask2.tex, TransparentMask2.samplerstate, TransparentMask2.GetTransformedUV(uv)).rg;
    
        if (centerO.r > 0.5 && abs(o.r - centerO.r) >= 0.5 && abs(t0.r - centerO.r) >= 0.5 && abs(t1.r - centerO.r) >= 0.5 && abs(t2.r - centerO.r) >= 0.5)
        {
            OpaqueEdgeID = centerO.r;
        }
        if (centerT0.r > 0.5 && abs(o.r - centerT0.r) >= 0.5 && abs(t0.r - centerT0.r) >= 0.5 && abs(t1.r - centerT0.r) >= 0.5 && abs(t2.r - centerT0.r) >= 0.5)
        {
            TransparentEdgeID0 = centerT0.r;
        }
        if (centerT1.r > 0.5 && abs(o.r - centerT1.r) >= 0.5 && abs(t0.r - centerT1.r) >= 0.5 && abs(t1.r - centerT1.r) >= 0.5 && abs(t2.r - centerT1.r) >= 0.5)
        {
            TransparentEdgeID1 = centerT1.r;
        }
        if (centerT2.r > 0.5 && abs(o.r - centerT2.r) >= 0.5 && abs(t0.r - centerT2.r) >= 0.5 && abs(t1.r - centerT2.r) >= 0.5 && abs(t2.r - centerT2.r) >= 0.5)
        {
            TransparentEdgeID2 = centerT2.r;
        }
    }
}