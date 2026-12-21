public class SWSeatControl : SWNumber
{
	public SWDevice Seat { get; set; }
	protected SWDevice SeatList;
	protected List<GameObject> WiredSeats => SeatList.IsValid() && SeatList.Active ? SeatList.Entities : null;
	protected BaseChair FindChair( GameObject obj )
	{
		if ( !CanChange(obj) ) return null;
		return obj.GetComponentInParent<BaseChair>(true) ?? obj.GetComponentInChildren<BaseChair>(true);
	}
	float _search;
	BaseChair _nearby;
	public BaseChair Chair
	{
		get
		{
			var items = WiredSeats;
			if ( items != null )
			{
				BaseChair first = null;
				foreach ( var item in items )
				{
					var candidate = FindChair( item );
					if ( !candidate.IsValid() ) continue;
					if ( candidate.IsOccupied ) return candidate;
					if ( !first.IsValid() ) first = candidate;
				}
				return first;
			}
			var obj = Seat.IsValid() ? Resolve( Seat ) : LinkedObject ?? Support;
			var chair = FindChair( obj );
			if ( chair.IsValid() ) return chair;
			if ( !(this is SWPod pod) || Seat.IsValid() || LinkedObject.IsValid() ) return null;
			if ( Time.Now >= _search )
			{
				_search = Time.Now + 0.5f;
				_nearby = null;
				float best = pod.Range;
				foreach ( var candidate in Scene.GetAllComponents<BaseChair>() )
				{
					float distance = (candidate.WorldPosition-WorldPosition).Length;
					if ( distance <= best && CanChange(candidate.GameObject) ) { best = distance; _nearby = candidate; }
				}
			}
			return _nearby.IsValid() && CanChange(_nearby.GameObject) ? _nearby : null;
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
		if ( this is SWPod )
		{
			if ( p.Link( "Seat", SWLink.Entity ) ) Seat = p.Source as SWDevice;
			return;
		}
		bool exit = this is SWExit;
		string single = exit ? "Entity" : "Vehicle";
		if ( p.Link( single, SWLink.Entity ) ) { Seat = p.Source as SWDevice; SeatList = null; }
		if ( p.Link( exit ? "Entities" : "Vehicles", SWLink.EntityList ) ) { SeatList = p.Source as SWDevice; Seat = null; }
	}
}

[Icon( "memory" ), Title( "Wire Pod Controller" )]
public sealed class SWPod : SWSeatControl
{
	public override string DeviceName => "Pod Controller";
	[Property, ClientEditable] public float Range { get; set; } = 1000f;
	SWOutput _bearing = new SWOutput(), _elevation = new SWOutput();
	SWOutput _mouseX = new SWOutput(), _mouseY = new SWOutput();
	bool _disabled;
	public SWOutput ActiveOutput { get; set; } = new SWOutput();
	public SWOutput W { get; set; } = new SWOutput();
	public SWOutput S { get; set; } = new SWOutput();
	public SWOutput A { get; set; } = new SWOutput();
	public SWOutput D { get; set; } = new SWOutput();
	public SWOutput Pitch { get; set; } = new SWOutput();
	public SWOutput Yaw { get; set; } = new SWOutput();
	public SWOutput Speed { get; set; } = new SWOutput();

	SWRestriction _lock;
	public float Lock { get; set; }
	bool _eject;
	string[] _actions = new string[] { "jump", "run", "duck", "attack1", "attack2", "reload", "use", "flashlight", "walk", "duck", "use", "view" };
	string[] _keys = new string[] { "Space", "Shift", "Ctrl", "Mouse1", "Mouse2", "R", "E", "F", "Alt", "Duck", "Use", "Zoom" };
	SWOutput[] _buttons = new SWOutput[12];
	public SWOutput Distance { get; set; } = new SWOutput();
	Vector3 _aim;
	Vector3 _direction;
	GameObject _hit;
	public override GameObject Marked => Driver.IsValid() ? Driver.GameObject : null;
	public override GameObject EntityAt( int slot ) => slot == 3 ? Chair?.GameObject : slot == 1 ? _hit : Marked;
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
		_lock = SWRestriction.Update( _lock, Lock > 0f && (!driver.IsValid() || SWLimits.On("pod_lock")) ? chair : null, SWRestrictionKind.Seat );
		bool occupied = driver.IsValid() && driver.Network.Owner != null;
		bool active = occupied && !_disabled;
		var owner = active ? driver.Network.Owner : null;
		Send(_mouseX,owner==null ? 0f : owner.MouseDelta.x);
		Send(_mouseY,owner==null ? 0f : owner.MouseDelta.y);
		var move = active ? chair.WorldRotation.Inverse * driver.WishVelocity : Vector3.Zero;
		Send( ActiveOutput, occupied ? 1f : 0f );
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
		var look = active ? (chair.WorldRotation.Inverse * Rotation.From(driver.EyeAngles)).Angles() : new Angles(0f,0f,0f);
		Send( _bearing, look.yaw );
		Send( _elevation, -look.pitch );
		Send( Pitch, active ? driver.EyeAngles.pitch : 0f );
		Send( Yaw, active ? driver.EyeAngles.yaw : 0f );
		var body = chair.IsValid() ? chair.GetComponentInParent<Rigidbody>() : null;
		Send( Speed, body.IsValid() ? body.Velocity.Length : 0f );
		return occupied ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_lock = SWRestriction.Update( _lock, null, SWRestrictionKind.Seat );
		_eject = false;
		_hit = null;
		_aim = _direction = Vector3.Zero;
		foreach ( var button in _buttons ) Send( button, 0f );
		Send( Distance, 0f );
		Send( ActiveOutput, 0f );
		Send( _bearing, 0f );
		Send( _elevation, 0f );
		Send( _mouseX, 0f );
		Send( _mouseY, 0f );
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
		if ( p.Number("Disable") ) _disabled = p.Value != 0;
		if ( p.Link("Vehicle", SWLink.Entity) ) Seat = p.Source as SWDevice;
		p.Reference("Vehicle",SWLink.Entity,3);
		p.Output("MouseX",_mouseX);
		p.Output("MouseY",_mouseY);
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
		p.Reference( "Entity", SWLink.Entity );
		p.Reference( "AimEntity", SWLink.Entity, 1 );
		p.Output( "Bearing", _bearing );
		p.Output( "Elevation", _elevation );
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
	[Property, ClientEditable] public bool FreezePitch { get; set; }
	[Property, ClientEditable] public bool FreezeYaw { get; set; }
	[Sync( SyncFlags.FromHost )] public GameObject ViewDriver { get; set; }
	[Sync( SyncFlags.FromHost )] public Vector3 LockAngles { get; set; }
	SWVectorSource _setView;
	float _setPitch, _setYaw, _freePitch, _freeYaw;
	Angles _start;
	protected override void OnUpdate()
	{
		base.OnUpdate();
		var local = ViewDriver.IsValid() ? ViewDriver.GetComponent<PlayerController>() : null;
		if ( !local.IsValid() || local.IsProxy || ViewDriver.Network.Owner != Connection.Local ) return;
		var angles = local.EyeAngles;
		int mask = (int)LockAngles.z;
		if ( (mask & 1) != 0 ) angles.pitch = LockAngles.x;
		if ( (mask & 2) != 0 ) angles.yaw = LockAngles.y;
		if ( mask != 0 ) local.EyeAngles = angles;
	}
	[Property, ClientEditable] public bool Absolute { get; set; }
	[Property, ClientEditable, Title( "Zero when inactive" )] public bool DefaultToZero { get; set; } = true;
	[Property, ClientEditable] public float Scale { get; set; } = 1f;
	public float Enable { get; set; } = 1f;
	public SWOutput X { get; set; } = new SWOutput();
	public SWOutput Y { get; set; } = new SWOutput();

	[Property, ClientEditable] public float XMin { get; set; }
	[Property, ClientEditable] public float XMax { get; set; }
	[Property, ClientEditable] public float YMin { get; set; }
	[Property, ClientEditable] public float YMax { get; set; }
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
		if ( !valid || driver != _previous ) _start = angle;
		bool pitch = _freePitch <= 0f && (FreezePitch || Wired("SetPitch") || _setView.IsValid());
		bool yaw = _freeYaw <= 0f && (FreezeYaw || Wired("SetYaw") || _setView.IsValid());
		var view = SWVectorSource.Read( _setView );
		float px = _setView.IsValid() ? view.x : Wired("SetPitch") ? _setPitch : _start.pitch;
		float py = _setView.IsValid() ? view.y : Wired("SetYaw") ? _setYaw : _start.yaw;
		ViewDriver = valid && (pitch || yaw) ? driver.GameObject : null;
		LockAngles = new Vector3( SWMath.Limit(px,-89f,89f), SWMath.Wrap(py,360f), (pitch ? 1f : 0f) + (yaw ? 2f : 0f) );
		var reference = Absolute ? _origin : _last;
		float x = Axis(angle.yaw-reference.yaw,LimitX);
		float y = Axis(angle.pitch-reference.pitch,LimitY);
		Send( X, !valid ? (DefaultToZero ? 0f : X.Value) : XMin < XMax ? SWMath.Limit(x,XMin,XMax) : x );
		Send( Y, !valid ? (DefaultToZero ? 0f : Y.Value) : YMin < YMax ? SWMath.Limit(y,YMin,YMax) : y );
		_previous = valid ? driver : null;
		_last = angle;
		return valid ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_previous = null;
		ViewDriver = null;
		Send( X, 0f );
		Send( Y, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Enable" ) ) Enable = p.Value;
		if ( p.Pulse( "Reset" ) ) Reset();
		if ( p.Number( "SetPitch" ) ) _setPitch = p.Value;
		if ( p.Number( "SetYaw" ) ) _setYaw = p.Value;
		if ( p.Link( "SetViewAngle", SWLink.Vector ) ) _setView = p.Source as SWVectorSource;
		if ( p.Number( "UnfreezePitch" ) ) _freePitch = p.Value;
		if ( p.Number( "UnfreezeYaw" ) ) _freeYaw = p.Value;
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

	[Property, ClientEditable] public float MaxDistance { get; set; } = 1000f;
	List<SWExitOverride> _exits = new List<SWExitOverride>();
	int _used;
	bool _localPosition, _localFacing;
	HashSet<BaseChair> _seats = new HashSet<BaseChair>();

	void AddExit( BaseChair chair )
	{
		if ( !chair.IsValid() || !CanChange(chair.GameObject) || !_seats.Add(chair) ) return;
		var point = !Position.IsValid() ? WorldPosition + WorldRotation.Up * 4f :
			(Local || _localPosition) ? chair.WorldTransform.PointToWorld(Position.Sample) : Position.Sample;
		float range = SWLimits.Get("pod_distance");
		if ( MaxDistance > 0 ) range = Math.Min( range, MaxDistance );
		if ( (point-chair.WorldPosition).Length > range ) return;
		var angle = SWVectorSource.Read(Facing);
		var rotation = Rotation.From(angle.x,angle.y,angle.z);
		if ( _used >= _exits.Count ) _exits.Add(new SWExitOverride());
		_exits[_used].Apply(chair,point,!Facing.IsValid() ? WorldRotation : (Local || _localFacing) ? chair.WorldRotation*rotation : rotation);
		_used++;
	}
	void Trim( int count )
	{
		while ( _exits.Count > count )
		{
			_exits[_exits.Count-1].Restore();
			_exits.RemoveAt(_exits.Count-1);
		}
	}
	public override float Evaluate( float dt )
	{
		_used = 0;
		_seats.Clear();
		if ( Enable > 0 )
		{
			var list = WiredSeats;
			if ( list == null && !Seat.IsValid() && LinkedObject.IsValid() ) list = DirectLinks;
			if ( list == null ) AddExit( Chair );
			else foreach ( var item in list ) AddExit( FindChair( item ) );
		}
		Trim(_used);
		return _used > 0 ? 1f : 0f;
	}
	protected override void ReleaseOutputs() { Trim(0); base.ReleaseOutputs(); }
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Enable" ) ) Enable = p.Value;
		if ( p.Link( "Angle", SWLink.Vector ) ) { Facing = p.Source as SWVectorSource; _localFacing = false; }
		if ( p.Link( "Local Angle", SWLink.Vector ) ) { Facing = p.Source as SWVectorSource; _localFacing = true; }
		if ( p.Link( "Position", SWLink.Vector ) ) { Position = p.Source as SWVectorSource; _localPosition = false; }
		if ( p.Link( "Local Position", SWLink.Vector ) ) { Position = p.Source as SWVectorSource; _localPosition = true; }
	}
}

[Icon( "memory" ), Title( "Wire Vehicle Controller" )]
public sealed class SWVehicle : SWNumber
{
	public override string DeviceName => "Vehicle Controller";
	SWRestriction _lock;
	public float Lock { get; set; }
	public float Engine { get; set; }
	public float Throttle { get; set; }
	public float Steering { get; set; }
	public float Handbrake { get; set; }
	public float Boost { get; set; }
	public SWDevice VehicleLink { get; set; }
	public SWOutput Speed { get; set; } = new SWOutput();
	public SWOutput Gear { get; set; } = new SWOutput();

	public override GameObject Marked => VehicleLink.IsValid() ? Resolve( VehicleLink ) : LinkedOrSupport;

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
		_lock = SWRestriction.Update( _lock, Lock > 0f && car.IsValid() && CanChange( car.GameObject ) ? car.Seat : null, SWRestrictionKind.Seat );
		if ( !car.IsValid() ) { Send( Speed, 0f ); Send( Gear, 0f ); return 0f; }
		if ( Engine > 0f && CanChange( car.GameObject ) ) Drive( car );
		Send( Speed, car.Speed );
		Send( Gear, car.Gear );
		return 1f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_lock = SWRestriction.Update( _lock, null, SWRestrictionKind.Seat );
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
	[Property, ClientEditable] public bool PlayerView { get; set; }
	[Sync( SyncFlags.FromHost )] public string Viewers { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public Vector3 ViewPosition { get; set; }
	[Sync( SyncFlags.FromHost )] public Rotation ViewRotation { get; set; }
	[Sync( SyncFlags.FromHost )] public float ViewFov { get; set; }
	SWViewers _viewers = new SWViewers();
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool ClientMovement { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool ClientZoom { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool AutoUnclip { get; set; }
	[Property, ClientEditable, Title( "Use parent-local coordinates" )] public bool ParentLocal { get; set; }
	[Sync( SyncFlags.FromHost )] public float Distance { get; set; }
	[Sync( SyncFlags.FromHost )] public float MaxDistance { get; set; } = 16000f;
	SWVectorSource _direction;
	SWDevice _parent, _filter;
	bool _unroll;
	[Sync( SyncFlags.FromHost )] public bool Infrared { get; set; }
	ColorAdjustments _thermal;
	HighlightOutline _heat;
	List<GameObject> _warm = new List<GameObject>();
	float _rescan;

	// Only the current viewer gets the post effect. Own our components so
	// switching cameras never overwrites a map's colour grading.
	void ClearInfrared()
	{
		if ( _thermal.IsValid() ) _thermal.Destroy();
		if ( _heat.IsValid() ) _heat.Destroy();
		_thermal = null;
		_heat = null;
		_warm.Clear();
	}
	void UpdateInfrared( CameraComponent camera )
	{
		if ( !Infrared || !camera.IsValid() ) { ClearInfrared(); return; }
		if ( !_thermal.IsValid() || _thermal.GameObject != camera.GameObject || !_heat.IsValid() )
		{
			ClearInfrared();
			_thermal = camera.GameObject.AddComponent<ColorAdjustments>(false);
			_thermal.Flags |= ComponentFlags.NotNetworked | ComponentFlags.Hidden | ComponentFlags.NotSaved;
			_thermal.Saturation = 0f;
			_thermal.Contrast = 1.25f;
			_thermal.Enabled = true;
			_heat = ObjectHighlight.Create( GameObject );
			_rescan = 0f;
		}
		if ( Time.Now < _rescan ) return;
		_rescan = Time.Now + 0.25f;
		_warm.Clear();
		foreach ( var player in Scene.GetAllComponents<Player>() )
			if ( player.Active ) _warm.Add( player.GameObject );
		foreach ( var npc in Scene.GetAllComponents<BaseNpc>() )
			if ( npc.Active ) _warm.Add( npc.GameObject );
		foreach ( var prop in Scene.GetAllComponents<Prop>() )
		{
			if ( _warm.Count >= 128 ) break;
			if ( prop.Active && !prop.IsStatic ) _warm.Add( prop.GameObject );
		}
		ObjectHighlight.Show( _heat, _warm, new HighlightStyle( Color.White, Color.Transparent ) );
		_heat.InsideColor = new Color( 1f, 1f, 1f, 0.7f );
		_heat.InsideObscuredColor = Color.Transparent;
	}
	protected override void OnDisabled()
	{
		ClearInfrared();
		base.OnDisabled();
	}
	Vector3 _camPosition, _camDirection, _camAngles;
	public override Vector3 PositionAt( int slot ) => slot == 1 ? _camPosition : slot == 2 ? _camDirection : _camAngles;
	Vector3 _offset;
	float _zoom;
	protected override void OnPreRender()
	{
		if ( Scene != Game.ActiveScene || !SWViewers.Local(Viewers) )
		{
			_zoom = 0f;
			_offset = Vector3.Zero;
			ClearInfrared();
			return;
		}
		var camera = Scene.Camera;
		UpdateInfrared( camera );
		if ( !camera.IsValid() ) return;
		if ( ClientMovement )
		{
			_offset.x = SWMath.Limit(_offset.x + Input.MouseDelta.y*0.1f,-89,89);
			_offset.y -= Input.MouseDelta.x*0.1f;
		}
		else _offset = Vector3.Zero;
		if ( ClientZoom ) _zoom = SWMath.Limit(_zoom - Input.MouseWheel.y*12f,0f,MathF.Max(0f,MaxDistance-Distance));
		else _zoom = 0;
		var rotation = ViewRotation * Rotation.From(_offset.x,_offset.y,0);
		var goal = ViewPosition - rotation.Forward * (Distance + _zoom);
		if ( AutoUnclip )
		{
			var ray = Scene.Trace.FromTo(ViewPosition,goal).Radius(4f).IgnoreGameObjectHierarchy(GameObject).Run();
			if ( ray.Hit && !ray.StartedSolid ) goal = ray.EndPosition;
		}
		camera.WorldPosition = goal;
		camera.WorldRotation = rotation;
		camera.FieldOfView = Screen.CreateVerticalFieldOfView( ViewFov, 9f / 16f );
	}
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

	void ClearView()
	{
		Viewers = "";
		_camPosition = _camDirection = _camAngles = Vector3.Zero;
		SetTrace( null, Vector3.Zero, Vector3.Zero, 0f );
		Send( On, 0f );
	}
	public override Vector3 Calculate( float dt )
	{
		bool enabled = Activated > 0f && Camera.IsValid() && CanChange( Camera.GameObject );
		var camera = enabled ? Camera.GetComponent<CameraEntity>() : null;
		bool direct = Activated > 0f && (PlayerView || _viewers.Linked || LinkedObject.IsValid());
		if ( !direct ) Viewers = "";
		if ( !direct && !camera.IsValid() ) { ClearView(); return Vector3.Zero; }
		var position = Position.IsValid() ? SWVectorSource.Read( Position ) : new Vector3( PosX, PosY, PosZ );
		var angle = Angle.IsValid() ? SWVectorSource.Read( Angle ) : new Vector3( Pitch, Yaw, Roll );
		var direction = Read( _direction );
		var rotation = direction.Length > 0.001f ? Rotation.LookAt( direction ) : Rotation.From( angle.x, angle.y, angle.z );
		var parent = Resolve( _parent );
		if ( ParentLocal && parent.IsValid() )
		{
			position = parent.WorldTransform.PointToWorld( position );
			rotation = parent.WorldRotation * rotation;
		}
		if ( _unroll )
		{
			var a = rotation.Angles();
			rotation = Rotation.From( a.pitch, a.yaw, 0f );
		}
		var lens = position - rotation.Forward * Distance;
		if ( !(lens.Length < 100000f) ) { ClearView(); return Vector3.Zero; }
		if ( AutoUnclip && Distance != 0f )
		{
			var sweep = Scene.Trace.FromTo( position, lens ).Radius(4f).IgnoreGameObjectHierarchy(GameObject).Run();
			if ( sweep.Hit && !sweep.StartedSolid ) lens = sweep.EndPosition;
		}
		var view = new Transform( lens, rotation );
		_camPosition = lens;
		_camDirection = view.Forward;
		var angles = rotation.Angles();
		_camAngles = new Vector3( angles.pitch, angles.yaw, angles.roll );
		if ( direct )
		{
			ViewPosition = position;
			ViewRotation = view.Rotation;
			ViewFov = SWMath.Limit( FOV, 1f, 150f );
			var owner = SpawnOwner();
			Viewers = _viewers.Linked || LinkedObject.IsValid() ? _viewers.Occupants(this) : owner == null ? "" : "|" + owner.Id.ToString() + "|";
		}
		if ( camera.IsValid() )
		{
			camera.Fov = SWMath.Limit( FOV, 1f, 150f );
			camera.AlignView( view );
		}
		Send( On, 1f );
		var ray = Scene.Trace.FromTo( lens, lens + view.Forward * 65536f ).IgnoreGameObjectHierarchy( GameObject );
		if ( camera.IsValid() ) ray = ray.IgnoreGameObjectHierarchy( camera.GameObject );
		if ( parent.IsValid() ) ray = ray.IgnoreGameObjectHierarchy( parent );
		var ignored = _filter.IsValid() && _filter.Active ? _filter.Entities : null;
		if ( ignored != null )
			foreach ( var item in ignored )
				if ( item.IsValid() ) ray = ray.IgnoreGameObjectHierarchy( item );
		var trace = ray.Run();
		SetTrace( trace.Hit ? trace.GameObject : null, trace.EndPosition, trace.Normal, trace.Distance );
		return trace.EndPosition;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		ClearView();
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		_viewers.Ports( p, "Vehicles" );
		if ( p.Number( "Distance" ) ) Distance = SWMath.Limit( p.Value, -65536f, 65536f );
		if ( p.Number( "MaxDistance" ) ) MaxDistance = Wired("MaxDistance") ? SWMath.Limit( p.Value, 0f, 65536f ) : 16000f;
		if ( p.Number( "FLIR" ) ) Infrared = p.Value != 0f;
		if ( p.Number( "UnRoll" ) ) _unroll = p.Value != 0f;
		if ( p.Link( "Direction", SWLink.Vector ) ) _direction = p.Source as SWVectorSource;
		if ( p.Link( "Parent", SWLink.Entity ) ) _parent = p.Source as SWDevice;
		if ( p.Link( "FilterEntities", SWLink.EntityList ) ) _filter = p.Source as SWDevice;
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
		p.Reference( "CamPos", SWLink.Vector, 1 );
		p.Reference( "CamDir", SWLink.Vector, 2 );
		p.Reference( "CamAng", SWLink.Angle, 3 );
		p.Reference( "Trace", SWLink.Ranger );
	}
}

public sealed class SWExitOverride
{
	BaseChair _chair;
	GameObject _point;
	GameObject[] _saved;
	public void Restore()
	{
		if ( _chair.IsValid() && _chair.ExitPoints != null && _chair.ExitPoints.Length==1 && _chair.ExitPoints[0]==_point ) _chair.ExitPoints = _saved;
		if ( _point.IsValid() ) _point.Destroy();
		_point = null;
		_chair = null;
	}
	public void Apply( BaseChair chair, Vector3 position, Rotation rotation )
	{
		if ( chair != _chair || !_point.IsValid() )
		{
			Restore();
			_chair = chair;
			_saved = chair.ExitPoints;
			_point = new GameObject(true,"Wire exit");
			_point.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			_point.NetworkMode = NetworkMode.Never;
			chair.ExitPoints = new GameObject[] { _point };
		}
		_point.WorldPosition = position;
		_point.WorldRotation = rotation;
	}
}
