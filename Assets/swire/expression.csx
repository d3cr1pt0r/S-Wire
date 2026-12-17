// Numeric subset of Wiremod Expression 2. Source becomes a bounded bytecode
// program, never an s&box script. Only the instructions below can be executed.
public class SWProgram
{
	public SWGraphics Screen { get; set; }
	public string Error { get; private set; } = "";
	string _source;
	int _cursor;
	string _token;
	int _line = 1;
	int _depth;
	List<string> _code = new List<string>();
	List<float> _args = new List<float>();
	List<string> _names = new List<string>();
	List<int> _persist = new List<int>();
	float[] _slots = new float[64];
	float[] _last = new float[64];
	float[] _stack = new float[256];
	bool _first = true;

	public float Output( int index ) => _slots[4 + index];

	void Fail( string reason )
	{
		if ( Error == "" ) Error = "Line " + _line + "  " + reason;
	}

	bool Letter( char c ) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '_';
	bool Digit( char c ) => c >= '0' && c <= '9';

	void Next()
	{
		_token = "";
		while ( _cursor < _source.Length )
		{
			int start = _cursor;
			char c = _source[_cursor++];
			if ( c == ' ' || c == '\t' || c == '\r' ) continue;
			if ( c == '#' )
			{
				while ( _cursor < _source.Length && _source[_cursor] != '\n' ) _cursor++;
				continue;
			}
			if ( c == '\n' ) { _line++; _token = ";"; return; }
			if ( Letter( c ) )
			{
				while ( _cursor < _source.Length && (Letter( _source[_cursor] ) || Digit( _source[_cursor] )) ) _cursor++;
			}
			else if ( Digit( c ) || c == '.' )
			{
				while ( _cursor < _source.Length && (Digit( _source[_cursor] ) || _source[_cursor] == '.') ) _cursor++;
			}
			else if ( _cursor < _source.Length && _source[_cursor] == '=' && "=<>!+-*/".Contains( c ) ) _cursor++;
			else if ( _cursor < _source.Length && _source[_cursor] == c && (c == '+' || c == '-') ) _cursor++;
			_token = _source.Substring( start, _cursor - start );
			return;
		}
	}

	bool Take( string s )
	{
		if ( _token != s ) return false;
		Next();
		return true;
	}

	int Slot( string name, bool create )
	{
		int i = _names.IndexOf( name );
		if ( i >= 0 ) return i;
		if ( !create || name.Length == 0 || name[0] < 'A' || name[0] > 'Z' || _names.Count >= 64 )
		{
			Fail( "Variable " + name );
			return 0;
		}
		_names.Add( name );
		return _names.Count - 1;
	}

	void Emit( string op, float arg = 0f )
	{
		if ( _code.Count >= 256 ) { Fail( "Too many operations" ); return; }
		_code.Add( op );
		_args.Add( arg );
	}

	void Directive()
	{
		string name = _token;
		Next();
		if ( name != "inputs" && name != "outputs" && name != "persist" && name != "name" )
			Fail( "Directive " + name );
		while ( _token != "" && _token != ";" && Error == "" )
		{
			if ( name != "name" )
			{
				if ( name == "inputs" && Take( "EGP" ) )
				{
					if ( !Take( ":" ) || !Take( "wirelink" ) ) Fail( "Use EGP:wirelink" );
					continue;
				}
				int i = Slot( _token, name == "persist" );
				if ( name == "inputs" && i >= 4 ) Fail( "Use A B C D" );
				if ( name == "outputs" && (i < 4 || i > 7) ) Fail( "Use Out X Y Z" );
				if ( name == "persist" )
				{
					if ( i < 8 ) Fail( "Reserved port" );
					_persist.Add( i );
				}
			}
			Next();
		}
	}

	int Priority( string op )
	{
		switch ( op )
		{
			case "|": return 1;
			case "&": return 2;
			case "==": case "!=": return 3;
			case "<": case ">": case "<=": case ">=": return 4;
			case "+": case "-": return 5;
			case "*": case "/": case "%": return 6;
			case "^": return 7;
		}
		return -1;
	}

	int Arity( string name )
	{
		switch ( name )
		{
			case "first": case "tickInterval": return 0;
			case "abs": case "round": case "floor": case "ceil": case "sqrt": case "exp":
			case "sin": case "cos": case "tan": case "sinr": case "cosr": case "tanr":
			case "asin": case "acos": case "atan": case "log": case "sign": return 1;
			case "min": case "max": case "atan2": case "mod": return 2;
			case "clamp": case "lerp": return 3;
		}
		return -1;
	}

	void Atom()
	{
		string word = _token;
		if ( Take( "(" ) )
		{
			Expression( 0 );
			if ( !Take( ")" ) ) Fail( "Expected )" );
		}
		else if ( Take( "-" ) || Take( "!" ) || Take( "+" ) )
		{
			Expression( 8 );
			if ( word != "+" ) Emit( word == "-" ? "neg" : "!", 1f );
		}
		else if ( Take( "$" ) || Take( "~" ) )
		{
			Emit( word, Slot( _token, false ) );
			Next();
		}
		else if ( Take( "_PI" ) ) Emit( "n", MathF.PI );
		else if ( word.Length > 0 && (Digit( word[0] ) || word[0] == '.') )
		{
			float n;
			if ( !float.TryParse( word, out n ) || !float.IsFinite( n ) ) Fail( "Bad number" );
			else Emit( "n", n );
			Next();
		}
		else
		{
			Next();
			if ( !Take( "(" ) ) { Emit( "load", Slot( word, false ) ); return; }
			int count = Arity( word );
			if ( count < 0 ) { Fail( "Function " + word ); return; }
			for ( int i = 0; i < count; i++ )
			{
				if ( i > 0 && !Take( "," ) ) Fail( "Expected comma" );
				Expression( 0 );
			}
			if ( !Take( ")" ) ) Fail( "Expected )" );
			Emit( word, count );
		}
	}

	void Expression( int min )
	{
		if ( Error != "" ) return;
		if ( _depth >= 16 ) { Fail( "Too deep" ); return; }
		_depth++;
		Atom();
		while ( Error == "" && Priority( _token ) >= min )
		{
			string op = _token;
			Next();
			Expression( Priority( op ) + 1 );
			Emit( op, 2f );
		}
		if ( min == 0 && Take( "?" ) )
		{
			Expression( 0 );
			if ( !Take( ":" ) ) Fail( "Expected colon" );
			Expression( 0 );
			Emit( "?", 3f );
		}
		_depth--;
	}

	void Separators()
	{
		while ( Take( ";" ) ) {}
	}

	void Block()
	{
		Separators();
		if ( !Take( "{" ) ) { Fail( "Expected {" ); return; }
		Statements( true );
		if ( !Take( "}" ) ) Fail( "Expected }" );
		Separators();
	}

	void Branch( bool loop )
	{
		if ( _depth >= 16 ) { Fail( "Too deep" ); return; }
		if ( !Take( "(" ) ) { Fail( "Expected (" ); return; }
		_depth++;
		int start = _code.Count;
		Expression( 0 );
		if ( !Take( ")" ) ) Fail( "Expected )" );
		int test = _code.Count;
		Emit( "ifzero" );
		Block();
		if ( Error != "" ) return;
		if ( loop ) Emit( "jump", start );
		int skip = _code.Count;
		bool alternative = !loop && ( _token == "else" || _token == "elseif" );
		if ( alternative ) Emit( "jump" );
		_args[test] = _code.Count;
		if ( alternative && Error == "" )
		{
			if ( Take( "elseif" ) ) Branch( false );
			else { Next(); Block(); }
			_args[skip] = _code.Count;
		}
		_depth--;
	}

	void VectorArgument( int length )
	{
		if ( !Take( "," ) || !Take( length == 2 ? "vec2" : "vec" ) || !Take( "(" ) ) { Fail( "Expected vector" ); return; }
		for ( int i = 0; i < length; i++ )
		{
			if ( i > 0 && !Take( "," ) ) Fail( "Expected comma" );
			Expression( 0 );
		}
		if ( !Take( ")" ) ) Fail( "Expected )" );
	}

	void GraphicsCommand()
	{
		if ( !Take( ":" ) ) { Fail( "Expected EGP method" ); return; }
		string op = _token;
		Next();
		if ( !Take( "(" ) ) { Fail( "Expected (" ); return; }
		if ( op != "egpClear" ) Expression( 0 );
		int count = 0;
		switch ( op )
		{
			case "egpClear": break;
			case "egpRemove": count = 1; break;
			case "egpSize": case "egpPos": VectorArgument( 2 ); count = 3; break;
			case "egpColor": VectorArgument( 3 ); count = 4; break;
			case "egpBox": case "egpBoxOutline": case "egpCircle": case "egpCircleOutline": case "egpLine":
				VectorArgument( 2 ); VectorArgument( 2 ); count = 5; break;
			default: Fail( "EGP method " + op ); return;
		}
		if ( !Take( ")" ) ) Fail( "Expected )" );
		Emit( op, count );
	}

	void Statements( bool inBlock )
	{
		while ( _token != "" && Error == "" )
		{
			if ( inBlock && _token == "}" ) return;
			if ( Take( ";" ) ) continue;
			if ( !inBlock && Take( "@" ) ) { Directive(); continue; }
			if ( Take( "if" ) ) { Branch( false ); continue; }
			if ( Take( "while" ) ) { Branch( true ); continue; }
			if ( Take( "EGP" ) ) { GraphicsCommand(); continue; }
			int slot = Slot( _token, true );
			if ( slot < 4 ) Fail( "Read-only input" );
			Next();
			string assign = _token;
			bool increment = assign == "++" || assign == "--";
			if ( !increment && assign != "=" && assign != "+=" && assign != "-=" && assign != "*=" && assign != "/=" )
				Fail( "Expected =" );
			if ( Error != "" ) return;
			Next();
			if ( assign != "=" ) Emit( "load", slot );
			if ( increment ) Emit( "n", 1f );
			else Expression( 0 );
			if ( assign != "=" ) Emit( assign.Substring( 0, 1 ), 2f );
			Emit( "store", slot );
			if ( _token != "" && _token != ";" && !(inBlock && _token == "}") ) Fail( "Expected new line" );
		}
	}

	public void Compile( string source )
	{
		if ( _source != null ) { Fail( "Program already compiled" ); return; }
		if ( source == null || source.Length > 2048 ) { Fail( "Source length" ); return; }
		_source = source;
		_names.Add( "A" ); _names.Add( "B" ); _names.Add( "C" ); _names.Add( "D" );
		_names.Add( "Out" ); _names.Add( "X" ); _names.Add( "Y" ); _names.Add( "Z" );
		Next();
		Statements( false );
		if ( _code.Count == 0 ) Fail( "Empty program" );
	}

	float Apply( string op, float a, float b, float c, float dt )
	{
		float rad = MathF.PI / 180f;
		switch ( op )
		{
			case "first": return _first ? 1f : 0f;
			case "tickInterval": return dt;
			case "neg": return -a;
			case "!": return a == 0f ? 1f : 0f;
			case "+": return a + b;
			case "-": return a - b;
			case "*": return a * b;
			case "/": return b == 0f ? 0f : a / b;
			case "%": case "mod": return b == 0f ? 0f : a % b;
			case "^": return MathF.Pow( a, b );
			case "==": return a == b ? 1f : 0f;
			case "!=": return a != b ? 1f : 0f;
			case ">": return a > b ? 1f : 0f;
			case "<": return a < b ? 1f : 0f;
			case ">=": return a >= b ? 1f : 0f;
			case "<=": return a <= b ? 1f : 0f;
			case "&": return a != 0f && b != 0f ? 1f : 0f;
			case "|": return a != 0f || b != 0f ? 1f : 0f;
			case "?": return a != 0f ? b : c;
			case "abs": return MathF.Abs( a );
			case "ceil": return MathF.Ceiling( a );
			case "floor": return MathF.Floor( a );
			case "round": return MathF.Round( a, MidpointRounding.AwayFromZero );
			case "sqrt": return MathF.Sqrt( a );
			case "log": return MathF.Log( a );
			case "exp": return MathF.Exp( a );
			case "sign": return a == 0f ? 0f : (a < 0f ? -1f : 1f);
			case "sin": return MathF.Sin( a * rad );
			case "cos": return MathF.Cos( a * rad );
			case "tan": return MathF.Tan( a * rad );
			case "sinr": return MathF.Sin( a );
			case "cosr": return MathF.Cos( a );
			case "tanr": return MathF.Tan( a );
			case "asin": return MathF.Asin( a ) / rad;
			case "acos": return MathF.Acos( a ) / rad;
			case "atan": return MathF.Atan( a ) / rad;
			case "atan2": return MathF.Atan2( a, b );
			case "min": return MathF.Min( a, b );
			case "max": return MathF.Max( a, b );
			case "clamp": return SWMath.Limit( a, b, c );
			case "lerp": return b + (c - b) * a;
		}
		return 0f;
	}

	public void Run( float a, float b, float c, float d, float dt )
	{
		if ( Error != "" ) return;
		for ( int i = 0; i < _names.Count; i++ ) { _last[i] = _slots[i]; _slots[i] = 0f; }
		foreach ( int id in _persist ) _slots[id] = _last[id];
		_slots[0] = a; _slots[1] = b; _slots[2] = c; _slots[3] = d;
		int top = 0;
		int budget = 1024;
		for ( int i = 0; i < _code.Count; i++ )
		{
			if ( --budget < 0 )
			{
				Error = "Instruction limit";
				for ( int j = 4; j < 8; j++ ) _slots[j] = 0f;
				return;
			}
			string op = _code[i];
			int arg = (int)_args[i];
			if ( op == "jump" ) i = arg - 1;
			else if ( op == "ifzero" ) { if ( _stack[--top] == 0f ) i = arg - 1; }
			else if ( op == "n" ) _stack[top++] = _args[i];
			else if ( op == "load" ) _stack[top++] = _slots[arg];
			else if ( op == "store" ) _slots[arg] = _stack[--top];
			else if ( op == "$" ) _stack[top++] = _slots[arg] - _last[arg];
			else if ( op == "~" ) _stack[top++] = _slots[arg] != _last[arg] ? 1f : 0f;
			else if ( op.StartsWith( "egp" ) )
			{
				top -= arg;
				if ( Screen != null ) Screen.Command( op, _stack, top );
			}
			else
			{
				top -= arg;
				float x = arg >= 1 ? _stack[top] : 0f;
				float y = arg >= 2 ? _stack[top + 1] : 0f;
				float z = arg >= 3 ? _stack[top + 2] : 0f;
				_stack[top++] = SWMath.Clean( Apply( op, x, y, z, dt ) );
			}
		}
		_first = false;
	}
}

[Icon( "code" ), Title( "Wire Numeric Expression" )]
public sealed class SWExpression : SWNumber
{
	[Property, ClientEditable, TextArea] public string Code { get; set; } = "Out = A + B";
	public SWGraphics EGP { get; set; }
	[Property, ClientEditable] public bool Clocked { get; set; }
	public float A { get; set; }
	public float B { get; set; }
	public float C { get; set; }
	public float D { get; set; }
	public SWOutput X { get; set; } = new SWOutput();
	public SWOutput Y { get; set; } = new SWOutput();
	public SWOutput Z { get; set; } = new SWOutput();
	public SWOutput Fault { get; set; } = new SWOutput();
	[Sync( SyncFlags.FromHost )] public string Problem { get; private set; } = "";
	public override string DeviceName => Problem == "" ? "Expression" : Problem;
	SWProgram _program;
	string _compiled;
	bool _trigger;

	public void Clk() { _trigger = true; }
	public void Restart() { _program = null; }

	public override float Evaluate( float dt )
	{
		if ( _program == null || Code != _compiled )
		{
			_compiled = Code;
			_program = new SWProgram();
			_program.Compile( Code );
		}
		if ( _trigger || !Clocked )
		{
			_program.Screen = EGP != null && EGP.Active && EGP.AcceptsWriteFrom( this ) ? EGP : null;
			_program.Run( A, B, C, D, dt );
			_program.Screen = null;
		}
		Problem = _program.Error;
		_trigger = false;
		return _program.Output( 0 );
	}

	protected override void Step( float dt )
	{
		base.Step( dt );
		Send( X, _program.Output( 1 ) );
		Send( Y, _program.Output( 2 ) );
		Send( Z, _program.Output( 3 ) );
		Send( Fault, Problem == "" ? 0f : 1f );
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( X, 0f ); Send( Y, 0f ); Send( Z, 0f ); Send( Fault, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "EGP", SWLink.Graphics ) ) EGP = p.Source as SWGraphics;
		if ( p.Number( "A" ) ) A = p.Value;
		if ( p.Number( "B" ) ) B = p.Value;
		if ( p.Number( "C" ) ) C = p.Value;
		if ( p.Number( "D" ) ) D = p.Value;
		p.Output( "X", X );
		p.Output( "Y", Y );
		p.Output( "Z", Z );
		p.Output( "Fault", Fault );
		if ( p.Pulse( "Clk" ) ) Clk();
		if ( p.Pulse( "Restart" ) ) Restart();
	}
}
