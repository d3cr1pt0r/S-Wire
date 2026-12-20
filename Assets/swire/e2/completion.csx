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

public sealed class SW2Suggestion
{
	public string Name;
	public string Detail;
	public string Note;
	public string Insert;
	public int Back;
}

public sealed class SW2Completion
{
	public int Start, End, Caret;
	public string Source;
	public List<SW2Suggestion> Choices = new List<SW2Suggestion>();
	HashSet<string> _seen = new HashSet<string>();
	string _word;
	bool _parentheses;
	SW2Compiler _context;
	string _prefix;

	static bool Identifier( char c ) => SW2Compiler.Letter(c) || SW2Compiler.Digit(c);

	void Offer( string name, string detail, string note, string insert, int back = 0 )
	{
		if ( !_seen.Add(name) ) return;
		var item = new SW2Suggestion();
		item.Name = name;
		item.Detail = detail;
		item.Note = note;
		item.Insert = insert;
		item.Back = back;
		if ( name.ToLower()==_word ) Choices.Insert(0,item);
		else Choices.Add(item);
	}

	void Symbol( SW2Symbol field )
	{
		if ( field.Name.ToLower().StartsWith(_word) )
			Offer(field.Name,SW2Api.TypeName(field.Kind),field.Mode ?? "Local variable or parameter",field.Name);
	}

	public void Collect( SW2Reference reference, SW2Compiler program, string text, int caret, bool manual, SW2Completion previousWord = null )
	{
		Source = text;
		Caret = Math.Clamp(caret,0,text.Length);
		Start = Caret;
		End = Caret;
		while ( Start>0 && Identifier(text[Start-1]) ) Start--;
		while ( End<text.Length && Identifier(text[End]) ) End++;
		_word = text.Substring(Start,Caret-Start).ToLower();
		if ( _word!="" && SW2Compiler.Digit(_word[0]) ) return;
		if ( !manual && _word=="" && (Start==0 || text[Start-1]!='.') ) return;
		// Typing another letter in the same word only changes the filter.
		_prefix = text.Substring(0,Start);
		if ( previousWord!=null && previousWord._prefix==_prefix ) _context = previousWord._context;
		else
		{
			_context = new SW2Compiler();
			if ( !_context.InspectPrefix(_prefix) ) return;
		}
		var context = _context;
		_parentheses = text.Substring(End).TrimStart().StartsWith("(");
		var tokens = context.Tokens;
		string previous = tokens.Count>0 ? tokens[tokens.Count-1].Text : "";
		bool member = previous==".";
		if ( !manual && _word=="" && !member ) return; // A decimal point belongs to its number.
		string owner = member && tokens.Count>=2 ? tokens[tokens.Count-2].Text : "";
		bool math = owner=="Math" || owner=="MathF";
		bool vector = owner=="Vector2" || owner=="Vector3";
		bool declaration = !context.InBody && previous=="void";
		bool attribute = !context.InBody && previous=="[";
		bool instance = member && !math && !vector;
		if ( !member && !declaration )
		{
			foreach ( var local in context.Scope ) Symbol(local);
			foreach ( var field in context.Fields ) Symbol(field);
			// A completed declaration can also occur after the caret.
			foreach ( var field in program.Fields ) Symbol(field);
			Methods(context);
			Methods(program);
			string words = attribute ? "Input Output Local Persist" :
				"void float int bool number double string Vector2 Vector3 Vector4 Vector Angles Rotation Quaternion Complex Matrix Entity Ranger Wirelink Memory Graphics EgpObject Array Table Math MathF var if else while for break continue return new true false null _PI";
			foreach ( var word in words.Split(' ') )
				if ( word.ToLower().StartsWith(_word) ) Offer(word,"Language","",word);
			if ( attribute ) return;
		}
		if ( math || vector )
		{
			foreach ( var constant in (math ? "PI" : "Zero One Up Forward Right").Split(' ') )
				if ( constant.ToLower().StartsWith(_word) ) Offer(constant,"Constant","",constant);
		}
		foreach ( var topic in reference.Topics )
		{
			if ( topic.Handler!=null )
			{
				if ( member || context.InBody || !topic.Key.StartsWith(_word) || context.Methods.ContainsKey(topic.Name) ) continue;
				var handler = topic.Handler;
				string header = declaration ? handler.Declaration.Substring(5) : handler.Declaration;
				if ( _parentheses ) header = (declaration ? "" : "void ")+handler.Name;
				Offer(handler.Name,handler.Declaration,handler.Description,_parentheses ? header : header+"\n{\n    \n}",_parentheses ? 0 : 2);
				continue;
			}
			if ( declaration ) continue;
			bool qualified = topic.Key.StartsWith("math.");
			if ( qualified && member && !math ) continue;
			string name = qualified && math ? topic.Name.Substring(5) : topic.Name;
			if ( !(qualified && math ? topic.Key.Substring(5) : topic.Key).StartsWith(_word) ) continue;
			int first = -1;
			int count = 0;
			bool needsArgs = false;
			for ( int i=0; i<topic.Calls.Count; i++ )
			{
				var sig = topic.Calls[i];
				if ( math && (sig.Group!="Math" || context.Api.Resolve("math."+name,sig.Args)!=sig) ) continue;
				if ( vector && sig.Group!="Vector" ) continue;
				if ( instance && (sig.Args=="" || !sig.Args.StartsWith(context.Receiver)) ) continue;
				if ( first<0 ) first = i;
				if ( sig.Args.Length>(instance ? 1 : 0) ) needsArgs = true;
				count++;
			}
			if ( count==0 ) continue;
			var call = topic.Calls[first];
			string detail = call.Label(instance)+(count==1 ? "" : "   +"+(count-1));
			if ( math ) detail = owner+"."+name+detail.Substring(detail.IndexOf('('));
			Offer(name,detail,topic.Notes[first],name+(_parentheses ? "" : (needsArgs ? "(" : "()")));
		}
	}

	void Methods( SW2Compiler program )
	{
		foreach ( var method in program.Methods.Values )
		{
			if ( method.Name.StartsWith("On") || !method.Name.ToLower().StartsWith(_word) ) continue;
			Offer(method.Name,SW2Api.TypeName(method.Kind)+" "+method.Name+"("+string.Join(", ",method.Names)+")","Your method",
				method.Name+(_parentheses ? "" : method.Args=="" ? "()" : "("));
		}
	}
}
