import sbox.surface.v1;

// Keep solid indicators in the opaque pass. Fractional alpha uses real blending
// so a semitransparent face doesn't inherit the opaque prop's dithered fade.
[ShaderFlagIf( "translucent", "UseTranslucent" )]
public struct SWireIndicator : ISurface
{
	[Feature, Blend( BlendMode.Alpha )] bool UseTranslucent;
	[Attribute( "IndicatorFinish" )] float Finish = 0;
	[Attribute( "PixelEmission" )] float Emission = 0;

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		o.Albedo = i.VertexTint.rgb;
		o.Opacity = i.VertexTint.a;
		o.Roughness = Finish < 0.5 ? 0.9 : Finish < 1.5 ? 0.16 : 0.36;
		o.Metalness = Finish > 1.5 ? 0.85 : 0;

		// Only RGB Pixels supply emission. Keep black off and preserve the
		// housing's shading by taking the emitted share out of reflected light.
		if ( Emission > 0 )
		{
			float3 color = i.VertexTint.rgb;
			o.Emission = color * Emission;
			o.DiffuseScale = 1.0 - Emission;
			o.SpecularScale = (1.0 - Emission) * max( color.r, max( color.g, color.b ) );
			o.Roughness = 0.65;
		}
	}
};
