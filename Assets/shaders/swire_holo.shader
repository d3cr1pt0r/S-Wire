import sbox.surface.v1;

public struct SWireHoloInk
{
	public float4 Color : COLOR0;
	public float Across;
}

[Stream( Stream.Color ), ShaderFlag( "AnimatesVertices" ), ShaderFlagIf( "translucent", "Glow" )]
public struct SWireHolo : ISurface
{
	typealias Varyings = SWireHoloInk;
	[Feature, Blend( BlendMode.Additive )] bool Glow;
	[Feature, TwoSided] bool DoubleSided;

	// Each vertex starts on a dot center or beam endpoint. Expand in the
	// current view so a second camera can see the same projection edge-on.
	public void Vertex( inout WorldVertexInput v, inout Varyings ink )
	{
		float3 eye = normalize( v.Camera - v.Position );
		bool dotSprite = v.Uv.y < 2;
		float3 axis = dotSprite ? (abs(eye.z) < 0.99 ? float3(0,0,1) : float3(0,1,0)) : v.Normal;
		float3 side = cross( axis, eye );
		side *= rsqrt( max( dot(side,side), 1e-10 ) );
		ink.Across = sign( v.Uv.x );
		v.Position += side * v.Uv.x;
		if ( dotSprite ) v.Position += cross( eye, side ) * v.Uv.y * abs( v.Uv.x );
	}

	public void Evaluate( SurfaceInput<Varyings> i, inout SurfaceOutput o )
	{
		float x = i.Varyings.Across;
		float y = i.Uv.y;
		float t = i.Time;
		float3 tint = i.Varyings.Color.rgb;
		float peak = max( tint.r, max( tint.g, tint.b ) );
		// Filter fine detail out as the projection gets smaller.
		float dx = fwidth(x);
		float dy = fwidth(y);
		float footprint = max( dx, dy );
		float detail = 1 - smoothstep( 0.025, 0.18, footprint );
		float core, glow;
		if ( y < 2 )
		{
			float r2 = x*x + y*y;
			float r = sqrt( r2 );
			float rim = r - 0.39 - 0.012 * sin( t * 3 );
			float scan = 0.85 + 0.15 * cos( y * 58 - t * 5 );
			core = exp2( -58 * r2 );
			glow = 0.72 * exp2( -13 * r2 ) + 0.23 * exp2( -5 * r2 );
			glow += detail * (0.54 * exp2( -1100 * rim*rim ) + 0.45 * exp2( -1800*y*y - 5*x*x ));
			glow *= lerp( 1, scan, detail ) * (1 - smoothstep( 0.60, 1, sqrt(r2) ));
		}
		else
		{
			// A travelling highlight floats between two fine interference bands.
			float u = (y - 2) * 0.5;
			// Taper the outer light before the joint. Keep a continuous spine
			// even on curves made of many short segments.
			float endDistance = min( u, 1-u ) * 2 * dx / max( dy, 0.00001 );
			float pulse = 0.5 + 0.5 * cos( 6.283185 * (u - t * 0.52) );
			float fringe = abs(x) - 0.48;
			core = exp2( -55*x*x ) * (0.66 + 0.34 * pow( pulse, 8 ));
			glow = 0.56 * exp2( -10*x*x ) + 0.19 * exp2( -5*x*x );
			glow += detail * 0.21 * exp2( -680*fringe*fringe ) * (0.7 + 0.3 * cos( 95*u - t*6 ));
			glow *= (1 - smoothstep( 0.60, 1, abs(x) )) * smoothstep( 0, 0.035 + x*x, endDistance );
			core *= lerp( 0.66, 1, smoothstep( 0, 0.085, endDistance ) );
		}
		o.Albedo = tint*tint * glow + lerp( tint, peak.xxx, 0.25 ) * core * 2.2;
		o.Opacity = i.Varyings.Color.a;
		o.Unlit = true;
		o.Additive = true;
	}
};
