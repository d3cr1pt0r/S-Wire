[Title( "Wire Pointer" ), Group( "Wire" ), Icon( "my_location" )]
public sealed class SWPointer : ToolMode
{
	[Property] public int Channel { get; set; }
	public override string Description => "Set the same channel on your Pointer Receiver. Hold primary to send the point you aim at.";
	public override string PrimaryAction => "Hold to send position";
	float _next;
	public override void OnControl()
	{
		var hit = TraceSelect();
		IsValidState = hit.IsValid() && !hit.IsPlayer;
		if ( !IsValidState || !Input.Down( "attack1" ) || Time.Now < _next ) return;
		_next = Time.Now + 0.06f;
		PointRequest( Channel, hit.WorldPosition() );
		ShootEffects( hit );
	}
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void PointRequest( int channel, Vector3 point )
	{
		if ( !Active || !Player.IsValid() || !((Player.EyeTransform.Position - point).Length <= 4096f) ) return;
		foreach ( var receiver in Scene.GetAllComponents<SWLaserReceiver>() )
		{
			var own = receiver.GetComponentInParent<Ownable>();
			if ( channel == receiver.Channel && own != null && own.Owner == Rpc.Caller ) receiver.Point( point );
		}
	}
}

[Icon( "memory" ), Title( "Wire Console Screen" )]
public sealed class SWConsole : SWMemoryEndpoint
{
	public override string DeviceName => "Console Screen";
	[Property, Hide] public ModelRenderer Lens { get; set; }
	public float CharX { get; set; }
	public float CharY { get; set; }
	public float Char { get; set; }
	public float CharParam { get; set; } = 999f;
	[Sync( SyncFlags.FromHost )] public string Page { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string Colors { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public Vector3 Cursor { get; set; }

	float[] _memory = new float[2048];
	bool _ready;
	bool _dirty = true;
	float _next;
	string _shown;
	string _colors;
	int _oldCursor = -1;
	float _oldHeight;
	SWDisplayTexture _surface = new SWDisplayTexture();
	Dictionary<char, Bitmap> _glyphs = new Dictionary<char, Bitmap>();

	void ReleaseGlyphs()
	{
		foreach ( var glyph in _glyphs.Values ) glyph.Dispose();
		_glyphs.Clear();
	}

	void Initialize()
	{
		if ( _ready ) return;
		_ready = true;
		_memory[2022] = 10.4f / 18.5f;
		for ( int i = 2025; i <= 2030; i++ ) _memory[i] = 1f;
		_memory[2032] = 29f;
		_memory[2034] = 17f;
		_memory[2043] = 0.5f;
		_memory[2044] = 0.25f;
		_memory[2047] = 1f;
	}

	public override float Read( float address )
	{
		Initialize();
		return address >= 0f && address < 2048f ? _memory[(int)address] : 0f;
	}

	// Copy from the far edge first so a move never reads an overwritten cell.
	void Shift( int dx, int dy )
	{
		int left = Math.Clamp( (int)_memory[2031], 0, 29 );
		int right = Math.Clamp( (int)_memory[2032], 0, 29 );
		int top = Math.Clamp( (int)_memory[2033], 0, 17 );
		int bottom = Math.Clamp( (int)_memory[2034], 0, 17 );
		for ( int j = top; j <= bottom; j++ )
		{
			int y = dy > 0 ? bottom + top - j : j;
			for ( int i = left; i <= right; i++ )
			{
				int x = dx > 0 ? right + left - i : i;
				int dest = 2 * (y * 30 + x);
				int src = 2 * ((y - dy) * 30 + x - dx);
				bool copy = x - dx >= left && x - dx <= right && y - dy >= top && y - dy <= bottom;
				_memory[dest] = copy ? _memory[src] : 0f;
				_memory[dest + 1] = copy ? _memory[src + 1] : 0f;
			}
		}
	}

	public override bool WriteCell( float address, float value )
	{
		if ( !(address >= 0f && address < 2048f) ) return false;
		Initialize();
		int i = (int)address;
		if ( i == 2022 ) return false;
		value = SWMath.Clean( value );
		if ( (i < 2000 || i == 2047) && _memory[i] == value ) return true;
		_memory[i] = value;
		_dirty = true;
		int n = (int)value;
		if ( i == 2019 ) Shift( 30, 0 );
		if ( i == 2037 ) Shift( Math.Clamp( n, -30, 30 ), 0 );
		if ( i == 2038 ) Shift( 0, -Math.Clamp( n, -18, 18 ) );
		if ( i == 2039 && n >= 0 && n < 18 )
			for ( int j = n * 60; j < n * 60 + 60; j++ ) _memory[j] = 0f;
		if ( i == 2040 && n >= 0 && n < 30 )
			for ( int j = n * 2; j < 1080; j += 60 ) { _memory[j] = 0f; _memory[j + 1] = 0f; }
		if ( i == 2041 ) ClearPage();
		return true;
	}
	public void Clk()
	{
		if ( Read( 2047f ) == 0f || CharX < 0f || CharX >= 30f || CharY < 0f || CharY >= 18f ) return;
		int i = ((int)CharY * 30 + (int)CharX) * 2;
		WriteCell( i, Char );
		WriteCell( i + 1, CharParam );
	}
	public void ClearPage()
	{
		for ( int i = 0; i < 1080; i++ ) _memory[i] = 0f;
		_dirty = true;
	}

	int Level( int digit, int channel )
	{
		float v = (digit % 10) * _memory[2025] * _memory[channel] + _memory[2036] / 28f;
		return Math.Clamp( (int)MathF.Round( v ), 0, 9 );
	}
	char Shade( int code ) => (char)(65 + 100 * Level( code / 100, 2028 ) + 10 * Level( code / 10, 2027 ) + Level( code, 2026 ));
	Color Decode( int n ) => new Color( n / 100 / 9f, n / 10 % 10 / 9f, n % 10 / 9f );

	public override float Evaluate( float dt )
	{
		Initialize();
		_next -= dt;
		if ( _dirty && _next <= 0f )
		{
			var page = new char[557];
			var colors = new char[1080];
			for ( int i = 0; i < 540; i++ )
			{
				int pos = i + i / 30;
				if ( i > 0 && i % 30 == 0 ) page[pos - 1] = '\n';
				int code = (int)_memory[i * 2];
				page[pos] = code >= 32 && code < 55296 ? (char)code : ' ';
				int attr = Math.Clamp( (int)_memory[i * 2 + 1], 0, 999999 );
				colors[2 * i] = Shade( attr % 1000 );
				colors[2 * i + 1] = Shade( attr >= 1000 ? attr / 1000 : Math.Clamp( (int)_memory[2042], 0, 999 ) );
			}
			Page = new string( page );
			Colors = new string( colors );
			Cursor = new Vector3( _memory[2046] > 0f ? Math.Clamp( (int)_memory[2045] / 2, 0, 539 ) : -1,
				SWMath.Limit( _memory[2043], 0.05f, 60f ), SWMath.Limit( _memory[2044], 0f, 1f ) );
			_next = 0.1f;
			_dirty = false;
		}
		return Read( AddrRead );
	}

	protected override void OnUpdate()
	{
		if ( !Lens.IsValid() ) { if ( _shown != Page ) Show( Page ); _shown = Page; return; }
		if ( Page.Length != 557 || Colors.Length != 1080 ) return;
		int cursor = Cursor.x >= 0f && Cursor.y > 0f && Time.Now % (2f * Cursor.y) < Cursor.y ? (int)Cursor.x : -1;
		if ( Page == _shown && Colors == _colors && _oldCursor == cursor && _oldHeight == Cursor.z ) return;
		var bitmap = _surface.Get( Lens, 600, 342 );
		for ( int i = 0; i < 540; i++ )
		{
			int pos = i + i / 30;
			if ( _shown != null && _colors != null && i != cursor && i != _oldCursor && Page[pos] == _shown[pos]
				&& Colors[2 * i] == _colors[2 * i] && Colors[2 * i + 1] == _colors[2 * i + 1] ) continue;
			int x = i % 30 * 20;
			int y = i / 30 * 19;
			int bg = (int)Colors[2 * i + 1] - 65;
			// The four-float DrawRect can cover adjacent, unchanged cells.
			var cell = new Rect( x, y, 20, 19 );
			bitmap.SetFill( Decode( bg ) );
			bitmap.DrawRect( cell );
			if ( Page[pos] != ' ' )
			{
				char ch = Page[pos];
				if ( !_glyphs.ContainsKey( ch ) )
				{
					// Bound retained masks to one page of distinct characters.
					if ( _glyphs.Count >= 540 ) ReleaseGlyphs();
					var mask = SWDisplayTexture.TextMask( ch.ToString(), 20, 19, 16 );
					if ( mask == null ) continue;
					_glyphs[ch] = mask;
				}
				var glyph = _glyphs[ch];
				glyph.Colorize( Decode( (int)Colors[2 * i] - 65 ) );
				bitmap.DrawBitmap( glyph, cell );
			}
			if ( cursor == i )
			{
				bitmap.SetFill( Decode( 999 - bg ) );
				bitmap.DrawRect( new Rect( x, y + 19f * (1f - Cursor.z), 20, 19f * Cursor.z ) );
			}
		}
		_surface.Upload();
		_shown = Page;
		_colors = Colors;
		_oldCursor = cursor;
		_oldHeight = Cursor.z;
	}
	protected override void OnDisabled()
	{
		ReleaseGlyphs();
		_surface.Release();
		_shown = null;
		_colors = null;
		base.OnDisabled();
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "CharX" ) && p.Changed ) { CharX = p.Value; Clk(); }
		if ( p.Number( "CharY" ) && p.Changed ) { CharY = p.Value; Clk(); }
		if ( p.Number( "Char" ) && p.Changed ) { Char = p.Value; Clk(); }
		if ( p.Number( "CharParam" ) && p.Changed ) { CharParam = p.Value; Clk(); }
		if ( p.Number( "Clk" ) && p.Changed ) { WriteCell( 2047, p.Value ); Clk(); }
		if ( p.Pulse( "Reset" ) ) { ClearPage(); WriteCell( 2046, 0 ); WriteCell( 2042, 0 ); }
		p.Reference( "Memory" );
	}
}

[Icon( "memory" ), Title( "Wire Display Switcher" )]
public sealed class SWVideoSwitch : SWNumber
{
	public override string DeviceName => "Display Switcher";
	public float Select { get; set; }
	public SWDevice Target { get; set; }
	public CameraFeed A { get; set; }
	public CameraFeed B { get; set; }
	public SWOutput Resolution { get; set; } = new SWOutput();

	TVEntity _tv;
	CameraFeed _previous;
	CameraFeed _current;
	public override GameObject Marked => _tv.IsValid() ? _tv.GameObject : null;
	void Restore()
	{
		if ( _tv.IsValid() && _tv.Display == _current ) { _tv.Display = _previous; _tv.GameObject.Network.Refresh(); }
		_tv = null;
		_current = null;
	}
	public override float Evaluate( float dt )
	{
		var obj = Target.IsValid() ? Resolve( Target ) : Support;
		var tv = CanChange( obj ) ? obj.GetComponentInParent<TVEntity>() : null;
		if ( _tv != tv ) Restore();
		if ( !tv.IsValid() ) { Send( Resolution, 0f ); return 0f; }
		if ( !_tv.IsValid() ) { _tv = tv; _previous = tv.Display; }
		_current = Select > 0f ? B : A;
		if ( _tv.Display != _current ) { _tv.Display = _current; _tv.GameObject.Network.Refresh(); }
		Send( Resolution, _current.IsValid() && _current.RenderTexture != null ? _current.RenderTexture.Width : 0f );
		return _current.IsValid() ? 1f : 0f;
	}
	protected override void ReleaseOutputs() { Restore(); Send( Resolution, 0f ); base.ReleaseOutputs(); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Select" ) ) Select = p.Value;
		if ( p.Link( "Target", SWLink.Entity ) ) Target = p.Source as SWDevice;
		if ( p.Link( "A", SWLink.Video ) ) A = p.Source as CameraFeed;
		if ( p.Link( "B", SWLink.Video ) ) B = p.Source as CameraFeed;
		p.Output( "Resolution", Resolution );
		p.Reference( "Screen", SWLink.Entity );
	}
}

[Icon( "memory" ), Title( "Wire HUD Indicator" )]
public sealed class SWHudIndicator : SWNumber
{
	public override string DeviceName => "HUD Indicator";
	[Property, ClientEditable] public int Slot { get; set; }
	[Property, ClientEditable] public float Low { get; set; }
	[Property, ClientEditable] public float High { get; set; } = 100f;
	public float A { get; set; }
	public float HideHUD { get; set; }

	[Sync( SyncFlags.FromHost )] public bool Hidden { get; set; }
	GameObject _ui;
	Sandbox.UI.Label _label;
	Sandbox.UI.Panel _fill;
	int _slot = -1;
	public override float Evaluate( float dt ) { Hidden = HideHUD > 0f; return A; }
	void Close()
	{
		if ( _ui.IsValid() ) _ui.Destroy();
		_ui = null;
		_fill = null;
		_label = null;
	}
	protected override void OnUpdate()
	{
		base.OnUpdate();
		var owner = GetComponentInParent<Ownable>();
		if ( Hidden || owner == null || owner.Owner != Connection.Local || !Hud.IsVisible( HudElement.ToolInfo ) ) { Close(); return; }
		if ( _slot != Slot ) Close();
		if ( !_ui.IsValid() )
		{
			_slot = Slot;
			_ui = new GameObject( true, "Wire indicator" );
			_ui.NetworkMode = NetworkMode.Never;
			_ui.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
			var root = _ui.AddComponent<ScreenPanel>().GetPanel();
			var box = root.AddChild<Sandbox.UI.Panel>();
			box.Style.Set( "position:absolute; right:40px; top:" + (150 + Math.Clamp( Slot, 0, 9 ) * 72) + "px; width:270px; padding:10px; background-color:#101a25ed; border-radius:6px; flex-direction:column; pointer-events:none;" );
			_label = box.AddChild<Sandbox.UI.Label>();
			_label.Style.Set( "font-size:20px; color:white; white-space:nowrap; overflow:hidden;" );
			_label.Tokenize = false;
			_fill = box.AddChild<Sandbox.UI.Panel>();
			_fill.Style.Set( "height:6px; background-color:#68e4c4;" );
		}
		_label.Text = SignalDisplayName + "   " + SWMath.Format( Reading );
		_fill.Style.Width = Sandbox.UI.Length.Percent( 100f * SWMath.Limit( SWMath.Divide( Reading - Low, High - Low ), 0f, 1f ) );
	}
	protected override void OnDisabled() { Close(); base.OnDisabled(); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A" ) ) A = p.Value;
		if ( p.Number( "HideHUD" ) ) HideHUD = p.Value;
	}
}

[Icon( "memory" ), Title( "Wire Pointer Receiver" )]
public sealed class SWLaserReceiver : SWVectorSource
{
	public override string DeviceName => "Pointer Receiver";
	[Property, ClientEditable] public int Channel { get; set; }
	public SWOutput ActiveSignal { get; set; } = new SWOutput();

	Vector3 _point;
	float _life;
	public void Point( Vector3 position ) { _point = position; _life = 0.25f; }
	public override Vector3 Calculate( float dt )
	{
		_life -= dt;
		Send( ActiveSignal, _life > 0f ? 1f : 0f );
		return _point;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( ActiveSignal, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Output( "Active", ActiveSignal );
		p.Reference( "Pos" );
	}
}
