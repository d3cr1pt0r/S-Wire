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
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	SWVectorOp _operation;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public SWVectorOp Operation
	{
		get => _operation;
		set
		{
			if ( value == _operation || (int)value < 0 || (int)value > (int)SWVectorOp.ToStringValue ) return;
			var previous = BeforePortEdit();
			string oldScalar = ScalarName;
			_operation = value;
			if ( previous != null ) CommitPorts( previous );
			_last = Vector3.Zero;
			if ( value != SWVectorOp.Latch && value != SWVectorOp.Transparent ) _high = false;
			if ( !_high ) _memory = Vector3.Zero;
			if ( value != SWVectorOp.Clamp ) Min = Max = 0;
			if ( oldScalar != ScalarName ) Scalar = 0;
		}
	}
	protected override int Layout => (int)Operation;
	public SWVectorSource A { get; set; }
	public SWVectorSource B { get; set; }
	SWVectorSource _lower, _upper;
	public SWOutput Yaw = new SWOutput();
	public SWOutput Pitch = new SWOutput();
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

	public override Vector3 PositionAt( int slot ) => slot == MathF.Floor( Scalar ) ? Sample : Vector3.Zero;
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
				int sel = (int)MathF.Floor( Scalar );
				if ( sel < 1 || sel > 8 ) return Vector3.Zero;
				if ( A.IsValid() && --sel == 0 ) return a;
				if ( B.IsValid() && --sel == 0 ) return b;
				foreach ( var item in Extra ) if ( item.IsValid() && --sel == 0 ) return Read( item );
				return Vector3.Zero;
			case SWVectorOp.SelectEight:
				float pick = Math.Clamp( Scalar, 1f, 8f );
				if ( pick != MathF.Floor( pick ) ) return Vector3.Zero;
				return pick == 1 ? a : pick == 2 ? b : Read( Extra[(int)pick-3] );
			case SWVectorOp.ClampVectors: return SWAngleGate.ClampAxes( a, Read( _lower ), Read( _upper ) );
			case SWVectorOp.Subtract: return a - b;
			case SWVectorOp.Negate: return -a;
			case SWVectorOp.Multiply: return a * b;
			case SWVectorOp.Divide: return new Vector3( SWMath.Divide( a.x, b.x ), SWMath.Divide( a.y, b.y ), SWMath.Divide( a.z, b.z ) );
			case SWVectorOp.Scale: return a * Scalar;
			case SWVectorOp.DivideBy: return a * SWMath.Divide( 1f, Scalar );
			case SWVectorOp.Normalize: return a.Normal;
			case SWVectorOp.Cross: return a.Cross( b );
			case SWVectorOp.Absolute: return new Vector3( MathF.Abs( a.x ), MathF.Abs( a.y ), MathF.Abs( a.z ) );
			case SWVectorOp.Round: return new Vector3( MathF.Round( a.x, MidpointRounding.AwayFromZero ), MathF.Round( a.y, MidpointRounding.AwayFromZero ), MathF.Round( a.z, MidpointRounding.AwayFromZero ) );
			case SWVectorOp.Longer: return a.Length > b.Length ? a : b;
			case SWVectorOp.Shorter: return a.Length < b.Length ? a : b;
			case SWVectorOp.LeftShift: return new Vector3( a.y, a.z, a.x );
			case SWVectorOp.RightShift: return new Vector3( a.z, a.x, a.y );
			case SWVectorOp.Clamp: return SWAngleGate.ClampAxes( a, new Vector3( Min, Min, Min ), new Vector3( Max, Max, Max ) );
			case SWVectorOp.Select: return Scalar > 0f ? a : b;
			case SWVectorOp.Derivative: return (a - previous) * SWMath.Divide( 1f, dt );
			case SWVectorOp.Integral: _memory += a * dt; if ( _memory.Length > 100000 ) _memory = _memory.Normal * 100000; return _memory;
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
		var op = Operation;
		if ( op == SWVectorOp.Demultiplexer )
		{
			for ( int i = 0; i < 8; i++ ) p.Reference( "ABCDEFGH".Substring( i, 1 ), SWLink.Vector, i+1 );
		}
		else if ( op == SWVectorOp.ToStringValue ) p.Reference( "String", SWLink.Text, 1 );
		else if ( op == SWVectorOp.ToAngles || op == SWVectorOp.AnglesRadians )
		{
			p.Output( "Yaw", Yaw );
			p.Output( "Pitch", Pitch );
			p.Reference( "Angle", SWLink.Angle );
		}
		else { base.DefinePorts( p ); p.Reference( "Vector", SWLink.Vector ); }

		bool release = p.Releasing;
		if ( op == SWVectorOp.RandomUnit && !release ) return;
		bool route = op == SWVectorOp.Multiplexer || op == SWVectorOp.Demultiplexer;
		bool latch = op == SWVectorOp.Latch || op == SWVectorOp.Transparent;
		bool letters = op == SWVectorOp.Add || op == SWVectorOp.SelectEight || op == SWVectorOp.Multiplexer;
		if ( (route || release) && p.Number( "Sel" ) ) Scalar = p.Value;
		if ( (op == SWVectorOp.SelectEight || release) && p.Number( "Choice" ) ) Scalar = p.Value;
		if ( (latch || op == SWVectorOp.Demultiplexer || release) && p.Link( "In", SWLink.Vector ) ) A = p.Source as SWVectorSource;
		if ( (release || !latch && op != SWVectorOp.Demultiplexer) && p.Link( "A", SWLink.Vector ) ) A = p.Source as SWVectorSource;
		if ( release || letters || op == SWVectorOp.Subtract || op == SWVectorOp.Multiply || op == SWVectorOp.Divide ||
			op == SWVectorOp.Cross || op == SWVectorOp.Longer || op == SWVectorOp.Shorter || op == SWVectorOp.Select )
			if ( p.Link( "B", SWLink.Vector ) ) B = p.Source as SWVectorSource;
		if ( (op == SWVectorOp.Rotate || release) && p.Link( "B", SWLink.Angle ) ) B = p.Source as SWVectorSource;
		if ( letters || release )
			for ( int i = 0; i < 6; i++ )
				if ( p.Link( "CDEFGH".Substring( i, 1 ), SWLink.Vector ) ) Extra[i] = p.Source as SWVectorSource;
		if ( (ScalarName == "B" || release) && p.Number( "B" ) ) Scalar = p.Value;
		if ( (op == SWVectorOp.Select || release) && p.Number( "Scalar" ) ) Scalar = p.Value;
		if ( op == SWVectorOp.Clamp || release )
		{
			if ( p.Number( "Min" ) ) Min = p.Value;
			if ( p.Number( "Max" ) ) Max = p.Value;
		}
		if ( op == SWVectorOp.ClampVectors || release )
		{
			if ( p.Link( "Min", SWLink.Vector ) ) _lower = p.Source as SWVectorSource;
			if ( p.Link( "Max", SWLink.Vector ) ) _upper = p.Source as SWVectorSource;
		}
		if ( (latch || release) && p.Number( "Clk" ) ) Clk( p.Value );
		if ( (latch || op == SWVectorOp.Integral) && p.Pulse( "Clear" ) ) Clear();
	}

	string ScalarName => Operation == SWVectorOp.Scale || Operation == SWVectorOp.DivideBy ? "B" :
		Operation == SWVectorOp.Multiplexer || Operation == SWVectorOp.Demultiplexer ? "Sel" :
		Operation == SWVectorOp.SelectEight ? "Choice" : Operation == SWVectorOp.Select ? "Scalar" : "";

	public string LegacyInput( string name )
	{
		if ( name == "Scalar" && ScalarName != "" ) return ScalarName;
		if ( name == "A" && (Operation == SWVectorOp.Demultiplexer || Operation == SWVectorOp.Latch || Operation == SWVectorOp.Transparent) ) return "In";
		if ( Operation == SWVectorOp.ClampVectors ) return name == "B" ? "Min" : name == "C" ? "Max" : name;
		return name;
	}

	protected override void Step( float dt )
	{
		base.Step( dt );
		if ( Operation == SWVectorOp.ToAngles || Operation == SWVectorOp.AnglesRadians )
		{
			Send( Yaw, Sample.y );
			Send( Pitch, Sample.x );
		}
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Yaw, 0 );
		Send( Pitch, 0 );
	}
}

public enum SWMeasureOp { Length, Dot, Distance, Degrees, Radians, Equal, NotEqual, Greater, Less, GreaterOrEqual, LessOrEqual }

[Icon( "architecture" ), Title( "Wire Vector Measure" )]
public sealed class SWMeasure : SWNumber
{
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	SWMeasureOp _operation;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public SWMeasureOp Operation
	{
		get => _operation;
		set
		{
			if ( value == _operation || (int)value < 0 || (int)value > (int)SWMeasureOp.LessOrEqual ) return;
			var previous = BeforePortEdit();
			_operation = value;
			if ( previous != null ) InputsChanged( previous );
			if ( value == SWMeasureOp.Length ) B = null;
		}
	}
	protected override int Layout => (int)Operation;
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
			case SWMeasureOp.Equal: return a.x == b.x && a.y == b.y && a.z == b.z ? 1f : 0f;
			case SWMeasureOp.NotEqual: return a.x == b.x && a.y == b.y && a.z == b.z ? 0f : 1f;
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
		if ( (Operation != SWMeasureOp.Length || p.Releasing) && p.Link( "B", SWLink.Vector ) ) B = p.Source as SWVectorSource;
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
