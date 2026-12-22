// Signature key: function name + ":" + one tag per argument. The compiler,
// completions and reference browser share exactly this list.
public sealed class SW2Signature
{
	public string Name;
	public string Args;
	public string Result;
	public string Group;
	public string Extension;
	public string GraphicsOp;
	public int Cost;
	public bool DirectTrig;
	public int BaseCost => DirectTrig ? Cost : Cost*SW2Compiler.PriceScale;
	// Static qualifiers are case sensitive even though API names are not.
	public string DisplayName => Name.StartsWith("math.") ? "Math."+Name.Substring(5) : Name;
	public string Label( bool member = false )
	{
		string label = DisplayName + "(";
		int first = member ? 1 : 0;
		for ( int i = first; i < Args.Length; i++ )
			label += (i == first ? "" : ", ") + SW2Api.TypeName( Args.Substring( i, 1 ) );
		return label + ") → " + SW2Api.TypeName( Result );
	}
}

// Host callbacks have declarations, never callable entries. The compiler also
// accepts () when a program does not need the event arguments.
public sealed class SW2Event
{
	public string Name;
	public string Args;
	public string Parameters;
	public string Description;
	public string Declaration => "void "+Name+"("+Parameters+")";
}

public sealed class SW2Api
{
	const int Version = 19;
	int _version;
	static readonly List<SW2Api> Libraries = new List<SW2Api>();
	public Dictionary<string, SW2Signature> Entries = new Dictionary<string, SW2Signature>();
	public Dictionary<string, SW2Event> Events = new Dictionary<string, SW2Event>();
	void Event( string name, string args, string names, string description )
	{
		var handler = new SW2Event();
		handler.Name = name;
		handler.Args = args;
		handler.Description = description;
		handler.Parameters = "";
		var parameters = names.Split(' ');
		for ( int i=0; i<args.Length; i++ )
			handler.Parameters += (i==0 ? "" : ", ")+TypeName(args.Substring(i,1))+" "+parameters[i];
		Events.Add(name,handler);
	}
	public static string TypeName( string k )
	{
		switch ( k )
		{
			case "n": return "float";
			case "o": return "EgpObject";
			case "i": return "int[]";
			case "f": return "float[]";
			case "v": return "Vector3";
			case "2": return "Vector2";
			case "4": return "Vector4";
			case "s": return "string";
			case "e": return "Entity";
			case "w": return "Wirelink";
			case "r": return "Array";
			case "t": return "Table";
			case "q": return "Quaternion";
			case "m": return "Matrix";
			case "a": return "Angles";
			case "c": return "Complex";
			case "h": return "Ranger";
		}
		return "void";
	}
	public SW2Signature Resolve( string name, string args )
	{
		string key = name.ToLower() + ":" + args;
		if ( !Entries.ContainsKey( key ) && key.StartsWith( "math." ) )
		{
			key = key.Substring( 5 );
			if ( !Entries.ContainsKey(key) || Entries[key].Group != "Math" ) return null;
		}
		return Entries.ContainsKey( key ) ? Entries[key] : null;
	}
	void Add( string names, string args, string result, string group, int cost = 1 )
	{
		foreach ( var name in names.Split( ' ' ) )
		{
			var sig = new SW2Signature();
			sig.Name = name;
			sig.Args = args;
			sig.Result = result;
			sig.Group = group;
			sig.Cost = cost;
			string key = name.ToLower();
			sig.Extension = group=="Spawn" && key.StartsWith("holo") ? "ext_Holo" : "ext_"+group;
			sig.DirectTrig = group=="Math" && args=="n" &&
				(key=="sin" || key=="cos" || key=="sinr" || key=="cosr" || key=="math.sin" || key=="math.cos");
			Entries.Add( name.ToLower() + ":" + args, sig );
		}
	}
	// Object receivers share the screen dispatcher and its ownership checks.
	void ObjectMethod( string name, string args, string op, string result )
	{
		Add(name,"o"+args,result,"Graphics",op=="Modify"?128:16);
		Resolve(name,"o"+args).GraphicsOp="egp"+op;
	}
	public static SW2Api Library()
	{
		if ( Libraries.Count == 0 || Libraries[0]._version != Version )
		{
			var lib = new SW2Api();
			lib.Define();
			lib._version = Version;
			Libraries.Clear();
			Libraries.Add( lib );
		}
		return Libraries[0];
	}
	void Define()
	{
		Event("OnStart","","","Runs once on the first running step after placement, upload or restart. Initialize state and timers here.");
		Event("OnTick","","","Runs at the end of each running fixed step. Call RunOnTick(0) to disable it.");
		Event("OnInput","s","name","Runs for each changed input. The name identifies the port. Use Rising(name) or Falling(name) to detect edges.");
		Event("OnInterval","","","Runs repeatedly after Interval(milliseconds) sets a positive delay.");
		Event("OnTimer","s","name","Runs when a named timer expires. The name identifies which timer fired.");
		Event("OnStop","","","Runs before a healthy program is replaced, restarted or disabled. Release program state here.");
		Event("OnUse","e","player","Runs when a nearby player uses the chip and the host confirms their aim.");
		Event("OnTouch","e","other","Runs when a collider enters the chip trigger, up to eight entries per step.");
		Event("OnKey","s","action","Runs when the chip creator presses a supported input action.");
		Event("OnDamage","n","amount","Reports health lost by the supporting prop since the previous sample.");
		Event("OnPlayerConnect","e","player","Reports a new player in the half-second connection sample.");
		Event("OnPlayerDisconnect","e","player","Reports a player who left. Their entity may already be invalid.");
		Event("OnSpawn","e","player","Runs when a player spawns.");
		Event("OnDeath","e","player","Runs when a player dies. Use lastDeathAttacker() and lastDeathInflictor() for details.");
		Event("OnPlayerDamage","en","player amount","Reports a player and the damage they took.");
		Event("OnJump","e","player","Runs when a player jumps.");
		Event("OnLand","en","player distance","Reports the landing player and fall distance.");
		Event("OnSignal","sn","name value","Receives a named number from a chip with the same owner.");
		Event("OnDataSignal","s","name","Receives a typed message. Check dsGetType() and read it with the matching getter, such as dsGetVector().");
		Event("OnRemote","e","sender","Receives a remote event from another chip. Read its table with dsGetTable().");
		Event("OnFile","sn","name status","Reports a load, write or append. Status is 1 on success, -1 if missing or -2 if full. Use fileRead() after a load.");
		Event("OnFileList","sn","prefix status","Reports a completed file listing. Use fileReadList() for names matching the prefix.");
		Event("OnEgpHudConnect","wen","screen player connected","Reports a HUD viewer joining (1) or leaving (0). Filter by screen to watch one HUD.");
		Event("OnEgpQueue","","","Runs after a subscribed Graphics Screen publishes changes. Subscribe with Display.egpRunOnQueue(1).");

		Add( "min max", "nnnn", "n", "Math" );
		Add( "isFinite", "n", "n", "Math" );
		Add( "ang Angles", "n", "a", "Vector" );
		Add( "vec4 Vector4", "", "4", "Vector" );
		Add( "vec4 Vector4", "vn", "4", "Vector" );
		Add( "vec Vector3", "4", "v", "Vector" );
		Add( "vec2 Vector2", "4", "2", "Vector" );
		Add( "vec Vector3", "a", "v", "Vector" );
		Add( "cross", "22", "n", "Vector" );
		Add( "toAngle", "2", "a", "Vector" );
		Add( "toAngle", "vv", "a", "Vector" );
		Add( "rotate", "vnnn", "v", "Vector" );
		Add( "rotateAroundAxis", "vvn", "v", "Vector" );
		Add( "rotateAroundAxis", "avn", "a", "Vector" );
		Add( "hsv2rgb rgb2hsv rgb2hsl hsl2rgb", "nnn", "v", "Vector" );
		foreach ( var kind in "v 2 4 a".Split(' ') )
		{
			Add( "min max mod",kind+kind,kind,"Vector" );
			Add( "round ceil floor mod",kind+"n",kind,"Vector" );
			Add( "toRad toDeg",kind,kind,"Vector" );
			Add( "inrange",kind+kind+kind,"n","Vector" );
			Add( "mix lerp",kind+kind+"n",kind,"Vector" );
			Add( "clamp",kind+"nn",kind,"Vector" );
			if ( kind == "a" ) continue;
			string rand = kind == "v" ? "randvec" : "randvec"+kind;
			Add( rand,"nn",kind,"Vector" );
			Add( rand,kind+kind,kind,"Vector" );
		}
		Add( "comp Complex", "", "c", "Algebra" );
		Add( "comp Complex i csqrt", "n", "c", "Algebra" );
		Add( "sqrt log2 log10 sin cos tan cot sec csc sinh cosh tanh coth sech csch asin acos atan", "c", "c", "Algebra", 6 );
		Add( "quat Quaternion", "", "q", "Algebra" );
		Add( "quat Quaternion qi qj qk", "n", "q", "Algebra" );
		Add( "quat Quaternion", "c", "q", "Algebra" );
		Add( "quat Quaternion", "vv", "q", "Algebra" );
		Add( "qRotation", "v", "q", "Algebra" );
		Add( "log exp", "q", "q", "Algebra", 6 );
		Add( "setRow setColumn", "mnnnn", "m", "Algebra" );
		Add( "setDiagonal", "mnnn", "m", "Algebra" );
		Add( "pi e random", "", "n", "Math" );
		Add( "abs ceil ceiling floor round int trunc frac sign sqrt cbrt exp log ln log2 log10 toRad toDeg finite isinf isnan factorial random randint", "n", "n", "Math" );
		Add( "sin cos tan cot sec csc asin acos atan sinh cosh tanh coth sech csch sinr cosr tanr cotr secr cscr asinr acosr atanr sinhr coshr tanhr cothr sechr cschr math.Sin math.Cos math.Tan math.Asin math.Acos math.Atan math.Sinh math.Cosh math.Tanh", "n", "n", "Math" );
		Add( "atan atan2 atanr atan2r math.Atan2 min max pow root log mod round ceil floor wrap random randint", "nn", "n", "Math" );
		Add( "clamp inrange lerp mix math.Lerp min max", "nnn", "n", "Math" );
		Add( "remap", "nnnnn", "n", "Math" );
		Add( "bOr bXor bAnd bShl bShr bShar bRol bRor", "nn", "n", "Bits" );
		Add( "bNot bSwap bToBit", "n", "n", "Bits" );
		Add( "bToHex", "n", "s", "Bits" );
		Add( "vec Vector3", "", "v", "Vector" );
		Add( "vec Vector3", "n", "v", "Vector" );
		Add( "vec Vector3", "nnn", "v", "Vector" );
		Add( "vec Vector3", "2n", "v", "Vector" );
		Add( "vec2 Vector2", "", "2", "Vector" );
		Add( "vec2 Vector2", "n", "2", "Vector" );
		Add( "vec2 Vector2", "nn", "2", "Vector" );
		Add( "vec2 Vector2", "v", "2", "Vector" );
		Add( "vec4 Vector4", "nnnn", "4", "Vector" );
		Add( "ang Angles", "", "a", "Vector" );
		Add( "ang Angles", "v", "a", "Vector" );
		Add( "ang Angles", "nnn", "a", "Vector" );
		Add( "angnorm", "n", "n", "Vector" );
		Add( "angnorm", "a", "a", "Vector" );
		Add( "pitch yaw roll", "a", "n", "Vector" );
		Add( "setPitch setYaw setRoll", "an", "a", "Vector" );
		Add( "cross", "vv", "v", "Vector" );
		Add( "rotate", "va", "v", "Vector" );
		Add( "rotate", "2n", "2", "Vector" );
		Add( "toAngle", "v", "a", "Vector" );
		Add( "forward right up", "a", "v", "Vector" );
		Add( "bearing elevation", "vav", "n", "Vector" );
		Add( "heading", "vav", "a", "Vector" );
		Add( "randvec", "", "v", "Vector" );
		Add( "randvec2", "", "2", "Vector" );
		Add( "randvec4", "", "4", "Vector" );
		Add( "rgb2hsv hsv2rgb rgb2hsl hsl2rgb", "v", "v", "Vector" );
		Add( "rgb2digi", "v", "n", "Vector" );
		foreach ( string k in new List<string> { "v", "2", "4", "a", "c", "q" } )
		{
			Add( "x y length length2 abs", k, "n", "Vector" );
			Add( "setX setY", k+"n", k, "Vector" );
			if ( k != "2" && k != "c" )
			{
				Add( "z", k, "n", "Vector" );
				Add( "setZ", k+"n", k, "Vector" );
			}
			if ( k == "4" || k == "q" )
			{
				Add( "w", k, "n", "Vector" );
				Add( "setW", k+"n", k, "Vector" );
			}
			Add( "normalized normal ceil floor round positive shiftL shiftR", k, k, "Vector" );
			Add( "dot distance distance2", k+k, "n", "Vector" );
			Add( "minVec maxVec", k+k, k, "Vector" );
			Add( "mix lerp", "n"+k+k, k, "Vector" );
			Add( "clamp", k+k+k, k, "Vector" );
		}
		Add( "comp Complex", "nn", "c", "Algebra" );
		Add( "i", "", "c", "Algebra" );
		Add( "real imag arg", "c", "n", "Algebra" );
		Add( "conj exp log csqrt", "c", "c", "Algebra" );
		Add( "quat Quaternion", "nnnn", "q", "Algebra" );
		Add( "quat Quaternion", "a", "q", "Algebra" );
		Add( "quat Quaternion", "v", "q", "Algebra" );
		Add( "qi qj qk", "", "q", "Algebra" );
		Add( "real i j k rotationAngle", "q", "n", "Algebra" );
		Add( "conj inv", "q", "q", "Algebra" );
		Add( "vec rotationAxis rotationVector forward right up", "q", "v", "Algebra" );
		Add( "toAngle", "q", "a", "Algebra" );
		Add( "qRotation", "vn", "q", "Algebra" );
		Add( "nlerp slerp", "qqn", "q", "Algebra" );
		Add( "identity matrix", "", "m", "Algebra" );
		Add( "matrix", "nnnnnnnnn", "m", "Algebra" );
		Add( "matrix", "vvv", "m", "Algebra" );
		Add( "matrix", "a", "m", "Algebra" );
		Add( "matrix", "q", "m", "Algebra" );
		Add( "trace det", "m", "n", "Algebra" );
		Add( "transpose adj inverseA", "m", "m", "Algebra" );
		Add( "element", "mnn", "n", "Algebra" );
		Add( "setElement", "mnnn", "m", "Algebra" );
		Add( "row column", "mn", "v", "Algebra" );
		Add( "diagonal", "m", "v", "Algebra" );
		Add( "setDiagonal", "mv", "m", "Algebra" );
		Add( "setRow setColumn", "mnv", "m", "Algebra" );
		Add( "swapRows swapColumns", "mnn", "m", "Algebra" );
		Add( "outerProduct", "vv", "m", "Algebra" );
		Add( "upper lower trim trimLeft trimRight reverse toUpper toLower", "s", "s", "Text", 5 );
		Add( "length toNumber toByte", "s", "n", "Text" );
		Add( "left right sub substring repeat", "sn", "s", "Text", 5 );
		Add( "substring sub", "snn", "s", "Text", 5 );
		Add( "find indexOf contains startsWith endsWith", "ss", "n", "Text", 5 );
		Add( "replace", "sss", "s", "Text", 12 );
		Add( "explode split", "ss", "r", "Text", 12 );
		Add( "toByte", "sn", "n", "Text" );
		Add( "toString", "nn", "s", "Text" );
		Add( "toNumber", "sn", "n", "Text" );
		Add( "concat", "r", "s", "Collections", 12 );
		Add( "concat", "t", "s", "Collections", 12 );
		Add( "concat", "ts", "s", "Collections", 12 );
		foreach ( var kind in "r t".Split(' ') )
		{
			Add( "concat", kind+"n", "s", "Collections", 12 );
			Add( "concat", kind+"nn", "s", "Collections", 12 );
			Add( "concat", kind+"sn", "s", "Collections", 12 );
			Add( "concat", kind+"snn", "s", "Collections", 12 );
		}
		Add( "sum average min max minIndex maxIndex pop shift", "t", "n", "Collections", 5 );
		Add( "exists unset remove", "tn", "n", "Collections", 5 );
		Add( "toTable", "t", "t", "Collections", 8 );
		Add( "inputClk", "", "n", "Core" );
		Add( "assert assertSoft", "n", "-", "Core" );
		Add( "perf", "n", "n", "Core" );
		Add( "bToHex", "nn", "s", "Bits" );
		Add( "date dateUTC", "n", "t", "Core", 8 );
		Add( "toChar", "n", "s", "Text" );
		Add( "jsonEncode", "r", "s", "Text", 40 );
		Add( "jsonEncode", "t", "s", "Text", 40 );
		Add( "jsonDecode jsonDecodeTable", "s", "t", "Text", 60 );
		Add( "jsonDecodeArray", "s", "r", "Text", 60 );
		Add( "jsonError", "", "s", "Text" );
		Add( "array", "", "r", "Collections" );
		Add( "table", "", "t", "Collections" );
		string nums = "";
		for ( int i = 0; i < 12; i++ )
		{
			nums += "n";
			Add( "array", nums, "r", "Collections" );
		}
		foreach ( string k in new List<string> { "n","s","2","v","4","a","q","e","h","m","c","w","r","t" } )
		{
			Add( "toString type", k, "s", "Text" );
			Add( "print hint setOverlayText", k, "-", "Core", 8 );
			if ( k == "r" || k == "t" ) continue;
			string suffix = TypeName( k );
			if ( k == "n" ) suffix = "Number";
			if ( k == "v" ) suffix = "Vector";
			Add( "push"+suffix+" push add", "r"+k, "-", "Collections", 3 );
			Add( "get"+suffix, "rn", k, "Collections" );
			Add( "set"+suffix, "ts"+k, "-", "Collections", 3 );
			Add( "get"+suffix, "ts", k, "Collections" );
			Add( "set"+suffix+" set", "rn"+k, "-", "Collections", 3 );
			Add( "insert"+suffix+" insert", "rn"+k, "-", "Collections", 6 );
			Add( "set", "ts"+k, "-", "Collections", 3 );
			Add( "unshift"+suffix+" unshift", "r"+k, "-", "Collections", 6 );
			Add( "pop"+suffix+" shift"+suffix, "r", k, "Collections", 3 );
			Add( "indexOf", "r"+k, "n", "Collections", 5 );
			Add( "gSet"+suffix, "ss"+k, "-", "Signal", 5 );
			Add( "gGet"+suffix, "ss", k, "Signal", 5 );
			if ( k != "s" && k != "n" && k != "v" )
			{
				Add( "gSet"+suffix, "s"+k, "-", "Signal", 5 );
				Add( "gGet"+suffix, "s", k, "Signal", 5 );
			}
		}
		Add( "count ncount length sum average min max minIndex maxIndex", "r", "n", "Collections", 5 );
		Add( "count ncount", "t", "n", "Collections" );
		Add( "toArray typeidsArray", "t", "r", "Collections", 8 );
		Add( "toTable", "r", "t", "Collections", 8 );
		Add( "typeids flip invert", "t", "t", "Collections", 8 );
		Add( "merge difference intersect", "tt", "t", "Collections", 8 );
		Add( "merge", "rr", "r", "Collections", 8 );
		Add( "clipToTypeid clipFromTypeid", "ts", "t", "Collections", 8 );
		Add( "index toUnicodeByte", "sn", "n", "Text" );
		Add( "toUnicodeByte unicodeLength", "s", "n", "Text" );
		Add( "toUnicodeChar", "n", "s", "Text" );
		Add( "find indexOf", "ssn", "n", "Text", 5 );
		Add( "fileLoad fileList", "s", "n", "Storage", 40 );
		Add( "fileWrite fileAppend", "ss", "n", "Storage", 80 );
		Add( "fileCanLoad fileCanWrite fileCanList fileLoadQueued fileWriteQueued fileListQueued fileLoading fileLoadingList fileStatus fileClk fileListClk fileMaxSize", "", "n", "Storage" );
		Add( "fileClk fileListClk", "s", "n", "Storage" );
		Add( "fileName fileRead", "", "s", "Storage" );
		Add( "fileReadList", "", "r", "Storage", 20 );
		Add( "fileListTable", "", "t", "Storage", 20 );
		Add( "runOnFile", "n", "-", "Storage" );
		Add( "useClk keyClk keyClkPressed playerConnectClk playerDisconnectClk tick", "", "n", "Core" );
		Add( "keyClkPressedBind", "", "s", "Core" );
		Add( "chipUsed lastConnectedPlayer lastDisconnectedPlayer", "", "e", "Core" );
		Add( "toUnit fromUnit", "sn", "n", "Text" );
		Add( "convertUnit", "ssn", "n", "Text" );
		Add( "time", "", "n", "Core" );
		Add( "date dateUTC", "", "t", "Core", 8 );
		Add( "gDelete", "s", "-", "Signal" );
		Add( "gDelete", "ss", "-", "Signal" );
		Add( "gDeleteAll gResetGroup", "", "-", "Signal" );
		Add( "gDeleteAll", "s", "-", "Signal" );
		Add( "keys values", "t", "r", "Collections", 10 );
		Add( "clear", "r", "-", "Collections" );
		Add( "clear", "t", "-", "Collections" );
		Add( "exists unset remove", "rn", "n", "Collections" );
		Add( "exists unset remove", "ts", "n", "Collections" );
		Add( "pop shift", "r", "n", "Collections" );
		Add( "concat", "rs", "s", "Collections", 12 );
		Add( "clone copy", "r", "r", "Collections", 10 );
		Add( "clone copy", "t", "t", "Collections", 10 );
		Add( "first tickClk tickInterval tickRealInterval curtime realtime systime ops opcounter maxquota hardQuota softQuota minquota perf last removing isStrict", "", "n", "Core" );
		Add( "inputClk changed rising falling connected", "s", "n", "Core" );
		Add( "delta", "s", "n", "Core" );
		Add( "inputClkName getName", "", "s", "Core" );
		Add( "assert assertSoft", "ns", "-", "Core" );
		Add( "error setName", "s", "-", "Core" );
		Add( "reset exit", "", "-", "Core" );
		Add( "interval runOnTick", "n", "-", "Time" );
		Add( "timer", "sn", "-", "Time" );
		Add( "timer timerAdjust", "snn", "-", "Time" );
		Add( "timerSetDelay timerSetReps", "sn", "-", "Time" );
		Add( "stoptimer timerRemove timerStop timerRestart timerPause timerResume timerToggle", "s", "-", "Time" );
		Add( "timerExists timerTimeLeft timerRepsLeft timerGetReps timerGetDelay clk", "s", "n", "Time" );
		Add( "clk", "", "n", "Time" );
		Add( "clkName", "", "s", "Time" );
		Add( "stopAllTimers", "", "-", "Time" );
		Add( "getTimers", "", "r", "Time" );
		World();
	}

	void World()
	{
		Add( "deathClk spawnClk lastDeathTime lastSpawnTime","","n","Player" );
		Add( "lastDeathVictim lastDeathAttacker lastDeathInflictor lastSpawnedPlayer","","e","Player" );
		Add( "npcGoWalk npcGoRun npcFace", "ev", "n", "NPC", 64 );
		Add( "npcStop", "e", "n", "NPC", 24 );
		Add( "getName", "e", "s", "Entity" );
		Add( "toWorld toLocal", "ea", "a", "Entity" );
		Add( "heading", "ev", "a", "Entity" );
		Add( "bearing elevation", "ev", "n", "Entity" );
		Add( "quat", "e", "q", "Entity" );
		Add( "matrix", "e", "m", "Entity" );
		Add( "applyForce applyTorque", "v", "n", "Physics", 20 );
		Add( "applyAngForce", "a", "n", "Physics", 20 );
		Add( "applyAngForce", "ea", "n", "Physics", 20 );
		Add( "applyOffsetForce", "vv", "n", "Physics", 20 );
		Add( "setMass", "n", "n", "Physics", 20 );
		Add( "setColor", "nnn", "n", "Physics", 20 );
		Add( "setColor", "ennn", "n", "Physics", 20 );
		Add( "setColor", "ennnn", "n", "Physics", 20 );
		Add( "setColor", "evn", "n", "Physics", 20 );
		Add( "holoColor", "nvn", "-", "Spawn", 8 );
		Add( "holoParent", "nn", "-", "Spawn", 8 );
		Add( "holoCreate", "nvva4", "e", "Spawn", 200 );
		Add( "holoCreate", "nvva4s", "e", "Spawn", 200 );
		Add( "pos", "h", "v", "Trace" );
		Add( "findToTable", "", "t", "Find", 32 );
		Add( "signalClk", "", "n", "Signal" );
		Add( "findUpdateRate", "", "n", "Find" );
		foreach ( var action in "findExclude findAllow findInclude findDisallow".Split(' ') )
		{
			Add( action+"Entity "+action+"Player "+action+"PlayerProps","e","-","Find",4 );
			Add( action+"Entities","r","-","Find",64 );
			Add( action+"Model "+action+"Class","s","-","Find",4 );
		}
		foreach ( var group in "Black White".Split(' ') )
		{
			foreach ( var name in "List EntityList PlayerPropList ModelList ClassList".Split(' ') )
				Add("findClear"+group+name,"","-","Find",8);
		}
		Add( "findClipToEntities findClipFromEntities", "r", "n", "Find", 80 );
		Add( "findClipToPlayerProps findClipFromPlayerProps", "e", "n", "Find", 64 );
		Add( "findClipToRegion", "vv", "n", "Find", 32 );
		Add( "isNPC isWeapon isRagdoll isCrouch inNoclip frags deaths ping velGroundSpeed getForwardSpeed getSideSpeed getUpSpeed surfaceArea boneCount", "e", "n", "Entity", 4 );
		Add( "children getConnectedEntities weapons bones", "e", "r", "Entity", 64 );
		Add( "getConnectedEntities", "er", "r", "Entity", 64 );
		string filters = "e";
		for ( int i=1; i<12; i++ )
		{
			filters += "s";
			Add( "getConnectedEntities", filters, "r", "Entity", 64 );
		}
		Add( "getClass", "e", "s", "Entity" );
		Add( "getBoneName", "en", "s", "Entity" );
		Add( "bone", "en", "e", "Entity" );
		Add( "weapon", "e", "e", "Entity" );
		Add( "weapon", "es", "e", "Entity", 12 );
		Add( "hasWeapon", "es", "n", "Entity", 12 );
		Add( "clip1 clip2 clip1Size ammoCount", "e", "n", "Entity" );
		Add( "eyeAnglesVehicle", "e", "a", "Entity" );
		Add( "getColor4", "e", "4", "Entity" );
		Add( "setColor", "e4", "n", "Physics", 20 );
		Add( "propSleep propDrag setDrag", "en", "n", "Physics", 20 );
		Add( "setVelocityInstant propSetVelocityInstant setAngVelocityInstant propSetAngVelocityInstant setLocalPos", "ev", "n", "Physics", 20 );
		Add( "setLocalAng", "ea", "n", "Physics", 20 );
		Add( "holoAmount holoMaxAmount", "", "n", "Spawn" );
		Add( "holoLocalPos holoScaleUnits", "nv", "-", "Spawn", 8 );
		Add( "holoLocalPos holoScaleUnits", "n", "v", "Spawn" );
		Add( "holoLocalAng", "na", "-", "Spawn" );
		Add( "holoLocalAng", "n", "a", "Spawn" );
		Add( "holoColor", "n4", "-", "Spawn" );
		Add( "holoCreate", "nvv", "e", "Spawn", 200 );
		Add( "holoCreate", "nvva", "e", "Spawn", 200 );
		Add( "holoReset", "n", "-", "Spawn", 8 );
		Add( "holoModelList", "", "r", "Spawn" );
		Add( "rangerHull", "nv", "h", "Trace", 60 );
		Add( "rangerAngleHull", "nnnv", "h", "Trace", 60 );
		Add( "rangerOffsetHull", "nvvv", "h", "Trace", 60 );
		Add( "rangerIgnoreWorld rangerPersist rangerHitEntities", "n", "-", "Trace" );
		Add( "noranger", "", "h", "Trace" );
		Add( "entity owner noentity player", "", "e", "Entity" );
		Add( "entity player", "n", "e", "Entity", 32 );
		Add( "owner parent driver vehicle aimEntity", "e", "e", "Entity" );
		Add( "name typeName model steamID steamID64 id", "e", "s", "Entity" );
		Add( "isPlayer isValid isValidPhysics isVehicle inVehicle isFrozen isAsleep isWorld isUnderWater isOnGround isAlive isGravityEnabled canTool canPhysgun health maxHealth mass getModelScale height radius volume getAlpha", "e", "n", "Entity" );
		Add( "pos forward right up vel velL angVelVector massCenter massCenterL inertia eye shootPos aimPos aimNormal getColor boxCenter boxSize boxMin boxMax aabbWorldMin aabbWorldMax aabbWorldSize", "e", "v", "Entity" );
		Add( "angles angVel eyeAngles", "e", "a", "Entity" );
		Add( "toWorld toLocal toWorldAxis toLocalAxis velAtPoint nearestPoint", "ev", "v", "Entity" );
		Add( "distance distance2", "ee", "n", "Entity" );
		Add( "toWorld toLocal", "vva", "v", "Entity" );
		Add( "setMass propFreeze propGravity propDraw setAlpha", "en", "n", "Physics", 20 );
		Add( "applyForce applyTorque applyAngForce propSetVelocity setVelocity setAngVelocity propSetAngVelocity setColor setPos", "ev", "n", "Physics", 20 );
		Add( "setAng", "ea", "n", "Physics", 20 );
		Add( "applyOffsetForce", "evv", "n", "Physics", 20 );
		Add( "weld axis ballsocket rope", "ee", "n", "Physics", 120 );
		Add( "hasConstraints isConstrained", "e", "n", "Physics" );
		Add( "hasConstraints", "es", "n", "Physics", 5 );
		Add( "isWeldedTo isConstrainedTo", "e", "e", "Physics", 5 );
		Add( "isWeldedTo isConstrainedTo", "en", "e", "Physics", 5 );
		Add( "isConstrainedTo", "es", "e", "Physics", 5 );
		Add( "isConstrainedTo", "esn", "e", "Physics", 5 );
		Add( "getConstraints", "e", "r", "Physics", 20 );
		Add( "constraintBreak isConstrainedTo", "ee", "n", "Physics", 30 );
		Add( "propSpawn", "svan", "e", "Spawn", 300 );
		Add( "propDelete", "e", "n", "Spawn", 60 );
		Add( "propCanCreate holoCanCreate holoRemainingSpawns", "", "n", "Spawn" );
		Add( "propDeleteAll holoDeleteAll", "", "-", "Spawn", 200 );
		Add( "holoCreate", "n", "e", "Spawn", 200 );
		Add( "holoCreate", "nv", "e", "Spawn", 200 );
		Add( "holoCreate", "nvvav", "e", "Spawn", 200 );
		Add( "holoCreate", "nvvavs", "e", "Spawn", 200 );
		Add( "holoDelete", "n", "-", "Spawn", 32 );
		Add( "holoEntity", "n", "e", "Spawn" );
		Add( "holoPos holoScale holoColor", "nv", "-", "Spawn", 8 );
		Add( "holoPos holoScale holoColor", "n", "v", "Spawn" );
		Add( "holoAng", "na", "-", "Spawn" );
		Add( "holoAng", "n", "a", "Spawn" );
		Add( "holoAlpha holoVisible", "nn", "-", "Spawn" );
		Add( "holoModel", "ns", "-", "Spawn", 12 );
		Add( "holoModel", "n", "s", "Spawn" );
		Add( "holoParent", "ne", "-", "Spawn" );
		Add( "holoUnparent", "n", "-", "Spawn" );
		Add( "soundPlay", "nns", "-", "Sound", 48 );
		Add( "soundVolume soundPitch", "nn", "-", "Sound" );
		Add( "soundStop", "n", "-", "Sound" );
		Add( "soundPurge", "", "-", "Sound" );
		Add( "soundPlaying", "n", "n", "Sound" );
		Add( "hostname map gamemode", "", "s", "Server" );
		Add( "maxPlayers numPlayers isSinglePlayer isDedicated gravity", "", "n", "Server" );
		Add( "players", "", "r", "Server", 32 );
		Add( "keyForward keyLeft keyRight keyBack keyUse keyJump keyDuck keySprint keyWalk keyAttack1 keyAttack2 keyReload", "e", "n", "Server" );
		Add( "keyPressed", "es", "n", "Server" );
		Add( "findInSphere", "vn", "n", "Find", 160 );
		Add( "findInBox", "vv", "n", "Find", 160 );
		Add( "findInCone", "vvnn", "n", "Find", 160 );
		Add( "findByName findByClass findByModel", "s", "n", "Find", 200 );
		Add( "findPlayerByName findPlayerBySteamID64", "s", "e", "Find", 32 );
		Add( "findCount findMax findCanQuery", "", "n", "Find" );
		Add( "findResult", "n", "e", "Find" );
		Add( "findClosest", "v", "e", "Find", 24 );
		Add( "findToArray", "", "r", "Find", 32 );
		Add( "findSortByDistance", "v", "n", "Find", 64 );
		Add( "findClipToSphere findClipFromSphere", "vn", "n", "Find", 20 );
		Add( "findClipToBox findClipFromBox", "vv", "n", "Find", 20 );
		Add( "findClipToName findClipFromName findClipToClass findClipFromClass findClipToModel findClipFromModel", "s", "n", "Find", 20 );
		Add( "findClipToEntity findClipFromEntity", "e", "n", "Find", 20 );
		Add( "ranger", "n", "h", "Trace", 40 );
		Add( "rangerOffset", "vv", "h", "Trace", 40 );
		Add( "rangerOffset", "nvv", "h", "Trace", 40 );
		Add( "rangerAngle", "nnn", "h", "Trace", 40 );
		Add( "rangerOffsetHull", "vvv", "h", "Trace", 60 );
		Add( "eyeTrace", "e", "h", "Trace", 40 );
		Add( "hit hitWorld hitSky fraction distance startSolid", "h", "n", "Trace" );
		Add( "position hitNormal hitPos", "h", "v", "Trace" );
		Add( "entity hitEntity", "h", "e", "Trace" );
		Add( "rangerFilter", "e", "-", "Trace" );
		Add( "rangerReset", "", "-", "Trace" );
		Add( "wirelink", "e", "w", "Wire" );
		Add( "wirelink", "", "w", "Wire" );
		Add( "getWireInputs getWireOutputs", "e", "r", "Wire", 24 );
		Add( "ioInputEntity", "s", "e", "Wire", 4 );
		Add( "ioOutputEntities", "s", "r", "Wire", 32 );
		Add( "ioGetInput", "s", "n", "Wire" );
		Add( "ioSetOutput", "sn", "n", "Wire" );
		Add( "createWirelink", "e", "w", "Wire" );
		Add( "nowirelink", "", "w", "Wire" );
		Add( "entity", "w", "e", "Wire" );
		Add( "isHiSpeed isValid", "w", "n", "Wire" );
		Add( "readCell", "wn", "n", "Wire", 4 );
		Add( "writeCell", "wnn", "n", "Wire", 8 );
		Add( "readArray", "wnn", "r", "Wire", 32 );
		Add( "length", "i", "n", "Buffers" );
		Add( "length", "f", "n", "Buffers" );
		Add( "randomize", "inn", "-", "Buffers", 16 );
		Add( "writePixels", "wi", "n", "Wire", 64 );
		Add( "writeArray", "wni", "n", "Wire", 32 );
		Add( "writeArray", "wnf", "n", "Wire", 32 );
		Add( "writeArray", "wnr", "n", "Wire", 32 );
		Add( "readString", "wn", "s", "Wire", 32 );
		Add( "writeString writeUnicodeString", "wns", "n", "Wire", 32 );
		Add( "inputs outputs", "w", "r", "Wire", 24 );
		Add( "hasInput hasOutput readOutput", "ws", "n", "Wire" );
		Add( "inputType outputType", "ws", "s", "Wire" );
		Add( "writeInput", "wsn", "n", "Wire", 12 );
		Add( "createWire", "eses", "n", "Wire", 150 );
		Add( "deleteWire", "es", "n", "Wire", 80 );
		Add("egpBox egpBoxOutline egpLine egpCircle egpCircleOutline egpRoundedBox egpRoundedBoxOutline egpWedge egpWedgeOutline","wn22","o","Graphics",8);
		Add("egpTriangle egpTriangleOutline","wn222","o","Graphics",10);
		Add("egp3DTracker","wnv","o","Graphics",12);
		Add("egp3DTracker","wnvn","o","Graphics",12);
		Add("egpText","wns2","o","Graphics",12);
		Add("egpTextLayout","wns22","o","Graphics",16);
		Add("egpObject","wn","o","Graphics");
		Add("egpCopy","wnn","o","Graphics",32);
		Add("egpPoly egpPolyOutline egpLineStrip","wnr","o","Graphics",12);
		Add("egpAddVertices","wnr","-","Graphics",12);
		string points="";
		for ( int i=1; i<=10; i++ )
		{
			points+="2";
			if ( i>=2 ) ObjectMethod("setVertices",points,"SetVertices","-");
			Add("array",points,"r","Collections");
			if ( i>=2 ) Add("egpLineStrip","wn"+points,"o","Graphics",8+i);
			if ( i>=3 ) Add("egpPoly egpPolyOutline","wn"+points,"o","Graphics",8+i);
		}
		Add("egpSetText egpFont egpMaterial","wns","-","Graphics",8);
		Add("egpFont","wnsn","-","Graphics",8);
		Add("egpMaterialFromScreen egpParent","wne","-","Graphics",12);
		Add("egpAlign","wnnn","-","Graphics",8);
		Add("egpAngle","wn22n","-","Graphics",8);
		Add("egpAlpha egpRadius egpOrder egpAngle egpSize egpOrderAbove egpOrderBelow egpFidelity egpParent egpAlign egpFiltering","wnn","-","Graphics",8);
		Add("egpAlpha egpRadius egpOrder egpAngle egpSizeNum egpFidelity egpParent egpHasObject","wn","n","Graphics");
		Add("egpTrackerParent","wn","e","Graphics");
		Add("egpMaterial egpObjectType","wn","s","Graphics");
		Add("egpObjectIndexes egpObjectTypes egpConnectedUsers","w","r","Graphics",32);
		Add("egpVertices egpGlobalVertices","wn","r","Graphics",32);
		Add("egpObjectContainsPoint","wn2","n","Graphics",16);
		Add("egpSize egpPos","wn","2","Graphics");
		Add("egpColor egpGlobalPos","wn","v","Graphics");
		Add("egpColor4","wn","4","Graphics");
		Add("egpColor","wn4","-","Graphics",8);
		Add("egpColor","wnnnn","-","Graphics",8);
		Add("egpColor","wnnnnn","-","Graphics",8);
		Add("egpColor egpPos","wnv","-","Graphics",8);
		Add("egpSize egpPos","wn2","-","Graphics",8);
		Add("egpRemove egpUnParent egpParentToCursor egpDrawTopLeft egpGlobalFiltering egpHudEnable egpRunOnQueue","wn","-","Graphics",8);
		Add("egpClear egpHudToggle","w","-","Graphics",16);
		Add("egpSaveFrame egpLoadFrame","ws","-","Graphics",96);
		Add("egpSaveFrame egpLoadFrame","wn","-","Graphics",96);
		Add("egpResolution egpScale","w22","-","Graphics",8);
		Add("egpOrigin egpSize","w","2","Graphics");
		Add("egpCursor","we","2","Graphics",12);
		Add("egpToWorld","w2","v","Graphics",8);
		Add("egpScrW egpScrH","e","n","Graphics");
		Add("egpScrSize","e","2","Graphics");
		Add("egpScrSize","","2","Graphics");
		Add("egpNumObjects","w","n","Graphics");
		Add("egpMaxObjects egpScrW egpScrH egpMaxUmsgPerSecond egpBytesLeft egpCanSendUmsg egpQueue egpClearQueue egpQueueClk","","n","Graphics",4);
		Add("egpQueueClk","w","n","Graphics");
		Add("egpQueueClk egpQueueClkPly","e","n","Graphics");
		Add("egpQueueScreen egpQueuePlayer","","e","Graphics");
		Add("egpQueueScreenWirelink","","w","Graphics");
		Add("egpHasObject","wo","n","Graphics");
		Add("egpRemove","wo","-","Graphics",8);
		Add("egpCopy","wno","o","Graphics",32);
		Add("noEgpObject","","o","Graphics");
		ObjectMethod("setOrder","n","Order","-");
		ObjectMethod("getOrder","","Order","n");
		ObjectMethod("setOrderAbove","o","OrderAbove","-");
		ObjectMethod("setOrderBelow","o","OrderBelow","-");
		ObjectMethod("setText","s","SetText","-");
		ObjectMethod("setText","ssn","SetText","-");
		ObjectMethod("setAlign","n","Align","-");
		ObjectMethod("setAlign","nn","Align","-");
		ObjectMethod("setFiltering","n","Filtering","-");
		ObjectMethod("setFont","s","Font","-");
		ObjectMethod("setFont","sn","Font","-");
		ObjectMethod("setPos","v","Pos","-");
		ObjectMethod("setSize","2","Size","-");
		ObjectMethod("setSize","nn","Size","-");
		ObjectMethod("setSize","n","Size","-");
		ObjectMethod("setPos","2","Pos","-");
		ObjectMethod("setPos","nn","Pos","-");
		ObjectMethod("setPos","nnnn","Pos","-");
		ObjectMethod("setAngle","n","Angle","-");
		ObjectMethod("setPos","nnn","Pos","-");
		ObjectMethod("rotateAroundAxis","22n","Angle","-");
		ObjectMethod("setVertices","r","SetVertices","-");
		ObjectMethod("setColor","4","Color","-");
		ObjectMethod("setColor","v","Color","-");
		ObjectMethod("setColor","nnnn","Color","-");
		ObjectMethod("setAlpha","n","Alpha","-");
		ObjectMethod("setMaterial","s","Material","-");
		ObjectMethod("setMaterialFromScreen","e","MaterialFromScreen","-");
		ObjectMethod("setFidelity","n","Fidelity","-");
		ObjectMethod("getFidelity","","Fidelity","n");
		ObjectMethod("parentTo","o","Parent","-");
		ObjectMethod("parentTo","n","Parent","-");
		ObjectMethod("trackerParent","e","Parent","-");
		ObjectMethod("trackerParent","","TrackerParent","e");
		ObjectMethod("parentToCursor","","ParentToCursor","-");
		ObjectMethod("unparent","","UnParent","-");
		ObjectMethod("parentIndex","","Parent","n");
		ObjectMethod("parent","","ParentObject","o");
		ObjectMethod("remove","","Remove","-");
		ObjectMethod("draw","","Draw","-");
		ObjectMethod("hide","","Hide","-");
		ObjectMethod("isVisible","","Visible","n");
		ObjectMethod("globalPos","","GlobalPos","v");
		ObjectMethod("globalVertices","","GlobalVertices","r");
		ObjectMethod("getPos","","Pos","2");
		ObjectMethod("getPosAng","","PosAng","v");
		ObjectMethod("getSize","","Size","2");
		ObjectMethod("getSizeNum","","SizeNum","n");
		ObjectMethod("getColor4","","Color4","4");
		ObjectMethod("getColor","","Color","v");
		ObjectMethod("getAlpha","","Alpha","n");
		ObjectMethod("getAngle","","Angle","n");
		ObjectMethod("getMaterial","","Material","s");
		ObjectMethod("getRadius","","Radius","n");
		ObjectMethod("getVertices","","Vertices","r");
		ObjectMethod("getObjectType","","ObjectType","s");
		ObjectMethod("copyFrom","o","Copy","-");
		ObjectMethod("containsPoint","2","ObjectContainsPoint","n");
		ObjectMethod("toString","","String","s");
		ObjectMethod("modify","t","Modify","o");
		Add("egpParent","woo","-","Graphics",8);
		foreach ( var type in "n s v 2 4 a q c m r t w h e".Split(' ') )
		{
			string suffix = type == "n" ? "Number" : (type == "v" ? "Vector" : TypeName(type));
			Add("dsSendDirect","se"+type,"n","DataSignal",32);
			Add("dsSendDirect","sr"+type,"n","DataSignal",64);
			Add("dsSend","ss"+type,"n","DataSignal",64);
			Add("dsGet"+suffix,"",type,"DataSignal",4);
		}
		Add( "dsJoinGroup dsLeaveGroup","s","-","DataSignal" );
		Add( "dsClearGroups","","-","DataSignal" );
		Add( "dsGetGroups","","r","DataSignal",16 );
		Add( "dsClk","","n","DataSignal" );
		Add( "dsClk","s","n","DataSignal" );
		Add( "dsClkName dsGetType dsGetGroup","","s","DataSignal" );
		Add( "dsGetSender","","e","DataSignal" );
		Add( "sendRemoteEvent","et","n","DataSignal",64 );
		Add( "broadcastRemoteEvent","t","n","DataSignal",96 );
		Add( "signalSend", "sn", "-", "Signal", 50 );
		Add( "signalSendDirect", "se", "-", "Signal", 20 );
		Add( "signalSendDirect", "esn", "-", "Signal", 20 );
		Add( "signalName signalGroup signalGetGroup gGetGroup", "", "s", "Signal" );
		Add( "signalClk", "s", "n", "Signal" );
		Add( "signalSender", "", "e", "Signal" );
		Add( "signalSetGroup gSetGroup", "s", "-", "Signal" );
		Add( "gSetNumber", "sn", "-", "Signal" );
		Add( "gGetNumber", "s", "n", "Signal" );
		Add( "gSetString", "ss", "-", "Signal" );
		Add( "gGetString", "s", "s", "Signal" );
		Add( "gSetVector", "sv", "-", "Signal" );
		Add( "gGetVector", "s", "v", "Signal" );
		Add( "gRemoveAll", "", "-", "Signal" );
	}
}
