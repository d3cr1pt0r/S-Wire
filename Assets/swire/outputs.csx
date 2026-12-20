[Icon( "monitor" ), Title( "Wire Screen" )]
public sealed class SWScreen : SWDevice
{
	[Property, ClientEditable] public bool TwoRows { get; set; }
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
		First = SWMath.Clean( A );
		Second = SWMath.Clean( B );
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
		if ( p.Number( "B" ) ) B = p.Value;
		if ( p.Number( "Hold" ) ) Hold = p.Value;
	}
}

[Icon( "lightbulb" ), Title( "Wire Indicator" )]
public sealed class SWIndicator : SWDevice
{
	[Property, Hide] public ModelRenderer Lens { get; set; }
	[Property, ClientEditable] public Color Low { get; set; } = new Color( 0.08f, 0.1f, 0.15f );
	[Property, ClientEditable] public Color High { get; set; } = new Color( 0.12f, 1f, 0.48f );
	[Property, ClientEditable] public float OffValue { get; set; }
	[Property, ClientEditable] public float OnValue { get; set; } = 1f;
	public float A { get; set; }
	[Sync( SyncFlags.FromHost )] public float Level { get; private set; }
	public override string DeviceName => "Indicator";
	public float Fraction() => SWMath.Limit( SWMath.Divide( A - OffValue, OnValue - OffValue ), 0f, 1f );

	protected override void Step( float dt ) { Level = SWMath.Clean( Fraction() ); }
	protected override void OnUpdate()
	{
		var face = HousingRenderer ?? Lens; if ( face.IsValid() ) face.Tint = Color.Lerp( Low, High, Level );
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
	float Channel( float value ) => SWMath.Limit( SWMath.Clean( value ) / 255f, 0f, 1f );
	protected override void Step( float dt ) { Pixel = new Color( Channel( Red ), Channel( Green ), Channel( Blue ) ); }
	protected override void OnUpdate() { var face = HousingRenderer ?? Lens; if ( face.IsValid() ) face.Tint = Pixel; }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Red" ) ) Red = p.Value;
		if ( p.Number( "Green" ) ) Green = p.Value;
		if ( p.Number( "Blue" ) ) Blue = p.Value;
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
