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

	public override float Evaluate( float dt )
	{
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
	}
}

[Icon( "memory" ), Title( "Wire Hydraulic" )]
public sealed class SWHydraulic : SWConstraint
{
	public override string DeviceName => "Hydraulic";
	public float Length { get; set; } = 48f;
	public float Constant { get; set; } = 8f;
	public float Damping { get; set; } = 0.8f;
	[Property, ClientEditable] public float Speed { get; set; } = 100f;
	public float Extend { get; set; }
	public float Retract { get; set; }
	public SWOutput TargetLength { get; set; } = new SWOutput();
	public SWOutput Stiffness { get; set; } = new SWOutput();
	public SWOutput Damper { get; set; } = new SWOutput();
	public SWOutput Current { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		if ( !Engage( Target.IsValid(), 2 ) ) { Report( 0f, 0f, 0f, 0f ); return 0f; }
		float rate = SWMath.Limit( Speed * (Extend - Retract), -4096f, 4096f );
		Length = SWMath.Limit( Length + rate * dt, 1f, 4096f );
		var spring = Link as SpringJoint;
		float n = Length;
		if ( spring.MaxLength != n )
		{
			spring.MinLength = 0f;
			spring.MaxLength = n;
			spring.MinLength = n;
		}
		spring.Frequency = Constant == 0f ? 8f : SWMath.Limit( Constant, 0.1f, 30f );
		spring.Damping = Damping == 0f ? 0.8f : SWMath.Limit( Damping, 0f, 1f );
		float distance = (Marked.WorldPosition - WorldPosition).Length;
		Report( distance, n, spring.Frequency, spring.Damping );
		return distance;
	}
	void Report( float actual, float target, float stiffness, float damping )
	{
		Send( Current, actual );
		Send( TargetLength, target );
		Send( Stiffness, stiffness );
		Send( Damper, damping );
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Report( 0f, 0f, 0f, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Length" ) && p.Changed && Wired( "Length" ) ) Length = p.Value;
		if ( p.Number( "In" ) ) Retract = p.Value;
		if ( p.Number( "Out" ) ) Extend = p.Value;
		if ( p.Number( "Constant" ) ) Constant = p.Value;
		if ( p.Number( "Damping" ) ) Damping = p.Value;
		p.Output( "Length", Current );
		p.Output( "Target Length", TargetLength );
		p.Output( "Constant", Stiffness );
		p.Output( "Damping", Damper );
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
		var delta = point - body.WorldPosition;
		if ( Support == body.GameObject ) WorldPosition += delta;
		body.WorldPosition = point;
		var a = SWVectorSource.Read( Angle );
		if ( Angle.IsValid() ) body.WorldRotation = Rotation.From( a.x, a.y, a.z );
		body.Velocity = Vector3.Zero;
		body.AngularVelocity = Vector3.Zero;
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
