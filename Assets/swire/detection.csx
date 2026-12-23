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

public enum SWFindShape { Sphere, Cone, Box }
[Icon( "memory" ), Title( "Wire Target Finder" )]
public sealed class SWFinder : SWVectorSource
{
	public override string DeviceName => "Target Finder";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public Vector3 ConeOrigin { get; private set; }
	protected override bool LaserEnabled => ShowLaser && Shape == SWFindShape.Cone;
	protected override Vector3 BeamOrigin => WorldTransform.PointToWorld( ConeOrigin );
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public SWFindShape Shape { get; set; }
	[Property, ClientEditable] public float Radius { get; set; } = 1000f;
	[Property, ClientEditable] public float MinRange { get; set; } = 1f;
	[Property, ClientEditable] public float ConeDegrees { get; set; } = 45f;
	[Property, ClientEditable] public Vector3 Dimensions { get; set; } = new Vector3( 256f, 256f, 256f );
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	int _maxTargets = 1;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 1, 10 )] public int MaxTargets
	{
		get => _maxTargets;
		set
		{
			if ( _maxTargets == value || value < 1 || value > 10 ) return;
			var old = BeforePortEdit();
			_maxTargets = value;
			if ( old == null ) return;
			CommitPorts( old );
			ResizeChannels( Math.Min( value, SWLimits.Get( "finder_targets" ) ) );
		}
	}
	[Property, ClientEditable, Range( 0, 30 ), Title( "Alternate targets" ), Description( "Extra nearby targets available for cycling. Set to 0 for all within the scan limit." )] public int MaxCandidates { get; set; } = 1;
	[Property, ClientEditable, Range( 0.1f, 5f )] public float ScanInterval { get; set; } = 1f;
	[Property, ClientEditable] public bool Players { get; set; }
	[Property, ClientEditable] public bool NPCs { get; set; } = true;
	[Property, ClientEditable, Title( "RPG rockets" )] public bool Rockets { get; set; }
	[Property, ClientEditable] public bool Props { get; set; }
	[Property, ClientEditable] public bool Vehicles { get; set; }
	[Property, ClientEditable] public bool Locators { get; set; }
	[Property, ClientEditable] public bool Hoverballs { get; set; }
	[Property, ClientEditable] public bool Thrusters { get; set; }
	[Property, ClientEditable] public bool WireDevices { get; set; }
	[Property, ClientEditable] public bool IgnoreOwner { get; set; }
	[Property, ClientEditable] public bool IgnoreOwned { get; set; }
	[Property, ClientEditable] public bool OnlyOwned { get; set; }
	[Property, ClientEditable] public string NameFilter { get; set; } = "";
	[Property, ClientEditable, Description( "Enter player names separated by commas." )] public string PlayerNames { get; set; } = "";
	[Property, ClientEditable, Title( "Steam IDs" ), Description( "Enter SteamID64 numbers separated by commas." )] public string SteamIds { get; set; } = "";
	[Property, ClientEditable, Description( "Enter NPC names separated by commas." )] public string NpcNames { get; set; } = "";
	[Property, ClientEditable, Sandbox.UI.ResourceSelect( Extension = "vmdl", Popup = true ), Title( "Prop model filter" ), Description( "Clear to match all prop models." )] public string PropModels { get; set; } = "";
	[Property, ClientEditable] public bool CaseSensitive { get; set; }
	[Property, ClientEditable] public bool CheckPlayerColor { get; set; }
	[Property, ClientEditable] public Color PlayerColor { get; set; } = Color.White;
	[Property, ClientEditable] public bool ExcludePlayerColor { get; set; } = true;
	[Property, ClientEditable] public bool HighlightTargets { get; set; } = true;

	public float Hold { get; set; }
	public SWDevice Ignore { get; set; }
	public SWDevice IgnoreList { get; set; }
	public SWVectorSource Origin { get; set; }
	public SWOutput Count { get; set; } = new SWOutput();
	public SWOutput Valid { get; set; } = new SWOutput();
	public SWOutput Distance { get; set; } = new SWOutput();

	// Keep the nearest candidates regardless of physics query order.
	List<GameObject> _found = new List<GameObject>();
	List<float> _distances = new List<float>();
	HashSet<GameObject> _seen = new HashSet<GameObject>();
	GameObject[] _selected = new GameObject[10];
	SWOutput[] _valid = new SWOutput[10];
	bool[] _held = new bool[10];
	bool[] _cycled = new bool[10];
	float _scan;
	int _previous;
	int Channels => Math.Clamp( MaxTargets, 1, 10 );
	protected override int Layout => Channels;
	public override GameObject Marked => EntityAt( 1 );
	public override GameObject EntityAt( int slot ) => slot >= 1 && slot <= Channels && _selected[slot-1].IsValid() ? _selected[slot-1] : null;

	bool Taken( GameObject obj, int except )
	{
		for ( int i = 0; i < Channels; i++ )
			if ( i != except && _selected[i] == obj ) return true;
		return false;
	}
	public void Next() { Cycle( 0 ); }
	void Cycle( int channel )
	{
		int start = _found.IndexOf( _selected[channel] );
		for ( int i = 1; i <= _found.Count; i++ )
		{
			var obj = _found[(start + i) % _found.Count];
			if ( !obj.IsValid() || obj == _selected[channel] || Taken( obj, channel ) ) continue;
			_selected[channel] = obj;
			_cycled[channel] = true;
			return;
		}
	}

	bool Matches( string value, string filter )
	{
		if ( string.IsNullOrWhiteSpace( filter ) ) return true;
		if ( string.IsNullOrEmpty( value ) ) return false;
		foreach ( var token in filter.Split( ',' ) )
			if ( CaseSensitive ? value == token.Trim() : value.ToLower() == token.Trim().ToLower() ) return true;
		return false;
	}
	bool Eligible( GameObject obj, Player player, BaseNpc npc )
	{
		if ( player.IsValid() )
		{
			if ( !Players ) return false;
			if ( CheckPlayerColor )
			{
				var renderer = obj.GetComponentInChildren<SkinnedModelRenderer>();
				if ( !renderer.IsValid() || (renderer.Tint == PlayerColor) == ExcludePlayerColor ) return false;
			}
			var owner = GetComponentInParent<Ownable>();
			var user = player.Network.Owner;
			if ( IgnoreOwner && owner.IsValid() && owner.Owner != null && owner.Owner == user ) return false;
			return Matches( user == null ? obj.Name : user.DisplayName, PlayerNames ) &&
				Matches( user == null ? "" : user.SteamId.ToString(), SteamIds );
		}
		if ( OnlyOwned && !SharesOwner( obj ) ) return false;
		if ( IgnoreOwned && obj.GetComponentInParent<Ownable>().IsValid() && SharesOwner( obj ) ) return false;
		if ( npc.IsValid() ) return NPCs && Matches( obj.Name, NpcNames );
		if ( obj.GetComponent<FourWheelVehicle>().IsValid() || obj.GetComponent<BaseChair>().IsValid() ) return Vehicles;
		if ( obj.GetComponent<SWLocator>().IsValid() ) return Locators || WireDevices;
		if ( obj.GetComponent<RpgProjectile>().IsValid() ) return Rockets;
		if ( obj.GetComponent<HoverballEntity>().IsValid() ) return Hoverballs;
		if ( obj.GetComponent<SWHover>().IsValid() ) return Hoverballs || WireDevices;
		if ( obj.GetComponent<ThrusterEntity>().IsValid() ) return Thrusters;
		if ( obj.GetComponent<SWThrust>().IsValid() ) return Thrusters || WireDevices;
		if ( obj.GetComponent<SWDevice>().IsValid() ) return WireDevices;
		if ( !Props || !obj.GetComponent<Rigidbody>().IsValid() ) return false;
		if ( string.IsNullOrWhiteSpace( PropModels ) ) return true;
		var model = obj.GetComponentInChildren<ModelRenderer>();
		return model.IsValid() && model.Model != null && (Matches( model.Model.ResourcePath, PropModels ) || Matches( model.Model.Name, PropModels ));
	}

	Vector3 _center;
	Vector3 _half;
	float _minDot;
	int _limit, _channels;
	GameObject _ignored;
	List<GameObject> _ignoredItems;
	void Consider( GameObject obj )
	{
		if ( !obj.IsValid() || obj == GameObject.Root || obj == _ignored || obj == Support || !_seen.Add( obj ) ) return;
		if ( _ignoredItems != null && _ignoredItems.Contains( obj ) ) return;
		var delta = obj.WorldPosition - _center;
		float distance = delta.Length;
		if ( distance < MinRange ) return;
		if ( Shape == SWFindShape.Box )
		{
			if ( MathF.Abs( delta.x ) > _half.x || MathF.Abs( delta.y ) > _half.y || MathF.Abs( delta.z ) > _half.z ) return;
		}
		else if ( distance > _half.x || (Shape == SWFindShape.Cone && delta.Normal.Dot( WorldRotation.Up ) < _minDot) ) return;
		if ( _found.Count == _limit && distance >= _distances[_limit-1] ) return;
		if ( !string.IsNullOrEmpty( NameFilter ) && !(CaseSensitive ? obj.Name.Contains( NameFilter ) : obj.Name.ToLower().Contains( NameFilter.ToLower() )) ) return;
		if ( !Eligible( obj, obj.GetComponent<Player>(), obj.GetComponent<BaseNpc>() ) ) return;
		int lo = 0;
		int hi = _found.Count;
		while ( lo < hi )
		{
			int mid = (lo + hi) / 2;
			if ( _distances[mid] <= distance ) lo = mid + 1;
			else hi = mid;
		}
		if ( _found.Count == _limit )
		{
			_found.RemoveAt( _limit - 1 );
			_distances.RemoveAt( _limit - 1 );
		}
		_found.Insert( lo, obj );
		_distances.Insert( lo, distance );
	}
	void Find( Vector3 center, float radius )
	{
		_center = center;
		_ignored = Resolve( Ignore );
		_ignoredItems = IgnoreList.IsValid() && IgnoreList.Active ? IgnoreList.Entities : null;
		_half = Shape == SWFindShape.Box ? new Vector3( SWMath.Limit( Dimensions.x, 1f, 20000f ), SWMath.Limit( Dimensions.y, 1f, 20000f ), SWMath.Limit( Dimensions.z, 1f, 20000f ) ) * 0.5f : Vector3.One * radius;
		_minDot = MathF.Cos( SWMath.Limit( ConeDegrees, 0f, 180f ) * MathF.PI / 180f );
		int extra = SWLimits.Get("finder_bogeys");
		_limit = _channels + Math.Min( extra, MaxCandidates <= 0 ? extra : Math.Max(MaxCandidates,_channels) );
		_found.Clear();
		_distances.Clear();
		_seen.Clear();
		// Characters need not have root rigidbodies or a collider in the query.
		if ( Players ) foreach ( var player in Scene.GetAllComponents<Player>() ) Consider( player.GameObject );
		if ( Rockets ) foreach ( var rocket in Scene.GetAllComponents<RpgProjectile>() ) Consider( rocket.GameObject );
		if ( NPCs ) foreach ( var npc in Scene.GetAllComponents<BaseNpc>() ) Consider( npc.GameObject );
		foreach ( var item in Scene.FindInPhysics( new BBox( center - _half, center + _half ) ) )
			if ( item.IsValid() ) Consider( item.Root );
		_seen.Clear();
		_ignored = null;
		_ignoredItems = null;

		// Keep channels stable when two selected targets pass each other.
		for ( int i = 0; i < _channels; i++ )
		{
			int rank = _found.IndexOf( _selected[i] );
			if ( !_selected[i].IsValid() || (!_held[i] && (rank < 0 || (!_cycled[i] && rank >= _channels))) )
			{
				_selected[i] = null;
				_cycled[i] = false;
			}
		}
		for ( int i = 0; i < _channels; i++ )
		{
			if ( _selected[i].IsValid() ) continue;
			foreach ( var obj in _found )
				if ( !Taken( obj, i ) ) { _selected[i] = obj; break; }
		}
	}

	[Sync( SyncFlags.FromHost )] public NetDictionary<int,GameObject> Highlights { get; set; } = new NetDictionary<int,GameObject>();
	HighlightOutline _outline;
	List<GameObject> _lit = new List<GameObject>();
	float _refresh;
	protected override void OnUpdate()
	{
		_refresh -= Time.Delta;
		if ( _refresh > 0f ) return;
		_refresh = 0.15f;
		_lit.Clear();
		foreach ( var pair in Highlights ) if ( pair.Value.IsValid() ) _lit.Add( pair.Value );
		if ( _lit.Count > 0 && !_outline.IsValid() ) _outline = ObjectHighlight.Create( GameObject );
		if ( _outline.IsValid() ) ObjectHighlight.Show( _outline, _lit, new HighlightStyle( Color.Red, Color.Transparent ) );
	}
	protected override void OnDisabled()
	{
		if ( _outline.IsValid() ) _outline.Destroy();
		_lit.Clear();
		base.OnDisabled();
	}
	void ResizeChannels( int count )
	{
		_channels = count;
		if ( _channels != _previous )
		{
			for ( int i = _channels; i < _previous; i++ )
			{
				_selected[i] = null;
				_held[i] = false;
				_cycled[i] = false;
				Send( _valid[i], 0f );
				Highlights.Remove( i );
			}
			_previous = _channels;
			_scan = 0f;
		}
	}
	public override Vector3 Calculate( float dt )
	{
		var center = Origin.IsValid() ? SWVectorSource.Read( Origin ) : WorldPosition;
		float radius = SWMath.Limit( Radius, 1f, 10000f );
		if ( LaserEnabled )
		{
			ConeOrigin = WorldTransform.PointToLocal( center );
			AimHit( center + WorldRotation.Up * radius );
		}
		ResizeChannels( Math.Min( Channels, SWLimits.Get( "finder_targets" ) ) );
		_scan -= dt;
		if ( _scan <= 0f && Hold <= 0f )
		{
			_scan = SWMath.Limit( ScanInterval, 0.1f, 5f );
			Find( center, radius );
		}
		for ( int i = 0; i < _channels; i++ )
		{
			var obj = EntityAt( i+1 );
			Send( _valid[i], obj.IsValid() ? 1f : 0f );
			if ( HighlightTargets && obj.IsValid() )
			{
				if ( !Highlights.ContainsKey( i ) || Highlights[i] != obj ) Highlights[i] = obj;
			}
			else if ( Highlights.ContainsKey( i ) ) Highlights.Remove( i );
		}
		var target = Marked;
		Send( Count, _found.Count );
		Send( Valid, target.IsValid() ? 1f : 0f );
		Send( Distance, target.IsValid() ? (target.WorldPosition - center).Length : 0f );
		return target.IsValid() ? target.WorldPosition : Vector3.Zero;
	}
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		for ( int i = 0; i < 10; i++ )
		{
			_selected[i] = null;
			_cycled[i] = false;
			Send( _valid[i], 0f );
		}
		_found.Clear();
		Highlights.Clear();
		_scan = 0f;
		Send( Count, 0f );
		Send( Valid, 0f );
		Send( Distance, 0f );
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
				p.Reference( id + "_Pos", SWLink.Vector, i+1 );
				p.Indexed( id + "-NextTarget", i*2 );
				p.Indexed( id + "-HoldTarget", i*2+1 );
			}
		}
		base.DefinePorts( p );
		if ( p.Number( "Hold" ) ) Hold = p.Value;
		if ( p.Link( "Ignore", SWLink.EntityList ) ) IgnoreList = p.Source as SWDevice;
		if ( p.Pulse( "Next" ) ) Next();
		if ( p.Link( "Ignore Entity", SWLink.Entity ) ) Ignore = p.Source as SWDevice;
		if ( p.Link( "Origin", SWLink.Vector ) ) Origin = p.Source as SWVectorSource;
		p.Output( "Count", Count );
		p.Output( "Valid", Valid );
		p.Output( "Distance", Distance );
		p.Reference( "Entity", SWLink.Entity );
		p.Reference( "Position", SWLink.Vector );
		if ( !p.Registering )
		{
			if ( p.Index < 0 ) return;
			int channel = p.Index / 2;
			if ( p.Index % 2 == 0 )
			{
				if ( p.Changed && p.Value > 0f && channel < _channels ) Cycle( channel );
			}
			else
			{
				if ( p.Value <= 0f && (_held[channel] || p.Changed) ) _cycled[channel] = false;
				_held[channel] = p.Value > 0f;
			}
			return;
		}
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
