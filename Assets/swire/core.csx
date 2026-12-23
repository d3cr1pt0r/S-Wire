// A signal delivery only writes an input. Emission is owned by the host fixed step,
// so a feedback wire can never recurse through the circuit on the call stack.
public class SWDevice : Component
{
	public static SWDevice AtHit( GameObject hit )
	{
		var device = hit.GetComponentInParent<SWDevice>();
		if ( device.IsValid() && !(device is SWServo loose && !loose.Mounted) ) return device;
		var mounted = SWServo.Find( hit );
		return mounted.IsValid() ? mounted : device;
	}

	[Property, Hide] public TextRenderer Display { get; set; }
	[Property, Hide] public GameObject Support { get; set; }
	[Property, ClientEditable, Title( "Label" )] public string Caption { get; set; } = "";

	// Keep models from old saves until a new preset is applied.
	[Sync( SyncFlags.FromHost ), Property, Hide] public string CustomModel { get; set; } = "";
	string _lastCustom;
	[Sync( SyncFlags.FromHost ), Property, ClientEditable, Hide] public int Housing { get; set; }
	[Property, Hide] public int DefaultHousing { get; set; }
	public int BodyId => this is SWBeacon ? SWModel.Beacon : SWModel.Select( Housing, DefaultHousing, this is SWIndicator, this is SWRenderScreen );
	SWModel _body;
	protected ModelRenderer HousingRenderer => _body == null ? null : _body.Case;
	int _lastHousing;
	bool _ready;
	public SWScreenFit ScreenFace;
	public SWGpuSwitcher Projector { get; set; }
	public void FitScreen( SWScreenFit fit )
	{
		ScreenFace=fit;
		fit.Apply(this);
	}
	// Old saves have the generic case and a text face. Leave purpose-built
	// displays and interactive surfaces intact.
	void UpgradeCase()
	{
		var box = GetComponent<BoxCollider>(true);
		if ( !box.IsValid() || box.Scale.x != 14 || !Display.IsValid() ) return;
		if ( this is SWScreen || this is SWLcd || this is SWTextScreen || this is SWTyping || this is SWInteractive && !(this is SWButtonBase) ) return;
		DefaultHousing = this is SWDynamicButton ? 250 : this is SWButton ? 136 : this is SW2Chip ? 54 :
			this is SWGate ? 43 : this is SWValue ? 70 : this is SWRelay ? 71 : 42;
		foreach ( var child in GameObject.Children )
			if ( child.Name == "Case" || child.Name == "Stripe" || child.Name == "Glass" ) child.Enabled = false;
		if ( Display.IsValid() && DefaultHousing < 100 )
		{
			Display.Enabled = false;
			Display = null;
		}
	}
	public void RefreshBody()
	{
		if ( !_ready )
		{
			int preset=SWScreenFit.Preset(this);
			if ( preset!=0 ) DefaultHousing=preset;
		}
		if ( SWScreenFit.Known(DefaultHousing) )
		{
			if ( this is SWLcd lcd ) lcd.ResizeCase();
			else if ( this is SWScope scope ) { scope.RefreshPanel(); FitScreen(SWScreenFit.Fixed(BodyId)); }
			else if ( this is SWConsole console ) console.ResizeCase();
			else if ( this is SWDigital digital ) digital.ResizeCase();
			else if ( this is SWTablet tablet ) tablet.ResizeCase();
			else if ( !_ready || _lastHousing!=Housing ) FitScreen(SWScreenFit.Fixed(BodyId));
			_ready=true; _lastHousing=Housing; _lastCustom=CustomModel;
			return;
		}
		if ( _ready && _lastHousing == Housing && _lastCustom == CustomModel ) return;
		// These prefabs originally used a generic casing or a fixed handle.
		if ( this is SWDiskLock ) DefaultHousing = SWDiskLock.Spindle;
		if ( this is SWTurret ) DefaultHousing = 400;
		if ( this is SWLever ) DefaultHousing = 424;
		if ( !_ready && DefaultHousing == 0 ) UpgradeCase();
		_ready = true;
		_lastHousing = Housing;
		_lastCustom = CustomModel;
		int id = BodyId;
		if ( id == 0 || !(this is SWDisk || this is SWDiskLock) && !GetComponent<BoxCollider>(true).IsValid() ) return;
		if ( this is SWLever lever && lever.Handle.IsValid() )
		{
			foreach ( var child in lever.Handle.GameObject.Children )
				if ( child.Name == "Valve" ) child.GetComponent<ModelRenderer>().Model = SWModel.Stock(id);
			return;
		}
		if ( _body != null ) _body.Destroy();
		_body = new SWModel();
		_body.Create( GameObject, id, CustomModel, this is SWThrust, this is SWIndicator, this is SWRenderCamera );
		if ( this is SWDisk disk ) { disk.FitBody(); return; }
		if ( this is SWDiskLock ) return;
		var size = _body.Dimensions;
		var box = GetComponent<BoxCollider>(true);
		box.Scale = size;
		box.Center = _body.Center;
		OnHousingChanged( box );
		AnimateBody( _body, 1f );
	}
	protected Vector3 HousingOutlet => _body.Outlet;
	protected virtual void OnHousingChanged( BoxCollider box ) {}
	protected virtual void AnimateBody( SWModel model, float dt ) {}
	// Enumeration only builds the cache. Devices that retire ports reconcile
	// their cables separately when the host commits an edit.
	SWPorts _pins;
	int _layout;
	protected virtual int Layout => 0;
	bool _exposeWirelink;
	[Property, Hide, Sync( SyncFlags.FromHost )] public bool ExposeWirelink
	{
		get => _exposeWirelink;
		set
		{
			if ( value == _exposeWirelink ) return;
			var previous = !value && TracksOutputChanges && Networking.IsHost && GameObject.IsValid() && Active ? Pins() : null;
			_exposeWirelink = value;
			if ( previous != null ) OutputsChanged( previous );
		}
	}
	public int PortLayout => ExposeWirelink ? ~Layout : Layout;

	// Opt in per direction by providing a host-synced revision map. A static
	// device needs neither a map nor its network traffic.
	public virtual NetDictionary<string, int> RetiredInputs { get; set; }
	public virtual NetDictionary<string, int> RetiredOutputs { get; set; }
	public bool TracksInputChanges => RetiredInputs != null;
	public bool TracksOutputChanges => RetiredOutputs != null;
	public int InputRevision( string name ) => TracksInputChanges && RetiredInputs.ContainsKey( name ) ? RetiredInputs[name] : 0;
	public int OutputRevision( string name ) => TracksOutputChanges && RetiredOutputs.ContainsKey( name ) ? RetiredOutputs[name] : 0;
	protected void InputsChanged( SWPorts previous ) => SWCable.ReconcileInputs( this, previous, RetiredInputs );
	protected virtual void OutputsChanged( SWPorts previous ) => SWCable.ReconcileOutputs( this, previous, RetiredOutputs );
	protected virtual void CommitPorts( SWPorts previous )
	{
		if ( TracksInputChanges ) InputsChanged( previous );
		if ( TracksOutputChanges ) OutputsChanged( previous );
	}

	// Snapshot only active host bindings. An inactive prefab has no committed wiring.
	SWPorts _configurationStart;
	public void BeginConfiguration()
	{
		if ( TracksInputChanges || TracksOutputChanges ) _configurationStart = BeforePortEdit();
	}
	public void EndConfiguration()
	{
		var previous = _configurationStart;
		_configurationStart = null;
		if ( previous != null && previous != Pins() ) CommitPorts( previous );
	}
	protected SWPorts BeforePortEdit() => _configurationStart == null && Networking.IsHost && GameObject.IsValid() && Active ? Pins() : null;

	// Host cable bindings, independent of signal levels. Zero is a valid signal.
	HashSet<string> _connections;
	public bool Wired( string name ) => _connections != null && _connections.Contains( name );
	public virtual void WireChanged( string name, bool connected )
	{
		if ( connected )
		{
			if ( _connections == null ) _connections = new HashSet<string>();
			_connections.Add( name );
		}
		else if ( _connections != null ) _connections.Remove( name );
	}

	public virtual SWPorts Pins()
	{
		if ( _pins == null || _layout != PortLayout )
		{
			_layout = PortLayout;
			_pins = new SWPorts();
			DefinePorts( _pins );
			if ( ExposeWirelink ) _pins.Reference( "Wirelink", SWLink.Wire );
		}
		return _pins;
	}

	public void Route( SWPorts ports ) { DefinePorts( ports ); }
	protected virtual void DefinePorts( SWPorts p ) {}
	public virtual string DeviceName => "Wire";
	// Direct tool links survive settings edits. Support stays the physical mounting point.
	[Property, Hide] public List<GameObject> DirectLinks { get; set; }
	public GameObject LinkedObject => DirectLinks != null && DirectLinks.Count > 0 && DirectLinks[0].IsValid() ? DirectLinks[0] : null;
	public GameObject LinkedOrSupport => LinkedObject ?? Support;

	public bool AcceptLink( GameObject obj )
	{
		if ( !obj.IsValid() || obj == GameObject && !(this is SWWaypoint) || obj.Scene != Scene || obj.GetComponentInParent<Player>().IsValid() ) return false;
		if ( this is SWWaypoint ) return obj.GetComponentInParent<SWWaypoint>().IsValid();
		if ( this is SWBeacon ) return SWBeacon.Provider( obj ).IsValid();
		if ( this is SWGpuSwitcher ) return SWGpuSwitcher.Supports( obj.GetComponentInParent<SWDevice>() );
		if ( this is SWRenderScreen ) return obj.GetComponentInParent<CameraFeed>().IsValid();
		if ( this is SWCameraControl || this is SWGraphicsHud || this is SWHudIndicator || this is SWSeatControl || this is SWTextEntry )
			return obj.GetComponentInParent<BaseChair>().IsValid() || obj.GetComponentInChildren<BaseChair>().IsValid();
		if ( this is SWVehicle ) return obj.GetComponentInParent<FourWheelVehicle>().IsValid() || obj.GetComponentInChildren<FourWheelVehicle>().IsValid();
		if ( this is SWFreezer || this is SWBuoyancy || this is SWClutch ) return obj.GetComponentInParent<Rigidbody>().IsValid();
		return this is SWDamage || this is SWMarker || this is SWMarkerList || this is SWHolo || this is SWDetonator;
	}
	public GameObject ChairForLink( GameObject obj ) => SWChairLinks.Closest(this,obj);
	public bool LinkVehicle( GameObject obj )
	{
		if ( !Networking.IsHost || DirectLinks!=null && DirectLinks.Count>=128 ) return false;
		var chair=ChairForLink(obj);
		if ( !chair.IsValid() ) return false;
		if ( DirectLinks==null ) DirectLinks=new List<GameObject>();
		if ( DirectLinks.Contains(chair) ) return false;
		DirectLinks.Add(chair);
		return true;
	}
	public bool ToggleLink( GameObject obj )
	{
		if ( this is SWGraphicsHud || this is SWCameraControl ) return LinkVehicle(obj);
		if ( !AcceptLink(obj) || this is SWClutch ) return false;
		if ( this is SWWaypoint waypoint )
		{
			waypoint.SetNext( obj.GetComponentInParent<SWWaypoint>() );
			return true;
		}
		if ( this is SWBeacon beacon )
		{
			beacon.LinkBeacon( SWBeacon.Provider( obj ) );
			return true;
		}
		if ( this is SWGpuSwitcher )
		{
			DirectLinks = new List<GameObject> { obj.GetComponentInParent<SWDevice>().GameObject };
			return true;
		}
		if ( this is SWMarkerList list )
		{
			if ( !list.Items.Remove(obj) && list.Items.Count < 128 ) list.Items.Add(obj);
			return true;
		}
		if ( DirectLinks == null ) DirectLinks = new List<GameObject>();
		if ( DirectLinks.Remove(obj) )
		{
			if ( this is SWHolo removed ) removed.RefreshFrame();
			return true;
		}
		if ( !(this is SWCameraControl || this is SWGraphicsHud || this is SWHudIndicator || this is SWFreezer || this is SWBuoyancy || this is SWDamage || this is SWExit) ) DirectLinks.Clear();
		if ( DirectLinks.Count >= 128 ) return false;
		DirectLinks.Add(obj);
		if ( this is SWHolo emitter ) emitter.RefreshFrame();
		return true;
	}
	public virtual GameObject Marked => Support;
	// Shared by Ranger, the laser receiver and turret. A miss also replaces
	// the previous sample, independently of any latched HitEntity output.
	public GameObject TraceEntity { get; private set; }
	public Vector3 TracePosition { get; private set; }
	public Vector3 TraceNormal { get; private set; }
	public float TraceDistance { get; private set; }
	protected void SetTrace( GameObject entity, Vector3 position, Vector3 normal, float distance )
	{
		TraceEntity = entity;
		TracePosition = position;
		TraceNormal = normal;
		TraceDistance = distance;
	}
	public virtual List<GameObject> Entities => null;
	public virtual GameObject EntityAt( int slot ) => Marked;
	public virtual List<float> NumericArray => null;
	// s&box identifies objects with GUIDs. Keep numeric wire handles exactly
	// representable in a float. Use object references for identity and permissions.
	public static int EntityNumber( GameObject obj )
	{
		if ( !obj.IsValid() ) return 0;
		return 1 + (obj.Id.GetHashCode() & 0x00ffffff);
	}
	public virtual Vector3 PositionAt( int slot )
	{
		var obj = EntityAt( slot );
		return obj.IsValid() ? obj.WorldPosition : Vector3.Zero;
	}
	bool _resolving;
	public static GameObject Resolve( SWDevice source ) => source.IsValid() && source.Active ? source.ResolveMarked() : null;
	public GameObject ResolveMarked()
	{
		// Seat and vehicle references can form a loop while the player is rewiring.
		if ( _resolving ) return null;
		_resolving = true;
		try
		{
			var obj = Marked;
			return obj.IsValid() ? obj : null;
		}
		finally { _resolving = false; }
	}

	public bool CanChange( GameObject obj )
	{
		if ( !obj.IsValid() || obj.Scene != Scene || obj.GetComponentInParent<Player>() != null || ToolMode.IsWorldObject( obj ) ) return false;
		var own = GetComponentInParent<Ownable>();
		if ( own == null ) return obj.GetComponentInParent<Ownable>() == null;
		return own.Owner != null && OwnableExtensions.HasAccess( obj, own.Owner );
	}

	public bool SharesOwner( GameObject obj )
	{
		if ( !obj.IsValid() ) return false;
		var a = GetComponentInParent<Ownable>();
		var b = obj.GetComponentInParent<Ownable>();
		if ( a == null || b == null ) return a == null && b == null;
		return a.Owner != null && a.Owner == b.Owner;
	}

	public Rigidbody ControlledBody( SWDevice marker )
	{
		var obj = marker.IsValid() ? Resolve( marker ) : Support;
		if ( !CanChange( obj ) ) return null;
		var body = obj.GetComponentInParent<Rigidbody>();
		return body.IsValid() && !body.IsProxy && CanChange( body.GameObject ) ? body : null;
	}

	protected virtual float AimRange => -1f;
	protected virtual Color LaserColor => new Color( 1f, 0.12f, 0.035f );
	protected virtual bool LaserEnabled => false;
	protected virtual Vector3 BeamOrigin => WorldPosition;
	[Sync( SyncFlags.FromHost )] public Vector3 BeamOffset { get; private set; }
	SWLine _laser;
	float _beamWait;
	protected void AimHit( Vector3 end )
	{
		if ( LaserEnabled ) BeamOffset = WorldTransform.PointToLocal( end );
		_beamWait = 0.05f;
	}
	void UpdateLaser( float dt )
	{
		if ( Networking.IsHost )
		{
			_beamWait -= dt;
			if ( !LaserEnabled ) BeamOffset = Vector3.Zero;
			else if ( _beamWait <= 0f && AimRange >= 0f ) TraceUp( AimRange );
		}
		if ( BeamOffset == Vector3.Zero || !LaserEnabled )
		{
			if ( _laser != null ) { _laser.Clear(); _laser = null; }
			return;
		}
		if ( _laser == null ) _laser = new SWLine();
		_laser.Draw( BeamOrigin, WorldTransform.PointToWorld( BeamOffset ), null, null, LaserColor, 0.14f );
	}

	public SceneTraceResult TraceUp( float length )
	{
		var hit = Scene.Trace.FromTo( WorldPosition, WorldPosition + WorldRotation.Up * SWMath.Limit( length, 0f, 8192f ) )
			.IgnoreGameObjectHierarchy( GameObject ).Run();
		AimHit( hit.EndPosition );
		return hit;
	}

	protected Connection SpawnOwner()
	{
		var own = GetComponentInParent<Ownable>();
		return own.IsValid() ? own.Owner : null;
	}
	public string EffectiveCaption => this is SWHudIndicator gauge ? gauge.DisplayCaption : Caption;
	public string SignalDisplayName => SWText.Clip( string.IsNullOrWhiteSpace( EffectiveCaption ) ? DeviceName : EffectiveCaption, 40 );

	[Rpc.Host]
	public void ReportEgpSize( int width, int height )
	{
		if ( this is SWGraphicsHud || this is SW2Chip )
			Scene.GetSystem<SWEgpViews>().Report(Rpc.Caller,width,height);
	}

	[Rpc.Host]
	public void WatchTip( int serial, bool enabled )
	{
		Scene.GetSystem<SWWorldTips>().Watch( Rpc.Caller, this, serial, enabled );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void ReceiveTip( int serial, string text )
	{
		Scene.GetSystem<SWWorldTips>().Receive( this, serial, text );
	}

	// Each peer creates exactly one local listener for this enabled device.
	Component _adapter;
	protected virtual Component CreateAdapter() => null;

	protected override void OnStart()
	{
		// Upgrade only the original rigid placement weld. Devices may also
		// own working joints, and loose placements retain a Support reference.
		if ( !Networking.IsHost || !Support.IsValid() ) return;
		var body = Support.GetComponentInParent<Rigidbody>();
		if ( !body.IsValid() ) return;
		// Earlier prop mounts already have a disposable joint child but lack
		// the contact restriction. Leave Sandbox and E2 welds alone.
		if ( !(this is SWThrust) )
		{
			foreach ( var child in GameObject.Children )
			{
				if ( child.Name != SWPlacement.WeldHostName || !child.Tags.Has("constraint") ) continue;
				var weld = child.GetComponent<FixedJoint>(true);
				if ( !weld.IsValid() || weld.Body != body.GameObject || child.GetComponent<SWWorldWeldContacts>(true).IsValid() ) continue;
				child.AddComponent<SWWorldWeldContacts>();
				if ( GameObject.Network.Active ) GameObject.Network.Refresh();
				break;
			}
		}
		foreach ( var old in GetComponents<FixedJoint>() )
		{
			if ( old.Body != body.GameObject || old.Attachment != Joint.AttachmentMode.LocalFrames ||
				old.EnableCollision || old.AngularFrequency != 0f || old.LinearFrequency != 0f ) continue;
			var joint = SWPlacement.CreatePlacementWeld( GameObject, old.Body, old.LocalFrame1, old.LocalFrame2 );
			old.Destroy();
			if ( this is SWThrust thrust ) thrust.AttachTo( joint );
			if ( GameObject.Network.Active ) GameObject.Network.Refresh();
			break;
		}
	}

	// World tools can query the renderer immediately after cloning, before the first tick.
	protected override void OnEnabled()
	{
		if ( !_adapter.IsValid() ) _adapter = CreateAdapter();
		if ( _adapter.IsValid() )
		{
			_adapter.Flags |= ComponentFlags.NotNetworked | ComponentFlags.NotSaved | ComponentFlags.NotCloned | ComponentFlags.Hidden;
			_adapter.Enabled = true;
		}
		if ( this is SWDisk || this is SWDiskLock || GetComponent<BoxCollider>(true).IsValid() ) RefreshBody();
	}

	protected override void OnFixedUpdate()
	{
		if ( !_ready || Housing != _lastHousing || CustomModel != _lastCustom ) RefreshBody();
		if ( Networking.IsHost )
		{
			if ( DirectLinks != null && !(this is SWClutch) )
				for ( int i=DirectLinks.Count-1; i>=0; i-- ) if ( !DirectLinks[i].IsValid() ) DirectLinks.RemoveAt(i);
			Step( Time.Delta );
		}
		if ( LaserEnabled || _laser != null || BeamOffset != Vector3.Zero ) UpdateLaser( Time.Delta );
		if ( _body != null && DefaultHousing >= 100 && DefaultHousing < 300 ) AnimateBody( _body, Time.Delta );
	}

	protected override void OnDisabled()
	{
		if ( _adapter.IsValid() )
		{
			_adapter.Enabled = false;
			_adapter.Destroy();
		}
		_adapter = null;
		if ( _body != null ) _body.Destroy();
		_body = null;
		if ( _laser != null ) { _laser.Clear(); _laser = null; }
		_ready = false;
		if ( Networking.IsHost ) ReleaseOutputs();
	}

	protected virtual void Step( float dt ) {}
	protected virtual void ReleaseOutputs() {}

	public bool AcceptsWriteFrom( SWDevice writer )
	{
		var ownable = writer.GetComponentInParent<Ownable>();
		if ( ownable == null ) return GetComponentInParent<Ownable>() == null;
		return ownable.Owner != null && OwnableExtensions.HasAccess( GameObject, ownable.Owner );
	}

	protected void Send( SWOutput port, float value )
	{
		if ( port != null ) port.Emit( this, SWMath.Clean( value ) );
	}

	protected void Show( string text, float scale = 0.035f )
	{
		if ( Display == null || Display.Text == text ) return;
		if ( ScreenFace!=null )
		{
			Display.Text=text;
			SWScreenFit.FitText(Display,this is SWLcd,Projector.IsValid() ? Projector.Face.Size : ScreenFace.Face);
			return;
		}
		int rows = 1;
		int width = 1;
		int column = 0;
		for ( int i = 0; i < text.Length; i++ )
		{
			if ( text[i] == '\n' ) { rows++; column = 0; }
			else width = Math.Max( width, ++column );
		}
		Display.Scale = MathF.Min( scale, MathF.Min( 0.45f / width, 0.15f / rows ) );
		Display.Text = text;
	}
}

public class SWNumber : SWDevice
{
	public SWOutput Out { get; set; } = new SWOutput();

	[Sync( SyncFlags.FromHost )] public float Reading { get; private set; }

	float _sampleIn;
	protected override void Step( float dt )
	{
		float value = SWMath.Clean( Evaluate( dt ) );
		Send( Out, value );
		_sampleIn -= dt;
		if ( _sampleIn <= 0f )
		{
			_sampleIn = 0.1f;
			Reading = value;
		}
	}

	protected override void ReleaseOutputs()
	{
		Send( Out, 0f );
		Reading = 0f;
	}

	public virtual float Evaluate( float dt ) => 0f;

	float _refreshIn;
	protected override void OnUpdate()
	{
		if ( !Display.IsValid() ) return;
		_refreshIn -= Time.Delta;
		if ( _refreshIn > 0f ) return;
		_refreshIn = 0.1f;
		Show( SignalDisplayName + "\n" + SWMath.Format( Reading ) );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Output( "Out", Out );
	}
}

public class SWMath
{
	public static float Clean( float n ) => float.IsFinite( n ) ? n : 0f;
	public static float Divide( float a, float b ) => MathF.Abs( b ) < 0.0001f ? 0f : a / b;
	public static string Format( float n ) => n.ToString( "G5" );
	public static float Limit( float n, float lo, float hi ) => MathF.Max( lo, MathF.Min( n, hi ) );
	public static float Wrap( float n, float period )
	{
		float half = period * 0.5f;
		float x = n % period;
		if ( x > half ) return x - period;
		if ( x < -half ) return x + period;
		return x;
	}
}

[Icon( "pin" ), Title( "Wire Value" )]
public sealed class SWValue : SWNumber
{
	[Property, ClientEditable] public float Value { get; set; } = 1f;
	public override string DeviceName => "Value";
	public override float Evaluate( float dt ) => Value;
}

[Icon( "toggle_on" ), Title( "Wire Switch" )]
public sealed class SWSwitch : SWNumber
{
	[Property, ClientEditable] public bool On { get; set; }
	[Property, ClientEditable] public float OnValue { get; set; } = 1f;
	[Property, ClientEditable] public float OffValue { get; set; }
	public void Toggle() { On = !On; }
	public void Set( float value ) { On = value > 0f; }
	public override string DeviceName => "Switch";
	public override float Evaluate( float dt ) => On ? OnValue : OffValue;

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Pulse( "Toggle" ) ) Toggle();
		if ( p.Number( "Set" ) ) Set( p.Value );
	}
}
