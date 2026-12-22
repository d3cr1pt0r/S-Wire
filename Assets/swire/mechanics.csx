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
	[Property, ClientEditable] public float Reach { get; set; } = 100f;
	[Property, Hide] public Joint Link { get; set; }
	int _mode;
	public override GameObject Marked => Link.IsValid() ? Link.Body : null;
	protected void Drop()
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
	SWDevice _a, _b;
	bool _external;
	bool WeldTargets()
	{
		var a = ControlledBody(_a);
		var b = ControlledBody(_b);
		if ( !_a.IsValid() || !_b.IsValid() || !a.IsValid() || !b.IsValid() || a==b || Activate<=0 || _broken )
		{
			Drop();
			return false;
		}
		if ( Link.IsValid() && (Link.GameObject != a.GameObject || Link.Body != b.GameObject) ) Drop();
		if ( !Link.IsValid() )
		{
			Link = a.GameObject.AddComponent<FixedJoint>(false);
			Link.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotCloned;
			Link.Attachment = Joint.AttachmentMode.Auto;
			Link.Body = b.GameObject;
			Link.Enabled = true;
		}
		Link.EnableCollision = NoCollide <= 0;
		Link.BreakForce = MathF.Max(0,Strength);
		return true;
	}
	bool _engaged;
	bool _broken;
	public SWOutput Welded { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		if ( Activate <= 0f ) _broken = false;
		else if ( _engaged && !Link.IsValid() ) _broken = true;
		bool external = _a.IsValid() || _b.IsValid();
		if ( external != _external ) Drop();
		_external = external;
		bool active = external ? WeldTargets() : Engage( Activate > 0f && !_broken, 0 );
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
		if ( p.Link("Ent1",SWLink.Entity) ) _a = p.Source as SWDevice;
		if ( p.Link("Ent2",SWLink.Entity) ) _b = p.Source as SWDevice;
		if ( p.Number( "Activate" ) ) Activate = p.Value;
		p.Output( "Welded", Welded );
	}
}

[Icon( "memory" ), Title( "Wire Grabber" )]
public sealed class SWGrabber : SWConstraint
{
	public override string DeviceName => "Grabber";
	public float Grab { get; set; }
	[Property, ClientEditable, Title( "No grab gravity" )] public bool SuspendGravity { get; set; } = true;
	SWRestriction _gravity;
	bool _holding;
	bool _broken;
	public SWOutput Holding { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		if ( Grab <= 0f ) _broken = false;
		else if ( _holding && !Link.IsValid() ) _broken = true;
		bool active = Engage( Grab > 0f && !_broken, 0 );
		_gravity = SWRestriction.Update(_gravity,active && SuspendGravity ? Link.Body.GetComponentInParent<Rigidbody>() : null, SWRestrictionKind.Gravity);
		_holding = active;
		Send( Holding, active ? 1f : 0f );
		return active ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_gravity = SWRestriction.Update(_gravity,null,SWRestrictionKind.Gravity);
		_holding = _broken = false;
		Send( Holding, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Grab" ) ) Grab = p.Value;
		p.Output( "Holding", Holding );
		p.Reference( "Grabbed Entity", SWLink.Entity );
	}
}

// Before the controller is placed, the tool owns this pair of pivots.
public sealed class SWMotorEnd : Component
{
	[Property, Hide] public SWMotor Controller { get; set; }
	[Property, Hide] public GameObject ServoController { get; set; }
	[Property, Hide] public bool ServoPaired { get; set; }
	public SWServo Servo => ServoController.IsValid() ? ServoController.GetComponent<SWServo>( true ) : null;
	[Property, Hide] public SWMotorEnd Other { get; set; }

	protected override void OnStart()
	{
		base.OnStart();
		// Incomplete pastes must not leave a powered or locked axle behind.
		if ( Networking.IsHost && ServoPaired && (!Servo.IsValid() ||
			Servo.First != GameObject && Servo.Second != GameObject) ) GameObject.Destroy();
	}

	protected override void OnDestroy()
	{
		if ( Networking.IsHost )
		{
			if ( Servo.IsValid() && (Servo.First == GameObject || Servo.Second == GameObject) )
				Servo.GameObject.Destroy();
			if ( Controller.IsValid() && (Controller.First == this || Controller.Second == this) )
				Controller.GameObject.Destroy();
			if ( Other.IsValid() && Other.Other == this )
			{
				Other.Other = null;
				Other.GameObject.Destroy();
			}
		}
		base.OnDestroy();
	}

	static SWMotorEnd Anchor( GameObject parent, Transform frame, Connection owner )
	{
		var obj = new GameObject( false, "Wire motor pivot" );
		obj.Parent = parent;
		obj.WorldTransform = frame;
		obj.Tags.Add( "constraint" );
		if ( owner != null ) Ownable.Set( obj, owner );
		return obj.AddComponent<SWMotorEnd>();
	}

	public static SWMotorEnd Mount( GameObject rotor, GameObject support, Vector3 point, Vector3 axis,
		Connection owner, float friction, float limit, bool noCollide )
	{
		if ( !Networking.IsHost || !SWHydraulic.CanJoin( rotor, support ) ) return null;
		if ( !float.IsFinite( point.Length ) || !(MathF.Abs( axis.Length - 1f ) < 0.001f) ) return null;
		var reference = MathF.Abs( axis.z ) > 0.99f ? Vector3.Forward : Vector3.Up;
		var frame = new Transform( point, Rotation.LookAt( Vector3.Cross( reference, axis ).Normal, axis ) );
		var a = Anchor( rotor, frame, owner );
		var b = Anchor( support, frame, owner );
		a.Other = b;
		b.Other = a;
		bool mounted = false;
		try
		{
			var hinge = a.GameObject.AddComponent<HingeJoint>();
			hinge.Attachment = Joint.AttachmentMode.LocalFrames;
			hinge.LocalFrame1 = Joint.GetBodyLocalFrame( rotor, frame );
			hinge.LocalFrame2 = Joint.GetBodyLocalFrame( support, frame );
			hinge.Body = b.GameObject;
			hinge.EnableCollision = !noCollide;
			SWMotor.SetDrive( hinge, 0f, SWMath.Limit( friction, 0, SWMotor.MaxFriction ) );
			hinge.BreakForce = SWMath.Limit( limit, 0, 50000 );
			mounted = b.GameObject.NetworkSpawn( true, null ) && a.GameObject.NetworkSpawn( true, null );
			return mounted ? a : null;
		}
		finally
		{
			if ( !mounted )
			{
				if ( a.IsValid() ) a.GameObject.Destroy();
				if ( b.IsValid() ) b.GameObject.Destroy();
			}
		}
	}
}

public enum SWMotorMode { Torque, [Title( "Constant Speed" )] ConstantSpeed }

[Icon( "rotate_right" ), Title( "Wire Motor" )]
public sealed class SWMotor : SWConstraint
{
	public override string DeviceName => "Motor";
	public const int MaxFriction = 10000;
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	SWMotorMode _mode;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Drive mode" )] public SWMotorMode DriveMode
	{
		get => _mode;
		set
		{
			if ( _mode == value || !Enum.IsDefined( value ) ) return;
			var previous = BeforePortEdit();
			_mode = value;
			if ( previous != null ) InputsChanged( previous );
		}
	}
	protected override int Layout => (int)DriveMode;
	[Property, ClientEditable, Range( 0, 120 ), Title( "RPM" )] public float RPM { get; set; } = 60f;
	[Property, ClientEditable, Range( 0, 10000 )] public float Torque { get; set; } = 500f;
	[Property, ClientEditable, Range( 0, 50000 )] public float ForceLimit { get; set; }
	[Property, ClientEditable, Range( 0, 10000 ), Title( "Friction" )] public float Friction { get; set; } = 1f;
	[Property, ClientEditable, Range( 0, 512 )] public float PositionOffset { get; set; } = 2f;
	[Property, ClientEditable, Title( "No collide" )] public bool DisableCollision { get; set; } = true;
	[Property, Hide] public SWMotorEnd First { get; set; }
	[Property, Hide] public SWMotorEnd Second { get; set; }
	[Property, Hide] public bool Paired { get; set; }
	public bool Connected
	{
		get
		{
			if ( !First.IsValid() || !Second.IsValid() || First.Controller != this || Second.Controller != this ) return false;
			if ( !Link.IsValid() || !Link.Active || Link.IsBroken || Link.GameObject != First.GameObject || Link.Body != Second.GameObject ) return false;
			var rotor = First.GetComponentInParent<Rigidbody>();
			var support = Second.GetComponentInParent<Rigidbody>();
			if ( !rotor.IsValid() || !Link.Body1.IsValid() || Link.Body1 != rotor.PhysicsBody ) return false;
			if ( !Link.Body2.IsValid() ) return false;
			return support.IsValid() ? Link.Body2 == support.PhysicsBody : Link.Object2 == Second.GameObject.Parent;
		}
	}
	protected override bool LaserEnabled => !Paired && base.LaserEnabled;
	public const float TorqueScale = 200f;
	float _torque, _friction, _rpm;
	public float Mul { get; set; }
	public float EffectiveTorque => SWMath.Clean( Wired("Torque") ? _torque : Torque );
	public float EffectiveFriction => SWMath.Limit( SWMath.Clean( Wired("Friction") ? _friction : Friction ), 0f, MaxFriction );
	public float TargetRPM => SWMath.Limit( SWMath.Clean( Mul * (Wired("RPM") ? _rpm : RPM) ), -120f, 120f );
	public float TorqueLimit => SWMath.Limit( EffectiveTorque, 0f, 10000f );
	public SWOutput Angle { get; set; } = new SWOutput();

	void RemoveEnds()
	{
		var a = First;
		var b = Second;
		First = null;
		Second = null;
		if ( a.IsValid() && a.Controller == this ) a.GameObject.Destroy();
		if ( b.IsValid() && b.Controller == this ) b.GameObject.Destroy();
	}

	public bool Join( GameObject rotor, GameObject support, Vector3 point, Vector3 axis, Connection owner )
	{
		if ( !rotor.IsValid() || rotor.Scene != Scene || rotor == GameObject || support == GameObject ) return false;
		var pivot = SWMotorEnd.Mount( rotor, support, point, axis, owner, Friction, ForceLimit, DisableCollision );
		if ( !pivot.IsValid() ) return false;
		if ( Adopt( pivot ) ) return true;
		pivot.GameObject.Destroy();
		return false;
	}

	public bool Adopt( SWMotorEnd pivot )
	{
		if ( !Networking.IsHost || !pivot.IsValid() || !pivot.Other.IsValid() || pivot.Controller.IsValid() || pivot.ServoPaired ) return false;
		var hinge = pivot.GetComponent<HingeJoint>();
		if ( !hinge.IsValid() || hinge.IsBroken || hinge.Body != pivot.Other.GameObject ) return false;
		if ( !Paired && Link.IsValid() ) Link.Destroy();
		RemoveEnds();
		First = pivot;
		Second = pivot.Other;
		First.Controller = this;
		Second.Controller = this;
		Link = hinge;
		Paired = true;
		Configure( hinge );
		return true;
	}
	public bool Rebuild( Connection owner )
	{
		return Connected && Join( First.GameObject.Parent, Second.GameObject.Parent, First.WorldPosition, First.WorldRotation.Up, owner );
	}
	void Configure( HingeJoint hinge )
	{
		hinge.EnableCollision = Wired("NoCollide") ? NoCollide <= 0 : !DisableCollision;
		hinge.BreakForce = SWMath.Limit( Wired("Strength") ? Strength : ForceLimit, 0, 50000 );
		// TargetVelocity is body 2 relative to body 1. Paired mounts put the rotor first.
		if ( DriveMode == SWMotorMode.ConstantSpeed )
			SetDrive( hinge, TargetRPM * (Paired ? -6f : 6f), TorqueLimit );
		else
			SetDrive( hinge, 0f, EffectiveFriction );
	}

	// A torque-limited zero target resists rotation even when the axle is unpowered.
	public static void SetDrive( HingeJoint hinge, float degreesPerSecond, float limit )
	{
		hinge.Friction = 0f;
		hinge.MaxTorque = limit * TorqueScale;
		hinge.TargetVelocity = degreesPerSecond;
		hinge.Motor = limit > 0f ? HingeJoint.MotorMode.TargetVelocity : HingeJoint.MotorMode.Disabled;
	}

	public override float Evaluate( float dt )
	{
		if ( Paired )
		{
			if ( !Link.IsValid() || Link.IsBroken || !First.IsValid() || !Second.IsValid() ) { GameObject.Destroy(); return 0f; }
			// Native body references are populated by the physics step after spawning.
			if ( !Connected ) { Send( Angle, 0f ); return 0f; }
		}
		else if ( !Engage( Target.IsValid() || Link.IsValid() || Mul != 0f, 1 ) ) { Send(Angle,0); return 0; }
		var hinge = Link as HingeJoint;
		Configure( hinge );
		// Wiremod uses a passive axis plus signed torque on the driven body.
		// Preserve the existing conversion to Sandbox torque units.
		float drive = DriveMode == SWMotorMode.Torque ? SWMath.Clean( Mul * EffectiveTorque ) : 0f;
		if ( drive != 0f )
		{
			var rotor = Paired ? First.GetComponentInParent<Rigidbody>() : hinge.Body.GetComponentInParent<Rigidbody>();
			var axis = Paired ? Second.WorldRotation.Up : WorldRotation.Up;
			if ( rotor.IsValid() && rotor.MotionEnabled && !rotor.IsProxy )
				rotor.ApplyTorque( axis * SWMath.Limit( drive * TorqueScale, -1e9f, 1e9f ) );
		}
		Send( Angle, hinge.Angle );
		return 1f;
	}
	protected override void ReleaseOutputs()
	{
		if ( !Paired ) base.ReleaseOutputs();
		else
		{
			if ( Link.IsValid() && Link is HingeJoint hinge ) SetDrive( hinge, 0f, 0f );
			Send( Out, 0f );
		}
		Send(Angle,0);
	}
	protected override void OnDestroy()
	{
		if ( Networking.IsHost ) RemoveEnds();
		base.OnDestroy();
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts(p);
		if ( p.Number("Mul") ) Mul = p.Value;
		if ( p.Number("Torque") ) _torque = p.Value;
		if ( (p.Releasing || DriveMode == SWMotorMode.Torque) && p.Number("Friction") ) _friction = p.Value;
		if ( (p.Releasing || DriveMode == SWMotorMode.ConstantSpeed) && p.Number("RPM") ) _rpm = p.Value;
		p.Output("Angle",Angle);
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
	float _frictionDelay, _appliedFriction;
	public bool AddPair( GameObject first, GameObject second )
	{
		if ( !AcceptLink(first) || !second.IsValid() || second == GameObject ) return false;
		var a = first.GetComponentInParent<Rigidbody>().GameObject;
		var b = second.GetComponentInParent<Rigidbody>();
		if ( !CanChange(a) || (!ToolMode.IsWorldObject(second) && (!b.IsValid() || !CanChange(b.GameObject))) ) return false;
		if ( b.IsValid() ) second = b.GameObject;
		if ( a == second ) return false;
		if ( DirectLinks == null ) DirectLinks = new List<GameObject>();
		if ( DirectLinks.Count >= 2 * SWLimits.Get("clutch_links") ) return false;
		for ( int i=0; i+1<DirectLinks.Count; i+=2 )
			if ( (DirectLinks[i]==a && DirectLinks[i+1]==second) || (DirectLinks[i]==second && DirectLinks[i+1]==a) ) return false;
		DirectLinks.Add(a);
		DirectLinks.Add(second);
		return true;
	}
	public void UnlinkProp( GameObject obj )
	{
		if ( DirectLinks == null ) return;
		for ( int i=DirectLinks.Count-2; i>=0; i-=2 )
			if ( DirectLinks[i]==obj || DirectLinks[i+1]==obj || !DirectLinks[i].IsValid() || !DirectLinks[i+1].IsValid() )
			{
				DirectLinks.RemoveAt(i+1);
				DirectLinks.RemoveAt(i);
			}
	}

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
		UnlinkProp(null);
		bool direct = DirectLinks != null && DirectLinks.Count > 0;
		if ( direct || Pairs.IsValid() )
		{
			Engage( false, 1 );
			var objects = direct ? DirectLinks : Pairs.Active ? Pairs.Entities : null;
			int n = 0;
			int max = SWLimits.Get("clutch_links");
			_frictionDelay -= dt;
			bool change = PairCount == 0 || (_frictionDelay <= 0f && Friction != _appliedFriction);
			if ( change ) _appliedFriction = Friction;
			for ( int i = 0; objects != null && i+1 < objects.Count && i < 128 && n < max; i += 2 )
			{
				var a = objects[i];
				var b = objects[i+1];
				bool world = direct && b.IsValid() && ToolMode.IsWorldObject(b);
				if ( !CanChange(a) || !world && !CanChange(b) || a == b ) continue;
				if ( !a.GetComponent<Rigidbody>().IsValid() || !world && !b.GetComponent<Rigidbody>().IsValid() ) continue;
				Pair( a, b, SWMath.Limit(_appliedFriction*(direct ? 100f : 1f),0f,100000f), n++ );
			}
			if ( change ) _frictionDelay = (float)n / SWLimits.Get("clutch_rate");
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
	[Property, ClientEditable] public float ForceLimit { get; set; }

	int _mode = -1;
	public void Weld() { _mode = 0; }
	public void Axis() { _mode = 1; }
	public void Ballsocket() { _mode = 3; }
	public void Release() { _mode = -1; }
	public override float Evaluate( float dt )
	{
		if ( !Wired("Strength") ) Strength = ForceLimit;
		return Engage( _mode >= 0, _mode ) ? 1f : 0f;
	}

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
	[Property, ClientEditable] public float ForceMultiplier { get; set; } = 1f;
	[Property, ClientEditable] public bool Reaction { get; set; }
	public float Force { get; set; }
	public float OffsetForce { get; set; }
	public float Velocity { get; set; }
	[Property, ClientEditable, Title( "Beam length" )] public float Length { get; set; } = 100f;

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
		if ( SWLimits.On("forcer_owner") && !SharesOwner(body.GameObject) ) return 0f;
		_hit = body.GameObject;
		var axis = WorldRotation.Up;
		var central = axis * SWMath.Limit( Force * ForceMultiplier, -100000f, 100000f );
		var offset = axis * SWMath.Limit( OffsetForce * ForceMultiplier, -100000f, 100000f );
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
	[Property, ClientEditable, Title( "Buoyancy ratio" ), Range( -10, 10 ), Description( "1 keeps normal buoyancy. Raise it for extra lift or use negative values to sink." )] public float Percent { get; set; } = 1f;
	public SWDevice Entity { get; set; }

	public override float Evaluate( float dt )
	{
		if ( DirectLinks == null || DirectLinks.Count == 0 ) return Lift(ControlledBody(Entity));
		float lifted = 0;
		foreach ( var obj in DirectLinks ) if ( CanChange(obj) ) lifted += Lift(obj.GetComponentInParent<Rigidbody>());
		return lifted;
	}
	float Lift( Rigidbody body )
	{
		float depth;
		if ( !body.IsValid() || body.IsProxy || !SWWater.Sample( Scene, body.WorldPosition, out depth ) ) return 0f;
		// Sandbox already applies buoyancy and drag. At ratio 1 leave both alone.
		float extra = SWMath.Limit( Percent, -10f, 10f ) - 1f;
		if ( extra != 0f ) body.ApplyForce( -Scene.PhysicsWorld.Gravity * body.Mass * extra );
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Percent" ) ) Percent = SWMath.Limit( p.Value, -10f, 10f );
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
	[Property, ClientEditable] public bool Sounds { get; set; } = true;
	[Property, ClientEditable] public bool Effects { get; set; } = true;
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void JumpEffects( Vector3 start, Vector3 end )
	{
		var facing = (end - start).Length > 0.01f ? Rotation.LookAt( end - start ) : Rotation.Identity;
		Sandbox.GameObject.Clone( "entities/particles/fx_sparks.prefab", new Transform( start, facing ) );
		Sandbox.GameObject.Clone( "entities/particles/fx_sparks.prefab", new Transform( end, facing ) );
	}
	float _sound;
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void JumpSounds( Vector3 start, Vector3 end )
	{
		Sound.Play("sounds/ui/ui.weapon.close.sound",start);
		Sound.Play("sounds/ui/ui.spawn.sound",end);
	}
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
		if ( Wired("Sound") ? _sound > 0 : Sounds ) JumpSounds(origin,point);
		if ( Effects ) JumpEffects( origin, point );
		_wait = SWLimits.Get("teleporter_ms") / 1000f;
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "X" ) ) X = p.Value;
		if ( p.Number( "Y" ) ) Y = p.Value;
		if ( p.Number( "Z" ) ) Z = p.Value;
		if ( p.Number("Sound") ) _sound = p.Value;
		if ( p.Pulse( "Jump" ) ) Jump();
		if ( p.Link( "TargetPos", SWLink.Vector ) ) Position = p.Source as SWVectorSource;
		if ( p.Link( "TargetAngle", SWLink.Vector ) ) Angle = p.Source as SWVectorSource;
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
	}
}
