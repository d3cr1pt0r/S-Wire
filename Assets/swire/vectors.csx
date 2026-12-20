// The component socket carries the complete sample. X/Y/Z remain available
// for native Sandbox devices. Readers never evaluate a connected graph recursively.
public class SWVectorSource : SWDevice
{
	public SWOutput X { get; set; } = new SWOutput();
	public SWOutput Y { get; set; } = new SWOutput();
	public SWOutput Z { get; set; } = new SWOutput();
	public SWOutput Magnitude { get; set; } = new SWOutput();
	public Vector3 Sample { get; private set; }

	public static Vector3 Read( SWVectorSource source )
	{
		if ( source == null || !source.Active ) return Vector3.Zero;
		return source.Sample;
	}

	public virtual Vector3 Calculate( float dt ) => Vector3.Zero;

	protected void Publish( Vector3 v )
	{
		Sample = new Vector3( SWMath.Clean( v.x ), SWMath.Clean( v.y ), SWMath.Clean( v.z ) );
		Send( X, Sample.x );
		Send( Y, Sample.y );
		Send( Z, Sample.z );
		Send( Magnitude, Sample.Length );
	}

	protected override void Step( float dt ) { Publish( Calculate( dt ) ); }
	protected override void ReleaseOutputs() { Publish( Vector3.Zero ); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Output( "X", X );
		p.Output( "Y", Y );
		p.Output( "Z", Z );
		p.Output( "Magnitude", Magnitude );
	}
}

[Icon( "view_in_ar" ), Title( "Wire Vector" )]
public sealed class SWVector : SWVectorSource
{
	[Property, ClientEditable] public Vector3 Offset { get; set; }
	public float InX { get; set; }
	public float InY { get; set; }
	public float InZ { get; set; }
	public override string DeviceName => "Vector";
	public override Vector3 Calculate( float dt ) => Offset + new Vector3( InX, InY, InZ );

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Vector" );
		if ( p.Number( "InX" ) ) InX = p.Value;
		if ( p.Number( "InY" ) ) InY = p.Value;
		if ( p.Number( "InZ" ) ) InZ = p.Value;
	}
}

public enum SWVectorOp
{
	Identity, Add, Subtract, Negate, Multiply, Divide, Scale, DivideBy, Normalize, Cross,
	Absolute, Round, Longer, Shorter, LeftShift, RightShift, Clamp, Select, Derivative,
	Integral, Latch, Transparent, NormalizeAngles, Forward, Right, Up, Rotate, ToAngles, RandomUnit, Multiplexer, Demultiplexer, SelectEight, ClampVectors, AnglesRadians, ToStringValue
}

[Icon( "open_with" ), Title( "Wire Vector Gate" )]
public sealed class SWVectorGate : SWVectorSource
{
	[Property, ClientEditable] public SWVectorOp Operation { get; set; }
	public SWVectorSource A { get; set; }
	public SWVectorSource B { get; set; }
	public SWVectorSource[] Extra = new SWVectorSource[6];
	public float Scalar { get; set; }
	public float Min { get; set; }
	public float Max { get; set; }
	Vector3 _last;
	Vector3 _memory;
	bool _high;

	public void Clk( float value )
	{
		if ( value > 0f && !_high ) _memory = Read( A );
		_high = value > 0f;
	}

	public void Clear() { _memory = Vector3.Zero; }

	public override string DeviceName => Operation.ToString();

	public override Vector3 PositionAt( int slot ) => slot == (int)Scalar ? Sample : Vector3.Zero;
	public override Vector3 Calculate( float dt ) => Apply( Read( A ), Read( B ), dt );

	public Vector3 Apply( Vector3 a, Vector3 b, float dt )
	{
		Vector3 previous = _last;
		_last = a;
		switch ( Operation )
		{
			case SWVectorOp.Add:
				a += b;
				foreach ( var next in Extra ) a += Read( next );
				return a;
			case SWVectorOp.RandomUnit:
				return new Vector3( (float)Game.Random.NextDouble(), (float)Game.Random.NextDouble(), (float)Game.Random.NextDouble() ).Normal;
			case SWVectorOp.Multiplexer:
			case SWVectorOp.SelectEight:
				int pick = (int)Scalar;
				if ( Operation == SWVectorOp.Multiplexer && (pick < 1 || pick > 8) ) return Vector3.Zero;
				return pick <= 1 ? a : pick == 2 ? b : Read( Extra[Math.Min(8,pick)-3] );
			case SWVectorOp.ClampVectors: return SWAngleGate.ClampAxes( a, b, Read(Extra[0]) );
			case SWVectorOp.Subtract: return a - b;
			case SWVectorOp.Negate: return -a;
			case SWVectorOp.Multiply: return a * b;
			case SWVectorOp.Divide: return new Vector3( SWMath.Divide( a.x, b.x ), SWMath.Divide( a.y, b.y ), SWMath.Divide( a.z, b.z ) );
			case SWVectorOp.Scale: return a * Scalar;
			case SWVectorOp.DivideBy: return a * SWMath.Divide( 1f, Scalar );
			case SWVectorOp.Normalize: return a.Normal;
			case SWVectorOp.Cross: return a.Cross( b );
			case SWVectorOp.Absolute: return new Vector3( MathF.Abs( a.x ), MathF.Abs( a.y ), MathF.Abs( a.z ) );
			case SWVectorOp.Round: return new Vector3( MathF.Round( a.x ), MathF.Round( a.y ), MathF.Round( a.z ) );
			case SWVectorOp.Longer: return a.Length > b.Length ? a : b;
			case SWVectorOp.Shorter: return a.Length < b.Length ? a : b;
			case SWVectorOp.LeftShift: return new Vector3( a.y, a.z, a.x );
			case SWVectorOp.RightShift: return new Vector3( a.z, a.x, a.y );
			case SWVectorOp.Clamp: return new Vector3( SWMath.Limit( a.x, Min, Max ), SWMath.Limit( a.y, Min, Max ), SWMath.Limit( a.z, Min, Max ) );
			case SWVectorOp.Select: return Scalar > 0f ? a : b;
			case SWVectorOp.Derivative: return (a - previous) * SWMath.Divide( 1f, dt );
			case SWVectorOp.Integral: _memory += a * dt; return _memory;
			case SWVectorOp.Latch: return _memory;
			case SWVectorOp.Transparent: if ( _high ) _memory = a; return _memory;
			case SWVectorOp.NormalizeAngles: return new Vector3( SWMath.Wrap( a.x, 360f ), SWMath.Wrap( a.y, 360f ), SWMath.Wrap( a.z, 360f ) );
			case SWVectorOp.Forward: return Rotation.From( a.x, a.y, a.z ).Forward;
			case SWVectorOp.Right: return Rotation.From( a.x, a.y, a.z ).Right;
			case SWVectorOp.Up: return Rotation.From( a.x, a.y, a.z ).Up;
			case SWVectorOp.Rotate: return Rotation.From( b.x, b.y, b.z ) * a;
			case SWVectorOp.AnglesRadians:
			case SWVectorOp.ToAngles:
				if ( a.Length < 0.0001f ) return Vector3.Zero;
				var angles = Rotation.LookAt( a.Normal, Vector3.Up ).Angles();
				var degrees = new Vector3( angles.pitch, angles.yaw, angles.roll );
				return Operation == SWVectorOp.AnglesRadians ? degrees * (MathF.PI / 180f) : degrees;
		}
		return a;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Vector" );
		if ( p.Link( "A", SWLink.Vector ) ) A = p.Source as SWVectorSource;
		if ( p.Link( "B", SWLink.Vector ) ) B = p.Source as SWVectorSource;
		p.Reference( "Angle", SWLink.Angle );
		p.Reference( "String", SWLink.Text, 1 );
		for ( int i = 0; i < 8; i++ )
		{
			string key = "ABCDEFGH".Substring(i,1);
			if ( i >= 2 && p.Link( key, SWLink.Vector ) ) Extra[i-2] = p.Source as SWVectorSource;
			p.Reference( key, SWLink.Vector, i+1 );
		}
		if ( p.Number( "Scalar" ) ) Scalar = p.Value;
		if ( p.Number( "Min" ) ) Min = p.Value;
		if ( p.Number( "Max" ) ) Max = p.Value;
		if ( p.Number( "Clk" ) ) Clk( p.Value );
		if ( p.Pulse( "Clear" ) ) Clear();
	}
}

public enum SWMeasureOp { Length, Dot, Distance, Degrees, Radians, Equal, NotEqual, Greater, Less, GreaterOrEqual, LessOrEqual }

[Icon( "architecture" ), Title( "Wire Vector Measure" )]
public sealed class SWMeasure : SWNumber
{
	[Property, ClientEditable] public SWMeasureOp Operation { get; set; }
	public SWVectorSource A { get; set; }
	public SWVectorSource B { get; set; }
	public override string DeviceName => Operation.ToString();
	public override float Evaluate( float dt )
	{
		var a = SWVectorSource.Read( A );
		var b = SWVectorSource.Read( B );
		switch ( Operation )
		{
			case SWMeasureOp.Dot: return a.Dot( b );
			case SWMeasureOp.Distance: return (a - b).Length;
			case SWMeasureOp.Degrees:
			case SWMeasureOp.Radians:
				if ( a.Length == 0f || b.Length == 0f ) return 0f;
				float angle = MathF.Acos( SWMath.Limit( a.Normal.Dot( b.Normal ), -1f, 1f ) );
				return Operation == SWMeasureOp.Degrees ? angle * 180f / MathF.PI : angle;
			case SWMeasureOp.Equal: return (a - b).Length < 0.001f ? 1f : 0f;
			case SWMeasureOp.NotEqual: return (a - b).Length < 0.001f ? 0f : 1f;
			case SWMeasureOp.Greater: return a.Length > b.Length ? 1f : 0f;
			case SWMeasureOp.Less: return a.Length < b.Length ? 1f : 0f;
			case SWMeasureOp.GreaterOrEqual: return a.Length >= b.Length ? 1f : 0f;
			case SWMeasureOp.LessOrEqual: return a.Length <= b.Length ? 1f : 0f;
		}
		return a.Length;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "A", SWLink.Vector ) ) A = p.Source as SWVectorSource;
		if ( p.Link( "B", SWLink.Vector ) ) B = p.Source as SWVectorSource;
	}
}

// Additional typed outputs sample the owning device's last host selection.
public sealed class SWChannelSource : SWVectorSource
{
	public SWDevice Device { get; set; }
	public int Slot { get; set; }
	public override GameObject Marked => Device.IsValid() && Device.Active ? Device.EntityAt( Slot ) : null;
	public override Vector3 Calculate( float dt ) => Device.IsValid() && Device.Active ? Device.PositionAt( Slot ) : Vector3.Zero;
}
