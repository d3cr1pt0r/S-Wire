// Files are local library entries, never paths provided to the engine.
// Recovery is a separate document set and never restores a network target.
public sealed class SW2Document
{
	public string Name = "Untitled";
	public string Code = "";
	public string Saved = "";
	public SW2Chip Target;
	public int Revision;
	public int Caret;
	public bool Dirty => Code != Saved;
}
public class SW2Documents
{
	public List<SW2Document> Tabs = new List<SW2Document>();
	public Dictionary<string,string> Files = new Dictionary<string,string>();
	public SW2Document Active;
	public int Font = 18;
	public bool Light;
	public bool Transient;
	public string Notice = "";
	const string LibraryPath = "swire-programs-v1.json";
	const string RecoveryPath = "swire-recovery-v1.json";

	public void Restore()
	{
		if ( Active != null ) return;
		if ( !Transient )
		{
			try
			{
				var files = FileSystem.Data.ReadJsonOrDefault<string[]>( LibraryPath,null );
				if ( files != null )
					for ( int i = 0; i+1 < files.Length && Files.Count < 128; i += 2 )
						if ( Valid(files[i]) && files[i+1] != null && files[i+1].Length <= 16384 ) Files[files[i]] = files[i+1];
				var data = FileSystem.Data.ReadJsonOrDefault<string[]>( RecoveryPath,null );
				if ( data != null && data.Length >= 3 )
				{
					int size;
					if ( int.TryParse(data[0],out size) ) Font = Math.Clamp(size,14,26);
					Light = data[1] == "light";
					for ( int i = 3; i+1 < data.Length && Tabs.Count < 12; i += 2 )
					{
						if ( !Valid(data[i]) || data[i+1] == null || data[i+1].Length > 16384 ) continue;
						var doc = Add(data[i],data[i+1]);
						doc.Saved = Files.ContainsKey(doc.Name) ? Files[doc.Name] : "";
					}
					int index;
					if ( int.TryParse(data[2],out index) && index >= 0 && index < Tabs.Count ) Active = Tabs[index];
				}
			}
			catch ( Exception ) { Notice = "Could not read the local script library"; }
		}
		if ( Active == null ) Add( "Adder",SW2Chip.Example );
	}
	public SW2Document Add( string title, string code )
	{
		if ( Tabs.Count >= 12 ) { Notice = "Close a tab first (12 open)"; return null; }
		var doc = new SW2Document();
		doc.Name = title;
		doc.Code = code;
		doc.Saved = code;
		Tabs.Add(doc);
		Active = doc;
		return doc;
	}
	bool Valid( string name )
	{
		if ( string.IsNullOrWhiteSpace(name) || name.Length > 60 || name.StartsWith("/") || name.EndsWith("/") || name.Contains("//") ) return false;
		foreach ( char c in name ) if ( !SW2Compiler.Letter(c) && !SW2Compiler.Digit(c) && !"/ -".Contains(c) ) return false;
		return true;
	}
	public bool Recover()
	{
		if ( Transient || Active == null ) return true;
		try
		{
			var data = new List<string>();
			data.Add(Font.ToString());
			data.Add(Light ? "light" : "dark");
			data.Add(Tabs.IndexOf(Active).ToString());
			foreach ( var doc in Tabs ) { data.Add(doc.Name); data.Add(doc.Code); }
			FileSystem.Data.WriteJson( RecoveryPath,data.ToArray() );
			return true;
		}
		catch ( Exception ) { Notice = "Couldn't save the local drafts"; return false; }
	}
	public bool Save( string path, string action, bool confirm )
	{
		path = path.Trim();
		if ( path.EndsWith(".cs") ) path = path.Substring(0,path.Length-3);
		if ( !Valid(path) ) { Notice = "Use a name like Vehicles/Motor (letters, digits, spaces, - or _)"; return false; }
		if ( action == "Delete" || action == "Rename" )
		{
			if ( !Files.ContainsKey(Active.Name) ) { Notice = "Save this tab first"; return false; }
		}
		if ( action == "Delete" && !confirm ) { Notice = "Click Delete again to remove " + Active.Name + " from the library"; return false; }
		if ( action != "Delete" && Files.ContainsKey(path) && Files[path] != Active.Saved && !confirm )
		{
			Notice = "Click again to overwrite " + path;
			return false;
		}
		var next = new Dictionary<string,string>();
		foreach ( var name in Files.Keys )
			if ( action == "Save" || name != Active.Name ) next.Add( name,Files[name] );
		if ( action != "Delete" ) next[path] = Active.Code;
		if ( next.Count > 128 ) { Notice = "Script library full"; return false; }
		if ( !Transient )
		{
			try
			{
				var data = new List<string>();
				foreach ( var name in next.Keys ) { data.Add(name); data.Add(next[name]); }
				FileSystem.Data.WriteJson( LibraryPath,data.ToArray() );
			}
			catch ( Exception ) { Notice = "Local save failed"; return false; }
		}
		Files = next;
		if ( action != "Delete" )
		{
			Active.Saved = Active.Code;
			Active.Name = path;
			Notice = "Saved locally    " + path + ".cs";
		}
		else { Active.Saved = ""; Notice = "Removed from library. Tab kept as a draft."; }
		return Recover();
	}
	public static readonly string[] Examples = "Adder Cruise Counter Oscillator Radar Dial Timer Beacon Balloon".Split(' ');

	public string Template( string name )
	{
		if ( name == "Cruise" ) return "[Input] float Speed;\n[Input] float Target;\n[Output] float Throttle;\n[Output] float Brake;\n\nvoid OnTick()\n{\n    float diff = Target - Speed;\n    Throttle = Math.Clamp(diff / 20f, 0f, 1f);\n    Brake = Math.Clamp(-diff / 20f, 0f, 1f);\n}\n";
		if ( name == "Counter" ) return "[Input] float Button;\n[Input] float Reset;\n[Output] float Count;\n\nvoid OnInput(string name)\n{\n    if (name == \"Button\" && Rising(name)) Count++;\n    if (Rising(\"Reset\")) Count = 0;\n}\n";
		if ( name == "Oscillator" ) return "[Output] float Wave;\n[Local] float Phase;\n\nvoid OnTick()\n{\n    Phase += TickInterval();\n    Wave = Math.Sin(Phase * Math.PI * 2f);\n}\n";
		if ( name == "Dial" ) return @"// Connect Display to the Graphics Screen's EGP output.
[Input] Graphics Display;
[Output] float Out;
[Local] Wirelink Previous;

void DrawFace()
{
    Display.egpClear();
    Display.egpCircle(1, vec2(256,256), vec2(232,232));
    Display.egpColor(1, vec(11,28,44));
    Display.egpCircleOutline(2, vec2(256,256), vec2(218,218));
    Display.egpColor(2, vec(44,190,195));
    for (int i = 0; i < 12; i++)
    {
        Vector2 mark = vec2(256 + 190*cos(i*30), 256 + 190*sin(i*30));
        Display.egpCircle(i+3, mark, vec2(7,7));
    }
    Display.egpCircle(17, vec2(256,256), vec2(12,12));
}

void OnTick()
{
    // One clockwise revolution every six seconds.
    Out = (Out + 60*TickInterval()) % 360;
    if (!Display.IsValid()) return;
    if (Display != Previous || !Display.egpHasObject(1))
    {
        DrawFace();
        Previous = Display;
    }

    Vector2 tip = vec2(256 + 170*sin(Out), 256 - 170*cos(Out));
    Display.egpLine(15, vec2(256,256), tip);
    Display.egpColor(15, vec(255,169,66));
    Display.egpCircle(16, tip, vec2(14,14));
    Display.egpColor(16, vec(255,169,66));
}
";
		if ( name == "Radar" ) return "[Input] Graphics Display;\n[Output] float Range;\n\nvoid OnTick()\n{\n    Ranger hit = Ranger(1024);\n    Range = hit.Distance();\n    Display.egpCircle(1, vec2(256,256), vec2(230,230));\n    Display.egpColor(1, vec(10,45,38));\n    Display.egpCircle(2, vec2(256,256-Range*0.2f), vec2(10,10));\n    Display.egpColor(2, vec(70,255,140));\n}\n";
		if ( name == "Beacon" ) return "[Output] Vector3 Position;\n[Output] float Distance;\n\nvoid OnTick()\n{\n    if (FindCanQuery()) FindInSphere(Entity().Pos(), 500);\n    Entity target = FindClosest(Entity().Pos());\n    Position = target.Pos();\n    Distance = Entity().Distance(target);\n}\n";
		if ( name == "Balloon" ) return "[Input] Entity Target;\n[Input] float Lift;\n\nvoid OnTick()\n{\n    if (Target.IsValidPhysics())\n    {\n        Target.ApplyForce(Vector3.Up * Target.Mass() * Lift);\n    }\n}\n";
		if ( name == "Timer" ) return "[Output] float Pulse;\n\nvoid OnStart()\n{\n    Timer(\"blink\", 500, 0);\n}\n\nvoid OnTimer(string name)\n{\n    Pulse = 1 - Pulse;\n    Print(name);\n}\n";
		return SW2Chip.Example;
	}
}
