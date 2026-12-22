// All game access enters here on the host. A reference grants observation only.
// Recheck player, scene, ownership and proximity at the time of each mutation.
public sealed class SW2World : SW2Host
{
	public SW2Chip Chip;
	public SW2Effects Effects;
	public SW2Storage Storage;
	public SW2Links Links;
	public bool NeedsKeys;
	public HashSet<string> Down = new HashSet<string>();
	public HashSet<string> Pressed = new HashSet<string>();
	string[] _actions = "forward backward left right jump duck run walk attack1 attack2 reload use".Split( ' ' );
	GameObject _ignore;
	bool _tracePersist;
	bool _traceIgnoreWorld;
	bool _traceIgnoreEntities;
	void ResetTrace()
	{
		_ignore = null;
		_traceIgnoreWorld = false;
		_traceIgnoreEntities = false;
	}
	List<GameObject> _found = new List<GameObject>();
	// One search credit by default preserves S&Wire’s original cooldown.
	float _scan;
	int _searches;
	public void Init( SW2Chip chip, SW2Compiler program, SW2Links previous = null )
	{
		Chip = chip;
		NeedsKeys = program.Methods.ContainsKey( "OnKey" );
		foreach ( var op in program.Code )
			if ( op.Native != null && op.Native.Name.StartsWith( "key" ) ) NeedsKeys = true;
		_searches = SWLimits.Get("find_burst");
		Storage = new SW2Storage();
		Storage.Init(chip.GameObject);
		Effects = new SW2Effects();
		Effects.World = this;
		Links = new SW2Links();
		Links.Init( this,previous );
	}
	public override bool Connected( string input ) => SWCable.At( Chip,input ) != null;
	public void Close() { Effects.Clear(); }
	public void Update( float dt )
	{
		if ( _scan > 0f && (_scan -= dt) <= 0f )
		{
			int max = SWLimits.Get("find_burst");
			_searches = Math.Min( max, _searches + 1 );
			if ( _searches < max ) _scan = SWLimits.Get("find_ms") / 1000f;
		}
		Effects.Update( dt );
	}
	public void ReadKeys()
	{
		foreach ( var key in _actions )
		{
			var binding = new ClientInput();
			binding.Action = key;
			binding.Source = InputSource.Creator;
			if ( !binding.Down() ) Down.Remove( key );
			else if ( Down.Add( key ) ) Pressed.Add( key );
		}
	}
	public Connection Creator()
	{
		var owner = Chip.GetComponentInParent<Ownable>();
		return owner.IsValid() ? owner.Owner : null;
	}
	// A world weld points to the map root, even on maps without terrain.
	public static bool IsWorld( GameObject obj ) => obj.IsValid() && (obj.GetComponent<MapInstance>().IsValid() || ToolMode.IsWorldObject(obj));
	public bool Nearby( Vector3 v ) => (v-Chip.WorldPosition).Length <= 8192f;
	public bool Writable( GameObject obj )
	{
		return Networking.IsHost && obj.IsValid() && obj.Scene == Chip.Scene && Nearby( obj.WorldPosition )
			&& !obj.GetComponent<MapInstance>().IsValid() && Chip.SharesOwner( obj ) && Chip.CanChange( obj );
	}
	public static SW2Value N( float n ) => SW2Value.Number( n );
	public static SW2Value B( bool value ) => SW2Math.B( value );
	public static SW2Value E( GameObject obj ) => SW2Value.Entity( obj );
	public static SW2Value V( Vector3 v ) => SW2Value.Vector( v );
	public static SW2Value S( string t ) => SW2Value.Text( t );
	static SW2Value Angle( Rotation rot ) => SW2Value.Vector( SW2Math.Ang(rot),"a" );
	public override SW2Value Invoke( SW2Signature sig, SW2Value[] args, SW2Runtime vm )
	{
		if ( !Networking.IsHost || !Chip.IsValid() || !Chip.Active ) return SW2Value.Zero( sig.Result );
		// Both named calls and Wirelink index operations pass through here.
		if ( vm.Policy[sig.Extension].Value == 0 )
		{
			vm.Fail( sig.Name + " disabled by host" );
			return SW2Value.Zero( sig.Result );
		}
		string op = sig.Name.ToLower();
		if ( sig.Group == "Entity" && (op == "parent" || op == "children" || op == "getconnectedentities") ||
			sig.Group == "Physics" && (op == "hasconstraints" || op == "isconstrained" || op == "isconstrainedto" || op == "isweldedto" || op == "getconstraints") )
			return new SW2Connections().Run( sig,args,vm,Chip.Scene );
		switch ( sig.Group )
		{
			case "Player":
				var listener = Chip.GetComponent<SW2Players>();
				if ( !listener.IsValid() ) return SW2Value.Zero(sig.Result);
				return listener.Query(op,vm);
			case "Storage": return Storage.Call(sig,args,vm);
			case "DataSignal": case "Wire": case "Graphics": case "Signal": return Links.Run( sig,args,vm );
			case "NPC": case "Spawn": case "Sound": case "Physics": return Effects.Run( sig,args,vm );
			case "Find": return Find( op,args );
			case "Trace": return Trace( op,args );
			case "Server": return Server( op,args );
			case "Entity": return EntityCall( sig,args );
		}
		vm.Fail( "Unknown API" );
		return SW2Value.Zero( sig.Result );
	}
	SW2Value Server( string op, SW2Value[] args )
	{
		switch ( op )
		{
			case "hostname": return S( Networking.ServerName );
			case "map":
				foreach ( var map in Chip.Scene.GetAllComponents<MapInstance>() ) return S( map.MapName );
				return S( Chip.Scene.Name );
			case "gamemode": return S( "facepunch.sandbox" );
			case "gravity": return N( Chip.Scene.PhysicsWorld.Gravity.Length );
			case "numplayers": return N( Connection.All.Count );
			case "maxplayers": return N( Networking.MaxPlayers );
			case "issingleplayer": return B( !Networking.IsActive );
			case "isdedicated": return B( Networking.IsDedicatedServer );
			case "players":
				var players = SW2Value.Zero( "r" );
				foreach ( var p in Chip.Scene.GetAllComponents<Player>() )
					if ( !players.Items.Store( players.Items.Keys.Count.ToString(),E(p.GameObject),true ) ) break;
				return players;
		}
		var pl = args[0].Object;
		var user = pl.IsValid() ? pl.GetComponent<Player>() : null;
		if ( !user.IsValid() || user.Network.Owner == null || user.Network.Owner != Creator() ) return B( false );
		string action = op == "keypressed" ? args[1].S.ToLower() : op.Substring( 3 );
		if ( action == "sprint" ) action = "run";
		if ( action == "back" ) action = "backward";
		return B( Down.Contains( action ) );
	}
	public string ModelName( GameObject obj )
	{
		var renderer = obj.GetComponentInChildren<ModelRenderer>();
		return renderer.IsValid() && renderer.Model != null ? renderer.Model.Name : "";
	}
	SW2Filter _exclude = new SW2Filter();
	SW2Filter _include = new SW2Filter();
	public GameObject OwnedBy( GameObject obj )
	{
		var own = obj.GetComponentInParent<Ownable>();
		if ( !own.IsValid() || own.Owner == null ) return null;
		var player = Player.FindForConnection(own.Owner);
		return player.IsValid() ? player.GameObject : null;
	}
	public string ClassName( GameObject obj )
	{
		if ( obj.GetComponent<Player>().IsValid() ) return "player";
		if ( obj.GetComponent<BaseNpc>().IsValid() ) return "npc";
		if ( obj.GetComponent<BaseCombatWeapon>().IsValid() ) return "weapon";
		var device = obj.GetComponent<SWDevice>();
		if ( device.IsValid() ) return "wire_" + device.DeviceName.ToLower().Replace(" ","_");
		if ( obj.GetComponent<Prop>().IsValid() ) return "prop_physics";
		return obj.GetComponent<BaseChair>().IsValid() ? "seat" : "entity";
	}
	SW2Value EntityCall( SW2Signature sig, SW2Value[] args )
	{
		string op = sig.Name.ToLower();
		var a = args[0];
		var b = args[1];
		var obj = a.Object;
		if ( op == "noentity" ) return E( null );
		if ( op == "entity" || op == "player" || op == "owner" )
		{
			if ( sig.Args == "" && op == "entity" ) return E( Chip.GameObject );
			if ( sig.Args == "n" )
			{
				int index = (int)a.N;
				if ( op == "entity" )
				{
					foreach ( var body in Chip.Scene.GetAllComponents<Rigidbody>() ) if ( --index == 0 ) return E( body.GameObject );
				}
				else foreach ( var user in Chip.Scene.GetAllComponents<Player>() ) if ( --index == 0 ) return E( user.GameObject );
				return E(null);
			}
			if ( op == "owner" && sig.Args == "e" && !SWLimits.On("getowner") ) return E(null);
			var own = sig.Args == "" ? Chip.GetComponentInParent<Ownable>() : (obj.IsValid() ? obj.GetComponentInParent<Ownable>() : null);
			var player = own.IsValid() && own.Owner != null ? Player.FindForConnection( own.Owner ) : null;
			return E( player.IsValid() ? player.GameObject : null );
		}
		if ( sig.Args == "vva" )
		{
			var rot = SW2Math.Rot( args[2] );
			return V( op == "toworld" ? b.V+rot*a.V : rot.Inverse*(a.V-b.V) );
		}
		if ( !obj.IsValid() || obj.Scene != Chip.Scene ) return SW2Value.Zero( sig.Result );
		var pos = obj.WorldPosition;
		var r = obj.WorldRotation;
		var bodyRef = obj.GetComponentInParent<Rigidbody>();
		bool physics = bodyRef.IsValid();
		var p = obj.GetComponentInParent<Player>();
		bool isPlayer = p.IsValid();
		var eye = isPlayer ? p.EyeTransform : obj.WorldTransform;
		switch ( op )
		{
			case "isvalid": return B( !IsWorld(obj) );
			case "id": return S( obj.Id.ToString() );
			case "isplayer": return B( isPlayer );
			case "isnpc": return B( obj.GetComponent<BaseNpc>().IsValid() );
			case "isweapon": return B( obj.GetComponent<BaseCombatWeapon>().IsValid() );
			case "isragdoll": return B( obj.GetComponent<ModelPhysics>().IsValid() );
			case "iscrouch": return B( isPlayer && p.Controller.IsValid() && p.Controller.IsDucking );
			case "innoclip": return B( isPlayer && p.IsNoclipping );
			case "ping": return N( isPlayer && p.Network.Owner != null ? p.Network.Owner.Ping : 0 );
			case "frags": case "deaths":
				if ( !isPlayer || !p.PlayerData.IsValid() ) return N(0);
				return N( op == "frags" ? p.PlayerData.Kills : p.PlayerData.Deaths );
			case "weapon": case "weapons": case "hasweapon":
				var inventory = obj.GetComponent<PlayerInventory>();
				if ( !inventory.IsValid() ) return SW2Value.Zero(sig.Result);
				if ( op == "weapon" && sig.Args == "e" ) return E(inventory.ActiveWeapon.IsValid() ? inventory.ActiveWeapon.GameObject : null);
				var weapons = SW2Value.Zero("r");
				foreach ( var item in inventory.Weapons )
				{
					if ( op == "weapons" ) weapons.Items.Store(weapons.Items.Keys.Count.ToString(),E(item.GameObject),true);
					else if ( item.GameObject.Name.ToLower() == b.S.ToLower() ) return op == "weapon" ? E(item.GameObject) : B(true);
				}
				return op == "weapons" ? weapons : SW2Value.Zero(sig.Result);
			case "clip1": case "clip2": case "clip1size": case "ammocount":
				var weapon = obj.GetComponent<BaseCombatWeapon>();
				if ( !weapon.IsValid() ) return N(0);
				if ( op == "ammocount" ) return N(weapon.Ammo1);
				if ( op == "clip1size" ) return N(weapon.ClipMaxSize);
				return N(op == "clip1" ? weapon.Clip1 : weapon.Clip2);
			case "bonecount": case "bone": case "bones": case "getbonename":
				var skinned = obj.GetComponentInChildren<SkinnedModelRenderer>();
				if ( !skinned.IsValid() || skinned.Model == null ) return SW2Value.Zero(sig.Result);
				int size = skinned.Model.BoneCount;
				if ( op == "bonecount" ) return N(size);
				if ( op == "bones" )
				{
					var bones = SW2Value.Zero("r");
					for ( int i=0; i<Math.Min(128,size); i++ ) bones.Items.Store(i.ToString(),E(skinned.GetBoneObject(i)),true);
					return bones;
				}
				if ( b.N < 0 || b.N >= size ) return SW2Value.Zero(sig.Result);
				return op == "bone" ? E(skinned.GetBoneObject((int)b.N)) : S(skinned.Model.GetBoneName((int)b.N));
			case "velgroundspeed": case "getforwardspeed": case "getsidespeed": case "getupspeed":
				var velocity = physics ? bodyRef.Velocity : Vector3.Zero;
				if ( op == "velgroundspeed" ) return N(velocity.WithZ(0).Length);
				return N(velocity.Dot(op == "getforwardspeed" ? r.Forward : (op == "getsidespeed" ? r.Right : r.Up)));
			case "isvalidphysics": return B( physics );
			case "canphysgun": case "cantool": return B( Writable(obj) );
			case "isworld": return B( IsWorld(obj) );
			case "isunderwater": return B( WaterBody.Find(Chip.Scene,pos) != null );
			case "isonground": return B( isPlayer && p.Controller.IsValid() && p.Controller.IsOnGround );
			case "getname": case "name": return S( isPlayer && p.Network.Owner != null ? p.Network.Owner.DisplayName : obj.Name );
			case "getclass": case "typename": return S( ClassName(obj) );
			case "model": return S( ModelName(obj) );
			case "steamid": case "steamid64": return S( isPlayer && p.Network.Owner != null ? p.Network.Owner.SteamId.ToString() : "" );
			case "pos": return V( pos );
			case "eye": case "shootpos": return V( eye.Position );
			case "eyeanglesvehicle": case "eyeangles": return Angle( eye.Rotation );
			case "angles": return Angle( r );
			case "forward": return V( r.Forward );
			case "right": return V( r.Right );
			case "up": return V( r.Up );
			case "distance": case "distance2":
				if ( !b.Object.IsValid() ) return N(0);
				var diff = pos-b.Object.WorldPosition;
				return N( op == "distance" ? diff.Length : diff.LengthSquared );
			case "heading": case "bearing": case "elevation":
				var heading = r.Inverse*(b.V-pos);
				var angles = heading.Length>0 ? SW2Math.Ang(Rotation.LookAt(heading.Normal)) : Vector3.Zero;
				if ( op=="heading" ) return SW2Value.Vector(angles,"a");
				return N(op=="bearing" ? -angles.y : -angles.x);
			case "quat": case "matrix":
				args[0] = Angle(r);
				return SW2Math.Vector(op,args,1,sig.Result);
			case "toworld": if ( b.Kind=="a" ) return Angle(r*SW2Math.Rot(b));
				return V( obj.WorldTransform.PointToWorld( b.V ) );
			case "tolocal": if ( b.Kind=="a" ) return Angle(r.Inverse*SW2Math.Rot(b));
				return V( obj.WorldTransform.PointToLocal( b.V ) );
			case "toworldaxis": return V( r*b.V );
			case "tolocalaxis": return V( r.Inverse*b.V );
			case "vel": return V( physics ? bodyRef.Velocity : Vector3.Zero );
			case "vell": return V( physics ? r.Inverse*bodyRef.Velocity : Vector3.Zero );
			case "velatpoint": return V( physics ? bodyRef.GetVelocityAtPoint(b.V) : Vector3.Zero );
			case "angvel": case "angvelvector": return SW2Value.Vector( physics ? bodyRef.AngularVelocity*(180f/MathF.PI) : Vector3.Zero,sig.Result );
			case "isfrozen": return B( physics && !bodyRef.MotionEnabled );
			case "isasleep": return B( physics && bodyRef.Sleeping );
			case "isgravityenabled": return B( physics && bodyRef.Gravity );
			case "mass": return N( physics ? bodyRef.Mass : 0 );
			case "masscenter": return V( physics ? bodyRef.WorldTransform.PointToWorld(bodyRef.MassCenter) : pos );
			case "masscenterl": return V( physics ? bodyRef.MassCenter : Vector3.Zero );
			case "inertia": return V( physics ? bodyRef.InertiaTensor : Vector3.Zero );
			case "getmodelscale": return N( obj.WorldScale.x );
			case "health": case "maxhealth": case "isalive":
				var prop = obj.GetComponentInParent<Prop>();
				var npc = obj.GetComponent<BaseNpc>();
				if ( npc.IsValid() && op=="maxhealth" ) return N(MathF.Max(npc.Health,npc.MaxHealth));
				float hp = isPlayer ? p.Health : (npc.IsValid() ? npc.Health : (prop.IsValid() ? prop.Health : 0f));
				if ( op == "isalive" ) return B( hp > 0 );
				return N( op == "maxhealth" && isPlayer ? p.MaxHealth : hp );
			case "vehicle": case "invehicle": case "isvehicle": case "driver":
				var seat = obj.GetComponentInParent<BaseChair>();
				if ( op == "isvehicle" ) return B( seat.IsValid() || obj.GetComponentInParent<FourWheelVehicle>().IsValid() );
				if ( op == "invehicle" ) return B( isPlayer && seat.IsValid() );
				if ( op == "vehicle" ) return E( seat.IsValid() ? seat.GameObject : null );
				var driver = seat.IsValid() && seat.IsOccupied ? seat.GetOccupant() : null;
				return E( driver.IsValid() ? driver.GameObject : null );
			case "aimentity": case "aimpos": case "aimnormal":
				var hit = Chip.Scene.Trace.FromTo( eye.Position,eye.Position+eye.Forward*8192f ).IgnoreGameObjectHierarchy( obj ).Run();
				if ( op == "aimentity" ) return E( hit.GameObject );
				return V( op == "aimpos" ? hit.EndPosition : hit.Normal );
			case "getcolor4": case "getcolor": case "getalpha":
				var renderer = obj.GetComponentInChildren<ModelRenderer>();
				var color = renderer.IsValid() ? renderer.Tint : Color.White;
				if ( op == "getcolor4" ) return SW2Value.Vector(new Vector3(color.r,color.g,color.b)*255,"4",color.a*255);
				if ( op == "getalpha" ) return N( color.a*255 );
				return V( new Vector3( color.r,color.g,color.b )*255 );
		}
		var bounds = obj.GetBounds();
		switch ( op )
		{
			case "boxcenter": return V( bounds.Center-pos );
			case "boxmin": return V( bounds.Mins-pos );
			case "boxmax": return V( bounds.Maxs-pos );
			case "aabbworldmin": return V( bounds.Mins );
			case "aabbworldmax": return V( bounds.Maxs );
			case "height": return N( bounds.Size.z );
			case "surfacearea": return N( 2f*(bounds.Size.x*bounds.Size.y+bounds.Size.x*bounds.Size.z+bounds.Size.y*bounds.Size.z) );
			case "volume": return N( bounds.Size.x*bounds.Size.y*bounds.Size.z );
			case "radius": return N( bounds.Size.Length*0.5f );
			case "nearestpoint": return V( b.V.Clamp( bounds.Mins,bounds.Maxs ) );
		}
		return V( bounds.Size );
	}
	SW2Value Trace( string op, SW2Value[] args )
	{
		var a = args[0];
		var b = args[1];
		var t = a.Trace;
		switch ( op )
		{
			case "hit": return B( t.Hit );
			case "hitworld": return B( t.Hit && IsWorld(t.GameObject) );
			case "hitsky": return B( t.Hit && t.HasTag("sky") );
			case "startsolid": return B( t.StartedSolid );
			case "distance": return N( t.Distance );
			case "fraction": return N( t.Fraction );
			case "pos": case "position": case "hitpos": return V( t.EndPosition );
			case "hitnormal": return V( t.Normal );
			case "entity": case "hitentity": return E( t.GameObject );
			case "rangerfilter": _ignore = a.Object; return a;
			case "noranger": return SW2Value.Zero("h");
			case "rangerignoreworld": _traceIgnoreWorld = a.N != 0; return a;
			case "rangerhitentities": _traceIgnoreEntities = a.N == 0; return a;
			case "rangerpersist": _tracePersist = a.N != 0; return a;
			case "rangerreset": _tracePersist = false; ResetTrace(); return a;
		}
		var result = SW2Value.Zero( "h" );
		var from = Chip.WorldPosition;
		var to = from+Chip.WorldRotation.Up*a.N;
		GameObject ignore = Chip.GameObject;
		if ( op == "eyetrace" )
		{
			if ( !a.Object.IsValid() ) return result;
			ignore = a.Object;
			var player = ignore.GetComponent<Player>();
			var eye = player.IsValid() ? player.EyeTransform : ignore.WorldTransform;
			from = eye.Position;
			to = from + eye.Forward*8192f;
		}
		else if ( op == "rangerangle" || op == "rangeranglehull" ) to = from+(Chip.WorldRotation*Rotation.From(b.N,args[2].N,0)).Up*a.N;
		else if ( op != "ranger" && op != "rangerhull" )
		{
			from = a.Kind == "n" ? b.V : a.V;
			to = a.Kind == "n" ? from + args[2].V.Normal*a.N : b.V;
		}
		if ( !Nearby( from ) || !float.IsFinite( (to-from).Length ) ) return result;
		var ray = Chip.Scene.Trace.FromTo( from,from+(to-from).ClampLength(16384f) ).IgnoreGameObjectHierarchy( ignore );
		if ( _ignore.IsValid() ) ray = ray.IgnoreGameObjectHierarchy( _ignore );
		if ( _traceIgnoreWorld ) ray = ray.IgnoreStatic();
		if ( _traceIgnoreEntities ) ray = ray.IgnoreDynamic().IgnoreKeyframed();
		if ( op.EndsWith("hull") )
		{
			int slot = op == "rangerhull" ? 1 : (a.Kind == "n" ? 3 : 2);
			ray = ray.Size(args[slot].V.Clamp(0.1f,512f));
		}
		if ( !_tracePersist ) ResetTrace();
		result.Trace = ray.Run();
		return result;
	}

	bool Matches( string op, GameObject obj, SW2Value[] args )
	{
		var a = args[0];
		var b = args[1];
		var pos = obj.WorldPosition;
		if ( op.EndsWith("sphere") ) return (pos-a.V).Length <= Math.Clamp( b.N,0,8192 );
		if ( op.EndsWith("box") ) return pos.Clamp( Vector3.Min(a.V,b.V),Vector3.Max(a.V,b.V) ) == pos;
		if ( op.EndsWith("cone") ) return (pos-a.V).Length <= Math.Clamp( args[2].N,0,8192 ) && (pos-a.V).Normal.Dot(b.V.Normal) >= MathF.Cos( Math.Clamp(args[3].N,0,180)*MathF.PI/180f );
		if ( op.EndsWith("region") ) return (pos-a.V).Dot(b.V) >= 0;
		if ( op.EndsWith("playerprops") ) return a.Object.IsValid() && OwnedBy(obj) == a.Object;
		if ( op.EndsWith("entities") )
		{
			foreach ( var e in a.Items.Values ) if ( e.Object == obj ) return true;
			return false;
		}
		if ( op.EndsWith("entity") ) return obj == a.Object;
		string field = op.EndsWith("name") ? obj.Name : (op.EndsWith("model") ? ModelName(obj) : ClassName(obj));
		return field.ToLower().Contains( a.S.ToLower().Replace("*","") );
	}
	SW2Value Find( string op, SW2Value[] args )
	{
		var a = args[0];
		switch ( op )
		{
			case "findplayerbyname": case "findplayerbysteamid64":
				foreach ( var p in Chip.Scene.GetAllComponents<Player>() )
				{
					var c = p.Network.Owner;
					if ( c == null ) continue;
					if ( op == "findplayerbyname" ? c.DisplayName.ToLower().Contains(a.S.ToLower()) : c.SteamId.ToString() == a.S ) return E( p.GameObject );
				}
				return E(null);
			case "findupdaterate": return N(SWLimits.Get("find_ms")/1000f);
			case "findcanquery": return B( _searches > 0 );
			case "findmax": return N(SWLimits.Get("find_max"));
			case "findcount": return N( _found.Count );
			case "findresult":
				int i = (int)a.N-1;
				return E( i >= 0 && i < _found.Count && _found[i].IsValid() ? _found[i] : null );
			case "findtotable": case "findtoarray":
				var array = SW2Value.Zero(op=="findtoarray" ? "r" : "t");
				foreach ( var obj in _found ) if ( obj.IsValid() ) array.Items.Store( array.Items.Keys.Count.ToString(),E(obj),true );
				return array;
			case "findclosest": case "findsortbydistance":
				GameObject nearest = null;
				float best = float.MaxValue;
				foreach ( var obj in _found )
				{
					if ( !obj.IsValid() ) continue;
					float d = (obj.WorldPosition-a.V).LengthSquared;
					if ( d < best ) { best = d; nearest = obj; }
				}
				if ( op == "findclosest" ) return E( nearest );
				_found.Sort( (x,y) => Distance(x,a.V).CompareTo(Distance(y,a.V)) );
				return N( _found.Count );
		}
		if ( op.StartsWith("findclear") || op.StartsWith("findallow") || op.StartsWith("findexclude") || op.StartsWith("finddisallow") || op.StartsWith("findinclude") )
		{
			var list = op.StartsWith("findclearwhite") || op.StartsWith("findinclude") || op.StartsWith("finddisallow") ? _include : _exclude;
			list.Configure(op,a);
			return a;
		}
		if ( op.StartsWith( "findclip" ) )
		{
			for ( int i = _found.Count-1; i >= 0; i-- )
				if ( !_found[i].IsValid() || Matches( op,_found[i],args ) != op.StartsWith("findclipto") ) _found.RemoveAt(i);
		}
		else if ( _searches > 0 )
		{
			_searches = Math.Min(_searches,SWLimits.Get("find_burst")) - 1;
			if ( _scan <= 0f ) _scan = SWLimits.Get("find_ms")/1000f;
			int maxResults = SWLimits.Get("find_max");
			_found.Clear();
			int remaining = 512;
			foreach ( var body in Chip.Scene.GetAllComponents<Rigidbody>() )
			{
				if ( remaining-- <= 0 || _found.Count >= maxResults ) break;
				var obj = body.GameObject;
				Consider(obj,op,args);
			}
			foreach ( var npc in Chip.Scene.GetAllComponents<BaseNpc>() )
			{
				if ( _found.Count>=maxResults || remaining-- <= 0 ) break;
				Consider(npc.GameObject,op,args);
			}
			foreach ( var player in Chip.Scene.GetAllComponents<Player>() )
			{
				if ( _found.Count>=maxResults ) break;
				Consider(player.GameObject,op,args);
			}
		}
		return N( _found.Count );
	}
	void Consider( GameObject obj, string op, SW2Value[] args )
	{
		if ( obj == Chip.GameObject || !Nearby(obj.WorldPosition) || _exclude.Matches(this,obj) ) return;
		if ( !_include.Empty && !_include.Matches(this,obj) ) return;
		if ( Matches(op,obj,args) && !_found.Contains(obj) ) _found.Add(obj);
	}
	float Distance( GameObject o, Vector3 v ) => o.IsValid() ? (o.WorldPosition-v).LengthSquared : float.MaxValue;
}
