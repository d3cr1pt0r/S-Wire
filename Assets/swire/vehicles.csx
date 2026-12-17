public class SWSeatControl : SWNumber
{
	public SWDevice Seat { get; set; }
	public BaseChair Chair
	{
		get
		{
			var obj = Seat.IsValid() ? Resolve( Seat ) : Support;
			if ( !CanChange( obj ) ) return null;
			var chair = obj.GetComponentInParent<BaseChair>();
			return chair.IsValid() ? chair : obj.GetComponentInChildren<BaseChair>();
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

	public override GameObject Marked => Driver.IsValid() ? Driver.GameObject : null;
	public override float Evaluate( float dt )
	{
		var driver = Driver;
		bool active = driver.IsValid();
		var move = active ? WorldRotation.Inverse * driver.WishVelocity : Vector3.Zero;
		Send( ActiveOutput, active ? 1f : 0f );
		Send( W, move.x > 0f ? 1f : 0f ); Send( S, move.x < 0f ? 1f : 0f );
		Send( A, move.y > 0f ? 1f : 0f ); Send( D, move.y < 0f ? 1f : 0f );
		Send( Pitch, active ? driver.EyeAngles.pitch : 0f );
		Send( Yaw, active ? driver.EyeAngles.yaw : 0f );
		var body = ControlledBody( Seat );
		Send( Speed, body.IsValid() ? body.Velocity.Length : 0f );
		return active ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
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

	Angles _last;
	PlayerController _previous;
	public override float Evaluate( float dt )
	{
		var driver = Driver;
		bool valid = driver.IsValid() && Enable > 0f;
		Angles angle = valid ? driver.EyeAngles : new Angles( 0f, 0f, 0f );
		if ( driver != _previous ) _last = angle;
		Send( X, !valid ? 0f : Scale * (Absolute ? angle.yaw : SWMath.Wrap( angle.yaw - _last.yaw, 360f )) );
		Send( Y, !valid ? 0f : Scale * (Absolute ? angle.pitch : SWMath.Wrap( angle.pitch - _last.pitch, 360f )) );
		_previous = driver;
		_last = angle;
		return valid ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( X, 0f );
		Send( Y, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Enable" ) ) Enable = p.Value;
		p.Output( "X", X );
		p.Output( "Y", Y );
	}
}

[Icon( "memory" ), Title( "Wire Exit Point" )]
public sealed class SWExit : SWSeatControl
{
	public override string DeviceName => "Exit Point";
	public float Enable { get; set; } = 1f;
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
		_exit.WorldPosition = Position.IsValid() ? SWVectorSource.Read( Position ) : WorldPosition + WorldRotation.Up * 4f;
		_exit.WorldRotation = WorldRotation;
		return 1f;
	}
	protected override void ReleaseOutputs() { Restore(); base.ReleaseOutputs(); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Enable" ) ) Enable = p.Value;
		if ( p.Link( "Position", SWLink.Vector ) ) Position = p.Source as SWVectorSource;
	}
}

[Icon( "memory" ), Title( "Wire Vehicle Controller" )]
public sealed class SWVehicle : SWNumber
{
	public override string DeviceName => "Vehicle Controller";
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
		if ( !car.IsValid() ) { Send( Speed, 0f ); Send( Gear, 0f ); return 0f; }
		if ( Engine > 0f && CanChange( car.GameObject ) ) Drive( car );
		Send( Speed, car.Speed );
		Send( Gear, car.Gear );
		return 1f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Speed, 0f );
		Send( Gear, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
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
