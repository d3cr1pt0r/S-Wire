public class SWColor
{
	public static Color Make( float r, float g, float b, float a )
	{
		return new Color( SWMath.Limit( r / 255f, 0f, 1f ), SWMath.Limit( g / 255f, 0f, 1f ),
			SWMath.Limit( b / 255f, 0f, 1f ), SWMath.Limit( a / 255f, 0f, 1f ) );
	}
}

public enum SWBalloonShape { Basic, Heart, Star }

[Icon( "memory" ), Title( "Wire Balloon Deployer" )]
public sealed class SWBalloon : SWNumber
{
	public override string DeviceName => "Balloon Deployer";
	[Property, ClientEditable] public bool Weld { get; set; }
	[Property, ClientEditable] public bool Popable { get; set; } = true;
	float _lift;
	BalloonEntity _entity;
	SpringJoint _tether;
	[Property, ClientEditable] public float Length { get; set; } = 64f;
	[Property, ClientEditable] public float Force { get; set; } = 500f;
	[Property, ClientEditable] public SWBalloonShape Shape { get; set; }
	[Property, Hide] public float BalloonType
	{
		get => (int)Shape;
		set => Shape = (SWBalloonShape)(int)value;
	}
	public SWOutput Deployed { get; set; } = new SWOutput();

	[Property, Hide] public GameObject Balloon { get; set; }
	bool _request;
	float _wait;
	public override GameObject Marked => Balloon;
	public void Deploy() { _request = true; }
	public void Retract()
	{
		_request = false;
		if ( Balloon.IsValid() ) Balloon.Destroy();
		Balloon = null;
	}
	public override float Evaluate( float dt )
	{
		_wait -= dt;
		if ( _request && _wait <= 0f && !Balloon.IsValid() )
		{
			_wait = 0.6f;
			string type = "basic";
			if ( Shape == SWBalloonShape.Heart ) type = "heart";
			if ( Shape == SWBalloonShape.Star ) type = "star";
			float length = SWMath.Limit( Length, 20f, 1024f );
			_request = false;
			string path = "entities/balloon/" + type + ".prefab";
			var pos = WorldPosition + WorldRotation.Up * length;
			var spawn = SWSpawn.Begin( Scene, SpawnOwner(), path, new Transform( pos, Rotation.Identity ) );
			if ( spawn == null ) return 0f;
			Balloon = Sandbox.GameObject.Clone( path );
			if ( !Balloon.IsValid() ) return 0f;
			Balloon.WorldPosition = pos;
			_entity = Balloon.GetComponent<BalloonEntity>();
			_lift = _entity.LiftReferenceMass;
			if ( Weld )
			{
				var joint = Balloon.AddComponent<FixedJoint>();
				joint.Body = GameObject;
				joint.EnableCollision = false;
			}
			else
			{
				_tether = Balloon.AddComponent<SpringJoint>();
				_tether.Body = GameObject;
				_tether.MinLength = 0f;
				_tether.MaxLength = length;
				_tether.Frequency = 0f;
				var line = Balloon.AddComponent<LineRenderer>();
				line.Points = new List<GameObject>();
				line.Points.Add( Balloon );
				line.Points.Add( GameObject );
				line.Width = 0.3f;
				line.Color = Color.White;
			}
			Balloon.Tags.Add( "removable" );
			if ( !spawn.Publish( Balloon ) ) { Balloon = null; return 0f; }
		}
		_request = false;
		if ( Balloon.IsValid() )
		{
			if ( !_entity.IsValid() )
			{
				_entity = Balloon.GetComponent<BalloonEntity>( true );
				_tether = Balloon.GetComponent<SpringJoint>();
				if ( _entity.IsValid() ) _lift = _entity.LiftReferenceMass;
			}
			if ( _tether.IsValid() ) _tether.MaxLength = SWMath.Limit( Length, 20f, 1024f );
			if ( _entity.IsValid() )
			{
				_entity.LiftReferenceMass = _lift * SWMath.Limit( Force / 500f, -10f, 10f );
				if ( _entity.Enabled != Popable ) _entity.Enabled = Popable;
				// The native component owns both popping and lift. Maintain the
				// same mass scaling when its damage handler is disabled.
				if ( !Popable )
				{
					var body = Balloon.GetComponent<Rigidbody>();
					var physics = Balloon.GetComponent<PhysicalProperties>();
					if ( body.IsValid() && !body.IsProxy && body.Mass > 0f && physics.IsValid() )
						body.GravityScale = physics.GravityScale * _entity.LiftReferenceMass / body.Mass;
				}
			}
		}
		float deployed = Balloon.IsValid() ? 1f : 0f;
		Send( Deployed, deployed );
		return deployed;
	}
	protected override void ReleaseOutputs()
	{
		Retract();
		Send( Deployed, 0f );
		base.ReleaseOutputs();
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Length" ) ) Length = p.Value;
		if ( p.Number( "Force" ) ) Force = p.Value;
		if ( p.Number( "Weld?" ) ) Weld = p.Value > 0f;
		if ( p.Number( "Popable?" ) ) Popable = p.Value > 0f;
		if ( p.Number( "BalloonType" ) ) BalloonType = p.Value;
		if ( p.Pulse( "Deploy" ) ) Deploy();
		if ( p.Pulse( "Retract" ) ) Retract();
		p.Output( "Deployed", Deployed );
		p.Reference( "BalloonEntity", SWLink.Entity );
	}
}

[Icon( "memory" ), Title( "Wire Prop Spawner" )]
public sealed class SWSpawner : SWNumber
{
	public override string DeviceName => "Prop Spawner";
	[Property, ClientEditable] public int Limit { get; set; } = 4;
	[Property, ClientEditable] public float Cooldown { get; set; } = 0.2f;
	[Property, ClientEditable] public float Distance { get; set; } = 64f;
	[Property, ClientEditable] public bool SpawnFrozen { get; set; }
	[Property, ClientEditable] public float UndoDelay { get; set; }
	[Property, ClientEditable] public float SpawnDelay { get; set; }
	public SWDevice UndoEntity;
	float _delay;
	public SWDevice Template { get; set; }

	List<GameObject> _copies = new List<GameObject>();
	float _wait;
	bool _spawn;
	public override GameObject Marked => _copies.Count > 0 ? _copies[0] : null;
	public override List<GameObject> Entities => _copies;
	GameObject _lastUndo;
	List<float> _expiry = new List<float>();
	[Property, ClientEditable] public bool SpawnEffect { get; set; }
	float _effect;
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void SpawnFlash( Vector3 at )
	{
		Sandbox.GameObject.Clone("entities/particles/fx_sparks.prefab",new Transform(at,Rotation.Identity));
	}
	public void Spawn()
	{
		if ( _spawn ) return;
		_delay = SWMath.Limit( SpawnDelay, 0f, 3600f );
		_spawn = true;
	}
	void RemoveCopy( int index )
	{
		if ( index < 0 || index >= _copies.Count ) return;
		var obj = _copies[index];
		_copies.RemoveAt( index );
		_expiry.RemoveAt( index );
		if ( obj.IsValid() ) obj.Destroy();
	}
	public void UndoSpecific( GameObject obj )
	{
		if ( obj.IsValid() ) RemoveCopy( _copies.IndexOf( obj ) );
	}
	public void Undo()
	{
		RemoveCopy( _copies.Count - 1 );
	}
	public override float Evaluate( float dt )
	{
		var selected = Resolve( UndoEntity );
		if ( selected != _lastUndo )
		{
			_lastUndo = selected;
			UndoSpecific( selected );
		}
		for ( int i = _copies.Count - 1; i >= 0; i-- )
		{
			if ( !_copies[i].IsValid() || (_expiry[i] > 0f && (_expiry[i] -= dt) <= 0f) ) RemoveCopy( i );
		}
		_wait -= dt;
		if ( !_spawn || (_delay -= dt) > 0f ) return _copies.Count;
		_spawn = false;
		if ( _wait > 0f || _copies.Count >= Math.Clamp( Limit, 1, 16 ) ) return _copies.Count;
		var body = ControlledBody( Template );
		var source = body.IsValid() ? body.GetComponent<Prop>() : null;
		if ( !source.IsValid() || source.Model == null ) return _copies.Count;
		var obj = new GameObject( false, "Wire copy" );
		obj.WorldTransform = new Transform( WorldPosition + WorldRotation.Up * SWMath.Limit( Distance, 8f, 512f ), body.WorldRotation );
		var prop = obj.AddComponent<Prop>();
		prop.Model = source.Model;
		prop.Tint = source.Tint;
		if ( source.Model.Physics == null || source.Model.Physics.Parts.Count == 0 )
		{
			var box = obj.AddComponent<BoxCollider>();
			box.Center = source.Model.Bounds.Center;
			box.Scale = source.Model.Bounds.Size;
			obj.AddComponent<Rigidbody>();
		}
		_wait = SWMath.Limit( Cooldown, SWLimits.Get("spawner_ms") / 1000f, 60f );
		obj.Tags.Add( "removable" );
		if ( SWSpawn.PublishGenerated( obj, SpawnOwner(), source.Model.ResourcePath ) )
		{
			var copy = obj.GetComponent<Rigidbody>();
			if ( SpawnFrozen && copy.IsValid() ) copy.MotionEnabled = false;
			if ( Wired("SpawnEffect") ? _effect > 0 : SpawnEffect ) SpawnFlash(obj.WorldPosition);
			_copies.Insert( 0, obj );
			_expiry.Insert( 0, SWMath.Limit( UndoDelay, 0f, 86400f ) );
		}
		return _copies.Count;
	}
	protected override void ReleaseOutputs()
	{
		_spawn = false;
		while ( _copies.Count > 0 ) Undo();
		base.ReleaseOutputs();
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number("SpawnEffect") ) _effect = p.Value;
		if ( p.Pulse( "Spawn" ) ) Spawn();
		if ( p.Pulse( "Undo" ) ) Undo();
		if ( p.Link( "UndoEnt", SWLink.Entity ) ) UndoEntity = p.Source as SWDevice;
		if ( p.Pulse( "UndoSelected" ) ) UndoSpecific( Resolve( UndoEntity ) );
		if ( p.Link( "Template", SWLink.Entity ) ) Template = p.Source as SWDevice;
		p.Reference( "LastSpawned", SWLink.Entity );
		p.Reference( "Props", SWLink.EntityList );
	}
}

[Icon( "memory" ), Title( "Wire Colorer" )]
public sealed class SWColorer : SWNumber
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	protected override bool LaserEnabled => ShowLaser;
	protected override float AimRange => Length;

	public override string DeviceName => "Colorer";
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	bool _outputColour;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Colour" )] public bool OutputColour
	{
		get => _outputColour;
		set
		{
			if ( _outputColour == value ) return;
			var old = BeforePortEdit();
			_outputColour = value;
			_next = 0;
			if ( old != null ) OutputsChanged( old );
		}
	}
	protected override int Layout => OutputColour ? 1 : 0;
	public float Fire { get; set; }
	public float Red { get; set; } = 255f;
	public float Green { get; set; } = 255f;
	public float Blue { get; set; } = 255f;
	public float Alpha { get; set; } = 255f;
	[Property, ClientEditable] public float Length { get; set; } = 2000f;
	public SWVectorSource RGB { get; set; }
	public SWOutput R { get; set; } = new SWOutput();
	public SWOutput G { get; set; } = new SWOutput();
	public SWOutput B { get; set; } = new SWOutput();
	public SWOutput A { get; set; } = new SWOutput();

	float _next;
	float _found;
	float _lastFire;
	public override float Evaluate( float dt )
	{
		bool paint = Fire != 0 && Fire != _lastFire;
		_lastFire = Fire;
		_next -= dt;
		if ( _next > 0f && !paint ) return _found;
		_next = 0.1f;
		var item = TraceUp( Length ).GameObject;
		var model = item.IsValid() ? item.GetComponentInChildren<ModelRenderer>() : null;
		if ( model.IsValid() && paint && CanChange( model.GameObject ) )
		{
			var v = RGB.IsValid() ? SWVectorSource.Read( RGB ) : new Vector3( Red, Green, Blue );
			var color = SWColor.Make( v.x, v.y, v.z, Alpha );
			if ( model.Tint != color )
			{
				model.Tint = color;
				var prop = model.GetComponentInParent<Prop>();
				if ( prop.IsValid() ) prop.Tint = color;
				model.GameObject.Network.Refresh();
			}
		}
		var c = !OutputColour ? Color.Transparent : model.IsValid() ? model.Tint : Color.White;
		Send( R, c.r * 255f ); Send( G, c.g * 255f ); Send( B, c.b * 255f ); Send( A, c.a * 255f );
		_found = model.IsValid() ? 1f : 0f;
		return _found;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( R, 0f );
		Send( G, 0f );
		Send( B, 0f );
		Send( A, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		if ( !OutputColour ) base.DefinePorts( p );
		if ( p.Number( "Fire" ) ) Fire = p.Value;
		if ( p.Number( "R" ) ) Red = p.Value;
		if ( p.Number( "G" ) ) Green = p.Value;
		if ( p.Number( "B" ) ) Blue = p.Value;
		if ( p.Number( "A" ) ) Alpha = p.Value;
		if ( p.Number( "Length" ) ) Length = p.Value;
		if ( p.Link( "RGB", SWLink.Vector ) ) RGB = p.Source as SWVectorSource;
		if ( !OutputColour ) return;
		p.Output( "R", R );
		p.Output( "G", G );
		p.Output( "B", B );
		p.Output( "A", A );
	}
}

public enum SWSurface { Steel, Tiles, White, Glow, Restore }
[Icon( "memory" ), Title( "Wire Materializer" )]
public sealed class SWMaterial : SWNumber
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	protected override bool LaserEnabled => ShowLaser;
	protected override float AimRange => Length;

	public override string DeviceName => "Materializer";
	[Property, ClientEditable] public SWSurface Surface { get; set; }
	[Property, ClientEditable] public float Length { get; set; } = 2048f;
	public SWTextSource Requested { get; set; }

	bool _paint;
	public void Paint() { _paint = true; }
	public override float Evaluate( float dt )
	{
		if ( !_paint ) return 0f;
		_paint = false;
		var obj = TraceUp( Length ).GameObject;
		if ( !CanChange( obj ) ) return 0f;
		var model = obj.GetComponentInChildren<ModelRenderer>();
		if ( !model.IsValid() ) return 0f;
		var choice = Requested.IsValid() ? Requested.Text.ToLower() : Surface.ToString().ToLower();
		if ( choice == "restore" ) model.MaterialOverride = null;
		else if ( choice == "white" ) model.MaterialOverride = Material.Load( "materials/dev/primary_white.vmat" );
		else if ( choice == "glow" ) model.MaterialOverride = Material.Load( "materials/dev/primary_white_emissive.vmat" );
		else if ( choice == "steel" ) model.MaterialOverride = Material.Load( "materials/construction/steel/steel.vmat" );
		else if ( choice == "tiles" ) model.MaterialOverride = Material.Load( "materials/construction/tiles/generic_tiles.vmat" );
		else return 0f;
		obj.Network.Refresh();
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Length" ) ) Length = p.Value;
		if ( p.Pulse( "Paint" ) ) Paint();
		if ( p.Link( "Material", SWLink.Text ) ) Requested = p.Source as SWTextSource;
	}
}

[Icon( "memory" ), Title( "Wire Painter" )]
public sealed class SWPainter : SWNumber
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	protected override bool LaserEnabled => ShowLaser;
	protected override float AimRange => Length;

	public override string DeviceName => "Painter";
	[Property, ClientEditable] public Color Ink { get; set; } = Color.White;
	[Property, ClientEditable] public float Size { get; set; } = 4f;
	[Property, ClientEditable] public float Length { get; set; } = 2048f;
	public SWTextSource Decal { get; set; }

	List<GameObject> _marks = new List<GameObject>();
	bool _paint;
	public void Paint() { _paint = true; }
	public void Clear()
	{
		foreach ( var item in _marks ) if ( item.IsValid() ) item.Destroy();
		_marks.Clear();
	}
	public override float Evaluate( float dt )
	{
		if ( !_paint ) return _marks.Count;
		_paint = false;
		var hit = TraceUp( Length );
		if ( !hit.GameObject.IsValid() || (!ToolMode.IsWorldObject( hit.GameObject ) && !CanChange( hit.GameObject )) ) return _marks.Count;
		var obj = new GameObject( false, "Wire stamp" );
		obj.WorldPosition = hit.EndPosition + hit.Normal * 0.08f;
		obj.WorldRotation = Rotation.LookAt( hit.Normal );
		obj.WorldScale = new Vector3( 0.002f, 1f, 1f ) * (SWMath.Limit( Size, 0.5f, 32f ) / 50f);
		if ( !ToolMode.IsWorldObject( hit.GameObject ) ) obj.SetParent( hit.GameObject, true );
		var renderer = obj.AddComponent<ModelRenderer>();
		renderer.Model = Model.Load( "models/dev/box.vmdl" );
		renderer.MaterialOverride = Material.Load( "materials/dev/primary_white.vmat" );
		renderer.Tint = Ink;
		if ( Decal.IsValid() )
		{
			var label = obj.AddComponent<TextRenderer>();
			label.Text = SWText.Clip( Decal.Text, 10 );
			label.Scale = 0.08f;
		}
		obj.Tags.Add( "removable" );
		if ( !SWSpawn.PublishGenerated( obj, SpawnOwner(), "models/dev/box.vmdl" ) ) return _marks.Count;
		if ( _marks.Count >= 32 )
		{
			if ( _marks[0].IsValid() ) _marks[0].Destroy();
			_marks.RemoveAt( 0 );
		}
		_marks.Add( obj );
		return _marks.Count;
	}
	protected override void ReleaseOutputs() { Clear(); base.ReleaseOutputs(); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Length" ) ) Length = p.Value;
		if ( p.Pulse( "Paint" ) ) Paint();
		if ( p.Pulse( "Clear" ) ) Clear();
		if ( p.Link( "Decal", SWLink.Text ) ) Decal = p.Source as SWTextSource;
	}
}

[Icon( "memory" ), Title( "Wire Trail" )]
public sealed class SWTrail : SWNumber
{
	public override string DeviceName => "Trail";
	[Property, ClientEditable] public bool OnByDefault { get; set; }
	[Property, ClientEditable] public Color Colour { get; set; } = new Color(0.25f,0.78f,1f);
	public float Set { get; set; }
	[Property, ClientEditable] public float Length { get; set; } = 1f;
	[Property, ClientEditable] public float StartSize { get; set; } = 4f;
	[Property, ClientEditable] public float EndSize { get; set; }
	public float R { get; set; } = 64f;
	public float G { get; set; } = 200f;
	public float B { get; set; } = 255f;
	public float A { get; set; } = 255f;

	[Sync( SyncFlags.FromHost )] public Color Ink { get; set; }
	[Sync( SyncFlags.FromHost )] public Vector3 Shape { get; set; }
	TrailRenderer _trail;
	Vector3 _previous;
	Color _last;
	public override float Evaluate( float dt )
	{
		bool active = Set > 0f || (!Wired("Set") && OnByDefault);
		Shape = active ? new Vector3( SWMath.Limit( StartSize, 0f, 64f ), SWMath.Limit( EndSize, 0f, 64f ), SWMath.Limit( Length, 0.02f, 10f ) ) : Vector3.Zero;
		Ink = SWColor.Make( Wired("R") ? R : Colour.r*255, Wired("G") ? G : Colour.g*255, Wired("B") ? B : Colour.b*255, Wired("A") ? A : Colour.a*255 );
		return active ? 1f : 0f;
	}
	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( Shape == _previous && Ink == _last ) return;
		_previous = Shape; _last = Ink;
		if ( !_trail.IsValid() && Shape.z > 0f )
		{
			var obj = new GameObject( true, "Wire trail" );
			obj.NetworkMode = NetworkMode.Never;
			obj.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			obj.SetParent( GameObject, false );
			_trail = obj.AddComponent<TrailRenderer>();
		}
		if ( !_trail.IsValid() ) return;
		_trail.Emitting = Shape.z > 0f;
		if ( !_trail.Emitting ) return;
		_trail.LifeTime = Shape.z;
		_trail.Width = new Curve( new Curve.Frame( 0f, Shape.x ), new Curve.Frame( 1f, Shape.y ) );
		_trail.Color = new Gradient( new Gradient.ColorFrame( 0f, Ink ), new Gradient.ColorFrame( 1f, Ink.WithAlpha( 0f ) ) );
	}
	protected override void OnDisabled()
	{
		if ( _trail.IsValid() ) _trail.GameObject.Destroy();
		_previous = Vector3.Zero;
		base.OnDisabled();
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Set" ) ) Set = p.Value;
		if ( p.Number( "Length" ) ) Length = p.Value;
		if ( p.Number( "StartSize" ) ) StartSize = p.Value;
		if ( p.Number( "EndSize" ) ) EndSize = p.Value;
		if ( p.Number( "R" ) ) R = p.Value;
		if ( p.Number( "G" ) ) G = p.Value;
		if ( p.Number( "B" ) ) B = p.Value;
		if ( p.Number( "A" ) ) A = p.Value;
	}
}
