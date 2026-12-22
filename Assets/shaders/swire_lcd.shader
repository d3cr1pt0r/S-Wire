import sbox.surface.v1;

// Each triangle has one constant UV in the private palette of its display.
[ShaderFlagIf( "translucent", "UseTranslucent" )]
public struct SWireLcd : ISurface
{
	[Feature, Blend( BlendMode.Alpha )] bool UseTranslucent;
	[Group( "Screen" )] Texture2D Color;
	[Sampler( Filter.Point, Address.Clamp )] SamplerState Pixel;

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		float4 ink = i.Sample( Color, i.Uv, Pixel );
		o.Albedo = ink.rgb;
		o.Opacity = ink.a;
		o.Unlit = true;
	}
};
