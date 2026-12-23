// One local eye trace for the scene, independent of the equipped weapon.
// The screen and outline are local and follow the lifetime of this scene.
public sealed class SWWorldTips : GameObjectSystem, Component.ISceneStage
{
	public const float Range = 256f;
	const float Interval = 0.1f;
	SWTipHud _hud;
	Component _focus;
	float _next;
	int _serial;

	public SWWorldTips( Scene scene ) : base( scene ) {}

	LineRenderer _beam;
	void ShowNext( SWWaypoint point, Vector3 eye )
	{
		var next = point.IsValid() ? point.Next : null;
		if ( !next.IsValid() || (point.WorldPosition - eye).Length >= 4096f || next == point )
		{
			if ( _beam.IsValid() ) _beam.GameObject.Destroy();
			_beam = null;
			return;
		}
		if ( !_beam.IsValid() )
		{
			var obj = new GameObject( true, "Waypoint beam" );
			obj.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			obj.NetworkMode = NetworkMode.Never;
			_beam = obj.AddComponent<LineRenderer>();
			_beam.UseVectorPoints = true;
			_beam.VectorPoints = new List<Vector3>();
			_beam.Width = 8f;
			_beam.Color = new Color( 1, 1, 1, 192f / 255f );
			_beam.Opaque = _beam.Lighting = _beam.CastShadows = false;
			var texture = _beam.Texturing;
			texture.Material = Material.Load( "weapons/physgun/physgun_beam.vmat" );
			texture.Texture = Texture.Load( "textures/particles/base_trail.vtex" );
			texture.WorldSpace = true;
			texture.UnitsPerTexture = 10f;
			texture.Scroll = -3f;
			_beam.Texturing = texture;
		}
		_beam.VectorPoints.Clear();
		_beam.VectorPoints.Add( point.WorldPosition );
		_beam.VectorPoints.Add( next.WorldPosition );
	}

	Component Trace( Player player, bool buttons, out float distance, bool local = false )
	{
		var eye = player.EyeTransform;
		var hit = player.Scene.Trace.FromTo( eye.Position, eye.Position + eye.Forward * (local ? 4096f : Range) )
			.IgnoreGameObjectHierarchy( player.GameObject ).Run();
		distance = hit.Distance;
		if ( local ) ShowNext( hit.Hit ? hit.GameObject.GetComponentInParent<SWWaypoint>() : null, eye.Position );
		if ( !hit.Hit ) return null;
		var target = SWTipText.Target( hit.GameObject );
		if ( buttons && target is SWButtonBase && (target.WorldPosition - eye.Position).Length < 512f ) return target;
		return distance <= Range ? target : null;
	}

	// Use a scene stage instead of a bound delegate that breaks on hotload.
	public void End()
	{
		if ( Scene != Game.ActiveScene || !Game.IsPlaying ) return;
		if ( Networking.IsHost && _viewers.Count > 0 ) SendChanges();
		var player = Player.FindLocalPlayer();
		var camera = Scene.Camera;
		if ( !player.IsValid() || !player.Active || player.Scene != Scene || player.Health <= 0 ||
			!camera.IsValid() )
		{
			ShowNext( null, Vector3.Zero );
			Hide();
			return;
		}

		var options = SWTipOptions.Current();
		float distance;
		var target = Trace( player, options.Outline, out distance, true );
		if ( SpawnMenuHost.IsOpen || Mouse.Visible || !Hud.IsVisible( HudElement.ToolInfo ) ||
			!options.Text && !options.Outline ) { Hide(); return; }
		if ( !target.IsValid() ) { Hide(); return; }

		if ( _hud == null || !_hud.Valid )
		{
			_hud = new SWTipHud();
			_hud.Create();
			_focus = null;
		}
		_hud.Highlight( options.Outline ? target : null );
		if ( !options.Text || distance > Range ) { Focus( null ); return; }

		Focus( target );
		if ( Time.Now >= _next )
		{
			_next = Time.Now + Interval;
			_hud.Footer( target );
			if ( Networking.IsHost || !(target is SWDevice) ) _hud.Body( SWTipText.Body( target ) );
		}
		if ( !Networking.IsHost && target is SWDevice remote && Time.Now >= _renew )
		{
			_renew = Time.Now + 1f;
			remote.WatchTip( _serial, true );
		}

		var inventory = player.GetComponent<PlayerInventory>();
		var gun = inventory.IsValid() ? inventory.ActiveWeapon as Toolgun : null;
		_hud.Place( camera, gun.IsValid() ? gun.GetCurrentMode() : null );
	}

	float _renew;
	void Focus( Component target )
	{
		if ( _focus == target ) return;
		if ( !Networking.IsHost && _focus.IsValid() && _focus is SWDevice old ) old.WatchTip( _serial, false );
		_focus = target;
		_serial++;
		_next = _renew = 0f;
		_hud.Show( target.IsValid() );
	}
	void Hide()
	{
		if ( _hud == null || !_hud.Valid ) return;
		Focus( null );
		_hud.Highlight( null );
	}

	// Host-only state. A client can watch one public readout, and only while
	// the host's eye trace hits the same device. A lease also covers lost stops.
	List<SWTipViewer> _viewers = new List<SWTipViewer>();
	float _sample;
	public void Watch( Connection caller, SWDevice device, int serial, bool enabled )
	{
		if ( !Networking.IsHost || caller == null || !device.IsValid() || device.Scene != Scene ) return;
		for ( int i = 0; i < _viewers.Count; i++ )
		{
			var row = _viewers[i];
			if ( row.User != caller ) continue;
			if ( row.Device == device && row.Serial == serial )
			{
				if ( enabled ) row.Expires = Time.Now + 2f;
				else _viewers.RemoveAt( i );
				return;
			}
			if ( !enabled ) return;
			_viewers.RemoveAt( i );
			break;
		}
		if ( !enabled || !device.Active ) return;
		var viewer = new SWTipViewer();
		viewer.User = caller;
		viewer.Device = device;
		viewer.Serial = serial;
		viewer.Expires = Time.Now + 2f;
		_viewers.Add( viewer );
	}

	void SendChanges()
	{
		if ( Time.Now < _sample ) return;
		_sample = Time.Now + Interval;
		for ( int i = _viewers.Count - 1; i >= 0; i-- )
		{
			var row = _viewers[i];
			var player = Player.FindForConnection( row.User );
			if ( Time.Now >= row.Expires || !row.Device.IsValid() || !row.Device.Active ||
				!player.IsValid() || !player.Active || player.Health <= 0 )
			{
				_viewers.RemoveAt( i );
				continue;
			}
			float distance;
			if ( Trace( player, false, out distance ) != row.Device ) continue;
			string text = SWTipText.Body( row.Device );
			if ( text == row.Last ) continue;
			row.Last = text;
			using ( Rpc.FilterInclude( row.User ) )
				row.Device.ReceiveTip( row.Serial, text );
		}
	}

	public void Receive( SWDevice device, int serial, string text )
	{
		if ( _focus == device && _serial == serial && _hud != null && _hud.Valid ) _hud.Body( text );
	}
}

public sealed class SWTipViewer
{
	public Connection User;
	public SWDevice Device;
	public int Serial;
	public float Expires;
	public string Last;
}

public sealed class SWTipHud
{
	ScreenPanel _screen;
	HighlightOutline _outline;
	Sandbox.UI.Panel _card;
	SWIndicatorScale _scale;
	Sandbox.UI.Label _body, _name, _owner;
	public bool Valid => _screen.IsValid() && _outline.IsValid() && _card.IsValid();

	public void Create()
	{
		var obj = new GameObject( true, "Wire world tip" );
		obj.NetworkMode = NetworkMode.Never;
		obj.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
		_outline = ObjectHighlight.Create( obj );
		_screen = obj.AddComponent<ScreenPanel>();
		_screen.AutoScreenScale = true;
		var root = _screen.GetPanel();
		root.Style.Set( "pointer-events: none;" );
		root.StyleSheet.AddInline( Sheet, "swire/worldtip" );
		_card = root.AddChild<Sandbox.UI.Panel>();
		_card.Classes = "swire-tip hidden";
		_body = SWDebugHud.Label( _card, "reading hidden" );
		_scale = _card.AddChild<SWIndicatorScale>();
		_scale.SetClass( "hidden", true );
		_name = SWDebugHud.Label( _card, "device" );
		_owner = SWDebugHud.Label( _card, "owner" );
	}

	public void Highlight( Component target )
	{
		if ( !target.IsValid() )
		{
			if ( _outline.Enabled ) ObjectHighlight.Hide( _outline );
			return;
		}
		bool on = target is SWButtonBase button && button.Pushed;
		var color = on ? new Color(1f,0.39f,0.39f) : new Color(0.39f,0.39f,1f);
		float width = on ? 0.4f + 0.2f * MathF.Sin(Time.Now * 20f) : 0.3f;
		ObjectHighlight.Show( _outline, target.GameObject, new HighlightStyle( color, Color.Transparent, width ) );
	}

	public void Show( bool visible )
	{
		_scale.SetClass( "hidden", true );
		_card.SetClass( "hidden", !visible );
		_card.SetClass( "ready", false );
		Body( "" );
	}

	public void Footer( Component target )
	{
		_name.Text = SWTipText.Title( target );
		_owner.Text = SWTipText.Owner( target );
		if ( target is SWIndicator lamp && lamp.OffValue != lamp.OnValue )
		{
			_scale.SetClass( "hidden", false );
			_scale.Paint( lamp );
		}
		else _scale.SetClass( "hidden", true );
	}

	public void Body( string text )
	{
		if ( _body.Text == text ) return;
		_body.Text = text;
		_body.SetClass( "hidden", string.IsNullOrEmpty(text) );
	}

	static bool Overlaps( Rect card, Rect panel )
	{
		return panel.Width > 0f && card.Left < panel.Right + 8f && card.Right > panel.Left - 8f &&
			card.Top < panel.Bottom + 8f && card.Bottom > panel.Top - 8f;
	}

	// Try above-left, then above the port list or across the crosshair when
	// the input list is tall. All rectangles are in screen pixels here.
	public static Vector2 Position( Vector2 screen, Vector2 size, Rect left, Rect right, float scale )
	{
		float margin = 16f * scale;
		float x = (screen.x * 0.5f) - size.x - 2f * margin;
		float y = (screen.y * 0.5f) - size.y - 2f * margin;
		if ( Overlaps( new Rect(x,y,size.x,size.y), left ) )
		{
			float higher = left.Top - size.y - margin;
			float opposite = screen.x * 0.5f + 2f * margin;
			float otherY = Overlaps( new Rect(opposite,y,size.x,size.y), right ) ? right.Top - size.y - margin : y;
			// Leave room for Sandbox's tool instructions in the top left.
			if ( higher >= screen.y * 0.2f ) y = higher;
			else if ( otherY >= margin ) { x = opposite; y = otherY; }
			else if ( left.Left - size.x >= 2f * margin ) x = left.Left - size.x - margin;
			else if ( right.Right + size.x + 2f * margin < screen.x ) x = right.Right + margin;
			else if ( higher >= margin ) y = higher;
			else { x = (screen.x - size.x) * 0.5f; y = margin; }
		}
		return new Vector2( MathF.Max( margin, MathF.Min( x, screen.x - size.x - margin ) ), MathF.Max( margin, y ) );
	}

	Vector2 _last;
	public void Place( CameraComponent camera, ToolMode mode )
	{
		if ( _screen.TargetCamera != camera ) _screen.TargetCamera = camera;
		Rect left = default, right = default;
		if ( mode is SWWiringTool wire ) { left = wire.PortBounds(true); right = wire.PortBounds(false); }
		if ( mode is SWDebugger debug ) { left = debug.PortBounds(true); right = debug.PortBounds(false); }
		var box = _card.Box.Rect;
		var screen = _card.Parent.Box.Rect;
		if ( box.Width <= 0 || screen.Width <= 0 ) return;
		float scale = _card.ScaleFromScreen;
		var pos = Position( screen.Size, box.Size, left, right, 1f / scale ) * scale;
		_card.SetClass( "ready", true );
		if ( pos == _last ) return;
		_last = pos;
		_card.Style.Left = Length.Pixels( pos.x );
		_card.Style.Top = Length.Pixels( pos.y );
	}

	const string Sheet = """
	.swire-tip {
		position: absolute; flex-direction: column; align-items: center;
		min-width: 180px; max-width: 42%; max-height: 42%;
		padding: 10px 16px; gap: 3px; border-radius: 7px;
		background-color: rgba(15,21,31,0.94);
		border: 1px solid rgba(201,225,251,0.24);
		font-family: Poppins; font-size: 16px; font-weight: 600;
		color: #f1f6fc; pointer-events: none; overflow: hidden;
		opacity: 0;
		&.ready { opacity: 1; }
		&.hidden, .hidden { display: none; }
		.reading {
			font-family: Inconsolata; font-size: 19px; font-weight: 600;
			white-space: pre-wrap; text-align: center; color: #82efd1;
			padding-bottom: 7px; margin-bottom: 3px;
			border-bottom: 1px solid rgba(201,225,251,0.22);
			max-width: 100%; overflow: hidden;
		}
		.device, .owner {
			max-width: 100%; text-align: center; white-space: nowrap;
			text-overflow: ellipsis; overflow: hidden; flex-shrink: 0;
		}
		.owner { color: #b6c7d9; font-size: 15px; font-weight: 500; }
	}
	""";
}

// One reusable scale per viewer. The host already replicates the normalized
// level for tinting, so remote markers don't need to read a local input.
public sealed class SWIndicatorScale : Sandbox.UI.Panel
{
	const int Steps = 50;
	Sandbox.UI.Panel[] _bands;
	Sandbox.UI.Panel _marker;
	Color _low, _high;

	void Build()
	{
		_bands = new Sandbox.UI.Panel[Steps];
		Style.Set( "position:relative; width:300px; max-width:100%; height:16px; margin:4px 0 6px; background-color:#394155;" );
		for ( int i=0; i<Steps; i++ )
		{
			_bands[i] = AddChild<Sandbox.UI.Panel>();
			_bands[i].Style.Set( "height:100%; flex-grow:1;" );
		}
		_marker = AddChild<Sandbox.UI.Panel>();
		_marker.Style.Set( "position:absolute; top:-4px; height:24px; width:8px; margin-left:-4px; border:2px solid #111622; background-color:white;" );
	}

	public void Paint( SWIndicator lamp )
	{
		if ( _bands == null || _low != lamp.Low || _high != lamp.High )
		{
			if ( _bands == null ) Build();
			_low = lamp.Low;
			_high = lamp.High;
			for ( int i=0; i<Steps; i++ )
				_bands[i].Style.BackgroundColor = Color.Lerp( _low, _high, i / (Steps-1f) );
		}
		_marker.Style.Left = Sandbox.UI.Length.Percent( lamp.Level * 100f );
	}
}

// Personal settings, independent of the host's limits.
public sealed class SWTipOptions
{
	const string Path = "swire-world-tips.json";
	static readonly SWTipOptions[] Local = new SWTipOptions[1];
	bool _text = true, _outline = true;

	public static SWTipOptions Current()
	{
		if ( Local[0] != null ) return Local[0];
		var options = new SWTipOptions();
		try
		{
			var saved = FileSystem.Data.ReadJsonOrDefault<Dictionary<string,bool>>( Path, null );
			if ( saved != null && saved.ContainsKey("text") ) options._text = saved["text"];
			if ( saved != null && saved.ContainsKey("outline") ) options._outline = saved["outline"];
		}
		catch ( Exception ) { Log.Warning( "S&Wire could not load world tip preferences." ); }
		Local[0] = options;
		return options;
	}

	void Save()
	{
		var values = new Dictionary<string,bool>();
		values["text"] = Text;
		values["outline"] = Outline;
		try { FileSystem.Data.WriteJson( Path, values ); }
		catch ( Exception ) { Log.Warning( "S&Wire world tip preferences changed for this session only." ); }
	}

	[Property, Title( "Show component information" )]
	public bool Text
	{
		get => _text;
		set { if ( value != _text ) { _text = value; Save(); } }
	}

	[Property, Title( "Outline components" )]
	public bool Outline
	{
		get => _outline;
		set { if ( value != _outline ) { _outline = value; Save(); } }
	}
}

[Group( "S&Wire" ), Title( "World Tips" ), Icon( "info" ), Order( 49 )]
public sealed class SWTipPage : UtilityPage
{
	public override void Tick()
	{
		base.Tick();
		if ( ChildrenCount != 0 ) return;
		AddClass( "page" );
		var note = AddChild<Sandbox.UI.Label>();
		note.AddClass( "note" );
		note.Text = "Aim at a nearby component with any tool or weapon. These settings apply only to you.";
		AddChild<UISheet>().Target = Game.TypeLibrary.GetSerializedObject( SWTipOptions.Current() ).Where( x => UISheet.PropertiesAndButtons(x) ).ToList();
	}
}
