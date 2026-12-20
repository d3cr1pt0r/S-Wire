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
	public static string[] Examples() => "Adder|Cruise|Counter|Oscillator|Radar|Dial|Timer|Beacon|Balloon|RGB noise|Pixel sweep|Console meter|RAM history|ROM lookup|Store vector|Array sequence|Flash preset|Port bridge|Bus monitor|Disk sector|Chip mailbox|EGP compass|EGP chart|EGP pages|EGP cursor|EGP tracker|EGP monitor".Split('|');

	public string Template( string name )
	{
		if ( name == "Cruise" ) return "// Speed and Target use the same units. Throttle and Brake range from 0 to 1.\n[Input] float Speed;\n[Input] float Target;\n[Output] float Throttle;\n[Output] float Brake;\n\nvoid OnTick()\n{\n    float diff = Target - Speed;\n    Throttle = Math.Clamp(diff / 20f, 0f, 1f);\n    Brake = Math.Clamp(-diff / 20f, 0f, 1f);\n}\n";
		if ( name == "Counter" ) return "// Button and Reset <- buttons. Counts rising edges.\n[Input] float Button;\n[Input] float Reset;\n[Output] float Count;\n\nvoid OnInput(string name)\n{\n    if (name == \"Button\" && Rising(name)) Count++;\n    if (Rising(\"Reset\")) Count = 0;\n}\n";
		if ( name == "Oscillator" ) return "// Wave -> Screen.A. One cycle per second.\n[Output] float Wave;\n[Local] float Phase;\n\nvoid OnTick()\n{\n    Phase += TickInterval();\n    Wave = Math.Sin(Phase * Math.PI * 2f);\n}\n";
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
    Display.egpCircle(17, vec2(256,256), vec2(12,12));
}
";
		if ( name == "Radar" ) return "// Display <- Graphics Screen.EGP. Measures range above the chip.\n[Input] Graphics Display;\n[Output] float Range;\n\nvoid OnTick()\n{\n    Ranger hit = Ranger(1024);\n    Range = hit.Distance();\n    Display.egpCircle(1, vec2(256,256), vec2(230,230));\n    Display.egpColor(1, vec(10,45,38));\n    Display.egpCircle(2, vec2(256,256-Range*0.2f), vec2(10,10));\n    Display.egpColor(2, vec(70,255,140));\n}\n";
		if ( name == "Beacon" ) return "// Returns the nearest detected position and distance.\n[Output] Vector3 Position;\n[Output] float Distance;\n\nvoid OnTick()\n{\n    if (FindCanQuery()) FindInSphere(Entity().Pos(), 500);\n    Entity target = FindClosest(Entity().Pos());\n    Position = target.Pos();\n    Distance = Entity().Distance(target);\n}\n";
		if ( name == "Balloon" ) return "// Target <- an owned physics prop. Applies upward force.\n[Input] Entity Target;\n[Input] float Lift;\n\nvoid OnTick()\n{\n    if (Target.IsValidPhysics())\n    {\n        Target.ApplyForce(Vector3.Up * Target.Mass() * Lift);\n    }\n}\n";
		if ( name == "Timer" ) return "// Pulse -> Indicator.A. Toggles every half second.\n[Output] float Pulse;\n\nvoid OnStart()\n{\n    Timer(\"blink\", 500, 0);\n}\n\nvoid OnTimer(string name)\n{\n    Pulse = 1 - Pulse;\n    Print(name);\n}\n";
		if ( name == "RGB noise" ) return @"// Screen <- 256 x 256 Digital Screen.Memory (RGB on).
[Input] Wirelink Screen;
[Output] float Frames;
int[] pixels = new int[256 * 256];

void OnStart()
{
    Interval(100);
}

void OnInterval()
{
    if (!Screen.IsValid()) return;
    if (Screen[1048573] != 256 || Screen[1048572] != 256) return;
    Screen[1048569] = 2;
    pixels.Randomize(0, 16777215);
    Frames += Screen.WritePixels(pixels);
}
";
		if ( name == "Pixel sweep" ) return @"// Screen <- Digital Screen.Memory. Works at any resolution.
[Input] Wirelink Screen;
int x;

void OnStart() { Interval(100); }

void OnInterval()
{
    if (!Screen.IsValid()) return;
    Screen[1048569] = 2;
    int w = Screen[1048573];
    int row = (int)(Screen[1048572] / 2);
    Screen[1048570] = row;
    x = (x + 1) % w;
    Screen[row*w + x] = 16753920;
}
";
		if ( name == "Console meter" ) return @"// Screen <- Console Screen.Memory. Level <- Value (0 to 100).
[Input] Wirelink Screen;
[Input] float Level;

void OnStart() { Interval(100); }

void OnInterval()
{
    if (!Screen.IsValid()) return;
    int columns = Screen[2023];
    string title = ""LEVEL "" + Round(Clamp(Level,0,100)) + ""%    "";
    for (int i = 0; i < Min(columns, title.Length); i++)
    {
        Screen[2048 + 2*i] = title.ToUnicodeByte(i+1);
        Screen[2049 + 2*i] = 999;
    }
    if (Screen[2024] < 2) return;
    int width = Min(columns, 12);
    for (int i = 0; i < width; i++)
    {
        int cell = 2048 + 2*(columns + i);
        Screen[cell] = 35;
        Screen[cell+1] = i*100 < Level*width ? 92 : 222;
    }
}
";
		if ( name == "RAM history" ) return @"// Memory <- RAM.Memory. Sample <- Value. Clock <- Button.
// Each rising edge writes to the next cell of an eight-sample ring.
[Input] Wirelink Memory;
[Input] float Sample;
[Input] float Clock;
[Output] float Previous;
int next;

void OnInput(string name)
{
    if (name != ""Clock"" || !Rising(name) || !Memory.IsValid()) return;
    Previous = Memory[next];
    Memory[next] = Sample;
    next = (next + 1) % 8;
}
";
		if ( name == "ROM lookup" ) return @"// Memory <- ROM.Memory. Address <- Value. ROM is read only.
[Input] Wirelink Memory;
[Input] int Address;
[Output] float Out;

void OnTick()
{
    Out = Memory[Address];
}
";
		if ( name == "Store vector" ) return @"// Store <- Data Store.Memory. Saves XYZ in cells 0 to 2 on a button press.
[Input] Wirelink Store;
[Input] Vector3 Point;
[Input] float Save;
[Output] Vector3 Saved;
float[] coords = new float[3];

void OnTick()
{
    if (!Store.IsValid()) return;
    if (Rising(""Save""))
    {
        coords[0] = Point.x;
        coords[1] = Point.y;
        coords[2] = Point.z;
        Store.WriteArray(0, coords);
    }
    Saved = vec(Store[0], Store[1], Store[2]);
}
";
		if ( name == "Array sequence" ) return @"// Bank <- Array Gate.Memory. Its first address is 1.
// Pulse Load to replace the first four values.
[Input] Wirelink Bank;
[Input] float Load;
[Output] float Out;
int step;

void OnStart() { Interval(250); }

void OnInput(string name)
{
    if (Rising(""Load"")) Bank.WriteArray(1, array(1, 3, 5, 8));
}

void OnInterval()
{
    Out = Bank[1 + step];
    step = (step + 1) % 4;
}
";
		if ( name == "Flash preset" ) return @"// Drive <- Flash Drive.Memory. Use your own drive ID.
// Pulse Save to replace the selected preset. Load reads without writing.
[Input] Wirelink Drive;
[Input] int Slot;
[Input] float Value;
[Input] float Save;
[Input] float Load;
[Output] float Preset;

void OnInput(string name)
{
    if (!Drive.IsValid()) return;
    int address = Clamp(Slot, 0, 31);
    if (name == ""Save"" && Rising(name)) Drive[address] = Value;
    if (name == ""Load"" && Rising(name)) Preset = Drive[address];
}
";
		if ( name == "Port bridge" ) return @"// Port <- Data Port.Memory. In0 is read at 0, Port1 is written at 1.
[Input] Wirelink Port;
[Output] float Received;

void OnTick()
{
    if (!Port.IsValid()) return;
    Received = Port[0];
    Port[1] = Received * 2;
}
";
		if ( name == "Bus monitor" ) return @"// Bus <- Address Bus or Extended Bus.Memory. Set Base inside a mapped bank.
[Input] Wirelink Bus;
[Input] int Base;
[Output] float A;
[Output] float B;

void OnTick()
{
    A = Bus[Base];
    B = Bus[Base + 1];
}
";
		if ( name == "Disk sector" ) return @"// Disk <- Optical Disk.Memory. Track 0..15 and Sector 0..63.
// Pulse Write to overwrite one cell.
[Input] Wirelink Disk;
[Input] int Track;
[Input] int Sector;
[Input] float Data;
[Input] float Write;
[Output] float Readback;

void OnTick()
{
    int address = 64*(int)Clamp(Track,0,15) + (int)Clamp(Sector,0,63);
    if (Rising(""Write"")) Disk[address] = Data;
    Readback = Disk[address];
}
";
		if ( name == "Chip mailbox" ) return @"// Peer <- another Expression 2 chip.Wirelink. Both chips must have the same owner.
// Send writes a message to the peer. Read your own inbox with Wirelink().
[Input] Wirelink Peer;
[Input] float Send;
[Output] string Inbox;

void OnTick()
{
    if (Rising(""Send"") && Peer.IsValid()) Peer.WriteString(0, ""Hello from E2"");
    Inbox = Wirelink().ReadString(0);
}
";
		if ( name == "EGP compass" ) return @"// Display <- Graphics Screen.EGP. Heading <- Value in degrees.
[Input] Graphics Display;
[Input] float Heading;
Wirelink last;

void OnTick()
{
    if (!Display.IsValid()) return;
    if (last != Display || !Display.egpHasObject(2))
    {
        Display.egpClear();
        Display.egpCircle(1, vec2(256,256), vec2(200,200));
        Display.egpColor(1, vec(11,28,44));
        Display.egpTriangle(2, vec2(0,-150), vec2(42,75), vec2(-42,75));
        Display.egpColor(2, vec(240,88,64));
        Display.egpParent(2,1);
        Display.egpText(3,""N"",vec2(256,32));
        Display.egpFont(3,""Roboto"",30);
        last = Display;
    }
    Display.egpAngle(1, -Heading);
}
";
		if ( name == "EGP chart" ) return @"// Display <- Graphics Screen.EGP. Trace a retained line strip.
[Input] Graphics Display;
float phase;

void OnStart() { Interval(100); }

void OnInterval()
{
    if (!Display.IsValid()) return;
    phase += 12;
    Array points = array();
    for (int i=0; i<16; i++)
        points.Push(vec2(16+32*i, 256+100*sin(i*24+phase)));
    Display.egpLineStrip(1, points);
    Display.egpSize(1, 6);
    Display.egpColor(1, vec(57,205,186));
    Display.egpText(2, ""SIGNAL"", vec2(256,64));
}
";
		if ( name == "EGP pages" ) return @"// Display <- Graphics Screen.EGP. Page <- Switch.
[Input] Graphics Display;
[Input] float Page;
Wirelink last;
float current;

void OnTick()
{
    if (!Display.IsValid()) return;
    if (last != Display || !Display.egpHasObject(1))
    {
        Display.egpClear();
        Display.egpRoundedBox(1,vec2(256,256),vec2(400,200));
        Display.egpColor(1,vec(27,86,118));
        Display.egpTextLayout(2,""Standby"",vec2(256,256),vec2(340,140));
        Display.egpSaveFrame(""off"");
        Display.egpColor(1,vec(15,129,85));
        Display.egpSetText(2,""Running"");
        Display.egpSaveFrame(""on"");
        current = -1;
        last = Display;
    }
    if (current != Page)
    {
        Display.egpLoadFrame(Page > 0 ? ""on"" : ""off"");
        current = Page;
    }
}
";
		if ( name == "EGP cursor" ) return @"// Display <- Graphics Screen.EGP. Aim at the button to light it up.
[Input] Graphics Display;
[Output] float Hover;

void OnTick()
{
    if (!Display.IsValid()) return;
    Vector2 cursor = Display.egpCursor(Owner());
    Display.egpBox(1,vec2(256,256),vec2(240,80));
    Hover = Display.egpObjectContainsPoint(1,cursor);
    Display.egpColor(1,Hover ? vec(24,181,125) : vec(55,70,94));
    Display.egpText(2,""SELECT"",vec2(256,256));
    Display.egpCircle(3,cursor,vec2(5,5));
}
";
		if ( name == "EGP tracker" ) return @"// Display <- Graphics Screen.EGP. Target <- Entity Marker.
// Projects a ring along the owner's view ray through the screen.
[Input] Graphics Display;
[Input] Entity Target;

void OnTick()
{
    if (!Display.IsValid() || !Target.IsValid()) return;
    Display.egp3DTracker(1,Target.Pos(),1);
    Display.egpCircleOutline(2,vec2(0,0),vec2(18,18));
    Display.egpParent(2,1);
    Display.egpColor(2,vec(255,160,40));
}
";
		if ( name == "EGP monitor" ) return @"// Display <- Graphics Screen.EGP. Feed <- your Digital Screen.Memory.
// Run RGB noise on a second chip connected to the Digital Screen.
[Input] Graphics Display;
[Input] Wirelink Feed;
[Output] float Published;

void OnInput(string name)
{
    if (!Display.IsValid() || !Feed.IsValid()) return;
    Display.egpRunOnQueue(1);
    Display.egpClear();
    EgpObject video = Display.egpBox(1,vec2(256,280),vec2(400,400));
    video.setMaterialFromScreen(Feed.Entity());
    EgpObject label = Display.egpText(2,""LIVE"",vec2(256,40));
    label.setFont(""Roboto"",28);
    label.setColor(80,230,160,255);
}

void OnEgpQueue()
{
    if (egpQueueClk(Display)) Published++;
}
";
		return SW2Chip.Example;
	}
}
