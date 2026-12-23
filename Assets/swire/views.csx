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

public enum SWRTFilter
{
	[Title( "Pixelated" )] Point, Trilinear, Anisotropic
}

// Count each requested camera once, independent of screen count or update order.
// All lenses use the same render frames, as in Wiremod's PreRender hook.
public sealed class SWRTSchedule
{
	double _stamp = -1;
	int _observed, _remaining;
	public int Frame { get; private set; }
	public bool Render { get; private set; }
	public void Advance( double stamp, float slowdown )
	{
		if ( stamp == _stamp ) return;
		_stamp = stamp;
		Frame++;
		if ( _observed == 0 || slowdown == 0 ) _remaining = 0;
		Render = --_remaining <= 0;
		if ( Render ) _remaining = Math.Max( 1, (int)MathF.Ceiling( _observed * slowdown ) );
		_observed = 0;
	}
	public void Observe() { _observed++; }
}

public sealed class SWRTOptions
{
	const string Path = "swire-rt.json";
	static readonly SWRTOptions[] Local = new SWRTOptions[1];
	public SWRTSchedule Schedule = new SWRTSchedule();
	[Property, Title( "Camera width" ), Range(128,2048), Step(1)] public int Width { get; set; } = 512;
	[Property, Title( "Camera height" ), Range(128,2048), Step(1)] public int Height { get; set; } = 512;
	[Property, Title( "Enable HDR" )] public bool HDR { get; set; } = true;
	[Property, Title( "Image filtering" )] public SWRTFilter Filter { get; set; } = SWRTFilter.Anisotropic;
	[Property, Title( "Rendering slowdown" ), Range(0,3), Step(0.01f)] public float Slowdown { get; set; } = 0.8f;
	public int RenderRange { get; set; } = 512;

	public static SWRTOptions Current()
	{
		if ( Local[0] != null ) return Local[0];
		var o = new SWRTOptions();
		try
		{
			var data = FileSystem.Data.ReadJsonOrDefault<int[]>(Path,null);
			if ( data != null && data.Length == 6 )
			{
				o.Width = Math.Clamp(data[0],128,2048);
				o.Height = Math.Clamp(data[1],128,2048);
				o.HDR = data[2] != 0;
				o.Filter = (SWRTFilter)Math.Clamp(data[3],0,2);
				o.Slowdown = Math.Clamp(data[4],0,300) / 100f;
				o.RenderRange = Math.Clamp(data[5],0,999999);
			}
		}
		catch ( Exception ) { Log.Warning("Could not load RT preferences."); }
		Local[0] = o;
		return o;
	}

	public void Apply( SWRTOptions edit, bool screen )
	{
		if ( screen ) RenderRange = Math.Clamp(edit.RenderRange,0,999999);
		else
		{
			Width = Math.Clamp(edit.Width,128,2048);
			Height = Math.Clamp(edit.Height,128,2048);
			HDR = edit.HDR;
			Filter = (SWRTFilter)Math.Clamp((int)edit.Filter,0,2);
			Slowdown = Math.Clamp(edit.Slowdown,0f,3f);
		}
		try { FileSystem.Data.WriteJson(Path,new int[] { Width, Height, HDR ? 1 : 0, (int)Filter, (int)MathF.Round(Slowdown*100), RenderRange }); }
		catch ( Exception ) { Log.Warning("RT preferences changed for this session only."); }
	}
}

public sealed class SWRTRange
{
	[Property, Title( "Render range" ), Range(0,999999), Step(1)] public int Distance { get; set; }
}

public sealed class SWApplyRT : Sandbox.UI.Label
{
	SWRTOptions _edit;
	SWRTRange _range;
	public void Bind( UISheet sheet, bool screen )
	{
		var o = SWRTOptions.Current();
		_edit = new SWRTOptions { Width=o.Width, Height=o.Height, HDR=o.HDR, Filter=o.Filter, Slowdown=o.Slowdown, RenderRange=o.RenderRange };
		object target = _edit;
		if ( screen )
		{
			_range = new SWRTRange { Distance=o.RenderRange };
			target = _range;
		}
		sheet.Target = Game.TypeLibrary.GetSerializedObject(target).Where(x => UISheet.PropertiesAndButtons(x)).ToList();
		sheet.Rebuild();
		Text = screen ? "Apply range to all RT screens for me" : "Apply to all RT cameras for me";
		Style.Set("pointer-events:all; cursor:pointer; padding:6px; color:white; background-color:#193952;");
	}
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		if ( _range != null ) _edit.RenderRange = _range.Distance;
		SWRTOptions.Current().Apply(_edit,_range != null);
		Notices.AddNotice("info","Personal RT settings applied.",2f);
	}
}

// A queued Vulkan view may still hold the camera and target after signal loss.
// Stop submitting frames immediately and keep both alive for the queued draws.
public sealed class SWRetiredLens : Component
{
	public CameraComponent Lens;
	int _frames;
	protected override void OnUpdate()
	{
		if ( ++_frames < 6 ) return;
		if ( Lens.IsValid() )
		{
			var texture = Lens.RenderTarget;
			Lens.RenderTarget = null;
			if ( texture != null ) texture.Dispose();
		}
		GameObject.Destroy();
	}
}

[Title( "Wire RT Camera" ), Icon( "videocam" )]
public sealed class SWRenderCamera : SWDevice
{
	public override string DeviceName => "RT Camera";
	[Property, ClientEditable] public bool StartActive { get; set; }
	Texture _target;
	CameraComponent _lens;
	protected override void OnHousingChanged( BoxCollider box )
	{
		GameObject.Tags.Add("camera_entity");
		HousingRenderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		if ( !Feed.IsValid() || !Feed.Camera.IsValid() ) return;
		// Seat the near plane beyond the case, including legacy housings. Only
		// this camera loses sight of its own body. Other feeds still see it.
		var lens = box.Center + Vector3.Up * (box.Scale.z * 0.5f + 0.065f);
		if ( BodyId == 429 ) lens = HousingRenderer.LocalPosition + HousingRenderer.LocalRotation * new Vector3(9.425f,0f,5.6875f);
		if ( BodyId == 430 ) lens.x = HousingRenderer.LocalPosition.x - 3.35f;
		Feed.Camera.LocalPosition = lens;
		Feed.Camera.LocalRotation = Rotation.FromPitch(-90);
	}
	int _requested = -1;
	int _width, _height;
	bool _hdr;
	void CloseLens()
	{
		if ( _lens.IsValid() )
		{
			_lens.Enabled = false;
			_lens.GameObject.AddComponent<SWRetiredLens>().Lens = _lens;
		}
		_target = null;
		_lens = null;
	}
	// Keep the Sandbox TV feed intact. All Wire screens share a separate on-demand render target.
	public Texture RequestPicture() => RequestPicture( SWRTOptions.Current() );
	public Texture RequestPicture( SWRTOptions options )
	{
		if ( !Live || !Feed.IsValid() || !Active ) return null;
		var schedule = options.Schedule;
		schedule.Advance( Time.NowDouble, options.Slowdown );
		int width = Math.Clamp(options.Width,128,2048), height = Math.Clamp(options.Height,128,2048);
		bool hdr = options.HDR;
		bool rebuild = !_lens.IsValid() || width != _width || height != _height || hdr != _hdr;
		if ( _requested == schedule.Frame && !rebuild ) return _target;
		if ( _requested != schedule.Frame ) schedule.Observe();
		_requested = schedule.Frame;
		if ( rebuild )
		{
			CloseLens();
			_width = width;
			_height = height;
			_hdr = hdr;
			var go = new GameObject(true,"Wire RT lens");
			go.NetworkMode = NetworkMode.Never;
			go.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			_lens = go.AddComponent<CameraComponent>(false);
			_lens.IsMainCamera = false;
			_lens.RenderExcludeTags.Add("viewmodel");
			_lens.FovAxis = CameraComponent.Axis.Horizontal;
			_lens.ZNear = 1f;
			_target = Texture.CreateRenderTarget("swire_rt",hdr ? ImageFormat.RGBA16161616F : ImageFormat.RGBA8888,new Vector2(width,height),null);
			_lens.RenderTarget = _target;
			_lens.Enabled = true;
		}
		else _lens.Enabled = schedule.Render;
		if ( _lens.Enabled )
		{
			_lens.WorldTransform = Feed.ViewTransform;
			_lens.FieldOfView = LensFov;
		}
		return _target;
	}
	[Property, ClientEditable, Title( "Initial field of view" ), Range(10,120), Step(1)] public float FieldOfView { get; set; } = 80f;
	[Property, Hide] public CameraFeed Feed { get; set; }
	[Sync( SyncFlags.FromHost )] public float LensFov { get; set; } = 80f;
	[Sync( SyncFlags.FromHost )] public bool Live { get; set; }
	float _active, _fov;
	protected override void Step( float dt )
	{
		Live = Wired("Active") ? _active != 0f : StartActive;
		float angle = Wired("FOV") ? _fov : FieldOfView;
		LensFov = float.IsFinite(angle) ? MathF.Floor(Math.Clamp(angle,10f,120f)) : 80f;
	}
	protected override void OnUpdate()
	{
		if ( !Feed.IsValid() ) return;
		if ( Feed.Enabled != Live ) Feed.Enabled = Live;
		if ( Live ) Feed.UseLensView( LensFov );
		if ( !_lens.IsValid() ) return;
		var options = SWRTOptions.Current();
		var schedule = options.Schedule;
		schedule.Advance( Time.NowDouble, options.Slowdown );
		if ( !Live || schedule.Frame - _requested > 1 ) { CloseLens(); return; }
		if ( schedule.Frame != _requested ) _lens.Enabled = schedule.Render;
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
		if ( p.Number( "FOV" ) )
		{
			_fov = p.Value;
			if ( p.Releasing ) FieldOfView = 10f;
		}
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
	[Property, ClientEditable] public bool StartActive { get; set; }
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
			if ( !UsesColors ) { _firstReleased = _secondReleased = false; _first = _second = null; _period = 0.1f; }
			if ( value != SWMonitorEffect.Projector ) _noise = 8;
		}
	}
	protected override int Layout => (int)Effect;
	bool UsesColors => Effect == SWMonitorEffect.Display || Effect == SWMonitorEffect.Hologram;
	SWVectorSource _first, _second;
	bool _firstReleased, _secondReleased;
	float _period = 0.1f, _noise = 8;
	[Sync( SyncFlags.FromHost )] public Vector3 Tint1 { get; set; } = Vector3.One * 0.99f;
	[Sync( SyncFlags.FromHost )] public Vector3 Tint2 { get; set; } = Vector3.One;
	[Sync( SyncFlags.FromHost )] public float Period { get; set; } = 0.1f;
	[Sync( SyncFlags.FromHost )] public float Noise { get; set; } = 8;
	[Property, Hide] public ModelRenderer Lens { get; set; }
	bool _showing;
	CameraFeed _camera;
	float _active, _x, _y, _sx = 1f, _sy = 1f;
	protected override void Step( float dt )
	{
		var feed = LinkedObject.IsValid() ? LinkedObject.GetComponentInParent<CameraFeed>() : _camera;
		SourceCamera = feed.IsValid() && (Wired("Active") ? _active != 0f : StartActive) ? feed.GameObject : null;
		Tint1 = _first.IsValid() ? SWVectorSource.Read( _first ) : _firstReleased ? Vector3.Zero : Vector3.One * 0.99f;
		Tint2 = _second.IsValid() ? SWVectorSource.Read( _second ) : _secondReleased ? Vector3.Zero : Vector3.One;
		Period = _period;
		Noise = _noise;
		Crop = new Vector3( float.IsFinite(_sx) ? _sx : 1f, float.IsFinite(_sy) ? _sy : 1f, 1f );
		Scroll = new Vector3( float.IsFinite(_x) ? _x : 0f, float.IsFinite(_y) ? _y : 0f, 0f );
	}
	// Wiremod multiplies the V span by monitor.RatioX before adding scroll.
	public Vector3 PictureScale()
	{
		var opening = ScreenFace == null ? Vector2.One : ScreenFace.Opening;
		float ratio = ScreenFace?.Housing.Key == "big" ? 22.9f / 23.1f : opening.x / opening.y;
		return new Vector3( Crop.x, Crop.y * ratio, 1f );
	}
	void Blank()
	{
		if ( !Lens.IsValid() ) return;
		Lens.Enabled = ScreenFace?.Housing.Key != "window";
		if ( !_showing ) return;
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
				Lens = child.GetComponent<ModelRenderer>(true);
				if ( Lens.IsValid() ) Lens.MaterialOverride = Material.Load( "swire/media/monitor.vmat" );
				break;
			}
			if ( !Lens.IsValid() ) return;
		}
		var feed = SourceCamera.IsValid() ? SourceCamera.GetComponent<CameraFeed>() : null;
		var options = SWRTOptions.Current();
		if ( !feed.IsValid() || !feed.Active || !Scene.Camera.IsValid() || (Scene.Camera.WorldPosition - WorldPosition).Length > options.RenderRange )
		{
			Blank();
			return;
		}
		var source = feed.GetComponent<SWRenderCamera>();
		var picture = source.IsValid() ? source.RequestPicture() : feed.RequestFrame();
		if ( picture == null ) { Blank(); return; }
		Lens.Enabled = true;
		_showing = true;
		var screen = Lens.Attributes;
		screen.Set( "Signal", 1f );
		screen.Set( "Color", picture );
		screen.Set( "Effect", (float)(int)Effect );
		screen.Set( "Filtering", (float)(int)options.Filter );
		screen.Set( "ScaleXY", PictureScale() );
		screen.Set( "ScrollXY", Scroll );
		screen.Set( "Tint1", Tint1 );
		screen.Set( "Tint2", Tint2 );
		screen.Set( "Period", Period );
		screen.Set( "NoiseScale", Noise );
	}
	protected override void OnDisabled()
	{
		// Undo can disable the glass before its parent. Re-enabling it here leaves
		// a render object in the scene after the component has been destroyed.
		if ( Lens.IsValid() ) Lens.Enabled = false;
		base.OnDisabled();
	}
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
			if ( p.Link( "Param Color1", SWLink.Vector ) ) { _first = p.Source as SWVectorSource; _firstReleased = p.Releasing; }
			if ( p.Link( "Param Color2", SWLink.Vector ) ) { _second = p.Source as SWVectorSource; _secondReleased = p.Releasing; }
			if ( p.Number( "Param ColorPeriod" ) ) _period = p.Value;
		}
		if ( (Effect == SWMonitorEffect.Projector || p.Releasing) && p.Number( "Param NoiseScale" ) )
			_noise = p.Value;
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

// Walk both ends of native joints without crossing world welds. Seat
// selection checks access at every hop. Camera filtering is read-only.
public static class SWChairLinks
{
	// Array cables carry E2 entity snapshots. Ordinary markers expose a list.
	public static void EntitiesFrom( SWDevice source, List<GameObject> result )
	{
		result.Clear();
		if ( !source.IsValid() || !source.Active ) return;
		if ( source is SWArray array )
		{
			if ( array.ArrayValue==null ) return;
			foreach ( var value in array.ArrayValue.Items.Values )
			{
				if ( result.Count>=128 ) break;
				if ( value.Kind=="e" && value.Object.IsValid() ) result.Add(value.Object);
			}
			return;
		}
		var list=source.Entities;
		for ( int i=0; list!=null && i<list.Count && i<128; i++ )
			if ( list[i].IsValid() ) result.Add(list[i]);
	}

	public static void Assembly( GameObject obj, List<GameObject> pending, SWDevice device )
	{
		pending.Clear();
		var body=obj.GetComponentInParent<Rigidbody>();
		var start=body.IsValid() ? body.GameObject : obj;
		if ( SW2World.IsWorld(start) ) return;
		pending.Add(start);
		int remaining=512;
		for ( int i=0; i<pending.Count && remaining>0; i++ )
		{
			var current=pending[i];
			var rb=current.GetComponent<Rigidbody>();
			var collider=rb.IsValid() ? null : current.GetComponent<Collider>();
			if ( !rb.IsValid() && !collider.IsValid() ) continue;
			var joints=rb.IsValid() ? rb.Joints : collider.Joints;
			foreach ( var joint in joints )
			{
				if ( --remaining<0 || pending.Count>=128 ) break;
				if ( !joint.IsValid() || !joint.Active || joint.IsBroken ) continue;
				for ( int n=0; n<2; n++ )
				{
					var end=n==0 ? joint.Object1 : joint.Object2;
					if ( !end.IsValid() ) continue;
					var other=end.GetComponentInParent<Rigidbody>();
					if ( !other.IsValid() || pending.Contains(other.GameObject) || SW2World.IsWorld(other.GameObject) ) continue;
					if ( device==null || device.CanChange(other.GameObject) ) pending.Add(other.GameObject);
				}
			}
		}
	}

	public static GameObject Closest( SWDevice device, GameObject obj )
	{
		if ( !device.CanChange(obj) ) return null;
		var chair=obj.GetComponentInParent<BaseChair>();
		if ( chair.IsValid() ) return device.CanChange(chair.GameObject) ? chair.GameObject : null;
		var pending=new List<GameObject>();
		Assembly(obj,pending,device);
		GameObject best=null;
		float distance=float.MaxValue;
		foreach ( var current in pending )
			foreach ( var candidate in current.GetComponentsInChildren<BaseChair>() )
			{
				float d=(candidate.WorldPosition-device.WorldPosition).LengthSquared;
				if ( d>=distance || !device.CanChange(candidate.GameObject) ) continue;
				distance=d;
				best=candidate.GameObject;
			}
		return best;
	}
}
