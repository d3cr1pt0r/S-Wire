public enum SWThrustEffect { Thruster, Fire, Smoke, Sparks, Off }
public enum SWThrustSound { Thruster, Rocket, [Title( "Buggy engine" )] Engine, [Title( "Physics gun" )] Physgun, Off }
public enum SWThrustSpace { Local, World, [Title( "Local XY with world Z" )] LocalXYWorldZ }

public class SWThrust : SWDevice
{
	[RequireComponent] public Rigidbody Body { get; set; }
	[Property, ClientEditable, Range(0,10000)] public float Force { get; set; } = 1500f;
	[Property, ClientEditable] public float ForceMax { get; set; } = 10000f;
	[Property, ClientEditable] public bool Bidirectional { get; set; } = true;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Exhaust effect" )] public SWThrustEffect Exhaust { get; set; } = SWThrustEffect.Fire;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Thrust sound" )] public SWThrustSound ThrustSound { get; set; } = SWThrustSound.Off;
	[Sync( SyncFlags.FromHost )] public bool Running { get; set; }
	public float AppliedForce { get; set; }

	public string EffectPath
	{
		get
		{
			switch ( Exhaust )
			{
				case SWThrustEffect.Thruster: return "entities/thruster/fx_thruster.prefab";
				case SWThrustEffect.Fire: return "particles/fire.prefab";
				case SWThrustEffect.Smoke: return "particles/smoke.prefab";
				case SWThrustEffect.Sparks: return "particles/sparks_light.prefab";
				default: return "";
			}
		}
	}
	public string LoopPath
	{
		get
		{
			switch ( ThrustSound )
			{
				case SWThrustSound.Thruster: return "entities/thruster/sounds/thruster_loop_default.sound";
				case SWThrustSound.Rocket: return "weapons/rpg/sounds/rocket_loop.sound";
				case SWThrustSound.Engine: return "sounds/vehicles/buggy/engine_idle.sound";
				case SWThrustSound.Physgun: return "weapons/physgun/sounds/physgun.active.loop.sound";
				default: return "";
			}
		}
	}

	GameObject _fx;
	SoundHandle _loop;
	string _lastEffect, _lastSound;
	void Quiet()
	{
		if ( _fx.IsValid() ) _fx.Destroy();
		if ( _loop.IsValid() ) _loop.Stop();
		_lastEffect = _lastSound = null;
	}
	protected override void OnDisabled() { Quiet(); base.OnDisabled(); }
	protected override void OnUpdate()
	{
		if ( !Running || !Scene.Camera.IsValid() )
		{
			if ( _lastEffect != null ) Quiet();
			return;
		}
		if ( _lastEffect != EffectPath )
		{
			if ( _fx.IsValid() ) _fx.Destroy();
			_lastEffect = EffectPath;
			if ( _lastEffect != "" )
			{
				_fx = Sandbox.GameObject.Clone(_lastEffect, WorldTransform);
				if ( _fx.IsValid() )
				{
					_fx.NetworkMode = NetworkMode.Never;
					_fx.Parent = GameObject;
					// The stock smoke and spark emitters stop after a short burst.
					foreach ( var emitter in _fx.GetComponents<ParticleSphereEmitter>(true) ) emitter.Loop = true;
					foreach ( var emitter in _fx.GetComponents<ParticleConeEmitter>(true) ) emitter.Loop = true;
				}
			}
		}
		if ( this is SWVectorThruster vector && _fx.IsValid() && vector.ExhaustAxis.Length > 0 )
			_fx.WorldRotation = Rotation.FromToRotation( Vector3.Up, vector.ExhaustAxis );
		if ( _lastSound != LoopPath )
		{
			if ( _loop.IsValid() ) _loop.Stop();
			_lastSound = LoopPath;
			if ( _lastSound != "" ) _loop = Sound.Play(_lastSound,WorldPosition);
		}
		if ( _loop.IsValid() ) _loop.Position = WorldPosition;
	}
}

public sealed class SWThruster : SWThrust
{
	[Property, ClientEditable] public float ForceMin { get; set; }
	public override string DeviceName => "Thruster";
	float _a, _mul, _forward, _reverse, _power = 1;
	protected override void Step( float dt )
	{
		float input = Wired("A") ? _a : Wired("Mul") ? _mul : _forward - _reverse;
		// Wiremod treats the minimum as a dead zone, including in reverse.
		float level = MathF.Abs(input) > MathF.Max(0.01f,ForceMin) && (Bidirectional || input > 0)
			? MathF.Min(input,ForceMax) : 0f;
		Running = level != 0 && Body.IsValid() && !Body.IsProxy;
		AppliedForce = Running ? SWMath.Limit(Force*level*50f*_power,-1e9f,1e9f) : 0f;
		if ( Running ) Body.ApplyForceAt(WorldPosition, WorldRotation.Down * AppliedForce);
	}
	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Number("A") ) _a = p.Value;
		if ( p.Number("Mul") ) _mul = p.Value;
		if ( p.Number("Activate") ) _forward = p.Value;
		if ( p.Number("Reverse") ) _reverse = p.Value;
		if ( p.Number("Power") ) _power = SWMath.Limit(p.Value,0,4);
	}
}

[Icon( "open_with" ), Title( "Wire Vector Thruster" )]
public sealed class SWVectorThruster : SWThrust
{
	[Property, ClientEditable] public float ForceMin { get; set; }
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	bool _angleInputs;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Use Pitch and Yaw" )] public bool AngleInputs
	{
		get => _angleInputs;
		set
		{
			if ( _angleInputs == value ) return;
			var old = BeforePortEdit();
			_angleInputs = value;
			X = Y = Z = Pitch = Yaw = 0;
			_hasPitch = _hasYaw = false;
			_vector = Direction = null;
			if ( old != null )
			{
				Running = false;
				AppliedForce = 0;
				InputsChanged( old );
			}
		}
	}
	protected override int Layout => AngleInputs ? 1 : 0;
	bool _hasPitch, _hasYaw;
	SWVectorSource _vector;
	[Sync( SyncFlags.FromHost )] public Vector3 ExhaustAxis { get; set; }
	public SWVectorSource Direction { get; set; }
	public SWDevice Entity { get; set; }
	[Property, Hide] public bool LocalAxes { get; set; } = true;
	[Property, Hide] public bool WorldZ { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Direction space" )] public SWThrustSpace Axes
	{
		get => WorldZ ? SWThrustSpace.LocalXYWorldZ : LocalAxes ? SWThrustSpace.Local : SWThrustSpace.World;
		set { LocalAxes = value != SWThrustSpace.World; WorldZ = value == SWThrustSpace.LocalXYWorldZ; }
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool UseMagnitude { get; set; }
	public float Pitch { get; set; }
	public float Yaw { get; set; }
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Mul { get; set; }
	public override string DeviceName => "Thruster";

	protected override void Step( float dt ) => Running = Thrust();
	bool Thrust()
	{
		AppliedForce = 0f;
		if ( Mul == 0f && !UseMagnitude ) return false;
		var body = Entity == null ? Body : ControlledBody( Entity );
		if ( !body.IsValid() || body.IsProxy ) return false;
		var source = _vector ?? Direction;
		var axis = source == null ? new Vector3( X, Y, Z ) : SWVectorSource.Read( source );
		if ( AngleInputs )
		{
			if ( !_hasPitch && !_hasYaw ) return false;
			float pitch = Pitch * MathF.PI / 180, yaw = Yaw * MathF.PI / 180;
			axis = new Vector3( MathF.Cos( pitch ) * MathF.Cos( yaw ), MathF.Sin( pitch ), MathF.Cos( pitch ) * MathF.Sin( yaw ) );
		}
		if ( axis.Length < 0.0001f || !float.IsFinite( axis.Length ) ) return false;
		var thrust = LocalAxes || WorldZ ? WorldRotation * -axis : -axis;
		if ( WorldZ ) thrust.z = -axis.z;
		float mul = UseMagnitude ? thrust.Length : Mul;
		if ( !Bidirectional && mul < 0 || !UseMagnitude && MathF.Abs(mul) <= MathF.Max(0.01f,ForceMin) || thrust.Length < 0.0001f ) return false;
		var max = MathF.Abs(ForceMax);
		AppliedForce = SWMath.Limit(Force*mul,-max,max)*50f;
		if ( AppliedForce == 0 ) return false;
		ExhaustAxis = -thrust.Normal;
		body.ApplyForceAt( WorldPosition, -ExhaustAxis * AppliedForce );
		return true;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Mul" ) ) Mul = p.Value;
		if ( AngleInputs || p.Releasing )
		{
			if ( p.Number( "Pitch" ) ) { Pitch = p.Value; _hasPitch = !p.Releasing; }
			if ( p.Number( "Yaw" ) ) { Yaw = p.Value; _hasYaw = !p.Releasing; }
		}
		if ( !AngleInputs || p.Releasing )
		{
			if ( p.Number( "X" ) ) X = p.Value;
			if ( p.Number( "Y" ) ) Y = p.Value;
			if ( p.Number( "Z" ) ) Z = p.Value;
			if ( p.Link( "Vector", SWLink.Vector ) ) _vector = p.Source as SWVectorSource;
			if ( p.Link( "Direction", SWLink.Vector ) ) Direction = p.Source as SWVectorSource;
		}
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
	}
}

[Icon( "scale" ), Title( "Wire Weight" )]
public sealed class SWWeight : SWNumber
{
	[RequireComponent] public Rigidbody Body { get; set; }
	[Property, ClientEditable] public float DefaultMass { get; set; } = 4f;
	public float Mass { get; set; }
	public SWDevice Entity { get; set; }
	public override string DeviceName => "Weight";
	Rigidbody _modified;
	float _original;
	float _applied;
	// A frozen body reports zero dynamic mass even with an active override.
	public float TipMass => _modified.IsValid() && !_modified.MotionEnabled && _modified.MassOverride > 0f
		? _modified.MassOverride : Out.Value;

	void Restore()
	{
		if ( _modified.IsValid() && !_modified.IsProxy && _modified.MassOverride == _applied )
			_modified.MassOverride = _original;
		_modified = null;
	}

	protected override void ReleaseOutputs() { Restore(); base.ReleaseOutputs(); }

	public override float Evaluate( float dt )
	{
		var body = Entity == null ? Body : ControlledBody( Entity );
		if ( body != _modified ) Restore();
		if ( !body.IsValid() || body.IsProxy ) return 0f;
		float next = SWMath.Limit( SWMath.Clean( Mass > 0f ? Mass : DefaultMass ), 0.001f, 50000f );
		if ( _modified == null || next != _applied )
		{
			if ( _modified == null || body.MassOverride != _applied ) _original = body.MassOverride;
			_modified = body;
			_applied = next;
			body.MassOverride = next;
		}
		return body.Mass;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Weight" ) && p.Value > 0f ) Mass = p.Value;
		p.Output( "Weight", Out );
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
	}
}

[Icon( "water" ), Title( "Wire Water Sensor" )]
public sealed class SWWater : SWNumber
{
	public override string DeviceName => "Water";
	SWOutput _depth = new SWOutput();
	float _next;
	float _submerged;

	public static bool Sample( Scene scene, Vector3 position, out float depth )
	{
		depth = 0f;
		foreach ( var water in scene.GetAllComponents<WaterVolume>() )
		{
			var box = water.GetComponent<BoxCollider>();
			if ( !water.Active || !box.IsValid() || !box.Active ) continue;
			var local = box.WorldTransform.PointToLocal( position ) - box.Center;
			var half = box.Scale * 0.5f;
			if ( MathF.Abs( local.x ) <= half.x && MathF.Abs( local.y ) <= half.y && MathF.Abs( local.z ) <= half.z )
				depth = MathF.Max( depth, (half.z - local.z) * MathF.Abs( box.WorldScale.z ) );
		}
		return depth > 0f || WaterBody.Find( scene, position ) != null;
	}
	public override float Evaluate( float dt )
	{
		_next -= dt;
		if ( _next > 0f ) return _submerged;
		_next = 0.125f;
		float depth;
		_submerged = Sample( Scene, WorldPosition, out depth ) ? 1f : 0f;
		Send( _depth, depth );
		return _submerged;
	}
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_next = _submerged = 0f;
		Send( _depth, 0f );
	}
	protected override void DefinePorts( SWPorts p ) { base.DefinePorts(p); p.Output("Depth",_depth); }
}

[Icon( "ac_unit" ), Title( "Wire Freezer" )]
public sealed class SWFreezer : SWDevice
{
	[RequireComponent] public Rigidbody Body { get; set; }
	public SWDevice Entity { get; set; }
	List<SWRestriction> _locks = new List<SWRestriction>();
	List<SWRestriction> _ghosts = new List<SWRestriction>();
	bool _on;
	float _disable;
	public bool Freezing => _on;
	public override string DeviceName => "Freezer";

	protected override void ReleaseOutputs()
	{
		Freeze( 0f );
		_disable = 0;
		Restrict( _ghosts, SWRestrictionKind.Collisions, false );
	}
	protected override void Step( float dt )
	{
		if ( _on ) Freeze( 1f );
		if ( _disable > 0f || _ghosts.Count != 0 ) Restrict( _ghosts, SWRestrictionKind.Collisions, _disable > 0f );
	}

	public void Freeze( float value )
	{
		_on = value > 0f;
		Restrict( _locks, SWRestrictionKind.Motion, _on );
	}

	void Restrict( List<SWRestriction> locks, SWRestrictionKind kind, bool enabled )
	{
		int count = 0;
		if ( enabled && DirectLinks != null && DirectLinks.Count != 0 )
		{
			foreach ( var obj in DirectLinks )
			{
				if ( !CanChange(obj) ) continue;
				if ( count == locks.Count ) locks.Add(null);
				locks[count] = SWRestriction.Update( locks[count], obj.GetComponentInParent<Rigidbody>(), kind );
				count++;
			}
		}
		else if ( enabled )
		{
			if ( locks.Count == 0 ) locks.Add(null);
			locks[0] = SWRestriction.Update( locks[0], Entity == null ? Body : ControlledBody(Entity), kind );
			count = 1;
		}
		while ( locks.Count > count )
		{
			int i = locks.Count-1;
			SWRestriction.Update( locks[i], null, kind );
			locks.RemoveAt(i);
		}
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Freeze" ) || p.Number("Activate") ) Freeze( p.Value );
		if ( p.Number( "Disable Collisions" ) ) _disable = p.Value;
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
	}
}

// A channel belongs to its active subscribers. The last departure releases
// the stored values, and no global table keeps references to unloaded scenes.
[Icon( "settings_input_antenna" ), Title( "Wire Radio" )]
public sealed class SWRadio : SWMemoryEndpoint
{
	[Property, ClientEditable] public int Channel { get; set; } = 1;
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	int _signals = 4;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 1, 32 )] public int Signals
	{
		get => _signals;
		set
		{
			if ( _signals == value || value < 1 || value > 32 ) return;
			var old = BeforePortEdit();
			_signals = value;
			if ( old == null ) return;
			CommitPorts( old );
			for ( int i = value; i < _received.Length; i++ )
			{
				_received[i] = 0;
				Send( _outputs[i], 0 );
			}
		}
	}
	[Property, ClientEditable] public bool Secure { get; set; }
	int _channel;
	public int Frequency => Wired( "Channel" ) ? _channel : Channel;
	protected override int Layout => Math.Clamp( Signals, 1, 32 );
	public override string DeviceName => "Radio";

	SWOutput[] _outputs = new SWOutput[32];
	float[] _received = new float[32];
	float[] _data;
	List<SWRadio> _subscribers;
	int _frequency;
	Connection _owner;
	bool _secure;
	void LoadChannel()
	{
		for ( int i = 0; i < _received.Length; i++ ) _received[i] = _data[i];
	}
	void Join()
	{
		var owner = Secure ? SpawnOwner() : null;
		bool sameScope = _secure == Secure && _owner == owner;
		if ( _subscribers != null && sameScope && _frequency == Frequency ) return;
		var previous = sameScope ? _data : null;
		if ( _subscribers != null ) _subscribers.Remove( this );
		_subscribers = null;
		_frequency = Frequency;
		_owner = owner;
		_secure = Secure;
		foreach ( var peer in Scene.GetAllComponents<SWRadio>() )
		{
			if ( peer == this || !peer.Active || peer._subscribers == null || peer._frequency != _frequency ||
				peer._secure != _secure || peer._owner != owner || (_secure && !SharesOwner( peer.GameObject )) ) continue;
			_data = peer._data;
			_subscribers = peer._subscribers;
			break;
		}
		if ( _subscribers == null )
		{
			_subscribers = new List<SWRadio>();
			_data = new float[32];
		}
		_subscribers.Add( this );
		Pins();
		if ( previous == null ) { LoadChannel(); return; }
		// Wiremod copies all lines when retuning within the same owner scope.
		for ( int i = 0; i < _data.Length; i++ ) _data[i] = previous[i];
		foreach ( var peer in _subscribers ) peer.LoadChannel();
	}
	public override float Read( float address )
	{
		if ( !Active || !(address >= 0f && address < Layout) ) return 0f;
		Join();
		return _data[(int)address];
	}
	public override bool WriteCell( float address, float value )
	{
		if ( !Active || !(address >= 0f && address < Layout) ) return false;
		Join();
		Broadcast( (int)address, value );
		return true;
	}
	void Broadcast( int line, float value )
	{
		_data[line] = SWMath.Clean( value );
		foreach ( var peer in _subscribers )
			if ( peer != this && line < peer.Layout ) peer._received[line] = _data[line];
	}
	protected override void Step( float dt )
	{
		Join();
		int lines = Layout;
		for ( int i = 0; i < lines; i++ ) Send( _outputs[i], _received[i] );
	}
	protected override void ReleaseOutputs()
	{
		if ( _subscribers != null ) _subscribers.Remove( this );
		_subscribers = null;
		_data = null;
		_owner = null;
		foreach ( var output in _outputs ) Send( output, 0f );
	}
	protected override void DefinePorts( SWPorts p )
	{
		if ( !p.Registering && p.Number( "Channel" ) ) { _channel = (int)p.Value; if ( Active ) Join(); return; }
		if ( !p.Registering )
		{
			// Retired lines no longer pass the public address bounds check.
			if ( p.Releasing && p.Index >= Layout && _subscribers != null ) Broadcast( p.Index, 0 );
			else if ( p.Changed ) WriteCell( p.Index, p.Value );
			return;
		}
		for ( int i = 0; i < Layout; i++ )
		{
			string id = (i + 1).ToString();
			p.Indexed( id, i );
			if ( _outputs[i] == null ) _outputs[i] = new SWOutput();
			p.Output( id, _outputs[i] );
		}
		p.Number( "Channel" );
		p.Reference( "Memory" );
	}
}

[Title( "Wire Wheel" ), Icon( "tire_repair" )]
public sealed class SWWheel : SWInteractive
{
	public override string DeviceName => "Wheel";
	[Property, Hide] public string Definition { get; set; } = "entities/wheel/basic.wdef";
	[Property, ClientEditable, Group( "Wire" ), Title( "Forward value" ), Range( -10, 10 )] public float ForwardValue { get; set; } = 1f;
	[Property, ClientEditable, Group( "Wire" ), Title( "Reverse value" ), Range( -10, 10 )] public float BackValue { get; set; } = -1f;
	[Property, ClientEditable, Group( "Wire" ), Title( "Stop value" ), Range( -10, 10 )] public float StopValue { get; set; }
	[Property, ClientEditable, Group( "Axle" ), Range( 10, 10000 ), Description( "3000 gives the selected Sandbox power." )] public float Torque { get; set; } = 3000f;
	[Property, ClientEditable, Group( "Axle" ), Range( 0, 50 ), Description( "Resistance when coasting. Zero lets the wheel spin freely." )] public float Friction { get; set; } = 1f;
	[Property, ClientEditable, Group( "Axle" ), Title( "No collision with support" )] public bool DisableCollision { get; set; } = true;
	[Property, ClientEditable, Group( "Axle" ), Title( "Force limit" ), Range( 0, 50000 ), Description( "Force needed to break the joint. Zero is unlimited." )] public float ForceLimit { get; set; }

	float _go, _brake, _modifier, _forward, _reverse, _left, _right;
	bool _hasGo, _stop, _driving, _steering;
	float _showDirection;
	bool _lastReversed;

	public string TipValues()
	{
		return "Torque: " + SWMath.Format(Torque) + "   Friction: " + SWMath.Format(Friction) +
			"\nSpeed: " + SWMath.Format(Out.Value) + "   Break: " + SWMath.Format(_stop ? 100f : _brake * 100f) +
			"%\nSpeedMod: " + SWMath.Format(_modifier) + "%";
	}

	public override void Touch( float x, float y, bool down )
	{
		if ( !down || Held || !Networking.IsHost ) return;
		var wheel = GetComponent<WheelEntity>();
		if ( !wheel.IsValid() ) return;
		wheel.Reversed = !wheel.Reversed;
		GameObject.Network.Refresh();
	}

	protected override void OnEnabled()
	{
		base.OnEnabled();
		_showDirection = 2f;
	}

	protected override void OnUpdate()
	{
		var wheel = GetComponent<WheelEntity>();
		if ( !wheel.IsValid() ) return;
		if ( _lastReversed != wheel.Reversed ) _showDirection = 2f;
		_lastReversed = wheel.Reversed;
		if ( _showDirection <= 0f ) return;
		_showDirection -= Time.Delta;
		wheel.DrawDirection();
	}

	public void ConfigureAxle()
	{
		var joint = GetComponentInChildren<WheelJoint>( true );
		if ( !joint.IsValid() ) return;
		joint.EnableCollision = !DisableCollision;
		joint.BreakForce = ForceLimit;
		Support = joint.Body;
	}

	public override float Evaluate( float dt )
	{
		var wheel = GetComponent<WheelEntity>();
		var joint = GetComponentInChildren<WheelJoint>();
		if ( !wheel.IsValid() || !joint.IsValid() ) return 0f;
		if ( Support != null && !Support.IsValid() )
		{
			GameObject.Destroy();
			return 0f;
		}
		if ( !joint.Body.IsValid() ) return 0f;
		if ( joint.EnableCollision == DisableCollision || joint.BreakForce != ForceLimit ) ConfigureAxle();

		// Sandbox reads the creator and driver before fixed update. Only take over
		// the axes being wired. A drive or brake signal also resets native steering.
		bool drive = _hasGo || _forward != 0f || _reverse != 0f || Wired( "Forward" ) || Wired( "Reverse" );
		bool steer = _left != 0f || _right != 0f || Wired( "TurnLeft" ) || Wired( "TurnRight" );
		float command = _hasGo ? _go : SWMath.Limit( _forward - _reverse, -1f, 1f );
		float brake = _stop ? 1f : _brake;
		float scale = 1f + _modifier * 0.01f;
		if ( scale < 0f ) command = -command;
		if ( scale == 0f || brake > 0f ) command = 0f;
		bool control = drive || brake > 0f;
		if ( control || _driving )
		{
			float steering = joint.TargetSteeringAngle;
			if ( brake > 0f )
			{
				wheel.BrakeSignal( true );
				joint.MaxSpinTorque *= brake;
			}
			else if ( drive && command == 0f && Friction > 0f )
			{
				// WheelJoint has no hinge friction. Limit its zero-speed motor
				// to the requested rolling resistance while the wire is idle.
				wheel.BrakeSignal( true );
				joint.MaxSpinTorque = Friction;
			}
			else
			{
				wheel.ForwardSignal( drive ? command : 0f );
				if ( joint.EnableSpinMotor ) joint.MaxSpinTorque *= Torque / 3000f * MathF.Abs( scale );
			}
			if ( !steer ) joint.TargetSteeringAngle = steering;
		}
		if ( steer || _steering ) wheel.TurnRightSignal( steer ? _right - _left : 0f );
		_driving = control;
		_steering = steer;
		return drive ? (wheel.Reversed ? -command : command) : 0f;
	}

	protected override void ReleaseOutputs()
	{
		var wheel = GetComponent<WheelEntity>();
		if ( wheel.IsValid() && _driving ) wheel.ForwardSignal( 0f );
		if ( wheel.IsValid() && _steering ) wheel.TurnRightSignal( 0f );
		_driving = _steering = false;
		base.ReleaseOutputs();
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A: Go" ) )
		{
			_hasGo = !p.Releasing;
			if ( !_hasGo ) _go = 0f;
			else if ( p.Value == ForwardValue ) _go = 1f;
			else if ( p.Value == BackValue ) _go = -1f;
			else if ( p.Value == StopValue ) _go = 0f;
		}
		if ( p.Number( "B: Break" ) ) _brake = SWMath.Limit( p.Value * 0.01f, 0f, 1f );
		if ( p.Number( "C: SpeedMod" ) ) _modifier = p.Value;
		if ( p.Number( "Forward" ) ) _forward = p.Value;
		if ( p.Number( "Reverse" ) ) _reverse = p.Value;
		if ( p.Number( "Brake" ) ) _stop = p.Value > 0f;
		if ( p.Number( "TurnLeft" ) ) _left = p.Value;
		if ( p.Number( "TurnRight" ) ) _right = p.Value;
		p.WheelSettings( GetComponent<WheelEntity>() );
	}
}

public sealed class SWHover : SWVectorSource
{
	public override string DeviceName => "Hoverball";
	[Property, ClientEditable] public float Speed { get; set; } = 1f;
	[Property, ClientEditable] public float Resistance { get; set; }
	[Property, ClientEditable, Range(0.1f,20)] public float Strength { get; set; } = 1f;
	[Property, ClientEditable] public bool StartOn { get; set; } = true;
	[Property, Hide] public float TargetZ { get; set; }
	[Property, Hide] public bool Initialized { get; set; }
	[Property, Hide] public bool Hovering { get; set; }
	SWOutput _error = new SWOutput(), _target = new SWOutput();
	float _velocity, _up, _down;
	public override Vector3 Calculate( float dt )
	{
		var body = GetComponent<Rigidbody>();
		if ( !Initialized )
		{
			if ( !Wired("ZTarget") && !Wired("TargetZ") ) TargetZ = WorldPosition.z;
			if ( !Wired("HoverMode") && !Wired("On") ) Hovering = StartOn;
			Initialized = true;
		}
		// Distance reports the sampled error before this tick advances the target.
		Send(_error,TargetZ - WorldPosition.z);
		if ( Hovering ) TargetZ += (_velocity+_up-_down)*Speed*75f*dt;
		var distance = TargetZ - WorldPosition.z;
		Send(_target,TargetZ);
		if ( !body.IsValid() || body.IsProxy ) return WorldPosition;
		if ( body.Gravity == Hovering ) body.Gravity = !Hovering;
		float mass = Hovering ? 150f*SWMath.Limit(Strength,0.1f,20) : 1f;
		if ( body.MassOverride != mass ) body.MassOverride = mass;
		if ( Hovering )
		{
			float drag = SWMath.Limit(Resistance,0,20);
			var v = body.Velocity;
			float lift = dt * (300f*distance*MathF.Abs(distance) - 600f*v.z*(drag+1));
			body.ApplyForce( new Vector3(-v.x*drag,-v.y*drag,SWMath.Limit(lift,-5000,5000))*body.Mass );
		}
		return WorldPosition;
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts(p);
		if ( p.Number("ZVelocity") ) _velocity = p.Value;
		if ( p.Number("HoverMode") || p.Number("On") ) Hovering = p.Value != 0;
		if ( p.Number("ZTarget") || p.Number("TargetZ") ) TargetZ = p.Value;
		if ( p.Number("Up") ) _up = p.Value;
		if ( p.Number("Down") ) _down = p.Value;
		if ( p.Number("Speed") ) Speed = p.Value;
		if ( p.Number("Resistance") ) Resistance = p.Value;
		if ( p.Pulse("Toggle") ) Hovering = !Hovering;
		p.Reference("Position",SWLink.Vector);
		p.Output("Distance",_error);
		p.Output("Error",_error);
		p.Output("TargetZ",_target);
	}
}
