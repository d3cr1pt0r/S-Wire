// EGP uses one-based object IDs. Each of the 32 slots is eight characters:
// shape, X, Y, width or X2, height or Y2, red, green, blue.
// The bias keeps negative coordinates and zeros out of the control-character range.
[Icon( "draw" ), Title( "Wire Graphics Screen" )]
public sealed class SWGraphics : SWCanvas
{
	public override string DeviceName => "Graphics";
	char[] _objects = new char[256];
	// Optional data follows the original 256-character frame. Order maps
	// paint indices to slot numbers. Moving an object never changes its ID.
	char[] _options = new char[160];
	string[] _labels = new string[32];
	Bitmap[] _labelImages = new Bitmap[32];
	string[] _labelKeys = new string[32];
	bool _extended;
	float _next;
	bool _dirty;

	protected override void OnStart()
	{
		if ( Networking.IsHost && !_dirty ) Clear();
	}

	void ReleaseLabel( int slot )
	{
		if ( _labelImages[slot] == null ) return;
		_labelImages[slot].Dispose();
		_labelImages[slot] = null;
		_labelKeys[slot] = null;
	}

	protected override void OnDisabled()
	{
		for ( int i = 0; i < 32; i++ ) ReleaseLabel( i );
		base.OnDisabled();
	}

	public void Clear()
	{
		for ( int i = 0; i < _objects.Length; i++ ) _objects[i] = 'A';
		for ( int i=0; i<32; i++ )
		{
			_options[i] = (char)(65+i);
			DefaultOptions(i);
		}
		_extended = false;
		_dirty = true;
	}

	void DefaultOptions( int slot )
	{
		_options[32+slot] = (char)320;
		_options[64+slot] = (char)73;
		_options[96+slot] = (char)65;
		_options[128+slot] = (char)69;
		_labels[slot] = "";
	}
	public float Value( int id, int field )
	{
		if ( !HasObject(id) || field<1 || field>7 ) return 0;
		return (int)_objects[(id-1)*8+field] - (field<5 ? 1089 : 65);
	}
	int Attribute( string name ) => name == "egpAlpha" ? 32 : (name == "egpRadius" ? 64 : (name == "egpAngle" ? 96 : 128));
	public int Option( int id, string name )
	{
		if ( id<1 || id>32 ) return 0;
		if ( name == "egpOrder" )
		{
			for ( int i=0; i<32; i++ ) if ( _options[i] == 64+id ) return i+1;
			return 0;
		}
		return _options[Attribute(name)+id-1]-65;
	}
	public void SetOption( int id, string name, float value )
	{
		if ( !HasObject(id) ) return;
		if ( name.StartsWith("egpOrder") )
		{
			int old = Option(id,"egpOrder")-1;
			int at = Math.Clamp((int)value-1,0,31);
			if ( name != "egpOrder" )
			{
				if ( !HasObject(at+1) || id == at+1 ) return;
				at = Option(at+1,"egpOrder")-1;
				if ( old<at ) at--;
				if ( name == "egpOrderAbove" ) at++;
			}
			if ( old == at ) return;
			for ( int i=old; i<at; i++ ) _options[i] = _options[i+1];
			for ( int i=old; i>at; i-- ) _options[i] = _options[i-1];
			_options[at] = (char)(64+id);
		}
		else
		{
			int key = Attribute(name)+id-1;
			int n = Math.Clamp((int)value,0,255);
			if ( name == "egpAngle" ) n = ((int)value%360+360)%360;
			if ( name == "egpSize" ) n = Math.Clamp(n,1,128);
			if ( _options[key] == 65+n ) return;
			_options[key] = (char)(65+n);
		}
		_extended = true;
		_dirty = true;
	}
	public void TextCommand( int id, string text, Vector3 pos, bool create )
	{
		if ( id<1 || id>32 ) return;
		if ( _objects[0] == 0 ) Clear();
		int i = (id-1)*8;
		if ( create )
		{
			if ( _objects[i] != 'I' )
			{
				DefaultOptions(id-1);
				Put(i,8);
				for ( int j=5; j<8; j++ ) Put(i+j,255);
				_options[128+id-1] = (char)89;
			}
			Put(i+1,Coordinate(pos.x));
			Put(i+2,Coordinate(pos.y));
		}
		if ( _objects[i] != 'I' ) return;
		text = SWText.Clip(text,96);
		if ( _labels[id-1] != text ) { _labels[id-1] = text; _dirty = true; }
		_extended = true;
	}
	public bool HasObject( int id ) => id >= 1 && id <= 32 && _objects[(id-1)*8] > 'A';

	void Put( int i, int value )
	{
		char c = (char)(65 + value);
		if ( _objects[i] == c ) return;
		_objects[i] = c;
		_dirty = true;
	}

	int Coordinate( float n ) => 1024 + (int)MathF.Round( SWMath.Limit( n, -1024f, 1024f ) );
	int Channel( float n ) => (int)SWMath.Limit( n, 0f, 255f );

	public void Command( string op, float[] stack, int first )
	{
		if ( _objects[0] == (char)0 ) Clear();
		if ( op == "egpClear" ) { Clear(); return; }
		int id = (int)stack[first];
		if ( id < 1 || id > 32 ) return;
		int i = (id - 1) * 8;
		if ( op == "egpRemove" ) { DefaultOptions(id-1); Put( i, 0 ); return; }
		if ( op == "egpColor" )
		{
			for ( int j = 0; j < 3; j++ ) Put( i + 5 + j, Channel( stack[first + 1 + j] ) );
			return;
		}
		if ( op == "egpPos" || op == "egpSize" )
		{
			int offset = op == "egpPos" ? 1 : 3;
			Put( i + offset, Coordinate( stack[first + 1] ) );
			Put( i + offset + 1, Coordinate( stack[first + 2] ) );
			return;
		}
		int kind = 1;
		if ( op == "egpBoxOutline" ) kind = 2;
		if ( op == "egpLine" ) kind = 3;
		if ( op == "egpCircle" ) kind = 4;
		if ( op == "egpCircleOutline" ) kind = 5;
		if ( op == "egpRoundedBox" ) kind = 6;
		if ( op == "egpRoundedBoxOutline" ) kind = 7;
		if ( _objects[i] != (char)(65 + kind) )
		{
			DefaultOptions(id-1);
			Put( i, kind );
			for ( int j = 5; j < 8; j++ ) Put( i + j, 255 );
		}
		for ( int j = 1; j <= 4; j++ ) Put( i + j, Coordinate( stack[first + j] ) );
	}

	protected override void Step( float dt )
	{
		_next -= dt;
		if ( !_dirty || _next > 0f ) return;
		_next = 0.1f;
		string next = new string(_objects);
		if ( _extended )
		{
			var extras = new List<string>();
			extras.Add(new string(_options));
			foreach ( var label in _labels ) extras.Add(((char)(65+label.Length)).ToString()+label);
			next += string.Join("",extras);
		}
		Submit(next);
		_dirty = false;
	}

	float Decode( int i ) => ((int)Frame[i] - 1089) * 0.5f;
	float Intensity( int i ) => ((int)Frame[i] - 65) / 255f;
	protected override void Paint( Bitmap bitmap, string previous )
	{
		if ( Frame.Length < 256 ) return;
		bool extended = Frame.Length >= 448;
		var labels = new string[32];
		if ( extended )
		{
			int offset = 416;
			for ( int slot=0; slot<32; slot++ )
			{
				if ( offset >= Frame.Length ) return;
				int size = Frame[offset++]-65;
				if ( size<0 || size>96 || offset+size>Frame.Length ) return;
				labels[slot] = Frame.Substring(offset,size);
				offset += size;
			}
		}
		bitmap.Clear( Color.Black );
		bitmap.SetAntialias( true );
		for ( int order=0; order<32; order++ )
		{
			int slot = extended ? Frame[256+order]-65 : order;
			if ( slot<0 || slot>=32 ) continue;
			int i = slot*8;
			int size = extended ? Frame[384+slot]-65 : 4;
			float angle = extended ? Frame[352+slot]-65 : 0;
			float radius = extended ? (Frame[320+slot]-65)*0.5f : 4f;
			int kind = (int)Frame[i] - 65;
			if ( kind != 8 || !extended || labels[slot] == "" ) ReleaseLabel( slot );
			if ( kind <= 0 ) continue;
			var color = new Color( Intensity( i + 5 ), Intensity( i + 6 ), Intensity( i + 7 ),extended ? Intensity(288+slot) : 1f );
			if ( kind == 1 || kind == 4 || kind == 6 ) bitmap.SetFill( color );
			else bitmap.SetPen( color, size*0.5f );
			float x = 256f - Decode( i + 2 );
			float y = Decode( i + 1 );
			float w = Decode( i + 4 );
			float h = Decode( i + 3 );
			if ( kind == 8 )
			{
				if ( !extended || labels[slot] == "" ) continue;
				int width = Math.Min( 512, size * (labels[slot].Length + 1) );
				string key = size + ":" + color.Hex + ":" + labels[slot];
				if ( _labelKeys[slot] != key )
				{
					using ( var mask = SWDisplayTexture.TextMask( labels[slot], width, size, Math.Max( 1, size / 2 ) ) )
					{
						if ( mask == null ) continue;
						mask.Tint( color );
						ReleaseLabel( slot );
						// On the model's top face, increasing U goes up and V goes right.
						_labelImages[slot] = mask.Rotate( 90f );
					}
					_labelKeys[slot] = key;
				}
				bitmap.DrawBitmap( _labelImages[slot], new Rect( x-size*0.5f, y-width*0.5f, size, width ) );
			}
			else if ( angle != 0 && kind != 3 )
			{
				bool ellipse = kind == 4 || kind == 5;
				int steps = ellipse ? 32 : 4;
				var points = new Vector2[steps];
				float rot = angle*MathF.PI/180;
				for ( int j=0; j<steps; j++ )
				{
					float t = 2*MathF.PI*j/steps;
					float dx = ellipse ? w*MathF.Cos(t) : (j<2 ? -w : w)*0.5f;
					float dy = ellipse ? h*MathF.Sin(t) : (j == 0 || j == 3 ? -h : h)*0.5f;
					points[j] = new Vector2(x+dx*MathF.Cos(rot)-dy*MathF.Sin(rot),y+dx*MathF.Sin(rot)+dy*MathF.Cos(rot));
				}
				bitmap.DrawPolygon(points);
			}
			else if ( kind == 6 || kind == 7 ) bitmap.DrawRoundRect(new Rect(x-MathF.Abs(w)*0.5f,y-MathF.Abs(h)*0.5f,MathF.Abs(w),MathF.Abs(h)),radius);
			else if ( kind == 3 ) bitmap.DrawLine( new Vector2( x, y ), new Vector2( 256f - w, h ) );
			else if ( kind >= 4 ) bitmap.DrawArc( new Rect( x - MathF.Abs( w ), y - MathF.Abs( h ), MathF.Abs( w ) * 2f, MathF.Abs( h ) * 2f ), 0f, 360f );
			else bitmap.DrawRect( new Rect( x - MathF.Abs( w ) * 0.5f, y - MathF.Abs( h ) * 0.5f, MathF.Abs( w ), MathF.Abs( h ) ) );
		}
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "EGP" );
		if ( p.Pulse( "Clear" ) ) Clear();
	}
}
