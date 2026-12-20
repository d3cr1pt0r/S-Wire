// The same pitch and inset drive the physical key tops and the contact test.
// Local +X is the top edge of the panel and local -Y points to the right.
public class SWKeySurface : SWInteractive
{
	[Sync( SyncFlags.FromHost )] public string Readout { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public int Lit { get; set; }
	[Sync( SyncFlags.FromHost )] public int Flash { get; set; }
	protected override Vector2 Surface => new Vector2( 12f, 14f );
	protected override float CenterX => -2f;
	GameObject[] _tops = new GameObject[16];
	ModelRenderer[] _faces = new ModelRenderer[16];
	int _shown = -1;
	float _until;
	string _previous;
	// Old saves still have ten caps on a three-column grid.
	bool _legacy;
	protected override void OnEnabled()
	{
		base.OnEnabled();
		_legacy = this is SWNumpad && GameObject.Children.Any( x => x.Name == "Key10" )
			&& !GameObject.Children.Any( x => x.Name == "Key15" );
	}
	int Columns => this is SWNumpad && !_legacy ? 4 : 3;
	protected string Labels => _legacy ? "123456789 0 " : this is SWNumpad ? "123+456-789*0.E/" : "123456789*0#";

	public string KeyAt( float x, float y )
	{
		if ( !(x >= 0 && x < 1 && y >= 0 && y < 1) ) return "";
		float col = x * Columns;
		float row = y * 4;
		if ( MathF.Abs( col - (int)col - 0.5f ) > 0.44f || MathF.Abs( row - (int)row - 0.5f ) > 0.44f ) return "";
		string key = Labels.Substring( (int)row * Columns + (int)col, 1 );
		return key == " " ? "" : key;
	}
	protected string PressKey( float x, float y )
	{
		string key = KeyAt( x, y );
		if ( key != "" )
		{
			Flash = 1 << Labels.IndexOf( key );
			_until = Time.Now + 0.14f;
		}
		return key;
	}
	protected override void Step( float dt )
	{
		base.Step( dt );
		if ( !Held && Time.Now >= _until ) Flash = 0;
	}
	protected override void OnUpdate()
	{
		if ( !Display.IsValid() ) return;
		if ( _previous != Readout )
		{
			_previous = Readout;
			Display.Text = string.IsNullOrEmpty( Readout ) ? (this is SWKeypad ? "ENTER CODE" : "READY") : Readout;
			Display.Scale = MathF.Min( 0.043f, 0.31f / Display.Text.Length );
		}
		int mask = Lit | Flash;
		if ( mask == _shown ) return;
		for ( int i = 0; i < Labels.Length; i++ )
		{
			if ( !_tops[i].IsValid() )
			{
				if ( Labels[i] == ' ' ) continue;
				_tops[i] = GameObject.Children.FirstOrDefault( c => c.Name == "Key" + i );
				if ( !_tops[i].IsValid() ) continue;
				_faces[i] = _tops[i].GetComponentInChildren<ModelRenderer>();
			}
			bool down = (mask & (1 << i)) != 0;
			_tops[i].LocalPosition = new Vector3( CenterX + (1.5f - i / Columns) * 3.5f, (0.5f * (Columns - 1) - i % Columns) * (12f / Columns), down ? 2.58f : 2.8f );
			_faces[i].Tint = down ? new Color(0.01f,0.72f,0.56f) : Labels[i] == '*' ? new Color(0.65f,0.14f,0.05f)
				: Labels[i] == '#' || Labels[i] == 'E' ? new Color(0.02f,0.36f,0.20f) : new Color(0.12f,0.17f,0.23f);
		}
		_shown = mask;
	}
}
