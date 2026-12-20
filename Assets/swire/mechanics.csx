// This component owns only its working joint. The placement weld stays independent.
public class SWConstraint : SWNumber
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	protected override bool LaserEnabled => ShowLaser && !Target.IsValid();
	protected override float AimRange => Wired( "Range" ) ? _range : Reach;
	float _range;

	public SWDevice Target { get; set; }
	public float Strength { get; set; }
	public float NoCollide { get; set; } = 1f;
	[Property, ClientEditable] public float Reach { get; set; } = 128f;
	[Property, Hide] public Joint Link { get; set; }
	int _mode;
	public override GameObject Marked => Link.IsValid() ? Link.Body : null;
	void Drop()
	{
		if ( Link.IsValid() ) Link.Destroy();
		Link = null;
	}
	protected bool Engage( bool on, int mode )
	{
		if ( Link.IsValid() && (!on || _mode != mode || !CanChange( Link.Body ) || (Target.IsValid() && Resolve( Target ) != Link.Body)) ) Drop();
		if ( !on ) return false;
		if ( !Link.IsValid() )
		{
			var obj = Target.IsValid() ? Resolve( Target ) : TraceUp( AimRange ).GameObject;
			if ( !obj.IsValid() ) return false;
			var body = obj.GetComponentInParent<Rigidbody>();
			if ( !body.IsValid() || body.GameObject == GameObject || body.GameObject == Support || !CanChange( body.GameObject ) ) return false;
			_mode = mode;
			if ( mode == 0 ) Link = GameObject.AddComponent<FixedJoint>();
			else if ( mode == 1 ) Link = GameObject.AddComponent<HingeJoint>();
			else if ( mode == 2 ) Link = GameObject.AddComponent<SpringJoint>();
			else Link = GameObject.AddComponent<BallJoint>();
			// A motor spins about the hinge frame's Up, the normal of its mounting face.
			var rotation = this is SWMotor ? WorldRotation : Rotation.LookAt( WorldRotation.Up, WorldRotation.Forward );
			var frame = new Transform( WorldPosition, rotation );
			Link.Attachment = Joint.AttachmentMode.LocalFrames;
			Link.LocalFrame1 = Joint.GetBodyLocalFrame( GameObject, frame );
			Link.LocalFrame2 = mode == 2 ? new Transform( Vector3.Zero, Rotation.Identity ) : Joint.GetBodyLocalFrame( body.GameObject, frame );
			Link.Body = body.GameObject;
		}
		Link.EnableCollision = NoCollide <= 0f;
		Link.BreakForce = MathF.Max( 0f, Strength );
		return true;
	}
	protected override void ReleaseOutputs() { Drop(); base.ReleaseOutputs(); }
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Target", SWLink.Entity ) ) Target = p.Source as SWDevice;
		if ( p.Number( "Strength" ) ) Strength = p.Value;
		if ( p.Number( "Range" ) ) _range = SWMath.Limit( p.Value, 0f, 4096f );
		if ( p.Number( "NoCollide" ) ) NoCollide = p.Value;
	}
}

[Icon( "memory" ), Title( "Wire Constraint Latch" )]
public sealed class SWLatchJoint : SWConstraint
{
	public override string DeviceName => "Constraint Latch";
	public float Activate { get; set; }
	bool _engaged;
	bool _broken;
	public SWOutput Welded { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		if ( Activate <= 0f ) _broken = false;
		else if ( _engaged && !Link.IsValid() ) _broken = true;
		bool active = Engage( Activate > 0f && !_broken, 0 );
		_engaged = active;
		Send( Welded, active ? 1f : 0f );
		return active ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_engaged = _broken = false;
		Send( Welded, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Activate" ) ) Activate = p.Value;
		p.Output( "Welded", Welded );
	}
}

[Icon( "memory" ), Title( "Wire Grabber" )]
public sealed class SWGrabber : SWConstraint
{
	public override string DeviceName => "Grabber";
	public float Grab { get; set; }
	bool _holding;
	bool _broken;
	public SWOutput Holding { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		if ( Grab <= 0f ) _broken = false;
		else if ( _holding && !Link.IsValid() ) _broken = true;
		bool active = Engage( Grab > 0f && !_broken, 0 );
		_holding = active;
		Send( Holding, active ? 1f : 0f );
		return active ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_holding = _broken = false;
		Send( Holding, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Grab" ) ) Grab = p.Value;
		p.Output( "Holding", Holding );
		p.Reference( "Grabbed", SWLink.Entity );
	}
}

[Icon( "memory" ), Title( "Wire Motor" )]
public sealed class SWMotor : SWConstraint
{
	public override string DeviceName => "Motor";
	[Property, ClientEditable] public float Speed { get; set; } = 120f;
	[Property, ClientEditable] public float Torque { get; set; } = 10000f;
	[Property, ClientEditable] public float Friction { get; set; }
	float _torque;
	float _friction;
	public float Mul { get; set; }
	public SWOutput Angle { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		if ( !Engage( Target.IsValid() || Mul != 0f, 1 ) ) { Send( Angle, 0f ); return 0f; }
		var hinge = Link as HingeJoint;
		hinge.Motor = HingeJoint.MotorMode.TargetVelocity;
		hinge.TargetVelocity = SWMath.Limit( Speed * Mul, -1800f, 1800f );
		hinge.MaxTorque = SWMath.Limit( Wired( "Torque" ) ? _torque : Torque, 0f, 100000f );
		hinge.Friction = SWMath.Limit( Wired( "Friction" ) ? _friction : Friction, 0f, 100000f );
		Send( Angle, hinge.Angle );
		return 1f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Angle, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Mul" ) ) Mul = p.Value;
		if ( p.Number( "Torque" ) ) _torque = p.Value;
		if ( p.Number( "Friction" ) ) _friction = p.Value;
		p.Output( "Angle", Angle );
	}
}

[Icon( "memory" ), Title( "Wire Clutch" )]
public sealed class SWClutch : SWConstraint
{
	public override string DeviceName => "Clutch";
	public float Friction { get; set; }

	// Adjacent entries in an Advanced Marker are one friction pair.
	public SWDevice Pairs;
	List<BallJoint> _joints = new List<BallJoint>();
	public int PairCount => _joints.Count;

	void Trim( int count )
	{
		while ( _joints.Count > count )
		{
			var last = _joints[_joints.Count - 1];
			if ( last.IsValid() ) last.Destroy();
			_joints.RemoveAt( _joints.Count - 1 );
		}
	}
	protected override void ReleaseOutputs() { Trim( 0 ); base.ReleaseOutputs(); }

	void Pair( GameObject first, GameObject second, float friction, int index )
	{
		var joint = index < PairCount ? _joints[index] : null;
		if ( !joint.IsValid() || joint.GameObject != first || joint.Body != second )
		{
			if ( joint.IsValid() ) joint.Destroy();
			joint = first.AddComponent<BallJoint>( false );
			joint.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotCloned;
			var pivot = new Transform( first.WorldPosition, first.WorldRotation );
			joint.Attachment = Joint.AttachmentMode.LocalFrames;
			joint.LocalFrame1 = Joint.GetBodyLocalFrame( first, pivot );
			joint.LocalFrame2 = Joint.GetBodyLocalFrame( second, pivot );
			joint.Body = second;
			joint.Enabled = true;
			if ( index < PairCount ) _joints[index] = joint;
			else _joints.Add( joint );
		}
		joint.Friction = friction;
		joint.EnableCollision = NoCollide <= 0f;
	}

	public override float Evaluate( float dt )
	{
		if ( Pairs.IsValid() )
		{
			Engage( false, 1 );
			var objects = Pairs.Active ? Pairs.Entities : null;
			int n = 0;
			for ( int i = 0; objects != null && i+1 < objects.Count && i < 128; i += 2 )
			{
				var a = objects[i];
				var b = objects[i+1];
				if ( !CanChange(a) || !CanChange(b) || a == b ) continue;
				if ( !a.GetComponent<Rigidbody>().IsValid() || !b.GetComponent<Rigidbody>().IsValid() ) continue;
				Pair( a, b, SWMath.Limit(Friction,0f,100000f), n++ );
			}
			Trim( n );
			return n;
		}
		Trim( 0 );
		if ( !Engage( Friction > 0f || Target.IsValid(), 1 ) ) return 0f;
		var hinge = Link as HingeJoint;
		hinge.Motor = Friction > 0f ? HingeJoint.MotorMode.TargetVelocity : HingeJoint.MotorMode.Disabled;
		hinge.TargetVelocity = 0f;
		hinge.MaxTorque = SWMath.Limit( Friction, 0f, 100000f );
		return hinge.Angle;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Friction" ) ) Friction = p.Value;
		if ( p.Link( "Pairs", SWLink.EntityList ) ) Pairs = p.Source as SWDevice;
	}
}

// Each end belongs to one controller, even when several hydraulics share a prop.
// Keep the reverse reference so a copy of just the controller cannot delete the originals.
public sealed class SWHydraulicEnd : Component
{
	[Property, Hide] public SWHydraulic Controller { get; set; }

	protected override void OnDestroy()
	{
		// The controller may be disabled when an attached prop disappears.
		if ( Networking.IsHost && Controller.IsValid() && (Controller.First == this || Controller.Second == this) )
			Controller.GameObject.Destroy();
		base.OnDestroy();
	}
}

[Icon( "unfold_more" ), Title( "Wire Hydraulic" )]
public sealed class SWHydraulic : SWConstraint
{
	public override string DeviceName => Winch ? "Winch" : "Hydraulic";
	[Property, ClientEditable, Title( "Winch (pull only)" )] public bool Winch { get; set; }
	[Property, ClientEditable] public bool FixedAxis { get; set; }
	[Property, ClientEditable, Title( "In/Out speed" ), Range( 4f, 120f ), Step( 1f )] public float Speed { get; set; } = 16f;
	[Property, ClientEditable, Range( 1f, 20f ), Step( 0.5f )] public float RopeWidth { get; set; } = 3f;
	[Property, ClientEditable, Sandbox.UI.RopeMaterials( null )] public string RopeMaterial { get; set; } = RopeLook.RopeMaterial;
	[Property, Hide] public SWHydraulicEnd First { get; set; }
	[Property, Hide] public SWHydraulicEnd Second { get; set; }
	[Property, Hide] public bool Paired { get; set; }
	[Property, Hide] public float Length { get; set; }
	[Sync( SyncFlags.FromHost )] public float SpringConstant { get; private set; }
	[Sync( SyncFlags.FromHost )] public float SpringDamping { get; private set; }
	public SpringJoint Spring { get; private set; }

	public SWOutput TargetLength = new SWOutput();
	public SWOutput Stiffness = new SWOutput();
	public SWOutput Damper = new SWOutput();
	public SWOutput Current = new SWOutput();

	// Standalone controllers in existing saves still accept a marker on Target.
	protected override bool LaserEnabled => false;
	protected override int Layout => Paired ? 1 : 0;
	public override GameObject Marked => Paired ? (Second.IsValid() ? Second.GameObject.Parent : null) : base.Marked;
	public bool Connected => Owned( First ) && Owned( Second ) && First.GameObject.Parent.IsValid() && Second.GameObject.Parent.IsValid();
	bool Owned( SWHydraulicEnd end ) => end.IsValid() && end.Controller == this;

	float _direction, _setpoint, _constant, _damping;
	float _nextOutput;
	bool _retune;
	SliderJoint _guide;
	float _width;
	string _material;
	bool _fixed;

	static float Mass( GameObject obj )
	{
		var body = obj.GetComponentInParent<Rigidbody>();
		if ( !body.IsValid() || !body.MotionEnabled ) return 99999f;
		return body.Mass > 0f ? body.Mass : 1f;
	}

	public static bool CanJoin( GameObject a, GameObject b )
	{
		if ( !a.IsValid() || !b.IsValid() || a == b || a.Scene != b.Scene ) return false;
		var left = a.GetComponentInParent<Rigidbody>();
		var right = b.GetComponentInParent<Rigidbody>();
		return left.IsValid() && left != right;
	}

	SWHydraulicEnd Anchor( GameObject obj, Vector3 local, Rotation axis, Connection owner )
	{
		var go = new GameObject( false, "Wire Hydraulic anchor" );
		go.Parent = obj;
		go.LocalPosition = local;
		go.WorldRotation = axis;
		go.Tags.Add( "constraint" );
		var end = go.AddComponent<SWHydraulicEnd>();
		end.Controller = this;
		if ( owner != null ) Ownable.Set( go, owner );
		return end;
	}

	void NormalizeSettings()
	{
		Speed = float.IsFinite( Speed ) ? Math.Clamp( Speed, 4f, 120f ) : 16f;
		RopeWidth = float.IsFinite( RopeWidth ) ? Math.Clamp( RopeWidth, 1f, 20f ) : 3f;
		if ( string.IsNullOrWhiteSpace( RopeMaterial ) || RopeMaterial.Length > 256 || RopeMaterial.Contains( ".." ) )
			RopeMaterial = RopeLook.RopeMaterial;
	}

	// Build both new ends before replacing a live constraint. Their orientation
	// supplies the slider axis and their origins supply the two spring frames.
	public bool Join( GameObject a, Vector3 localA, GameObject b, Vector3 localB, Connection owner )
	{
		if ( !Networking.IsHost || !CanJoin( a, b ) || a.Scene != Scene || a == GameObject || b == GameObject ) return false;
		var delta = b.WorldTransform.PointToWorld( localB ) - a.WorldTransform.PointToWorld( localA );
		float distance = delta.Length;
		if ( !float.IsFinite( distance ) || distance < 0.01f ) return false;
		NormalizeSettings();
		// The slider follows the orientation of its first frame. Put that frame
		// on the fixed support so rotating a hanging weight cannot steer the axis.
		var left = a.GetComponentInParent<Rigidbody>();
		var right = b.GetComponentInParent<Rigidbody>();
		bool reverse = FixedAxis && (!right.IsValid() || left.MotionEnabled && !right.MotionEnabled);
		var axis = Rotation.LookAt( reverse ? -delta.Normal : delta.Normal );
		var first = Anchor( a, localA, axis, owner );
		var second = Anchor( b, localB, axis, owner );
		try
		{
			var from = reverse ? second.GameObject : first.GameObject;
			var to = reverse ? first.GameObject : second.GameObject;
			var spring = from.AddComponent<SpringJoint>();
			spring.Body = to;
			spring.MinLength = 0f;
			spring.MaxLength = float.MaxValue;
			spring.EnableCollision = true;
			float target = Wired( "Length" ) ? MathF.Max( 1f, _setpoint ) : distance;
			spring.RestLength = target;
			Tune( spring, a, b );
			if ( FixedAxis )
			{
				var guide = from.AddComponent<SliderJoint>();
				guide.Body = to;
				guide.MinLength = 0f;
				guide.MaxLength = 100000f;
				guide.EnableCollision = true;
			}
			RopeLook.AddLine( from, to, RopeMaterial, RopeWidth, Color.White, 0 );
			if ( !to.NetworkSpawn( true, null ) || !from.NetworkSpawn( true, null ) ) return false;

			RemoveEnds();
			First = first;
			Second = second;
			Paired = true;
			Length = target;
			Remember( spring );
			Report( distance );
			return true;
		}
		finally
		{
			if ( first != First && first.IsValid() ) first.GameObject.Destroy();
			if ( second != Second && second.IsValid() ) second.GameObject.Destroy();
		}
	}

	public bool Rebuild( Connection owner )
	{
		return Connected && Join( First.GameObject.Parent, First.LocalPosition, Second.GameObject.Parent, Second.LocalPosition, owner );
	}

	void Remember( SpringJoint spring )
	{
		Spring = spring;
		_fixed = FixedAxis;
		_width = RopeWidth;
		_material = RopeMaterial;
	}

	void Tune( SpringJoint spring, GameObject a, GameObject b )
	{
		double mass = Math.Min( Mass( a ), Mass( b ) );
		SpringConstant = _constant == 0f ? (float)(100.0 * mass) : _constant;
		SpringDamping = _damping == 0f ? (float)(20.0 * mass) : _damping;
		// Wire exposes k and c. Sandbox takes cycles per second and a damping ratio.
		double hz = SpringConstant > 0f ? Math.Sqrt( SpringConstant / mass ) / (2.0 * Math.PI) : 0;
		double ratio = SpringConstant > 0f ? SpringDamping / (2.0 * Math.Sqrt( SpringConstant * mass )) : 0;
		spring.Frequency = (float)Math.Clamp( hz, 0.0, 30.0 );
		spring.Damping = (float)Math.Clamp( ratio, 0.0, 10.0 );
		spring.ForceMode = Winch ? SpringJoint.SpringForceMode.Pull : SpringJoint.SpringForceMode.Both;
		_retune = false;
	}

	bool Prepare()
	{
		if ( !Paired ) return PrepareStandalone();
		if ( !Connected ) { GameObject.Destroy(); return false; }
		if ( !Spring.IsValid() )
		{
			var saved = First.GetComponent<SpringJoint>() ?? Second.GetComponent<SpringJoint>();
			if ( !saved.IsValid() || saved.Body != (saved.GameObject == First.GameObject ? Second.GameObject : First.GameObject) )
			{
				GameObject.Destroy();
				return false;
			}
			Remember( saved );
			_retune = true;
		}
		if ( _fixed != FixedAxis || _width != RopeWidth || _material != RopeMaterial )
			return Rebuild( SpawnOwner() );
		return true;
	}

	// Older saves put the joint directly on the controller. Keep those cables
	// working while using the same elastic limits and wire units as a new pair.
	bool PrepareStandalone()
	{
		if ( !Engage( Target.IsValid(), 2 ) )
		{
			if ( _guide.IsValid() ) _guide.Destroy();
			Spring = null;
			return false;
		}
		if ( Spring != Link )
		{
			Spring = Link as SpringJoint;
			Spring.MinLength = 0f;
			Spring.MaxLength = float.MaxValue;
			if ( !Wired( "Length" ) ) Length = (Marked.WorldPosition - WorldPosition).Length;
			_retune = true;
		}
		if ( _guide.IsValid() && (!FixedAxis || _guide.Body != Marked) ) _guide.Destroy();
		var delta = Marked.WorldPosition - WorldPosition;
		if ( FixedAxis && !_guide.IsValid() && delta.Length > 0.01f )
		{
			var axis = Rotation.LookAt( delta.Normal );
			_guide = GameObject.AddComponent<SliderJoint>( false );
			_guide.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotCloned;
			_guide.Attachment = Joint.AttachmentMode.LocalFrames;
			_guide.LocalFrame1 = Joint.GetBodyLocalFrame( GameObject, new Transform( WorldPosition, axis ) );
			_guide.LocalFrame2 = Joint.GetBodyLocalFrame( Marked, new Transform( Marked.WorldPosition, axis ) );
			_guide.MinLength = 0f;
			_guide.MaxLength = 100000f;
			_guide.Body = Marked;
			_guide.Enabled = true;
		}
		return true;
	}

	public override float Evaluate( float dt )
	{
		if ( !Prepare() )
		{
			if ( Current.Value != 0f || TargetLength.Value != 0f || Stiffness.Value != 0f || Damper.Value != 0f ) Clear();
			return 0f;
		}
		var a = Spring.GameObject;
		var b = Spring.Body;
		var distance = (b.WorldPosition - a.WorldPosition).Length;
		bool changed = _retune || Winch != (Spring.ForceMode == SpringJoint.SpringForceMode.Pull);
		if ( changed ) Tune( Spring, a, b );
		if ( _direction != 0f ) Length = MathF.Max( 1f, SWMath.Clean( Length + Speed * _direction * dt ) );
		if ( Spring.RestLength != Length ) Spring.RestLength = Length;
		_nextOutput -= dt;
		if ( changed || _nextOutput <= 0f ) Report( distance );
		return distance;
	}

	void Report( float actual )
	{
		_nextOutput = 0.05f;
		Send( Current, actual );
		Send( TargetLength, Length );
		Send( Stiffness, SpringConstant );
		Send( Damper, SpringDamping );
	}

	void Clear()
	{
		Send( Current, 0f );
		Send( TargetLength, 0f );
		Send( Stiffness, 0f );
		Send( Damper, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		if ( !Paired ) base.DefinePorts( p );
		if ( p.Number( "Length" ) && p.Changed && Wired( "Length" ) )
		{
			Length = _setpoint = MathF.Max( 1f, SWMath.Clean( p.Value ) );
			_nextOutput = 0f;
		}
		// Both pins can remain high. The most recent change selects the motion.
		if ( p.Number( "In" ) && p.Changed ) { _direction = -SWMath.Clean( p.Value ); _nextOutput = 0f; }
		if ( p.Number( "Out" ) && p.Changed ) { _direction = SWMath.Clean( p.Value ); _nextOutput = 0f; }
		if ( p.Number( "Constant" ) && p.Changed ) { _constant = SWMath.Clean( p.Value ); _retune = true; }
		if ( p.Number( "Damping" ) && p.Changed ) { _damping = SWMath.Clean( p.Value ); _retune = true; }
		p.Output( "Length", Current );
		p.Output( "Target Length", TargetLength );
		p.Output( "Constant", Stiffness );
		p.Output( "Damping", Damper );
	}

	protected override void OnEnabled()
	{
		base.OnEnabled();
		if ( Networking.IsHost && Connected )
		{
			Second.GameObject.Enabled = true;
			First.GameObject.Enabled = true;
			_retune = true;
		}
	}

	protected override void ReleaseOutputs()
	{
		if ( Owned( First ) ) First.GameObject.Enabled = false;
		if ( Owned( Second ) ) Second.GameObject.Enabled = false;
		if ( _guide.IsValid() ) _guide.Destroy();
		base.ReleaseOutputs();
		Clear();
	}

	void RemoveEnds()
	{
		// Disarm the reverse cleanup before retiring a pair during an update.
		if ( Owned( First ) ) { First.Controller = null; First.GameObject.Destroy(); }
		if ( Owned( Second ) ) { Second.Controller = null; Second.GameObject.Destroy(); }
	}

	protected override void OnDestroy()
	{
		if ( Networking.IsHost ) RemoveEnds();
		base.OnDestroy();
	}
}

[Icon( "memory" ), Title( "Wire Fastener" )]
public sealed class SWFastener : SWConstraint
{
	public override string DeviceName => "Fastener";

	int _mode = -1;
	public void Weld() { _mode = 0; }
	public void Axis() { _mode = 1; }
	public void Ballsocket() { _mode = 3; }
	public void Release() { _mode = -1; }
	public override float Evaluate( float dt ) => Engage( _mode >= 0, _mode ) ? 1f : 0f;

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Pulse( "Weld" ) ) Weld();
		if ( p.Pulse( "Axis" ) ) Axis();
		if ( p.Pulse( "Ballsocket" ) ) Ballsocket();
		if ( p.Pulse( "Release" ) ) Release();
	}
}

[Icon( "memory" ), Title( "Wire Forcer" )]
public sealed class SWForcer : SWNumber
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	protected override bool LaserEnabled => ShowLaser;
	protected override float AimRange => Length;

	public override string DeviceName => "Forcer";
	[Property, ClientEditable] public bool Reaction { get; set; }
	public float Force { get; set; }
	public float OffsetForce { get; set; }
	public float Velocity { get; set; }
	public float Length { get; set; } = 256f;

	GameObject _hit;
	public override GameObject Marked => _hit;
	public override float Evaluate( float dt )
	{
		_hit = null;
		if ( Force == 0f && OffsetForce == 0f && Velocity == 0f ) return 0f;
		var tr = TraceUp( Length );
		if ( !tr.GameObject.IsValid() ) return 0f;
		var body = tr.GameObject.GetComponentInParent<Rigidbody>();
		if ( !body.IsValid() || body.IsProxy || !CanChange( body.GameObject ) ) return 0f;
		_hit = body.GameObject;
		var axis = WorldRotation.Up;
		var central = axis * SWMath.Limit( Force, -100000f, 100000f );
		var offset = axis * SWMath.Limit( OffsetForce, -100000f, 100000f );
		body.ApplyForce( central );
		body.ApplyForceAt( tr.EndPosition, offset );
		if ( Reaction )
		{
			var mount = GetComponent<Rigidbody>();
			if ( mount.IsValid() && !mount.IsProxy ) mount.ApplyForce( -central - offset );
		}
		if ( Velocity != 0f ) body.Velocity += axis * (SWMath.Limit( Velocity, -2000f, 2000f ) - body.Velocity.Dot( axis ));
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Force" ) ) Force = p.Value;
		if ( p.Number( "OffsetForce" ) ) OffsetForce = p.Value;
		if ( p.Number( "Velocity" ) ) Velocity = p.Value;
		if ( p.Number( "Length" ) ) Length = p.Value;
		p.Reference( "Hit", SWLink.Entity );
	}
}

[Icon( "memory" ), Title( "Wire Buoyancy" )]
public sealed class SWBuoyancy : SWNumber
{
	public override string DeviceName => "Buoyancy";
	public float Percent { get; set; } = 100f;
	public SWDevice Entity { get; set; }

	public override float Evaluate( float dt )
	{
		var body = ControlledBody( Entity );
		if ( !body.IsValid() || WaterBody.Find( Scene, body.WorldPosition ) == null ) return 0f;
		body.ApplyForce( -Scene.PhysicsWorld.Gravity * body.Mass * SWMath.Limit( Percent * 0.01f, -2f, 5f ) );
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Percent" ) ) Percent = p.Value;
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
	}
}

[Icon( "memory" ), Title( "Wire Gimbal" )]
public sealed class SWGimbal : SWNumber
{
	public override string DeviceName => "Gimbal";
	[Property, ClientEditable] public float DegreesPerSecond { get; set; } = 120f;
	public float On { get; set; }
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public SWVectorSource Target { get; set; }
	public SWVectorSource Direction { get; set; }
	public SWVectorSource Angle { get; set; }
	public SWVectorSource AngleOffset { get; set; }
	public SWDevice Entity { get; set; }

	public override float Evaluate( float dt )
	{
		var body = ControlledBody( Entity );
		if ( On <= 0f || !body.IsValid() ) return 0f;
		var point = Target.IsValid() ? SWVectorSource.Read( Target ) : new Vector3( X, Y, Z );
		var axis = Direction.IsValid() ? SWVectorSource.Read( Direction ) : point - body.WorldPosition;
		var angles = SWVectorSource.Read( Angle );
		if ( !Angle.IsValid() && axis.Length < 0.001f ) return 0f;
		var goal = Angle.IsValid() ? Rotation.From( angles.x, angles.y, angles.z ) : Rotation.LookAt( axis.Normal );
		var offset = SWVectorSource.Read( AngleOffset );
		goal *= Rotation.From( offset.x, offset.y, offset.z );
		var error = body.WorldRotation.Distance( goal );
		body.WorldRotation = Rotation.Slerp( body.WorldRotation, goal, SWMath.Limit( dt * DegreesPerSecond / MathF.Max( 0.01f, error ), 0f, 1f ) );
		return error;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "On" ) ) On = p.Value;
		if ( p.Number( "X" ) ) X = p.Value;
		if ( p.Number( "Y" ) ) Y = p.Value;
		if ( p.Number( "Z" ) ) Z = p.Value;
		if ( p.Link( "Target", SWLink.Vector ) ) Target = p.Source as SWVectorSource;
		if ( p.Link( "Direction", SWLink.Vector ) ) Direction = p.Source as SWVectorSource;
		if ( p.Link( "Angle", SWLink.Vector ) ) Angle = p.Source as SWVectorSource;
		if ( p.Link( "AngleOffset", SWLink.Vector ) ) AngleOffset = p.Source as SWVectorSource;
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
	}
}

[Icon( "memory" ), Title( "Wire Teleporter" )]
public sealed class SWTeleporter : SWNumber
{
	public override string DeviceName => "Teleporter";
	[Property, ClientEditable] public bool MoveAssembly { get; set; } = true;
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public SWVectorSource Position { get; set; }
	public SWVectorSource Angle { get; set; }
	public SWDevice Entity { get; set; }

	bool _jump;
	float _wait;
	public void Jump() { _jump = true; }
	public override float Evaluate( float dt )
	{
		_wait -= dt;
		if ( !_jump ) return 0f;
		_jump = false;
		var body = ControlledBody( Entity );
		if ( !body.IsValid() || _wait > 0f ) return 0f;
		var point = Position.IsValid() ? SWVectorSource.Read( Position ) : new Vector3( X, Y, Z );
		if ( !(point.Length <= 100000f) ) return 0f;
		var a = SWVectorSource.Read( Angle );
		var turn = Angle.IsValid() ? Rotation.From( a.x, a.y, a.z ) * body.WorldRotation.Inverse : Rotation.Identity;
		var origin = body.WorldPosition;
		var group = new List<Rigidbody>();
		group.Add( body );
		if ( MoveAssembly )
		{
			// A jump is infrequent. Walk joints in both directions once per request.
			var links = new Dictionary<Rigidbody,List<Rigidbody>>();
			foreach ( var joint in Scene.GetAllComponents<Joint>() )
			{
				if ( !joint.Active || !joint.Body.IsValid() ) continue;
				var left = joint.GetComponentInParent<Rigidbody>();
				var right = joint.Body.GetComponentInParent<Rigidbody>();
				if ( !left.IsValid() || !right.IsValid() || left == right ) continue;
				if ( !links.ContainsKey( left ) ) links[left] = new List<Rigidbody>();
				if ( !links.ContainsKey( right ) ) links[right] = new List<Rigidbody>();
				links[left].Add( right );
				links[right].Add( left );
			}
			var visited = new HashSet<Rigidbody>();
			visited.Add( body );
			for ( int i = 0; i < group.Count; i++ )
			{
				if ( !links.ContainsKey( group[i] ) ) continue;
				foreach ( var next in links[group[i]] )
				{
					if ( !visited.Add( next ) ) continue;
					if ( next.IsProxy || !CanChange( next.GameObject ) ) return 0f;
					group.Add( next );
				}
			}
		}
		var poses = new List<Transform>();
		var velocities = new List<Vector3>();
		var spins = new List<Vector3>();
		foreach ( var part in group )
		{
			var dest = point + turn * (part.WorldPosition - origin);
			if ( !(dest.Length <= 100000f) ) return 0f;
			poses.Add( new Transform( dest, turn * part.WorldRotation, part.WorldScale ) );
			velocities.Add( turn * part.Velocity );
			spins.Add( turn * part.AngularVelocity );
		}
		for ( int i = 0; i < group.Count; i++ )
		{
			group[i].WorldTransform = poses[i];
			group[i].Velocity = MoveAssembly ? velocities[i] : Vector3.Zero;
			group[i].AngularVelocity = MoveAssembly ? spins[i] : Vector3.Zero;
		}
		_wait = 0.25f;
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "X" ) ) X = p.Value;
		if ( p.Number( "Y" ) ) Y = p.Value;
		if ( p.Number( "Z" ) ) Z = p.Value;
		if ( p.Pulse( "Jump" ) ) Jump();
		if ( p.Link( "Position", SWLink.Vector ) ) Position = p.Source as SWVectorSource;
		if ( p.Link( "Angle", SWLink.Vector ) ) Angle = p.Source as SWVectorSource;
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
	}
}
