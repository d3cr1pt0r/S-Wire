public enum SWCalendarOp { ServerTime, OsTime, OsDate, TimeDateDecoder }

[Title( "Wire Time and Date" )]
public sealed class SWCalendar : SWNumber
{
	[Property, ClientEditable] public SWCalendarOp Operation { get; set; }
	public override string DeviceName => Operation.ToString();
	public float Clock, SecondsOfDay, Date;
	public SWOutput Hours = new SWOutput();
	public SWOutput Minutes = new SWOutput();
	public SWOutput Seconds = new SWOutput();
	public SWOutput Year = new SWOutput();
	public SWOutput Day = new SWOutput();
	float _saved;

	public override float Evaluate( float dt )
	{
		if ( Operation == SWCalendarOp.ServerTime )
		{
			if ( Clock != 0f ) _saved = Time.Now;
			return _saved;
		}
		if ( Operation == SWCalendarOp.TimeDateDecoder )
		{
			Send( Hours, MathF.Floor( SecondsOfDay / 3600f ) );
			Send( Minutes, MathF.Floor( SecondsOfDay / 60f ) % 60f );
			Send( Seconds, MathF.Floor( SecondsOfDay ) % 60f );
			Send( Year, MathF.Floor( Date / 366f ) );
			Send( Day, MathF.Floor( Date ) % 366f );
			return SecondsOfDay;
		}
		var now = DateTime.Now;
		if ( Operation == SWCalendarOp.OsTime ) return now.Hour * 3600 + now.Minute * 60 + now.Second;
		return now.Year * 366 + now.DayOfYear;
	}
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Hours, 0f ); Send( Minutes, 0f ); Send( Seconds, 0f ); Send( Year, 0f ); Send( Day, 0f );
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Clk" ) ) Clock = p.Value;
		if ( p.Number( "Time" ) ) SecondsOfDay = p.Value;
		if ( p.Number( "Date" ) ) Date = p.Value;
		p.Output( "Hours", Hours ); p.Output( "Minutes", Minutes ); p.Output( "Seconds", Seconds );
		p.Output( "Year", Year ); p.Output( "Day", Day );
	}
}

[Title( "Wire Quadratic Formula" )]
public sealed class SWQuadratic : SWNumber
{
	public override string DeviceName => "Quadratic";
	public float A, B, C;
	public SWOutput Pos = new SWOutput();
	public SWOutput Neg = new SWOutput();
	public override float Evaluate( float dt )
	{
		double d = (double)B * B - 4.0 * A * C;
		bool valid = A != 0f && d >= 0;
		double root = valid ? Math.Sqrt( d ) : 0;
		Send( Pos, valid ? (float)((-B + root) / (2.0 * A)) : 0f );
		Send( Neg, valid ? (float)((-B - root) / (2.0 * A)) : 0f );
		return valid ? 1f : 0f;
	}
	protected override void ReleaseOutputs() { base.ReleaseOutputs(); Send( Pos, 0f ); Send( Neg, 0f ); }
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A" ) ) A = p.Value;
		if ( p.Number( "B" ) ) B = p.Value;
		if ( p.Number( "C" ) ) C = p.Value;
		p.Output( "Pos", Pos ); p.Output( "Neg", Neg );
	}
}

[Title( "Wire RAM 64x64" )]
public sealed class SWGridRam : SWNumber
{
	public override string DeviceName => "RAM 64x64";
	float[] _cells = new float[4096];
	public float ReadX, ReadY, WriteX, WriteY, Data;
	bool _high, _reset;
	public static int Address( float x, float y ) => x >= 0 && x < 64 && y >= 0 && y < 64 ? (int)x + 64*(int)y : -1;
	void Store()
	{
		int i = Address( WriteX, WriteY );
		if ( i >= 0 && !_reset ) _cells[i] = Data;
	}
	public override float Evaluate( float dt )
	{
		if ( _high ) Store();
		int i = Address( ReadX, ReadY );
		return i < 0 ? 0f : _cells[i];
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "AddrReadX" ) ) ReadX = p.Value;
		if ( p.Number( "AddrReadY" ) ) ReadY = p.Value;
		if ( p.Number( "AddrWriteX" ) ) WriteX = p.Value;
		if ( p.Number( "AddrWriteY" ) ) WriteY = p.Value;
		if ( p.Number( "Data" ) ) Data = p.Value;
		if ( p.Number( "Clk" ) ) { _high = p.Value > 0f; if ( _high ) Store(); }
		if ( p.Number( "Reset" ) ) { _reset = p.Value > 0f; if ( _reset && p.Changed ) Array.Clear( _cells, 0, 4096 ); }
	}
}

[Title( "Wire Write Only Memory" )]
public sealed class SWWriteOnly : SWNumber
{
	public override string DeviceName => "Write Only Memory";
	float[] _cells = new float[4];
	float _address, _data;
	bool _high;
	void Store() { if ( _address >= 0f && _address < 4f ) _cells[(int)_address] = _data; }
	public override float Evaluate( float dt ) { if ( _high ) Store(); return 0f; }
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "AddrWrite" ) ) _address = p.Value;
		if ( p.Number( "Data" ) ) _data = p.Value;
		if ( p.Number( "Clk" ) ) { _high = p.Value > 0f; if ( _high ) Store(); }
	}
}

public enum SWAngleOp
{
	Add, Subtract, Negate, Multiply, Scale, Divide, Compose, Decompose, Directions, Normalize,
	Round, Identity, Delta, Select, Equal, NotEqual, ShiftLeft, ShiftRight, ClampNumbers, ClampAngles, ToStringValue
}

[Title( "Wire Angle Gate" )]
public sealed class SWAngleGate : SWVectorSource
{
	[Property, ClientEditable] public SWAngleOp Operation { get; set; }
	public override string DeviceName => "Angle " + Operation;
	public SWVectorSource[] Inputs = new SWVectorSource[8];
	public float Pitch, Yaw, Roll, Scalar, Choice, Min, Max;
	public SWOutput Result = new SWOutput();
	Vector3 _previous;

	public static Vector3 ClampAxes( Vector3 v, Vector3 lo, Vector3 hi )
	{
		return new Vector3( Math.Clamp( v.x, MathF.Min(lo.x,hi.x), MathF.Max(lo.x,hi.x) ),
			Math.Clamp( v.y, MathF.Min(lo.y,hi.y), MathF.Max(lo.y,hi.y) ),
			Math.Clamp( v.z, MathF.Min(lo.z,hi.z), MathF.Max(lo.z,hi.z) ) );
	}

	public override Vector3 Calculate( float dt )
	{
		var a = Read( Inputs[0] );
		var b = Read( Inputs[1] );
		var prev = _previous;
		_previous = a;
		Send( Result, Operation == SWAngleOp.Equal && a == b || Operation == SWAngleOp.NotEqual && a != b ? 1f : 0f );
		switch ( Operation )
		{
			case SWAngleOp.Add:
				for ( int i = 1; i < 8; i++ ) a += Read( Inputs[i] );
				return a;
			case SWAngleOp.Subtract: return a-b;
			case SWAngleOp.Negate: return -a;
			case SWAngleOp.Multiply: return a*b;
			case SWAngleOp.Scale: return a*Scalar;
			case SWAngleOp.Divide: return new Vector3( SWMath.Divide(a.x,b.x), SWMath.Divide(a.y,b.y), SWMath.Divide(a.z,b.z) );
			case SWAngleOp.Compose: return new Vector3( Pitch, Yaw, Roll );
			case SWAngleOp.Normalize: return new Vector3( SWMath.Wrap(a.x,360f), SWMath.Wrap(a.y,360f), SWMath.Wrap(a.z,360f) );
			case SWAngleOp.Round: return new Vector3( MathF.Round(a.x), MathF.Round(a.y), MathF.Round(a.z) );
			case SWAngleOp.Delta: return (a-prev)*SWMath.Divide(1f,dt);
			case SWAngleOp.Select: return Read( Inputs[Math.Clamp((int)Choice,1,8)-1] );
			case SWAngleOp.ShiftLeft: return new Vector3( a.y, a.z, a.x );
			case SWAngleOp.ShiftRight: return new Vector3( a.z, a.x, a.y );
			case SWAngleOp.ClampNumbers: return ClampAxes( a, new Vector3(Min,Min,Min), new Vector3(Max,Max,Max) );
			case SWAngleOp.ClampAngles: return ClampAxes( a, b, Read(Inputs[2]) );
		}
		return a;
	}
	public override Vector3 PositionAt( int slot )
	{
		var r = Rotation.From( Sample.x, Sample.y, Sample.z );
		return slot == 1 ? r.Forward : slot == 2 ? r.Right : r.Up;
	}
	public static string Triple( Vector3 v ) => "[" + SWMath.Format(v.x) + "," + SWMath.Format(v.y) + "," + SWMath.Format(v.z) + "]";
	protected override void ReleaseOutputs() { base.ReleaseOutputs(); Send( Result, 0f ); }
	protected override void DefinePorts( SWPorts p )
	{
		for ( int i = 0; i < 8; i++ )
			if ( p.Link( "ABCDEFGH".Substring( i, 1 ), SWLink.Angle ) ) Inputs[i] = p.Source as SWVectorSource;
		if ( p.Number( "Pitch" ) ) Pitch = p.Value;
		if ( p.Number( "Yaw" ) ) Yaw = p.Value;
		if ( p.Number( "Roll" ) ) Roll = p.Value;
		if ( p.Number( "Scalar" ) ) Scalar = p.Value;
		if ( p.Number( "Choice" ) ) Choice = p.Value;
		if ( p.Number( "Min" ) ) Min = p.Value;
		if ( p.Number( "Max" ) ) Max = p.Value;
		p.Reference( "Angle", SWLink.Angle );
		p.Output( "Pitch", X ); p.Output( "Yaw", Y ); p.Output( "Roll", Z );
		p.Output( "Out", Result );
		p.Reference( "Forward", SWLink.Vector, 1 ); p.Reference( "Right", SWLink.Vector, 2 ); p.Reference( "Up", SWLink.Vector, 3 );
		p.Reference( "String", SWLink.Text, 1 );
	}
}

public enum SWEntityOp
{
	Position, Angles, Velocity, LocalVelocity, AngularVelocity, Directions, Mass, MassCenter, WorldToLocal,
	LocalToWorld, Bearing, Elevation, Name, IsValidEntity, IsPlayer, Equal, NotEqual, Select
}

[Title( "Wire Entity Gate" )]
public sealed class SWEntityGate : SWVectorSource
{
	[Property, ClientEditable] public SWEntityOp Operation { get; set; }
	public override string DeviceName => "Entity " + Operation;
	public SWDevice[] Inputs = new SWDevice[8];
	public SWVectorSource Point;
	public float Choice;
	public SWOutput Result = new SWOutput();
	GameObject _selected;
	public override GameObject Marked => _selected;
	public override Vector3 PositionAt( int slot )
	{
		if ( !_selected.IsValid() ) return Vector3.Zero;
		var r = _selected.WorldRotation;
		return slot == 1 ? r.Forward : slot == 2 ? r.Right : r.Up;
	}
	public override Vector3 Calculate( float dt )
	{
		var obj = Resolve( Inputs[Operation == SWEntityOp.Select ? Math.Clamp((int)Choice,1,8)-1 : 0] );
		_selected = obj;
		var value = Vector3.Zero;
		float n = 0f;
		if ( Operation == SWEntityOp.Equal || Operation == SWEntityOp.NotEqual )
			n = (obj == Resolve( Inputs[1] )) == (Operation == SWEntityOp.Equal) ? 1f : 0f;
		else if ( obj.IsValid() )
		{
			var body = obj.GetComponentInParent<Rigidbody>();
			var tx = obj.WorldTransform;
			var v = Read( Point );
			switch ( Operation )
			{
				case SWEntityOp.Position: value = obj.WorldPosition; break;
				case SWEntityOp.Angles:
					var a = obj.WorldRotation.Angles();
					value = new Vector3( a.pitch, a.yaw, a.roll ); break;
				case SWEntityOp.Velocity: if ( body.IsValid() ) value = body.Velocity; break;
				case SWEntityOp.LocalVelocity: if ( body.IsValid() ) value = obj.WorldRotation.Inverse * body.Velocity; break;
				case SWEntityOp.AngularVelocity: if ( body.IsValid() ) value = body.AngularVelocity; break;
				case SWEntityOp.Mass: if ( body.IsValid() ) n = body.Mass; break;
				case SWEntityOp.MassCenter: if ( body.IsValid() ) value = body.WorldTransform.PointToWorld( body.MassCenter ); break;
				case SWEntityOp.WorldToLocal: value = tx.PointToLocal( v ); break;
				case SWEntityOp.LocalToWorld: value = tx.PointToWorld( v ); break;
				case SWEntityOp.Bearing:
				case SWEntityOp.Elevation:
					var p = tx.PointToLocal( v );
					n = MathF.Atan2( Operation == SWEntityOp.Bearing ? p.y : p.z,
						Operation == SWEntityOp.Bearing ? p.x : MathF.Sqrt(p.x*p.x+p.y*p.y) ) * (180f/MathF.PI);
					break;
				case SWEntityOp.IsValidEntity: n = 1f; break;
				case SWEntityOp.IsPlayer: n = obj.GetComponentInParent<Player>().IsValid() ? 1f : 0f; break;
			}
		}
		Send( Result, n );
		return value;
	}
	protected override void ReleaseOutputs() { _selected = null; base.ReleaseOutputs(); Send( Result, 0f ); }
	protected override void DefinePorts( SWPorts p )
	{
		for ( int i = 0; i < 8; i++ )
			if ( p.Link( "ABCDEFGH".Substring(i,1), SWLink.Entity ) ) Inputs[i] = p.Source as SWDevice;
		if ( p.Link( "Point", SWLink.Vector ) ) Point = p.Source as SWVectorSource;
		if ( p.Number( "Choice" ) ) Choice = p.Value;
		p.Output( "Out", Result ); p.Reference( "Entity", SWLink.Entity );
		p.Reference( "Vector", SWLink.Vector ); p.Reference( "Angle", SWLink.Angle );
		p.Reference( "Forward", SWLink.Vector, 1 ); p.Reference( "Right", SWLink.Vector, 2 ); p.Reference( "Up", SWLink.Vector, 3 );
		p.Reference( "Name", SWLink.Text, 1 );
	}
}
