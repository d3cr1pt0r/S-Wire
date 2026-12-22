// Connections are symmetric. A fixed step samples the opposite inputs, never its outputs.
public class SWConnector : SWMemory
{
	[Property, ClientEditable] public int Channel { get; set; }
	[Property, ClientEditable] public float JoinDistance { get; set; } = 5f;
	public virtual int Mode => 0;
	public virtual bool Plug => false;
	public SWConnector Peer { get; set; }
	public SWMemoryEndpoint Local { get; set; }
	public SWOutput Connected = new SWOutput();
	public float[] Input = new float[8];
	public SWOutput[] Lines = new SWOutput[8];
	public float Eject { get; set; }
	public SWArray InputArray { get; set; }
	public bool UsesArray => this is SWLineConnector line && line.ArrayInput;
	public SW2Value ReceivedItems { get; private set; }
	List<float> _received = new List<float>();
	public override List<float> NumericArray => _received;
	float _scan;
	bool _linked;
	const float PullDistance = 4f;
	public bool Seated { get; set; }
	public SWConnector Released { get; set; }
	FixedJoint _joint;
	bool _latched;
	public void Unseat()
	{
		if ( _joint.IsValid() ) _joint.Destroy();
		_joint = null;
		_latched = false;
		Seated = false;
	}
	// Both model origins sit at their mounting face. Seat the plug above the socket.
	public Vector3 Seat => WorldPosition + WorldRotation.Up * (GetComponent<BoxCollider>().IsValid() ? GetComponent<BoxCollider>().Scale.z * WorldScale.z + 0.1f : 0f);

	public void SeatPlug()
	{
		if ( !Plug || !Peer.IsValid() ) return;
		if ( _latched )
		{
			if ( !_joint.IsValid() ) { Released = Peer; Unpair(); }
			return;
		}
		var body = GetComponent<Rigidbody>();
		if ( !body.IsValid() || body.IsProxy || !body.MotionEnabled || GetComponentInChildren<FixedJoint>().IsValid() ) return;
		var goal = Peer.Seat;
		if ( Seated && (goal - WorldPosition).Length > PullDistance )
		{
			Released = Peer;
			Unpair();
			return;
		}
		// Let the physics gun move the plug freely after the initial snap.
		if ( Seated && Player.IsHeld( GameObject.Root ) ) return;
		Seated = true;
		WorldRotation = Peer.WorldRotation;
		WorldPosition = goal;
		var socket = Peer.GetComponent<Rigidbody>();
		body.Velocity = socket.IsValid() ? socket.Velocity : Vector3.Zero;
		body.AngularVelocity = socket.IsValid() ? socket.AngularVelocity : Vector3.Zero;
		float limit = Peer is SWSocketDevice jack && jack.BreakForce > 0f ? jack.BreakForce :
			Peer is SWDataSocket data && data.WeldOnPlug ? MathF.Max(0,data.WeldStrength) : -1f;
		if ( limit >= 0f && socket.IsValid() )
		{
			_joint = GameObject.AddComponent<FixedJoint>();
			_joint.Body = socket.GameObject;
			_joint.BreakForce = SWMath.Limit( limit, 0f, 1000000f );
			_joint.EnableCollision = false;
			_latched = true;
			if ( Mode == 0 && Scene.Camera.IsValid() ) Sound.Play( "sounds/ui/ui.weapon.switch.sound", WorldPosition );
		}
	}

	bool InRange( SWConnector other )
	{
		var socket = Plug ? other : this;
		var plug = Plug ? this : other;
		return (plug.WorldPosition - socket.Seat).Length <= SWMath.Limit( MathF.Min( JoinDistance, other.JoinDistance ), 1f, 256f );
	}
	int Count => Mode == 1 ? 4 : 8;

	bool Matches( SWConnector other )
	{
		if ( !other.IsValid() || !other.Active || other == this || Mode != other.Mode || Channel != other.Channel ) return false;
		if ( Eject > 0f || other.Eject > 0f || !SharesOwner( other.GameObject ) ) return false;
		if ( Mode == 1 ) return Channel != 0;
		return Plug != other.Plug && Released != other && other.Released != this && InRange( other );
	}

	public void ClearSignals()
	{
		_received.Clear();
		ReceivedItems = null;
		for ( int i = 0; i < Count; i++ ) Send( Lines[i], 0 );
	}

	void Unpair()
	{
		Unseat();
		if ( Peer.IsValid() && Peer.Peer == this )
		{
			Peer.Unseat();
			var other = Peer;
			other.Peer = null;
			if ( Mode == 0 ) other.ClearSignals();
		}
		Peer = null;
		if ( Mode == 0 ) ClearSignals();
	}

	void Search()
	{
		float nearest = float.MaxValue;
		foreach ( var candidate in Scene.GetAllComponents<SWConnector>() )
		{
			if ( Mode != 1 && candidate.Peer.IsValid() || !Matches( candidate ) ) continue;
			var plug = Plug ? this : candidate;
			var socket = Plug ? candidate : this;
			float distance = Mode == 1 ? (WorldPosition - candidate.WorldPosition).Length : (plug.WorldPosition - socket.Seat).Length;
			// Don't snap against a distant physics-gun target that would instantly
			// pull the plug back out. Releasing it in the join radius also docks it.
			if ( Mode != 1 && distance > PullDistance && Player.IsHeld( plug.GameObject.Root ) ) continue;
			if ( distance < nearest ) { Peer = candidate; nearest = distance; }
		}
		if ( Peer.IsValid() )
		{
			if ( Mode != 1 || !Peer.Peer.IsValid() ) Peer.Peer = this;
			if ( Plug ) SeatPlug();
			else if ( Mode != 1 ) Peer.SeatPlug();
		}
	}

	SWMemoryEndpoint Remote()
	{
		if ( !Matches( Peer ) || !Peer.Local.IsValid() || !Peer.Local.Active || !Peer.Local.AcceptsWriteFrom( this ) ) return null;
		return Peer.Local;
	}
	// Wiremod skips missing and nonnumeric entries in a mixed pair. An
	// unplug or a retired input clears the whole previously sent frame.
	public float Sent( int index, float missing )
	{
		if ( !UsesArray ) return Input[index];
		if ( !InputArray.IsValid() || !InputArray.Active ) return 0;
		if ( index >= InputArray.CountUsed || InputArray.ArrayValue != null && InputArray.ArrayValue.Items.Values[index].Kind != "n" ) return missing;
		return InputArray.Read( index + 1 );
	}

	public override float Read( float address )
	{
		if ( Mode != 2 ) return Peer.IsValid() && address >= 0f && address < Count ? Peer.Sent( (int)address, 0 ) : 0f;
		var memory = Remote();
		return memory == null ? 0f : memory.Read( address );
	}
	public override bool WriteCell( float address, float value )
	{
		var memory = Mode == 2 ? Remote() : null;
		return memory != null && memory.WriteCell( address, value );
	}

	public override float Evaluate( float dt )
	{
		if ( Released.IsValid() && !InRange( Released ) ) Released = null;
		if ( (Seated && !Peer.IsValid()) || (Peer.IsValid() && !Matches( Peer )) ) Unpair();
		if ( Seated ) SeatPlug();
		_scan -= dt;
		if ( _scan <= 0f )
		{
			_scan = 0.1f;
			if ( Mode == 1 ) Peer = null;
			if ( !Peer.IsValid() && Eject <= 0f ) Search();
		}
		bool paired = Peer.IsValid() && Peer.Active && (Mode == 1 || Peer.Peer == this) && Eject <= 0f;
		if ( !UsesArray && (paired || _linked) )
			for ( int i = 0; i < Count; i++ ) Send( Lines[i], paired ? Peer.Sent( i, Lines[i]?.Value ?? 0 ) : 0 );
		_received.Clear();
		ReceivedItems = null;
		if ( UsesArray && paired )
		{
			if ( Peer.UsesArray )
			{
				var source = Peer.InputArray;
				if ( source.IsValid() && source.Active )
				{
					for ( int i = 1; i <= source.CountUsed; i++ ) _received.Add( source.Read( i ) );
					ReceivedItems = source.ArrayValue;
				}
			}
			else for ( int i = 0; i < 8; i++ ) _received.Add( Peer.Input[i] );
		}
		_linked = paired;
		Send( Connected, paired ? 1f : 0f );
		return paired ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		Unpair();
		_received.Clear();
		Send( Connected, 0f );
		for ( int i = 0; i < Count; i++ ) Send( Lines[i], 0f );
		base.ReleaseOutputs();
	}

	protected override void DefinePorts( SWPorts p )
	{
		p.Output( "Connected", Connected );
		if ( p.Number( "Eject" ) )
		{
			Eject = p.Value;
			if ( Eject > 0f && Peer.IsValid() )
			{
				if ( Mode != 1 )
				{
					var plug = Plug ? this : Peer;
					var body = plug.GetComponent<Rigidbody>();
					if ( plug.Seated && body.IsValid() && !body.IsProxy && body.MotionEnabled )
					{
						body.Velocity = plug.Peer.WorldRotation.Up * 140f;
						plug.Released = plug.Peer;
					}
				}
				Unpair();
			}
		}
		if ( Mode == 0 && (UsesArray || p.Releasing) )
		{
			if ( p.Link( "In", SWLink.Array ) ) InputArray = p.Source as SWArray;
			p.Reference( "Out", SWLink.Array, 1 );
		}
		if ( UsesArray && !p.Releasing ) return;
		if ( Mode == 2 )
		{
			if ( p.Link( "Memory", SWLink.Bank ) ) Local = p.Source as SWMemoryEndpoint;
			p.Reference( "Memory" );
		}
		for ( int i = 0; i < Count; i++ )
		{
			string line = "ABCDEFGH".Substring( i, 1 );
			if ( p.Number( line ) ) Input[i] = p.Value;
			if ( Lines[i] == null ) Lines[i] = new SWOutput();
			p.Output( line, Lines[i] );
		}
	}
}

public class SWLineConnector : SWConnector
{
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	bool _arrayInput;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Use array ports" )] public bool ArrayInput
	{
		get => _arrayInput;
		set
		{
			if ( _arrayInput == value ) return;
			var old = BeforePortEdit();
			_arrayInput = value;
			if ( old == null ) return;
			CommitPorts( old );
			for ( int i = 0; i < Input.Length; i++ ) Input[i] = 0;
			InputArray = null;
			ClearSignals();
			if ( Peer.IsValid() ) Peer.ClearSignals();
		}
	}
	protected override int Layout => ArrayInput ? 1 : 0;
}

[Icon( "memory" ), Title( "Wire Plug" )]
public sealed class SWPlug : SWLineConnector
{
	public override string DeviceName => "Plug";

	public override bool Plug => true;
}

[Icon( "memory" ), Title( "Wire Socket" )]
public sealed class SWSocketDevice : SWLineConnector
{
	public override string DeviceName => "Socket";
	[Property, ClientEditable] public float BreakForce { get; set; } = 5000f;
}

[Icon( "memory" ), Title( "Wire Two-way Radio" )]
public sealed class SWDuplex : SWConnector
{
	public override string DeviceName => "Two-way Radio";

	public override int Mode => 1;
}

[Icon( "memory" ), Title( "Wire Data Plug" )]
public sealed class SWDataPlug : SWConnector
{
	public override string DeviceName => "Data Plug";

	public override bool Plug => true;
	public override int Mode => 2;
}

[Icon( "memory" ), Title( "Wire Data Socket" )]
public sealed class SWDataSocket : SWConnector
{
	public override string DeviceName => "Data Socket";
	[Property, ClientEditable] public bool WeldOnPlug { get; set; } = true;
	[Property, ClientEditable] public float WeldStrength { get; set; } = 5000f;

	public override int Mode => 2;
}
