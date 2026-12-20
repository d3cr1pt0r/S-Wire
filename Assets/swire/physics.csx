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
		if ( Running ) Body.ApplyForceAt(WorldPosition, WorldRotation.Down * SWMath.Limit(Force*level*50f*_power,-1e9f,1e9f));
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
	public SWVectorSource Direction { get; set; }
	public SWDevice Entity { get; set; }
	[Property, Hide] public bool LocalAxes { get; set; } = true;
	[Property, Hide] public bool WorldZ { get; set; }
	[Property, ClientEditable, Title( "Direction space" )] public SWThrustSpace Axes
	{
		get => WorldZ ? SWThrustSpace.LocalXYWorldZ : LocalAxes ? SWThrustSpace.Local : SWThrustSpace.World;
		set { LocalAxes = value != SWThrustSpace.World; WorldZ = value == SWThrustSpace.LocalXYWorldZ; }
	}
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
		if ( Mul == 0f && !UseMagnitude ) return false;
		var body = Entity == null ? Body : ControlledBody( Entity );
		if ( !body.IsValid() || body.IsProxy ) return false;
		var axis = Direction == null ? new Vector3( X, Y, Z ) : SWVectorSource.Read( Direction );
		if ( Wired( "Pitch" ) || Wired( "Yaw" ) ) axis = Rotation.From( new Angles( Pitch, Yaw, 0f ) ).Forward;
		if ( axis.Length < 0.0001f || !float.IsFinite( axis.Length ) ) return false;
		var thrust = LocalAxes || WorldZ ? WorldRotation * -axis : -axis;
		if ( WorldZ ) thrust.z = -axis.z;
		float mul = UseMagnitude ? thrust.Length : Mul;
		if ( !Bidirectional && mul < 0 || !UseMagnitude && MathF.Abs(mul) <= MathF.Max(0.01f,ForceMin) || thrust.Length < 0.0001f ) return false;
		var max = MathF.Abs(ForceMax);
		float strength = SWMath.Limit(Force*mul,-max,max)*50f;
		body.ApplyForceAt( WorldPosition, thrust.Normal * strength );
		return true;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Vector", SWLink.Vector ) || p.Link( "Direction", SWLink.Vector ) ) Direction = p.Source as SWVectorSource;
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
		if ( p.Number( "X" ) ) X = p.Value;
		if ( p.Number( "Y" ) ) Y = p.Value;
		if ( p.Number( "Z" ) ) Z = p.Value;
		if ( p.Number( "Mul" ) ) Mul = p.Value;
		if ( p.Number( "Pitch" ) ) Pitch = p.Value;
		if ( p.Number( "Yaw" ) ) Yaw = p.Value;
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
		float next = SWMath.Limit( SWMath.Clean( Mass > 0f ? Mass : DefaultMass ), 0.1f, 10000f );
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
		if ( p.Number( "Mass" ) ) Mass = p.Value;
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
	}
}

[Icon( "water" ), Title( "Wire Water Sensor" )]
public sealed class SWWater : SWNumber
{
	public override string DeviceName => "Water";
	SWOutput _depth = new SWOutput();
	public override float Evaluate( float dt )
	{
		float depth = 0f;
		foreach ( var water in Scene.GetAllComponents<WaterVolume>() )
		{
			var box = water.GetComponent<BoxCollider>();
			if ( !box.IsValid() || !box.Active ) continue;
			var local = box.WorldTransform.PointToLocal(WorldPosition) - box.Center;
			var half = box.Scale*0.5f;
			if ( MathF.Abs(local.x)<=half.x && MathF.Abs(local.y)<=half.y && MathF.Abs(local.z)<=half.z )
				depth = MathF.Max(depth,(half.z-local.z)*box.WorldScale.z);
		}
		Send(_depth,depth);
		return depth > 0 || WaterBody.Find(Scene,WorldPosition) != null ? 1f : 0f;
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

// Radios default to private channels. Discovery is rate-limited per receiver.
// Only the host reads values, and no global scene or component references survive.
[Icon( "settings_input_antenna" ), Title( "Wire Radio" )]
public sealed class SWRadio : SWDevice
{
	[Property, ClientEditable] public int Channel { get; set; }
	[Property, ClientEditable] public bool Transmit { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public int Signals { get; set; } = 4;
	[Property, ClientEditable] public bool Secure { get; set; } = true;
	int _channel;
	int Frequency => Wired( "Channel" ) ? _channel : Channel;
	protected override int Layout => Math.Clamp( Signals, 1, 32 );
	float[] _values = new float[32];
	SWOutput[] _outputs = new SWOutput[32];
	public float InA { get => _values[0]; set => _values[0] = value; }
	public override string DeviceName => Transmit ? "Transmitter" : "Receiver";
	// The most recently changed sender wins independently for each line.
	long[] _changed = new long[32];
	long[] _selected = new long[32];
	float[] _received = new float[32];
	static readonly long[] Sequence = new long[1];
	List<SWRadio> _peers = new List<SWRadio>();
	float _searchIn;
	int _lastFrequency;
	bool _lastSecure;
	bool Compatible( SWRadio radio )
	{
		if ( !radio.IsValid() || radio==this || !radio.Active || Frequency!=radio.Frequency || Secure!=radio.Secure ) return false;
		return !Secure || SharesOwner(radio.GameObject);
	}
	protected override void Step( float dt )
	{
		if ( Transmit ) { if ( _peers.Count > 0 ) ReleaseOutputs(); return; }
		_searchIn -= dt;
		if ( _searchIn <= 0 || _lastFrequency!=Frequency || _lastSecure!=Secure )
		{
			_lastFrequency = Frequency;
			_lastSecure = Secure;
			_searchIn = 0.25f;
			_peers.Clear();
			foreach ( var other in Scene.GetAllComponents<SWRadio>() ) if ( Compatible(other) ) _peers.Add(other);
		}
		for ( int i=0; i<Layout; i++ ) { _selected[i] = -1; _received[i] = 0; }
		foreach ( var radio in _peers )
		{
			if ( !Compatible(radio) ) continue;
			int n = Math.Min(Layout,radio.Layout);
			for ( int i=0; i<n; i++ )
			{
				if ( radio._changed[i]==0 && radio._values[i]==0 ) continue;
				if ( radio._changed[i]<=_selected[i] ) continue;
				_received[i] = radio._values[i];
				_selected[i] = radio._changed[i];
			}
		}
		for ( int i=0; i<Layout; i++ ) if ( _outputs[i]!=null ) Send(_outputs[i],_received[i]);
	}
	protected override void ReleaseOutputs()
	{
		_peers.Clear();
		_searchIn = 0;
		foreach ( var output in _outputs ) Send(output,0f);
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Channel" ) ) { _channel = (int)p.Value; return; }
		if ( !p.Registering )
		{
			if ( p.Changed ) _changed[p.Index] = ++Sequence[0];
			_values[p.Index] = p.Value;
			return;
		}
		for ( int i = 0; i < Layout; i++ )
		{
			string id = i < 4 ? "ABCD".Substring( i, 1 ) : (i+1).ToString();
			p.Indexed( "In" + id, i );
			if ( i<4 ) p.Indexed(id,i);
			if ( _outputs[i] == null ) _outputs[i] = new SWOutput();
			p.Output( id, _outputs[i] );
		}
	}
}

public enum SWSpinAxis { X, Y, Z }

[Title( "Wire Wheel" ), Icon( "tire_repair" )]
public sealed class SWWheel : SWInteractive
{
	public override string DeviceName => "Wheel";
	[Property, ClientEditable, Range( 1, 10000 )] public float Torque { get; set; } = 3000f;
	[Property, ClientEditable] public float ForwardValue { get; set; } = 1f;
	[Property, ClientEditable] public float BackValue { get; set; } = -1f;
	[Property, ClientEditable] public float StopValue { get; set; }
	[Property, ClientEditable] public SWSpinAxis SpinAxis { get; set; } = SWSpinAxis.Y;
	[Property, Hide] public HingeJoint Axle { get; set; }
	[Property, Hide] public bool Reversed { get; set; }
	float _drive, _brake, _modifier, _forward, _back, _speed = 1f, _power = 1f;
	public Vector3 Axis => SpinAxis == SWSpinAxis.X ? WorldRotation.Forward : SpinAxis == SWSpinAxis.Z ? WorldRotation.Up : WorldRotation.Left;
	public override void Touch( float x, float y, bool down )
	{
		if ( down && !Held ) Reversed = !Reversed;
	}
	public void Mount( GameObject support )
	{
		if ( Axle.IsValid() ) Axle.Destroy();
		if ( !support.IsValid() ) return;
		var reference = MathF.Abs(Axis.z) > 0.99f ? Vector3.Forward : Vector3.Up;
		var frame = new Transform( WorldPosition, Rotation.LookAt(Vector3.Cross(reference,Axis).Normal,Axis) );
		Axle = GameObject.AddComponent<HingeJoint>(false);
		Axle.Attachment = Joint.AttachmentMode.LocalFrames;
		Axle.LocalFrame1 = Joint.GetBodyLocalFrame(GameObject,frame);
		Axle.LocalFrame2 = Joint.GetBodyLocalFrame(support,frame);
		Axle.Body = support;
		Axle.EnableCollision = false;
		Axle.Enabled = true;
	}
	public override float Evaluate( float dt )
	{
		var body = GetComponent<Rigidbody>();
		if ( !body.IsValid() || body.IsProxy ) return 0;
		if ( _brake > 0f ) body.AngularVelocity *= 1f - SWMath.Limit(_brake,0,100)*0.01f;
		float drive = Wired("A") ? _drive : _forward - _back;
		float torque = Torque * 100f * drive * (Reversed ? -1f : 1f) * (1f + _modifier * 0.01f) * _power * _speed;
		if ( torque != 0 ) body.ApplyTorque( Axis * SWMath.Limit(torque,-1e9f,1e9f) );
		return drive;
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts(p);
		if ( p.Number("A") )
		{
			if ( p.Value == ForwardValue ) _drive = 1f;
			else if ( p.Value == BackValue ) _drive = -1f;
			else if ( p.Value == StopValue ) _drive = 0f;
		}
		if ( p.Number("Break") ) _brake = p.Value;
		if ( p.Number("SpeedMod") ) _modifier = p.Value;
		if ( p.Number("Forward") ) _forward = p.Value;
		if ( p.Number("Reverse") ) _back = p.Value;
		if ( p.Number("Brake") ) _brake = p.Value > 0 ? 100f : 0f;
		if ( p.Number("Speed") ) _speed = SWMath.Limit(p.Value,0,1);
		if ( p.Number("Torque") ) _power = SWMath.Limit(p.Value,0,1);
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
