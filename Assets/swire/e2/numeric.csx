// Specialize an entire event, or discard the draft before binding. Only
// validated instruction indices, slot numbers and allowlisted operators enter
// the source. Event arguments and user function frames stay on the stack path.
public sealed class SW2Numeric
{
	SW2Compiler _program;
	List<SW2Op> _code;
	int[] _ends;
	List<string> _constants = new List<string>();
	List<string> _body = new List<string>();
	// Each virtual stack entry names its producing instruction. Values are
	// captured at evaluation time, including fields a later API can change.
	List<int> _stack = new List<int>();

	public bool Generate( SW2Compiler program, SW2Function method, int[] ends, List<string> lines )
	{
		_program = program;
		_code = program.Code;
		_ends = ends;
		if ( !Range(method.Entry,method.End) || _stack.Count!=0 ) return false;
		lines.Add("if(e.Pc=="+method.Entry+"){");
		for ( int i=1; i<=method.Size; i++ ) lines.Add("float l"+i+"=0f;");
		lines.AddRange(_constants);
		lines.AddRange(_body);
		lines.Add("}");
		return true;
	}

	string Kind( int at )
	{
		var op = _code[at];
		if ( op.Op=="push" ) return op.Literal.Kind;
		if ( op.Op=="load" && op.Index>=0 ) return _program.Fields[op.Index].Kind;
		// Non-numeric locals and results cause the entire event to fall back.
		return "n";
	}
	string Value( int at )
	{
		var op = _code[at];
		if ( op.Op=="load" && op.Index<0 ) return "l"+(-op.Index);
		if ( op.Op=="zero" ) return "0f";
		return "v"+at;
	}
	int Pop()
	{
		int last = _stack.Count-1;
		int at = _stack[last];
		_stack.RemoveAt(last);
		return at;
	}
	void Number( int at, string expression, bool clean = false )
	{
		string v = "v"+at;
		_body.Add("float "+v+"="+expression+";");
		// SW2Value.Number normalizes every intermediate, including overflow.
		if ( clean ) _body.Add("if(!float.IsFinite("+v+"))"+v+"=0f;");
		_stack.Add(at);
	}
	bool Charge( int at )
	{
		int end = _ends[at];
		if ( end==0 ) return true;
		// Preserve Block's conservative stack check even for virtual values.
		if ( _stack.Count+end-at>SW2Runtime.StackLimit ) return false;
		_body.Add("if(!e.Block("+at+","+end+"))return false;");
		return true;
	}

	bool Api( int at, SW2Op op )
	{
		var sig = op.Native;
		if ( sig.Result!="n" && sig.Result!="-" ) return false;
		string key = sig.Name.ToLower();
		if ( sig.Group=="Math" && sig.Args=="n" &&
			(key=="sin" || key=="cos" || key=="sinr" || key=="cosr" || key=="math.sin" || key=="math.cos") )
		{
			_body.Add("if(!e.ChargeNative("+at+"))return false;");
			string fn = key.Contains("sin") ? "Sin" : "Cos";
			string scale = key=="sin" || key=="cos" ? "*(MathF.PI/180f)" : "";
			Number(at,"MathF."+fn+"("+Value(Pop())+scale+")");
			return true;
		}
		int first = _stack.Count-op.Index;
		for ( int i=first; i<_stack.Count; i++ )
		{
			int arg = _stack[i];
			string push = Kind(arg)=="n" ? "e.PushNumber(" : "e.PushValue(";
			_body.Add(push+Value(arg)+");");
		}
		_stack.RemoveRange(first,op.Index);
		_body.Add("e.Native("+at+"); if(!e.Running())return true;");
		if ( sig.Result=="n" ) Number(at,"e.PopNumber()");
		return true;
	}
	bool Index( int at, bool write )
	{
		string value = write ? Value(Pop()) : "";
		int index = Pop();
		int target = Pop();
		if ( Kind(index)!="n" || !"ifwrt".Contains(Kind(target)) ) return false;
		string args = at+","+Value(target)+","+Value(index);
		if ( write ) _body.Add("if(!e.WriteNumber("+args+","+value+"))return false;");
		else
		{
			Number(at,"e.ReadNumber("+args+")");
			_body.Add("if(!e.Running())return true;");
		}
		return true;
	}
	bool Instruction( int at, SW2Op op )
	{
		int slot = op.Index;
		switch ( op.Op )
		{
			case "push":
				_constants.Add("var v"+at+"=e.Program.Code["+at+"].Literal"+(Kind(at)=="n"?".N":"")+";");
				_stack.Add(at);
				return true;
			case "zero":
				if ( op.Literal.Kind!="n" ) return false;
				_stack.Add(at);
				return true;
			case "load":
				if ( slot>=0 ) _body.Add("var v"+at+"=e.Fields["+slot+"]"+(Kind(at)=="n"?".N":"")+";");
				_stack.Add(at);
				return true;
			case "store":
				int source = Pop();
				if ( Kind(source)!="n" ) return false;
				if ( slot<0 ) _body.Add("l"+(-slot)+"="+Value(source)+";");
				else _body.Add("e.StoreNumber("+slot+","+Value(source)+");");
				return true;
			case "pop": Pop(); return true;
			case "api": return Api(at,op);
			case "read": case "write": return Index(at,op.Op=="write");
			case "ret": _body.Add("e.Leave(); return true;"); return true;
			case "neg": case "!": case "~": case "int":
				int arg = Pop();
				if ( Kind(arg)!="n" ) return false;
				string x = Value(arg);
				if ( op.Op=="neg" ) Number(at,"-"+x);
				else if ( op.Op=="!" ) Number(at,x+"==0f?1f:0f");
				else Number(at,(op.Op=="~" ? "~(int)" : "(int)")+x);
				return true;
			case "+": case "-": case "*": case "/": case "%":
			case "==": case "!=": case "<": case ">": case "<=": case ">=":
			case "&": case "|": case "^": case "<<": case ">>":
				int right = Pop();
				int left = Pop();
				if ( Kind(left)!="n" || Kind(right)!="n" ) return false;
				string a = Value(left);
				string b = Value(right);
				if ( "+-*/%".Contains(op.Op) )
					Number(at,a+op.Op+b,true);
				else if ( "&|^".Contains(op.Op) || op.Op=="<<" || op.Op==">>" )
					Number(at,"(int)"+a+op.Op+"(int)"+b);
				else Number(at,a+op.Op+b+"?1f:0f");
				return true;
		}
		return false;
	}

	// The skipped arm produces a boolean without evaluating or charging
	// the right side. Keep any operands below the condition live on both paths.
	bool ShortCircuit( int at, SW2Op op )
	{
		bool either = op.Op=="||";
		string v = "v"+at;
		_body.Add("float "+v+"="+(either ? "1f;" : "0f;"));
		_body.Add("if("+Value(Pop())+(either ? "==0f){" : "!=0f){"));
		int depth = _stack.Count;
		int normalize = op.Index-1;
		if ( _code[normalize].Op!="bool" || !Range(at+1,normalize) ||
			_stack.Count!=depth+1 || !Charge(normalize) ) return false;
		_body.Add(v+"="+Value(Pop())+"!=0f?1f:0f;");
		_body.Add("}");
		_stack.Add(at);
		return true;
	}

	// All structured statement edges have an empty virtual stack. Decline
	// ternaries, unstructured jumps and calls with their own frame state.
	bool Range( int start, int end, bool test = false )
	{
		for ( int at=start; at<end; at++ )
		{
			int stop;
			if ( !(test && at==start) && _program.Loops.TryGetValue(at,out stop) )
			{
				if ( !Loop(at,stop) ) return false;
				at = _code[stop].Index-1;
				continue;
			}
			if ( !Charge(at) ) return false;
			var op = _code[at];
			if ( op.Op=="||" || op.Op=="&&" )
			{
				if ( !ShortCircuit(at,op) ) return false;
				at = op.Index-1;
				continue;
			}
			if ( op.Op!="if" )
			{
				if ( !Instruction(at,op) ) return false;
				continue;
			}
			if ( _stack.Count!=1 ) return false;
			_body.Add("if("+Value(Pop())+"!=0f){");
			int skip = op.ElseJump;
			if ( !Range(at+1,skip<0 ? op.Index : skip) || _stack.Count!=0 ) return false;
			at = op.Index-1;
			if ( skip>=0 )
			{
				if ( !Charge(skip) ) return false;
				_body.Add("}else{");
				if ( !Range(op.Index,_code[skip].Index) || _stack.Count!=0 ) return false;
				at = _code[skip].Index-1;
			}
			_body.Add("}");
		}
		return true;
	}
	bool Loop( int test, int stop )
	{
		if ( _stack.Count!=0 ) return false;
		int exit = _code[stop].Index;
		int increment = _code[exit-1].Index;
		bool counting = increment!=test;
		_body.Add("while(true){");
		if ( !Range(test,stop,true) || !Charge(stop) || _stack.Count!=1 ) return false;
		_body.Add("if("+Value(Pop())+"==0f)break;");
		// A for loop jumps over its increment on entry. Emit its body first
		// and retain charges for both jumps around the increment.
		int body = stop+1;
		if ( counting )
		{
			if ( !Charge(body) ) return false;
			body = _code[body].Index;
		}
		if ( !Range(body,exit-1) || _stack.Count!=0 || !Charge(exit-1) ) return false;
		if ( counting && (!Range(increment,body-1) || _stack.Count!=0 || !Charge(body-1)) ) return false;
		_body.Add("}");
		return true;
	}
}
