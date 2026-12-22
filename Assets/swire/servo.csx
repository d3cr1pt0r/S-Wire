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

	public bool Advance( float angle, float spin )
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
		else if ( MathF.Abs( Remaining ) > Tolerance || MathF.Abs( spin ) > 0.01f )
		{
			// Correct overshoot along the same arc, even across zero.
			if ( Remaining != 0 ) Drive = MathF.Sign( Remaining ) * MathF.Abs( Drive );
			return false;
		}
		Remaining = 0;
		Drive = 0;
		return true;
	}

	// Estimate a conservative approach speed from the rotor alone. The solver
	// supplies the actual acceleration and reaction torque on both bodies.
	public float TargetSpeed( float torque, float inertia, float dt )
	{
		if ( MathF.Abs( Remaining ) <= Tolerance || !float.IsFinite( inertia ) || inertia <= 0 || dt <= 0 ) return 0;
		float distance = MathF.Abs( Remaining ) * (MathF.PI / 180f);
		float speed = MathF.Min( 6f, MathF.Sqrt( torque * SWMotor.TorqueScale / inertia * distance ) );
		speed = MathF.Min( speed, distance * MathF.Min( 12f, 0.75f / dt ) );
		return MathF.Sign( Remaining ) * speed * (180f / MathF.PI);
	}
}

[Icon( "rotate_right" ), Title( "Wire Servo" )]
public sealed class SWServo : SWDevice
{
	public override string DeviceName => "Servo";
	[Property, Range( 10, 10000 )] public float Torque { get; set; } = 3000f;
	[Property, Range( 0, 100 )] public float Friction { get; set; } = 1f;
	[Property, Title( "Force limit" ), Range( 0, 50000 )] public float ForceLimit { get; set; }
	[Property, Title( "No collision with base" )] public bool DisableCollision { get; set; } = true;
	[Property, Title( "Start locked" )] public bool StartLocked { get; set; } = true;
	[Property, Title( "Lock at target" )] public bool LockAtTarget { get; set; }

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
			if ( servo.IsValid() && servo.Mounted ) return servo;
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

	public void Settings( float torque, float friction, float limit, bool noCollision, bool start, bool hold )
	{
		Torque = torque;
		Friction = friction;
		ForceLimit = limit;
		DisableCollision = noCollision;
		StartLocked = start;
		LockAtTarget = hold;
		Configure();
	}

	public void Configure()
	{
		if ( !_hinge.IsValid() ) return;
		_hinge.EnableCollision = !DisableCollision;
		_hinge.BreakForce = SWMath.Limit( ForceLimit, 0, 50000 );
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
		var rotor = GameObject.Parent;
		var body = rotor.IsValid() ? rotor.GetComponent<Rigidbody>() : null;
		var support = Support.IsValid() ? Support.GetComponentInParent<Rigidbody>() : null;
		if ( !body.IsValid() || !Support.IsValid() || Support.Scene != Scene || body == support ||
			(_built && (!_hinge.IsValid() || !_hinge.Enabled || _hinge.IsBroken || _hinge.Body != Support)) )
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
		if ( !_hinge.Body1.IsValid() || !_hinge.Body2.IsValid() || _hinge.Body1 != body.PhysicsBody ||
			support.IsValid() && _hinge.Body2 != support.PhysicsBody )
		{
			SWMotor.SetDrive( _hinge, 0, 0 );
			return;
		}

		var frame = Support.WorldTransform.ToWorld( BaseFrame );
		Measured = Measure( frame.Rotation, rotor.WorldRotation * RotorFrame.Rotation );
		_sampleIn -= dt;
		if ( _sampleIn <= 0.00001f )
		{
			Send( Angle, Measured );
			_sampleIn = 0.3f;
		}

		var axis = frame.Rotation.Up;
		CollectCommand();
		if ( _ready )
		{
			_ready = false;
			Target = SWServoMove.Wrap( _chosenAngle );
			_move.Command( Measured, Target, _chosenDirection, _chosenModifier );
			if ( Moving && Locked ) SetLock( false, 0 );
		}
		else if ( Moving )
		{
			float spin = (body.AngularVelocity - (support.IsValid() ? support.AngularVelocity : Vector3.Zero)).Dot( axis );
			if ( _move.Advance( Measured, spin ) && LockAtTarget ) SetLock( true, _hinge.Angle );
		}

		UpdateMotor( body, frame.Position, axis, dt );
	}

	void UpdateMotor( Rigidbody body, Vector3 pivot, Vector3 axis, float dt )
	{
		if ( Locked || !body.MotionEnabled )
		{
			SWMotor.SetDrive( _hinge, 0, 0 );
			return;
		}

		// The hinge has one motor. Reserve friction from powered torque and
		// use it as a limited zero-speed brake when idle or stalled by friction.
		float friction = SWMath.Limit( Friction, 0, 100 );
		float torque = MathF.Abs( Drive ) * SWMath.Limit( Torque, 10, 10000 );
		float available = MathF.Min( torque - friction, 1e9f / SWMotor.TorqueScale );
		if ( available <= 0 )
		{
			SWMotor.SetDrive( _hinge, 0, friction );
			return;
		}

		var physics = body.PhysicsBody;
		var tangent = Vector3.Cross( axis, physics.MassCenter - pivot );
		var localAxis = (body.WorldRotation * physics.InertiaRotation).Inverse * axis;
		float inertia = physics.Inertia.Dot( localAxis * localAxis ) + body.Mass * tangent.Dot( tangent );
		// The hinge measures body two relative to body one. The rotor is body one.
		float speed = _move.TargetSpeed( available, inertia, dt );
		SWMotor.SetDrive( _hinge, -speed, available );
	}

	protected override void ReleaseOutputs()
	{
		if ( _hinge.IsValid() ) _hinge.Destroy();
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
