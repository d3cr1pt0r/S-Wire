import sbox.surface.v1;

public struct SWireScope : ISurface
{
	// One opaque texel per point. Blue holds the two low nibbles.
	[Attribute( "Drawing" )] Texture2D Drawing;
	[Attribute( "TraceColor" )] float3 TraceColor = float3(0,0.784,0);
	[Attribute( "SampleCount" )] float SampleCount = 0;
	[Attribute( "SweepMode" )] float SweepMode = 0;
	[Attribute( "Capacity" )] float Capacity = 50;

	float2 PointAt( int index )
	{
		float3 bytes = round( Drawing.Load( int3(index,0,0) ).rgb * 255 );
		float high = floor( bytes.b / 16 );
		return (bytes.rg * 16 + float2(high,bytes.b-high*16)) / 4094;
	}

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		float2 uv = i.Uv.yx;
		float2 pixel = max( fwidth(uv), 1.0/1024 );
		float2 center = abs(uv - 0.5);
		float2 quarter = abs(center - 0.25) / pixel;
		float2 axes = center / pixel;
		float3 color = float3(10,20,5) / 255.0;
		float beam = 0;
		// In Sweep the samples are evenly spaced. Visit only the horizontal
		// range that can contribute to this pixel, including the halo.
		int first = 0;
		int end = int(SampleCount);
		if ( SweepMode>0.5 )
		{
			float radius = pixel.x*6 + 1.0/4094;
			first = max(0,int((uv.x-radius)*(Capacity-1)));
			end = min(end,int((uv.x+radius)*(Capacity-1))+2);
		}
		float2 a = PointAt(first);
		for ( int k=first+1; k<end; ++k )
		{
			float2 b = PointAt(k);
			float2 delta = b-a;
			// Skip pen lifts and reject pixels beyond the glow before shading.
			if ( (SweepMode>0.5 || dot(delta,delta)<0.25) && all(abs(uv-(a+b)*0.5)<=abs(delta)*0.5+pixel*6) )
			{
				float2 d = delta/pixel;
				float2 p = (uv-a)/pixel;
				float t = saturate(dot(p,d)/max(dot(d,d),0.00001));
				float r = length(p-d*t);
				float fade = pow(max(1.0,3.75-3.0*k/Capacity),1.33);
				float core = saturate(1.5-r)/max(1.0,fade*0.5);
				beam = max(beam,core+0.65*exp2(-0.25*r*r)/fade);
			}
			a=b;
		}
		color += TraceColor*beam;
		color = lerp(color,float3(30,120,10)/255.0,saturate(1-min(quarter.x,quarter.y)));
		color = lerp(color,float3(180,200,10)/255.0,saturate(1.25-min(axes.x,axes.y)));
		o.Albedo = SrgbGammaToLinear(saturate(color));
		o.Unlit = true;
	}
};
