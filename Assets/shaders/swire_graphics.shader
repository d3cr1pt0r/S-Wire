import sbox.surface.v1;

// Each monitor supplies its own live texture. Saved builds reference only
// the shared material, never a temporary per-screen material copy.
[ShaderFlagIf( "translucent", "UseTranslucent" )]
public struct SWireGraphics : ISurface
{
	[Feature, Blend( BlendMode.Alpha )] bool UseTranslucent;
	[Attribute( "Drawing" )] Texture2D Drawing;
	[Sampler( Filter.Anisotropic, Address.Clamp )] SamplerState ScreenFilter;
	[Sampler( Filter.Point, Address.Clamp )] SamplerState PointFilter;
	[Attribute( "PointSampling" )] float PointSampling = 0;

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		float4 ink = PointSampling > 0.5 ? Drawing.Sample( PointFilter, i.Uv ) : Drawing.Sample( ScreenFilter, i.Uv );
		// The dynamic bitmap contains sRGB color bytes and linear alpha.
		o.Albedo = SrgbGammaToLinear( ink.rgb );
		o.Opacity = ink.a;
		o.Unlit = true;
	}
};
