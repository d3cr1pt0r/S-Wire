import sbox.surface.v1;

// Each display supplies its own dynamic Color texture. Never sample across
// pixel boundaries or wrap the opposite edge into the last row or column.
public struct SWireDigital : ISurface
{
	[Group( "Screen" )] Texture2D Color;
	[Sampler( Filter.Point, Address.Clamp )] SamplerState Pixel;

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		o.Albedo = i.Sample( Color, i.Uv, Pixel ).rgb * i.VertexTint.rgb;
		o.Unlit = true;
	}
};
