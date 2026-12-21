// Owns the client bitmap, texture and per-display material copy.
public sealed class SWDisplayTexture
{
	ModelRenderer Lens;
	Bitmap _bitmap;
	public Bitmap Picture => _bitmap;
	Texture _texture;
	Material _original;
	Material _copy;

	// Bitmap.DrawText is an engine extension unavailable to addon scripts.
	// Rasterize a white mask on the CPU. Only numeric character references
	// enter the SVG, so wire values can never supply markup or resource URLs.
	public static Bitmap TextMask( string text, int width, int height, int fontSize )
	{
		string glyphs = "";
		for ( int i = 0; i < text.Length; i++ )
		{
			int code = (int)text[i];
			if ( char.IsSurrogatePair( text, i ) )
			{
				code = char.ConvertToUtf32( text, i );
				i++;
			}
			else if ( code < 32 || (code >= 55296 && code <= 57343) || code >= 65534 ) code = 32;
			glyphs += "&#" + code + ";";
		}
		int baseline = (height + fontSize * 2 / 3) / 2;
		string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='" + width + "' height='" + height + "'>"
			+ "<text x='" + width / 2 + "' y='" + baseline + "' text-anchor='middle' xml:space='preserve'"
			+ " font-family='Inconsolata' font-weight='700' font-size='" + fontSize + "' fill='white'>"
			+ glyphs + "</text></svg>";
		return Bitmap.CreateFromSvgString( svg, width, height, null, null, null );
	}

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
	public Bitmap Picture => _surface.Picture;
	string _last;
	public void Invalidate() { _last=null; }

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

public enum SWDigitalAspect
{
	[Title( "Match resolution" )] MatchResolution,
	[Title( "1:1 Square" )] Square,
	[Title( "4:3 Standard" )] Standard,
	[Title( "16:9 Wide" )] Wide,
	[Title( "21:9 Ultrawide" )] Ultrawide,
	[Title( "3:4 Portrait" )] Portrait,
	[Title( "9:16 Tall" )] Tall
}

[Icon( "grid_on" ), Title( "Wire Digital Screen" )]
public sealed class SWDigital : SWMemoryEndpoint
{
	[Property, Hide] public ModelRenderer Lens { get; set; }
	[Property, Hide] public ModelRenderer Case { get; set; }
	[Property, Hide] public ModelRenderer Stripe { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 1, 512 ), Title( "Pixel width" )] public int PixelWidth { get; set; } = 32;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 1, 512 ), Title( "Pixel height" )] public int PixelHeight { get; set; } = 16;
	[Property, ClientEditable, Title( "Aspect ratio" )] public SWDigitalAspect Aspect { get; set; }
	[Property, ClientEditable, Range( 0.25f, 10f ), Step( 0.25f ), Title( "Screen scale" )] public float ScreenScale { get; set; } = 1f;
	[Property, ClientEditable] public Color Ink { get; set; } = new Color( 0.1f, 0.95f, 0.65f );
	[Property, ClientEditable] public bool RGB { get; set; }
	public float PixelX { get; set; }
	public float PixelY { get; set; }
	public float PixelR { get; set; }
	public float PixelG { get; set; }
	public float PixelB { get; set; }
	public override string DeviceName => "Digital";

	int _width;
	int _height;
	int _mode = -1;
	bool _rgb;
	float _clock = 1f;
	float _next;
	int[] _cells;

	// The host keeps raw memory for reads. Replicate the fill color and only
	// the 16 x 16 tiles drawn on top, so a pixel edit never sends a full screen.
	const int MaxSize = 512;
	const int TileSize = 16;
	const int TileStride = MaxSize / TileSize;
	const int TileChars = TileSize * TileSize * 2;
	[Sync( SyncFlags.FromHost )] public NetDictionary<int, string> Tiles { get; set; } = new NetDictionary<int, string>();
	[Sync( SyncFlags.FromHost )] public int Background { get; private set; }
	[Sync( SyncFlags.FromHost )] public bool Tinted { get; private set; }
	Dictionary<int, char[]> _dirty = new Dictionary<int, char[]>();
	int _fill;
	bool _reset;
	char[] _blank = new char[TileChars];

	// Local X runs up the screen, local Y across it. Scale the face and its
	// bezel in-plane so the contact surface and attachment stay in place.
	public static Vector2 Footprint( int width, int height, SWDigitalAspect aspect, float scale )
	{
		float ratio = (float)Math.Clamp( width, 1, MaxSize ) / Math.Clamp( height, 1, MaxSize );
		if ( aspect == SWDigitalAspect.Square ) ratio = 1f;
		if ( aspect == SWDigitalAspect.Standard ) ratio = 4f / 3f;
		if ( aspect == SWDigitalAspect.Wide ) ratio = 16f / 9f;
		if ( aspect == SWDigitalAspect.Ultrawide ) ratio = 21f / 9f;
		if ( aspect == SWDigitalAspect.Portrait ) ratio = 3f / 4f;
		if ( aspect == SWDigitalAspect.Tall ) ratio = 9f / 16f;
		return new Vector2( 3.6f + 18.5f / MathF.Max( ratio, 1f ), 1.5f + 18.5f * MathF.Min( ratio, 1f ) )
			* Math.Clamp( SWMath.Clean( scale ), 0.25f, 10f );
	}

	int _caseWidth;
	int _caseHeight;
	SWDigitalAspect _caseAspect;
	float _caseScale;
	void ResizeCase()
	{
		if ( _caseWidth == PixelWidth && _caseHeight == PixelHeight && _caseAspect == Aspect && _caseScale == ScreenScale ) return;
		if ( !Lens.IsValid() || !Case.IsValid() || !Stripe.IsValid() ) return;
		_caseWidth = PixelWidth;
		_caseHeight = PixelHeight;
		_caseAspect = Aspect;
		float scale = Math.Clamp( SWMath.Clean( ScreenScale ), 0.25f, 10f );
		if ( Networking.IsHost && scale != ScreenScale ) ScreenScale = scale;
		_caseScale = scale;
		var size = Footprint( PixelWidth, PixelHeight, Aspect, scale );
		ResizeScreen( size, scale, Case, Lens, Stripe, GetComponent<BoxCollider>(), false );
	}

	public static void ResizeScreen( Vector2 size, float scale, ModelRenderer housing, ModelRenderer lens,
		ModelRenderer stripe, BoxCollider box, bool rotated )
	{
		// The prefab's box mesh is 50 units per side.
		housing.GameObject.LocalScale = new Vector3( size.x, size.y, 2.6f ) / 50f;
		float depth = size.x - 3.6f * scale;
		float span = size.y - 1.5f * scale;
		lens.GameObject.LocalScale = (rotated ? new Vector3( span, depth, 0.3f ) : new Vector3( depth, span, 0.3f )) / 50f;
		lens.GameObject.LocalPosition = new Vector3( 0.6f * scale, 0, 2.7f );
		stripe.GameObject.LocalPosition = new Vector3( 1.25f * scale - size.x * 0.5f, 0, 2.7f );
		stripe.GameObject.LocalScale = new Vector3( 0.65f * scale, size.y * 0.75f, 0.24f ) / 50f;
		if ( box.IsValid() ) box.Scale = new Vector3( size.x, size.y, 2.9f );
	}

	void Configure()
	{
		if ( PixelWidth != _width || PixelHeight != _height )
		{
			if ( PixelWidth < 1 || PixelWidth > MaxSize ) PixelWidth = Math.Clamp( PixelWidth, 1, MaxSize );
			if ( PixelHeight < 1 || PixelHeight > MaxSize ) PixelHeight = Math.Clamp( PixelHeight, 1, MaxSize );
			if ( PixelWidth != _width || PixelHeight != _height ) _cells = null;
			_width = PixelWidth;
			_height = PixelHeight;
		}
		if ( _mode < 0 || RGB != _rgb )
		{
			_rgb = RGB;
			_mode = RGB ? 2 : 4;
			_cells = null;
		}
		if ( _cells != null ) return;
		_cells = new int[_width * _height * (_mode == 1 ? 3 : 1)];
		ResetFrame( 0 );
	}

	void ResetFrame( int rgb )
	{
		_raw=null;
		_seed = 0;
		_fill = rgb;
		_reset = true;
		_dirty.Clear();
		// Each character holds 12 bits. Repeat the two-character pixel in
		// native copies instead of looping over up to 262144 pixels in script.
		_blank[0] = (char)(65 + (rgb >> 12));
		_blank[1] = (char)(65 + (rgb & 4095));
		for ( int i = 2; i < _blank.Length; i *= 2 ) Array.Copy( _blank, 0, _blank, i, i );
	}

	int Pack( int r, int g, int b ) => (Math.Clamp( r, 0, 255 ) << 16) | (Math.Clamp( g, 0, 255 ) << 8) | Math.Clamp( b, 0, 255 );
	int ColorOf( int pixel )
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
		return rgb & 16777215;
	}

	// 32 tile columns at the maximum width. Keep this stride fixed so
	// offsets within cropped edge tiles don't depend on the resolution.
	int TileKey( int x, int y ) => y / TileSize * TileStride + x / TileSize;
	int TileOffset( int x, int y ) => ((y % TileSize) * TileSize + x % TileSize) * 2;
	void Recolor( int pixel )
	{
		int x = pixel % _width;
		int y = pixel / _width;
		int key = TileKey( x, y );
		int offset = TileOffset( x, y );
		int rgb = ColorOf( pixel );
		if ( !_dirty.ContainsKey( key ) )
		{
			if ( !_reset && Tiles.ContainsKey( key ) ) _dirty[key] = Tiles[key].ToCharArray();
			else
			{
				if ( _seed==0 && _raw==null && rgb == _fill ) return;
				var tile = new char[_blank.Length];
				Array.Copy( _blank, tile, tile.Length );
				if ( _seed!=0 || _raw!=null )
				{
					for ( int row=y/TileSize*TileSize; row<Math.Min(_height,y/TileSize*TileSize+TileSize); row++ )
					for ( int col=x/TileSize*TileSize; col<Math.Min(_width,x/TileSize*TileSize+TileSize); col++ )
					{
						int p=TileOffset(col,row);
						int v=_cells[row*_width+col]&16777215;
						tile[p]=(char)(65+(v>>12));
						tile[p+1]=(char)(65+(v&4095));
					}
				}
				_dirty[key] = tile;
			}
		}
		var pixels = _dirty[key];
		pixels[offset] = (char)(65 + (rgb >> 12));
		pixels[offset + 1] = (char)(65 + (rgb & 4095));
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
		if ( a < _cells.Length ) return _seed!=0 || _raw!=null ? _cells[a]&16777215 : _cells[a];
		if ( a == 1048569 ) return _mode;
		if ( a == 1048572 ) return _height;
		if ( a == 1048573 ) return _width;
		if ( a == 1048575 ) return _clock;
		return 0f;
	}
	// One full, packed RGB submission per publication. Partial cell edits
	// are still allowed afterwards. Never retain a chip-owned array.
	// An unedited random RGB frame can be reconstructed from a seed. Normal
	// edits send only touched tiles over that base. Preserve host readback.
	[Sync( SyncFlags.FromHost )] public int NoiseBase { get; private set; }
	int _seed;
	int _shownSeed;
	int _cachedSeed;
	byte[] _noise;
	public static byte[] Noise( int count, int seed )
	{
		var bytes = new byte[count*4];
		var rng = new System.Random(seed);
		rng.NextBytes(bytes);
		return bytes;
	}
	byte[] NoiseBytes()
	{
		if ( _cachedSeed!=NoiseBase || _noise==null || _noise.Length!=PixelWidth*PixelHeight*4 )
		{
			_cachedSeed = NoiseBase;
			_noise = Noise(PixelWidth*PixelHeight,NoiseBase);
		}
		return _noise;
	}
	// The script binder cannot import byte spans into Bitmap. Uncompressed
	// top-down BGRX uses the same byte layout as the packed RGB integers.
	void Header( byte[] image, int offset, int number )
	{
		System.Buffer.BlockCopy(System.BitConverter.GetBytes(number),0,image,offset,4);
	}
	void PaintPacked( Bitmap bitmap, byte[] bytes )
	{
		var image = new byte[54+bytes.Length];
		image[0]=66; image[1]=77;
		Header(image,2,image.Length);
		image[10]=54; image[14]=40;
		Header(image,18,PixelWidth);
		Header(image,22,-PixelHeight);
		image[26]=1; image[28]=32;
		System.Buffer.BlockCopy(bytes,0,image,54,bytes.Length);
		using ( var source=Bitmap.CreateFromBytes(image) )
		{
			if ( source==null ) return;
			using ( var rotated=source.Rotate(90f) )
				bitmap.DrawBitmap(rotated,new Rect(0,0,PixelHeight,PixelWidth));
		}
	}
	// Large, non-procedural frames use contiguous BGRX chunks in negative
	// keys. Positive keys remain sparse 16x16 overlays, including edge tiles.
	// Keep the previous publication until the replacement passes admission.
	const int ChunkBytes=3072;
	const int RawRate=524288;
	float _credit=RawRate;
	string[] _raw;
	byte[] _basePixels;
	bool _baseChanged;
	bool SubmitRaw( int[] pixels )
	{
		var bytes=new byte[pixels.Length*4];
		System.Buffer.BlockCopy(pixels,0,bytes,0,bytes.Length);
		var chunks=new string[(bytes.Length+ChunkBytes-1)/ChunkBytes];
		int cost=0;
		for ( int i=0; i<chunks.Length; i++ )
		{
			int offset=i*ChunkBytes;
			string chunk=System.Convert.ToBase64String(bytes,offset,Math.Min(ChunkBytes,bytes.Length-offset));
			chunks[i]=chunk;
			if ( !Tiles.ContainsKey(-1-i) || Tiles[-1-i]!=chunk ) cost+=chunk.Length;
		}
		if ( cost>_credit ) return false;
		_credit-=cost;
		Array.Copy(pixels,_cells,pixels.Length);
		ResetFrame(0);
		_raw=chunks;
		return true;
	}
	byte[] ReadBase()
	{
		int size=PixelWidth*PixelHeight*4;
		if ( size<=0 || size>65536*4 || !Tiles.ContainsKey(-1) ) return null;
		if ( _basePixels!=null && !_baseChanged && _basePixels.Length==size ) return _basePixels;
		var bytes=new byte[size];
		for ( int offset=0; offset<size; offset+=ChunkBytes )
		{
			int key=-1-offset/ChunkBytes;
			if ( !Tiles.ContainsKey(key) ) return null;
			var part=System.Convert.FromBase64String(Tiles[key]);
			if ( part.Length!=Math.Min(ChunkBytes,size-offset) ) return null;
			System.Buffer.BlockCopy(part,0,bytes,offset,part.Length);
		}
		_baseChanged=false;
		_basePixels=bytes;
		return bytes;
	}
	bool _submitted;
	public bool WritePixels( int[] pixels, int seed = 0 )
	{
		if ( !Networking.IsHost || !Active || pixels==null || _submitted ) return false;
		Configure();
		if ( _mode!=2 || pixels.Length!=_width*_height ) return false;
		if ( seed==0 && pixels.Length>65536 ) return false;
		if ( seed==0 && pixels.Length>1024 )
		{
			_submitted=SubmitRaw(pixels);
			return _submitted;
		}
		_submitted = true;
		if ( seed>0 )
		{
			Array.Copy(pixels,_cells,pixels.Length);
			ResetFrame(0);
			_seed = seed;
			return true;
		}
		if ( _seed!=0 ) { Array.Fill(_cells,0); ResetFrame(0); }
		for ( int y=0; y<_height; y+=TileSize )
		for ( int x=0; x<_width; x+=TileSize )
		{
			int key = TileKey(x,y);
			char[] tile = null;
			int rows = Math.Min(TileSize,_height-y);
			int cols = Math.Min(TileSize,_width-x);
			for ( int row=0; row<rows; row++ )
			{
				int address = (y+row)*_width+x;
				for ( int col=0; col<cols; col++ )
				{
					int rgb = pixels[address+col] & 16777215;
					if ( _cells[address+col]==rgb ) continue;
					_cells[address+col] = rgb;
					if ( tile==null )
					{
						if ( _dirty.ContainsKey(key) ) tile = _dirty[key];
						else if ( !_reset && Tiles.ContainsKey(key) ) tile = Tiles[key].ToCharArray();
						else { tile = new char[TileChars]; Array.Copy(_blank,tile,TileChars); }
						_dirty[key] = tile;
					}
					int offset = (row*TileSize+col)*2;
					tile[offset] = (char)(65+(rgb>>12));
					tile[offset+1] = (char)(65+(rgb&4095));
				}
			}
		}
		return true;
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
		if ( a == 1048569 && n <= 4 )
		{
			if ( n == _mode ) return true;
			_mode = n;
			_cells = null;
		}
		else if ( a == 1048572 )
		{
			n = Math.Clamp( n, 1, MaxSize );
			if ( n == _height ) return true;
			PixelHeight = n;
		}
		else if ( a == 1048573 )
		{
			n = Math.Clamp( n, 1, MaxSize );
			if ( n == _width ) return true;
			PixelWidth = n;
		}
		else return false;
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
	void Fill( int value )
	{
		if ( _mode != 1 || value == 0 ) Array.Fill( _cells, value );
		else
		{
			_cells[0] = (value >> 16) & 255;
			_cells[1] = (value >> 8) & 255;
			_cells[2] = value & 255;
			for ( int i = 3; i < _cells.Length; i *= 2 )
				Array.Copy( _cells, 0, _cells, i, Math.Min( i, _cells.Length - i ) );
		}
		ResetFrame( ColorOf( 0 ) );
	}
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
		ResizeCase();
		_next -= dt;
		int rate=SWLimits.Get("digital_bytes");
		// Allow one full frame even at a low refill rate.
		_credit=Math.Min(RawRate,_credit+dt*rate);
		if ( _next <= 0f ) _submitted = false;
		if ( _next <= 0f && (_reset || _dirty.Count != 0) )
		{
			if ( _reset )
			{
				if ( _raw==null ) Tiles.Clear();
				else
				{
					var stale=new List<int>();
					foreach ( var pair in Tiles )
						if ( pair.Key>=0 || pair.Key< -_raw.Length ) stale.Add(pair.Key);
					foreach ( int key in stale ) Tiles.Remove(key);
					for ( int i=0; i<_raw.Length; i++ )
						if ( !Tiles.ContainsKey(-1-i) || Tiles[-1-i]!=_raw[i] ) Tiles[-1-i]=_raw[i];
				}
				_baseChanged=true;
				NoiseBase = _seed;
				Background = _fill;
				Tinted = _mode == 4;
				_reset = false;
			}
			foreach ( var pair in _dirty ) Tiles[pair.Key] = new string( pair.Value );
			_dirty.Clear();
			_next = 0.1f;
		}
		return Read( AddrRead );
	}

	int Decode( string tile, int offset ) => (((int)tile[offset] - 65) << 12) | ((int)tile[offset + 1] - 65);
	public int FramePixel( int i )
	{
		int x = i % PixelWidth;
		int y = i / PixelWidth;
		int key = TileKey( x, y );
		if ( Tiles.ContainsKey(key) ) return Decode(Tiles[key],TileOffset(x,y));
		if ( NoiseBase!=0 && i>=0 && i<PixelWidth*PixelHeight ) return System.BitConverter.ToInt32(NoiseBytes(),i*4)&16777215;
		if ( i>=0 && i<PixelWidth*PixelHeight && Tiles.ContainsKey(-1) )
		{
			var bytes=ReadBase();
			if ( bytes!=null ) return System.BitConverter.ToInt32(bytes,i*4)&16777215;
		}
		return Background;
	}

	SWDisplayTexture _surface = new SWDisplayTexture();
	public Bitmap Picture => _surface.Picture;
	Dictionary<int, string> _shown = new Dictionary<int, string>();
	int _shownWidth;
	int _shownHeight;
	int _shownBackground = -1;
	bool _needsPaint = true;

	protected override void OnStart()
	{
		Tiles.OnChanged += change => { _needsPaint=true; _baseChanged=true; };
	}

	Color PixelColor( int rgb ) => new Color( (rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f );
	void PaintTile( Bitmap bitmap, int key, string tile )
	{
		if ( key < 0 || key >= TileStride * TileStride || tile == null || tile.Length != TileChars ) return;
		string previous = _shown.ContainsKey( key ) ? _shown[key] : null;
		if ( previous == tile ) return;
		int left = (key % TileStride) * TileSize;
		int top = (key / TileStride) * TileSize;
		// The top face maps U bottom-to-top and V left-to-right.
		for ( int y = top; y < top + TileSize && y < _shownHeight; y++ )
		{
			for ( int x = left; x < left + TileSize && x < _shownWidth; x++ )
			{
				int offset = TileOffset( x, y );
				if ( previous != null && previous[offset] == tile[offset] && previous[offset + 1] == tile[offset + 1] ) continue;
				int rgb = Decode( tile, offset );
				if ( previous == null && NoiseBase==0 && _basePixels==null && rgb == Background ) continue;
				bitmap.SetPixel( _shownHeight - 1 - y, x, PixelColor( rgb ) );
			}
		}
		_shown[key] = tile;
	}

	protected override void OnUpdate()
	{
		if ( !Lens.IsValid() || PixelWidth < 1 || PixelWidth > MaxSize || PixelHeight < 1 || PixelHeight > MaxSize ) return;
		if ( !Networking.IsHost ) ResizeCase();
		Lens.Tint = Tinted ? Ink : Color.White;
		if ( _shownWidth != PixelWidth || _shownHeight != PixelHeight )
		{
			_surface.Release();
			_shownWidth = PixelWidth;
			_shownHeight = PixelHeight;
			_shownBackground = -1;
		}
		if ( !_needsPaint && _shownSeed==NoiseBase && _shownBackground == Background ) return;
		_needsPaint = false;
		var bitmap = _surface.Get( Lens, _shownHeight, _shownWidth );
		// A clear can remove tiles without changing the background color.
		bool clear = _shownBackground != Background || _shownSeed!=NoiseBase || _basePixels!=null || Tiles.ContainsKey(-1);
		foreach ( var key in _shown.Keys )
		{
			if ( !Tiles.ContainsKey( key ) ) { clear = true; break; }
		}
		if ( clear )
		{
			bitmap.Clear( PixelColor( Background ) );
			_shownSeed = NoiseBase;
			_basePixels=ReadBase();
			if ( _basePixels!=null ) PaintPacked(bitmap,_basePixels);
			if ( NoiseBase!=0 ) PaintPacked(bitmap,NoiseBytes());
			else _noise = null;
			_shownBackground = Background;
			_shown.Clear();
		}
		foreach ( var pair in Tiles ) PaintTile( bitmap, pair.Key, pair.Value );
		_surface.Upload();
	}
	protected override void OnDisabled()
	{
		_surface.Release();
		_basePixels=null;
		_noise=null;
		_shown.Clear();
		_shownBackground = -1;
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
	[Property, ClientEditable, Range(2,200)] public int Length { get; set; } = 60;
	[Sync( SyncFlags.FromHost )] public Color LineColour { get; set; }
	protected override Color Tint => LineColour;
	Vector3 _rgb;
	int _length;
	List<Vector2> _history = new List<Vector2>();
	public void Clear() { Fill(0); _history.Clear(); }
	public override string DeviceName => "Scope";
	float _next;
	protected override void Step( float dt )
	{
		LineColour = new Color(Wired("R") ? _rgb.x : Ink.r,Wired("G") ? _rgb.y : Ink.g,Wired("B") ? _rgb.z : Ink.b);
		_next -= dt;
		if ( _next <= 0f && Hold <= 0f )
		{
			_next = SWMath.Limit(SampleSeconds,dt,60);
			float scale = MathF.Max(0.0001f,FullScale);
			int length = Math.Clamp(Wired("Length") ? _length : Length,2,SWLimits.Get("scope_samples"));
			_history.Add(new Vector2(SWMath.Limit(X/scale,-1,1),SWMath.Limit(Y/scale,-1,1)));
			while ( _history.Count > length ) _history.RemoveAt(0);
			Fill(0);
			int lastX=0,lastY=0;
			for ( int i=0; i<_history.Count; i++ )
			{
				int x = Sweep ? 31*i/(length-1) : (int)(15.5f+15.5f*_history[i].x);
				int y = (int)(7.5f-7.5f*_history[i].y);
				int steps = i==0 ? 1 : Math.Max(1,Math.Max(Math.Abs(x-lastX),Math.Abs(y-lastY)));
				for ( int j=1; j<=steps; j++ ) Plot(lastX+(x-lastX)*j/steps,lastY+(y-lastY)*j/steps,15);
				lastX=x; lastY=y;
			}
		}
		base.Step( dt );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number("Length") ) _length = (int)p.Value;
		if ( p.Number("R") ) _rgb.x = SWMath.Limit(p.Value/255f,0,1);
		if ( p.Number("G") ) _rgb.y = SWMath.Limit(p.Value/255f,0,1);
		if ( p.Number("B") ) _rgb.z = SWMath.Limit(p.Value/255f,0,1);
		if ( p.Number( "X" ) ) X = p.Value;
		if ( p.Number( "Y" ) ) Y = p.Value;
		if ( p.Number( "Hold" ) ) Hold = p.Value;
		if ( p.Pulse( "Clear" ) ) Clear();
	}
}

[Icon( "abc" ), Title( "Wire Character LCD" )]
public sealed class SWLcd : SWMemoryEndpoint
{
	[Property, ClientEditable, Range(1,56)] public int Columns { get; set; } = 16;
	[Property, ClientEditable, Range(1,16)] public int Rows { get; set; } = 2;
	public float CharAddress { get; set; }
	public float Character { get; set; }
	[Sync( SyncFlags.FromHost )] public string Lines { get; private set; } = "";
	[Sync( SyncFlags.FromHost )] public Color Ink { get; private set; }
	[Sync( SyncFlags.FromHost )] public Color Paper { get; private set; }
	[Sync( SyncFlags.FromHost )] public Vector3 Cursor { get; private set; }
	float[] _cells = new float[1024];
	int _columns, _rows;
	bool _held, _changed;
	ModelRenderer _glass;
	public override string DeviceName => "LCD";
	[Property, ClientEditable] public Color BackgroundColour { get; set; } = new Color(4f/255f,12f/255f,18f/255f);
	[Property, ClientEditable] public Color TextColour { get; set; } = new Color(80f/255f,1f,190f/255f);
	Color _background, _foreground;
	int Width => (int)_cells[1009];
	int Height => (int)_cells[1010];
	int Size => Width * Height;
	int Wrap( float value ) => ((int)MathF.Floor( value % Size ) + Size) % Size;
	void Configure()
	{
		if ( _columns == Columns && _rows == Rows && Width > 0 && _background == BackgroundColour && _foreground == TextColour ) return;
		if ( Width == 0 || _background != BackgroundColour )
		{
			_background = BackgroundColour;
			_cells[1003] = _background.r*255; _cells[1004] = _background.g*255; _cells[1005] = _background.b*255;
		}
		if ( Width == 0 || _foreground != TextColour )
		{
			_foreground = TextColour;
			_cells[1006] = _foreground.r*255; _cells[1007] = _foreground.g*255; _cells[1008] = _foreground.b*255;
		}
		if ( Width == 0 )
		{
			_cells[1016] = 1f; _cells[1020] = 1f;
		}
		_columns = Columns;
		_rows = Rows;
		_cells[1009] = Math.Clamp( Columns, 1, 56 );
		_cells[1010] = Math.Clamp( Rows, 1, 16 );
		_cells[1021] = Wrap( _cells[1021] );
		_changed = true;
	}
	public void Clear()
	{
		Configure();
		for ( int i = 0; i < Size; i++ ) _cells[i] = 0f;
		_changed = true;
	}
	public override float Read( float address )
	{
		Configure();
		return address >= 0f && address < 1024f ? _cells[(int)address] : 0f;
	}
	void Shift( bool right )
	{
		int step = right ? -1 : 1;
		for ( int row = 0; row < Height; row++ )
		{
			int index = row * Width + (right ? Width-1 : 0);
			for ( int x = 1; x < Width; x++ )
			{
				_cells[index] = _cells[index+step];
				index += step;
			}
			_cells[index] = 0f;
		}
	}
	public override bool WriteCell( float address, float value )
	{
		if ( !float.IsFinite(value) || !(address >= 0 && address < 1024) ) return false;
		Configure();
		int a = (int)address;
		if ( a < 1003 && _cells[a] == value ) return true;
		if ( a == 1009 || a == 1010 )
		{
			value = MathF.Floor( value );
			if ( value < 1 || value > (a == 1009 ? 56 : 16) ) return false;
		}
		if ( a == 1011 )
		{
			int at = Wrap( _cells[1021] );
			bool reverse = _cells[1014] >= 1f;
			if ( _cells[1015] >= 1f ) Shift( reverse );
			else _cells[1021] = Wrap( at + (reverse ? -1 : 1) );
			_cells[at] = MathF.Floor( value );
		}
		if ( a == 1017 )
		{
			if ( value < 0 || value >= Height ) return false;
			for ( int i = 0; i < Width; i++ ) _cells[(int)value * Width + i] = 0f;
		}
		if ( a == 1018 ) Clear();
		_cells[a] = value;
		if ( a == 1021 || a == 1009 || a == 1010 ) _cells[1021] = Wrap( _cells[1021] );
		_changed = true;
		return true;
	}
	public void Clk( float value )
	{
		Configure();
		_held = value > 0f;
		if ( _held && CharAddress >= 0f && CharAddress < Size ) WriteCell( CharAddress, Character );
	}
	public override float Evaluate( float dt )
	{
		Configure();
		if ( _held ) Clk( 1f );
		if ( !_changed ) return Read(AddrRead);
		_changed = false;
		var text = new char[Size + Height - 1];
		int cursor = Wrap( _cells[1021] );
		for ( int i = 0; i < Size; i++ )
		{
			int index = i + i / Width;
			if ( i > 0 && i % Width == 0 ) text[index-1] = '\n';
			int code = (int)_cells[i];
			text[index] = code < 32 || code > 65535 || (code >= 55296 && code <= 57343) ? ' ' : (char)code;
		}
		Lines = new string( text );
		Cursor = new Vector3( cursor + cursor / Width, _cells[1022] > 0 ? _cells[1020] : 0, _cells[1019] );
		Paper = SWColor.Make( _cells[1003], _cells[1004], _cells[1005], 255 );
		Ink = SWColor.Make( _cells[1006], _cells[1007], _cells[1008], _cells[1016] * 255f );
		return Read( AddrRead );
	}
	string _shown;
	Vector3 _lastCursor;
	bool _blink;
	protected override void OnUpdate()
	{
		if ( !Display.IsValid() ) return;
		if ( !_glass.IsValid() ) _glass = GameObject.GetComponentsInChildren<ModelRenderer>().FirstOrDefault( x => x.GameObject.Name == "Glass" );
		if ( _glass.IsValid() ) _glass.Tint = Paper;
		Display.Color = Ink;
		bool visible = Cursor.y > 0 && (Cursor.z <= 0 || Time.Now % 1f < 0.5f);
		if ( _shown == Lines && _lastCursor == Cursor && visible == _blink ) return;
		_shown = Lines;
		_lastCursor = Cursor;
		_blink = visible;
		int i = (int)Cursor.x;
		if ( visible && i >= 0 && i < Lines.Length )
		{
			int level = Math.Clamp( (int)MathF.Ceiling( Cursor.y * 8f ), 1, 8 );
			Show( Lines.Substring(0,i) + (char)(0x2580 + level) + Lines.Substring(i+1), 0.028f );
		}
		else Show( Lines, 0.028f );
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "CharAddress" ) ) { CharAddress = p.Value; WriteCell( 1021, p.Value ); }
		if ( p.Number( "Character" ) ) Character = p.Value;
		if ( p.Number( "Contrast" ) ) WriteCell( 1016, p.Value );
		if ( p.Pulse( "Clear" ) ) Clear();
		if ( p.Number( "Clk" ) ) Clk( p.Value );
		p.Reference( "Memory" );
	}
}
