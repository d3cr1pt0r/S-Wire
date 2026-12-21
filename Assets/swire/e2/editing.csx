// One replacement in UTF-16 source offsets. Anchor and Edge describe the
// resulting selection. Only the editor converts these to native graphemes.
public sealed class SW2Edit
{
	public int Start, End, Anchor, Edge;
	public string Replacement, Copy, Warning;
	readonly string _text;

	public SW2Edit( string text, int anchor, int edge )
	{
		_text = text;
		Anchor = anchor;
		Edge = edge;
		Start = Math.Min(anchor,edge);
		End = Math.Max(anchor,edge);
	}

	public static int LineStart( string text, int at )
	{
		while ( at>0 && text[at-1]!='\n' ) at--;
		return at;
	}
	static int LineEnd( string text, int at )
	{
		while ( at<text.Length && text[at]!='\n' ) at++;
		return at;
	}
	static int IndentSize( string line )
	{
		if ( line.StartsWith("\t") ) return 1;
		int n = 0;
		while ( n<4 && n<line.Length && line[n]==' ' ) n++;
		return n;
	}
	void Collapse( int at ) { Anchor = Edge = at; }

	public void Duplicate()
	{
		if ( Start!=End ) Replacement = Slice()+Slice();
		else
		{
			Start = LineStart(_text,Start);
			End = LineEnd(_text,End);
			Replacement = Slice()+"\n"+Slice();
		}
	}
	public void RemoveLine( bool cut )
	{
		Start = LineStart(_text,Anchor);
		End = LineEnd(_text,Anchor);
		if ( Start==End ) return;
		if ( End<_text.Length ) End++;
		if ( cut ) Copy = Slice();
		// There is no implicit trailing empty row in a native text field.
		if ( End==_text.Length && _text[End-1]!='\n' && Start>0 ) Start--;
		Replacement = "";
		Collapse(Start);
	}

	public string Slice() => _text.Substring(Start,End-Start);

	public void Block( string command )
	{
		bool selected = Start!=End;
		bool exact = command=="Comment selection" || command=="Uncomment selection";
		if ( !selected && exact ) return;
		if ( !exact )
		{
			if ( selected && _text[End-1]=='\n' ) End--;
			Start = LineStart(_text,Start);
			End = LineEnd(_text,End);
		}
		string block = Slice();
		if ( command=="Uncomment selection" || command=="Uncomment block" )
		{
			if ( block.Length<4 || !block.StartsWith("/*") || !block.EndsWith("*/") ||
				block.IndexOf("*/",2,StringComparison.Ordinal)!=block.Length-2 ) return;
			Replacement = block.Substring(2,block.Length-4);
		}
		else if ( command=="Comment selection" || command=="Comment block" )
		{
			if ( block.Contains("*/") ) { Warning = "Block contains */. Use Comment lines instead."; return; }
			Replacement = "/*"+block+"*/";
		}
		else
		{
			var lines = block.Split('\n');
			for ( int i=0; i<lines.Length; i++ )
			{
				string line = lines[i];
				if ( command=="Indent" ) lines[i] = "    "+line;
				else if ( command=="Outdent" ) lines[i] = line.Substring(IndentSize(line));
				else if ( command=="Comment lines" ) lines[i] = "//"+line;
				else if ( command=="Uncomment lines" && line.StartsWith("//") ) lines[i] = line.Substring(2);
			}
			Replacement = string.Join("\n",lines);
		}
		int last = Start+Replacement.Length;
		if ( !selected && (command=="Indent" || command=="Outdent") )
			Collapse(Math.Max(Start,Anchor+Replacement.Length-block.Length));
		else if ( Anchor>Edge ) { Anchor = last; Edge = Start; }
		else { Anchor = Start; Edge = last; }
	}

	public void TypeBrace()
	{
		if ( Start!=End ) return;
		int first = LineStart(_text,Start);
		int last = LineEnd(_text,Start);
		string line = _text.Substring(first,last-first);
		if ( first==Start || line.Trim()!="" ) return;
		int count = Math.Min(Start-first,IndentSize(line));
		if ( count==0 ) return;
		Start = first;
		Replacement = line.Substring(count,End-first-count)+"}";
		Collapse(first+Replacement.Length);
	}

	public void SpaceDelete( bool back )
	{
		if ( Start!=End ) return;
		int first = LineStart(_text,Start);
		int last = back ? End : End+4;
		if ( (Start-first)%4!=0 || last>_text.Length || last-first<4 ) return;
		for ( int i=first; i<last; i++ ) if ( _text[i]!=' ' ) return;
		Start = last-4;
		End = last;
		Replacement = "";
		Collapse(Start);
	}
}

// A partial draft can contain unfinished tokens. Match the current source
// immediately, independently of the compiler's delayed validation pass.
public sealed class SW2Brackets
{
	public string Source;
	readonly Dictionary<int,int> _pairs = new Dictionary<int,int>();
	readonly List<int> _open = new List<int>();

	public void Scan( string text )
	{
		Source = text;
		_pairs.Clear();
		_open.Clear();
		var parens = new List<int>();
		var squares = new List<int>();
		for ( int i=0; i<text.Length; i++ )
		{
			char c = text[i];
			if ( c=='/' && i+1<text.Length && text[i+1]=='/' )
			{
				while ( i<text.Length && text[i]!='\n' ) i++;
				continue;
			}
			if ( c=='/' && i+1<text.Length && text[i+1]=='*' )
			{
				i += 2;
				while ( i+1<text.Length && !(text[i]=='*' && text[i+1]=='/') ) i++;
				i++;
				continue;
			}
			if ( c=='"' )
			{
				i++;
				while ( i<text.Length && text[i]!='"' && text[i]!='\n' )
				{
					if ( text[i]=='\\' ) i++;
					i++;
				}
				continue;
			}
			if ( c=='{' || c=='}' ) Pair(_open,i,c=='{');
			else if ( c=='(' || c==')' ) Pair(parens,i,c=='(');
			else if ( c=='[' || c==']' ) Pair(squares,i,c=='[');
		}
	}
	void Pair( List<int> stack, int i, bool opening )
	{
		if ( opening ) { stack.Add(i); return; }
		if ( stack.Count==0 ) return;
		int other = stack[stack.Count-1];
		stack.RemoveAt(stack.Count-1);
		_pairs[i] = other;
		_pairs[other] = i;
	}
	public int Match( int at ) => _pairs.ContainsKey(at) ? _pairs[at] : -1;
	public string Newline( int at )
	{
		int start = SW2Edit.LineStart(Source,at);
		int end = start;
		while ( end<at && (Source[end]==' ' || Source[end]=='\t') ) end++;
		string prefix = "\n"+Source.Substring(start,end-start);
		for ( int i=start; i<at; i++ )
			if ( Source[i]=='{' && (Match(i)>=at || _open.Contains(i)) ) return prefix+"    ";
		return prefix;
	}

	static bool Word( char c ) => SW2Compiler.Letter(c) || SW2Compiler.Digit(c);
	public static List<int> Others( string text, int start, int end )
	{
		var result = new List<int>();
		if ( start>=end || start>0 && Word(text[start-1]) || end<text.Length && Word(text[end]) ) return result;
		for ( int i=start; i<end; i++ ) if ( !Word(text[i]) ) return result;
		string word = text.Substring(start,end-start);
		int pos = 0;
		while ( (pos=text.IndexOf(word,pos,StringComparison.Ordinal))>=0 )
		{
			int after = pos+word.Length;
			if ( pos!=start && (pos==0 || !Word(text[pos-1])) && (after==text.Length || !Word(text[after])) ) result.Add(pos);
			pos = after;
		}
		return result;
	}
}
