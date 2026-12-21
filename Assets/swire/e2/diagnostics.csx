// Half-open UTF-16 offsets refer to one exact source snapshot. Only the UI
// translates them to native graphemes. A null replacement means no fix.
public sealed class SW2Problem
{
	public int Start, End, Line, Column;
	public bool Warning;
	public string Message, Replacement;
	public string Caption => (Warning ? "Warning" : "Error")+"  "+Line+":"+Column+"   "+Message;
}

// Allocated only for editor validation. Track actual resolved symbols, so
// the same spelling in another method or block cannot suppress a warning.
public sealed class SW2Diagnostics
{
	public const int Limit = 64;
	public readonly List<SW2Problem> Items = new List<SW2Problem>();
	public readonly Dictionary<SW2Function,int> MethodNames = new Dictionary<SW2Function,int>();
	readonly Dictionary<SW2Symbol,SW2Token> _unused = new Dictionary<SW2Symbol,SW2Token>();
	readonly List<int> _lines = new List<int> { 0 };
	public readonly string Source;
	public int Errors;
	public bool Truncated;

	public SW2Diagnostics( string source )
	{
		Source = source ?? "";
		for ( int i=0; i<Source.Length && i<16384; i++ )
			if ( Source[i]=='\n' ) _lines.Add(i+1);
	}

	public void Declare( SW2Symbol symbol, SW2Token name )
	{
		if ( symbol.Mode!="Output" && symbol.Name!="_" ) _unused[symbol] = name;
	}
	public void Read( SW2Symbol symbol ) { _unused.Remove(symbol); }

	public void Add( string message, int start, int end, bool warning = false, string replacement = null )
	{
		// Incomplete bodies can hide reads and invalidate control flow.
		if ( warning && Errors>0 ) return;
		if ( !warning && Errors==0 )
		{
			Items.Clear();
			Truncated = false;
		}
		if ( Items.Count>=Limit ) { Truncated = true; return; }
		var issue = new SW2Problem();
		issue.Start = start;
		issue.End = end;
		issue.Message = message;
		issue.Warning = warning;
		issue.Replacement = replacement;
		int low = 0, high = _lines.Count;
		while ( low+1<high )
		{
			int mid = (low+high)/2;
			if ( _lines[mid]<=start ) low = mid;
			else high = mid;
		}
		issue.Line = low+1;
		issue.Column = start-_lines[low]+1;
		if ( !warning ) Errors++;
		Items.Add(issue);
	}

	public void Finish()
	{
		if ( Errors>0 )
		{
			Truncated = Errors==Limit;
			return;
		}
		foreach ( var token in _unused.Values )
			Add("Unused variable "+token.Text,token.Start,token.Start+token.Text.Length,true);
		Items.Sort((a,b)=>a.Start.CompareTo(b.Start));
	}
}
