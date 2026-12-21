// Saved on the host. Replicas only need the port schema and status. Reading
// source and live values uses owner-directed replies on the tool.
public sealed class SW2Source : Component
{
	[Property, Hide] public string Program { get; set; }
	[Property, Hide] public string[] Files { get; set; }
}

public sealed class SW2VectorPin : SWVectorSource
{
	public void Set( Vector3 value ) { Publish( value ); }
	protected override void Step( float dt ) {}
}
public sealed class SW2TypedPin : Component
{
	public SW2Value Value;
	public void Set( SW2Value value )
	{
		if ( value == null ) Value = null;
		else if ( !value.EqualContents(Value) ) Value = value.Snapshot();
	}
}

public sealed class SW2ArrayPin : SWArray
{
	public SW2Value ArrayValue;
	public override bool Writable => false;
	public void Set( SW2Value value )
	{
		if ( value == null ) { Used = 0; ArrayValue = null; return; }
		if ( value.EqualContents(ArrayValue) ) return;
		ArrayValue = value.Snapshot();
		Capacity = 128;
		Used = value.Items.Values.Count;
		for ( int i=0; i<Used; i++ )
		{
			var item = value.Items.Values[i];
			Cells[i] = item.Kind=="n" ? item.N : 0f;
		}
	}
	protected override void Step( float dt ) {}
}

public sealed class SW2EntityPin : SWDevice
{
	public GameObject Value;
	public override GameObject Marked => Value;
}
public sealed class SW2Message
{
	public string Name;
	public float Data;
	public GameObject Sender;
	public SW2Value Payload;
	public string Group;
	public bool Remote;
}

[Icon( "code" ), Title( "Wire Expression 2" )]
public sealed class SW2Chip : SWDevice
{
	protected override Component CreateAdapter()
	{
		var adapter = GameObject.AddComponent<SW2ChipAdapter>( false );
		adapter.Device = this;
		return adapter;
	}

	public const string Example = "// A and B <- Value.Out. Out -> Screen.A.\n[Input] float A;\n[Input] float B;\n[Output] float Out;\n\nvoid OnTick()\n{\n    Out = A + B;\n}\n";
	[Sync( SyncFlags.FromHost )] public string Schema { get; private set; } = "InA InB OnOut ";
	[Sync( SyncFlags.FromHost )] public string Status { get; private set; } = "Expression 2";
	[Sync( SyncFlags.FromHost )] public int Revision { get; private set; }
	public override string DeviceName => "Expression 2";
	public SW2Runtime Machine { get; private set; }
	public SW2World World { get; private set; }
	public string Problem { get; private set; } = "";
	public bool Paused { get; private set; }
	public bool HasCreatorInput => Machine != null && World.NeedsKeys;
	public string SourceCode
	{
		get
		{
			var storage = GetComponent<SW2Source>();
			return storage.IsValid() && storage.Program != null ? storage.Program : Example;
		}
	}
	public float[] Cells = new float[256];
	SWPorts _pins;
	string _schema;
	GameObject _adapters;
	Dictionary<string, Component> _references = new Dictionary<string, Component>();
	SWOutput _fault = new SWOutput();
	bool _restart;
	bool _hold;
	float _label;
	float _health;
	Prop _watched;
	Player _user;
	BoxCollider _sensor;
	List<Collider> _touching = new List<Collider>();
	List<Collider> _now = new List<Collider>();
	void Contacts( bool enable )
	{
		_touching.Clear();
		if ( !enable )
		{
			if ( _sensor.IsValid() ) _sensor.Destroy();
			_sensor = null;
			return;
		}
		if ( _sensor.IsValid() ) return;
		var box = GetComponent<BoxCollider>();
		if ( !box.IsValid() ) return;
		_sensor = GameObject.AddComponent<BoxCollider>();
		_sensor.Flags |= ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		_sensor.IsTrigger = true;
		OnHousingChanged(box);
	}
	protected override void OnHousingChanged( BoxCollider box )
	{
		if ( !_sensor.IsValid() ) return;
		_sensor.Center = box.Center;
		_sensor.Scale = box.Scale + Vector3.One*0.25f;
	}
	void TouchEvents()
	{
		if ( !_sensor.IsValid() ) return;
		_now.Clear();
		_sensor.GetTouching(_now);
		int delivered = 0;
		foreach ( var hit in _now )
		{
			if ( !hit.IsValid() || hit.IsTrigger || hit.GameObject == GameObject || _touching.Contains(hit) ) continue;
			Machine.Fire("OnTouch","",SW2Value.Entity(hit.GameObject));
			if ( ++delivered >= 8 ) break;
		}
		var old = _touching;
		_touching = _now;
		_now = old;
	}
	List<SW2Message> _pending = new List<SW2Message>();
	Dictionary<Connection,GameObject> _players = new Dictionary<Connection,GameObject>();
	float _playerPoll;
	public float CreateDelay;
	public float AudioDelay;
	SW2Players _listener;
	void Listen( SW2Compiler program )
	{
		bool enabled = false;
		if ( program!=null )
		{
			foreach ( var key in program.Methods.Keys )
				if ( key=="OnDeath" || key=="OnSpawn" || key=="OnPlayerDamage" || key=="OnJump" || key=="OnLand" ) enabled=true;
		}
		if ( !enabled )
		{
			if ( _listener.IsValid() ) _listener.Destroy();
			_listener = null;
			return;
		}
		if ( !_listener.IsValid() )
		{
			_listener = GameObject.AddComponent<SW2Players>();
			_listener.Flags |= ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		}
		_listener.Chip = this;
		_listener.Clear();
	}
	public bool CanEdit( Connection caller )
	{
		var own = GetComponentInParent<Ownable>();
		return caller != null && (own.IsValid() ? own.Owner == caller : caller.IsHost);
	}
	public bool CanPress( Component.IPressable.Event e ) => Active && HasUse;
	[Sync( SyncFlags.FromHost )] public bool HasUse { get; private set; }
	public bool Press( Component.IPressable.Event e )
	{
		var player = e.Source.GetComponentInParent<Player>();
		if ( player.IsValid() && !player.IsProxy ) RequestUse( player );
		return false;
	}
	[Rpc.Host]
	public void RequestUse( Player player )
	{
		if ( !Active || !player.IsValid() || player.Network.Owner != Rpc.Caller || player.Scene != Scene ) return;
		var eye = player.EyeTransform;
		if ( (WorldPosition-eye.Position).Length > 192f ) return;
		var tr = Scene.Trace.FromTo( eye.Position,eye.Position+eye.Forward*192f ).IgnoreGameObjectHierarchy( player.GameObject ).Run();
		if ( tr.GameObject == GameObject ) _user = player;
	}
	public void OnControl()
	{
		if ( Networking.IsHost && World != null && World.NeedsKeys ) World.ReadKeys();
	}
	public void Enqueue( string name, float data, GameObject sender )
	{
		if ( _pending.Count >= 16 || Machine == null || !Machine.Program.Methods.ContainsKey( "OnSignal" ) ) return;
		var entry = new SW2Message();
		entry.Name = SWText.Clip( name,64 );
		entry.Data = data;
		entry.Sender = sender;
		_pending.Add( entry );
	}
	public bool EnqueueData( string name, string group, GameObject sender, SW2Value payload, bool remote )
	{
		if ( _pending.Count>=16 || Machine==null || !Machine.Program.Methods.ContainsKey(remote ? "OnRemote" : "OnDataSignal") ) return false;
		var message = new SW2Message();
		message.Name = SWText.Clip(name,64);
		message.Group = group;
		message.Sender = sender;
		message.Payload = payload.Snapshot();
		message.Remote = remote;
		_pending.Add(message);
		return true;
	}
	SWLink LinkType( char k )
	{
		switch ( k )
		{
			case 's': return SWLink.Text;
			case 'v': case 'a': case '2': return SWLink.Vector;
			case 'e': return SWLink.Entity;
			case 'w': return SWLink.Wire;
			case 'g': return SWLink.Graphics;
			case 'r': return SWLink.Array;
			case 't': return SWLink.Table;
			case 'm': return SWLink.Matrix;
			case 'c': return SWLink.Complex;
			case 'q': return SWLink.Quaternion;
			case '4': return SWLink.Vector4;
			case 'h': return SWLink.Trace;
		}
		return SWLink.Number;
	}
	void BuildPorts()
	{
		_pins = new SWPorts();
		_schema = Schema;
		foreach ( var token in Schema.Split( ' ' ) )
		{
			if ( token.Length < 3 ) continue;
			string name = token.Substring( 2 );
			var kind = LinkType( token[1] );
			if ( token[0] == 'I' ) _pins.Link( name,kind );
			else if ( kind == SWLink.Number ) _pins.Output( name,new SWOutput() );
			else
			{
				_pins.Reference( name,kind );
				if ( !Networking.IsHost ) continue;
				if ( !_adapters.IsValid() )
				{
					_adapters = new GameObject( true,"Wire typed outputs" );
					_adapters.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
					_adapters.NetworkMode = NetworkMode.Never;
				}
				var pin = _pins.Outputs[_pins.Outputs.Count-1];
				if ( kind == SWLink.Text ) pin.Provider = _adapters.AddComponent<SWTextSource>();
				else if ( kind == SWLink.Entity ) pin.Provider = _adapters.AddComponent<SW2EntityPin>();
				else if ( kind == SWLink.Vector ) pin.Provider = _adapters.AddComponent<SW2VectorPin>();
				else if ( kind == SWLink.Array ) pin.Provider = _adapters.AddComponent<SW2ArrayPin>();
				else pin.Provider = _adapters.AddComponent<SW2TypedPin>();
			}
		}
		_pins.Reference( "Wirelink",SWLink.Wire );
		_pins.Number( "Restart" );
		_pins.Number( "Pause" );
		_pins.Output( "Fault",_fault );
	}
	public override SWPorts Pins()
	{
		if ( _pins == null || _schema != Schema ) BuildPorts();
		return _pins;
	}
	public void Receive( string name, float value, bool pressed, Component source )
	{
		if ( name == "Restart" ) { if ( pressed ) _restart = true; return; }
		if ( name == "Pause" ) { _hold = value > 0f; return; }
		if ( Machine == null ) return;
		int i = Machine.Find( name );
		if ( i < 0 || Machine.Program.Fields[i].Mode != "Input" ) return;
		if ( Machine.Program.Fields[i].Kind == "n" ) Machine.InputValue( i,SW2Math.N(value) );
		else _references[name] = source;
	}
	void SampleLinks()
	{
		foreach ( var name in _references.Keys )
		{
			var src = _references[name];
			int i = Machine.Find( name );
			if ( i < 0 ) continue;
			string kind = Machine.Program.Fields[i].Kind;
			var v = SW2Value.Zero( kind );
			if ( src.IsValid() && src.Active )
			{
				if ( src is SW2TypedPin typed && typed.Value != null )
				{
					if ( typed.Value.EqualContents(Machine.Fields[i]) ) continue;
					v = typed.Value.Snapshot();
				}
				else if ( kind == "r" && src is SW2ArrayPin output && output.ArrayValue != null )
				{
					if ( output.ArrayValue.EqualContents(Machine.Fields[i]) ) continue;
					v = output.ArrayValue.Snapshot();
				}
				else if ( kind == "r" && src is SWArray array )
				{
					for ( int j=0; j<Math.Min(128,array.CountUsed); j++ )
						v.Items.Store(j.ToString(),SW2Math.N(array.Read(j+1)),true);
				}
				else if ( kind == "w" ) v.Link = src as SWDevice;
				if ( kind == "e" ) v.Object = Resolve( src as SWDevice );
				if ( src is SWTextSource text ) v.S = SWText.Clip( text.Text,1024 );
				if ( src is SWVectorSource vec ) v.V = kind == "2" ? new Vector3( vec.Sample.x,vec.Sample.y,0 ) : vec.Sample;
			}
			Machine.InputValue( i,v );
		}
	}
	void Publish( bool clear )
	{
		if ( _pins == null ) return;
		foreach ( var pin in _pins.Outputs )
		{
			if ( pin.Port == _fault || pin.Name == "Wirelink" ) continue;
			int i = Machine == null ? -1 : Machine.Find( pin.Name );
			var value = clear || i < 0 ? null : Machine.Fields[i];
			if ( pin.Port != null ) Send( pin.Port,value == null ? 0f : value.N );
			else if ( pin.Provider.IsValid() )
			{
				if ( pin.Provider is SW2TypedPin typed ) typed.Set(value);
				if ( pin.Provider is SW2ArrayPin output ) output.Set(value);
				if ( pin.Provider is SWTextSource text ) text.Text = value == null ? "" : value.S;
				if ( pin.Provider is SW2VectorPin vector ) vector.Set( value == null ? Vector3.Zero : value.V );
				if ( pin.Provider is SW2EntityPin entity ) entity.Value = value == null ? null : value.Object;
			}
		}
		Send( _fault,Problem == "" ? 0f : 1f );
	}
	void Shutdown()
	{
		if ( Machine == null || Machine.Stopping ) return;
		Machine.Stopping = true;
		Machine.RefreshQuota();
		Machine.Spent = 0;
		try { Machine.Fire( "OnStop" ); }
		catch ( Exception ex ) { Log.Warning( "E2 stop failed " + ex.Message ); }
		finally { World.Close(); }
	}
	public bool Upload( string source, bool save = true )
	{
		if ( !Networking.IsHost ) return false;
		var program = new SW2Compiler();
		if ( !program.Compile( source ) || !program.Bind() )
		{
			if ( Machine == null ) { Problem = program.Error; Status = Problem; }
			return false;
		}
		Install( program,source,save );
		return true;
	}
	public void Install( SW2Compiler program, string source, bool save )
	{
		if ( !Networking.IsHost || !program.Bind() ) return;
		var previous = Machine;
		var oldLinks = previous == null ? null : World.Links;
		Shutdown();
		if ( save )
		{
			var storage = GameObject.GetOrAddComponent<SW2Source>();
			storage.Flags |= ComponentFlags.NotNetworked;
			storage.Program = source;
			Revision++;
		}
		bool changed = Schema != program.Schema;
		Schema = program.Schema;
		if ( changed && _adapters.IsValid() ) { _adapters.Destroy(); _adapters = null; }
		bool rebind = previous == null || changed;
		if ( rebind ) _references.Clear();
		Cells = new float[256];
		_pending.Clear();
		_players.Clear();
		_restart = false;
		if ( rebind ) _hold = false;
		Paused = false;
		LastMilliseconds=0;
		DeferredSteps=0;
		_user = null;
		_watched = null;
		_playerPoll = 0f;
		_label = 0f;
		Problem = "";
		World = new SW2World();
		World.Init( this,program,oldLinks );
		HasUse = program.Methods.ContainsKey( "OnUse" );
		Contacts(program.Methods.ContainsKey("OnTouch"));
		Listen(program);
		Machine = new SW2Runtime();
		Machine.Init( program,World );
		Pins();
		Publish( true );
		if ( !rebind )
		{
			// A restart preserves wire levels, including a held Pause. Local
			// fields start fresh and no cable enumeration is needed.
			foreach ( var f in program.Fields )
				if ( f.Mode == "Input" ) Machine.InputValue( f.Slot,previous.Fields[previous.Find(f.Name)] );
			return;
		}
		// Cables retain actual pin references. Reconcile only the two ends of
		// this chip and keep routing, bend points and unchanged port names.
		var cables = new List<SWCable>();
		foreach ( var c in Scene.GetAllComponents<SWCable>() )
			if ( c.Target == this || (changed && c.Source == this) ) cables.Add( c );
		foreach ( var c in cables ) if ( c.IsValid() ) c.Rebind();
	}
	public void Control( string action )
	{
		if ( action == "Pause" ) Paused = !Paused;
		if ( action == "Restart" ) _restart = true;
	}
	void Events( float dt )
	{
		World.Storage.Update(Machine,dt);
		if ( _listener.IsValid() )
		{
			if ( SWLimits.On("ext_Player") ) _listener.Deliver(Machine);
			else _listener.Clear();
		}
		TouchEvents();
		if ( _user.IsValid() ) Machine.Fire( "OnUse","",SW2Value.Entity( _user.GameObject ) );
		_user = null;
		foreach ( var key in World.Pressed ) Machine.Fire( "OnKey",key );
		World.Pressed.Clear();
		int messages = _pending.Count;
		for ( int i = 0; i < messages; i++ )
		{
			var item = _pending[0];
			_pending.RemoveAt( 0 );
			if ( !SWLimits.On(item.Payload == null ? "ext_Signal" : "ext_DataSignal") ) continue;
			Machine.Sender = item.Sender;
			if ( item.Payload == null ) Machine.Fire( "OnSignal",item.Name,null,item.Data );
			else
			{
				World.Links.Delivery = item;
				if ( item.Remote ) Machine.Fire("OnRemote","",SW2Value.Entity(item.Sender));
				else Machine.Fire("OnDataSignal",item.Name);
				World.Links.Delivery = null;
			}
		}
		var methods = Machine.Program.Methods;
		if ( methods.ContainsKey( "OnDamage" ) && Support.IsValid() )
		{
			var prop = Support.GetComponentInParent<Prop>();
			if ( prop.IsValid() )
			{
				if ( prop == _watched && _health > prop.Health ) Machine.Fire( "OnDamage","",SW2Math.N( _health-prop.Health ) );
				_watched = prop;
				_health = prop.Health;
			}
		}
		_playerPoll -= dt;
		if ( _playerPoll > 0 || !(methods.ContainsKey( "OnPlayerConnect" ) || methods.ContainsKey( "OnPlayerDisconnect" )) || !SWLimits.On("ext_Player") ) return;
		_playerPoll = 0.5f;
		var seen = new Dictionary<Connection,GameObject>();
		foreach ( var connection in Connection.All )
		{
			var pl = Player.FindForConnection(connection);
			if ( pl.IsValid() )
			{
				seen[connection] = pl.GameObject;
				if ( !Machine.First && !_players.ContainsKey(connection) ) Machine.Fire("OnPlayerConnect","",SW2Value.Entity(pl.GameObject));
			}
			else if ( _players.ContainsKey(connection) ) seen[connection] = _players[connection];
		}
		foreach ( var old in _players.Keys )
			if ( !seen.ContainsKey(old) ) Machine.Fire("OnPlayerDisconnect","",SW2Value.Entity(_players[old]));
		_players = seen;
	}
	System.Diagnostics.Stopwatch _time = new System.Diagnostics.Stopwatch();
	public double LastMilliseconds;
	public int DeferredSteps;
	protected override void Step( float dt )
	{
		try
		{
			if ( Machine == null && Problem == "" ) Upload( SourceCode,false );
			if ( _restart && Machine != null ) Install( Machine.Program,SourceCode,false );
			if ( Machine == null || Problem != "" ) { Send( _fault,1f ); return; }
			World.Update( dt );
			if ( !Paused && !_hold )
			{
				var budget=SW2Budget.Current(Scene);
				var owner=World.Creator();
				if ( !budget.Available(owner) )
				{
					DeferredSteps++;
					return;
				}
				_time.Restart();
				try
				{
					SampleLinks();
					Machine.RefreshQuota();
					Machine.Begin( dt );
					World.Links.Graphics.Events(Machine);
					Events( dt );
					Machine.End();
				}
				finally
				{
					_time.Stop();
					LastMilliseconds=_time.Elapsed.TotalMilliseconds;
					budget.Record(owner,LastMilliseconds);
				}
				_restart = Machine.Restart;
				Problem = Machine.Error;
				if ( Problem != "" ) { World.Close(); Contacts(false); Listen(null); }
				Publish( Problem != "" );
			}
			_label -= dt;
			if ( _label <= 0f || Problem != "" )
			{
				_label = 0.25f;
				string info = World.Overlay == "" ? Machine.Spent + " ops" : World.Overlay;
				Status = Problem != "" ? Problem : World.Title + "\n" + (Paused || _hold ? "Paused" : info);
			}
		}
		catch ( Exception ex )
		{
			Problem = "Line " + (Machine == null ? 0 : Machine.Line) + "  Device error";
			Log.Warning( Problem + " " + ex.Message );
			Status = Problem;
			if ( World != null ) World.Close();
			Contacts(false);
			Listen(null);
			Publish( true );
		}
	}
	protected override void OnUpdate() { Show( Status ); }
	protected override void ReleaseOutputs()
	{
		Shutdown();
		Contacts(false);
		Listen(null);
		Problem = "";
		Publish( true );
		Machine = null;
		World = null;
		_references.Clear();
	}
	protected override void OnDestroy()
	{
		if ( _adapters.IsValid() ) _adapters.Destroy();
	}
	SoundHandle[] _sounds = new SoundHandle[4];
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Audio( int index, string op, string path, float value )
	{
		if ( index < 0 || index >= 4 ) return;
		var sound = _sounds[index];
		if ( op == "play" )
		{
			if ( sound.IsValid() ) sound.Stop();
			_sounds[index] = Sound.Play( path,WorldPosition );
			return;
		}
		if ( !sound.IsValid() ) return;
		if ( op == "soundvolume" ) sound.Volume = Math.Clamp(value,0f,1f);
		else if ( op == "soundpitch" ) sound.Pitch = Math.Clamp(value/100f,0.25f,4f);
		else sound.Stop();
	}
}
