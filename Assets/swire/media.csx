[HiddenToolMode]
[Title( "Wire Pointer" ), Group( "Wire" ), Icon( "my_location" )]
public sealed class SWPointer : ToolMode
{
	[Property] public int Channel { get; set; }
	public override string Description => "Set the same channel on your Pointer Receiver. Hold primary to send the point you aim at.";
	public override string PrimaryAction => "Hold to send position";
	public override string SecondaryAction => "Link receiver";
	public override string ReloadAction => "Unlink receiver";
	SWLaserReceiver _linked;
	bool _direct;
	int _linkedChannel;
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void LinkReceiver( SWLaserReceiver receiver, int channel )
	{
		if ( !Active || !Player.IsValid() || Player.Network.Owner != Rpc.Caller ) return;
		if ( receiver.IsValid() && (receiver.Scene != Scene || !CanTarget(receiver.GameObject) ||
			(receiver.WorldPosition-Player.EyeTransform.Position).Length > ToolTraceDistance) ) return;
		_linked = receiver;
		_linkedChannel = channel;
		_direct = true;
	}
	float _next;
	public override void OnControl()
	{
		var hit = TraceSelect();
		IsValidState = hit.IsValid() && !hit.IsPlayer;
		if ( Input.Pressed("reload") ) { LinkReceiver(null,Channel); return; }
		if ( IsValidState && Input.Pressed("attack2") )
		{
			var receiver = hit.GameObject.GetComponentInParent<SWLaserReceiver>();
			if ( receiver.IsValid() ) { LinkReceiver(receiver,Channel); ShootEffects(hit); }
			return;
		}
		if ( !IsValidState || !Input.Down( "attack1" ) || Time.Now < _next ) return;
		_next = Time.Now + 0.06f;
		PointRequest( Channel );
		ShootEffects( hit );
	}
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void PointRequest( int channel )
	{
		if ( !Active || !Player.IsValid() ) return;
		var eye = Player.EyeTransform;
		var hit = Scene.Trace.FromTo( eye.Position, eye.Position + eye.Forward * 4096f ).IgnoreGameObjectHierarchy( Player.GameObject ).Run();
		if ( !hit.Hit || (hit.GameObject.IsValid() && hit.GameObject.GetComponentInParent<Player>().IsValid()) ) return;
		if ( _linked.IsValid() )
		{
			if ( CanTarget(_linked.GameObject) ) _linked.Point(hit.EndPosition,hit.Normal,hit.GameObject,hit.Distance);
			return;
		}
		if ( _direct && channel == _linkedChannel ) return;
		_direct = false;
		foreach ( var receiver in Scene.GetAllComponents<SWLaserReceiver>() )
		{
			var own = receiver.GetComponentInParent<Ownable>();
			if ( channel == receiver.Channel && own != null && own.Owner == Rpc.Caller ) receiver.Point( hit.EndPosition, hit.Normal, hit.GameObject, hit.Distance );
		}
	}
}

[Icon( "memory" ), Title( "Wire Console Screen" )]
public sealed class SWConsole : SWMemoryEndpoint
{
	public override string DeviceName => "Console Screen";
	[Property, Hide] public ModelRenderer Lens { get; set; }
	[Property, Hide] public ModelRenderer Case { get; set; }
	[Property, Hide] public ModelRenderer Stripe { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 1, 120 ), Title( "Width (characters)" )] public int Columns { get; set; } = 30;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 1, 60 ), Title( "Height (characters)" )] public int Rows { get; set; } = 18;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 8, 64 ), Title( "Character size" )] public int FontSize { get; set; } = 16;
	public float CharX { get; set; }
	public float CharY { get; set; }
	public float Char { get; set; }
	public float CharParam { get; set; } = 999f;
	[Sync( SyncFlags.FromHost )] public string Page { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string Colors { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public Vector3 Cursor { get; set; }

	float[] _memory = new float[2048];
	// The full page is linear at 2048. Legacy addresses below 2000 alias its beginning.
	const int PageBase = 2048;
	float[] _cells;
	int _columns;
	int _rows;
	int _shownColumns;
	int _shownRows;
	Vector2 _caseSize;
	bool _dirty = true;
	float _next;
	string _shown;
	string _colors;
	int _oldCursor = -1;
	float _oldHeight;
	SWDisplayTexture _surface = new SWDisplayTexture();
	public Bitmap Picture => _surface.Picture;
	Dictionary<char, Bitmap> _glyphs = new Dictionary<char, Bitmap>();

	void ReleaseGlyphs()
	{
		foreach ( var glyph in _glyphs.Values ) glyph.Dispose();
		_glyphs.Clear();
	}

	public static Vector2 Footprint( int columns, int rows, int fontSize )
	{
		// Keep the original cell dimensions at size 16. The bezel stays fixed.
		float scale = Math.Clamp( fontSize, 8, 64 ) / 16f;
		float width = Math.Clamp( columns, 1, 120 ) * (18.5f / 30f) * scale;
		float height = Math.Clamp( rows, 1, 60 ) * (10.4f / 18f) * scale;
		return new Vector2( height + 3.6f, width + 1.5f );
	}

	void ResizeCase()
	{
		var size = Footprint( Columns, Rows, FontSize );
		if ( _caseSize == size ) return;
		if ( !Case.IsValid() || !Lens.IsValid() || !Stripe.IsValid() ) return;
		_caseSize = size;
		// The console prefab rotates the lens by 90 degrees for text UVs.
		SWDigital.ResizeScreen( size, 1f, Case, Lens, Stripe, GetComponent<BoxCollider>(), true );
	}

	void Initialize()
	{
		if ( _columns == Columns && _rows == Rows && _cells != null ) return;
		bool first = _cells == null;
		_columns = Math.Clamp( Columns, 1, 120 );
		_rows = Math.Clamp( Rows, 1, 60 );
		if ( Columns != _columns ) Columns = _columns;
		if ( Rows != _rows ) Rows = _rows;
		_memory[2023] = _columns;
		_memory[2024] = _rows;
		_cells = new float[2 * _columns * _rows];
		_dirty = true;
		_next = 0f;
		_memory[2031] = 0;
		_memory[2032] = _columns - 1;
		_memory[2033] = 0;
		_memory[2034] = _rows - 1;
		_memory[2045] = 0;
		_memory[2046] = 0;
		if ( !first ) return;
		for ( int i = 2025; i <= 2030; i++ ) _memory[i] = 1f;
		_memory[2043] = 0.5f;
		_memory[2044] = 0.25f;
		_memory[2047] = 1f;
	}

	bool Mapped( float address )
	{
		if ( !(address >= 0 && address < PageBase + _cells.Length) || address != MathF.Floor( address ) ) return false;
		if ( address >= PageBase ) return true;
		if ( address < 2000 ) return address < _cells.Length;
		return address == 2019 || address >= 2022 && address != 2035;
	}

	public override float Read( float address )
	{
		Initialize();
		if ( !Mapped( address ) ) return 0f;
		int i = (int)address;
		if ( i == 2022 )
		{
			var size = Footprint( _columns, _rows, FontSize );
			return (size.x - 3.6f) / (size.y - 1.5f);
		}
		if ( i >= PageBase ) return _cells[i - PageBase];
		if ( i < 2000 && i < _cells.Length ) return _cells[i];
		return _memory[i];
	}

	// Copy from the far edge first so a move never reads an overwritten cell.
	void Shift( int dx, int dy )
	{
		int left = Math.Clamp( (int)_memory[2031], 0, _columns - 1 );
		int right = Math.Clamp( (int)_memory[2032], 0, _columns - 1 );
		int top = Math.Clamp( (int)_memory[2033], 0, _rows - 1 );
		int bottom = Math.Clamp( (int)_memory[2034], 0, _rows - 1 );
		for ( int j = top; j <= bottom; j++ )
		{
			int y = dy > 0 ? bottom + top - j : j;
			for ( int i = left; i <= right; i++ )
			{
				int x = dx > 0 ? right + left - i : i;
				int dest = 2 * (y * _columns + x);
				int src = 2 * ((y - dy) * _columns + x - dx);
				bool copy = x - dx >= left && x - dx <= right && y - dy >= top && y - dy <= bottom;
				_cells[dest] = copy ? _cells[src] : 0f;
				_cells[dest + 1] = copy ? _cells[src + 1] : 0f;
			}
		}
	}

	public override bool WriteCell( float address, float value )
	{
		Initialize();
		if ( !Mapped( address ) || !float.IsFinite( value ) ) return false;
		int i = (int)address;
		if ( i == 2022 || i == 2023 || i == 2024 ) return false;
		value = SWMath.Clean( value );
		if ( i >= PageBase || (i < 2000 && i < _cells.Length) )
		{
			int index = i >= PageBase ? i - PageBase : i;
			if ( _cells[index] != value ) _dirty = true;
			_cells[index] = value;
			return true;
		}
		if ( i == 2039 && !(value >= 0 && value < _rows) || i == 2040 && !(value >= 0 && value < _columns) ) return false;
		if ( i == 2045 && !(value >= 0 && value < Math.Min( 2000, _cells.Length ) || value >= PageBase && value < PageBase + _cells.Length) ) return false;
		if ( i == 2047 && _memory[i] == value ) return true;
		_memory[i] = value;
		_dirty = true;
		int n = (int)value;
		if ( i == 2019 ) Shift( _columns, 0 );
		if ( i == 2037 ) Shift( Math.Clamp( n, -_columns, _columns ), 0 );
		if ( i == 2038 ) Shift( 0, -Math.Clamp( n, -_rows, _rows ) );
		if ( i == 2039 && n >= 0 && n < _rows )
			for ( int j = n * 2 * _columns; j < (n + 1) * 2 * _columns; j++ ) _cells[j] = 0f;
		if ( i == 2040 && n >= 0 && n < _columns )
			for ( int j = n * 2; j < _cells.Length; j += 2 * _columns ) { _cells[j] = 0f; _cells[j + 1] = 0f; }
		if ( i == 2041 ) ClearPage();
		return true;
	}
	public void Clk()
	{
		if ( Read( 2047f ) == 0f || !(CharX >= 0f && CharX < _columns && CharY >= 0f && CharY < _rows) ) return;
		int i = PageBase + ((int)CharY * _columns + (int)CharX) * 2;
		WriteCell( i, Char );
		WriteCell( i + 1, CharParam );
	}
	public void ClearPage()
	{
		Initialize();
		for ( int i = 0; i < _cells.Length; i++ ) _cells[i] = 0f;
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
		ResizeCase();
		_next -= dt;
		if ( _dirty && _next <= 0f )
		{
			var page = new char[_columns * _rows + _rows - 1];
			var colors = new char[_cells.Length];
			for ( int i = 0; i < _columns * _rows; i++ )
			{
				int pos = i + i / _columns;
				if ( i > 0 && i % _columns == 0 ) page[pos - 1] = '\n';
				int code = (int)_cells[i * 2];
				page[pos] = code >= 32 && code < 55296 ? (char)code : ' ';
				int attr = Math.Clamp( (int)_cells[i * 2 + 1], 0, 999999 );
				colors[2 * i] = Shade( attr % 1000 );
				colors[2 * i + 1] = Shade( attr >= 1000 ? attr / 1000 : Math.Clamp( (int)_memory[2042], 0, 999 ) );
			}
			Page = new string( page );
			Colors = new string( colors );
			int address = (int)_memory[2045];
			if ( address >= PageBase ) address -= PageBase;
			Cursor = new Vector3( _memory[2046] > 0f ? Math.Clamp( address / 2, 0, _columns * _rows - 1 ) : -1,
				SWMath.Limit( _memory[2043], 0.05f, 60f ), SWMath.Limit( _memory[2044], 0f, 1f ) );
			_next = 0.1f;
			_dirty = false;
		}
		return Read( AddrRead );
	}

	protected override void OnUpdate()
	{
		if ( !Lens.IsValid() ) { if ( _shown != Page ) Show( Page ); _shown = Page; return; }
		if ( !Networking.IsHost ) ResizeCase();
		int columns = Math.Clamp( Columns, 1, 120 );
		int rows = Math.Clamp( Rows, 1, 60 );
		if ( Page.Length != columns * rows + rows - 1 || Colors.Length != columns * rows * 2 ) return;
		if ( columns != _shownColumns || rows != _shownRows )
		{
			_surface.Release();
			_shownColumns = columns;
			_shownRows = rows;
			_shown = null;
			_colors = null;
		}
		int cursor = Cursor.x >= 0f && Cursor.y > 0f && Time.Now % (2f * Cursor.y) < Cursor.y ? (int)Cursor.x : -1;
		if ( Page == _shown && Colors == _colors && _oldCursor == cursor && _oldHeight == Cursor.z ) return;
		var bitmap = _surface.Get( Lens, columns * 20, rows * 19 );
		for ( int i = 0; i < columns * rows; i++ )
		{
			int pos = i + i / columns;
			if ( _shown != null && _colors != null && i != cursor && i != _oldCursor && Page[pos] == _shown[pos]
				&& Colors[2 * i] == _colors[2 * i] && Colors[2 * i + 1] == _colors[2 * i + 1] ) continue;
			int x = i % columns * 20;
			int y = i / columns * 19;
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
					// Bound retained masks to the original cache budget.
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
		if ( _tv.IsValid() && _tv.Display == _current ) { _tv.Display = _previous.IsValid() ? _previous : null; _tv.GameObject.Network.Refresh(); }
		_tv = null;
		_previous = null;
		_current = null;
	}
	public override float Evaluate( float dt )
	{
		var obj = Target.IsValid() ? Resolve( Target ) : Support;
		var tv = CanChange( obj ) ? obj.GetComponentInParent<TVEntity>() : null;
		if ( _tv != tv ) Restore();
		if ( !tv.IsValid() ) { Send( Resolution, 0f ); return 0f; }
		var next = Select > 0f ? B : A;
		if ( !_tv.IsValid() || next != _current )
		{
			if ( !_tv.IsValid() || tv.Display != _current ) _previous = tv.Display;
			_tv = tv;
			_current = next;
			if ( tv.Display != next ) { tv.Display = next; tv.GameObject.Network.Refresh(); }
		}
		var feed = tv.Display;
		Send( Resolution, feed.IsValid() && feed.RenderTexture != null ? feed.RenderTexture.Width : 0f );
		return feed.IsValid() ? 1f : 0f;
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

public enum SWGaugeStyle { Bar, Number, Gradient, Circle, SemiCircle }

[Icon( "memory" ), Title( "Wire HUD Indicator" )]
public sealed class SWHudIndicator : SWNumber
{
	public override string DeviceName => "HUD Indicator";
	[Property, ClientEditable] public SWGaugeStyle Style { get; set; }
	[Property, ClientEditable] public bool ShowOwner { get; set; }
	[Property, ClientEditable] public bool AllowGuests { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public string Occupants { get; set; } = "";
	SWViewers _viewers = new SWViewers();
	bool _toggle;
	float _poll;
	SWGaugeStyle _style;
	List<Sandbox.UI.Panel> _ticks = new List<Sandbox.UI.Panel>();
	public void Toggle() { _toggle = !_toggle; }
	protected override Component CreateAdapter()
	{
		var use = GameObject.AddComponent<SWHudUse>( false );
		use.Device = this;
		return use;
	}
	[Property, ClientEditable, Title( "HUD X" )] public int HudX { get; set; } = 22;
	[Property, ClientEditable, Title( "HUD Y" )] public int HudY { get; set; } = 200;
	[Property, ClientEditable] public Color LowColour { get; set; } = Color.Red;
	[Property, ClientEditable] public Color HighColour { get; set; } = Color.Green;
	[Property, ClientEditable] public float StartAngle { get; set; }
	int _x, _y;
	float _start;
	[Property, ClientEditable] public int Slot { get; set; }
	[Property, ClientEditable] public float Low { get; set; }
	[Property, ClientEditable] public float High { get; set; } = 1f;
	public float A { get; set; }
	public float HideHUD { get; set; }

	[Sync( SyncFlags.FromHost )] public bool Hidden { get; set; }
	GameObject _ui;
	Sandbox.UI.Label _label;
	Sandbox.UI.Panel _fill;
	int _slot = -1;
	public override float Evaluate( float dt )
	{
		_poll -= dt;
		if ( _poll <= 0f ) { _poll = 0.1f; Occupants = _viewers.Occupants( this ); }
		Hidden = HideHUD > 0f;
		return A;
	}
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
		bool mine = owner.IsValid() && owner.Owner == Connection.Local;
		bool visible = SWViewers.Local( Occupants ) || (mine ? ShowOwner != _toggle : AllowGuests && _toggle);
		if ( Hidden || !visible || !Hud.IsVisible( HudElement.ToolInfo ) ) { Close(); return; }
		if ( _slot != Slot || _style != Style || _x != HudX || _y != HudY || _start != StartAngle ) Close();
		_x = HudX; _y = HudY; _start = StartAngle;
		if ( !_ui.IsValid() )
		{
			_slot = Slot;
			_style = Style;
			_ticks.Clear();
			_ui = new GameObject( true, "Wire indicator" );
			_ui.NetworkMode = NetworkMode.Never;
			_ui.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
			var root = _ui.AddComponent<ScreenPanel>().GetPanel();
			var box = root.AddChild<Sandbox.UI.Panel>();
			box.Style.Set( "position:absolute; " + (HudX<0 ? "right:40px" : "left:"+HudX+"px") + "; top:" + (HudY>=0 ? HudY : 150 + Math.Clamp( Slot, 0, 9 ) * 72) + "px; width:270px; padding:10px; background-color:#101a25ed; border-radius:6px; flex-direction:column; pointer-events:none;" );
			_label = box.AddChild<Sandbox.UI.Label>();
			_label.Style.Set( "font-size:20px; color:white; white-space:nowrap; overflow:hidden;" );
			_label.Tokenize = false;
			_fill = box.AddChild<Sandbox.UI.Panel>();
			_fill.Style.Set( "height:6px; background-color:#68e4c4;" );
			if ( Style == SWGaugeStyle.Number || Style == SWGaugeStyle.Circle || Style == SWGaugeStyle.SemiCircle )
				_fill.Style.Display = Sandbox.UI.DisplayMode.None;
			if ( Style == SWGaugeStyle.Circle || Style == SWGaugeStyle.SemiCircle )
			{
				box.Style.Height = Sandbox.UI.Length.Pixels( 60f );
				for ( int i = 0; i < 24; i++ )
				{
					float a = MathF.PI * (StartAngle/180f + i / (Style == SWGaugeStyle.Circle ? 12f : 23f));
					var tick = box.AddChild<Sandbox.UI.Panel>();
					tick.Style.Set( "position:absolute; width:4px; height:4px; border-radius:2px;" );
					tick.Style.Left = Sandbox.UI.Length.Pixels( 236f + 20f*MathF.Cos(a) );
					tick.Style.Top = Sandbox.UI.Length.Pixels( 28f + 20f*MathF.Sin(a) );
					_ticks.Add( tick );
				}
			}
		}
		_label.Text = SignalDisplayName + "   " + SWMath.Format( Reading );
		float fraction = SWMath.Limit( SWMath.Divide( Reading - Low, High - Low ), 0f, 1f );
		_fill.Style.Width = Sandbox.UI.Length.Percent( 100f * fraction );
		_fill.Style.BackgroundColor = Color.Lerp(LowColour,HighColour,fraction);
		for ( int i = 0; i < _ticks.Count; i++ )
			_ticks[i].Style.BackgroundColor = i < 24f*fraction ? Color.Lerp(LowColour,HighColour,fraction) : Color.Gray;
	}
	protected override void OnDisabled() { Close(); base.OnDisabled(); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A" ) ) A = p.Value;
		_viewers.Ports( p );
		if ( p.Number( "HideHUD" ) ) HideHUD = p.Value;
	}
}

[Icon( "memory" ), Title( "Wire Pointer Receiver" )]
public sealed class SWLaserReceiver : SWVectorSource
{
	public override string DeviceName => "Pointer Receiver";
	[Property, ClientEditable] public int Channel { get; set; }
	public SWOutput ActiveSignal { get; set; } = new SWOutput();

	public SWOutput Distance { get; set; } = new SWOutput();
	Vector3 _point;
	Vector3 _normal;
	GameObject _hit;
	float _distance;
	float _life;
	public override GameObject Marked => _life > 0f ? _hit : null;
	public override Vector3 PositionAt( int slot ) => _life > 0f ? _normal : Vector3.Zero;
	public void Point( Vector3 position ) { Point( position, Vector3.Zero, null, (position - WorldPosition).Length ); }
	public void Point( Vector3 position, Vector3 normal, GameObject hit, float distance )
	{
		SetTrace( hit, position, normal, distance );
		_point = position;
		_normal = normal;
		_hit = hit;
		_distance = distance;
		_life = 0.25f;
	}
	public override Vector3 Calculate( float dt )
	{
		_life -= dt;
		Send( ActiveSignal, _life > 0f ? 1f : 0f );
		Send( Distance, _life > 0f ? _distance : 0f );
		if ( _life <= 0f )
		{
			_hit = null;
			SetTrace( null, Vector3.Zero, Vector3.Zero, 0f );
		}
		return _point;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_life = 0f;
		_hit = null;
		SetTrace( null, Vector3.Zero, Vector3.Zero, 0f );
		Send( ActiveSignal, 0f );
		Send( Distance, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Output( "Active", ActiveSignal );
		p.Reference( "RangerData", SWLink.Ranger );
		p.Output( "Distance", Distance );
		p.Reference( "Pos" );
		p.Reference( "Normal", SWLink.Vector, 1 );
		p.Reference( "Entity", SWLink.Entity );
	}
}
