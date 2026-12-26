//Combines the outline colors in case their is tw outlines on the same pixel
void CompositeOutlineColors_float(float4 OpaqueColor, float4 TransparentColor0, float4 TransparentColor1, float4 TransparentColor2, out float4 Result)
{
    Result = OpaqueColor;
    
    Result.rgb = TransparentColor0.rgb * TransparentColor0.a + Result.rgb * (1.0 - TransparentColor0.a);
    Result.a = TransparentColor0.a + (Result.a * (1.0 - TransparentColor0.a));
    
    Result.rgb = TransparentColor1.rgb * TransparentColor1.a + Result.rgb * (1.0 - TransparentColor1.a);
    Result.a = TransparentColor1.a + (Result.a * (1.0 - TransparentColor1.a));
    
    Result.rgb = TransparentColor2.rgb * TransparentColor2.a + Result.rgb * (1.0 - TransparentColor2.a);
    Result.a = TransparentColor2.a + (Result.a * (1.0 - TransparentColor2.a));
}