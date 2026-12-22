// Wire Extras Servo 2, 5cb91c2. Signed travel keeps a forced long turn
// on its chosen route when the measured angle wraps through zero.
public sealed class SWServoMove
{
	public static float Wrap( float angle )
	{
		float value = angle % 360f;
		if ( value < 0 ) value += 360f;
		return value >= 360f ? 0f : value;
	}

	public static float Route( float from, float to, float direction, float modifier )
	{
		float arc = Wrap( to - from );
		// Avoid a full forced turn from roundoff in the two local frames.
		if ( arc < 0.0001f || arc > 359.9999f ) return 0;
		bool increase = direction < 0 || direction == 0 && arc <= 180;
		if ( modifier < -100 ) increase = !increase;
		return increase ? arc : arc - 360;
	}

	float _previous;
	public float Remaining { get; private set; }
	public float Drive { get; private set; }
	const float Tolerance = 0.25f;
	public bool Moving => Remaining != 0 || Drive != 0;

	public void Command( float angle, float target, float direction, float modifier )
	{
		_previous = angle;
		Remaining = Route( angle, target, direction, modifier );
		// Retargeting to the current pose still needs to brake an active turn.
		float sign = Remaining == 0 ? MathF.Sign( Drive ) : MathF.Sign( Remaining );
		Drive = sign * MathF.Abs( 1f + modifier / 100f );
	}

	public bool Advance( float angle, float spin, bool lockAtTarget = false )
	{
		if ( !Moving ) return false;
		float delta = angle - _previous;
		_previous = angle;
		if ( delta > 180 ) delta -= 360;
		if ( delta < -180 ) delta += 360;
		float sign = MathF.Sign( Remaining );
		Remaining -= delta;
		if ( Drive == 0 )
		{
			// A cut drive can still be pushed through its target.
			if ( sign * Remaining > Tolerance ) return false;
		}
		else if ( MathF.Abs( Remaining ) > Tolerance || !lockAtTarget && MathF.Abs( spin ) > 0.01f )
		{
			// Correct overshoot along the same arc, even across zero.
			if ( Remaining != 0 ) Drive = MathF.Sign( Remaining ) * MathF.Abs( Drive );
			return false;
		}
		Remaining = 0;
		Drive = 0;
		return true;
	}

	// The command specifies a speed profile in degrees, independent of mass.
	// Ramp from actual relative spin so a blockage cannot wind up the drive.
	public float TargetSpeed( float acceleration, float maxSpeed, float spin, float dt )
	{
		float distance = MathF.Abs( Remaining );
		float cruise = MathF.Min( 1440f, maxSpeed * MathF.Abs( Drive ) );
		float speed = distance <= Tolerance ? 0f : MathF.Min( cruise, MathF.Sqrt( acceleration * distance ) );
		float goal = MathF.Sign( Remaining ) * MathF.Min( speed, distance * 12f );
		float current = spin * (180f / MathF.PI);
		return current + SWMath.Limit( goal - current, -acceleration * dt, acceleration * dt );
	}
}

[Icon( "rotate_right" ), Title( "Wire Servo" )]
public sealed class SWServo : SWDevice
{
	public override string DeviceName => "Servo";
	// Keep the serialized Torque key for existing saves and tool settings.
	[Property, ClientEditable, Title( "Acceleration" ), Range( 10, 10000 ), Description( "How quickly speed changes in degrees per second squared." )] public float Torque { get; set; } = 3000f;
	[Property, ClientEditable, Title( "Max Speed" ), Range( 1, 1440 ), Description( "Degrees per second before SpeedMod." )] public float MaxSpeed { get; set; } = 360f;
	[Property, ClientEditable, Range( 0, 100 )] public float Friction { get; set; } = 1f;
	[Property, ClientEditable, Title( "Force limit" ), Description( "Zero disables breakage." ), Range( 0, 50000 )] public float ForceLimit { get; set; }
	[Property, ClientEditable, Title( "No collision with base" )] public bool DisableCollision { get; set; } = true;
	[Property, ClientEditable, Title( "Start locked" ), Description( "Hold the initial pose until the first turn." )] public bool StartLocked { get; set; } = true;
	[Property, ClientEditable, Title( "Lock at target" ), Description( "Hold the arm after each move. Otherwise it can be pushed." )] public bool LockAtTarget { get; set; }

	// Paired controllers have their own placement weld. Older saves use
	// Support and the two local frames on a child of the rotating prop.
	[Property, Hide] public bool Paired { get; set; }
	[Property, Hide] public GameObject First { get; set; }
	[Property, Hide] public GameObject Second { get; set; }
	public bool HasAxle => Owns( First ) && Owns( Second );

	bool Owns( GameObject pivot )
	{
		var end = pivot.IsValid() ? pivot.GetComponent<SWMotorEnd>( true ) : null;
		return end.IsValid() && end.ServoController == GameObject;
	}
	[Property, Hide] public bool Mounted { get; set; }
	[Property, Hide] public Transform RotorFrame { get; set; }
	[Property, Hide] public Transform BaseFrame { get; set; }
	[Property, Hide] public bool Locked { get; set; }
	[Property, Hide] public float LockAngle { get; set; }
	[Property, Hide] public float Target { get; set; }
	public SWOutput Angle { get; set; } = new SWOutput();
	public float Measured { get; private set; }
	public float SpeedMod { get; private set; }
	public bool Moving => _move.Moving;
	public float Drive => _move.Drive;
	SWServoMove _move = new SWServoMove();
	HingeJoint _hinge;
	bool _built, _pending, _ready, _received;
	float _command, _direction, _sampleIn;
	float _commandTime, _chosenAngle, _chosenDirection, _chosenModifier;

	// The child has no collider. Resolve hits on any collider of its rotor.
	public static SWServo Find( GameObject hit )
	{
		var body = hit.GetComponentInParent<Rigidbody>();
		if ( !body.IsValid() ) return null;
		foreach ( var child in body.GameObject.Children )
		{
			var servo = child.GetComponent<SWServo>();
			if ( servo.IsValid() && servo.Mounted && !servo.Paired ) return servo;
		}
		return null;
	}

	public static Transform Frame( Vector3 point, Vector3 axis )
	{
		var up = MathF.Abs( axis.z ) > 0.99f ? Vector3.Forward : Vector3.Up;
		return new Transform( point, Rotation.LookAt( Vector3.Cross( up, axis ).Normal, axis ) );
	}

	public void Attach( GameObject support, Transform frame )
	{
		Support = support;
		WorldTransform = frame;
		RotorFrame = GameObject.Parent.WorldTransform.ToLocal( frame );
		BaseFrame = support.WorldTransform.ToLocal( frame );
		Mounted = true;
		Locked = StartLocked;
		Build( GameObject.Parent );
	}

	void Build( GameObject rotor )
	{
		_hinge = GameObject.AddComponent<HingeJoint>( false );
		_hinge.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotCloned | ComponentFlags.NotNetworked;
		_hinge.Attachment = Joint.AttachmentMode.LocalFrames;
		_hinge.LocalFrame1 = Joint.GetBodyLocalFrame( rotor, rotor.WorldTransform.ToWorld( RotorFrame ) );
		_hinge.LocalFrame2 = Joint.GetBodyLocalFrame( Support, Support.WorldTransform.ToWorld( BaseFrame ) );
		_hinge.Body = Support;
		_hinge.Motor = HingeJoint.MotorMode.Disabled;
		Configure();
		SetLock( Locked, LockAngle );
		_hinge.Enabled = true;
		_built = true;
	}

	public bool Adopt( SWMotorEnd pivot )
	{
		if ( !Networking.IsHost || Mounted || !pivot.IsValid() || !pivot.Other.IsValid() || pivot.Other.Other != pivot ||
			pivot.Controller.IsValid() || pivot.ServoPaired || pivot.Scene != Scene ) return false;
		var hinge = pivot.GetComponent<HingeJoint>();
		if ( !hinge.IsValid() || !hinge.Enabled || hinge.IsBroken || hinge.Body != pivot.Other.GameObject ) return false;
		// Transfer cleanup from the pending pair to this controller. Store
		// GameObject links so partial dupes can clear a missing endpoint.
		var other = pivot.Other;
		First = pivot.GameObject;
		Second = other.GameObject;
		pivot.ServoController = other.ServoController = GameObject;
		pivot.ServoPaired = other.ServoPaired = true;
		pivot.Other = other.Other = null;
		Paired = Mounted = true;
		_hinge = hinge;
		_built = true;
		Configure();
		SetLock( hinge.LimitEnabled == true, 0 );

		// The duplicator follows joints and ManualLinks. Link disposable
		// children because destroying a ManualLink also destroys its peer.
		var a = new GameObject( GameObject, false, "Servo link" );
		var b = new GameObject( First, false, "Servo link" );
		a.AddComponent<ManualLink>().Body = b;
		b.AddComponent<ManualLink>().Body = a;
		a.Enabled = b.Enabled = true;
		return true;
	}

	protected override void OnDestroy()
	{
		if ( Networking.IsHost && Paired )
		{
			if ( Owns( First ) ) First.Destroy();
			if ( Owns( Second ) ) Second.Destroy();
		}
		base.OnDestroy();
	}

	public void Configure()
	{
		if ( !_hinge.IsValid() ) return;
		if ( _hinge.EnableCollision == DisableCollision ) _hinge.EnableCollision = !DisableCollision;
		float limit = SWMath.Limit( ForceLimit, 0, 50000 );
		if ( _hinge.BreakForce != limit ) _hinge.BreakForce = limit;
	}

	// Use a zero-width angular stop on the existing hinge. A second weld
	// would share its load and could keep the pair together after breakage.
	void SetLock( bool locked, float angle )
	{
		Locked = locked;
		LockAngle = angle;
		_hinge.LimitEnabled = false;
		if ( !locked ) return;
		_hinge.MinAngle = angle;
		_hinge.MaxAngle = angle;
		_hinge.LimitEnabled = true;
	}

	public static float Measure( Rotation reference, Rotation rotor )
	{
		var direction = reference.Inverse * rotor.Forward;
		return SWServoMove.Wrap( MathF.Atan2( direction.y, direction.x ) * (180f / MathF.PI) );
	}

	protected override void Step( float dt )
	{
		if ( !Mounted ) return;
		if ( Paired && !HasAxle )
		{
			GameObject.Destroy();
			return;
		}
		var rotor = Paired ? First.Parent : GameObject.Parent;
		var axleBase = Paired ? Second : Support;
		if ( Paired && !_built )
		{
			_hinge = First.GetComponent<HingeJoint>();
			_built = true;
			if ( _hinge.IsValid() )
			{
				Configure();
				SetLock( Locked, LockAngle );
			}
		}
		var body = rotor.IsValid() ? rotor.GetComponent<Rigidbody>() : null;
		var support = axleBase.IsValid() ? axleBase.GetComponentInParent<Rigidbody>() : null;
		if ( !body.IsValid() || !axleBase.IsValid() || axleBase.Scene != Scene || body == support ||
			(_built && (!_hinge.IsValid() || !_hinge.Enabled || _hinge.IsBroken || _hinge.Body != axleBase)) )
		{
			GameObject.Destroy();
			return;
		}
		if ( body.IsProxy || support.IsValid() && support.IsProxy )
		{
			if ( _hinge.IsValid() ) SWMotor.SetDrive( _hinge, 0, 0 );
			if ( Moving ) _move = new SWServoMove();
			_ready = _pending = _received = false;
			return;
		}
		if ( !_built ) Build( rotor );
		else Configure(); // Also apply direct inspector edits to the existing joint.
		if ( !_hinge.Body1.IsValid() || !_hinge.Body2.IsValid() || _hinge.Body1 != body.PhysicsBody ||
			support.IsValid() && _hinge.Body2 != support.PhysicsBody )
		{
			SWMotor.SetDrive( _hinge, 0, 0 );
			return;
		}

		var frame = Paired ? Second.WorldTransform : Support.WorldTransform.ToWorld( BaseFrame );
		Measured = Measure( frame.Rotation, Paired ? First.WorldRotation : rotor.WorldRotation * RotorFrame.Rotation );
		_sampleIn -= dt;
		if ( _sampleIn <= 0.00001f )
		{
			Send( Angle, Measured );
			_sampleIn = 0.3f;
		}

		var axis = frame.Rotation.Up;
		float spin = (body.AngularVelocity - (support.IsValid() ? support.AngularVelocity : Vector3.Zero)).Dot( axis );
		CollectCommand();
		if ( _ready )
		{
			_ready = false;
			Target = SWServoMove.Wrap( _chosenAngle );
			_move.Command( Measured, Target, _chosenDirection, _chosenModifier );
			if ( Moving && Locked ) SetLock( false, 0 );
			else if ( !Moving && !Locked && LockAtTarget && _chosenModifier != -100 )
				SetLock( true, SWMath.Wrap( -Target, 360 ) );
		}
		else if ( Moving && _move.Advance( Measured, spin, LockAtTarget ) && LockAtTarget )
		{
			// A coasting arm can be pushed well past the target. Catch it where
			// it crossed instead of pulling it back with an unpowered joint.
			SetLock( true, _chosenModifier == -100 ? _hinge.Angle : SWMath.Wrap( -Target, 360 ) );
		}

		UpdateMotor( body, frame.Position, axis, spin, dt );
	}

	void UpdateMotor( Rigidbody body, Vector3 pivot, Vector3 axis, float spin, float dt )
	{
		if ( Locked || !body.MotionEnabled )
		{
			SWMotor.SetDrive( _hinge, 0, 0 );
			return;
		}

		if ( Drive == 0 )
		{
			SWMotor.SetDrive( _hinge, 0, SWMath.Limit( Friction, 0, 100 ) );
			return;
		}

		// Project the current inertia tensor onto the axle and shift it from
		// the centre of mass to the pivot (parallel axis theorem).
		var physics = body.PhysicsBody;
		var tangent = Vector3.Cross( axis, physics.MassCenter - pivot );
		var localAxis = (body.WorldRotation * physics.InertiaRotation).Inverse * axis;
		float inertia = physics.Inertia.Dot( localAxis * localAxis ) + body.Mass * tangent.Dot( tangent );
		float acceleration = SWMath.Limit( Torque, 10, 10000 );
		float torque = inertia * acceleration * (MathF.PI / 180f);
		// Budget the moment of gravity as well, including when braking downhill.
		if ( physics.GravityEnabled )
			torque += body.Mass * MathF.Abs( tangent.Dot( Scene.PhysicsWorld.Gravity ) * physics.GravityScale );
		float speed = _move.TargetSpeed( acceleration, SWMath.Limit( MaxSpeed, 1, 1440 ), spin, dt );
		// The hinge measures body two relative to body one. The rotor is body one.
		SWMotor.SetDrive( _hinge, -speed, SWMath.Clean( torque ) / SWMotor.TorqueScale );
	}

	protected override void ReleaseOutputs()
	{
		if ( _hinge.IsValid() )
		{
			if ( Paired )
			{
				SWMotor.SetDrive( _hinge, 0, 0 );
				_hinge.LimitEnabled = false;
			}
			else _hinge.Destroy();
		}
		_built = false;
		_move = new SWServoMove();
		_ready = _pending = _received = false;
		_sampleIn = 0;
		Send( Angle, 0 );
	}

	public override void WireChanged( string name, bool connected )
	{
		base.WireChanged( name, connected );
		if ( name == "A: Angle" ) _received = false;
	}

	// Close the previous tick before accepting another delivery, even if
	// A changes every tick and its source runs before this component.
	void CollectCommand()
	{
		if ( !_pending || _commandTime == Time.Now ) return;
		_pending = false;
		_ready = true;
		_chosenAngle = _command;
		_chosenDirection = _direction;
		_chosenModifier = SpeedMod;
	}

	protected override void DefinePorts( SWPorts p )
	{
		if ( !p.Registering ) CollectCommand();
		if ( p.Number( "A: Angle" ) && (!_received || _command != p.Value || p.Releasing) )
		{
			_command = SWMath.Clean( p.Value );
			_received = _pending = true;
			_commandTime = Time.Now;
		}
		if ( p.Number( "B: Direction" ) ) _direction = SWMath.Clean( p.Value );
		if ( p.Number( "C: SpeedMod" ) ) SpeedMod = SWMath.Clean( p.Value );
		p.Output( "Angle", Angle );
	}
}
