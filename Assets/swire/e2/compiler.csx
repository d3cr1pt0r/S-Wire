// Two passes: collect the port schema and callable signatures, then emit typed
// operations for code generation. No player string is passed to the engine script compiler.
public sealed class SW2Compiler
{
	// Prices are fixed when the addon loads. Hosts can adjust the allowance
	// independently of the generated program at the next step boundary.
	public const int PriceScale = 8;
	const int HostWork = 24;
	const int BufferWork = 5;
	public List<SW2Symbol> Fields = new List<SW2Symbol>();
	public Dictionary<string, SW2Function> Methods = new Dictionary<string, SW2Function>();
	public List<SW2Op> Code = new List<SW2Op>();
	// Loop test entry -> conditional branch. Keep structure for Breen without
	// changing the instructions or the cost of any control-flow edge.
	public Dictionary<int,int> Loops = new Dictionary<int,int>();
	public List<SW2Token> Tokens = new List<SW2Token>();
	public string Error = "";
	public int Offset;
	public int ErrorLine;
	public string Schema = "";
	public SW2Api Api;

	// An editor probe uses the prefix for scope and the suffix for declarations.
	// An invalid token marks the caret. If the scanner consumes it as part of
	// a comment or literal there should be no suggestions. Close unfinished
	// blocks for the declaration pass, then inspect the current method only.
	public List<SW2Symbol> Scope;
	public string Receiver = "";
	public bool InBody, FollowedByCall;
	public bool InspectPrefix( string prefix, string suffix = "" )
	{
		Api = SW2Api.Library();
		Scan(prefix+"@");
		if ( Error!="" || Tokens.Count==0 || Tokens[Tokens.Count-1].Text!="@" ) return false;
		Tokens.RemoveAt(Tokens.Count-1);
		int depth = 0;
		foreach ( var token in Tokens )
		{
			if ( token.Text=="{" ) depth++;
			if ( token.Text=="}" ) depth--;
			if ( depth<0 ) return false;
		}
		InBody = depth>0;
		if ( depth>24 ) return false;
		for ( int i=0; i<depth; i++ )
		{
			var close = new SW2Token();
			close.Text = "}";
			close.Start = prefix.Length;
			Tokens.Add(close);
		}
		int end = Tokens.Count-depth;
		while ( Word!="" && Error=="" ) Declaration();
		Scope = new List<SW2Symbol>();
		SW2Function current = null;
		if ( InBody && Error=="" )
			foreach ( var method in Methods.Values ) current = method;

		// Declarations are visible in both directions. Skip to the end of
		// this body, then read later declarations from this same draft.
		if ( suffix!="" && (current!=null || !InBody) )
		{
			var tail = DraftTokens(suffix);
			FollowedByCall = tail.Count>0 && tail[0].Text=="(";
			int level = depth;
			_pos = Tokens.Count;
			foreach ( var token in tail )
			{
				if ( level==0 ) Tokens.Add(token);
				else if ( token.Text=="{" ) level++;
				else if ( token.Text=="}" ) level--;
			}
			Error = "";
			while ( Word!="" && Error=="" ) Declaration();
		}
		if ( current!=null )
		{
			// Stop at the caret before Block pops the current scope.
			Error = "";
			Tokens[end].Text = "@";
			Body(current);
			// A parse failure before the caret may have captured locals
			// from a block that has already ended.
			if ( Error!="" && _pos<end ) Scope.Clear();
		}
		Tokens.RemoveRange(end,Tokens.Count-end);
		return true;
	}

	// Editor-only probes. Reuse the scanner and expression rules without
	// binding a draft or mutating the diagnostic or execution program.
	public static List<SW2Token> DraftTokens( string source )
	{
		var probe = new SW2Compiler();
		probe.Scan(source);
		return probe.Tokens;
	}

	public string InspectArgument( List<SW2Token> tokens, int first, int end )
	{
		if ( first>=end ) return "?";
		var probe = new SW2Compiler();
		probe.Api = Api;
		probe.Fields = Fields;
		probe.Methods = Methods;
		probe._locals = Scope;
		probe.Tokens = tokens;
		probe._pos = first;
		string kind = probe.Expr(0);
		return probe.Error=="" && probe._pos==end ? kind : "?";
	}
	public Sandbox.Script Executable;
	public float[] Numbers;

	// Host only. Check binding before retiring the previous working chip.
	public bool Bind()
	{
		if ( Error != "" || Code.Count == 0 ) return false;
		if ( Executable != null ) return true;
		try
		{
			// Keep numeric literals as data. A loop can load them directly
			// without walking through the compiler's operation objects.
			Numbers = new float[Code.Count];
			for ( int i=0; i<Code.Count; i++ )
				if ( Code[i].Literal!=null ) Numbers[i] = Code[i].Literal.N;
			var generator = new SW2Breen();
			var candidate = Game.Scripting.CreateScript( generator.Generate(this) );
			candidate.SetArgument("e",new SW2Runtime());
			if ( !candidate.Compile() )
			{
				Error = "Breen compilation failed: "+candidate.LastError;
				return false;
			}
			Executable = candidate;
			return true;
		}
		catch ( Exception ex )
		{
			Error = "Breen unavailable: "+SWText.Clip(ex.Message,200);
			return false;
		}
	}
	int _pos;
	int _depth;
	int _ports;
	SW2Function _method;
	List<SW2Symbol> _locals = new List<SW2Symbol>();
	List<SW2Op> _breaks;
	int _continue;
	string Word => _pos < Tokens.Count ? Tokens[_pos].Text : "";
	string Peek => _pos + 1 < Tokens.Count ? Tokens[_pos + 1].Text : "";
	int Line => _pos < Tokens.Count ? Tokens[_pos].Line : (Tokens.Count == 0 ? 1 : Tokens[Tokens.Count-1].Line);

	public static bool Letter( char c ) => c == '_' || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
	public static bool Digit( char c ) => c >= '0' && c <= '9';
	public static string Kind( string name )
	{
		switch ( name )
		{
			case "bool": case "float": case "double": case "int": case "number": return "n";
			case "string": return "s";
			case "Vector3": case "Vector": return "v";
			case "Vector2": return "2";
			case "Vector4": return "4";
			case "Angles": return "a";
			case "Quaternion": case "Rotation": return "q";
			case "Complex": return "c";
			case "Matrix": return "m";
			case "Entity": return "e";
			case "Wirelink": case "Memory": case "Graphics": return "w";
			case "Ranger": return "h";
			case "EgpObject": return "o";
			case "Array": return "r";
			case "Table": return "t";
			case "void": return "-";
		}
		return "";
	}
	public SW2Diagnostics Diagnostics;
	public bool Analyze( string source )
	{
		Diagnostics = new SW2Diagnostics(source);
		bool ok = Compile(source);
		Diagnostics.Finish();
		if ( Diagnostics.Errors==0 ) return ok;
		// Recovery clears Error temporarily. Never expose a runnable partial program.
		var first = Diagnostics.Items[0];
		Offset = first.Start;
		ErrorLine = first.Line;
		Error = "Line "+ErrorLine+"  "+first.Message;
		return false;
	}

	void Fail( string reason, int token = -1, int through = -1, string insert = null )
	{
		if ( Error != "" ) return;
		if ( Scope!=null ) Scope.AddRange(_locals);
		Offset = _pos < Tokens.Count ? Tokens[_pos].Start : Offset;
		ErrorLine = Line;
		Error = "Line " + Line + "  " + reason;
		if ( Diagnostics==null ) return;
		if ( token<0 ) token = _pos;
		int start = token<Tokens.Count ? Tokens[token].Start : Diagnostics.Source.Length;
		int end = start;
		if ( token<Tokens.Count )
		{
			var last = Tokens[Math.Clamp(through,token,Tokens.Count-1)];
			end = last.Start+last.Text.Length;
		}
		if ( insert!=null && token>0 )
		{
			var previous = Tokens[token-1];
			start = end = previous.Start+previous.Text.Length;
		}
		Diagnostics.Add(reason,start,end,false,insert);
	}
	bool Take( string t )
	{
		if ( Error != "" || Word != t ) return false;
		_pos++;
		return true;
	}
	void Need( string t )
	{
		if ( !Take( t ) ) Fail( "Expected " + t,-1,-1,t==";" ? t : null );
	}
	string Next()
	{
		string t = Word;
		if ( t == "" ) Fail( "Unexpected end" );
		else _pos++;
		return t;
	}
	string Name()
	{
		string n = Word;
		if ( n.Length == 0 || !Letter( n[0] ) || n.Length > 40 ) { Fail( "Expected identifier" ); return ""; }
		_pos++;
		return n;
	}
	void Scan( string source )
	{
		int line = 1;
		int i = 0;
		while ( i < source.Length && Error == "" )
		{
			int start = i;
			char c = source[i++];
			if ( c == '\n' ) { line++; continue; }
			if ( c == ' ' || c == '\t' || c == '\r' ) continue;
			if ( c == '/' && i < source.Length && source[i] == '/' )
			{
				while ( i < source.Length && source[i] != '\n' ) i++;
				continue;
			}
			var token = new SW2Token();
			token.Line = line;
			token.Start = start;
			token.Text = "";
			Tokens.Add( token );
			_pos = Tokens.Count - 1;
			if ( Tokens.Count > 4096 )
			{
				if ( Diagnostics!=null ) token.Text = source.Substring(start,1);
				Fail( "Token limit" );
				break;
			}
			if ( c == '/' && i < source.Length && source[i] == '*' )
			{
				i++;
				while ( i+1 < source.Length && !(source[i] == '*' && source[i+1] == '/') )
					if ( source[i++] == '\n' ) line++;
				if ( i+1 >= source.Length )
				{
					if ( Diagnostics!=null ) token.Text = source.Substring(start);
					Fail( "Unclosed comment" );
					break;
				}
				i += 2;
				Tokens.RemoveAt( _pos );
				continue;
			}
			if ( Letter( c ) )
			{
				while ( i < source.Length && (Letter( source[i] ) || Digit( source[i] )) ) i++;
			}
			else if ( Digit( c ) || (c == '.' && i < source.Length && Digit( source[i] )) )
			{
				while ( i < source.Length && (Digit( source[i] ) || source[i] == '.') ) i++;
				if ( i < source.Length && (source[i] == 'e' || source[i] == 'E') )
				{
					i++;
					if ( i < source.Length && (source[i] == '-' || source[i] == '+') ) i++;
					while ( i < source.Length && Digit( source[i] ) ) i++;
				}
				if ( i < source.Length && (source[i] == 'f' || source[i] == 'F') ) i++;
			}
			else if ( c == '"' )
			{
				while ( i < source.Length && source[i] != '"' && source[i] != '\n' )
				{
					if ( source[i] == '\\' ) i++;
					i++;
				}
				if ( i >= source.Length || source[i] != '"' )
				{
					if ( Diagnostics!=null ) token.Text = source.Substring(start,Math.Min(i,source.Length)-start);
					Fail( "Unclosed string" );
					if ( Diagnostics==null || Diagnostics.Errors>=SW2Diagnostics.Limit ) break;
					Error = "";
					continue;
				}
				i++;
				if ( i-start > 1026 )
				{
					token.Text = source.Substring(start,i-start);
					Fail( "String limit" );
					break;
				}
			}
			else if ( i < source.Length && ((source[i] == '=' && "=<>!+-*/%".Contains( c )) ||
				(source[i] == c && "+-&|<>".Contains( c ))) ) i++;
			token.Text = source.Substring( start, i - start );
		}
		_pos = 0;
	}
	SW2Value Literal()
	{
		string w = Next();
		if ( w.StartsWith( "\"" ) )
		{
			string s = w.Substring( 1, w.Length - 2 );
			return SW2Value.Text( s.Replace( "\\n", "\n" ).Replace( "\\t", "\t" ).Replace( "\\\"", "\"" ).Replace( "\\\\", "\\" ) );
		}
		if ( w == "true" ) return SW2Value.Number( 1 );
		if ( w == "false" ) return SW2Value.Number( 0 );
		if ( w == "null" ) return SW2Value.Entity( null );
		if ( w == "_PI" || w == "PI" ) return SW2Value.Number( MathF.PI );
		if ( w.EndsWith( "f" ) || w.EndsWith( "F" ) ) w = w.Substring( 0, w.Length-1 );
		float n;
		if ( !float.TryParse( w, out n ) || !float.IsFinite( n ) ) { Fail( "Expected literal",_pos-1 ); n = 0f; }
		return SW2Value.Number( n );
	}
	SW2Symbol Lookup( string name )
	{
		for ( int i = _locals.Count-1; i >= 0; i-- ) if ( _locals[i].Name == name ) return _locals[i];
		foreach ( var field in Fields ) if ( field.Name == name ) return field;
		return null;
	}
	int _bufferCells;
	int BufferSize( string type )
	{
		Need("=");
		Need("new");
		Need(type);
		Need("[");
		int size = 1;
		do
		{
			int n;
			if ( !int.TryParse(Next(),out n) || n<1 || n>262144/size )
			{
				Fail("Expected a positive constant buffer size up to 262144",_pos-1);
				return 0;
			}
			size *= n;
		} while ( Take("*") );
		Need("]");
		return size;
	}
	string BufferKind( string type )
	{
		Need("]");
		if ( type!="int" && type!="float" ) Fail("Only int[] and float[] are supported",_pos-3,_pos-1);
		return type=="int" ? "i" : "f";
	}

	void Declaration()
	{
		string mode = "Local";
		if ( Take( "[" ) )
		{
			mode = Name();
			if ( mode != "Input" && mode != "Output" && mode != "Local" && mode != "Persist" ) Fail( "Unknown attribute " + mode,_pos-1 );
			Need( "]" );
		}
		string type = Name();
		string kind = Kind( type );
		if ( kind == "" ) { Fail( "Unknown type " + type,_pos-1 ); return; }
		bool buffer = Take("[");
		if ( buffer )
		{
			kind = BufferKind(type);
			if ( mode=="Input" || mode=="Output" ) Fail("Buffers must be local to the chip",_pos-3,_pos-1);
		}
		int nameAt = _pos;
		string name = Name();
		if ( Lookup( name ) != null || Methods.ContainsKey( name ) || name == "Wirelink" || name == "Fault" || name == "Restart" || name == "Pause" ) Fail( "Duplicate or reserved name " + name,nameAt );
		if ( Error != "" ) return;
		if ( !buffer && Take( "(" ) )
		{
			if ( mode != "Local" || Methods.Count >= 64 ) { Fail( "Invalid method declaration",nameAt ); return; }
			var f = new SW2Function();
			f.Name = name;
			if ( Diagnostics!=null ) Diagnostics.MethodNames[f] = nameAt;
			f.Kind = kind;
			while ( Word != ")" && Error == "" )
			{
				string k = Kind( Name() );
				string arg = Name();
				if ( k == "" || k == "-" || f.Names.Count >= 12 || f.Names.Contains( arg ) || Lookup( arg ) != null ) Fail( "Invalid parameter " + arg,_pos-2,_pos-1 );
				f.Names.Add( arg );
				f.Args += k;
				if ( !Take( "," ) ) break;
			}
			Need( ")" );
			Need( "{" );
			f.Body = _pos;
			int level = 1;
			while ( level > 0 && Error == "" )
			{
				string t = Next();
				if ( t == "{" ) level++;
				if ( t == "}" ) level--;
			}
			Methods.Add( name, f );
			return;
		}
		if ( kind == "-" || Fields.Count >= 96 ) { Fail( "Field limit or invalid type",nameAt-1,nameAt ); return; }
		var field = new SW2Symbol();
		field.Kind = kind;
		field.Name = name;
		field.Mode = mode;
		if ( Diagnostics!=null ) Diagnostics.Declare(field,Tokens[nameAt]);
		field.Slot = Fields.Count;
		field.Initial = SW2Value.Zero( kind );
		if ( buffer )
		{
			field.Capacity = BufferSize(type);
			_bufferCells += field.Capacity;
			if ( _bufferCells>262144 ) Fail("Persistent buffer limit",nameAt,_pos-1);
			Fields.Add(field);
			Need(";");
			return;
		}
		if ( mode == "Input" || mode == "Output" )
		{
			if ( kind=="o" ) Fail("EGP objects are local handles",_pos-1);
			if ( ++_ports > 48 ) Fail( "48 port limit",_pos-1 );
			if ( type == "Graphics" && mode == "Output" ) Fail( "Use Wirelink for graphics outputs",_pos-1 );
			Schema += (mode == "Input" ? "I" : "O") + (type == "Graphics" ? "g" : kind) + name + " ";
		}
		if ( Take( "=" ) )
		{
			if ( mode == "Input" ) Fail( "Read-only input",_pos-1 );
			bool minus = Take( "-" );
			var v = Literal();
			if ( kind != v.Kind || (minus && kind != "n") ) Fail( "Initializer type",_pos-1 );
			if ( minus ) v.N = -v.N;
			field.Initial = v;
		}
		Fields.Add( field );
		Need( ";" );
	}
	SW2Op Emit( string op, int index = 0 )
	{
		var ins = new SW2Op();
		ins.Op = op;
		if ( op=="buffer" ) ins.FullPrice = HostWork;
		if ( op=="store" && index>=0 ) ins.FullPrice = 2;
		ins.Index = index;
		ins.Line = Line;
		if ( Code.Count >= 3072 ) Fail( "Program limit" );
		else Code.Add( ins );
		return ins;
	}
	string Push( SW2Value v )
	{
		Emit( "push" ).Literal = v;
		return v.Kind;
	}
	int Priority( string op )
	{
		switch ( op )
		{
			case "||": return 1;
			case "&&": return 2;
			case "|": return 3;
			case "^": return 4;
			case "&": return 5;
			case "==": case "!=": return 6;
			case "<": case ">": case "<=": case ">=": return 7;
			case "<<": case ">>": return 8;
			case "+": case "-": return 9;
			case "*": case "/": case "%": return 10;
		}
		return -1;
	}
	string Binary( string op, string left, string right, int at )
	{
		if ( left == "-" || right == "-" ) Fail( "Void operand",at );
		var operation = Emit( op );
		operation.Kind = BinaryKind( op, left, right, at );
		if ( left!="n" || right!="n" ) operation.FullPrice = HostWork;
		return operation.Kind;
	}
	string BinaryKind( string op, string left, string right, int at )
	{
		if ( op == "+" && (left == "s" || right == "s") ) return "s";
		if ( (op == "==" || op == "!=") && left == right ) return "n";
		if ( left == "n" && right == "n" ) return "n";
		if ( "+-*/".Contains( op ) && "v2a4qc".Contains( left ) && (left == right || right == "n") ) return left;
		if ( op == "*" && left == "n" && "v2a4qc".Contains( right ) ) return right;
		if ( left == "m" && op == "*" && (right == "v" || right == "m") ) return right;
		Fail( "Invalid operands for " + op,at );
		return "n";
	}
	string Call( string name, string args, bool property )
	{
		int at = _pos-1;
		if ( !property )
		{
			Need( "(" );
			while ( Word != ")" && Error == "" )
			{
				int argAt = _pos;
				args += Expr( 0 );
				if ( args.Contains( "-" ) ) Fail( "Void argument",argAt,_pos-1 );
				if ( args.Length > 12 ) Fail( "Argument limit",argAt,_pos-1 );
				if ( !Take( "," ) ) break;
			}
			Need( ")" );
		}
		if ( Error != "" ) return "n";
		if ( Methods.ContainsKey( name ) )
		{
			var f = Methods[name];
			if ( f.Args != args || name.StartsWith( "On" ) ) Fail( "Invalid call " + name,at );
			Emit( "call", args.Length ).Function = f;
			return f.Kind;
		}
		var native = Api.Resolve( name, args );
		if ( native == null )
		{
			Fail( "Unknown or invalid call " + name + "(" + args + ")",at );
			return "n";
		}
		var call = Emit( "api", args.Length );
		call.Native = native;
		if ( !native.DirectTrig ) call.FullPrice = HostWork;
		return native.Result;
	}
	string Atom()
	{
		int at = _pos;
		string w = Word;
		if ( Take( "(" ) )
		{
			if ( (Word == "int" || Word == "float") && Peek == ")" )
			{
				string cast = Next();
				Next();
				if ( Expr( 11 ) != "n" ) Fail( "Numeric cast required",at,at+2 );
				if ( cast == "int" ) Emit( "int" );
				return "n";
			}
			string k = Expr( 0 );
			Need( ")" );
			return k;
		}
		if ( Take( "-" ) || Take( "!" ) || Take( "+" ) || Take( "~" ) )
		{
			string k = Expr( 11 );
			if ( k != "n" && !(w == "-" && "v2a4qc".Contains( k )) ) Fail( "Invalid unary operator",at );
			if ( w != "+" )
			{
				var unary = Emit( w == "-" ? "neg" : w );
				unary.Kind = k;
				if ( k!="n" ) unary.FullPrice = HostWork;
			}
			return k;
		}
		if ( w == "" ) { Fail( "Expected expression" ); return "n"; }
		if ( !Letter( w[0] ) || w == "true" || w == "false" || w == "null" || w == "_PI" ) return Push( Literal() );
		bool create = Take( "new" );
		w = Name();
		if ( (w == "Math" || w == "MathF" || w == "Vector3" || w == "Vector2") && Take( "." ) )
		{
			string member = Name();
			if ( member == "PI" ) return Push( SW2Value.Number( MathF.PI ) );
			if ( member == "Zero" || member == "One" || member == "Up" || member == "Forward" || member == "Right" )
			{
				var v = member == "Up" ? Vector3.Up : (member == "Forward" ? Vector3.Forward : (member == "Right" ? Vector3.Right : (member == "One" ? Vector3.One : Vector3.Zero)));
				return Push( SW2Value.Vector( v, w == "Vector2" ? "2" : "v" ) );
			}
			if ( w == "Math" || w == "MathF" ) member = "math." + member;
			return Call( member, "", false );
		}
		if ( create || Word == "(" ) return Call( w, "", false );
		var sym = Lookup( w );
		if ( sym == null ) { Fail( "Unknown variable " + w,_pos-1 ); return "n"; }
		if ( Diagnostics!=null ) Diagnostics.Read(sym);
		Emit( "load", sym.Slot ).Kind = sym.Kind;
		return sym.Kind;
	}
	string Expr( int min )
	{
		if ( Error != "" ) return "n";
		if ( _depth >= 24 ) { Fail( "Expression nesting limit" ); return "n"; }
		_depth++;
		string k = Atom();
		while ( Error == "" )
		{
			if ( Take( "." ) )
			{
				if ( Scope!=null && Word=="@" ) Receiver = k;
				string member = Name();
				k = Call( member, k, Word != "(" );
				continue;
			}
			if ( Take( "[" ) )
			{
				int indexAt = _pos;
				string index = Expr( 0 );
				Need( "]" );
				if ( !"rtswif".Contains(k) ) Fail( "Not indexable",indexAt-1,_pos-1 );
				if ( index != "n" && !(k == "t" && index == "s") ) Fail( "Invalid index",indexAt,_pos-2 );
				var read = Emit( "read" );
				read.FullPrice = k=="i" || k=="f" ? BufferWork : HostWork;
				k = k == "s" ? "s" : "n";
				read.Kind = k;
				continue;
			}
			int p = Priority( Word );
			if ( p < min ) break;
			int opAt = _pos;
			string op = Next();
			if ( op == "&&" || op == "||" )
			{
				var branch = Emit( op );
				if ( k != "n" || Expr( p+1 ) != "n" ) Fail( "Expected condition",opAt );
				Emit( "bool" );
				branch.Index = Code.Count;
			}
			else k = Binary( op, k, Expr( p+1 ), opAt );
		}
		if ( min == 0 && Take( "?" ) )
		{
			if ( k != "n" ) Fail( "Expected condition",_pos-1 );
			var test = Emit( "if" );
			k = Expr( 0 );
			Need( ":" );
			test.Kind = k;
			test.ElseJump = Code.Count;
			var skip = Emit( "jmp" );
			test.Index = Code.Count;
			int other = _pos;
			if ( Expr( 0 ) != k ) Fail( "Different result types",other,_pos-1 );
			skip.Index = Code.Count;
		}
		_depth--;
		return k;
	}

	SW2Symbol Local( string name, string kind, int at )
	{
		var s = new SW2Symbol();
		s.Name = name;
		s.Kind = kind;
		if ( Lookup( name ) != null || _method.Size >= 96 || kind == "-" ) Fail( "Invalid or duplicate local " + name,at );
		if ( Diagnostics!=null && Error=="" ) Diagnostics.Declare(s,Tokens[at]);
		s.Slot = -1 - _method.Size++;
		_method.Locals += kind;
		_locals.Add( s );
		return s;
	}
	void Simple()
	{
		if ( Lookup(Word)==null && (Kind( Word ) != "" || Word == "var") && Peek != "." && Peek != "(" )
		{
			string type = Next();
			string kind = Kind(type);
			if ( Take("[") )
			{
				kind = BufferKind(type);
				int bufferAt = _pos;
				string buffer = Name();
				int size = BufferSize(type);
				if ( size>65536 ) Fail("Temporary buffer limit",bufferAt,_pos-1);
				Emit("buffer",size).Literal = SW2Value.Zero(kind);
				Emit("store",Local(buffer,kind,bufferAt).Slot);
				return;
			}
			int nameAt = _pos;
			string name = Name();
			if ( Take( "=" ) )
			{
				string init = Expr( 0 );
				if ( kind == "" ) kind = init;
				if ( kind != init ) Fail( "Wrong value for " + name,nameAt+2,_pos-1 );
			}
			else
			{
				if ( kind == "" ) Fail( "Expected initializer" );
				var zero = Emit( "zero" );
				zero.Literal = SW2Value.Zero( kind );
				if ( kind!="n" ) zero.FullPrice = HostWork;
			}
			Emit( "store", Local( name, kind, nameAt ).Slot );
			return;
		}
		var sym = Lookup( Word );
		if ( sym == null || Peek == "." || Peek == "(" )
		{
			if ( Expr( 0 ) != "-" ) Emit( "pop" );
			return;
		}
		Next();
		if ( sym.Mode == "Input" && !(sym.Kind == "w" && Word == "[") ) { Fail( "Read-only input " + sym.Name,_pos-1 ); return; }
		if ( Take( "[" ) )
		{
			if ( Diagnostics!=null ) Diagnostics.Read(sym);
			Emit( "load", sym.Slot ).Kind = sym.Kind;
			int indexAt = _pos;
			string index = Expr( 0 );
			if ( (index != "n" && !(index == "s" && sym.Kind == "t")) || !"rtwif".Contains( sym.Kind ) ) Fail( "Invalid index",indexAt,_pos-1 );
			Need( "]" );
			Need( "=" );
			int valueAt = _pos;
			if ( Expr( 0 ) != "n" ) Fail( "Expected number",valueAt,_pos-1 );
			Emit( "write" ).FullPrice = sym.Kind=="i" || sym.Kind=="f" ? BufferWork : HostWork;
			return;
		}
		if ( sym.Kind=="i" || sym.Kind=="f" ) { Fail("Fixed buffer cannot be replaced",_pos-1); return; }
		int opAt = _pos;
		string op = Next();
		string result = "";
		if ( op == "=" ) result = Expr( 0 );
		else if ( op == "++" || op == "--" || op == "+=" || op == "-=" || op == "*=" || op == "/=" || op == "%=" )
		{
			Emit( "load", sym.Slot ).Kind = sym.Kind;
			if ( Diagnostics!=null ) Diagnostics.Read(sym);
			string rhs = op == "++" || op == "--" ? Push( SW2Value.Number( 1 ) ) : Expr( 0 );
			result = Binary( op.Substring( 0, 1 ), sym.Kind, rhs, opAt );
		}
		else Fail( "Expected assignment",opAt );
		if ( result != sym.Kind ) Fail( "Wrong value for " + sym.Name,opAt+1,_pos-1 );
		Emit( "store", sym.Slot );
	}
	void Loop( bool counting )
	{
		Need( "(" );
		if ( counting )
		{
			if ( Word != ";" ) Simple();
			Need( ";" );
		}
		int test = Code.Count;
		int condition = _pos;
		if ( counting && Word == ";" ) Push( SW2Value.Number( 1 ) );
		else if ( Expr( 0 ) != "n" ) Fail( "Expected loop condition",condition,_pos-1 );
		Loops[test] = Code.Count;
		var stop = Emit( "if" );
		int increment = test;
		if ( counting )
		{
			Need( ";" );
			var toBody = Emit( "jmp" );
			increment = Code.Count;
			if ( Word != ")" )
			{
				if ( Kind(Word) != "" || Word == "var" ) Fail("No declaration in loop increment");
				else Simple();
			}
			Emit( "jmp", test );
			toBody.Index = Code.Count;
		}
		Need( ")" );
		var outer = _breaks;
		int next = _continue;
		_breaks = new List<SW2Op>();
		_continue = increment;
		Statement();
		Emit( "jmp", increment );
		stop.Index = Code.Count;
		foreach ( var b in _breaks ) b.Index = Code.Count;
		_breaks = outer;
		_continue = next;
	}
	// Resume only at a complete sibling. Never treat a for-header semicolon
	// as a boundary or consume an enclosing block's closing brace.
	void Recover( int start, bool declaration )
	{
		if ( Diagnostics==null || Error=="" || Diagnostics.Errors>=SW2Diagnostics.Limit ) return;
		// A missing terminator before the next line need not swallow it.
		var issue = Diagnostics.Items[Diagnostics.Errors-1];
		if ( issue.Replacement==";" && _pos>start && _pos<Tokens.Count &&
			Tokens[_pos].Line>Tokens[_pos-1].Line && Tokens[start].Text!="for" )
		{
			Error = "";
			return;
		}
		int braces = 0, parens = 0;
		for ( int i=start; i<Tokens.Count; i++ )
		{
			string word = Tokens[i].Text;
			if ( word=="{" ) braces++;
			if ( word=="}" )
			{
				if ( braces==0 && declaration ) return;
				braces--;
			}
			if ( word=="(" ) parens++;
			if ( word==")" ) parens--;
			if ( braces>0 ) continue;
			if ( word=="}" || (parens==0 && word==";") )
			{
				int next = braces<0 ? i : i+1;
				if ( next<=start ) return;
				_pos = next;
				Error = "";
				return;
			}
		}
	}

	// Track fallthrough separately from the language's existing return check.
	bool _stops;
	bool Block()
	{
		bool returns = false, stopped = false, reported = false;
		while ( Word != "}" && Error == "" )
		{
			int before = _pos;
			if ( Statement() ) returns = true;
			if ( _pos == before ) Fail( "Expected statement" );
			if ( Diagnostics!=null )
			{
				if ( Error!="" ) Recover(before,false);
				else if ( stopped && !reported && Tokens[before].Text!=";" )
				{
					var last = Tokens[_pos-1];
					Diagnostics.Add("Unreachable code",Tokens[before].Start,last.Start+last.Text.Length,true,"");
					reported = true;
				}
				stopped = stopped || _stops;
			}
		}
		_stops = stopped;
		Need( "}" );
		return returns;
	}
	bool Statement()
	{
		if ( Error != "" ) return false;
		if ( _depth >= 24 ) { Fail( "Statement nesting limit" ); return false; }
		_depth++;
		int count = _locals.Count;
		bool returns = false, stops = false;
		if ( Take( "{" ) ) { returns = Block(); stops = _stops; }
		else if ( Take( "if" ) )
		{
			Need( "(" );
			int condition = _pos;
			if ( Expr( 0 ) != "n" ) Fail( "Expected condition",condition,_pos-1 );
			Need( ")" );
			var test = Emit( "if" );
			bool yes = Statement();
			bool yesStops = _stops;
			while ( _locals.Count > count ) _locals.RemoveAt( _locals.Count-1 );
			if ( Take( "else" ) )
			{
				test.ElseJump = Code.Count;
				var skip = Emit( "jmp" );
				test.Index = Code.Count;
				returns = Statement() && yes;
				stops = yesStops && _stops;
				skip.Index = Code.Count;
			}
			else test.Index = Code.Count;
		}
		else if ( Take( "while" ) ) Loop( false );
		else if ( Take( "for" ) ) Loop( true );
		else if ( Take( "return" ) )
		{
			int at = _pos;
			string result = Word == ";" ? "-" : Expr( 0 );
			if ( result != _method.Kind ) Fail( "Wrong return type",at==_pos ? at-1 : at,_pos-1 );
			Need( ";" );
			Emit( "ret" );
			returns = true;
		}
		else if ( Word == "break" || Word == "continue" )
		{
			stops = true;
			if ( _breaks == null ) Fail( "Outside loop" );
			else if ( Next() == "break" ) _breaks.Add( Emit( "jmp" ) );
			else Emit( "jmp", _continue );
			Need( ";" );
		}
		else
		{
			if ( Word != ";" ) Simple();
			Need( ";" );
			count = _locals.Count;
		}
		while ( _locals.Count > count ) _locals.RemoveAt( _locals.Count-1 );
		_depth--;
		_stops = stops || returns;
		return returns;
	}
	void Body( SW2Function f )
	{
		_method = f;
		_pos = f.Body;
		int at = Diagnostics==null ? -1 : Diagnostics.MethodNames[f];
		int errorsBefore = Diagnostics==null ? 0 : Diagnostics.Errors;
		_locals.Clear();
		if ( f.Name.StartsWith( "On" ) )
		{
			if ( !Api.Events.ContainsKey(f.Name) ) Fail( "Unknown event " + f.Name,at );
			else if ( f.Kind != "-" || (f.Args != "" && f.Args != Api.Events[f.Name].Args) )
				Fail( "Invalid event signature " + f.Name,at,f.Body-2 );
		}
		// Parameters are type/name pairs separated by commas.
		for ( int i = 0; i < f.Names.Count; i++ )
			Local( f.Names[i], f.Args.Substring( i, 1 ), at+3+i*3 );
		f.Entry = Code.Count;
		bool returns = Block();
		if ( f.Kind != "-" && !returns && (Diagnostics==null || Diagnostics.Errors==errorsBefore) ) Fail( "Missing return in " + f.Name,at );
		Emit( "ret" );
		f.End = Code.Count;
	}
	public bool Compile( string source )
	{
		if ( source == null || source.Length > 16384 || Tokens.Count > 0 ) { Fail( "Invalid source or over 16384 characters" ); return false; }
		Offset = source.Length;
		Api = SW2Api.Library();
		Scan( source );
		if ( Diagnostics!=null && Diagnostics.Errors>0 ) return false;
		while ( Word != "" && Error == "" )
		{
			int before = _pos;
			Declaration();
			if ( Error!="" ) Recover(before,true);
		}
		if ( Diagnostics!=null && Diagnostics.Errors>0 ) return false;
		bool eventFound = false;
		foreach ( var name in Methods.Keys )
		{
			if ( Error != "" ) break;
			if ( name.StartsWith( "On" ) ) eventFound = true;
			Body( Methods[name] );
			// Method bodies have independent entry points from the declaration pass.
			if ( Diagnostics!=null && Diagnostics.Errors<SW2Diagnostics.Limit ) Error = "";
		}
		if ( Diagnostics!=null && Diagnostics.Errors>0 ) return false;
		if ( !eventFound ) Fail( "Declare void OnTick() or another event" );
		return Error == "";
	}
}
