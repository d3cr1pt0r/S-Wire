// One live vertex list per emitter. The material expands the quads for each camera.
// UV.x carries signed half-width, UV.y is -1..1 for dots and 2..4 for beams.
public sealed class SWHoloView
{
	SceneCustomObject _renderer;
	Material _material;
	List<Vertex> _vertices = new List<Vertex>();
	Vector3 _min, _max;

	public bool Active => _renderer.IsValid();

	public void Clear()
	{
		if ( _renderer.IsValid() ) _renderer.Delete();
		_renderer = null;
		_material = null;
		_vertices.Clear();
	}

	void Quad( Vector3 a, Vector3 b, float radius, Color ink, bool dot )
	{
		if ( radius <= 0 || !dot && a == b ) return;
		var axis = dot ? Vector3.Up : (b - a).Normal;
		var tangent = Vector3.Cross( axis, MathF.Abs(axis.z) < 0.99f ? Vector3.Up : Vector3.Right ).Normal;
		float y = dot ? -1 : 2;
		var v0 = new Vertex( a, axis, tangent, new Vector2( -radius, y ) ) { Color = ink };
		var v1 = new Vertex( a, axis, tangent, new Vector2( radius, y ) ) { Color = ink };
		var v2 = new Vertex( b, axis, tangent, new Vector2( radius, y + 2 ) ) { Color = ink };
		var v3 = new Vertex( b, axis, tangent, new Vector2( -radius, y + 2 ) ) { Color = ink };
		_vertices.Add( v0 ); _vertices.Add( v1 ); _vertices.Add( v2 );
		_vertices.Add( v2 ); _vertices.Add( v3 ); _vertices.Add( v0 );
		var pad = Vector3.One * (radius * 1.5f);
		_min = Vector3.Min( _min, Vector3.Min( a, b ) - pad );
		_max = Vector3.Max( _max, Vector3.Max( a, b ) + pad );
	}

	public void Draw( SWHolo emitter, List<SWHoloPoint> points, int count )
	{
		_vertices.Clear();
		_min = Vector3.One * float.MaxValue;
		_max = -_min;
		for ( int i = 0; i < count; i++ )
		{
			var p = points[i];
			var pos = emitter.Project( p.Position, p.Local );
			var ink = p.Ink.WithAlpha( p.Alpha );
			Quad( pos, pos, p.Size * 1.25f, ink, true );
			if ( p.Ground ) Quad( emitter.Origin, pos, p.Size * 0.5f, ink, false );
			if ( p.Line && i + 1 < count )
			{
				var next = points[i + 1];
				Quad( pos, emitter.Project( next.Position, next.Local ), p.Size, ink, false );
			}
		}
		if ( _vertices.Count == 0 )
		{
			Clear();
			return;
		}
		if ( !_renderer.IsValid() )
		{
			_material = Material.Load( "swire/effects/holo.vmat" );
			_renderer = new SceneCustomObject( emitter.Scene.SceneWorld );
			_renderer.Flags.IsOpaque = false;
			_renderer.Flags.IsTranslucent = true;
			_renderer.RenderOverride = Render;
		}
		_renderer.Bounds = new BBox( _min, _max );
	}

	void Render( SceneObject obj )
	{
		Graphics.Draw( _vertices, _vertices.Count, _material );
	}
}
