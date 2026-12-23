[Icon( "memory" ), Title( "Wire Entity Marker" )]
public sealed class SWMarker : SWVectorSource
{
	public override string DeviceName => "Entity Marker";
	public SWDevice Ranger { get; set; }
	public SWOutput Valid { get; set; } = new SWOutput();

	public override GameObject Marked => Ranger.IsValid() ? Ranger.TraceEntity : LinkedOrSupport;
	public override Vector3 Calculate( float dt )
	{
		var obj = Marked;
		Send( Valid, obj.IsValid() ? 1f : 0f );
		return obj.IsValid() ? obj.WorldPosition : Vector3.Zero;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Valid, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Ranger", SWLink.Ranger ) ) Ranger = p.Source as SWDevice;
		p.Output( "Valid", Valid );
		p.Reference( "Entity", SWLink.Entity );
		p.Reference( "Position" );
	}
}

[Icon( "memory" ), Title( "Wire Advanced Marker" )]
public sealed class SWMarkerList : SWVectorSource
{
	public override string DeviceName => "Advanced Marker";
	public float Index { get; set; } = 1f;
	public SWDevice Source { get; set; }
	public SWOutput Count { get; set; } = new SWOutput();

	[Property, Hide] public List<GameObject> Items { get; set; } = new List<GameObject>();
	public override List<GameObject> Entities => Items;
	public override GameObject EntityAt( int slot ) => slot > 0 && slot <= Items.Count ? Items[slot-1] : null;
	public override GameObject Marked => Index >= 1 && Index < Items.Count + 1 ? Items[(int)Index - 1] : null;
	public void Add()
	{
		var obj = Resolve( Source );
		if ( obj.IsValid() && !Items.Contains( obj ) && Items.Count < 128 ) Items.Add( obj );
	}
	public void Remove() { if ( Marked.IsValid() ) Items.Remove( Marked ); }
	public void Clear() { Items.Clear(); }
	public override Vector3 Calculate( float dt )
	{
		for ( int i = Items.Count - 1; i >= 0; i-- ) if ( !Items[i].IsValid() ) Items.RemoveAt( i );
		Send( Count, Items.Count );
		return Marked.IsValid() ? Marked.WorldPosition : Vector3.Zero;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Count, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Index" ) ) Index = p.Value;
		if ( p.Number( "Add Entity" ) && p.Changed && p.Value != 0f ) Add();
		if ( p.Number( "Remove Entity" ) && p.Changed && p.Value != 0f ) Items.Remove( Resolve( Source ) );
		if ( p.Number( "Clear Entities" ) && p.Changed ) Clear();
		if ( p.Link( "Entity", SWLink.Entity ) ) Source = p.Source as SWDevice;
		p.Output( "Nr", Count );
		p.Reference( "Entities", SWLink.EntityList );
		if ( p.Registering )
			for ( int i = 1; i <= 10; i++ ) p.Reference( "Entity" + i, SWLink.Entity, i );
		p.Reference( "Entity", SWLink.Entity );
		p.Reference( "Position" );
	}
}

[Icon( "memory" ), Title( "Wire Target Finder" )]
public sealed class SWFinder : SWDevice
{
	public override string DeviceName => "Target Finder";

	[Property, ClientEditable, Range( 1, 10000 ), Title( "Minimum range" )] public float MinRange { get; set; } = 1f;
	[Property, ClientEditable, Range( 1, 10000 ), Title( "Maximum range" )] public float Radius { get; set; } = 1000f;
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	int _maxTargets = 1;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 1, 10 )] public int MaxTargets
	{
		get => _maxTargets;
		set
		{
			if ( value < 1 || value > 10 ) return;
			if ( Networking.IsHost ) value = Math.Min( value, SWLimits.Get( "finder_targets" ) );
			if ( _maxTargets == value ) return;
			var old = BeforePortEdit();
			_maxTargets = value;
			if ( old == null ) return;
			CommitPorts( old );
			ResetSelection();
		}
	}
	[Property, ClientEditable, Range( 0, 30 ), Title( "Max bogeys" ), Description( "Closest unselected contacts per scan. At least one per target slot, even at zero." )] public int MaxBogeys { get; set; } = 1;
	[Property, ClientEditable] public bool Players { get; set; }
	[Property, ClientEditable] public bool NPCs { get; set; } = true;
	[Property, ClientEditable, Title( "RPG rockets" )] public bool Rockets { get; set; }
	[Property, ClientEditable] public bool Props { get; set; }
	[Property, ClientEditable] public bool Vehicles { get; set; }
	[Property, ClientEditable] public bool Locators { get; set; }
	[Property, ClientEditable] public bool Hoverballs { get; set; }
	[Property, ClientEditable] public bool Thrusters { get; set; }
	[Property, ClientEditable] public bool IgnoreOwner { get; set; }
	[Property, ClientEditable] public bool IgnoreOwned { get; set; }
	[Property, ClientEditable, Description( "Enter player names separated by commas or spaces." )] public string PlayerNames { get; set; } = "";
	[Property, ClientEditable, Title( "Steam IDs" ), Description( "Enter Steam IDs or SteamID64 numbers separated by commas or spaces." )] public string SteamIds { get; set; } = "";
	[Property, ClientEditable, Description( "Enter NPC classes separated by commas or spaces." )] public string NpcNames { get; set; } = "";
	[Property, ClientEditable, Sandbox.UI.ResourceSelect( Extension = "vmdl", Popup = true ), Title( "Prop model filter" ), Description( "Clear to match all prop models." )] public string PropModels { get; set; } = "";
	[Property, ClientEditable] public bool CaseSensitive { get; set; }
	[Property, ClientEditable] public bool CheckPlayerColor { get; set; }
	[Property, ClientEditable] public Color PlayerColor { get; set; } = Color.White;
	[Property, ClientEditable] public bool TargetPlayerColor { get; set; }
	[Property, ClientEditable] public bool PaintTarget { get; set; } = true;
	[Property, ClientEditable, Title( "Entity classes" ), Description( "Reload on an object to sample its class. Separate multiple classes with spaces or commas." )] public string EntityClasses { get; set; } = "";
	[Property, ClientEditable, Title( "Check prop protection buddy list" ), Description( "Inactive without a prop protection buddy list. Sandbox has no CPPI buddy list." )] public bool CheckBuddyList { get; set; }
	[Property, ClientEditable, Title( "Target only buddies" ), EnabledIf( "CheckBuddyList", true )] public bool OnBuddyList { get; set; }

	[Sync( SyncFlags.FromHost )] public float Hold { get; set; }
	[Sync( SyncFlags.FromHost )] public bool Acquired { get; private set; }
	public SWDevice IgnoreList { get; set; }
	int Channels => MaxTargets;
	protected override int Layout => Channels;
	public override GameObject Marked => EntityAt( 1 );
	public override GameObject EntityAt( int slot ) => slot >= 1 && slot <= Channels && _selected[slot-1].IsValid() ? _selected[slot-1] : null;

	GameObject[] _selected = new GameObject[10];
	SWOutput[] _valid = new SWOutput[10];
	bool[] _held = new bool[10];
	bool[] _holdInput = new bool[10];
	int[] _cursor = new int[10];
	bool[] _inRange = new bool[10];
	List<GameObject> _bogeys = new List<GameObject>();
	List<GameObject> _found = new List<GameObject>();
	List<float> _distances = new List<float>();
	HashSet<GameObject> _seen = new HashSet<GameObject>();
	float _scan;

	public static string EntityClass( GameObject obj )
	{
		if ( !obj.IsValid() || ToolMode.IsWorldObject( obj ) ) return "";
		if ( obj.GetComponent<Player>().IsValid() ) return "player";
		var device = obj.GetComponent<SWDevice>();
		if ( device is SWVectorThruster ) return "gmod_wire_vectorthruster";
		if ( device.IsValid() ) return "gmod_wire_" + device.DeviceName.ToLower().Replace( " ", "_" );
		if ( obj.GetComponent<RpgProjectile>().IsValid() ) return "rpg_missile";
		if ( obj.GetComponent<HoverballEntity>().IsValid() ) return "gmod_hoverball";
		if ( obj.GetComponent<ThrusterEntity>().IsValid() ) return "gmod_thruster";
		if ( obj.GetComponent<Prop>().IsValid() && !obj.GetComponent<BaseNpc>().IsValid() &&
			!obj.GetComponent<BaseChair>().IsValid() && !obj.GetComponent<FourWheelVehicle>().IsValid() ) return "prop_physics";
		var path = obj.PrefabInstanceSource;
		if ( !string.IsNullOrEmpty( path ) )
			return path.Substring( path.LastIndexOf( "/" ) + 1 ).Replace( ".prefab", "" ).Replace( " ", "_" ).ToLower();
		if ( obj.GetComponent<BaseNpc>().IsValid() ) return "npc";
		if ( obj.GetComponent<BaseChair>().IsValid() ) return "seat";
		if ( obj.GetComponent<FourWheelVehicle>().IsValid() ) return "vehicle";
		return obj.GetComponent<Rigidbody>().IsValid() ? "prop_physics" : "";
	}

	static bool Matches( string value, string filter, bool sensitive = false )
	{
		if ( string.IsNullOrEmpty( filter ) ) return true;
		if ( string.IsNullOrEmpty( value ) ) return false;
		if ( !sensitive ) { value = value.ToLower(); filter = filter.ToLower(); }
		foreach ( var token in filter.Replace( ',', ' ' ).Split( ' ' ) )
			if ( value == token ) return true;
		return false;
	}

	public static string SteamId( ulong id )
	{
		ulong account = id % 4294967296UL;
		return "STEAM_0:" + (account % 2) + ":" + (account / 2);
	}

	bool PlayerMatches( GameObject obj, Player player )
	{
		var user = player.Network.Owner;
		var owner = GetComponentInParent<Ownable>();
		if ( IgnoreOwner && owner.IsValid() && user != null && owner.Owner == user ) return false;
		if ( !Matches( user == null ? obj.Name : user.DisplayName, PlayerNames, CaseSensitive ) ) return false;
		if ( !string.IsNullOrWhiteSpace( SteamIds ) && (user == null ||
			!Matches( user.SteamId.ToString(), SteamIds, CaseSensitive ) && !Matches( SteamId( (ulong)user.SteamId ), SteamIds, CaseSensitive )) ) return false;
		// Wiremod bypasses both buddy options when CPPI is unavailable.
		if ( !CheckPlayerColor ) return true;
		var renderer = obj.GetComponentInChildren<SkinnedModelRenderer>();
		return renderer.IsValid() && (renderer.Tint == PlayerColor) == TargetPlayerColor;
	}

	bool Eligible( GameObject obj )
	{
		var player = obj.GetComponent<Player>();
		if ( !player.IsValid() && IgnoreOwned && obj.GetComponentInParent<Ownable>().IsValid() && SharesOwner( obj ) ) return false;
		if ( !string.IsNullOrEmpty( EntityClasses ) && Matches( EntityClass( obj ), EntityClasses ) ) return true;
		if ( player.IsValid() ) return Players && PlayerMatches( obj, player );
		if ( obj.GetComponent<BaseNpc>().IsValid() ) return NPCs && Matches( EntityClass( obj ), NpcNames );
		if ( obj.GetComponent<FourWheelVehicle>().IsValid() || obj.GetComponent<BaseChair>().IsValid() ) return Vehicles;
		if ( obj.GetComponent<SWLocator>().IsValid() ) return Locators;
		if ( obj.GetComponent<RpgProjectile>().IsValid() ) return Rockets;
		if ( obj.GetComponent<HoverballEntity>().IsValid() || obj.GetComponent<SWHover>().IsValid() ) return Hoverballs;
		if ( obj.GetComponent<ThrusterEntity>().IsValid() || obj.GetComponent<SWThrust>().IsValid() ) return Thrusters;
		if ( !Props || EntityClass( obj ) != "prop_physics" ) return false;
		if ( string.IsNullOrEmpty( PropModels ) ) return true;
		var model = obj.GetComponentInChildren<ModelRenderer>();
		return model.IsValid() && model.Model != null && Matches( model.Model.ResourcePath, PropModels );
	}

	void Consider( GameObject obj, float radius, int limit )
	{
		if ( !obj.IsValid() || obj == GameObject || !_seen.Add( obj ) ) return;
		float distance = (obj.WorldPosition - WorldPosition).Length;
		if ( distance < Math.Max( 1f, MinRange ) || distance > radius ) return;
		if ( _found.Count == limit && distance >= _distances[limit-1] ) return;
		if ( !Eligible( obj ) ) return;
		int lo = 0;
		int hi = _found.Count;
		while ( lo < hi )
		{
			int mid = (lo + hi) / 2;
			if ( _distances[mid] <= distance ) lo = mid + 1;
			else hi = mid;
		}
		if ( _found.Count == limit )
		{
			_found.RemoveAt( limit - 1 );
			_distances.RemoveAt( limit - 1 );
		}
		_found.Insert( lo, obj );
		_distances.Insert( lo, distance );
	}

	void Find()
	{
		int channels = Channels;
		int capacity = Math.Min( Math.Max( MaxBogeys, channels ), SWLimits.Get( "finder_bogeys" ) );
		// At most one existing selection per channel can be skipped before filling Bogeys.
		int limit = capacity + channels;
		float radius = SWMath.Limit( Radius, 1f, 10000f );
		// Seed the deduplication set with ignored contacts before querying the scene.
		if ( IgnoreList.IsValid() && IgnoreList.Active )
		{
			if ( IgnoreList is SWArray array && array.ArrayValue != null )
			{
				foreach ( var item in array.ArrayValue.Items.Values )
					if ( item.Kind == "e" && item.Object.IsValid() ) _seen.Add( item.Object );
			}
			else if ( IgnoreList.Entities != null )
				foreach ( var item in IgnoreList.Entities ) _seen.Add( item );
		}
		bool classes = !string.IsNullOrEmpty( EntityClasses );
		if ( Players || classes ) foreach ( var player in Scene.GetAllComponents<Player>() ) Consider( player.GameObject, radius, limit );
		if ( Rockets || classes ) foreach ( var rocket in Scene.GetAllComponents<RpgProjectile>() ) Consider( rocket.GameObject, radius, limit );
		if ( NPCs || classes ) foreach ( var npc in Scene.GetAllComponents<BaseNpc>() ) Consider( npc.GameObject, radius, limit );
		var extent = Vector3.One * radius;
		foreach ( var item in Scene.FindInPhysics( new BBox( WorldPosition - extent, WorldPosition + extent ) ) )
			if ( item.IsValid() ) Consider( item.Root, radius, limit );

		_bogeys.Clear();
		for ( int i = 0; i < channels; i++ ) _inRange[i] = _held[i];
		for ( int rank = 0; rank < _found.Count && _bogeys.Count < capacity; rank++ )
		{
			var obj = _found[rank];
			bool taken = false;
			for ( int i = 0; i < channels; i++ )
			{
				if ( _selected[i] != obj ) continue;
				if ( _held[i] || rank < channels )
				{
					taken = true;
					_inRange[i] = true;
				}
				else Select( i, null );
				break;
			}
			if ( !taken ) _bogeys.Add( obj );
		}
		_seen.Clear();
		_found.Clear();
		_distances.Clear();
		for ( int i = 0; i < channels; i++ )
		{
			if ( _inRange[i] && _selected[i].IsValid() )
			{
				if ( (PaintTarget && CanChange( _selected[i] )) != Painted.ContainsKey( i ) ) Select( i, _selected[i] );
				continue;
			}
			var next = _bogeys.Count > 0 ? _bogeys[0] : null;
			if ( next != null ) _bogeys.RemoveAt( 0 );
			Select( i, next );
		}
	}

	void Cycle( int slot )
	{
		for ( int i = _bogeys.Count - 1; i >= 0; i-- )
			if ( !_bogeys[i].IsValid() ) _bogeys.RemoveAt( i );
		if ( _bogeys.Count == 0 ) return;
		int index = _cursor[slot] < _bogeys.Count ? _cursor[slot] : 0;
		if ( _selected[slot].IsValid() ) _bogeys.Add( _selected[slot] );
		var target = _bogeys[index];
		_bogeys.RemoveAt( index );
		_cursor[slot] = index + 1;
		_held[slot] = true;
		Select( slot, target );
	}

	// Housing renderers are local to each peer. Only the host chooses permitted targets.
	[Sync( SyncFlags.FromHost )] public NetDictionary<int,GameObject> Painted { get; set; } = new NetDictionary<int,GameObject>();
	ModelRenderer[] _painted = new ModelRenderer[10];
	Color[] _original = new Color[10];

	void UpdatePaint( int slot, GameObject obj )
	{
		var model = obj.IsValid() ? obj.GetComponentInChildren<ModelRenderer>() : null;
		var old = _painted[slot];
		if ( old == model ) return;
		if ( old.IsValid() && old.Tint == Color.Red ) old.Tint = _original[slot];
		_painted[slot] = model;
		if ( !model.IsValid() ) return;
		_original[slot] = model.Tint;
		model.Tint = Color.Red;
	}

	protected override void OnUpdate()
	{
		for ( int i = 0; i < 10; i++ )
		{
			if ( !Painted.ContainsKey( i ) )
			{
				if ( _painted[i].IsValid() ) UpdatePaint( i, null );
				continue;
			}
			var obj = Painted[i];
			if ( !_painted[i].IsValid() || !obj.IsValid() || _painted[i].GameObject.Root != obj.Root )
				UpdatePaint( i, obj );
		}
	}

	void Select( int slot, GameObject obj )
	{
		_selected[slot] = obj;
		if ( slot == 0 ) Acquired = obj.IsValid();
		if ( PaintTarget && obj.IsValid() && CanChange( obj ) )
		{
			if ( !Painted.ContainsKey( slot ) || Painted[slot] != obj ) Painted[slot] = obj;
		}
		else if ( Painted.ContainsKey( slot ) ) Painted.Remove( slot );
		UpdatePaint( slot, Painted.ContainsKey( slot ) ? obj : null );
		if ( _valid[slot] == null && obj.IsValid() ) _valid[slot] = new SWOutput();
		Send( _valid[slot], obj.IsValid() ? 1f : 0f );
	}

	public void ResetSelection()
	{
		_bogeys.Clear();
		for ( int i = 0; i < 10; i++ )
		{
			_cursor[i] = 0;
			if ( i >= Channels || !Active ) _holdInput[i] = false;
			_held[i] = _holdInput[i];
			Select( i, null );
		}
		_scan = 0f;
	}

	protected override void OnDisabled()
	{
		for ( int i = 0; i < 10; i++ ) UpdatePaint( i, null );
		base.OnDisabled();
	}
	protected override void ReleaseOutputs() => ResetSelection();
	protected override void Step( float dt ) => TickFinder( dt );
	public void TickFinder( float dt )
	{
		_scan -= dt;
		if ( _scan > 0.00001f ) return;
		_scan = 1f;
		if ( Hold <= 0f ) Find();
	}

	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Registering )
		{
			for ( int i = 0; i < Channels; i++ )
			{
				string id = (i+1).ToString();
				if ( _valid[i] == null ) _valid[i] = new SWOutput();
				p.Output( id, _valid[i], i+1 );
				p.Reference( id + "_Ent", SWLink.Entity, i+1 );
				p.Indexed( id + "-NextTarget", i*2 );
				p.Indexed( id + "-HoldTarget", i*2+1 );
			}
		}
		if ( p.Number( "Hold" ) ) Hold = p.Value;
		if ( p.Link( "Ignore", SWLink.EntityList, false, false, true ) ) IgnoreList = p.Source as SWDevice;
		if ( p.Index < 0 || !p.Changed ) return;
		int channel = p.Index / 2;
		if ( channel >= Channels ) return;
		if ( p.Index % 2 == 1 )
		{
			_holdInput[channel] = p.Value > 0f;
			_held[channel] = _holdInput[channel];
		}
		else if ( p.Value > 0f ) Cycle( channel );
	}
}

[Icon( "memory" ), Title( "Wire Damage Detector" )]
public sealed class SWDamage : SWTextSource
{
	protected override Component CreateAdapter()
	{
		var adapter = GameObject.AddComponent<SWDamageAdapter>( false );
		adapter.Device = this;
		return adapter;
	}

	public override string DeviceName => "Damage Detector";
	[Property, ClientEditable] public bool IncludeWelded { get; set; }
	HashSet<GameObject> _welded = new HashSet<GameObject>();
	float _refresh;
	void RefreshWelds( GameObject single, List<GameObject> group )
	{
		_welded.Clear();
		if ( single.IsValid() ) _welded.Add(single);
		if ( group != null ) foreach ( var item in group ) if ( item.IsValid() ) _welded.Add(item);
		if ( DirectLinks != null ) foreach ( var item in DirectLinks ) if ( item.IsValid() ) _welded.Add(item);
		var joints = Scene.GetAllComponents<FixedJoint>().ToList();
		int before = -1;
		while ( before != _welded.Count && _welded.Count < 128 )
		{
			before = _welded.Count;
			foreach ( var joint in joints )
			{
				if ( !joint.Active || !joint.Body.IsValid() ) continue;
				var a = joint.GetComponentInParent<Rigidbody>();
				var b = joint.Body.GetComponentInParent<Rigidbody>();
				if ( !a.IsValid() || !b.IsValid() ) continue;
				if ( _welded.Contains(a.GameObject) ) _welded.Add(b.GameObject);
				if ( _welded.Contains(b.GameObject) ) _welded.Add(a.GameObject);
			}
		}
	}
	public float On { get; set; } = 1f;
	public SWDevice Entity { get; set; }
	public SWDevice Group { get; set; }
	public SWOutput Clk { get; set; } = new SWOutput();
	public SWOutput Damage { get; set; } = new SWOutput();

	// Some props only expose a changing health value. Retain one baseline per
	// watched prop and skip the fallback for hits already seen through events.
	Dictionary<Prop,float> _health = new Dictionary<Prop,float>();
	Dictionary<Prop,float> _nextHealth = new Dictionary<Prop,float>();
	HashSet<GameObject> _reported = new HashSet<GameObject>();
	List<GameObject> _victims = new List<GameObject>();
	GameObject _attacker;
	GameObject _victim;
	Vector3 _position;
	Vector3 _force;
	float _pending;
	public override GameObject Marked => _victim;
	public override List<GameObject> Entities => _victims;
	public override GameObject EntityAt( int slot ) => _attacker;
	public override Vector3 PositionAt( int slot ) => slot == 1 ? _position : _force;

	public void Reset()
	{
		_pending = 0f;
		_attacker = _victim = null;
		_position = _force = Vector3.Zero;
		Text = "";
		_health.Clear();
		_nextHealth.Clear();
		_reported.Clear();
		_victims.Clear();
	}
	void Record( GameObject victim, GameObject attacker, float amount, Vector3 position, Vector3 force, string kind )
	{
		if ( amount <= 0f ) return;
		if ( _pending == 0f ) _victims.Clear();
		if ( !_victims.Contains( victim ) && _victims.Count < 128 ) _victims.Add( victim );
		_pending += amount;
		_victim = victim;
		_attacker = attacker;
		_position = position;
		_force = force;
		Text = kind;
		Clk.Emit( this );
	}
	public void OnDamaged( Component.IDamageable.DamageEvent e )
	{
		if ( !Networking.IsHost || !Active || On <= 0f || !e.Victim.IsValid() || e.AcceptedDamage <= 0f ) return;
		var single = Entity.IsValid() ? Resolve( Entity ) : Support;
		if ( e.Victim != single && DirectLinks?.Contains(e.Victim) != true && !(IncludeWelded && _welded.Contains(e.Victim)) && !(Group.IsValid() && Group.Active && Group.Entities?.Contains( e.Victim ) == true) ) return;
		_reported.Add( e.Victim );
		Record( e.Victim, e.Instigator, e.AcceptedDamage, e.DamageInfo.Position, e.DamageInfo.Impulse ?? Vector3.Zero, e.DamageInfo.Tags.ToString() );
	}
	void Watch( GameObject obj )
	{
		if ( !obj.IsValid() ) return;
		var prop = obj.GetComponent<Prop>();
		if ( !prop.IsValid() || _nextHealth.ContainsKey( prop ) ) return;
		_nextHealth[prop] = prop.Health;
		if ( _health.ContainsKey( prop ) && !_reported.Contains( obj ) )
			Record( obj, null, _health[prop] - prop.Health, obj.WorldPosition, Vector3.Zero, "health" );
	}
	public override float Evaluate( float dt )
	{
		if ( On <= 0f ) { Reset(); Send( Damage, 0f ); return 0f; }
		Watch( Entity.IsValid() ? Resolve( Entity ) : Support );
		var group = Group.IsValid() && Group.Active ? Group.Entities : null;
		if ( group != null ) foreach ( var obj in group ) Watch( obj );
		if ( DirectLinks != null ) foreach ( var obj in DirectLinks ) Watch(obj);
		if ( IncludeWelded )
		{
			_refresh -= dt;
			if ( _refresh <= 0 ) { _refresh = 0.25f; RefreshWelds(Entity.IsValid() ? Resolve(Entity) : Support,group); }
			foreach ( var obj in _welded ) Watch(obj);
		}
		var previous = _health;
		_health = _nextHealth;
		_nextHealth = previous;
		_nextHealth.Clear();
		_reported.Clear();
		float hit = _pending;
		_pending = 0f;
		Send( Damage, hit );
		return hit;
	}
	protected override void ReleaseOutputs()
	{
		Reset();
		base.ReleaseOutputs();
		Send( Clk, 0f );
		Send( Damage, 0f );
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "On" ) ) On = p.Value;
		if ( p.Pulse( "Reset" ) ) Reset();
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
		if ( p.Link( "Entities", SWLink.EntityList ) ) Group = p.Source as SWDevice;
		p.Output( "Clk", Clk );
		p.Output( "Damage", Damage );
		p.Reference( "Victim", SWLink.Entity );
		p.Reference( "Victims", SWLink.EntityList );
		p.Reference( "Attacker", SWLink.Entity, 1 );
		p.Reference( "Position", SWLink.Vector, 1 );
		p.Reference( "Force", SWLink.Vector, 2 );
		p.Reference( "Type", SWLink.Text );
	}
}

[Icon( "memory" ), Title( "Wire Friends List" )]
public sealed class SWFriends : SWNumber
{
	public override string DeviceName => "Friends List";
	[Property, ClientEditable, Description( "Enter player names separated by commas." )] public string Names { get; set; } = "";
	public float Index { get; set; } = 1f;
	public SWOutput Connected { get; set; } = new SWOutput();

	List<GameObject> _players = new List<GameObject>();
	float _next, _pulse;
	SWOutput _checked = new SWOutput(), _total = new SWOutput();
	public override List<GameObject> Entities => _players;
	SWDevice _entity, _any, _all;
	SWTextSource _steam;
	GameObject _lastPlayer;
	string _lastSteam;
	float _id;
	bool _checkId;
	List<GameObject> _lastAny = new List<GameObject>();
	List<GameObject> _lastAll = new List<GameObject>();

	void Result( bool match )
	{
		_pulse = 0.1f;
		Send( _checked, match ? 1f : -1f );
	}
	void CheckList( SWDevice source, List<GameObject> last, bool all )
	{
		var list = source.IsValid() && source.Active ? source.Entities : null;
		if ( list == null ) { last.Clear(); return; }
		bool changed = last.Count != list.Count;
		for ( int i = 0; !changed && i < list.Count; i++ ) changed = last[i] != list[i];
		if ( !changed ) return;
		last.Clear();
		int checkedCount = 0, matched = 0;
		foreach ( var obj in list )
		{
			last.Add( obj );
			if ( !obj.IsValid() ) continue;
			var player = obj.GetComponentInParent<Player>();
			if ( !player.IsValid() ) continue;
			checkedCount++;
			if ( _players.Contains( player.GameObject ) ) matched++;
		}
		if ( checkedCount > 0 ) Result( all ? matched == checkedCount : matched > 0 );
	}
	void CheckInputs( float dt )
	{
		_pulse -= dt;
		if ( _pulse <= 0f && _checked.Value != 0f ) Send( _checked, 0f );
		var obj = Resolve( _entity );
		if ( obj != _lastPlayer )
		{
			_lastPlayer = obj;
			var player = obj.IsValid() ? obj.GetComponentInParent<Player>() : null;
			if ( player.IsValid() ) Result( _players.Contains( player.GameObject ) );
		}
		string steam = _steam.IsValid() && _steam.Active ? _steam.Text : "";
		if ( _checkId || steam != _lastSteam && !string.IsNullOrEmpty(steam) )
			foreach ( var player in Scene.GetAllComponents<Player>() )
				if ( _checkId && EntityNumber( player.GameObject ) == _id ||
					steam != _lastSteam && player.Network.Owner != null && player.Network.Owner.SteamId.ToString() == steam )
					Result( _players.Contains( player.GameObject ) );
		_checkId = false;
		_lastSteam = steam;
		CheckList( _any, _lastAny, false );
		CheckList( _all, _lastAll, true );
	}
	public override GameObject Marked => Index >= 1f && Index < _players.Count + 1 ? _players[(int)Index - 1] : null;
	public override float Evaluate( float dt )
	{
		_next -= dt;
		if ( _next <= 0f )
		{
			_next = 1f;
			_players.Clear();
			var names = new HashSet<string>();
			foreach ( var entry in SWText.Clip( Names, 512 ).ToLower().Split( ',' ) )
				if ( entry.Trim().Length > 0 ) names.Add( entry.Trim() );
			Send( _total, names.Count );
			foreach ( var player in Scene.GetAllComponents<Player>() )
			{
				var owner = player.Network.Owner;
				if ( owner == null ) continue;
				if ( names.Contains( owner.Name.ToLower() ) ) _players.Add( player.GameObject );
			}
		}
		CheckInputs( dt );
		Send( Connected, Marked.IsValid() ? 1f : 0f );
		return _players.Count;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Connected, 0f );
		Send( _checked, 0f );
		Send( _total, 0f );
		_players.Clear();
		_lastAny.Clear();
		_lastAll.Clear();
		_lastPlayer = null;
		_lastSteam = null;
		_next = 0f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Index" ) ) Index = p.Value;
		if ( p.Link( "CheckEntity", SWLink.Entity ) ) { _entity = p.Source as SWDevice; _lastPlayer = null; }
		if ( p.Link( "CheckSteamID", SWLink.Text ) ) { _steam = p.Source as SWTextSource; _lastSteam = null; }
		if ( p.Number( "CheckEntityID" ) && p.Changed ) { _id = p.Value; _checkId = true; }
		if ( p.Link( "Any", SWLink.EntityList ) ) { _any = p.Source as SWDevice; _lastAny.Clear(); }
		if ( p.Link( "All", SWLink.EntityList ) ) { _all = p.Source as SWDevice; _lastAll.Clear(); }
		p.Reference( "Friends", SWLink.EntityList );
		p.Output( "AmountTotal", _total );
		p.Output( "AmountConnected", Out );
		p.Output( "Checked", _checked );
		p.Output( "Connected", Connected );
		p.Reference( "Player", SWLink.Entity );
	}
}

public enum SWServerOp { Combined, Hostname, NumPlayers, MaxPlayers, Uptime }

[Icon( "memory" ), Title( "Wire Server Info" )]
public sealed class SWServer : SWTextSource
{
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	SWServerOp _operation;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public SWServerOp Operation
	{
		get => _operation;
		set
		{
			if ( value == _operation || (int)value < 0 || (int)value > (int)SWServerOp.Uptime ) return;
			var old = BeforePortEdit();
			_operation = value;
			if ( old != null ) OutputsChanged( old );
		}
	}
	protected override int Layout => (int)Operation;
	public override string DeviceName => Operation == SWServerOp.Combined ? "Server Info" : Operation.ToString();
	public SWOutput Players { get; set; } = new SWOutput();
	public SWOutput MaxPlayers { get; set; } = new SWOutput();
	public SWOutput Uptime { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		if ( Operation == SWServerOp.MaxPlayers ) return Networking.MaxPlayers;
		if ( Operation == SWServerOp.NumPlayers ) return Connection.All.Count;
		if ( Operation == SWServerOp.Uptime ) return Time.Now;
		Text = SWText.Clip( Networking.ServerName, 256 );
		if ( Operation == SWServerOp.Hostname ) return 0;
		Send( Players, Connection.All.Count );
		Send( MaxPlayers, Networking.MaxPlayers );
		Send( Uptime, Time.Now );
		return Connection.All.Count;
	}
	protected override void OnUpdate()
	{
		if ( Operation == SWServerOp.Hostname ) { Show( SWText.Clip( Networking.ServerName, 22 ) ); return; }
		if ( Operation != SWServerOp.Combined ) { base.OnUpdate(); return; }
		Show( SWText.Clip( Networking.ServerName, 22 ) + "\n" + Connection.All.Count + " / " + Networking.MaxPlayers );
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Players, 0f );
		Send( MaxPlayers, 0f );
		Send( Uptime, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		if ( Operation == SWServerOp.Hostname ) { p.Reference( "Out", SWLink.Text ); return; }
		base.DefinePorts( p );
		if ( Operation != SWServerOp.Combined ) return;
		p.Output( "Players", Players );
		p.Output( "MaxPlayers", MaxPlayers );
		p.Output( "Uptime", Uptime );
		p.Reference( "ServerName", SWLink.Text );
	}
}
