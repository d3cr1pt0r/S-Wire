// One tree leaf per name in a category. All overloads stay available on the
// leaf, but the popup offers just one insertion per name.
public sealed class SW2Topic
{
	public string Name;
	public string Key;
	public string Search;
	public SW2Event Handler;
	public List<SW2Signature> Calls = new List<SW2Signature>();
	public List<string> Notes = new List<string>();
}

public sealed class SW2Reference
{
	public Dictionary<string,List<SW2Topic>> Groups = new Dictionary<string,List<SW2Topic>>();
	public HashSet<string> VectorNames = new HashSet<string>();
	public List<SW2Topic> Topics = new List<SW2Topic>();

	SW2Topic Topic( string group, string name )
	{
		var topic = new SW2Topic();
		topic.Name = name;
		topic.Key = name.ToLower();
		topic.Search = group.ToLower()+" "+topic.Key;
		if ( !Groups.ContainsKey(group) ) Groups.Add(group,new List<SW2Topic>());
		Groups[group].Add(topic);
		Topics.Add(topic);
		return topic;
	}

	public void Build( SW2Api api )
	{
		var help = new SW2Help();
		help.Load();
		foreach ( var handler in api.Events.Values )
		{
			var topic = Topic("Events",handler.Name);
			topic.Handler = handler;
			topic.Search += " "+handler.Declaration.ToLower()+" "+handler.Description.ToLower();
		}
		var index = new Dictionary<string,SW2Topic>();
		foreach ( var sig in api.Entries.Values )
		{
			string group = sig.Group;
			if ( group=="Vector" ) VectorNames.Add(sig.Name.ToLower());
			if ( sig.GraphicsOp!=null ) group = "Graphics objects";
			if ( group=="DataSignal" ) group = "Data signals";
			string key = group+"."+sig.Name.ToLower();
			if ( !index.ContainsKey(key) ) index.Add(key,Topic(group,sig.DisplayName));
			var topic = index[key];
			string note = help.Describe(sig);
			topic.Calls.Add(sig);
			topic.Notes.Add(note);
			topic.Search += " "+sig.Label().ToLower();
			if ( topic.Notes.IndexOf(note)==topic.Notes.Count-1 ) topic.Search += " "+note.ToLower();
			if ( group=="Math" )
			{
				string method = topic.Key.StartsWith("math.") ? topic.Key.Substring(5) : topic.Key;
				if ( api.Resolve("math."+method,sig.Args)==sig ) topic.Search += " math."+method+" mathf."+method;
			}
		}
		// Keep lifecycle events first. Other groups sort by name.
		foreach ( var group in Groups.Keys )
			if ( group!="Events" ) Groups[group].Sort((a,b)=>a.Key.CompareTo(b.Key));
		Topics.Sort((a,b)=>a.Key.CompareTo(b.Key));
	}
}

public sealed class SW2Prototype
{
	public SW2Signature Signature;
	public string Args, Detail, Note, Extension;
	public List<string> Parameters = new List<string>();
	public void Describe( string name, string result, List<string> names, int skip )
	{
		for ( int i=0; i<Args.Length; i++ )
			Parameters.Add(SW2Api.TypeName(Args.Substring(i,1))+(names==null ? "" : " "+names[i+skip]));
		Detail = name+"("+string.Join(", ",Parameters)+") → "+SW2Api.TypeName(result);
	}
}

public sealed class SW2Suggestion
{
	public string Name, Detail, Note, Insert, Extension;
	public int Back;
	public bool Language;
	public List<SW2Prototype> Overloads = new List<SW2Prototype>();
}

public sealed class SW2Completion
{
	public int Start, End, Caret;
	public string Source;
	public List<SW2Suggestion> Choices = new List<SW2Suggestion>();
	readonly Dictionary<string,SW2Suggestion> _seen = new Dictionary<string,SW2Suggestion>();
	// Native call names ignore case. Locals and user methods do not.
	readonly Dictionary<string,SW2Suggestion> _calls = new Dictionary<string,SW2Suggestion>();
	string _word;
	bool _parentheses;
	SW2Compiler _context;
	string _prefix, _suffix;

	public static bool Identifier( char c ) => SW2Compiler.Letter(c) || SW2Compiler.Digit(c);

	SW2Suggestion Offer( string name, string detail, string note, string insert, int back = 0 )
	{
		if ( _seen.ContainsKey(name) ) return _seen[name];
		var item = new SW2Suggestion();
		item.Name = name;
		item.Detail = detail;
		item.Note = note;
		item.Insert = insert;
		item.Back = back;
		_seen.Add(name,item);
		if ( name.ToLower()==_word ) Choices.Insert(0,item);
		else Choices.Add(item);
		return item;
	}

	void Symbol( SW2Symbol field )
	{
		if ( field.Name.ToLower().StartsWith(_word) )
			Offer(field.Name,SW2Api.TypeName(field.Kind),field.Mode ?? "Local variable or parameter",field.Name);
	}

	void Overload( string name, SW2Prototype prototype )
	{
		string key = name.ToLower();
		SW2Suggestion item;
		if ( prototype.Signature==null || !_calls.TryGetValue(key,out item) )
		{
			if ( _seen.ContainsKey(name) && !_seen[name].Language ) return;
			item = Offer(name,prototype.Detail,prototype.Note,name+(_parentheses ? "" : "()"));
			if ( prototype.Signature!=null ) _calls.Add(key,item);
		}
		item.Overloads.Add(prototype);
		if ( !item.Language && !_parentheses && prototype.Args!="" ) item.Insert = name+"(";
	}

	public void Collect( SW2Reference reference, string text, int caret, bool manual, SW2Completion previousWord = null, bool exact = false )
	{
		Source = text;
		Caret = Math.Clamp(caret,0,text.Length);
		Start = End = Caret;
		while ( Start>0 && Identifier(text[Start-1]) ) Start--;
		while ( End<text.Length && Identifier(text[End]) ) End++;
		string spelling = text.Substring(Start,End-Start);
		_word = text.Substring(Start,Caret-Start).ToLower();
		if ( _word!="" && SW2Compiler.Digit(_word[0]) ) return;
		if ( !manual && _word=="" && (Start==0 || text[Start-1]!='.') ) return;
		_prefix = text.Substring(0,Start);
		_suffix = text.Substring(End);
		if ( previousWord!=null && previousWord._prefix==_prefix && previousWord._suffix==_suffix )
			_context = previousWord._context;
		else
		{
			_context = new SW2Compiler();
			if ( !_context.InspectPrefix(_prefix,_suffix) ) return;
		}
		var context = _context;
		_parentheses = context.FollowedByCall || _suffix.TrimStart().StartsWith("(");
		var tokens = context.Tokens;
		string previous = tokens.Count>0 ? tokens[tokens.Count-1].Text : "";
		bool member = previous==".";
		if ( _word=="" && !member && (!manual || _prefix.EndsWith(".")) ) return;
		string owner = member && tokens.Count>=2 ? tokens[tokens.Count-2].Text : "";
		bool math = owner=="Math" || owner=="MathF";
		bool vector = owner=="Vector2" || owner=="Vector3";
		bool declaration = !context.InBody && previous=="void";
		bool attribute = !context.InBody && previous=="[";
		bool instance = member && !math && !vector;
		if ( instance && (context.Receiver=="" || context.Receiver=="-") ) return;
		if ( !member && !declaration && !exact )
		{
			if ( !attribute )
			{
				foreach ( var local in context.Scope ) Symbol(local);
				foreach ( var field in context.Fields ) Symbol(field);
			}
			string words = attribute ? "Input Output Local Persist" :
				"void float int bool number double string Vector2 Vector3 Vector4 Vector Angles Rotation Quaternion Complex Matrix Entity Ranger Wirelink Memory Graphics EgpObject Array Table Math MathF var if else while for break continue return new true false null _PI";
			foreach ( var word in words.Split(' ') )
				if ( word.ToLower().StartsWith(_word) && !_seen.ContainsKey(word) ) Offer(word,"Language","",word).Language = true;
			if ( attribute ) return;
		}
		if ( math || vector )
		{
			foreach ( var constant in (math ? "PI" : "Zero One Up Forward Right").Split(' ') )
				if ( constant.ToLower().StartsWith(_word) ) Offer(constant,"Constant","",constant);
		}
		int skip = instance ? 1 : 0;
		if ( !math && !declaration )
		{
			foreach ( var method in context.Methods.Values )
			{
				if ( method.Name.StartsWith("On") || !method.Name.ToLower().StartsWith(_word) ) continue;
				if ( exact && method.Name!=spelling || instance && !method.Args.StartsWith(context.Receiver) ) continue;
				var prototype = new SW2Prototype();
				prototype.Args = method.Args.Substring(skip);
				prototype.Note = "Your method";
				prototype.Describe(method.Name,method.Kind,method.Names,skip);
				Overload(method.Name,prototype);
			}
		}
		foreach ( var topic in reference.Topics )
		{
			if ( topic.Handler!=null )
			{
				if ( member || context.InBody || !topic.Key.StartsWith(_word) || context.Methods.ContainsKey(topic.Name) ) continue;
				var handler = topic.Handler;
				string header = declaration ? handler.Declaration.Substring(5) : handler.Declaration;
				if ( _parentheses ) header = (declaration ? "" : "void ")+handler.Name;
				var item = Offer(handler.Name,handler.Declaration,handler.Description,_parentheses ? header : header+"\n{\n    \n}",_parentheses ? 0 : 2);
				item.Extension = SW2Availability.EventKey(handler.Name);
				continue;
			}
			if ( declaration ) continue;
			bool qualified = topic.Key.StartsWith("math.");
			if ( qualified && member && !math ) continue;
			string name = qualified && math ? topic.Name.Substring(5) : topic.Name;
			string key = qualified && math ? topic.Key.Substring(5) : topic.Key;
			if ( exact ? key!=_word : !key.StartsWith(_word) ) continue;
			if ( !math && context.Methods.ContainsKey(exact ? spelling : name) ) continue;
			for ( int i=0; i<topic.Calls.Count; i++ )
			{
				var sig = topic.Calls[i];
				if ( math && context.Api.Resolve("math."+name,sig.Args)!=sig ) continue;
				if ( vector && !reference.VectorNames.Contains(key) ) continue;
				if ( instance && !sig.Args.StartsWith(context.Receiver) ) continue;
				var prototype = new SW2Prototype();
				prototype.Signature = sig;
				prototype.Args = sig.Args.Substring(skip);
				prototype.Extension = sig.Extension;
				prototype.Note = topic.Notes[i];
				prototype.Describe(math || vector ? owner+"."+name : name,sig.Result,null,skip);
				Overload(name,prototype);
			}
		}
	}

	// Find the innermost open call at the caret. Scanner tokens keep delimiters
	// in comments and strings out of the argument count.
	public SW2Suggestion Hint( SW2Reference reference, string text, int caret, List<SW2Token> tokens = null )
	{
		if ( tokens==null ) tokens = SW2Compiler.DraftTokens(text);
		int depth = 0;
		for ( int i=tokens.Count-1; i>0; i-- )
		{
			var token = tokens[i];
			if ( token.Start>=caret ) continue;
			if ( token.Text==";" || token.Text=="{" || token.Text=="}" ) break;
			if ( token.Text==")" ) depth++;
			if ( token.Text!="(" ) continue;
			if ( depth>0 ) { depth--; continue; }
			var name = tokens[i-1];
			if ( name.Text=="" || !SW2Compiler.Letter(name.Text[0]) || name.Text=="return" ) continue;
			Collect(reference,text,name.Start+name.Text.Length,true,null,true);
			if ( _context==null || !_context.InBody ) return null;
			foreach ( var item in Choices )
			{
				if ( item.Overloads.Count==0 ) continue;
				Match(item,tokens,i+1,caret);
				return item;
			}
			return null;
		}
		return null;
	}

	public int Argument, Best;
	public bool Compatible;
	void Match( SW2Suggestion item, List<SW2Token> tokens, int first, int caret )
	{
		string types = "";
		int depth = 0;
		bool closed = false;
		for ( int i=first; i<=tokens.Count; i++ )
		{
			string word = i==tokens.Count ? "" : tokens[i].Text;
			if ( word=="" || word==";" || word=="}" || depth==0 && (word=="," || word==")") )
			{
				if ( i>first || types!="" ) types += _context.InspectArgument(tokens,first,i);
				else if ( word=="," ) types += "?";
				if ( word!="," ) { closed = word==")"; break; }
				if ( tokens[i].Start<caret ) Argument++;
				first = i+1;
				if ( types.Length>12 ) return;
			}
			if ( word=="(" || word=="[" ) depth++;
			if ( word==")" || word=="]" ) depth--;
		}
		// Prefer matching known argument types, then the closest arity.
		// Incomplete arguments are wildcards. Keep mismatches browsable.
		int best = 1000;
		for ( int i=0; i<item.Overloads.Count; i++ )
		{
			string args = item.Overloads[i].Args;
			int score = Math.Abs(args.Length-types.Length);
			if ( args.Length<types.Length || closed && args.Length!=types.Length ) score += 100;
			if ( !closed && types=="" && args=="" ) score++;
			for ( int j=0; j<Math.Min(types.Length,args.Length); j++ )
				if ( types[j]!='?' && args[j]!=types[j] ) score += 100;
			if ( score>=best ) continue;
			best = score;
			Best = i;
		}
		Compatible = best<100;
	}
}

// A read-only view of host extension switches. No chip source, player
// permissions or other server settings travel with this snapshot.
public sealed class SW2Availability
{
	public string Enabled { get; private set; }
	int _ticket;
	float _expires;

	public void Request( int ticket ) { _ticket = ticket; }
	public void Clear()
	{
		_ticket = 0;
		Enabled = null;
	}
	public void Receive( int ticket, string enabled )
	{
		if ( ticket==0 || ticket!=_ticket ) return;
		_ticket = 0;
		Enabled = enabled;
		_expires = 6;
	}
	public void Tick( float dt, bool host )
	{
		if ( host )
		{
			_ticket = 0;
			Enabled = Snapshot();
		}
		else if ( (_expires-=dt)<=0 ) Enabled = null;
	}
	public bool Disabled( string key ) => Enabled!=null && !Enabled.Contains("|"+key+"|");

	public static string Snapshot()
	{
		string keys = "|";
		foreach ( var rule in SWLimits.Current().Rules.Values )
			if ( rule.Key.StartsWith("ext_") && rule.Enabled() ) keys += rule.Key+"|";
		return keys;
	}

	public static string EventKey( string name )
	{
		switch ( name )
		{
			case "OnPlayerConnect": case "OnPlayerDisconnect": case "OnSpawn": case "OnDeath":
			case "OnPlayerDamage": case "OnJump": case "OnLand": return "ext_Player";
			case "OnSignal": return "ext_Signal";
			case "OnRemote": case "OnDataSignal": return "ext_DataSignal";
			case "OnFile": case "OnFileList": return "ext_Storage";
			case "OnEgpHudConnect": case "OnEgpQueue": return "ext_Graphics";
		}
		return null;
	}

	public string Status( string key )
	{
		if ( key==null || !SWLimits.Current().Rules.ContainsKey(key) ) return "";
		string title = SWLimits.Current().Rules[key].Title;
		if ( Enabled==null ) return title+" · Host status unknown";
		return title+(Disabled(key) ? " · Disabled by host" : " · Enabled by host");
	}
}
