// Compile the validated operations directly into a single Breen script.
// Only template text, allowlisted operators and compiler indices enter it.
// The expression stack exists during generation only. Every operand refers
// to the Breen local that captured its value at the point of evaluation.
public sealed class SW2Breen
{
	const int CachedNumbers = 16;
	SW2Compiler _program;
	List<SW2Op> _code;
	int[] _start;
	string[] _numbers;
	int[] _end;
	List<string> _lines = new List<string>();
	List<int> _stack = new List<int>();
	SW2Function _method;
	string _halt;
	bool _event;

	// Preserve the original block charges, including jumps that disappear
	// when reconstructing structured control flow. Host calls end a block.
	void Blocks()
	{
		var starts = new bool[_code.Count+1];
		foreach ( var method in _program.Methods.Values ) starts[method.Entry] = true;
		for ( int i=0; i<_code.Count; i++ )
		{
			var op = _code[i];
			switch ( op.Op )
			{
				case "if": case "jmp": case "||": case "&&":
					starts[op.Index] = true;
					starts[i+1] = true;
					break;
				case "buffer": case "call": case "ret": case "api": case "read": case "write":
					starts[i+1] = true;
					break;
			}
		}
		_start = new int[_code.Count];
		_end = new int[_code.Count];
		for ( int first=0; first<_code.Count; )
		{
			int end = first+1;
			while ( end<_code.Count && !starts[end] && end-first<32 ) end++;
			_end[first] = end;
			for ( int i=first; i<end; i++ ) _start[i] = first;
			first = end;
		}
	}

	public string Generate( SW2Compiler program )
	{
		_program = program;
		_code = program.Code;
		Blocks();
		_lines.Add("int spent=e.Spent; int budget=e.Budget; bool halted=false; float[] numbers=e.Program.Numbers;");
		_lines.Add("int discounted=0;");
		Constants();
		foreach ( var method in program.Methods.Values ) Method(method);
		foreach ( var method in program.Methods.Values )
		{
			if ( !method.Name.StartsWith("On") ) continue;
			string args = "0,"+method.Size+",0";
			for ( int i=0; i<method.Args.Length; i++ )
				args += ",e.EventArgs["+i+"]"+(method.Args[i]=='n' ? ".N" : "");
			_lines.Add("if(e.Pc=="+method.Entry+"){ f"+method.Entry+"("+args+"); return true; }");
		}
		_lines.Add("return false;");
		return string.Join("\n",_lines);
	}

	void Constants()
	{
		// Cache a small set of constants outside loops. Capturing hundreds
		// of separate locals in multiple functions is expensive in Breen.
		_numbers = new string[_code.Count];
		var cached = new Dictionary<float,string>();
		for ( int i=0; i<_code.Count; i++ )
		{
			if ( _code[i].Op!="push" || Kind(i)!="n" ) continue;
			float number = _code[i].Literal.N;
			string name;
			if ( !cached.TryGetValue(number,out name) )
			{
				name = "numbers["+i+"]";
				if ( cached.Count<CachedNumbers )
				{
					_lines.Add("float v"+i+"="+name+";");
					name = "v"+i;
					cached.Add(number,name);
				}
			}
			_numbers[i] = name;
		}
	}

	string TypeName( string kind ) => kind=="n" ? "float" : (kind=="-" ? "void" : "SW2Value");
	string Default( string kind ) => kind=="n" ? "0f" : "null";

	void Method( SW2Function method )
	{
		_method = method;
		_event = method.Name.StartsWith("On");
		_halt = method.Kind=="-" ? "return;" : "return "+Default(method.Kind)+";";
		string args = "int depth,int used,int live";
		for ( int i=0; i<method.Args.Length; i++ )
			args += ","+TypeName(method.Args.Substring(i,1))+" l"+(i+1);
		_lines.Add(TypeName(method.Kind)+" f"+method.Entry+"("+args+"){");
		for ( int i=method.Args.Length; i<method.Size; i++ )
		{
			string kind = method.Locals.Substring(i,1);
			_lines.Add(TypeName(kind)+" l"+(i+1)+"="+Default(kind)+";");
		}
		Range(method.Entry,method.End);
		if ( _stack.Count!=0 ) throw new Exception("Unbalanced Breen expression");
		_lines.Add("}");
	}

	// Keep the virtual value limit across calls. Arguments leave the
	// caller's operand stack before the callee starts.
	void Charge( int at )
	{
		if ( _end[at]==0 ) return;
		int cost = _end[at]-at;
		// First price each IR instruction at one. Only the executed blocks
		// contribute. Host work can restore nearby discounts up to the number
		// actually granted, so old in-budget paths still fit. No time sampling.
		int weight = 0;
		for ( int i=at; i<_end[at]; i++ ) weight += _code[i].FullPrice;
		_lines.Add("discounted+="+cost+";");
		if ( weight>0 )
		{
			string paid = "paid"+at;
			_lines.Add("int "+paid+"=Math.Min(discounted,"+weight+");discounted-="+paid+";spent+="+paid+"*"+(SW2Compiler.PriceScale-1)+";");
		}
		int limit = SW2Runtime.StackLimit-cost-_stack.Count;
		string check = _event && limit>=0 ? "" : "||live>"+limit;
		_lines.Add("spent+="+cost+";if(spent>budget"+check+"){e.BlockLimit("+at+",spent);halted=true;"+_halt+"}");
	}

	string Kind( int at )
	{
		var op = _code[at];
		if ( op.Op=="write" ) return "-";
		if ( op.Literal!=null ) return op.Literal.Kind;
		if ( op.Native!=null ) return op.Native.Result;
		if ( op.Function!=null ) return op.Function.Kind;
		return op.Kind ?? "n";
	}
	string Value( int at )
	{
		var op = _code[at];
		if ( op.Op=="load" && op.Index<0 ) return "l"+(-op.Index);
		if ( _numbers[at]!=null ) return _numbers[at];
		if ( op.Op=="zero" && Kind(at)=="n" ) return "0f";
		return "v"+at;
	}
	string Box( int at ) => Kind(at)=="n" ? "SW2Value.Number("+Value(at)+")" : Value(at);
	int Pop()
	{
		int last = _stack.Count-1;
		int at = _stack[last];
		_stack.RemoveAt(last);
		return at;
	}
	void Result( int at, string expression, bool clean = false )
	{
		if ( Kind(at)=="-" ) { _lines.Add(expression+";"); return; }
		string v = "v"+at;
		_lines.Add(TypeName(Kind(at))+" "+v+"="+expression+";");
		if ( clean ) _lines.Add("if(!float.IsFinite("+v+"))"+v+"=0f;");
		_stack.Add(at);
	}
	void HostCall( int at, string expression )
	{
		// Native arguments have all been evaluated before touching the
		// shared argument array. Never continue after exit, reset or a fault.
		string read = Kind(at)=="n" ? ".N" : "";
		Result(at,expression+read);
		_lines.Add("spent=e.Spent;if(!e.Running()){halted=true;"+_halt+"}");
	}

	void Call( int at, SW2Op op )
	{
		var f = op.Function;
		int first = _stack.Count-op.Index;
		string args = "depth+1,used+"+f.Size+",live+"+first;
		for ( int i=first; i<_stack.Count; i++ ) args += ","+Value(_stack[i]);
		_stack.RemoveRange(first,op.Index);
		_lines.Add("if(depth>="+SW2Runtime.CallLimit+"||used>"+(SW2Runtime.LocalLimit-f.Size)+
			"){e.Position("+_start[at]+","+(at+1)+",spent);e.Fail(\"Call depth limit\");halted=true;"+_halt+"}");
		Result(at,"f"+f.Entry+"("+args+")");
		_lines.Add("if(halted)"+_halt);
	}

	void Api( int at, SW2Op op )
	{
		var sig = op.Native;
		string key = sig.Name.ToLower();
		if ( sig.DirectTrig )
		{
			_lines.Add("spent+="+sig.Cost+";if(spent>budget){e.Position("+at+","+(at+1)+",spent);e.Fail(\"Instruction limit\");halted=true;"+_halt+"}");
			string fn = key.Contains("sin") ? "Sin" : "Cos";
			string scale = key=="sin" || key=="cos" ? "*(MathF.PI/180f)" : "";
			Result(at,"MathF."+fn+"("+Value(Pop())+scale+")");
			return;
		}
		int first = _stack.Count-op.Index;
		for ( int i=0; i<op.Index; i++ ) _lines.Add("e.Args["+i+"]="+Box(_stack[first+i])+";");
		_stack.RemoveRange(first,op.Index);
		HostCall(at,"e.Native("+at+",spent)");
	}

	// Only fixed numeric buffers. Keep invalid indices on the original
	// fault path. Share packed edit tracking and signed reads with the host.
	bool FixedIndex( int at, bool write )
	{
		string kind = Kind(_stack[_stack.Count-(write ? 3 : 2)]);
		if ( kind!="i" && kind!="f" ) return false;
		string value = write ? Value(Pop()) : "";
		string index = Value(Pop());
		string obj = Value(Pop());
		string data = "buf"+at;
		string i = "idx"+at;
		_lines.Add("int "+i+"=(int)"+index+";var "+data+"="+obj+(kind=="i" ? ".Integers;" : ".Numbers;"));
		if ( !write ) _lines.Add("float v"+at+"=0f;");
		_lines.Add("if("+i+"<0||"+i+">="+data+".Length){");
		string call = "e.Index("+at+",spent,"+obj+",SW2Value.Number("+index+"),";
		if ( write ) _lines.Add(call+"SW2Value.Number("+value+"));");
		else _lines.Add("v"+at+"="+call+"null).N;");
		_lines.Add("spent=e.Spent;if(!e.Running()){halted=true;"+_halt+"}}else{");
		if ( write )
		{
			if ( kind=="i" ) _lines.Add("if("+obj+".Packed)"+obj+".MarkEdited("+i+");");
			_lines.Add(data+"["+i+"]="+(kind=="i" ? "(int)" : "")+value+";");
		}
		else
		{
			string get = data+"["+i+"]";
			if ( kind=="i" ) get=obj+".Packed?"+obj+".IntegerAt("+i+"):"+get;
			_lines.Add("v"+at+"="+get+";");
			_stack.Add(at);
		}
		_lines.Add("}");
		return true;
	}

	void Instruction( int at, SW2Op op )
	{
		int slot = op.Index;
		switch ( op.Op )
		{
			case "push":
				if ( Kind(at)=="n" ) _stack.Add(at);
				else Result(at,"e.Program.Code["+at+"].Literal");
				break;
			case "zero":
				if ( Kind(at)=="n" ) _stack.Add(at);
				else Result(at,"SW2Value.Zero(e.Program.Code["+at+"].Literal.Kind)");
				break;
			case "buffer":
				HostCall(at,"e.Allocate("+_start[at]+","+at+",spent)");
				break;
			case "load":
				if ( slot<0 ) _stack.Add(at);
				else Result(at,"e.Fields["+slot+"]"+(Kind(at)=="n"?".N":""));
				break;
			case "store":
				int source = Pop();
				if ( slot<0 ) _lines.Add("l"+(-slot)+"="+Value(source)+";");
				else _lines.Add("e.Fields["+slot+"]="+Box(source)+";");
				break;
			case "pop": Pop(); break;
			case "api": Api(at,op); break;
			case "call": Call(at,op); break;
			case "read": case "write":
				if ( FixedIndex(at,op.Op=="write") ) break;
				string write = op.Op=="write" ? Box(Pop()) : "null";
				string index = Box(Pop());
				HostCall(at,"e.Index("+at+",spent,"+Value(Pop())+","+index+","+write+")");
				break;
			case "ret":
				if ( _event ) _lines.Add("e.Position("+_start[at]+",-1,spent);");
				// The parser also appends an unreachable return to value functions.
				if ( _method.Kind!="-" && at!=_method.End-1 ) _lines.Add("return "+Value(Pop())+";");
				else _lines.Add(_halt);
				break;
			case "jmp":
				// All structural jumps are consumed by Range and Loop.
				_lines.Add(slot>at ? "break;" : "continue;");
				break;
			case "neg": case "!": case "~": case "int":
				string x = Value(Pop());
				if ( Kind(at)!="n" ) Result(at,"SW2Math.Binary(\"*\",SW2Value.Number(-1f),"+x+")");
				else if ( op.Op=="neg" ) Result(at,"-"+x);
				else if ( op.Op=="!" ) Result(at,x+"==0f?1f:0f");
				else Result(at,(op.Op=="~" ? "~(int)" : "(int)")+x);
				break;
			case "+": case "-": case "*": case "/": case "%":
			case "==": case "!=": case "<": case ">": case "<=": case ">=":
			case "&": case "|": case "^": case "<<": case ">>":
				int right = Pop();
				int left = Pop();
				string a = Value(left);
				string b = Value(right);
				if ( Kind(left)!="n" || Kind(right)!="n" )
					Result(at,"SW2Math.Binary(\""+op.Op+"\","+Box(left)+","+Box(right)+")"+(Kind(at)=="n"?".N":""));
				else if ( "+-*/%".Contains(op.Op) ) Result(at,a+op.Op+b,true);
				else if ( "&|^".Contains(op.Op) || op.Op=="<<" || op.Op==">>" )
					Result(at,"(int)"+a+op.Op+"(int)"+b);
				else Result(at,a+op.Op+b+"?1f:0f");
				break;
			default: throw new Exception("Unknown Breen operation");
		}
	}

	void Range( int start, int end, bool test = false )
	{
		for ( int at=start; at<end; at++ )
		{
			int stop;
			if ( !(test && at==start) && _program.Loops.TryGetValue(at,out stop) )
			{
				Loop(at,stop);
				at = _code[stop].Index-1;
				continue;
			}
			Charge(at);
			var op = _code[at];
			if ( op.Op=="||" || op.Op=="&&" )
			{
				bool either = op.Op=="||";
				string v = "v"+at;
				_lines.Add("float "+v+"="+(either ? "1f;" : "0f;"));
				_lines.Add("if("+Value(Pop())+(either ? "==0f){" : "!=0f){"));
				Range(at+1,op.Index-1);
				Charge(op.Index-1);
				_lines.Add(v+"="+Value(Pop())+"!=0f?1f:0f;}");
				_stack.Add(at);
				at = op.Index-1;
				continue;
			}
			if ( op.Op!="if" )
			{
				Instruction(at,op);
				continue;
			}
			// A conditional expression preserves the surrounding operands.
			// Its two arms assign the same typed result, including references.
			bool result = op.Kind!=null && op.Kind!="-";
			string target = "v"+at;
			if ( result ) _lines.Add(TypeName(op.Kind)+" "+target+"="+Default(op.Kind)+";");
			_lines.Add("if("+Value(Pop())+"!=0f){");
			int skip = op.ElseJump;
			Range(at+1,skip<0 ? op.Index : skip);
			if ( skip>=0 )
			{
				Charge(skip);
				if ( result ) _lines.Add(target+"="+Value(Pop())+";");
				_lines.Add("}else{");
				Range(op.Index,_code[skip].Index);
				if ( result ) _lines.Add(target+"="+Value(Pop())+";");
			}
			_lines.Add("}");
			if ( result ) _stack.Add(at);
			at = (skip<0 ? op.Index : _code[skip].Index)-1;
		}
	}

	void Loop( int test, int stop )
	{
		int exit = _code[stop].Index;
		int increment = _code[exit-1].Index;
		bool counting = increment!=test;
		int body = counting ? _code[stop+1].Index : stop+1;
		// Put the increment at the top after the first iteration. Continue
		// runs it too, without paying for the skipped jump at the body end.
		string first = "first"+test;
		if ( counting ) _lines.Add("bool "+first+"=true;");
		_lines.Add("while(true){");
		if ( counting )
		{
			_lines.Add("if(!"+first+"){");
			Range(increment,body-1);
			Charge(body-1);
			_lines.Add("}"+first+"=false;");
		}
		Range(test,stop,true);
		Charge(stop);
		_lines.Add("if("+Value(Pop())+"==0f)break;");
		if ( counting ) Charge(stop+1);
		Range(body,exit-1);
		Charge(exit-1);
		_lines.Add("}");
	}
}
