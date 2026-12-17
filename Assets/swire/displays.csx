// Owns the client bitmap, texture and per-display material copy.
public sealed class SWDisplayTexture
{
	ModelRenderer Lens;
	Bitmap _bitmap;
	Texture _texture;
	Material _original;
	Material _copy;

	public Bitmap Get( ModelRenderer lens, int width, int height )
	{
		Lens = lens;
		if ( _bitmap == null )
		{
			_bitmap = new Bitmap( width, height );
			_texture = Texture.Create( width, height ).WithDynamicUsage().Finish();
			_original = Lens.MaterialOverride;
			_copy = _original.CreateCopy();
			_copy.Set( "g_tColor", _texture );
			Lens.MaterialOverride = _copy;
		}
		return _bitmap;
	}
	public void Upload() { _texture.Update( _bitmap ); }
	public void Release()
	{
		if ( _copy != null )
		{
			if ( Lens.IsValid() && Lens.MaterialOverride == _copy ) Lens.MaterialOverride = _original;
			_copy.ReleaseCopy();
			_copy = null;
		}
		if ( _texture != null ) _texture.Dispose();
		if ( _bitmap != null ) _bitmap.Dispose();
		_bitmap = null;
		_texture = null;
		Lens = null;
	}
}

public class SWCanvas : SWDevice
{
	[Property, Hide] public ModelRenderer Lens { get; set; }
	[Sync( SyncFlags.FromHost )] public string Frame { get; private set; } = "";
	protected void Submit( string frame ) { Frame = frame; }
	protected virtual int TextureWidth => 256;
	protected virtual int TextureHeight => 256;
	protected virtual Color Tint => Color.White;
	protected virtual void Paint( Bitmap bitmap, string previous ) {}
	SWDisplayTexture _surface = new SWDisplayTexture();
	string _last;

	protected override void OnUpdate()
	{
		if ( Lens == null || Frame == null || Frame.Length == 0 ) return;
		Lens.Tint = Tint;
		if ( Frame == _last ) return;
		Paint( _surface.Get( Lens, TextureWidth, TextureHeight ), _last );
		_surface.Upload();
		_last = Frame;
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		_surface.Release();
		_last = null;
	}
}

// 32 x 16 retained pixels. Each character stores a 4-bit intensity.
// Only changed frames are sent, with at most ten updates per second.
public class SWRaster : SWCanvas
{
	[Property, ClientEditable] public Color Ink { get; set; } = new Color( 0.1f, 0.95f, 0.65f );
	protected override int TextureWidth => 16;
	protected override int TextureHeight => 32;
	protected override Color Tint => Ink;

	char[] _pixels = new char[512];
	bool _dirty;
	float _next;

	protected override void OnStart()
	{
		if ( Networking.IsHost ) Fill( 0 );
	}

	protected void Plot( int x, int y, int value )
	{
		if ( x < 0 || x >= 32 || y < 0 || y >= 16 ) return;
		int i = y * 32 + x;
		char level = (char)(65 + Math.Clamp( value, 0, 15 ));
		if ( _pixels[i] == level ) return;
		_pixels[i] = level;
		_dirty = true;
	}

	protected void Fill( int value )
	{
		for ( int i = 0; i < 512; i++ ) _pixels[i] = (char)(65 + Math.Clamp( value, 0, 15 ));
		_dirty = true;
	}

	protected override void Step( float dt )
	{
		_next -= dt;
		if ( _next > 0f || !_dirty ) return;
		_next = 0.1f;
		Submit( new string( _pixels ) );
		_dirty = false;
	}

	protected override void Paint( Bitmap bitmap, string previous )
	{
		if ( Frame.Length != 512 ) return;
		for ( int i = 0; i < 512; i++ )
		{
			if ( previous != null && previous[i] == Frame[i] ) continue;
			float v = (((int)Frame[i] - 65) & 15) / 15f;
			// The top face of the case maps U bottom-to-top and V left-to-right.
			bitmap.SetPixel( 15 - i / 32, i % 32, new Color( v, v, v ) );
		}
	}
}

[Icon( "grid_on" ), Title( "Wire Digital Screen" )]
public sealed class SWDigital : SWMemoryEndpoint
{
	[Property, Hide] public ModelRenderer Lens { get; set; }
	[Property, ClientEditable] public Color Ink { get; set; } = new Color( 0.1f, 0.95f, 0.65f );
	[Property, ClientEditable] public bool RGB { get; set; }
	[Sync( SyncFlags.FromHost )] public string Frame { get; private set; } = "";
	public float PixelX { get; set; }
	public float PixelY { get; set; }
	public float PixelR { get; set; }
	public float PixelG { get; set; }
	public float PixelB { get; set; }
	public override string DeviceName => "Digital";

	int _width = 32;
	int _height = 16;
	int _mode = -1;
	bool _rgb;
	bool _dirty = true;
	float _clock = 1f;
	float _next;
	int[] _cells;
	char[] _frame;
	SWDisplayTexture _surface = new SWDisplayTexture();
	string _shown;

	void Configure()
	{
		if ( _mode < 0 || RGB != _rgb )
		{
			_rgb = RGB;
			_mode = RGB ? 2 : 4;
			_cells = null;
		}
		if ( _cells != null ) return;
		int count = _width * _height;
		_cells = new int[_mode == 1 ? count * 3 : count];
		// Two 12-bit code units per RGB pixel avoid surrogate characters.
		_frame = new char[3 + count * 2];
		_frame[0] = (char)(65 + _width);
		_frame[1] = (char)(65 + _height);
		_frame[2] = (char)(65 + _mode);
		for ( int i = 3; i < _frame.Length; i++ ) _frame[i] = 'A';
		_dirty = true;
	}

	int Pack( int r, int g, int b ) => (Math.Clamp( r, 0, 255 ) << 16) | (Math.Clamp( g, 0, 255 ) << 8) | Math.Clamp( b, 0, 255 );
	void Recolor( int pixel )
	{
		int n = _cells[pixel];
		int rgb = n;
		if ( _mode == 0 )
		{
			int gray = n % 1000;
			rgb = Pack( gray + n / 100000 % 10 * 28, gray + n / 10000 % 10 * 28, gray + n / 1000 % 10 * 28 );
		}
		if ( _mode == 1 ) rgb = Pack( _cells[pixel * 3], _cells[pixel * 3 + 1], _cells[pixel * 3 + 2] );
		if ( _mode == 3 ) rgb = Pack( n / 1000000 % 1000, n / 1000 % 1000, n % 1000 );
		if ( _mode == 4 ) rgb = Pack( n, n, n );
		_frame[3 + pixel * 2] = (char)(65 + ((rgb >> 12) & 4095));
		_frame[4 + pixel * 2] = (char)(65 + (rgb & 4095));
		_dirty = true;
	}

	void Set( int pixel, int value )
	{
		if ( _mode == 1 )
		{
			_cells[pixel * 3] = (value >> 16) & 255;
			_cells[pixel * 3 + 1] = (value >> 8) & 255;
			_cells[pixel * 3 + 2] = value & 255;
		}
		else _cells[pixel] = value;
		Recolor( pixel );
	}

	public override float Read( float address )
	{
		Configure();
		if ( !(address >= 0f && address <= 1048575f) ) return 0f;
		int a = (int)address;
		if ( a < _cells.Length ) return _cells[a];
		if ( a == 1048569 ) return _mode;
		if ( a == 1048572 ) return _height;
		if ( a == 1048573 ) return _width;
		if ( a == 1048575 ) return _clock;
		return 0f;
	}
	public override bool WriteCell( float address, float value )
	{
		Configure();
		if ( !(address >= 0f && address <= 1048575f) ) return false;
		int a = (int)address;
		int n = Math.Max( 0, (int)SWMath.Clean( value ) );
		if ( a < _cells.Length )
		{
			if ( _cells[a] == n ) return true;
			_cells[a] = n;
			Recolor( _mode == 1 ? a / 3 : a );
			return true;
		}
		if ( a == 1048575 ) { _clock = value; return true; }
		if ( a == 1048574 ) { Fill( n ); return true; }
		if ( a == 1048570 ) { EraseRow( n ); return true; }
		if ( a == 1048571 ) { EraseColumn( n ); return true; }
		if ( a == 1048569 && n <= 4 ) { if ( n == _mode ) return true; _mode = n; }
		else if ( a == 1048572 ) { n = Math.Clamp( n, 1, 64 ); if ( n == _height ) return true; _height = n; }
		else if ( a == 1048573 ) { n = Math.Clamp( n, 1, 64 ); if ( n == _width ) return true; _width = n; }
		else return false;
		_cells = null;
		Configure();
		return true;
	}

	int Pixel() => _mode == 1 || (_mode == 2 && RGB) ? Pack( (int)PixelR, (int)PixelG, (int)PixelB ) : Math.Max( 0, (int)PixelG );
	void Draw()
	{
		Configure();
		if ( _clock == 0f || PixelX < 0f || PixelX >= _width || PixelY < 0f || PixelY >= _height ) return;
		Set( (int)PixelY * _width + (int)PixelX, Pixel() );
	}
	public void Clk( float value ) { _clock = value; if ( value > 0f ) Draw(); }
	void Fill( int value ) { for ( int i = 0; i < _width * _height; i++ ) Set( i, value ); }
	public void Clear() { Configure(); Fill( 0 ); }
	public void Flood() { Configure(); Fill( Pixel() ); }
	void EraseRow( int y )
	{
		if ( y < 0 || y >= _height ) return;
		for ( int x = 0; x < _width; x++ ) Set( y * _width + x, 0 );
	}
	void EraseColumn( int x )
	{
		if ( x < 0 || x >= _width ) return;
		for ( int y = 0; y < _height; y++ ) Set( y * _width + x, 0 );
	}
	public override float Evaluate( float dt )
	{
		Configure();
		_next -= dt;
		if ( _next <= 0f && _dirty )
		{
			Frame = new string( _frame );
			_dirty = false;
			_next = 0.1f;
		}
		return Read( AddrRead );
	}

	public int FramePixel( int i ) => (((int)Frame[3 + i * 2] - 65) << 12) | ((int)Frame[4 + i * 2] - 65);
	protected override void OnUpdate()
	{
		if ( !Lens.IsValid() || Frame == null || Frame.Length < 5 ) return;
		Lens.Tint = Frame[2] == 'E' ? Ink : Color.White;
		if ( _shown == Frame ) return;
		int w = (int)Frame[0] - 65;
		int h = (int)Frame[1] - 65;
		if ( w <= 0 || h <= 0 || Frame.Length != w * h * 2 + 3 ) return;
		if ( _shown != null && (_shown[0] != Frame[0] || _shown[1] != Frame[1]) )
		{
			_surface.Release();
			_shown = null;
		}
		var bitmap = _surface.Get( Lens, h, w );
		for ( int i = 0; i < w * h; i++ )
		{
			int offset = 3 + i * 2;
			if ( _shown != null && Frame[offset] == _shown[offset] && Frame[offset + 1] == _shown[offset + 1] ) continue;
			int n = FramePixel( i );
			bitmap.SetPixel( h - 1 - i / w, i % w, new Color( (n >> 16) / 255f, ((n >> 8) & 255) / 255f, (n & 255) / 255f ) );
		}
		_surface.Upload();
		_shown = Frame;
	}
	protected override void OnDisabled()
	{
		_surface.Release();
		_shown = null;
		base.OnDisabled();
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "PixelX" ) && p.Changed ) { PixelX = p.Value; Draw(); }
		if ( p.Number( "PixelY" ) && p.Changed ) { PixelY = p.Value; Draw(); }
		if ( p.Number( "PixelR" ) && p.Changed ) { PixelR = p.Value; Draw(); }
		if ( p.Number( "PixelG" ) && p.Changed ) { PixelG = p.Value; Draw(); }
		if ( p.Number( "PixelB" ) && p.Changed ) { PixelB = p.Value; Draw(); }
		if ( p.Pulse( "Clear" ) ) Clear();
		if ( p.Number( "Clk" ) && p.Changed ) Clk( p.Value );
		if ( p.Pulse( "Flood" ) ) Flood();
		if ( p.Number( "FillColor" ) && p.Changed ) WriteCell( 1048574, p.Value );
		if ( p.Number( "ClearRow" ) && p.Changed ) WriteCell( 1048570, p.Value );
		if ( p.Number( "ClearCol" ) && p.Changed ) WriteCell( 1048571, p.Value );
		if ( p.Pulse( "ClearColumn" ) ) { Configure(); EraseColumn( (int)PixelX ); }
		p.Reference( "Memory" );
	}
}

[Icon( "show_chart" ), Title( "Wire Oscilloscope" )]
public sealed class SWScope : SWRaster
{
	public float X { get; set; }
	public float Y { get; set; }
	public float Hold { get; set; }
	[Property, ClientEditable] public bool Sweep { get; set; } = true;
	[Property, ClientEditable] public float FullScale { get; set; } = 1f;
	[Property, ClientEditable] public float SampleSeconds { get; set; } = 0.05f;
	public void Clear() { Fill( 0 ); _started = false; _column = 0; }
	public override string DeviceName => "Scope";
	int _column;
	float _next;
	bool _started;
	int _oldX;
	int _oldY;

	protected override void Step( float dt )
	{
		_next -= dt;
		if ( _next <= 0f && Hold <= 0f )
		{
			_next = SWMath.Limit( SampleSeconds, dt, 60f );
			float scale = MathF.Max( 0.0001f, FullScale );
			int x = Sweep ? _column : (int)(15.5f + 15.5f * SWMath.Limit( X / scale, -1f, 1f ));
			int y = (int)(7.5f - 7.5f * SWMath.Limit( Y / scale, -1f, 1f ));
			if ( _column == 0 && !Sweep ) Fill( 0 );
			if ( Sweep ) for ( int j = 0; j < 16; j++ ) Plot( x, j, j == 7 ? 2 : 0 );
			if ( _started && _column > 0 )
			{
				int steps = Math.Max( Math.Abs( x - _oldX ), Math.Abs( y - _oldY ) );
				for ( int j = 1; j < steps; j++ )
					Plot( _oldX + (x - _oldX) * j / steps, _oldY + (y - _oldY) * j / steps, 10 );
			}
			Plot( x, y, 15 );
			_oldX = x;
			_oldY = y;
			_column = (_column + 1) % 32;
			_started = true;
		}
		base.Step( dt );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "X" ) ) X = p.Value;
		if ( p.Number( "Y" ) ) Y = p.Value;
		if ( p.Number( "Hold" ) ) Hold = p.Value;
		if ( p.Pulse( "Clear" ) ) Clear();
	}
}

[Icon( "abc" ), Title( "Wire Character LCD" )]
public sealed class SWLcd : SWDevice
{
	public float CharAddress { get; set; }
	public float Character { get; set; }
	[Sync( SyncFlags.FromHost )] public string Lines { get; private set; } = "";
	char[] _cells = new char[32];
	bool _held;
	bool _changed;
	public override string DeviceName => "LCD";
	protected override void OnStart() { Clear(); }

	public void Clear()
	{
		for ( int i = 0; i < 32; i++ ) _cells[i] = ' ';
		_changed = true;
	}

	void Write()
	{
		if ( CharAddress < 0f || CharAddress >= 32f || !float.IsFinite( CharAddress ) ) return;
		int address = (int)CharAddress;
		char c = (char)Math.Clamp( (int)Character, 32, 126 );
		if ( _cells[address] == c ) return;
		_cells[address] = c;
		_changed = true;
	}

	public void Clk( float value )
	{
		_held = value > 0f;
		if ( _held ) Write();
	}

	protected override void Step( float dt )
	{
		if ( _held ) Write();
		if ( !_changed ) return;
		Lines = new string( _cells, 0, 16 ) + "\n" + new string( _cells, 16, 16 );
		_changed = false;
	}
	protected override void OnUpdate() { Show( Lines, 0.028f ); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "CharAddress" ) ) CharAddress = p.Value;
		if ( p.Number( "Character" ) ) Character = p.Value;
		if ( p.Pulse( "Clear" ) ) Clear();
		if ( p.Number( "Clk" ) ) Clk( p.Value );
	}
}
