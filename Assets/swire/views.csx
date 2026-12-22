// Resolve occupants on the host, deduplicating direct and wired chairs.
public sealed class SWViewers
{
	public SWDevice Seat;
	public SWDevice Seats;
	public bool Linked => Seat.IsValid() || Seats.IsValid();
	void Include( SWDevice device, GameObject obj, HashSet<Connection> ids )
	{
		if ( !device.CanChange( obj ) ) return;
		var chair = obj.GetComponentInParent<BaseChair>();
		if ( !chair.IsValid() ) chair = obj.GetComponentInChildren<BaseChair>();
		if ( !chair.IsValid() || !chair.IsOccupied ) return;
		var driver = chair.GetOccupant();
		if ( driver.IsValid() && driver.Network.Owner != null ) ids.Add( driver.Network.Owner );
	}
	public string Occupants( SWDevice device )
	{
		if ( !Linked && device.DirectLinks == null ) return "";
		var ids = new HashSet<Connection>();
		Collect(device,ids);
		return "|" + string.Join( "|", ids.Select(x=>x.Id.ToString()) ) + "|";
	}
	public void Collect( SWDevice device, HashSet<Connection> ids )
	{
		if ( device.DirectLinks != null ) foreach ( var item in device.DirectLinks ) Include(device,item,ids);
		if ( Seat.IsValid() ) Include( device, SWDevice.Resolve(Seat), ids );
		var seats = Seats.IsValid() && Seats.Active ? Seats.Entities : null;
		for ( int i = 0; seats != null && i < seats.Count && i < 128; i++ ) Include( device, seats[i], ids );
	}
	public static bool Local( string ids )
	{
		return Connection.Local != null && !string.IsNullOrEmpty(ids) && ids.Contains( "|" + Connection.Local.Id.ToString() + "|" );
	}
	public void Ports( SWPorts p, string listName = "Seats" )
	{
		if ( p.Link( "Seat", SWLink.Entity ) ) Seat = p.Source as SWDevice;
		if ( p.Link( listName, SWLink.EntityList ) ) Seats = p.Source as SWDevice;
	}
}

public sealed class SWHudUse : Component, Component.IPressable
{
	public SWDevice Device;
	public bool CanPress( Component.IPressable.Event e ) => Device.IsValid() && Device.Active;
	public bool Press( Component.IPressable.Event e )
	{
		var player = e.Source.GetComponentInParent<Player>();
		if ( !CanPress(e) || !player.IsValid() || player.IsProxy ) return false;
		if ( Device is SWEgpCanvas canvas ) canvas.RequestUse(player);
		if ( Device is SWHudIndicator indicator ) indicator.Toggle();
		return true;
	}
}

// A local panel owns no camera textures. It can be moved without repainting the image.
public sealed class SWWorldImage
{
	GameObject _object;
	WorldPanel _world;
	// Direct mode submits ordered, transparent layers to the world panel.
	// Batch large drawings so one emitter never owns more than eight textures.
	public const int MaxLayers = 8;
	List<Sandbox.UI.Image> _images = new List<Sandbox.UI.Image>();
	List<Texture> _textures = new List<Texture>();
	float _size;
	int _extra;
	Sandbox.UI.Panel _drawing;
	public void SetLayer( int index, Bitmap bitmap )
	{
		if ( index==_images.Count )
		{
			var image = _drawing.AddChild<Sandbox.UI.Image>();
			image.Style.Set("position:absolute; left:0; top:0; width:100%; height:100%; pointer-events:none;");
			var texture = Texture.Create(512,512).WithDynamicUsage().Finish();
			image.Texture = texture;
			_images.Add(image);
			_textures.Add(texture);
		}
		_textures[index].Update(bitmap);
	}
	public void Trim( int count )
	{
		for ( int i=_images.Count-1; i>=count; i-- )
		{
			if ( _images[i].IsValid() ) _images[i].Delete(true);
			_images.RemoveAt(i);
			_textures[i].Dispose();
			_textures.RemoveAt(i);
		}
	}
	public bool Valid => _object.IsValid();
	public void Place( Vector3 position, Rotation rotation, float size, int extra )
	{
		if ( !_object.IsValid() )
		{
			_object = new GameObject( true, "Wire projection" );
			_object.NetworkMode = NetworkMode.Never;
			_object.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
			_world = _object.AddComponent<WorldPanel>();
			var root = _world.GetPanel();
			root.Style.Set( "width:100%; height:100%; overflow:hidden; pointer-events:none;" );
			_drawing = root.AddChild<Sandbox.UI.Panel>();
			_size = 0f;
		}
		_object.WorldPosition = position;
		_object.WorldRotation = rotation * Rotation.LookAt( Vector3.Up, Vector3.Forward );
		if ( size == _size && extra == _extra ) return;
		_size = size;
		_extra = extra;
		// The panel owns the culling bounds. Keep its centered drawing the
		// same physical size when expanding the transparent margin.
		float extent = size + 2f*extra;
		_world.PanelSize = new Vector2( extent * 20f, extent * 20f );
		_world.RenderScale = size * 20f / 512f;
		float side = 100f*size/extent;
		_drawing.Style.Set("position:absolute; overflow:hidden; pointer-events:none;");
		_drawing.Style.Width = _drawing.Style.Height = Sandbox.UI.Length.Percent(side);
		_drawing.Style.Left = _drawing.Style.Top = Sandbox.UI.Length.Percent((100f-side)*0.5f);
	}
	public void Close()
	{
		Trim(0);
		_drawing = null;
		if ( _object.IsValid() ) _object.Destroy();
		_object = null;
	}
}

[Title( "Wire RT Camera" ), Icon( "videocam" )]
public sealed class SWRenderCamera : SWDevice
{
	public override string DeviceName => "RT Camera";
	[Property, ClientEditable] public bool StartActive { get; set; } = true;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range(64,1024)] public int ResolutionWidth { get; set; } = 256;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range(64,1024)] public int ResolutionHeight { get; set; } = 256;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool HDR { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range(1,60)] public float MaxFPS { get; set; } = 15f;
	Texture _target;
	CameraComponent _lens;
	float _nextFrame, _expires;
	int _width, _height;
	bool _hdr;
	void CloseLens()
	{
		if ( _lens.IsValid() )
		{
			_lens.Enabled = false;
			_lens.RenderTarget = null;
			_lens.GameObject.Destroy();
		}
		if ( _target != null ) _target.Dispose();
		_target = null;
		_lens = null;
	}
	// Keep the Sandbox TV feed intact. All Wire screens share a separate on-demand render target.
	public Texture RequestPicture()
	{
		if ( !Live || !Feed.IsValid() || !Active ) return null;
		int width = Math.Clamp(ResolutionWidth,64,1024), height = Math.Clamp(ResolutionHeight,64,1024);
		if ( !_lens.IsValid() || width != _width || height != _height || HDR != _hdr )
		{
			CloseLens();
			_width = width;
			_height = height;
			_hdr = HDR;
			var go = new GameObject(true,"Wire RT lens");
			go.NetworkMode = NetworkMode.Never;
			go.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			go.Parent = GameObject;
			_lens = go.AddComponent<CameraComponent>(false);
			_lens.IsMainCamera = false;
			_lens.RenderExcludeTags.Add("viewmodel");
			_lens.FovAxis = CameraComponent.Axis.Horizontal;
			_lens.ZNear = 1f;
			_target = Texture.CreateRenderTarget("swire_rt",HDR ? ImageFormat.RGBA16161616F : ImageFormat.RGBA8888,new Vector2(width,height),null);
			_lens.RenderTarget = _target;
			_nextFrame = 0;
		}
		_expires = Time.Now + 1f;
		return _target;
	}
	[Property, ClientEditable] public float FieldOfView { get; set; } = 80f;
	[Property, Hide] public CameraFeed Feed { get; set; }
	[Sync( SyncFlags.FromHost )] public float LensFov { get; set; } = 75f;
	[Sync( SyncFlags.FromHost )] public bool Live { get; set; } = true;
	float _active, _fov;
	protected override void Step( float dt )
	{
		Live = Wired("Active") ? _active > 0f : StartActive;
		LensFov = SWMath.Limit( Wired("FOV") ? _fov : FieldOfView, 1f, 150f );
	}
	protected override void OnUpdate()
	{
		if ( !Feed.IsValid() ) return;
		if ( Feed.Enabled != Live ) Feed.Enabled = Live;
		if ( Live ) Feed.UseLensView( LensFov );
		if ( !_lens.IsValid() ) return;
		if ( !Live || Time.Now > _expires ) { CloseLens(); return; }
		_lens.Enabled = Time.Now >= _nextFrame;
		if ( !_lens.Enabled ) return;
		_lens.WorldTransform = Feed.ViewTransform;
		_lens.FieldOfView = LensFov;
		_nextFrame = Time.Now + 1f / SWMath.Limit(MaxFPS,1,60);
	}
	protected override void OnDisabled()
	{
		CloseLens();
		if ( Feed.IsValid() ) Feed.Enabled = false;
		base.OnDisabled();
	}
	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Number( "Active" ) ) _active = p.Value;
		if ( p.Number( "FOV" ) ) _fov = p.Value;
		p.Reference( "Video", SWLink.Video );
		if ( p.Registering ) p.Outputs[0].Provider = Feed;
	}
}

public enum SWMonitorEffect
{
	Normal, Projector, [Title( "Noisy projector" )] NoisyProjector,
	[Title( "Flicker 128" )] Flicker128, [Title( "Flicker 256" )] Flicker256,
	[Title( "Combine display" )] Display, [Title( "Combine interface" )] Interface,
	[Title( "Combine hologram" )] Hologram, [Title( "Security noise" )] Security,
	[Title( "TV noise" )] Television, Scanlines
}

[Title( "Wire RT Screen" ), Icon( "tv" )]
public sealed class SWRenderScreen : SWDevice
{
	public override string DeviceName => "RT Screen";
	[Property, ClientEditable] public bool StartActive { get; set; } = true;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public float RenderRange { get; set; } = 4096f;
	[Sync( SyncFlags.FromHost )] public GameObject SourceCamera { get; set; }
	[Sync( SyncFlags.FromHost )] public Vector3 Crop { get; set; } = Vector3.One;
	[Sync( SyncFlags.FromHost )] public Vector3 Scroll { get; set; }
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	SWMonitorEffect _effect;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Screen effect" )] public SWMonitorEffect Effect
	{
		get => _effect;
		set
		{
			if ( _effect == value || (int)value < 0 || (int)value > 10 ) return;
			var old = BeforePortEdit();
			_effect = value;
			if ( old != null ) InputsChanged( old );
			if ( !UsesColors ) { _first = _second = null; _period = 0.1f; }
			if ( value != SWMonitorEffect.Projector ) _noise = 8;
		}
	}
	protected override int Layout => (int)Effect;
	bool UsesColors => Effect == SWMonitorEffect.Display || Effect == SWMonitorEffect.Hologram;
	SWVectorSource _first, _second;
	float _period = 0.1f, _noise = 8;
	[Sync( SyncFlags.FromHost )] public Vector3 Tint1 { get; set; } = Vector3.One * 0.99f;
	[Sync( SyncFlags.FromHost )] public Vector3 Tint2 { get; set; } = Vector3.One;
	[Sync( SyncFlags.FromHost )] public float Period { get; set; } = 0.1f;
	[Sync( SyncFlags.FromHost )] public float Noise { get; set; } = 8;
	[Property, Hide] public ModelRenderer Lens { get; set; }
	bool _showing;
	CameraFeed _camera;
	float _active, _x, _y, _sx, _sy;
	protected override void Step( float dt )
	{
		var feed = LinkedObject.IsValid() ? LinkedObject.GetComponentInParent<CameraFeed>() : _camera;
		SourceCamera = feed.IsValid() && (Wired("Active") ? _active != 0f : StartActive) ? feed.GameObject : null;
		Tint1 = _first.IsValid() ? SWVectorSource.Read( _first ) : Vector3.One * 0.99f;
		Tint2 = _second.IsValid() ? SWVectorSource.Read( _second ) : Vector3.One;
		Period = _period;
		Noise = _noise;
		Crop = new Vector3( Wired("Scale X") ? SWMath.Limit(_sx,0.05f,10f) : 1f, Wired("Scale Y") ? SWMath.Limit(_sy,0.05f,10f) : 1f, 1f );
		Scroll = new Vector3( SWMath.Limit(_x,-10f,10f), SWMath.Limit(_y,-10f,10f), 0f );
	}
	void Blank()
	{
		if ( !_showing || !Lens.IsValid() ) return;
		Lens.Attributes.Set( "Signal", 0f );
		Lens.Attributes.Set( "Color", Texture.Black );
		_showing = false;
	}

	protected override void OnUpdate()
	{
		// Old saves already contain the same glass mesh without a Lens field.
		if ( !Lens.IsValid() )
		{
			foreach ( var child in GameObject.Children )
			{
				if ( child.Name != "Glass" ) continue;
				Lens = child.GetComponent<ModelRenderer>();
				if ( Lens.IsValid() ) Lens.MaterialOverride = Material.Load( "swire/media/monitor.vmat" );
				break;
			}
			if ( !Lens.IsValid() ) return;
		}
		var feed = SourceCamera.IsValid() ? SourceCamera.GetComponent<CameraFeed>() : null;
		if ( !feed.IsValid() || !feed.Active || !Scene.Camera.IsValid() || (Scene.Camera.WorldPosition - WorldPosition).Length > RenderRange )
		{
			Blank();
			return;
		}
		var source = feed.GetComponent<SWRenderCamera>();
		var picture = source.IsValid() ? source.RequestPicture() : feed.RequestFrame();
		if ( picture == null ) { Blank(); return; }
		_showing = true;
		var screen = Lens.Attributes;
		screen.Set( "Signal", 1f );
		screen.Set( "Color", picture );
		screen.Set( "Effect", (float)(int)Effect );
		screen.Set( "ScaleXY", Crop );
		screen.Set( "ScrollXY", Scroll );
		screen.Set( "Tint1", Tint1 );
		screen.Set( "Tint2", Tint2 );
		screen.Set( "Period", Period );
		screen.Set( "NoiseScale", Noise );
	}
	protected override void OnDisabled() { Blank(); base.OnDisabled(); }
	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Number( "Active" ) ) _active = p.Value;
		if ( p.Link( "Camera", SWLink.Video ) ) _camera = p.Source as CameraFeed;
		if ( p.Number( "Scroll X" ) ) _x = p.Value;
		if ( p.Number( "Scroll Y" ) ) _y = p.Value;
		if ( p.Number( "Scale X" ) ) _sx = p.Value;
		if ( p.Number( "Scale Y" ) ) _sy = p.Value;
		if ( UsesColors || p.Releasing )
		{
			if ( p.Link( "Param Color1", SWLink.Vector ) ) _first = p.Source as SWVectorSource;
			if ( p.Link( "Param Color2", SWLink.Vector ) ) _second = p.Source as SWVectorSource;
			if ( p.Number( "Param ColorPeriod" ) ) _period = p.Releasing ? 0.1f : p.Value;
		}
		if ( (Effect == SWMonitorEffect.Projector || p.Releasing) && p.Number( "Param NoiseScale" ) )
			_noise = p.Releasing ? 8 : p.Value;
	}
}

// Personal visibility and culling preferences never travel with a placed device.
public sealed class SWEmitterOptions
{
	const string Path = "swire-egp-emitters.json";
	static readonly SWEmitterOptions[] Local = new SWEmitterOptions[1];
	bool _draw = true;
	int _extra;
	public static SWEmitterOptions Current()
	{
		if ( Local[0]!=null ) return Local[0];
		var options = new SWEmitterOptions();
		try
		{
			var saved = FileSystem.Data.ReadJsonOrDefault<int[]>(Path,null);
			if ( saved!=null && saved.Length==2 )
			{
				options._draw = saved[0]!=0;
				options._extra = Math.Clamp(saved[1],0,5000);
			}
		}
		catch ( Exception ) { Log.Warning("Could not load EGP emitter preferences."); }
		Local[0]=options;
		return options;
	}
	void Save()
	{
		try { FileSystem.Data.WriteJson(Path,new int[] { _draw ? 1 : 0, _extra }); }
		catch ( Exception ) { Log.Warning("Emitter preferences changed for this session only."); }
	}
	[Property, Title( "Draw emitters for me" )]
	public bool DrawEmitters { get => _draw; set { _draw=value; Save(); } }
	[Property, Title( "Extra emitter draw distance" ), Range(0,5000), Step(1)]
	public int ExtraDistance { get => _extra; set { _extra=Math.Clamp(value,0,5000); Save(); } }
}

public sealed class SWReloadScreens : Sandbox.UI.Label
{
	public SWReloadScreens()
	{
		Text = "Reload all Graphics Screen drawings";
		Style.Set("pointer-events:all; cursor:pointer; padding:6px; color:white; background-color:#193952;");
	}
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		if ( Game.ActiveScene == null ) return;
		foreach ( var screen in Game.ActiveScene.GetAllComponents<SWGraphics>() )
			screen.ReloadDrawing();
		Notices.AddNotice("info","Graphics Screen drawings reloaded.",2f);
	}
}

public sealed class SWReloadEmitters : Sandbox.UI.Label
{
	public SWReloadEmitters()
	{
		Text = "Reload all emitter drawings";
		Style.Set("pointer-events:all; cursor:pointer; padding:6px; color:white; background-color:#193952;");
	}
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		if ( Game.ActiveScene == null ) return;
		foreach ( var emitter in Game.ActiveScene.GetAllComponents<SWGraphicsEmitter>() ) emitter.ReloadDrawing();
		Notices.AddNotice("info","Emitter drawings reloaded.",2f);
	}
}

public sealed class SWEgpHudOptions
{
	const string Path = "swire-egp-hud.json";
	static readonly SWEgpHudOptions[] Local = new SWEgpHudOptions[1];
	bool _notify=true;
	public static SWEgpHudOptions Current()
	{
		if ( Local[0]==null )
		{
			var value=new SWEgpHudOptions();
			try { value._notify=FileSystem.Data.ReadJsonOrDefault<bool>(Path,true); }
			catch ( Exception ) { Log.Warning("Could not read EGP HUD preferences."); }
			Local[0]=value;
		}
		return Local[0];
	}
	[Property, Title("Show connection notices")]
	public bool Notifications
	{
		get => _notify;
		set
		{
			_notify=value;
			try { FileSystem.Data.WriteJson(Path,value); }
			catch ( Exception ) { Log.Warning("EGP HUD notices changed for this session only."); }
		}
	}
}

public sealed class SWEgpHudButton : Sandbox.UI.Label
{
	public bool Unlink;
	public SWEgpHudButton()
	{
		Style.Set("pointer-events:all; cursor:pointer; padding:6px; color:white; background-color:#193952;");
	}
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		if ( Game.ActiveScene==null ) return;
		foreach ( var hud in Game.ActiveScene.GetAllComponents<SWGraphicsHud>() )
		{
			if ( Unlink ) { if ( hud.Visible() ) hud.Disconnect(); }
			else hud.ReloadDrawing();
		}
		if ( !Unlink ) Notices.AddNotice("info","HUD drawings reloaded.",2f);
	}
}
