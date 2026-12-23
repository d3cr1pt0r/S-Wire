[Icon( "monitor" ), Title( "Wire Screen" )]
public sealed class SWScreen : SWDevice
{
	[Property, ClientEditable] public bool RoundDown { get; set; }
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	bool _twoRows;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool TwoRows
	{
		get => _twoRows;
		set
		{
			if ( _twoRows == value ) return;
			var old = BeforePortEdit();
			_twoRows = value;
			if ( old != null )
			{
				InputsChanged( old );
				if ( !value ) B = Second = 0;
			}
		}
	}
	protected override int Layout => TwoRows ? 1 : 0;
	[Property, ClientEditable] public string SecondLabel { get; set; } = "B";
	public float A { get; set; }
	public float B { get; set; }
	public float Hold { get; set; }
	[Sync( SyncFlags.FromHost )] public float First { get; private set; }
	[Sync( SyncFlags.FromHost )] public float Second { get; private set; }
	float _next;
	public override string DeviceName => "Screen";

	protected override void Step( float dt )
	{
		_next -= dt;
		if ( _next > 0f || Hold > 0f ) return;
		_next = 0.05f;
		First = SWMath.Clean( RoundDown ? MathF.Floor(A) : A );
		Second = SWMath.Clean( RoundDown ? MathF.Floor(B) : B );
	}

	float _refresh;
	protected override void OnUpdate()
	{
		_refresh -= Time.Delta;
		if ( _refresh > 0f ) return;
		_refresh = 0.05f;
		string first = SWMath.Format( First );
		if ( TwoRows ) Show( SignalDisplayName + "  " + first + "\n" + SWText.Clip( SecondLabel, 40 ) + "  " + SWMath.Format( Second ) );
		else Show( SignalDisplayName + "\n" + first );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A" ) ) A = p.Value;
		if ( (TwoRows || p.Releasing) && p.Number( "B" ) ) B = p.Value;
		if ( p.Number( "Hold" ) ) Hold = p.Value;
	}
}

[Icon( "lightbulb" ), Title( "Wire Indicator" )]
public sealed class SWIndicator : SWDevice
{
	[Property, Hide] public ModelRenderer Lens { get; set; }
	Color _low = Color.Red, _high = Color.Green;
	static float Channel( float value ) => Math.Clamp( SWMath.Clean(value), 0f, 1f );
	static Color ClampColor( Color c ) => new Color( Channel(c.r), Channel(c.g), Channel(c.b), Channel(c.a) );
	[Property, ClientEditable, Title( "A value" )] public float OffValue { get; set; }
	[Property, ClientEditable, Title( "A color" )] public Color Low
	{
		get => _low;
		set => _low = ClampColor(value);
	}
	[Property, ClientEditable, Title( "B value" )] public float OnValue { get; set; } = 1f;
	[Property, ClientEditable, Title( "B color" )] public Color High
	{
		get => _high;
		set => _high = ClampColor(value);
	}
	[Property, ClientEditable, Title( "Material" )] public SWGaugeFinish Finish { get; set; }
	// No delivery yet is distinct from a wired zero, including zero on unlink.
	float? _input;
	public float A { get => _input ?? OffValue; set => _input = SWMath.Clean( value ); }
	[Sync( SyncFlags.FromHost )] public float Level { get; private set; }
	public override string DeviceName => "Indicator";
	public float Fraction()
	{
		// Subtract in double so even opposite large finite endpoints are valid.
		if ( OnValue == OffValue ) return 0f;
		return SWMath.Limit( (float)(((double)A - OffValue) / ((double)OnValue - OffValue)), 0f, 1f );
	}

	public static Material Surface( bool blend ) => Material.Load( blend
		? "swire/outputs/indicator_blend.vmat" : "swire/outputs/indicator_solid.vmat" );

	ModelRenderer _face;
	SWGaugeFinish _finish;
	bool _blend;

	protected override void Step( float dt ) { Level = SWMath.Clean( Fraction() ); }
	protected override void OnUpdate()
	{
		var face = HousingRenderer ?? Lens;
		if ( !face.IsValid() ) return;
		var color = Color.Lerp( Low, High, Level );
		// Keep the original material on legacy emissive lenses.
		if ( face != Lens )
		{
			bool blend = color.a < 1f;
			if ( face != _face || blend != _blend ) face.MaterialOverride = Surface( blend );
			if ( face != _face || Finish != _finish ) face.Attributes.Set( "IndicatorFinish", (float)Finish );
			_face = face;
			_blend = blend;
			_finish = Finish;
		}
		if ( face.Tint != color ) face.Tint = color;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A" ) ) A = p.Value;
	}
}

[Icon( "palette" ), Title( "Wire Pixel" )]
public sealed class SWPixel : SWDevice
{
	[Property, Hide] public ModelRenderer Lens { get; set; }
	public float Red { get; set; }
	public float Green { get; set; }
	public float Blue { get; set; }
	[Sync( SyncFlags.FromHost )] public Color Pixel { get; private set; }
	public override string DeviceName => "RGB";
	static float Channel( float value ) => SWMath.Limit( value / 255f, 0f, 1f );
	SWVectorSource _color;
	Vector3 _sample;
	ModelRenderer _face;
	Color _displayed;

	static float Linear( float c ) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);

	// Reference wires bind once. Consume a changed vector before a later
	// numeric write, even if both arrive between two pixel ticks.
	void ReadColor( bool binding = false )
	{
		var rgb = _color.IsValid() ? _color.Sample : Vector3.Zero;
		if ( !binding && rgb == _sample ) return;
		_sample = rgb;
		Red = MathF.Floor(rgb.x);
		Green = MathF.Floor(rgb.y);
		Blue = MathF.Floor(rgb.z);
	}

	protected override void Step( float dt )
	{
		ReadColor();
		Pixel = new Color(Channel(Red),Channel(Green),Channel(Blue));
	}

	protected override void OnUpdate()
	{
		var face = HousingRenderer ?? Lens;
		if ( !face.IsValid() ) return;
		if ( face == _face && Pixel == _displayed ) return;
		if ( face != _face )
		{
			face.MaterialOverride = SWIndicator.Surface(false);
			face.Attributes.Set( "PixelEmission", 0.35f );
			_face = face;
		}
		// Wire channels are display bytes. The material expects linear RGB.
		face.Tint = new Color(Linear(Pixel.r), Linear(Pixel.g), Linear(Pixel.b));
		_displayed = Pixel;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( !p.Registering )
		{
			// Numeric sources can resend their level every tick.
			if ( !p.Changed && !p.Releasing ) return;
			ReadColor();
		}
		if ( p.Number( "Red" ) ) Red = MathF.Floor(SWMath.Clean(p.Value));
		if ( p.Number( "Green" ) ) Green = MathF.Floor(SWMath.Clean(p.Value));
		if ( p.Number( "Blue" ) ) Blue = MathF.Floor(SWMath.Clean(p.Value));
		if ( p.Number("PackedRGB") )
		{
			int value = (int)(MathF.Floor(SWMath.Clean(p.Value)) % 16777216f);
			Red = (value >> 16) & 255;
			Green = (value >> 8) & 255;
			Blue = value & 255;
		}
		if ( p.Number("RGB") )
		{
			float value = MathF.Floor(SWMath.Clean(p.Value));
			float digits = MathF.Floor( value / 1000f );
			float grey = value - digits * 1000f;
			Red = grey + 24f * (MathF.Floor( digits / 100f ) % 10f);
			Green = grey + 24f * (MathF.Floor( digits / 10f ) % 10f);
			Blue = grey + 24f * (digits % 10f);
		}
		if ( p.Link("Color", SWLink.Vector) )
		{
			_color = p.Source as SWVectorSource;
			ReadColor( true );
		}
	}
}

[Icon( "call_split" ), Title( "Wire Router" )]
public sealed class SWRouter : SWDevice
{
	public float Path { get; set; }
	public float Data { get; set; }
	public SWOutput A { get; set; } = new SWOutput();
	public SWOutput B { get; set; } = new SWOutput();
	public SWOutput C { get; set; } = new SWOutput();
	public SWOutput D { get; set; } = new SWOutput();
	public SWOutput E { get; set; } = new SWOutput();
	public SWOutput F { get; set; } = new SWOutput();
	public SWOutput G { get; set; } = new SWOutput();
	public SWOutput H { get; set; } = new SWOutput();
	public override string DeviceName => "Router";
	protected override void Step( float dt ) { Route( (int)MathF.Floor( Path ) ); }
	protected override void ReleaseOutputs() { Route( 0 ); }
	void Route( int path )
	{
		Send( A, path == 1 ? Data : 0f );
		Send( B, path == 2 ? Data : 0f );
		Send( C, path == 3 ? Data : 0f );
		Send( D, path == 4 ? Data : 0f );
		Send( E, path == 5 ? Data : 0f );
		Send( F, path == 6 ? Data : 0f );
		Send( G, path == 7 ? Data : 0f );
		Send( H, path == 8 ? Data : 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Path" ) ) Path = p.Value;
		if ( p.Number( "Data" ) ) Data = p.Value;
		p.Output( "A", A );
		p.Output( "B", B );
		p.Output( "C", C );
		p.Output( "D", D );
		p.Output( "E", E );
		p.Output( "F", F );
		p.Output( "G", G );
		p.Output( "H", H );
	}
}

[Icon( "looks_one" ), Title( "Wire Seven Segment" )]
public sealed class SWDecoder : SWDevice
{
	public const int ZeroDigit = 63;
	[Property, Hide] public ModelRenderer[] Bars { get; set; }
	[Property, ClientEditable, Title( "On color" )] public Color Ink { get; set; } = new Color( 0.1f, 0.95f, 0.65f );
	[Property, ClientEditable, Title( "Off color" )] public Color OffColor { get; set; } = new Color( 0.04f, 0.045f, 0.05f );
	[Property, ClientEditable] public bool Manual { get; set; }
	[Sync( SyncFlags.FromHost )] public int Lit { get; private set; } = ZeroDigit;
	int _segments;
	public float Digit { get; set; }
	public float Clear { get; set; }
	public SWOutput A { get; set; } = new SWOutput();
	public SWOutput B { get; set; } = new SWOutput();
	public SWOutput C { get; set; } = new SWOutput();
	public SWOutput D { get; set; } = new SWOutput();
	public SWOutput E { get; set; } = new SWOutput();
	public SWOutput F { get; set; } = new SWOutput();
	public SWOutput G { get; set; } = new SWOutput();
	public override string DeviceName => "7 Segment";
	public int Mask()
	{
		if ( Clear > 0f ) return 0;
		if ( Manual ) return _segments;
		switch ( (int)(MathF.Abs( MathF.Floor( Digit ) ) % 10f) )
		{
			case 0: return ZeroDigit;
			case 1: return 6;
			case 2: return 91;
			case 3: return 79;
			case 4: return 102;
			case 5: return 109;
			case 6: return 125;
			case 7: return 7;
			case 8: return 127;
			case 9: return 111;
		}
		return 0;
	}

	// Preview and older saves share the prefab's geometry and orientation.
	public static ModelRenderer[] CopyBars( SWDecoder template, GameObject parent )
	{
		var bars = new ModelRenderer[7];
		for ( int i = 0; i < bars.Length; i++ )
		{
			var source = template.Bars[i];
			var bar = new GameObject( true, source.GameObject.Name );
			bar.Parent = parent;
			bar.LocalTransform = source.GameObject.LocalTransform;
			bars[i] = bar.AddComponent<ModelRenderer>();
			bars[i].Model = source.Model;
		}
		return bars;
	}

	void UpgradeChip( BoxCollider box )
	{
		DefaultHousing = 0;
		var template = Sandbox.GameObject.GetPrefab( "swire/gates/decoder.prefab" )?.GetComponent<SWDecoder>( true );
		if ( !template.IsValid() || template.Bars == null ) return;
		box.Enabled = false;
		foreach ( var child in GameObject.Children )
			if ( child.Name == "Lens" || child.Name == "Case" || child.Name == "Stripe" || child.Name == "Glass" ) child.Enabled = false;
		Bars = CopyBars( template, GameObject );
		foreach ( var source in template.GetComponents<HullCollider>( true ) )
		{
			var hull = GameObject.AddComponent<HullCollider>();
			hull.Points = new List<Vector3>( source.Points );
			hull.Type = HullCollider.PrimitiveType.Points;
		}
	}

	protected override void OnEnabled()
	{
		// Older saves contain a single board collider and a textured lens.
		var box = GetComponent<BoxCollider>();
		if ( Bars == null && box.IsValid() ) UpgradeChip( box );
		base.OnEnabled();
		_lastMask = -1;
		RefreshBars();
	}

	public static void Paint( ModelRenderer[] bars, int mask, Color on, Color off )
	{
		if ( bars == null ) return;
		for ( int i = 0; i < bars.Length; i++ )
		{
			var tint = (mask & (1 << i)) != 0 ? on : off;
			if ( bars[i].IsValid() && bars[i].Tint != tint ) bars[i].Tint = tint;
		}
	}

	int _lastMask;
	Color _lastOn;
	Color _lastOff;
	void RefreshBars()
	{
		if ( _lastMask == Lit && _lastOn == Ink && _lastOff == OffColor ) return;
		_lastMask = Lit;
		_lastOn = Ink;
		_lastOff = OffColor;
		Paint( Bars, Lit, Ink, OffColor );
	}
	protected override void OnUpdate() { RefreshBars(); }
	protected override void Step( float dt ) { Draw( Mask() ); }
	protected override void ReleaseOutputs() { Draw( 0 ); }
	void Draw( int mask )
	{
		Lit = mask;
		Send( A, (mask >> 0) & 1 );
		Send( B, (mask >> 1) & 1 );
		Send( C, (mask >> 2) & 1 );
		Send( D, (mask >> 3) & 1 );
		Send( E, (mask >> 4) & 1 );
		Send( F, (mask >> 5) & 1 );
		Send( G, (mask >> 6) & 1 );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Digit" ) ) Digit = p.Value;
		for ( int i = 0; i < 7; i++ )
		{
			if ( !p.Number( "ABCDEFG".Substring( i, 1 ) ) ) continue;
			if ( p.Value > 0f ) _segments |= 1 << i;
			else _segments &= ~(1 << i);
		}
		if ( p.Number( "Clear" ) ) Clear = p.Value;
		p.Output( "A", A );
		p.Output( "B", B );
		p.Output( "C", C );
		p.Output( "D", D );
		p.Output( "E", E );
		p.Output( "F", F );
		p.Output( "G", G );
	}
}

public class SWLightDriver : SWDevice
{
	public override string DeviceName => "Light";
	[Property, ClientEditable] public Color Colour { get; set; } = Color.White;
	[Property, ClientEditable] public float Brightness { get; set; } = 4f;
	[Property, ClientEditable] public float Distance { get; set; } = 1024f;
	[Property, ClientEditable] public bool StartOn { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public Color Beam { get; set; }
	[Sync( SyncFlags.FromHost )] public float Radius { get; set; }
	[Sync( SyncFlags.FromHost )] public float Cone { get; set; }
	SWVectorSource _rgb;
	Vector3 _channels;
	float _distance, _brightness, _angle;
	bool _on = true, _switched;
	float _mountHeight;
	protected override void OnHousingChanged( BoxCollider box ) { _mountHeight = box.Scale.z; }
	PointLight _light;
	SpotLight _spot;
	string _lastCookie;
	GameObject _source;
	protected override void Step( float dt )
	{
		var v = _rgb.IsValid() ? SWVectorSource.Read(_rgb) : _channels;
		var c = Colour;
		if ( _rgb.IsValid() || Wired("Red") ) c.r = SWMath.Limit(v.x/255f,0,1);
		if ( _rgb.IsValid() || Wired("Green") ) c.g = SWMath.Limit(v.y/255f,0,1);
		if ( _rgb.IsValid() || Wired("Blue") ) c.b = SWMath.Limit(v.z/255f,0,1);
		bool on = _switched ? _on : StartOn;
		if ( this is SWLight light ) light.SampleLight( on, c );
		Beam = on ? c * SWMath.Limit(Wired("Brightness") ? _brightness : Brightness,0,100) : Color.Black;
		Radius = SWMath.Limit(Wired("Distance") ? _distance : Distance,1,8192);
		if ( this is SWLamp lamp )
		{
			Cone = SWMath.Limit(Wired("FOV") || Wired("Angle") ? _angle : lamp.FOV,2,180) * 0.5f;
			lamp.SelectTexture();
		}
	}
	protected override void OnUpdate()
	{
		if ( !Scene.Camera.IsValid() ) return;
		if ( !_source.IsValid() )
		{
			_source = new GameObject(true,"Wire light");
			_source.NetworkMode = NetworkMode.Never;
			_source.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			_source.Parent = GameObject;
			_source.LocalRotation = Rotation.FromPitch(-90);
			if ( this is SWLamp ) _spot = _source.AddComponent<SpotLight>();
			else _light = _source.AddComponent<PointLight>();
		}
		_source.LocalPosition = Vector3.Up*(_mountHeight+1f);
		_source.Enabled = Beam != Color.Black;
		if ( this is SWLight light )
		{
			_source.Enabled = light.Radiant && Beam != Color.Black;
			light.DrawLight( _source.LocalPosition );
		}
		if ( _spot.IsValid() )
		{
			var lamp = this as SWLamp;
			if ( lamp.IsValid() && _lastCookie != lamp.CookiePath )
			{
				_lastCookie = lamp.CookiePath;
				_spot.Cookie = string.IsNullOrEmpty(_lastCookie) ? null : Texture.Load(_lastCookie);
			}
			_spot.LightColor = Beam;
			_spot.Radius = Radius;
			_spot.ConeOuter = Cone;
			_spot.ConeInner = Cone*0.7f;
		}
		else if ( _light.IsValid() ) { _light.LightColor = Beam; _light.Radius = Radius; }
	}
	protected override void OnDisabled() { if ( _source.IsValid() ) _source.Destroy(); _lastCookie = null; base.OnDisabled(); }
	protected override void DefinePorts( SWPorts p )
	{
		if ( this is SWLight && p.Number("On") ) { _on = p.Value != 0; _switched = true; }
		if ( p.Number("Red") ) _channels.x = p.Value;
		if ( p.Number("Green") ) _channels.y = p.Value;
		if ( p.Number("Blue") ) _channels.z = p.Value;
		if ( this is SWLight bulb ) bulb.GlowPorts( p );
		if ( p.Link("RGB",SWLink.Vector) ) _rgb = p.Source as SWVectorSource;
		if ( this is SWLight light && p.Number( "SpriteSize" ) ) light.WiredSize = p.Value;
		if ( p.Number("Brightness") ) _brightness = p.Value;
		if ( p.Number("Distance") ) _distance = p.Value;
		if ( this is SWLamp && p.Number("On") ) { _on = p.Value != 0; _switched = true; }
		if ( p.Pulse("TurnOn") ) { _on = true; _switched = true; }
		if ( p.Pulse("TurnOff") ) { _on = false; _switched = true; }
		if ( p.Pulse("Toggle") || p.Pulse("Trigger") ) { _on = !(_switched ? _on : StartOn); _switched = true; }
		if ( this is SWLamp && (p.Number("Angle") || p.Number("FOV")) ) _angle = p.Value;
	}
}

public sealed class SWLight : SWLightDriver
{
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	bool _glow;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool Glow
	{
		get => _glow;
		set
		{
			if ( _glow == value ) return;
			var old = BeforePortEdit();
			_glow = value;
			if ( old != null ) InputsChanged( old );
		}
	}
	protected override int Layout => Glow ? 1 : 0;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool Radiant { get; set; } = true;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool Directional { get; set; }
	[Property, ClientEditable, Range(0,256)] public float SpriteSize { get; set; } = 128f;
	[Sync( SyncFlags.FromHost )] public Color SpriteTint { get; set; }
	[Sync( SyncFlags.FromHost )] public float Diameter { get; set; }
	[Sync( SyncFlags.FromHost )] public float GlowIntensity { get; set; }
	[Sync( SyncFlags.FromHost )] public float GlowRadius { get; set; }

	public float WiredSize;
	float _intensity, _radius;
	PointLight _glowLight;
	SpotLight _directional;
	SpriteRenderer _sprite;
	GameObject _holder;

	public void GlowPorts( SWPorts p )
	{
		if ( !Glow && !p.Releasing ) return;
		if ( p.Number( "GlowBrightness" ) ) _intensity = p.Value;
		if ( p.Number( "GlowSize" ) ) _radius = p.Value;
	}

	public void SampleLight( bool on, Color tint )
	{
		SpriteTint = on ? tint : Color.Black;
		Diameter = SWMath.Limit( Wired( "SpriteSize" ) ? WiredSize : SpriteSize, 0, 256 );
		GlowIntensity = SWMath.Limit( Wired( "GlowBrightness" ) ? _intensity : Brightness, 0, 10 );
		GlowRadius = SWMath.Limit( Wired( "GlowSize" ) ? _radius : Distance, 0, 1024 );
	}

	public void DrawLight( Vector3 mount )
	{
		if ( !_holder.IsValid() )
		{
			_holder = new GameObject( true, "Wire glow" );
			_holder.NetworkMode = NetworkMode.Never;
			_holder.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			_holder.Parent = GameObject;
			_holder.LocalRotation = Rotation.FromPitch( -90 );
			_sprite = _holder.AddComponent<SpriteRenderer>();
			_sprite.Sprite = Sprite.FromTexture( Texture.Load( "textures/particles/flares/light_glow_01.vtex" ) );
			_sprite.Additive = true;
		}
		_holder.LocalPosition = mount;
		bool lit = SpriteTint != Color.Black;
		_sprite.Enabled = lit && Diameter > 0;
		_sprite.Size = new Vector2( Diameter, Diameter );
		_sprite.Color = SpriteTint;
		if ( Glow && !_glowLight.IsValid() ) _glowLight = _holder.AddComponent<PointLight>();
		if ( _glowLight.IsValid() )
		{
			_glowLight.Enabled = lit && Glow && GlowRadius > 0 && GlowIntensity > 0;
			_glowLight.LightColor = SpriteTint * GlowIntensity;
			_glowLight.Radius = GlowRadius;
		}
		if ( Directional && !_directional.IsValid() ) _directional = _holder.AddComponent<SpotLight>();
		if ( _directional.IsValid() )
		{
			_directional.Enabled = Directional && lit;
			_directional.ConeOuter = 45;
			_directional.ConeInner = 32;
			_directional.Radius = 1024;
			_directional.LightColor = Beam;
		}
	}
	protected override void OnDisabled()
	{
		if ( _holder.IsValid() ) _holder.Destroy();
		base.OnDisabled();
	}
}

public sealed class SWLamp : SWLightDriver
{
	public override string DeviceName => "Lamp";
	[Property, ClientEditable, Sandbox.UI.ResourceSelect( Extension = "vtex", Popup = true ), Title( "Projected texture" )] public string ProjectedTexture { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string CookiePath { get; set; } = "";
	SWTextSource _texture;

	public void SelectTexture()
	{
		string path = (_texture.IsValid() && _texture.Active ? _texture.Text : ProjectedTexture) ?? "";
		CookiePath = path.Length < 200 && !path.Contains("..") && !path.Contains(":") && path.EndsWith(".vtex",StringComparison.OrdinalIgnoreCase) ? path : "";
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Texture", SWLink.Text ) ) _texture = p.Source as SWTextSource;
	}
	[Property, ClientEditable, Range(2,180)] public float FOV { get; set; } = 90f;
}
