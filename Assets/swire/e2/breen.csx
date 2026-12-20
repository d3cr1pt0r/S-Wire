// Lower validated E2 instructions into Breen basic blocks. Only fixed templates
// and nonnegative instruction offsets enter source. Literals, API names, field
// names, game references and upload text stay in the host's data structures.
public sealed class SW2Breen
{
	static bool Branch( string op )
	{
		return op=="if" || op=="jmp" || op=="||" || op=="&&";
	}

	static string Statement( string op, int at )
	{
		string arg = "(" + at + ");";
		switch ( op )
		{
			case "buffer": return "e.Allocate"+arg;
			case "push": return "e.Literal" + arg;
			case "zero": return "e.Zero" + arg;
			case "load": return "e.Load" + arg;
			case "store": return "e.Store" + arg;
			case "pop": return "e.Pop();";
			case "neg": case "!": case "~": case "int": case "bool": return "e.Unary" + arg;
			case "read": case "write": return "e.Index" + arg;
			case "api": return "e.Native" + arg;
			case "call": return "e.Enter" + arg;
			case "ret": return "e.Leave();";
			case "if": case "jmp": case "||": case "&&": return "e.Branch" + arg;
			default: return "e.Binary" + arg;
		}
	}

	public static string Generate( SW2Compiler program )
	{
		var code = program.Code;
		var starts = new bool[code.Count+1];
		foreach ( var method in program.Methods.Values ) starts[method.Entry] = true;
		for ( int i=0; i<code.Count; i++ )
		{
			var op = code[i];
			if ( Branch(op.Op) ) starts[op.Index] = true;
			// A failing native or index operation must never fall through.
			if ( Branch(op.Op) || op.Op=="buffer" || op.Op=="call" || op.Op=="ret" || op.Op=="api" || op.Op=="read" || op.Op=="write" )
				starts[i+1] = true;
		}
		var lines = new List<string>();
		lines.Add("while (e.Running()) { switch (e.Pc) {");
		for ( int start=0; start<code.Count; )
		{
			int end = start+1;
			while ( end<code.Count && !starts[end] && end-start<32 ) end++;
			lines.Add("case "+start+": if (!e.Block("+start+","+end+")) return false;");
			for ( int i=start; i<end; i++ ) lines.Add(Statement(code[i].Op,i));
			lines.Add("break;");
			start = end;
		}
		lines.Add("default: return false; } } return true;");
		return string.Join("\n",lines);
	}
}

// Host admission control across chips. Account actual elapsed time at chip
// boundaries, including native calls. This is cooperative, not preemption.
public sealed class SW2Budget
{
	static readonly SW2Budget[] Shared = new SW2Budget[1];
	Dictionary<Connection,double> _owners = new Dictionary<Connection,double>();
	double _total;
	float _time;
	Guid _scene;

	public static SW2Budget Current( Scene scene )
	{
		if ( Shared[0]==null ) Shared[0]=new SW2Budget();
		var state=Shared[0];
		if ( state._time!=Time.Now || state._scene!=scene.Id )
		{
			state._scene=scene.Id;
			state._time=Time.Now;
			state._total=0;
			state._owners.Clear();
		}
		return state;
	}
	public bool Available( Connection owner )
	{
		if ( _total>=5 ) return false;
		return owner==null || !_owners.ContainsKey(owner) || _owners[owner]<2;
	}
	public void Record( Connection owner, double milliseconds )
	{
		_total+=milliseconds;
		if ( owner==null ) return;
		if ( !_owners.ContainsKey(owner) ) _owners[owner]=0;
		_owners[owner]+=milliseconds;
	}
}
