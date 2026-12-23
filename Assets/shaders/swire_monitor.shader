import sbox.surface.v1;

// Per-renderer parameters keep one camera usable by several different monitors.
// The mode numbers follow SWMonitorEffect in views.csx.
public struct SWireMonitor : ISurface
{
	[Sampler( Filter.Point, Address.Wrap )] SamplerState Pixels;
	[Sampler( Filter.Trilinear, Address.Wrap )] SamplerState SmoothVideo;
	[Sampler( Filter.Anisotropic, Address.Wrap )] SamplerState AngledVideo;
	[Attribute( "Filtering" )] float Filtering = 2;
	[Attribute( "Color" )] Texture2D Feed;
	[Attribute( "Effect" )] float Mode = 0;
	[Attribute( "Signal" )] float Active = 0;
	[Attribute( "ScaleXY" )] float3 Scale = float3( 1, 1, 1 );
	[Attribute( "ScrollXY" )] float3 Scroll = float3( 0, 0, 0 );
	[Attribute( "Tint1" )] float3 First = float3( 0.99, 0.99, 0.99 );
	[Attribute( "Tint2" )] float3 Second = float3( 1, 1, 1 );
	[Attribute( "Period" )] float Period = 0.1;
	[Attribute( "NoiseScale" )] float NoiseScale = 8;

	static float Grain( float2 p )
	{
		float3 q = frac( p.xyx * float3( 0.103, 0.107, 0.091 ) );
		q += dot( q.yzx, q + 19.19 );
		return frac( (q.x + q.y) * q.z );
	}

	float3 Picture( float2 uv )
	{
		if ( Filtering < 0.5 ) return Feed.Sample( Pixels, uv ).rgb;
		if ( Filtering < 1.5 ) return Feed.Sample( SmoothVideo, uv ).rgb;
		return Feed.Sample( AngledVideo, uv ).rgb;
	}

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		o.Unlit = true;
	}

	public float4 Composite( float4 shaded, SurfaceOutput m, SurfaceInput i )
	{
		if ( Active < 0.5 ) return float4( 0, 0, 0, 1 );
		float2 uv = i.Uv * Scale.xy + Scroll.xy;
		float3 rgb = Picture( uv );
		if ( Mode < 0.5 ) return float4( rgb, 1 );

		float t = i.Time;
		float tau = 6.2831853;
		float luma = dot( rgb, float3( 0.299, 0.587, 0.114 ) );
		float3 tube = float3( 0.9, 0.95 + 0.05 * sin( tau * t * 100 ), 1 );
		if ( Mode < 2.5 )
		{
			float strength = Mode < 1.5 ? NoiseScale : 1;
			// Source projector proxies modulate the sine period and horizontal displacement.
			float frame = floor( t * 60 );
			float jitterNoise = Grain( float2( frame, 1 ) ) + Grain( float2( frame, 2 ) ) + Grain( float2( frame, 3 ) ) - 1.5;
			float amplitude = 0.000065 + 0.000035 * sin( t * tau );
			float jitter = lerp( -0.00005, amplitude, 0.5 + 0.5 * sin( tau * t / (8 + clamp( jitterNoise, -1, 1 ) * 0.001) ) );
			float offset = strength * (jitter + clamp( 0.000001 + jitterNoise * 0.000004, 0.0000001, 0.00001 ));
			float3 image = Picture( uv + float2( offset, 0 ) );
			float3 dim = lerp( dot( image, float3( 0.299, 0.587, 0.114 ) ).xxx, image, 0.08 );
			float speckle = Grain( floor( uv * 256 ) + floor( t * 24 ) );
			rgb = dim * tube * (Mode < 1.5 ? 2 * luma : 0.45 + 1.1 * speckle);
		}
		else if ( Mode < 4.5 )
		{
			float frame = floor( t * 24 );
			float row = floor( uv.y * (Mode < 3.5 ? 128 : 256) );
			rgb *= 0.55 + 0.3 * Grain( float2( row, frame ) ) + 0.15 * Grain( float2( frame, 1 ) );
		}
		else if ( Mode < 7.5 )
		{
			if ( abs( Mode - 6 ) < 0.5 )
			{
				float2 cell = frac( float2( uv.x, uv.y - t ) * float2( 12, 24 ) );
				rgb *= cell.x < 0.04 || cell.y < 0.10 ? 0.35 : 0.88;
			}
			else
			{
				bool holo = Mode > 6.5;
				float line = 0.5 + 0.5 * sin( (uv.y - t * (holo ? 0.06 : 1)) * tau * 64 );
				float pulse = abs( Period ) < 0.0001 ? 0 : 0.5 + 0.5 * sin( tau * t / Period );
				float3 tint = lerp( First, Second, pulse );
				rgb = tint * (holo ? rgb * (0.32 + line) + line * 0.13 : rgb * (0.65 + line));
			}
		}
		else if ( Mode < 8.5 )
		{
			float2 cell = floor( frac( uv + float2( 0, 60 * t ) ) * 256 );
			float noise = Grain( cell + floor( t * 0.3 ) );
			rgb = float3( 0.8, 0.9, 1 ) * (luma * 0.8 + noise * 0.2);
		}
		else if ( Mode < 9.5 )
		{
			float2 cell = floor( frac( uv + float2( 500, -0.2 ) * t ) * 256 );
			rgb = rgb * 0.8 + 0.18 * Grain( cell ) * (0.5 + 0.5 * frac( cell.y * 0.5 ));
		}
		else
		{
			rgb *= tube * (0.72 + 0.27 * sin( tau * 96 * (uv.y - 0.91 * t) ));
		}
		return float4( rgb, 1 );
	}
};
