// One local stack per scene. Rows are reused when an indicator hides or changes order.
public sealed class SWGaugeHud : GameObjectSystem, Component.ISceneStage
{
	public SWGaugeHud( Scene scene ) : base( scene ) {}
	List<SWHudIndicator> _visible = new List<SWHudIndicator>();
	List<SWGaugeRow> _rows = new List<SWGaugeRow>();
	ScreenPanel _screen;
	Sandbox.UI.Panel _stack;

	public void Submit( SWHudIndicator gauge ) => _visible.Add( gauge );
	public static int Compare( SWHudIndicator a, SWHudIndicator b )
	{
		int order = string.CompareOrdinal( a.DescriptionText, b.DescriptionText );
		return order != 0 ? order : a.Id.CompareTo( b.Id );
	}

	public void End()
	{
		if ( _visible.Count == 0 && !_screen.IsValid() ) return;
		try { RenderStack(); }
		finally { _visible.Clear(); }
	}

	void RenderStack()
	{
		var player = Player.FindLocalPlayer();
		_visible.RemoveAll( x => !x.IsValid() || !x.Active );
		if ( _visible.Count == 0 || Scene != Game.ActiveScene || !Game.IsPlaying ||
			!player.IsValid() || !player.Active || player.Health <= 0 || !Hud.IsVisible(HudElement.ToolInfo) )
		{
			if ( _screen.IsValid() ) _screen.GameObject.Destroy();
			_screen = null;
			_rows.Clear();
			return;
		}
		if ( !_screen.IsValid() || !_stack.IsValid() )
		{
			if ( _screen.IsValid() ) _screen.GameObject.Destroy();
			var obj = new GameObject( true, "Wire HUD Indicators" );
			obj.NetworkMode = NetworkMode.Never;
			obj.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
			_screen = obj.AddComponent<ScreenPanel>();
			_screen.AutoScreenScale = false;
			var root = _screen.GetPanel();
			root.Style.Set( "pointer-events:none;" );
			_stack = root.AddChild<Sandbox.UI.Panel>();
			_stack.Style.Set( "position:absolute; flex-direction:column; align-items:flex-start; gap:4px; pointer-events:none;" );
			_rows.Clear();
		}
		if ( _screen.TargetCamera != Scene.Camera ) _screen.TargetCamera = Scene.Camera;
		_visible.Sort( (a,b) => SWGaugeHud.Compare(a,b) );
		while ( _rows.Count > _visible.Count )
		{
			_rows[_rows.Count-1].Delete( true );
			_rows.RemoveAt( _rows.Count-1 );
		}
		for ( int i=0; i<_visible.Count; i++ )
		{
			if ( i == _rows.Count ) _rows.Add( _stack.AddChild<SWGaugeRow>() );
			_rows[i].Paint( _visible[i] );
		}
		var options = SWGaugeOptions.Current();
		var bounds = _stack.Parent.Box.Rect.Size;
		var size = _stack.Box.Rect.Size;
		_stack.Style.Left = Sandbox.UI.Length.Pixels( Math.Clamp(options.HudX,0f,MathF.Max(0,bounds.x-size.x)) * _stack.ScaleFromScreen );
		_stack.Style.Top = Sandbox.UI.Length.Pixels( Math.Clamp(options.HudY,0f,MathF.Max(0,bounds.y-size.y)) * _stack.ScaleFromScreen );
	}
}

public sealed class SWGaugeRow : Sandbox.UI.Panel
{
	SWGaugeStyle _style;
	Sandbox.UI.Label _text;
	Sandbox.UI.Panel _fill, _empty, _needle;
	int _angle;

	void Build( SWGaugeStyle style )
	{
		DeleteChildren( true );
		_style = style;
		_fill = _empty = _needle = null;
		Style.Set( "position:relative; flex-direction:column; flex-shrink:0; align-items:center; padding:6px 8px; background-color:#32324bc0; border-radius:6px; min-width:16px;" );
		if ( style == SWGaugeStyle.Bar )
		{
			Style.MinWidth = Sandbox.UI.Length.Pixels(100);
			Style.BackgroundColor = Color.Transparent;
			_empty = AddChild<Sandbox.UI.Panel>();
			_empty.Style.Set( "position:absolute; top:0; right:0; height:100%;" );
			_fill = AddChild<Sandbox.UI.Panel>();
			_fill.Style.Set( "position:absolute; top:0; left:0; height:100%;" );
		}
		if ( style == SWGaugeStyle.Circle || style == SWGaugeStyle.SemiCircle )
		{
			bool full = style == SWGaugeStyle.Circle;
			var dial = AddChild<Sandbox.UI.Panel>();
			dial.Style.Set( "position:relative; width:64px; background-color:#edf1f5; margin-bottom:5px;" +
				(full ? "height:64px; border-radius:32px;" : "height:33px; border-radius:32px 32px 0 0;") );
			for ( int i=0; i<(full ? 24 : 13); i++ )
			{
				float angle = (i+12)*MathF.PI/12;
				var tick = dial.AddChild<Sandbox.UI.Panel>();
				tick.Style.Set( "position:absolute; width:2px; height:2px; background-color:#273249;" );
				tick.Style.Left = Sandbox.UI.Length.Pixels(31+29*MathF.Cos(angle));
				tick.Style.Top = Sandbox.UI.Length.Pixels(31+29*MathF.Sin(angle));
			}
			_needle = dial.AddChild<Sandbox.UI.Panel>();
			_angle = -1;
			dial.AddChild<Sandbox.UI.Panel>().Style.Set( "position:absolute; left:29px; top:29px; width:6px; height:6px; border-radius:3px; background-color:#101922;" );
		}
		_text = AddChild<Sandbox.UI.Label>();
		_text.Tokenize = false;
		_text.Style.Set( "font-size:14px; height:18px; color:white; white-space:nowrap; align-items:center;" );
	}

	public void Paint( SWHudIndicator gauge )
	{
		if ( !_text.IsValid() || _style != gauge.Style || _style == SWGaugeStyle.Bar && !_empty.IsValid() ) Build( gauge.Style );
		float fraction = gauge.Fraction( gauge.Reading );
		_text.Text = gauge.Readout( gauge.Reading );
		if ( _style == SWGaugeStyle.Gradient )
		{
			var c = Color.Lerp( gauge.LowColour, gauge.HighColour, fraction );
			Style.BackgroundColor = c.WithAlpha(160f/255);
			_text.Style.FontColor = c.r >= 192f/255 && c.g >= 192f/255 && c.b >= 192f/255 ? Color.Black : Color.White;
		}
		if ( _fill.IsValid() )
		{
			_empty.Style.BackgroundColor = gauge.LowColour.WithAlpha(160f/255);
			_empty.Style.Width = Sandbox.UI.Length.Percent(100*(1-fraction));
			_fill.Style.BackgroundColor = gauge.HighColour.WithAlpha(160f/255);
			_fill.Style.Width = Sandbox.UI.Length.Percent(100*fraction);
		}
		if ( _needle.IsValid() )
		{
			int angle = (int)MathF.Round( gauge.NeedleAngle(gauge.Reading) );
			if ( _angle == angle ) return;
			_angle = angle;
			_needle.Style.Set( "position:absolute; left:32px; top:31px; height:2px; width:31px; background-color:#141d2a; transform-origin:0% 50%; transform:rotate(" + angle + "deg);" );
		}
	}
}

// Viewer settings must never be copied to the host or to someone else's device.
public sealed class SWGaugeOptions
{
	const string Path = "swire-hud-indicators.json";
	static readonly SWGaugeOptions[] Local = new SWGaugeOptions[1];
	int _x = 22, _y = 200;
	bool _respect;
	public static SWGaugeOptions Current()
	{
		if ( Local[0] != null ) return Local[0];
		var options = new SWGaugeOptions();
		try
		{
			var saved = FileSystem.Data.ReadJsonOrDefault<int[]>( Path, null );
			if ( saved != null && saved.Length == 3 )
			{
				options._x = saved[0];
				options._y = saved[1];
				options._respect = saved[2] != 0;
			}
		}
		catch ( Exception ) { Log.Warning( "Could not load HUD Indicator preferences." ); }
		Local[0] = options;
		return options;
	}
	void Save()
	{
		try { FileSystem.Data.WriteJson( Path, new int[] { _x, _y, _respect ? 1 : 0 } ); }
		catch ( Exception ) { Log.Warning( "HUD Indicator preferences changed for this session only." ); }
	}
	[Property, Title( "My HUD X" )] public int HudX { get => _x; set { _x = value; Save(); } }
	[Property, Title( "My HUD Y" )] public int HudY { get => _y; set { _y = value; Save(); } }
	[Property, Title( "Respect HideHUD on next registration" )] public bool RespectHide { get => _respect; set { _respect = value; Save(); } }
}

public sealed class SWGaugeRegistrations : Sandbox.UI.Panel
{
	float _next;
	public override void Tick()
	{
		base.Tick();
		if ( Time.Now < _next || Game.ActiveScene == null ) return;
		_next = Time.Now + 0.25f;
		int count = 0;
		foreach ( var gauge in Game.ActiveScene.GetAllComponents<SWHudIndicator>() )
		{
			if ( !gauge.Registered || gauge.Mine ) continue;
			var button = count < ChildrenCount ? GetChild(count) as SWGaugeRemove : AddChild<SWGaugeRemove>();
			button.Gauge = gauge;
			button.Text = "Unregister " + gauge.DescriptionText + " [" + SWDevice.EntityNumber(gauge.GameObject) + "]";
			count++;
		}
		for ( int i=ChildrenCount-1; i>=count; i-- ) GetChild(i).Delete( true );
	}
}

public sealed class SWGaugeRemove : Sandbox.UI.Label
{
	public SWHudIndicator Gauge;
	public SWGaugeRemove()
	{
		Tokenize = false;
		Style.Set( "pointer-events:all; cursor:pointer; padding:6px; color:white; background-color:#193952;" );
	}
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		if ( Gauge.IsValid() && Gauge.Registered ) Gauge.Toggle();
	}
}
