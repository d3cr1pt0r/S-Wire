[Icon( "memory" ), Title( "Wire Entity Marker" )]
public sealed class SWMarker : SWVectorSource
{
	public override string DeviceName => "Entity Marker";
	public SWRanger Ranger { get; set; }
	public SWOutput Valid { get; set; } = new SWOutput();

	public override GameObject Marked => Ranger.IsValid() ? Ranger.HitObject : Support;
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
		if ( p.Link( "Ranger", SWLink.Ranger ) ) Ranger = p.Source as SWRanger;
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
		if ( p.Pulse( "Add" ) ) Add();
		if ( p.Pulse( "Remove" ) ) Remove();
		if ( p.Pulse( "Clear" ) ) Clear();
		if ( p.Link( "Source", SWLink.Entity ) ) Source = p.Source as SWDevice;
		p.Output( "Count", Count );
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
	[Property, ClientEditable] public float Radius { get; set; } = 512f;
	[Property, ClientEditable] public float ConeDegrees { get; set; } = 45f;
	[Property, ClientEditable] public Vector3 Dimensions { get; set; } = new Vector3( 256f, 256f, 256f );
	[Property, ClientEditable] public bool OnlyOwned { get; set; }
	[Property, ClientEditable] public string NameFilter { get; set; } = "";
	public float Hold { get; set; }
	public SWDevice Ignore { get; set; }
	public SWVectorSource Origin { get; set; }
	public SWOutput Count { get; set; } = new SWOutput();
	public SWOutput Valid { get; set; } = new SWOutput();
	public SWOutput Distance { get; set; } = new SWOutput();

	List<GameObject> _found = new List<GameObject>();
	GameObject _target;
	float _scan;
	public override GameObject Marked => _target;
	public void Next()
	{
		if ( _found.Count > 0 ) _target = _found[(_found.IndexOf( _target ) + 1) % _found.Count];
	}

	void Find( Vector3 center )
	{
		var ignored = Resolve( Ignore );
		var r = SWMath.Limit( Radius, 1f, 4096f );
		var half = Shape == SWFindShape.Box ? new Vector3( SWMath.Limit( Dimensions.x, 1f, 8192f ), SWMath.Limit( Dimensions.y, 1f, 8192f ), SWMath.Limit( Dimensions.z, 1f, 8192f ) ) * 0.5f : Vector3.One * r;
		float minDot = MathF.Cos( SWMath.Limit( ConeDegrees, 0f, 180f ) * MathF.PI / 180f );
		float distance = float.MaxValue;
		GameObject closest = null;
		_found.Clear();
		foreach ( var item in Scene.FindInPhysics( new BBox( center - half, center + half ) ) )
		{
			if ( !item.IsValid() ) continue;
			var obj = item.Root;
			if ( obj == GameObject.Root || obj == ignored || obj == Support || !obj.GetComponent<Rigidbody>().IsValid() || obj.GetComponent<Player>().IsValid() || _found.Contains( obj ) ) continue;
			if ( OnlyOwned && !SharesOwner( obj ) ) continue;
			if ( !string.IsNullOrEmpty( NameFilter ) && !obj.Name.ToLower().Contains( NameFilter.ToLower() ) ) continue;
			var delta = obj.WorldPosition - center;
			if ( Shape != SWFindShape.Box && delta.Length > r ) continue;
			if ( Shape == SWFindShape.Cone && delta.Normal.Dot( WorldRotation.Up ) < minDot ) continue;
			_found.Add( obj );
			if ( delta.Length < distance ) { distance = delta.Length; closest = obj; }
			if ( _found.Count >= 128 ) break;
		}
		if ( !_found.Contains( _target ) ) _target = closest;
	}
	public override Vector3 Calculate( float dt )
	{
		var center = Origin.IsValid() ? SWVectorSource.Read( Origin ) : WorldPosition;
		if ( LaserEnabled )
		{
			// A volume search extends through obstacles, unlike a ray trace.
			ConeOrigin = WorldTransform.PointToLocal( center );
			AimHit( center + WorldRotation.Up * SWMath.Limit( Radius, 1f, 4096f ) );
		}
		_scan -= dt;
		if ( _scan <= 0f && (Hold <= 0f || !_target.IsValid()) ) { _scan = 0.15f; Find( center ); }
		Send( Count, _found.Count );
		Send( Valid, _target.IsValid() ? 1 : 0 );
		Send( Distance, _target.IsValid() ? (_target.WorldPosition - center).Length : 0f );
		return _target.IsValid() ? _target.WorldPosition : Vector3.Zero;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Count, 0f );
		Send( Valid, 0f );
		Send( Distance, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Hold" ) ) Hold = p.Value;
		if ( p.Pulse( "Next" ) ) Next();
		if ( p.Link( "Ignore", SWLink.Entity ) ) Ignore = p.Source as SWDevice;
		if ( p.Link( "Origin", SWLink.Vector ) ) Origin = p.Source as SWVectorSource;
		p.Output( "Count", Count );
		p.Output( "Valid", Valid );
		p.Output( "Distance", Distance );
		p.Reference( "Entity", SWLink.Entity );
		p.Reference( "Position" );
	}
}

[Icon( "memory" ), Title( "Wire Damage Detector" )]
public sealed class SWDamage : SWNumber
{
	public override string DeviceName => "Damage Detector";
	public float On { get; set; } = 1f;
	public SWDevice Entity { get; set; }
	public SWOutput Clk { get; set; } = new SWOutput();
	public SWOutput Damage { get; set; } = new SWOutput();

	Prop _last;
	float _health;
	float _pending;
	public override GameObject Marked => _last.IsValid() ? _last.GameObject : GameObject;
	public override float Evaluate( float dt )
	{
		var body = ControlledBody( Entity );
		var prop = body.IsValid() ? body.GetComponent<Prop>() : null;
		if ( prop.IsValid() )
		{
			if ( _last == prop && On > 0f ) _pending += MathF.Max( 0f, _health - prop.Health );
			_health = prop.Health;
		}
		_last = prop;
		float hit = _pending;
		_pending = 0f;
		if ( hit > 0f ) Clk.Emit( this );
		Send( Damage, hit );
		return hit;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Clk, 0f );
		Send( Damage, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "On" ) ) On = p.Value;
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
		p.Output( "Clk", Clk );
		p.Output( "Damage", Damage );
		p.Reference( "Victim", SWLink.Entity );
	}
}

[Icon( "memory" ), Title( "Wire Friends List" )]
public sealed class SWFriends : SWNumber
{
	public override string DeviceName => "Friends List";
	[Property, ClientEditable] public string Names { get; set; } = "";
	[Property, ClientEditable] public bool IncludeFriends { get; set; } = true;
	public float Index { get; set; } = 1f;
	public SWOutput Connected { get; set; } = new SWOutput();

	List<GameObject> _players = new List<GameObject>();
	float _next;
	public override GameObject Marked => Index >= 1f && Index < _players.Count + 1 ? _players[(int)Index - 1] : null;
	public override float Evaluate( float dt )
	{
		_next -= dt;
		if ( _next <= 0f )
		{
			_next = 1f;
			_players.Clear();
			var names = SWText.Clip( Names, 512 ).ToLower().Split( ',' );
			foreach ( var player in Scene.GetAllComponents<Player>() )
			{
				var owner = player.Network.Owner;
				if ( owner == null ) continue;
				bool match = IncludeFriends && owner.FriendInfo.IsFriend;
				foreach ( var name in names ) if ( name.Trim() == owner.Name.ToLower() ) match = true;
				if ( match ) _players.Add( player.GameObject );
			}
		}
		Send( Connected, Marked.IsValid() ? 1f : 0f );
		return _players.Count;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Connected, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Index" ) ) Index = p.Value;
		p.Output( "Connected", Connected );
		p.Reference( "Player", SWLink.Entity );
	}
}

[Icon( "memory" ), Title( "Wire Server Info" )]
public sealed class SWServer : SWTextSource
{
	public override string DeviceName => "Server Info";
	public SWOutput Players { get; set; } = new SWOutput();
	public SWOutput MaxPlayers { get; set; } = new SWOutput();
	public SWOutput Uptime { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		Text = SWText.Clip( Networking.ServerName, 256 );
		Send( Players, Connection.All.Count );
		Send( MaxPlayers, Networking.MaxPlayers );
		Send( Uptime, Time.Now );
		return Connection.All.Count;
	}
	protected override void OnUpdate()
	{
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
		base.DefinePorts( p );
		p.Output( "Players", Players );
		p.Output( "MaxPlayers", MaxPlayers );
		p.Output( "Uptime", Uptime );
		p.Reference( "ServerName", SWLink.Text );
	}
}
