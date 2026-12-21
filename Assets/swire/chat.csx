// Only public messages participate. A filtered message must never escape
// its intended recipients through a circuit or a replicated display.
public sealed class SWChat : GameObjectSystem, IChatEvent
{
	public SWChat( Scene scene ) : base( scene ) {}
	Connection _last;
	float _time;
	string _message;
	public void OnChatMessage( ChatMessageEvent e )
	{
		if ( !Networking.IsHost || e == null || e.Suppress || e.RecipientFilter != null || e.Sender == null || e.Message == null ) return;
		if ( _last == e.Sender && _time == Time.Now && _message == e.Message ) return;
		_last = e.Sender;
		_time = Time.Now;
		_message = e.Message;
		var speaker = Player.FindForConnection( e.Sender );
		if ( !speaker.IsValid() || speaker.Scene != Scene ) return;
		foreach ( var receiver in Scene.GetAllComponents<SWTextReceiver>() )
			if ( receiver.Active && receiver.ListenToChat ) receiver.ReceiveFrom( e.Message, speaker.GameObject );
	}
}

// Lua-style byte classes on the ASCII range. Separate limits on pattern
// length, captures and work bound backtracking even for hostile chat input.
public sealed class SWPattern
{
	string _input, _pattern;
	bool _fold;
	int _budget, _count;
	int[] _start = new int[24];
	string[] _values = new string[24];
	public string Error = "";
	public string Captures = "";
	char Fold( char c ) => _fold ? char.ToLowerInvariant( c ) : c;
	char At( int i ) => i < 0 || i >= _input.Length ? '\0' : _input[i];
	bool Fail( string reason ) { Error = reason; return false; }
	bool Class( char c, char token )
	{
		bool letter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
		bool digit = c >= '0' && c <= '9';
		bool ok;
		switch ( char.ToLowerInvariant( token ) )
		{
			case 'a': ok = letter; break;
			case 'c': ok = c < 32 || c == 127; break;
			case 'd': ok = digit; break;
			case 'g': ok = c > 32 && c < 127; break;
			case 'l': ok = letter && c >= 'a'; break;
			case 'p': ok = c > 32 && c < 127 && !letter && !digit; break;
			case 's': ok = c == ' ' || (c >= 9 && c <= 13); break;
			case 'u': ok = letter && c <= 'Z'; break;
			case 'w': ok = letter || digit; break;
			case 'x': ok = digit || (c >= 'A' && c <= 'F') || (c >= 'a' && c <= 'f'); break;
			case 'z': ok = c == 0; break;
			default: return Fold( c ) == Fold( token );
		}
		return char.IsUpper( token ) != ok;
	}
	int End( int p )
	{
		if ( _pattern[p] == '%' ) return p + 2;
		if ( _pattern[p] != '[' ) return p + 1;
		int i = p + 1;
		if ( i < _pattern.Length && _pattern[i] == '^' ) i++;
		int first = i;
		while ( i < _pattern.Length )
		{
			if ( i > first && _pattern[i] == ']' ) return i + 1;
			i += _pattern[i] == '%' ? 2 : 1;
		}
		return _pattern.Length + 1;
	}
	bool Accept( char c, int p, int end )
	{
		if ( --_budget < 0 ) return Fail( "Pattern work limit" );
		char t = _pattern[p];
		if ( t == '%' ) return Class( c, _pattern[p+1] );
		if ( t != '[' ) return t == '.' || Fold(c) == Fold(t);
		bool inverse = _pattern[++p] == '^';
		if ( inverse ) p++;
		while ( p < end - 1 )
		{
			char item = _pattern[p++];
			if ( item == '%' ) { if ( Class( c, _pattern[p++] ) ) return !inverse; }
			else if ( p + 1 < end - 1 && _pattern[p] == '-' )
			{
				if ( Fold(c) >= Fold(item) && Fold(c) <= Fold(_pattern[p+1]) ) return !inverse;
				p += 2;
			}
			else if ( Fold(c) == Fold(item) ) return !inverse;
		}
		return inverse;
	}
	bool Seek( int i, int p )
	{
		if ( Error.Length > 0 ) return false;
		if ( --_budget < 0 ) return Fail( "Pattern work limit" );
		int n = _pattern.Length;
		if ( p == n ) { _end = i; return true; }
		char t = _pattern[p];
		if ( t == '$' && p + 1 == n ) { _end = i; return i == _input.Length; }
		if ( t == '(' )
		{
			int slot = _count++;
			_start[slot] = i;
			bool position = _pattern[p+1] == ')';
			_values[slot] = position ? (i + 1).ToString() : null;
			if ( Seek( i, p + (position ? 2 : 1) ) ) return true;
			_count--;
			return false;
		}
		if ( t == ')' )
		{
			int slot = _count - 1;
			while ( slot >= 0 && _values[slot] != null ) slot--;
			if ( slot < 0 ) return Fail( "Unbalanced capture" );
			_values[slot] = _input.Substring( _start[slot], i - _start[slot] );
			if ( Seek( i, p + 1 ) ) return true;
			_values[slot] = null;
			return false;
		}
		if ( t == '%' )
		{
			char code = _pattern[p+1];
			if ( code == 'b' )
			{
				if ( i >= _input.Length || At(i) != _pattern[p+2] ) return false;
				int level = 1;
				while ( ++i < _input.Length )
				{
					if ( --_budget < 0 ) return Fail( "Pattern work limit" );
					if ( At(i) == _pattern[p+3] ) { if ( --level == 0 ) return Seek( i+1, p+4 ); }
					else if ( At(i) == _pattern[p+2] ) level++;
				}
				return false;
			}
			if ( code == 'f' )
			{
				int next = End( p+2 );
				return !Accept( At(i-1), p+2, next ) && Accept( At(i), p+2, next ) && Seek( i, next );
			}
			if ( code >= '1' && code <= '9' )
			{
				int slot = code - '1';
				if ( slot >= _count || _values[slot] == null ) return Fail( "Unknown capture" );
				foreach ( char c in _values[slot] ) if ( i >= _input.Length || Fold(At(i++)) != Fold(c) ) return false;
				return Seek( i, p+2 );
			}
		}
		int end = End( p );
		char suffix = end < n ? _pattern[end] : '\0';
		if ( suffix != '*' && suffix != '?' && suffix != '+' && suffix != '-' )
			return i < _input.Length && Accept( At(i), p, end ) && Seek( i+1, end );
		int max = i;
		if ( suffix == '-' && Seek( i, end+1 ) ) return true;
		while ( max < _input.Length && Accept( At(max), p, end ) )
		{
			max++;
			if ( suffix == '?' ) break;
			if ( suffix == '-' && Seek( max, end+1 ) ) return true;
		}
		if ( suffix == '-' ) return false;
		for ( int k = max; k >= i + (suffix == '+' ? 1 : 0) && Error.Length == 0; k-- )
			if ( Seek( k, end+1 ) ) return true;
		return false;
	}
	int _end;
	// Share the receiver's Lua matcher and one bounded work budget across all matches.
	public string Substitute( string input, string pattern, string replacement )
	{
		if ( !Prepare( input, pattern, false ) ) return "";
		string result = "";
		bool anchored = _pattern.StartsWith( "^" );
		for ( int i = 0; i <= input.Length && result.Length < 256; )
		{
			_count = 0;
			if ( Seek( i, anchored ? 1 : 0 ) )
			{
				for ( int j = 0; j < replacement.Length && result.Length < 256; j++ )
				{
					char c = replacement[j];
					if ( c != '%' ) { result += c; continue; }
					if ( ++j >= replacement.Length ) return "";
					c = replacement[j];
					if ( c == '%' ) result += "%";
					else if ( c == '0' || c == '1' && _count == 0 ) result += input.Substring( i, _end - i );
					else if ( c >= '1' && c <= '9' && c - '1' < _count ) result += _values[c - '1'];
					else return "";
				}
				if ( _end > i ) { i = _end; if ( anchored ) { result += input.Substring( i ); break; } continue; }
			}
			if ( Error.Length > 0 ) return "";
			if ( i == input.Length ) break;
			result += input[i++];
			if ( anchored ) { result += input.Substring( i ); break; }
		}
		return SWText.Clip( result, 256 );
	}

	bool Prepare( string input, string pattern, bool ignoreCase )
	{
		Error = "";
		Captures = "";
		_input = input ?? "";
		_pattern = pattern ?? "";
		_fold = ignoreCase;
		_budget = 8192;
		_count = 0;
		int depth = 0, count = 0;
		int n = _pattern.Length;
		if ( n > 128 ) return Fail( "Pattern exceeds 128 characters" );
		for ( int p = 0; p < n; )
		{
			char t = _pattern[p];
			if ( t == '(' ) { depth++; if ( ++count > 24 ) return Fail( "Too many captures" ); }
			if ( t == ')' && --depth < 0 ) return Fail( "Unbalanced capture" );
			if ( t == '%' && p + 1 < n && _pattern[p+1] == 'b' ) p += 4;
			else
			{
				if ( t == '%' && p + 1 < n && _pattern[p+1] == 'f' )
				{
					p += 2;
					if ( p >= n || _pattern[p] != '[' ) return Fail( "Expected frontier set" );
				}
				p = End( p );
			}
			if ( p > n ) return Fail( "Incomplete pattern" );
		}
		if ( depth != 0 ) return Fail( "Unbalanced capture" );
		return true;
	}
	public bool Find( string input, string pattern, bool ignoreCase )
	{
		if ( !Prepare( input, pattern, ignoreCase ) ) return false;
		int n = _pattern.Length;
		bool anchor = n > 0 && _pattern[0] == '^';
		for ( int i = 0; i <= (anchor ? 0 : _input.Length) && Error.Length == 0; i++ )
		{
			if ( !Seek( i, anchor ? 1 : 0 ) ) continue;
			if ( _count == 0 ) Captures = _input.Substring( i, _end - i );
			for ( int k = 0; k < _count; k++ ) Captures += (k == 0 ? "" : ",") + _values[k];
			return true;
		}
		return false;
	}
}
