public enum SWTextOp
{
	Literal, Identity, Concat, Upper, Lower, Trim, Reverse, Index, Substring, Replace,
	Repeat, Select, FromNumber, FromCode, Equal, NotEqual, Length, Find, ToNumber, ToCode
}

// Text travels by a typed reference. Bound both stored data and the short replica
// used on the chip face so even a feedback loop cannot grow without limit.
public class SWTextSource : SWNumber
{
	public string Text { get; set; } = "";
}

public sealed class SWTextChannel : SWTextSource
{
	public SWDevice Device;
	public int Slot;
	// Keep indexed text dispatch outside the shared script base. Breen can
	// bind the earlier base declaration on cold load with other addons.
	public static string Read( SWDevice device, int slot )
	{
		if ( !device.IsValid() || !device.Active ) return "";
		if ( device is SWConstants bank ) return bank.TextAt(slot);
		if ( device is SWKeyboard keyboard )
			return keyboard.Key.Value > 0 && keyboard.Text.Length > 0 ? keyboard.Text.Substring(keyboard.Text.Length - 1) : "";
		if ( device is SWTextReceiver receiver ) return receiver.TextAt(slot);
		if ( device is SWEntityGate entity ) return entity.Marked.IsValid() ? entity.Marked.Name : "";
		if ( device is SWRanger ranger && slot == 5 ) return ranger.HitSteamId;
		if ( device is SWVectorSource vector ) return SWAngleGate.Triple( vector.Sample );
		return "";
	}
	public override float Evaluate( float dt )
	{
		Text = SWText.Clip( Read( Device, Slot ), 256 );
		return Text.Length;
	}
}

[Icon( "text_fields" ), Title( "Wire Text" )]
public sealed class SWText : SWTextSource
{
	[Property, ClientEditable] public SWTextOp Operation { get; set; }
	[Property, ClientEditable] public string Literal { get; set; } = "Wire";
	public SWTextSource A { get; set; }
	public SWTextSource B { get; set; }
	SWTextSource[] _extra = new SWTextSource[6];
	SWTextSource _replacement;
	public float Index { get; set; }
	public float End { get; set; }
	[Sync( SyncFlags.FromHost )] public string Preview { get; private set; } = "";
	public override string DeviceName => Operation.ToString();

	public static string Clip( string text, int limit )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		return text.Length > limit ? text.Substring( 0, limit ) : text;
	}

	int Offset( float n, int length )
	{
		int i = (int)SWMath.Limit( n, -256, 257 );
		return Math.Clamp( i < 0 ? length + i : i - 1, 0, length );
	}

	public string TransformText( string a, string b )
	{
		switch ( Operation )
		{
			case SWTextOp.Literal: return Clip( Literal, 256 );
			case SWTextOp.Concat:
				string joined = a + b;
				foreach ( var source in _extra )
					if ( joined.Length < 256 && source.IsValid() && source.Active ) joined += source.Text;
				return Clip( joined, 256 );
			case SWTextOp.Upper: return a.ToUpperInvariant();
			case SWTextOp.Lower: return a.ToLowerInvariant();
			case SWTextOp.Trim: return a.Trim();
			case SWTextOp.Reverse:
				var chars = a.ToCharArray();
				Array.Reverse( chars );
				return new string( chars );
			case SWTextOp.Index:
				int pos = Offset( Index, a.Length );
				return pos >= a.Length ? "" : a.Substring( pos, 1 );
			case SWTextOp.Substring:
				int start = Offset( Index, a.Length );
				int stop = End == 0f ? a.Length : Math.Min( a.Length, Offset( End, a.Length ) + 1 );
				return stop <= start ? "" : a.Substring( start, stop - start );
			case SWTextOp.Replace:
				if ( b.Length == 0 ) return a;
				return Clip( a.Replace( b, Clip( _replacement.IsValid() && _replacement.Active ? _replacement.Text : Literal, 64 ) ), 256 );
			case SWTextOp.Repeat:
				if ( a.Length == 0 ) return "";
				int count = Math.Clamp( (int)Index, 0, 256 / a.Length );
				string repeated = "";
				for ( int i = 0; i < count; i++ ) repeated += a;
				return repeated;
			case SWTextOp.Select:
				if ( Index < 3f ) return Index > 0f && Index < 2f ? a : b;
				var pick = _extra[Math.Clamp((int)Index,3,8)-3];
				return pick.IsValid() && pick.Active ? pick.Text : "";
			case SWTextOp.FromNumber: return SWMath.Format( Index );
			case SWTextOp.FromCode: return ((char)Math.Clamp( (int)Index, 0, 255 )).ToString();
		}
		return a;
	}

	string _lastA;
	string _lastB;
	string _lastLiteral;
	float _lastIndex;
	float _lastEnd;
	float _numeric;
	SWTextOp _lastOp;

	public override float Evaluate( float dt )
	{
		string a = A == null || !A.Active ? Clip( Literal, 256 ) : A.Text;
		string b = B == null || !B.Active ? "" : B.Text;
		if ( Operation != SWTextOp.Concat && Operation != SWTextOp.Select && Operation != SWTextOp.Replace && a == _lastA && b == _lastB && Literal == _lastLiteral && Index == _lastIndex && End == _lastEnd && Operation == _lastOp )
			return _numeric;

		_lastA = a; _lastB = b; _lastLiteral = Literal;
		_lastIndex = Index; _lastEnd = End; _lastOp = Operation;
		Text = TransformText( a, b );
		Preview = Clip( Text, 16 );
		_numeric = Text.Length;
		switch ( Operation )
		{
			case SWTextOp.Equal: _numeric = a == b ? 1f : 0f; break;
			case SWTextOp.NotEqual: _numeric = a != b ? 1f : 0f; break;
			case SWTextOp.Find: _numeric = a.IndexOf( b, Offset( Index, a.Length ) ) + 1; break;
			case SWTextOp.ToNumber:
				float number;
				_numeric = float.TryParse( a, out number ) ? SWMath.Clean( number ) : 0f;
				break;
			case SWTextOp.ToCode: _numeric = a.Length == 0 ? 0f : (int)a[0]; break;
		}
		return _numeric;
	}

	protected override void OnUpdate() { Show( Preview ); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "String" );
		if ( p.Link( "A", SWLink.Text ) ) A = p.Source as SWTextSource;
		if ( p.Link( "B", SWLink.Text ) ) B = p.Source as SWTextSource;
		for ( int i = 0; i < 6; i++ )
			if ( p.Link( "CDEFGH".Substring( i, 1 ), SWLink.Text ) ) _extra[i] = p.Source as SWTextSource;
		if ( p.Link( "Replacer", SWLink.Text ) ) _replacement = p.Source as SWTextSource;
		if ( p.Number( "Index" ) ) Index = p.Value;
		if ( p.Number( "End" ) ) End = p.Value;
	}
}

[Icon( "subtitles" ), Title( "Wire Text Screen" )]
public sealed class SWTextScreen : SWDevice
{
	public SWTextSource Source { get; set; }
	[Property, ClientEditable] public string Message { get; set; } = "S&Wire";
	public float Blank { get; set; }
	[Sync( SyncFlags.FromHost )] public string Content { get; private set; } = "";
	public override string DeviceName => "Text Screen";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public Color TextColour { get; set; } = Color.White;
	float _next;
	protected override void Step( float dt )
	{
		_next -= dt;
		if ( _next > 0f ) return;
		_next = 0.1f;
		string s = Source == null || !Source.Active ? Message : Source.Text;
		Content = Blank > 0f ? "" : SWText.Clip( s, 128 );
	}

	string _shown;
	protected override void OnUpdate()
	{
		if ( Display.IsValid() ) Display.Color = TextColour;
		if ( _shown == Content || Content == null ) return;
		_shown = Content;
		string wrapped = "";
		int start = 0;
		for ( int i = 0; i < Content.Length; i++ )
		{
			if ( Content[i] == '\n' || i - start == 20 )
			{
				wrapped += Content.Substring( start, i - start ) + "\n";
				start = Content[i] == '\n' ? i + 1 : i;
			}
		}
		Show( wrapped + Content.Substring( start ) );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Source", SWLink.Text ) ) Source = p.Source as SWTextSource;
		if ( p.Number( "Blank" ) ) Blank = p.Value;
	}
}
