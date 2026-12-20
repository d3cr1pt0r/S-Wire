// Only prevent entry into vacant seats. Never trap an occupant or enable a seat
// which another device had already disabled.
public sealed class SWSeatLock
{
	BaseChair _locked;
	public void Update( BaseChair chair, bool requested )
	{
		if ( _locked.IsValid() && (!requested || chair != _locked) )
		{
			_locked.Enabled = true;
			_locked = null;
		}
		if ( !requested || !chair.IsValid() || !chair.Enabled || chair.IsOccupied ) return;
		_locked = chair;
		chair.Enabled = false;
	}
}

public class SWSeatControl : SWNumber
{
	public SWDevice Seat { get; set; }
	public BaseChair Chair
	{
		get
		{
			var obj = Seat.IsValid() ? Resolve( Seat ) : Support;
			if ( !CanChange( obj ) ) return null;
			var chair = obj.GetComponentInParent<BaseChair>( true );
			return chair.IsValid() ? chair : obj.GetComponentInChildren<BaseChair>( true );
		}
	}
	public PlayerController Driver
	{
		get
		{
			var chair = Chair;
			return chair.IsValid() && chair.IsOccupied ? chair.GetOccupant() : null;
		}
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Seat", SWLink.Entity ) ) Seat = p.Source as SWDevice;
	}
}

[Icon( "memory" ), Title( "Wire Pod Controller" )]
public sealed class SWPod : SWSeatControl
{
	public override string DeviceName => "Pod Controller";
	public SWOutput ActiveOutput { get; set; } = new SWOutput();
	public SWOutput W { get; set; } = new SWOutput();
	public SWOutput S { get; set; } = new SWOutput();
	public SWOutput A { get; set; } = new SWOutput();
	public SWOutput D { get; set; } = new SWOutput();
	public SWOutput Pitch { get; set; } = new SWOutput();
	public SWOutput Yaw { get; set; } = new SWOutput();
	public SWOutput Speed { get; set; } = new SWOutput();

	SWSeatLock _lock = new SWSeatLock();
	public float Lock { get; set; }
	bool _eject;
	string[] _actions = new string[] { "jump", "run", "duck", "attack1", "attack2", "reload", "use", "flashlight" };
	string[] _keys = new string[] { "Space", "Shift", "Ctrl", "Mouse1", "Mouse2", "R", "E", "F" };
	SWOutput[] _buttons = new SWOutput[8];
	public SWOutput Distance { get; set; } = new SWOutput();
	Vector3 _aim;
	Vector3 _direction;
	GameObject _hit;
	public override GameObject Marked => Driver.IsValid() ? Driver.GameObject : null;
	public override GameObject EntityAt( int slot ) => _hit;
	public override Vector3 PositionAt( int slot ) => slot == 1 ? _aim : _direction;
	public override float Evaluate( float dt )
	{
		var chair = Chair;
		var driver = Driver;
		if ( _eject && driver.IsValid() )
		{
			chair.Eject( driver );
			driver = null;
		}
		_eject = false;
		_lock.Update( chair, Lock > 0f );
		bool active = driver.IsValid();
		var owner = active ? driver.Network.Owner : null;
		var move = active ? chair.WorldRotation.Inverse * driver.WishVelocity : Vector3.Zero;
		Send( ActiveOutput, active ? 1f : 0f );
		Send( W, (owner == null ? move.x > 0f : owner.Down( "forward" )) ? 1f : 0f );
		Send( S, (owner == null ? move.x < 0f : owner.Down( "backward" )) ? 1f : 0f );
		Send( A, (owner == null ? move.y > 0f : owner.Down( "left" )) ? 1f : 0f );
		Send( D, (owner == null ? move.y < 0f : owner.Down( "right" )) ? 1f : 0f );
		for ( int i = 0; i < _buttons.Length; i++ )
			Send( _buttons[i], owner != null && owner.Down( _actions[i] ) ? 1f : 0f );
		if ( active )
		{
			var eye = driver.EyeTransform;
			_direction = eye.Forward;
			var trace = Scene.Trace.FromTo( eye.Position, eye.Position + _direction * 32768f )
				.IgnoreGameObjectHierarchy( driver.GameObject ).IgnoreGameObjectHierarchy( chair.GameObject ).Run();
			_hit = trace.Hit ? trace.GameObject : null;
			_aim = trace.EndPosition;
			Send( Distance, trace.Distance );
		}
		else
		{
			_hit = null;
			_aim = _direction = Vector3.Zero;
			Send( Distance, 0f );
		}
		Send( Pitch, active ? driver.EyeAngles.pitch : 0f );
		Send( Yaw, active ? driver.EyeAngles.yaw : 0f );
		var body = ControlledBody( Seat );
		Send( Speed, body.IsValid() ? body.Velocity.Length : 0f );
		return active ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_lock.Update( null, false );
		_eject = false;
		_hit = null;
		_aim = _direction = Vector3.Zero;
		foreach ( var button in _buttons ) Send( button, 0f );
		Send( Distance, 0f );
		Send( ActiveOutput, 0f );
		Send( W, 0f );
		Send( S, 0f );
		Send( A, 0f );
		Send( D, 0f );
		Send( Pitch, 0f );
		Send( Yaw, 0f );
		Send( Speed, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Pulse( "Eject" ) ) _eject = true;
		if ( p.Number( "Lock" ) ) Lock = p.Value;
		if ( !p.Registering ) return;
		for ( int i = 0; i < _buttons.Length; i++ )
		{
			if ( _buttons[i] == null ) _buttons[i] = new SWOutput();
			p.Output( _keys[i], _buttons[i] );
		}
		p.Reference( "AimPos", SWLink.Vector, 1 );
		p.Reference( "AimVector", SWLink.Vector, 2 );
		p.Reference( "Entity", SWLink.Entity, 1 );
		p.Output( "Distance", Distance );
		p.Output( "Active", ActiveOutput );
		p.Output( "W", W );
		p.Output( "S", S );
		p.Output( "A", A );
		p.Output( "D", D );
		p.Output( "Pitch", Pitch );
		p.Output( "Yaw", Yaw );
		p.Output( "Speed", Speed );
		p.Reference( "Driver", SWLink.Entity );
	}
}

[Icon( "memory" ), Title( "Wire Eye Pod" )]
public sealed class SWEyePod : SWSeatControl
{
	public override string DeviceName => "Eye Pod";
	[Property, ClientEditable] public bool Absolute { get; set; }
	[Property, ClientEditable] public float Scale { get; set; } = 1f;
	public float Enable { get; set; } = 1f;
	public SWOutput X { get; set; } = new SWOutput();
	public SWOutput Y { get; set; } = new SWOutput();

	[Property, ClientEditable] public float LimitX { get; set; }
	[Property, ClientEditable] public float LimitY { get; set; }
	Angles _origin;
	Angles _last;
	float Axis( float delta, float limit )
	{
		float value = SWMath.Wrap( delta, 360f ) * Scale;
		return limit > 0f ? SWMath.Limit( value, -limit, limit ) : value;
	}
	public override Vector3 PositionAt( int slot ) => new Vector3( X.Value, Y.Value, 0f );
	public void Reset()
	{
		var driver = Driver;
		_origin = _last = driver.IsValid() ? driver.EyeAngles : new Angles( 0f, 0f, 0f );
		_previous = driver;
	}
	PlayerController _previous;
	public override float Evaluate( float dt )
	{
		var driver = Driver;
		bool valid = driver.IsValid() && Enable > 0f;
		Angles angle = valid ? driver.EyeAngles : new Angles( 0f, 0f, 0f );
		if ( !valid || driver != _previous )
		{
			_last = angle;
			_origin = new Angles( 0f, 0f, 0f );
		}
		var reference = Absolute ? _origin : _last;
		Send( X, valid ? Axis( angle.yaw - reference.yaw, LimitX ) : 0f );
		Send( Y, valid ? Axis( angle.pitch - reference.pitch, LimitY ) : 0f );
		_previous = valid ? driver : null;
		_last = angle;
		return valid ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_previous = null;
		Send( X, 0f );
		Send( Y, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Enable" ) ) Enable = p.Value;
		if ( p.Pulse( "Reset" ) ) Reset();
		p.Reference( "XY", SWLink.Vector, 1 );
		p.Output( "X", X );
		p.Output( "Y", Y );
	}
}

[Icon( "memory" ), Title( "Wire Exit Point" )]
public sealed class SWExit : SWSeatControl
{
	public override string DeviceName => "Exit Point";
	public float Enable { get; set; } = 1f;
	[Property, ClientEditable] public bool Local { get; set; }
	public SWVectorSource Facing { get; set; }
	public SWVectorSource Position { get; set; }

	BaseChair _chair;
	GameObject[] _saved;
	GameObject _exit;
	void Restore()
	{
		if ( _chair.IsValid() && _chair.ExitPoints != null && _chair.ExitPoints.Length == 1 && _chair.ExitPoints[0] == _exit ) _chair.ExitPoints = _saved;
		if ( _exit.IsValid() ) _exit.Destroy();
		_exit = null;
		_chair = null;
	}
	public override float Evaluate( float dt )
	{
		var chair = Enable > 0f ? Chair : null;
		if ( chair != _chair ) Restore();
		if ( !chair.IsValid() ) return 0f;
		if ( !_exit.IsValid() )
		{
			_chair = chair;
			_saved = chair.ExitPoints;
			_exit = new GameObject( true, "Wire exit" );
			_exit.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			_exit.NetworkMode = NetworkMode.Never;
			_chair.ExitPoints = new GameObject[] { _exit };
		}
		var point = SWVectorSource.Read( Position );
		_exit.WorldPosition = !Position.IsValid() ? WorldPosition + WorldRotation.Up * 4f :
			Local ? chair.WorldTransform.PointToWorld( point ) : point;
		var angle = SWVectorSource.Read( Facing );
		var rotation = Rotation.From( angle.x, angle.y, angle.z );
		_exit.WorldRotation = !Facing.IsValid() ? WorldRotation : Local ? chair.WorldRotation * rotation : rotation;
		return 1f;
	}
	protected override void ReleaseOutputs() { Restore(); base.ReleaseOutputs(); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Enable" ) ) Enable = p.Value;
		if ( p.Link( "Angle", SWLink.Vector ) ) Facing = p.Source as SWVectorSource;
		if ( p.Link( "Position", SWLink.Vector ) ) Position = p.Source as SWVectorSource;
	}
}

[Icon( "memory" ), Title( "Wire Vehicle Controller" )]
public sealed class SWVehicle : SWNumber
{
	public override string DeviceName => "Vehicle Controller";
	SWSeatLock _lock = new SWSeatLock();
	public float Lock { get; set; }
	public float Engine { get; set; }
	public float Throttle { get; set; }
	public float Steering { get; set; }
	public float Handbrake { get; set; }
	public float Boost { get; set; }
	public SWDevice VehicleLink { get; set; }
	public SWOutput Speed { get; set; } = new SWOutput();
	public SWOutput Gear { get; set; } = new SWOutput();

	public override GameObject Marked => VehicleLink.IsValid() ? Resolve( VehicleLink ) : Support;

	// Sandbox consumes SetDriverInput only for NPC occupants. An empty buggy
	// keeps its parking brake on, so drive its chassis while it is on the ground.
	void Drive( FourWheelVehicle car )
	{
		if ( car.Seat.IsValid() && car.Seat.IsOccupied )
		{
			if ( !car.Seat.GetOccupant().IsValid() ) car.SetDriverInput( Throttle, -Throttle, Steering, Handbrake > 0f, Boost > 0f );
			return;
		}
		var body = car.GetComponent<Rigidbody>();
		if ( !body.IsValid() || body.IsProxy || !body.MotionEnabled || car.IsOverturned() ) return;
		var up = car.WorldRotation.Up;
		var origin = car.WorldPosition;
		var ground = Scene.Trace.FromTo( origin, origin - up * (64f * car.WorldScale.z) ).IgnoreGameObjectHierarchy( car.GameObject ).Run();
		if ( !ground.Hit ) return;
		var forward = car.WorldRotation.Forward;
		float speed = body.Velocity.Dot( forward );
		float turn = SWMath.Limit( Steering, -1f, 1f ) * SWMath.Limit( speed / 120f, -1f, 1f );
		float power = SWMath.Limit( Throttle, -1f, 1f ) * (Boost > 0f ? 1.5f : 1f);
		float accel = power * 950f;
		if ( Handbrake > 0f ) accel = SWMath.Limit( -speed * 10f, -1200f, 1200f );
		else if ( speed * power > 0f && MathF.Abs( speed ) > 1000f ) accel = 0f;
		if ( accel != 0f ) body.ApplyForce( forward * (body.Mass * accel) );
		if ( turn != 0f ) body.AngularVelocity += up * (-turn * 1.3f - body.AngularVelocity.Dot( up ));
	}

	public override float Evaluate( float dt )
	{
		var obj = Marked;
		var car = CanChange( obj ) ? obj.GetComponentInParent<FourWheelVehicle>() : null;
		_lock.Update( car.IsValid() && CanChange( car.GameObject ) ? car.Seat : null, Lock > 0f );
		if ( !car.IsValid() ) { Send( Speed, 0f ); Send( Gear, 0f ); return 0f; }
		if ( Engine > 0f && CanChange( car.GameObject ) ) Drive( car );
		Send( Speed, car.Speed );
		Send( Gear, car.Gear );
		return 1f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_lock.Update( null, false );
		Send( Speed, 0f );
		Send( Gear, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Lock" ) ) Lock = p.Value;
		if ( p.Number( "Engine" ) ) Engine = p.Value;
		if ( p.Number( "Throttle" ) ) Throttle = p.Value;
		if ( p.Number( "Steering" ) ) Steering = p.Value;
		if ( p.Number( "Handbrake" ) ) Handbrake = p.Value;
		if ( p.Number( "Boost" ) ) Boost = p.Value;
		if ( p.Link( "Vehicle", SWLink.Entity ) ) VehicleLink = p.Source as SWDevice;
		p.Output( "Speed", Speed );
		p.Output( "Gear", Gear );
		p.Reference( "Vehicle", SWLink.Entity );
	}
}

[Icon( "memory" ), Title( "Wire Camera Controller" )]
public sealed class SWCameraControl : SWVectorSource
{
	public override string DeviceName => "Camera Controller";
	public float Activated { get; set; }
	public float PosX { get; set; }
	public float PosY { get; set; }
	public float PosZ { get; set; }
	public float Pitch { get; set; }
	public float Yaw { get; set; }
	public float Roll { get; set; }
	public float FOV { get; set; } = 75f;
	public CameraFeed Camera { get; set; }
	public SWVectorSource Position { get; set; }
	public SWVectorSource Angle { get; set; }
	public SWOutput On { get; set; } = new SWOutput();

	public override Vector3 Calculate( float dt )
	{
		bool enabled = Activated > 0f && Camera.IsValid() && CanChange( Camera.GameObject );
		var camera = enabled ? Camera.GetComponent<CameraEntity>() : null;
		if ( !camera.IsValid() ) { Send( On, 0f ); return Vector3.Zero; }
		var position = Position.IsValid() ? SWVectorSource.Read( Position ) : new Vector3( PosX, PosY, PosZ );
		var angle = Angle.IsValid() ? SWVectorSource.Read( Angle ) : new Vector3( Pitch, Yaw, Roll );
		if ( !(position.Length < 100000f) ) { Send( On, 0f ); return Vector3.Zero; }
		var view = new Transform( position, Rotation.From( angle.x, angle.y, angle.z ) );
		camera.Fov = SWMath.Limit( FOV, 1f, 150f );
		camera.AlignView( view );
		Send( On, 1f );
		return Scene.Trace.FromTo( position, position + view.Forward * 8192f ).IgnoreGameObjectHierarchy( camera.GameObject ).Run().EndPosition;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( On, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Activated" ) ) Activated = p.Value;
		if ( p.Number( "X" ) ) PosX = p.Value;
		if ( p.Number( "Y" ) ) PosY = p.Value;
		if ( p.Number( "Z" ) ) PosZ = p.Value;
		if ( p.Number( "Pitch" ) ) Pitch = p.Value;
		if ( p.Number( "Yaw" ) ) Yaw = p.Value;
		if ( p.Number( "Roll" ) ) Roll = p.Value;
		if ( p.Number( "FOV" ) ) FOV = p.Value;
		if ( p.Link( "Camera", SWLink.Video ) ) Camera = p.Source as CameraFeed;
		if ( p.Link( "Position", SWLink.Vector ) ) Position = p.Source as SWVectorSource;
		if ( p.Link( "Angle", SWLink.Vector ) ) Angle = p.Source as SWVectorSource;
		p.Output( "On", On );
		p.Reference( "HitPos" );
	}
}
