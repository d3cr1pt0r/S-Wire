// Generated from Docs/Expression2-Examples.md by Tools/e2_examples.py.
public sealed class SW2Example
{
	public string Group, Name, Code, Search, Calls;
	public SW2Example( string group, string name, string code, string calls )
	{
		Group = group;
		Name = name;
		Code = code;
		Calls = calls;
		Search = (group + " " + name + " " + code).ToLower();
	}

	public bool Matches( string query )
	{
		if ( query.EndsWith("(") ) return Calls.Contains(" " + query.Substring(0,query.Length-1) + " ");
		return Search.Contains(query);
	}

	public const string Adder = @"// Add two numbers. Set two Values to 2 and 3.
// A and B <- Constant Value.Out. Screen.A <- Out. Expect 5.
[Input] float A;
[Input] float B;
[Output] float Out;

void OnTick()
{
    Out = A + B;
}
";
	public static List<SW2Example> Build()
	{
		var items = new List<SW2Example>();
		items.Add( new SW2Example( "Start here", "Adder", Adder, " ontick " ) );
		items.Add( new SW2Example( "Start here", "Counter", @"// Button and Reset <- separate Button.Pressed outputs.
// Seven Segment.Digit <- Count. Hold to count once. Reset wins a tie.
[Input] float Button;
[Input] float Reset;
[Output] float Count;

void OnInput(string name)
{
    if (name == ""Button"" && Rising(name)) Count++;
    if (Rising(""Reset"")) Count = 0;
}
", " oninput rising " ) );
		items.Add( new SW2Example( "Start here", "Oscillator", @"// Oscilloscope.Y <- Wave. Enable Sweep for a one-second wave.
// Math.Sin takes radians. Try sin(Phase * 360) in degrees.
[Output] float Wave;
[Local] float Phase;

void OnTick()
{
    Phase = (Phase + TickInterval()) % 1;
    Wave = Math.Sin(Phase * Math.PI * 2f);
}
", " math.sin ontick tickinterval " ) );
		items.Add( new SW2Example( "Start here", "Timer", @"// Indicator.A <- Pulse. Toggle every half second for one blink per second.
// Try Timer(""blink"", 500) for just one change.
[Output] float Pulse;

void OnStart()
{
    Timer(""blink"", 500, 0);
}

void OnTimer(string name)
{
    Pulse = 1 - Pulse;
}
", " onstart ontimer timer " ) );
		items.Add( new SW2Example( "Start here", "Cruise", @"// Speed <- Speedometer.KPH or Constant Value.Out. Target <- Constant Value.Out set to 50.
// Screen.A <- Throttle and Screen.B <- Brake. Try speed 40, 50 and 60.
// Both outputs range from 0 to 1. Scale for your vehicle.
[Input] float Speed;
[Input] float Target;
[Output] float Throttle;
[Output] float Brake;

void OnTick()
{
    float diff = Target - Speed;
    Throttle = Math.Clamp(diff / 20f, 0f, 1f);
    Brake = Math.Clamp(-diff / 20f, 0f, 1f);
}
", " math.clamp ontick " ) );
		items.Add( new SW2Example( "Wirelink tools", "Port Inspector", @"// Add Wirelink to a Button with Tools > Wirelink. Try any S&Wire device.
// Device <- Button.Wirelink. Text Screen.Source <- Report.
// Use this chip to page through ports. Hold the button to see Pressed = 1.
// On a RAM use Memory directly. On an E2 use its built-in Wirelink.
[Input] Wirelink Device;
[Output] string Report;
[Output] float Cells;
Array ins;
Array outs;
int page;

void Scan()
{
    ins = Device.Inputs();
    outs = Device.Outputs();
    Cells = Device.IsHiSpeed();
}

void OnStart() { Interval(100); }
void OnInput(string name) { page = 0; Scan(); }
void OnUse()
{
    Scan();
    page = (page + 1) % Max(1, ins.Count() + outs.Count());
}

// Changes inside a linked device don't change the link itself.
void OnInterval()
{
    if (!Device.IsValid()) { Report = ""Connect Device""; Cells = 0; return; }
    if (page < ins.Count())
    {
        string pin = ins.GetString(page);
        Report = ""IN "" + pin + "" "" + Device.InputType(pin);
        return;
    }
    string port = outs.GetString(page - ins.Count());
    if (!Device.HasOutput(port)) { Report = ""Use to refresh""; return; }
    string kind = Device.OutputType(port);
    Report = ""OUT "" + port + "" "" + kind;
    // Some built-in reference sockets also carry the default Number tag.
    if (kind == ""Number"" && port != ""Memory"" && port != ""EGP"")
        Report += "" = "" + Device.ReadOutput(port);
}
", " count getstring hasoutput inputs inputtype interval ishispeed isvalid max oninput oninterval onstart onuse outputs outputtype readoutput scan " ) );
		items[items.Count-1].Search += @" |value|switch|key input|advanced input|gate|function|multi gate|range|if|router|seven segment|latch|counter|ram|read port|rom|address bus|timer|clock|delay|screen|indicator|rgb pixel|vector|vector gate|vector measure|gps|gyroscope|speedometer|locator|waypoint|trigger|beacon sensor|ranger|entity probe|water sensor|vector thruster|weight|freezer|radio|text gate|text screen|expression 2|digital screen|graphics screen|oscilloscope|multi-segment lcd|character lcd|write port|data store|data transferer|satellite dish|data rate|data port|relay|unit converter|sound emitter|array gate|dupe drive|flash drive|extended bus|optical disk|optical disk lock|optical head|plug|socket|two-way radio|data plug|data socket|entity marker|advanced marker|target finder|damage detector|friends list|server info|constraint latch|grabber|motor|servo|clutch|hydraulic|fastener|forcer|buoyancy|gimbal|teleporter|button|dynamic button|lever|graphics tablet|interactive panel|keypad|numpad|numpad output|user|text entry|keyboard|text receiver|pod controller|eye pod|exit point|vehicle controller|camera controller|balloon deployer|prop spawner|colorer|materializer|painter|trail|console screen|display switcher|hud indicator|pointer receiver|holo grid|holo emitter|fx emitter|spark light|dual input|constant value|signal bridge|egp emitter|egp hud|rt camera|rt screen|detonator|explosive|simple explosive|igniter|turret|calendar|quadratic formula|grid ram|write only memory|angle gate|entity gate|hoverball|lamp|light|thruster|wheel|";
		items.Add( new SW2Example( "Wirelink tools", "Reaction Lights", @"// Use this chip to arm a round. Wait for green, then press the Button.
// Tools > Wirelink on Button and Indicator. Leave Indicator.A free.
// Key <- Button.Wirelink. Light <- Indicator.Wirelink.
// Screen.A <- TimeMs. Text Screen.Source <- Status. Times use host steps.
[Input] Wirelink Key;
[Input] Wirelink Light;
[Output] float TimeMs;
[Output] string Status = ""Use chip to start"";
int stage;
float start;
float held;
Wirelink lamp;

void ResetRound(string message)
{
    StopTimer(""go"");
    if (lamp.IsValid()) lamp.WriteInput(""A"", 0);
    stage = 0;
    Status = message;
}
void OnUse()
{
    ResetRound(""Connect both links"");
    if (!Key.HasOutput(""Pressed"") || !Light.HasInput(""A"")) return;
    lamp = Light;
    if (!lamp.WriteInput(""A"", 0)) { Status = ""Free Indicator.A""; return; }
    if (Key.ReadOutput(""Pressed"")) { Status = ""Release then retry""; return; }
    held = 0;
    TimeMs = 0;
    stage = 1;
    Status = ""Wait for green"";
    Timer(""go"", RandInt(1000, 3000));
}
void OnTimer()
{
    if (!lamp.WriteInput(""A"", 1)) { ResetRound(""Cannot light A""); return; }
    start = CurTime();
    stage = 2;
    Status = ""GO!"";
}
void OnInput() { if (stage) ResetRound(""Link changed""); }
void OnTick()
{
    if (!stage) return;
    float down = Key.ReadOutput(""Pressed"");
    if (down && !held)
    {
        if (stage == 1) ResetRound(""Too early!"");
        else
        {
            TimeMs = Round((CurTime() - start) * 1000);
            ResetRound(""Use to retry"");
        }
    }
    held = down;
}
void OnStop() { ResetRound(""Stopped""); }
", " curtime hasinput hasoutput isvalid oninput onstop ontick ontimer onuse randint readoutput resetround round stoptimer timer writeinput " ) );
		items.Add( new SW2Example( "Wirelink tools", "Trace a wire", @"// Feed <- Constant Value.Out. Screen.A <- Echo. Wire a second screen too.
// Use the chip to count destinations. Compare Feed with the named read.
[Input] float Feed;
[Output] float Echo;
[Output] float Screens;

void OnTick()
{
    Entity source = IoInputEntity(""Feed"");
    Wirelink device = Wirelink(source);
    Echo = device.ReadOutput(""Out"");
}
void OnUse() { Screens = IoOutputEntities(""Echo"").Count(); }
", " count ioinputentity iooutputentities ontick onuse readoutput wirelink " ) );
		items.Add( new SW2Example( "Wirelink tools", "Patch panel", @"// Add Wirelink to a Constant Value set to 7. Source <- Constant Value.Wirelink.
// Leave Patch empty. Screen.A <- Echo. Use this chip to connect its own
// Patch input to Constant Value.Out. Use again to remove only that connection.
[Input] Wirelink Source;
[Input] float Patch;
[Output] float Echo;
[Output] string Status;
Entity patched;

void OnUse()
{
    if (Connected(""Patch""))
    {
        if (!patched.IsValid() || IoInputEntity(""Patch"") != patched)
        {
            Status = ""Patch busy"";
            return;
        }
        if (DeleteWire(Entity(), ""Patch"")) Status = ""Removed"";
        return;
    }
    if (!Source.HasOutput(""Out"")) { Status = ""Check link""; return; }
    if (CreateWire(Entity(), ""Patch"", Source.Entity(), ""Out""))
    {
        patched = Source.Entity();
        Status = ""Connected"";
    }
    else Status = ""Cannot connect"";
}
void OnTick() { Echo = Patch; }
", " connected createwire deletewire entity hasoutput ioinputentity isvalid ontick onuse " ) );
		items.Add( new SW2Example( "Music and cartridges", "Pocket Sequencer", @"// Sound <- Sound Emitter.Memory. Leave Repeat off. Pick a sound in the tool.
// Use this chip to start or stop. Optional Tempo <- Constant Value.Out (60 to 240 BPM).
// The pattern holds semitones above the base pitch. Negative steps are rests.
[Input] Wirelink Sound;
[Input] float Tempo;
[Output] float Step;
[Output] string Status = ""Use to play"";
Array tune;
Wirelink speaker;
float running;

void Silence()
{
    StopTimer(""beat"");
    if (speaker.IsValid()) speaker.WriteCell(5, 1);
    running = 0;
    Status = ""Stopped"";
}
void Beat()
{
    float note = tune[Step];
    if (note < 0) speaker.WriteCell(5, 1);
    else
    {
        speaker.WriteCell(2, Pow(2, note / 12));
        if (!speaker.WriteCell(4, 1)) { Silence(); Status = ""Check sound""; return; }
    }
    Step = (Step + 1) % tune.Count();
    float bpm = Connected(""Tempo"") ? Clamp(Tempo, 60, 240) : 120;
    Timer(""beat"", 30000 / bpm);
}
void OnUse()
{
    if (running) { Silence(); return; }
    if (!Sound.HasInput(""Play"")) { Status = ""Link sound""; return; }
    speaker = Sound;
    if (!speaker.WriteCell(1, 0.35f)) { Status = ""Write denied""; return; }
    tune = array(0, 7, 3, 10, -1, 7, 12, 3);
    running = 1;
    Step = 0;
    Status = ""Playing"";
    Beat();
}
void OnTimer() { if (running) Beat(); }
void OnInput(string name) { if (name == ""Sound"" && running) Silence(); }
void OnStop() { Silence(); }
", " array beat clamp connected count hasinput isvalid oninput onstop ontimer onuse pow silence stoptimer timer writecell " ) );
		items.Add( new SW2Example( "Music and cartridges", "Cartridge jukebox", @"// Slot <- Data Plug.Memory. Data Socket.Memory <- fresh Dupe Drive.Memory.
// Sound <- Sound Emitter.Memory with Repeat off. Dock matching channels.
// Record <- Button.Pressed replaces cells 0 to 8. Hold a second button
// on Remix to record the alternate tune. Try AllowWrite = 0 on the drive.
// Play starts automatically. Eject to stop. Swap plug and socket roles to try the other direction.
[Input] Wirelink Slot;
[Input] Wirelink Sound;
[Input] float Record;
[Input] float Remix;
[Output] string Status;
float notice;
int step;
Wirelink speaker;
float ready;

void StopSong()
{
    if (speaker.IsValid()) speaker.WriteCell(5, 1);
    ready = 0;
    step = 0;
}
void OnStart() { Interval(250); }
void OnInput(string name)
{
    if (name == ""Slot"" || name == ""Sound"") StopSong();
    if (name != ""Record"" || !Rising(name)) return;
    StopSong();
    Status = ""Dock a drive"";
    if (!Slot.ReadOutput(""Connected"")) return;
    Array notes = array(0, 3, 5, 7, 12, 7, 5, 3);
    if (Remix) notes = array(12, -1, 7, 10, 5, 3, 2, 0);
    // Mark incomplete first. Only publish the length after a full write.
    if (!Slot.WriteCell(0, 0) || Slot.WriteArray(1, notes) != 8 || !Slot.WriteCell(0, 8))
        Status = ""Record failed"";
    else Status = ""Saved"";
    notice = 1;
    Timer(""notice"", 750);
}
void OnTimer() { notice = 0; }
void OnTick()
{
    if (ready && !Slot.ReadOutput(""Connected"")) StopSong();
}
void OnInterval()
{
    if (!Slot.ReadOutput(""Connected"") || !Sound.HasInput(""Play""))
    {
        if (ready) StopSong();
        Status = ""Dock and link sound"";
        return;
    }
    if (notice) return;
    if (Slot[0] != 8) { if (ready) StopSong(); Status = ""Record a song""; return; }
    // Read the current cartridge even if it changed between beats.
    Array song = Slot.ReadArray(1, 8);
    if (!ready)
    {
        speaker = Sound;
        if (!speaker.WriteCell(1, 0.35f)) { Status = ""Sound denied""; return; }
        ready = 1;
    }
    float note = song[step];
    if (note < 0) speaker.WriteCell(5, 1);
    else
    {
        speaker.WriteCell(2, Pow(2, Clamp(note, 0, 12) / 12));
        speaker.WriteCell(4, 1);
    }
    step = (step + 1) % 8;
    Status = ""Playing"";
}
void OnStop() { StopSong(); }
", " array clamp hasinput interval isvalid oninput oninterval onstart onstop ontick ontimer pow readarray readoutput rising stopsong timer writearray writecell " ) );
		items.Add( new SW2Example( "Pixels and text", "Figure eight", @"// Screen <- Oscilloscope.Memory. Leave Sweep off and Full Scale at 1.
// Watch the amber trace draw a loop. Try 3 instead of 2 on the Y axis.
[Input] Wirelink Screen;
[Local] float Phase;

void OnInput()
{
    if (!Screen.IsValid()) return;
    // Cells 2 to 4 set red, green and blue. Keep two seconds of points.
    Screen[2] = 255;
    Screen[3] = 120;
    Screen[4] = 24;
    Screen[5] = 50;    // sample count
    Screen[6] = 0.04f; // seconds per sample
}
void OnTick()
{
    if (!Screen.IsValid()) return;
    Phase = (Phase + TickInterval()) % 2;
    Screen[0] = 0.82f * Math.Cos(Phase * Math.PI);      // X
    Screen[1] = 0.82f * Math.Sin(Phase * Math.PI * 2f); // Y
}
", " isvalid math.cos math.sin oninput ontick tickinterval " ) );
		items.Add( new SW2Example( "Pixels and text", "Pocket ticker", @"// Sign <- Character LCD.Memory. Watch the greeting scroll on row one.
// Optional Message <- Text Entry.Text and Submit <- Text Entry.Entered.
// Turn off Disable Use on Text Entry. Submit once to keep the message.
[Input] Wirelink Sign;
[Input] string Message;
[Input] float Submit;
[Output] float Written;
string banner = ""Hello S&Wire!   "";
int offset;

void OnStart() { Interval(200); }
void OnInput(string name)
{
    if (name == ""Submit"" && Rising(name))
    {
        banner = Message.Left(160) + ""   "";
        offset = 0;
    }
}
void OnInterval()
{
    if (!Sign.IsValid()) { Written = 0; return; }
    int w = Sign[1009];
    int h = Sign[1010];
    if (w < 1 || w > 56 || h < 1) return;
    // The LCD has contiguous characters. WriteString appends a zero.
    // Reserve the first cell of row two for that terminator.
    string strip = banner.Repeat(1 + Ceil(w / banner.Length));
    string row = strip.Substring(offset, w);
    Written = Sign.WriteString(0, row);
    Sign[1006] = 80;
    Sign[1007] = 255;
    Sign[1008] = 190;
    Sign[1021] = w - 1;
    Sign[1022] = 0;
    Sign[1023] = 1; // Refresh after writing the row.
    offset = (offset + 1) % banner.Length;
}
", " ceil interval isvalid left oninput oninterval onstart repeat rising substring writestring " ) );
		items.Add( new SW2Example( "Pixels and text", "Console meter", @"// Screen <- Console Screen.Memory. Level <- Constant Value.Out (0 to 100).
// Try one row, then increase Rows for a bar. Keep the same character size.
[Input] Wirelink Screen;
[Input] float Level;
int columns;

// The extended page starts at 2048. Each character has its own color cell.
void PutChar(int x, int y, int code, int color)
{
    int cell = 2048 + 2 * (columns * y + x);
    Screen[cell] = code;
    Screen[cell + 1] = color;
}
void OnStart() { Interval(100); }
void OnInterval()
{
    if (!Screen.IsValid()) return;
    columns = Screen[2023];
    float level = Clamp(Level, 0, 100);
    string title = ""LEVEL "" + Round(level) + ""%    "";
    for (int i = 0; i < Min(columns, title.Length); i++)
        PutChar(i, 0, title.ToUnicodeByte(i + 1), 999);
    if (Screen[2024] < 2) return;
    int width = Min(columns, 12);
    for (int i = 0; i < width; i++)
        PutChar(i, 1, 35, i * 100 < level * width ? 92 : 222);
}
", " clamp interval isvalid min oninterval onstart putchar round tounicodebyte " ) );
		items.Add( new SW2Example( "Pixels and text", "Pixel sweep", @"// Screen <- Digital Screen.Memory. Watch the middle row at any size.
[Input] Wirelink Screen;
int x;

void OnStart() { Interval(100); }

void OnInterval()
{
    if (!Screen.IsValid()) return;
    // Packed RGB mode, width, height and clear-row registers.
    Screen[1048569] = 2;
    int w = Screen[1048573];
    if (w < 1) return;
    int row = (int)(Screen[1048572] / 2);
    Screen[1048570] = row;
    x = (x + 1) % w;
    Screen[row*w + x] = 16753920;
}
", " interval isvalid oninterval onstart " ) );
		items.Add( new SW2Example( "Pixels and text", "RGB noise", @"// Screen <- 256 x 256 Digital Screen.Memory (RGB on).
[Input] Wirelink Screen;
[Output] float Frames;
// Frames counts accepted 10 Hz submissions. A busy screen can reject one.
int[] pixels = new int[256 * 256];

[Output] float Rejected;
[Output] string Status;

void OnStart()
{
    Interval(100);
}

void OnInterval()
{
    if (!Screen.IsValid()) { Status = ""Link screen""; return; }
    if (Screen[1048573] != 256 || Screen[1048572] != 256)
    {
        Status = ""Set 256 x 256"";
        return;
    }
    Screen[1048569] = 2;
    pixels.Randomize(0, 16777215);
    if (Screen.WritePixels(pixels)) { Frames++; Status = ""Running""; }
    else { Rejected++; Status = ""Frame rejected""; }
}
", " interval isvalid oninterval onstart randomize writepixels " ) );
		items.Add( new SW2Example( "Pixels and text", "Pixel Painter", @"// Screen <- Digital Screen.Memory. Pad <- Graphics Tablet.Wirelink
// after Tools > Wirelink. Disable Centred Output. Draw with Use.
// Press Reload to change color. Undo <- Button.Pressed rolls back one
// stroke (up to 128 changes). Release Use to start a new stroke.
[Input] Wirelink Screen;
[Input] Wirelink Pad;
[Input] float Undo;
int brush = 16753920;
int[] cells = new int[128];
int[] colors = new int[128];
int count;
int width;
int height;
float drawing;
float undoing;

void OnKey(string action)
{
    if (action == ""reload"") brush = brush == 16753920 ? 65535 : 16753920;
}
void OnInput(string name)
{
    if (name == ""Screen"") { count = 0; drawing = 0; }
    if (name == ""Undo"" && Rising(name)) undoing = 1;
}
void OnTick()
{
    if (!Screen.IsValid()) return;
    int w = Screen[1048573];
    int h = Screen[1048572];
    if (w < 1 || h < 1 || w > 512 || h > 512) return;
    if (w != width || h != height)
    {
        width = w;
        height = h;
        count = 0;
        drawing = 0;
    }
    if (undoing)
    {
        while (count > 0 && Perf(65))
        {
            count--;
            Screen[cells[count]] = colors[count];
        }
        if (count == 0 && !Pad.ReadOutput(""Use"")) undoing = 0;
        return;
    }
    if (!Pad.ReadOutput(""OnScreen"") || !Pad.ReadOutput(""Use"")) { drawing = 0; return; }
    if (!drawing) { count = 0; drawing = 1; }
    if (count == cells.Length) return;
    Screen[1048569] = 2;
    int x = Clamp(Floor(Pad.ReadOutput(""X"") * w), 0, w - 1);
    int y = Clamp(Floor(Pad.ReadOutput(""Y"") * h), 0, h - 1);
    int address = y * w + x;
    if (Screen[address] == brush) return;
    colors[count] = Screen[address];
    cells[count] = address;
    count++;
    Screen[address] = brush;
}
", " clamp floor isvalid oninput onkey ontick perf readoutput rising " ) );
		items.Add( new SW2Example( "Pixels and text", "Pixel garden", @"// Screen <- default 32 x 16 Digital Screen.Memory. Use the chip to plant.
// Rain <- Button.Pressed. Hold for blue rain over the growing shoots.
// Compute a few pixels per step. Publish the entire frame on a fresh step.
[Input] Wirelink Screen;
[Input] float Rain;
[Output] float Frames;
[Output] float Work;
int[] pixels = new int[32 * 16];
int[] heights = new int[32];
int next;
int wet;

void OnStart() { heights[16] = 1; }
void OnUse() { heights[RandInt(0, 31)] = 1; }
void OnTick()
{
    if (!Screen.IsValid() || Screen[1048573] != 32 || Screen[1048572] != 16) return;
    if (next == pixels.Length)
    {
        Screen[1048569] = 2;
        if (!Screen.WritePixels(pixels)) return;
        Frames++;
        next = 0;
        return;
    }
    if (next == 0) wet = Rain;
    while (next < pixels.Length && Perf(65) && MinQuota() > 900)
    {
        int x = next % 32;
        int y = 15 - Floor(next / 32);
        if (y == 15 && heights[x] > 0) heights[x] = Min(14, heights[x] + 1);
        int color = 528175;
        if (wet && (x * 7 + y + Frames) % 11 == 0) color = 3665663;
        if (y < heights[x]) color = y == heights[x] - 1 ? 16760649 : 3841627;
        pixels[next] = color;
        next++;
    }
    Work = Ops();
}
", " floor isvalid min minquota onstart ontick onuse ops perf randint writepixels " ) );
		items.Add( new SW2Example( "Multi-segment LCD", "Elevator", @"// Pick Elevator and Low bit first. Screen <- Multi-segment LCD.Memory.
// Direction <- Constant Value.Out. Try 1 for up, -1 for down and 0 to stop.
[Input] Wirelink Screen;
[Input] float Direction;

void OnInput(string name)
{
    if (!Screen.IsValid()) return;
    Screen[0] = 102; // B + C + F + G light the digit 4.
    Screen[1] = Direction > 0 ? 1 : (Direction < 0 ? 2 : 0);
}
", " isvalid oninput " ) );
		items.Add( new SW2Example( "Multi-segment LCD", "LCD stopwatch", @"// Pick Clock and Low bit first. Screen <- Multi-segment LCD.Memory.
// Shows session minutes and seconds. Each digit takes one cell.
// Masks are the sums of lit bars A through G (1, 2, 4, 8, 16, 32, 64).
[Input] Wirelink Screen;

float Digit(float n)
{
    if (n == 0) return 63;
    if (n == 1) return 6;
    if (n == 2) return 91;
    if (n == 3) return 79;
    if (n == 4) return 102;
    if (n == 5) return 109;
    if (n == 6) return 125;
    if (n == 7) return 7;
    if (n == 8) return 127;
    return 111;
}

void OnTick()
{
    if (!Screen.IsValid()) return;
    int seconds = Floor(CurTime());
    Screen[0] = Digit(Floor(seconds / 600) % 10);
    Screen[1] = Digit(Floor(seconds / 60) % 10);
    Screen[2] = Digit(Floor((seconds % 60) / 10));
    Screen[3] = Digit(seconds % 10);
    Screen[4] = seconds % 2; // The two dots share a bit.
}
", " curtime digit floor isvalid ontick " ) );
		items.Add( new SW2Example( "Multi-segment LCD", "Battery gauge", @"// Pick Battery and Low bit first. Screen <- Multi-segment LCD.Memory.
// Charge <- Constant Value.Out from 0 to 100. Try 75 for three bars.
[Input] Wirelink Screen;
[Input] float Charge;

void OnInput()
{
    if (!Screen.IsValid()) return;
    int bars = Clamp(Round(Charge / 25), 0, 4);
    int fill = 0;
    for (int i = 0; i < bars; i++) fill = fill * 2 + 1;
    Screen[0] = 16 + fill; // Bit 4 draws the case even when empty.
}
", " clamp isvalid oninput round " ) );
		items.Add( new SW2Example( "Multi-segment LCD", "RGB scanner", @"// Pick RGB matrix and Low bit first. Screen <- Multi-segment LCD.Memory.
// Each row has eight columns. Cells 0–7 drive red, 8–15 green, 16–23 blue.
// Three moving lines mix colors where they meet.
[Input] Wirelink Screen;

void OnTick()
{
    if (!Screen.IsValid()) return;
    int row = Floor(CurTime() * 5) % 8;
    for (int i = 0; i < 8; i++)
    {
        Screen[i] = i == row ? 255 : 0;
        Screen[i + 8] = i == 7 - row ? 255 : 0;
        Screen[i + 16] = i == (row * 2) % 8 ? 255 : 0;
    }
}
", " curtime floor isvalid ontick " ) );
		items.Add( new SW2Example( "Memory and buses", "RAM history", @"// Memory <- RAM.Memory. Sample <- Constant Value.Out. Clock <- Button.Pressed.
// On fresh RAM, the ninth press returns sample one in Overwritten.
// The average uses only filled cells until the eight-slot ring wraps.
[Input] Wirelink Memory;
[Input] float Sample;
[Input] float Clock;
[Output] float Overwritten;
[Output] float Mean;
[Output] float Saved;
int next;
int filled;

void OnInput(string name)
{
    if (name == ""Memory"") { next = 0; filled = 0; Mean = 0; Saved = 0; }
    if (name != ""Clock"" || !Rising(name)) return;
    Overwritten = Memory[next];
    Saved = Memory.WriteCell(next, Sample);
    if (!Saved) return;
    filled = Min(8, filled + 1);
    Mean = Memory.ReadArray(0, filled).Average();
    next = (next + 1) % 8;
}
", " average min oninput readarray rising writecell " ) );
		items.Add( new SW2Example( "Memory and buses", "ROM lookup", @"// Memory <- ROM.Memory. Address <- Constant Value.Out. Set ROM Values to 10 20 30.
// Address 1 gives 20. ROM starts writable. Wire 0 to AllowWrite to protect addressed cells.
[Input] Wirelink Memory;
[Input] int Address;
[Output] float Out;

void OnTick()
{
    Out = Memory[Address];
}
", " ontick " ) );
		items.Add( new SW2Example( "Memory and buses", "Store vector", @"// Store <- Data Store.Memory. Point <- GPS.Vector. Save <- Button.Pressed.
// Walk the GPS away from the point stored in cells 0 to 2.
[Input] Wirelink Store;
[Input] Vector3 Point;
[Input] float Save;
[Output] Vector3 Saved;
[Output] float Distance;
[Output] float Written;
float[] coords = new float[3];

void OnTick()
{
    if (!Store.IsValid()) return;
    if (Rising(""Save""))
    {
        coords[0] = Point.x;
        coords[1] = Point.y;
        coords[2] = Point.z;
        Written = Store.WriteArray(0, coords);
    }
    Saved = vec(Store[0], Store[1], Store[2]);
    Distance = (Saved - Point).Length();
}
", " isvalid length ontick rising vec writearray " ) );
		items.Add( new SW2Example( "Memory and buses", "Array sequence", @"// Bank <- Array Gate.Memory. Place Gate > Collections > Array Gate.
// Load <- Button.Pressed replaces bank cells 1 to 4. E2 arrays start at 0.
// Screen.A <- Out. Watch 1, 3, 5 and 8 repeat.
[Input] Wirelink Bank;
[Input] float Load;
[Output] float Out;
[Output] float Written;
int step;

void OnStart() { Interval(250); }

void OnInput(string name)
{
    if (name == ""Load"" && Rising(name)) Written = Bank.WriteArray(1, array(1, 3, 5, 8));
}

void OnInterval()
{
    Out = Bank[1 + step];
    step = (step + 1) % 4;
}
", " array interval oninput oninterval onstart rising writearray " ) );
		items.Add( new SW2Example( "Memory and buses", "Flash preset", @"// Drive <- Flash Drive.Memory. Use a spare drive ID. Try a second drive with the same owner and ID.
// Slot and Value <- Constant Value.Out. Save and Load <- separate Button.Pressed outputs.
// Save replaces one cell. Load reads it. OK reports success.
[Input] Wirelink Drive;
[Input] int Slot;
[Input] float Value;
[Input] float Save;
[Input] float Load;
[Output] float Preset;
[Output] float OK;
void OnInput(string name)
{
    if (name == ""Drive"") OK = 0;
    if (!Rising(name) || (name != ""Save"" && name != ""Load"")) return;
    OK = 0;
    int address = Floor(Slot);
    if (address < 0 || address >= Drive.ReadOutput(""Capacity"")) return;
    if (name == ""Save"") OK = Drive.WriteCell(address, Value);
    else { Preset = Drive[address]; OK = 1; }
}
", " floor oninput readoutput rising writecell " ) );
		items.Add( new SW2Example( "Memory and buses", "Port bridge", @"// Port <- Data Port.Memory. Data Port.Port0 <- Constant Value.Out set to 12.
// Screen.A <- Data Port.Port1. Expect 24. Reads sample inputs and writes drive outputs.
[Input] Wirelink Port;
[Output] float Received;

void OnTick()
{
    if (!Port.IsValid()) return;
    Received = Port[0];
    Port[1] = Received * 2;
}
", " isvalid ontick " ) );
		items.Add( new SW2Example( "Memory and buses", "Bus monitor", @"// Bus <- Address Bus.Memory. Address Bus.Memory1 <- ROM.Memory.
// ROM Values 123 456 and Base 0 give A = 123 and B = 456.
// Connect Memory2 to another ROM and set Base to 1024 to switch banks.
[Input] Wirelink Bus;
[Input] int Base;
[Output] float A;
[Output] float B;

void OnTick()
{
    A = Bus[Base];
    B = Bus[Base + 1];
}
", " ontick " ) );
		items.Add( new SW2Example( "Memory and buses", "Extended Bus setup", @"// Bus <- fresh Extended Bus.Memory. Extended Bus.Memory1 <- ROM.Memory.
// Set ROM Values to 123 456. Use the chip once to map the first bank.
// A and B should read 123 and 456. Setup changes the first two registers.
[Input] Wirelink Bus;
[Output] float A;
[Output] float B;
[Output] float Mapped;
void OnUse()
{
    if (!Bus.HasInput(""Memory8"")) return;
    // Each bank uses an inclusive start and end, relative to register 16.
    Mapped = Bus.WriteCell(0, 0) && Bus.WriteCell(1, 1);
}
void OnInput() { Mapped = 0; }
void OnTick()
{
    int first = Bus[16];
    A = Mapped ? Bus[first] : 0;
    B = Mapped ? Bus[first + 1] : 0;
}
", " hasinput oninput ontick onuse writecell " ) );
		items.Add( new SW2Example( "Memory and buses", "Disk sector", @"// Head <- Optical Head.Memory. Leave the head's numeric inputs unwired.
// Sector <- Constant Value.Out (22). Data <- another Constant Value.Out. Write <- Button.Out.
// Aim at track 3 on a default Medium disk and tap Write. Turn the disk slowly
// until local sector 9 passes. Keep the same disk seated until Written is 1.
// Read the block first so only the second number changes. Cell 512 is the
// first number, 513 the second. Sector starts count by 512 within one stack.
[Input] Wirelink Head;
[Input] int Sector;
[Input] float Data;
[Input] float Write;
[Output] float Written;
[Output] float First;
int phase;
float pending;
void OnInput(string name)
{
    if (name != ""Write"" || !Rising(name)) return;
    Written = 0;
    phase = 0;
    if (!Head.WriteCell(8, 0)) return; // Cancel any previous job.
    if (Sector < 0 || Sector >= Head[26]) return; // Sectors per stack.
    pending = Data;
    Head[9] = 0;  // One transfer per request.
    Head[12] = 0; // Ignore the track and local sector filter.
    Head[10] = 1; // Wait for the address in cell 11.
    Head[11] = Sector * 512;
    Head[0] = 0;  // Write off.
    Head[1] = 1;  // Read on.
    if (Head.WriteCell(8, 1)) phase = 1;
}
void OnTick()
{
    if (phase == 0 || !Head.IsValid() || Head[8] != 0) return;
    if (phase == 1)
    {
        First = Head[512];
        Head[513] = pending;
        Head[1] = 0;
        Head[0] = 1; // Write back at the same address.
        if (Head.WriteCell(8, 1)) phase = 2;
        return;
    }
    Head[0] = 0;
    Head[10] = 0;
    Written = 1;
    phase = 0;
}
", " isvalid oninput ontick rising writecell " ) );
		items.Add( new SW2Example( "Memory and buses", "Signal recorder", @"// Log <- Data Rate.Memory. Data Rate.Source <- RAM.Memory. Set Smooth to 0.
// Screen.A <- Rate. Optional EGP chart's Signal <- Rate.
// Use the chip to switch from one read to eight reads every 200 ms.
// Compare HiSpeed_DataRate with Wire_DataRate when you vary Input.
[Input] Wirelink Log;
[Output] float Rate;
[Output] float Reads = 1;
[Output] float Mean;
void OnStart() { Interval(200); }
void OnUse() { Reads = Reads == 1 ? 8 : 1; }
void OnInterval()
{
    Mean = Log.ReadArray(0, Reads).Average();
    Rate = Log.ReadOutput(""HiSpeed_DataRate"");
}
", " average interval oninterval onstart onuse readarray readoutput " ) );
		items.Add( new SW2Example( "Data transfer", "Radio scoreboard", @"// RadioLink <- Radio.Memory. ScoreA and ScoreB <- two Button.Pressed outputs.
// Match Channel and Secure on two Radios. Use a spare secure channel.
// Screen.A and B <- the other Radio's 1 and 2. Use the chip to reset both.
[Input] Wirelink RadioLink;
[Input] float ScoreA;
[Input] float ScoreB;
[Output] float OK;
void OnInput(string name)
{
    if (!Rising(name) || (name != ""ScoreA"" && name != ""ScoreB"")) return;
    // Shared cell 0 corresponds to numbered line 1 on receiving radios.
    int line = name == ""ScoreA"" ? 0 : 1;
    OK = RadioLink.WriteCell(line, RadioLink[line] + 1);
}
void OnUse() { OK = RadioLink.WriteArray(0, array(0, 0)) == 2; }
", " array oninput onuse rising writearray writecell " ) );
		items.Add( new SW2Example( "Data transfer", "Beam courier", @"// Link <- Data Transferer.Memory. Aim the transferer at a fresh Data Store.
// Data Transferer.A <- Constant Value.Out set to 42. Data Transferer.Send <- Button.Out with Toggle enabled.
// Compare Outgoing and Received. Turn Send on, wait a poll, then turn it off.
// Aim at a Satellite Dish with Receiver <- another Data Transferer.Memory to relay.
[Input] Wirelink Link;
[Output] float Linked;
[Output] float Outgoing;
[Output] float Received;
void OnStart() { Interval(125); }
void OnInterval()
{
    Linked = Link.ReadOutput(""Linked"");
    Outgoing = Link[0];
    // Output A is the last incoming value. Default Zero can age it out.
    Received = Link.ReadOutput(""A"");
}
", " interval oninterval onstart readoutput " ) );
		items.Add( new SW2Example( "Data transfer", "Link tester", @"// Dock a Plug and Socket on matching channels. Use Tools > Wirelink on the Plug.
// Link <- Plug.Wirelink. Socket.A <- Constant Value.Out. Screen.A <- Remote.
// Swap ends or try Two-way Radio on a matching nonzero channel.
// Use this chip to cycle A to H (A to D on the radios). Eject and rejoin.
[Input] Wirelink Link;
[Output] float Paired;
[Output] float Remote;
[Output] float Pin;
[Output] string Line;
int index;

void OnInput() { index = 0; }
void OnUse() { index = (index + 1) % (Link.HasOutput(""H"") ? 8 : 4); }
void OnTick()
{
    Paired = Link.ReadOutput(""Connected"");
    Line = ""ABCDEFGH"".Substring(index, 1);
    // Plain connectors only read the other end's inputs. Send using an ordinary wire.
    Remote = Paired ? Link[index] : 0;
    Pin = Paired ? Link.ReadOutput(Line) : 0;
}
", " hasoutput oninput ontick onuse readoutput substring " ) );
		items.Add( new SW2Example( "Data transfer", "Chip mailbox", @"// Place two copies you own. Peer <- the other Expression 2.Wirelink on each.
// Send <- Button.Pressed. Text Screen.Source <- Inbox. Send a reply from chip two.
// Cell 32 counts repeat messages. Reading Wirelink() checks this chip's inbox.
[Input] Wirelink Peer;
[Input] float Send;
[Output] string Inbox;
[Output] float Received;
void OnTick()
{
    if (Rising(""Send"") && Peer.IsValid()) {
        if (Peer.WriteString(0, ""Hello from E2"") == 13)
            Peer[32] = Peer[32] + 1;
    }
    Received = Wirelink()[32];
    Inbox = Wirelink().ReadString(0);
}
", " isvalid ontick readstring rising wirelink writestring " ) );
		items.Add( new SW2Example( "Data transfer", "Pit crew", @"// Two copies with the same owner. Peer <- other chip.Wirelink on BOTH.
// Use either chip. Its peer receives a ready signal and a vector checkpoint,
// then replies with a table. Text Screen.Source <- Report on each.
[Input] Wirelink Peer;
[Output] string Report;
[Output] float Ready;
[Output] Vector3 Checkpoint;
void OnUse()
{
    if (!Peer.IsValid()) { Report = ""Wire both chips""; return; }
    SignalSendDirect(Peer.Entity(), ""ready"", 1);
    Report = DsSendDirect(""point"", Peer.Entity(), Entity().Pos()) ? ""Sent"" : ""No receiver"";
}
void OnSignal(string name, float value)
{
    if (name == ""ready"" && SignalSender() == Peer.Entity()) Ready = value;
}
void OnDataSignal(string name)
{
    if (name != ""point"" || DsGetSender() != Peer.Entity() || !Ready) return;
    Checkpoint = DsGetVector();
    Table reply = table();
    reply.SetNumber(""distance"", Round((Checkpoint - Entity().Pos()).Length()));
    Report = SendRemoteEvent(Peer.Entity(), reply) ? ""Replied"" : ""Reply failed"";
    Ready = 0;
}
void OnRemote(Entity sender)
{
    if (sender == Peer.Entity()) Report = ""Range "" + DsGetTable().GetNumber(""distance"");
}
", " dsgetsender dsgettable dsgetvector dssenddirect entity getnumber isvalid length ondatasignal onremote onsignal onuse pos round sendremoteevent setnumber signalsenddirect signalsender table " ) );
		items.Add( new SW2Example( "Graphics and HUD", "Holographic atom", @"// Place a Holo Emitter facing up. Set Max fade time to 0.
// Add a Wirelink output with Tools → Wirelink.
// H <- Holo Emitter.Wirelink. Aim at the chip and press Use to draw.
[Input] Wirelink H;
int remaining;
int i;

void OnUse()
{
    if (!H.IsValid()) return;
    H[12] = 1; H[12] = 0; // Clear the old projection.
    H[13] = 1; H[4] = 1; H[8] = 0; // Active, local, no fade.
    H[1] = 0; H[2] = 0; H[3] = 25; // XYZ above the housing.
    H[5] = 255; H[6] = 140; H[7] = 15; // Gold nucleus in RGB.
    H[9] = 0; H[10] = 0; H[11] = 7; // Line, ground beam, size.
    H[0] = 1; // Each write to cell 0 stamps one dot.

    i = 0;
    remaining = 3;
}

void OnTick()
{
    // A few points per tick keeps the drawing within the chip budget.
    if (remaining == 0 || !H.IsValid()) return;
    int ring = 3 - remaining;
    float a = ring * 120;
    H[5] = ring == 2 ? 186 : 10;
    H[6] = ring == 2 ? 45 : 220;
    H[7] = 255;
    for (int n = 0; n < 6; n++)
    {
        float x = 8 * sin(i * 10);
        float y = 22 * cos(i * 10);
        H[1] = x;
        H[2] = y * cos(a) - x * sin(a);
        H[3] = 25 + y * sin(a) + x * cos(a);
        // End each orbit with a large dot and a beam to the base.
        H[9] = i == 36 ? 0 : 1;
        H[10] = i == 36 ? 1 : 0;
        H[11] = i == 36 ? 3.7f : 0.6f;
        H[0] = 1;
        i++;
        if (i == 37)
        {
            i = 0;
            remaining--;
            return;
        }
    }
}
", " cos isvalid ontick onuse sin " ) );
		items.Add( new SW2Example( "Graphics and HUD", "Dial", @"// Display <- Graphics Screen.EGP. Leave Degrees open for a six-second sweep.
// Connect Degrees <- Constant Value.Out to hold the needle, including at zero.
[Input] float Degrees;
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
    Out = Connected(""Degrees"") ? Degrees : (Out + 60*TickInterval()) % 360;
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
", " connected cos drawface egpcircle egpcircleoutline egpclear egpcolor egphasobject egpline isvalid ontick sin tickinterval vec vec2 " ) );
		items.Add( new SW2Example( "Graphics and HUD", "EGP compass", @"// Display <- Graphics Screen.EGP. Heading <- Gyroscope.Yaw or Constant Value.Out.
// Parenting rotates the triangle with its face. Positive EGP angles turn left.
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
", " egpangle egpcircle egpclear egpcolor egpfont egphasobject egpparent egptext egptriangle isvalid ontick vec vec2 " ) );
		items.Add( new SW2Example( "Graphics and HUD", "EGP chart", @"// Display <- Graphics Screen.EGP. Free-running sine trace until Signal connects.
// Signal <- Signal recorder.Rate or Constant Value.Out (0 to 100). Freeze <- Button.Out with Toggle enabled.
[Input] Graphics Display;
[Input] float Signal;
[Input] float Freeze;
float[] values = new float[16];
int next;
float phase;

void OnStart() { Interval(100); }
void OnInterval()
{
    if (!Display.IsValid()) return;
    if (!Freeze)
    {
        phase += 12;
        float sample = Connected(""Signal"") ? Clamp(Signal, 0, 100) : 50 + 42*sin(phase);
        values[next] = sample;
        next = (next + 1) % 16;
    }
    else if (Display.egpHasObject(1)) return;

    Array points = array();
    for (int i = 0; i < 16; i++)
        points.Push(vec2(16 + 32*i, 448 - 3.5f * values[(next+i) % 16]));
    Display.egpLineStrip(1, points);
    Display.egpSize(1, 6);
    Display.egpColor(1, vec(57,205,186));
    Display.egpText(2, Connected(""Signal"") ? ""SIGNAL"" : ""DEMO"", vec2(256,64));
}
", " array clamp connected egpcolor egphasobject egplinestrip egpsize egptext interval isvalid oninterval onstart push sin vec vec2 " ) );
		items.Add( new SW2Example( "Graphics and HUD", "EGP pages", @"// Display <- Graphics Screen.EGP. Page <- Button.Out with Toggle enabled. Flip between Standby and Running.
// Rebuild the saved drawings on connection or clear. Restart discards both frames.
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
", " egpclear egpcolor egphasobject egploadframe egproundedbox egpsaveframe egpsettext egptextlayout isvalid ontick vec vec2 " ) );
		items.Add( new SW2Example( "Graphics and HUD", "EGP cursor", @"// Display <- Graphics Screen.EGP. Aim at the button as the chip owner.
// Press Reload over SELECT to toggle. Indicator.A <- Selected.
[Input] Graphics Display;
[Output] float Hover;
[Output] float Selected;
void OnKey(string action)
{
    if (action == ""reload"" && Display.IsValid() &&
        Display.egpObjectContainsPoint(1, Display.egpCursor(Owner())))
        Selected = 1 - Selected;
}
void OnTick()
{
    if (!Display.IsValid()) { Hover = 0; return; }
    Vector2 cursor = Display.egpCursor(Owner());
    Display.egpBox(1, vec2(256,256), vec2(240,80));
    Hover = Display.egpObjectContainsPoint(1, cursor);
    Display.egpColor(1, Hover ? vec(24,181,125) : vec(55,70,94));
    Display.egpText(2, Selected ? ""SELECTED"" : ""SELECT"", vec2(256,256));
    Display.egpCircle(3, cursor, vec2(5,5));
}
", " egpbox egpcircle egpcolor egpcursor egpobjectcontainspoint egptext isvalid onkey ontick owner vec vec2 " ) );
		items.Add( new SW2Example( "Graphics and HUD", "EGP tracker", @"// Display <- Graphics Screen.EGP. Target <- Entity Marker.Entity.
// Projects a ring along the owner's view ray through the screen.
[Input] Graphics Display;
[Input] Entity Target;

void OnTick()
{
    if (!Display.IsValid()) return;
    if (!Target.IsValid())
    {
        if (Display.egpHasObject(2)) Display.egpRemove(2);
        if (Display.egpHasObject(1)) Display.egpRemove(1);
        return;
    }
    Display.egp3DTracker(1,Target.Pos(),1);
    Display.egpCircleOutline(2,vec2(0,0),vec2(18,18));
    Display.egpParent(2,1);
    Display.egpColor(2,vec(255,160,40));
}
", " egp3dtracker egpcircleoutline egpcolor egphasobject egpparent egpremove isvalid ontick pos vec vec2 " ) );
		items.Add( new SW2Example( "Graphics and HUD", "EGP monitor", @"// Display <- Graphics Screen.EGP. Feed <- your Digital Screen.Memory.
// On a second chip run RGB noise with Screen <- the same 256 x 256 Digital Screen.Memory.
// Published counts EGP batches. The video itself can update independently.
[Input] Graphics Display;
[Input] Wirelink Feed;
[Output] float Published;

Wirelink last;
void OnStart() { Interval(200); }
void OnInput(string name)
{
    if (last.IsValid() && last != Display) last.egpRunOnQueue(0);
    last = Display;
    if (!Display.IsValid()) return;
    if (!Feed.IsValid())
    {
        Display.egpRunOnQueue(0);
        Display.egpClear();
        Display.egpText(2, ""NO FEED"", vec2(256,256));
        return;
    }
    Draw();
}
void OnInterval()
{
    if (Display.IsValid() && Feed.IsValid() && !Display.egpHasObject(1)) Draw();
}
void Draw()
{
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
", " draw egpbox egpclear egphasobject egpqueueclk egprunonqueue egptext entity interval isvalid onegpqueue oninput oninterval onstart setcolor setfont setmaterialfromscreen vec2 " ) );
		items.Add( new SW2Example( "Graphics and HUD", "Rally dashboard", @"// Display <- EGP HUD.EGP. Speed <- Speedometer.KPH. Heading <- Gyroscope.Yaw.
// Try two Values first (80 and 270). Press Use on the HUD or link a chair.
// Leave 0 to 512 unwired. This layout uses the chip owner’s viewport.
// The bar changes color above 100 km/h. Viewers counts connected drivers and guests.
[Input] Graphics Display;
[Input] float Speed;
[Input] float Heading;
[Output] float Viewers;
Wirelink last;
Vector2 previous;
void OnStart() { Interval(100); }
void OnEgpHudConnect(Wirelink screen, Entity player, float connected)
{
    if (screen == Display) Viewers = Display.egpConnectedUsers().Count();
}
void OnInterval()
{
    if (!Display.IsValid()) return;
    Vector2 size = egpScrSize();
    float x = Max(180, size.x / 2);
    float y = Max(48, size.y - 100);
    if (last != Display || previous != size || !Display.egpHasObject(3))
    {
        Display.egpClear();
        previous = size;
        Viewers = Display.egpConnectedUsers().Count();
        Display.egpRoundedBox(1, vec2(x,y), vec2(352,84));
        Display.egpColor(1, vec(9,24,38));
        Display.egpText(2, """", vec2(x,y-12));
        Display.egpAlign(2, 1, 1);
        Display.egpFont(2, ""Roboto"", 23);
        last = Display;
    }
    Display.egpSetText(2, Round(Speed) + "" km/h     "" + Round((Heading + 360) % 360) + "" deg"");
    float w = Max(1, 2 * Clamp(Speed, 0, 160));
    Display.egpBox(3, vec2(x-160 + w/2,y+18), vec2(w,10));
    Display.egpColor(3, Speed > 100 ? vec(255,131,75) : vec(61,216,163));
}
", " clamp count egpalign egpbox egpclear egpcolor egpconnectedusers egpfont egphasobject egproundedbox egpscrsize egpsettext egptext interval isvalid max onegphudconnect oninterval onstart round vec vec2 " ) );
		items.Add( new SW2Example( "Graphics and HUD", "Finish line", @"// Board <- EGP Emitter.EGP. Use the chip to count down from 3.
// Result <- Reaction Lights.TimeMs or Constant Value.Out. Try 245.
// Move the sign with the emitter's Position, Angle and Scale inputs.
[Input] Graphics Board;
[Input] float Result;
int seconds;
string message = ""READY"";
Wirelink last;
void OnUse()
{
    seconds = 3;
    message = ""3"";
    Timer(""race"", 1000, 4);
}
void OnTimer()
{
    seconds--;
    if (seconds > 0) message = """" + seconds;
    else if (seconds == 0) message = ""GO!"";
    else message = ""FINISH"";
}
void OnStart() { Interval(100); }
void OnInterval()
{
    if (!Board.IsValid()) return;
    if (last != Board || !Board.egpHasObject(2))
    {
        Board.egpClear();
        Board.egpRoundedBox(1, vec2(256,256), vec2(490,130));
        Board.egpColor(1, vec(12,37,59));
        Board.egpText(2, """", vec2(256,256));
        Board.egpFont(2, ""Roboto"", 60);
        Board.egpAlign(2, 1, 1);
        Board.egpColor(2, vec(255,209,94));
        last = Board;
    }
    string text = message;
    if (seconds < 0 && Result > 0) text = Round(Result) + "" ms"";
    Board.egpSetText(2, text);
}
", " egpalign egpclear egpcolor egpfont egphasobject egproundedbox egpsettext egptext interval isvalid oninterval onstart ontimer onuse round timer vec vec2 " ) );
		items.Add( new SW2Example( "World and players", "Rangefinder", @"// Display <- Graphics Screen.EGP. Move a prop above the chip.
// This single ray follows the chip's up axis. The dot disappears on a miss.
[Input] Graphics Display;
[Output] float Range;
[Output] float Hit;
void OnStart() { Interval(100); }
void OnInterval()
{
    Ranger ray = Ranger(1024);
    Hit = ray.Hit();
    Range = Hit ? ray.Distance() : 0;
    if (!Display.IsValid()) return;
    Display.egpCircle(1, vec2(256,256), vec2(230,230));
    Display.egpColor(1, vec(10,45,38));
    if (Hit)
    {
        Display.egpCircle(2, vec2(256,256-Range*0.2f), vec2(10,10));
        Display.egpColor(2, vec(70,255,140));
    }
    else if (Display.egpHasObject(2)) Display.egpRemove(2);
}
", " distance egpcircle egpcolor egphasobject egpremove hit interval isvalid oninterval onstart ranger vec vec2 " ) );
		items.Add( new SW2Example( "World and players", "Beacon", @"// Screen.A <- Distance. Indicator.A <- Found. Move a physics prop within 500.
// Try ""player"" in the class filter instead to find the nearest player.
[Output] Vector3 Position;
[Output] float Distance;
[Output] float Found;
void OnStart()
{
    FindIncludeClass(""prop_physics"");
    Interval(150);
}
void OnInterval()
{
    if (FindCanQuery()) FindInSphere(Entity().Pos(), 500);
    Entity target = FindClosest(Entity().Pos());
    Found = target.IsValid();
    Position = Found ? target.Pos() : vec(0);
    Distance = Found ? Entity().Distance(target) : 0;
}
", " distance entity findcanquery findclosest findincludeclass findinsphere interval isvalid oninterval onstart pos vec " ) );
		items.Add( new SW2Example( "World and players", "Treasure radar", @"// Display <- Graphics Screen.EGP. Place several props within 500 units.
// Use this chip to select one of up to six nearest props. Find its gold marker.
// The map follows the chip's axes. The hologram follows the world target.
[Input] Graphics Display;
[Output] float Targets;
int selected;
Entity marker;
Wirelink last;
void OnStart()
{
    FindIncludeClass(""prop_physics"");
    Interval(250);
}
void OnUse() { selected = (selected + 1) % Max(1, Targets); }
void OnInterval()
{
    if (!Display.IsValid())
    {
        if (marker.IsValid()) HoloDelete(1);
        return;
    }
    if (!FindCanQuery()) return;
    FindInSphere(Entity().Pos(), 500);
    Targets = Min(6, FindSortByDistance(Entity().Pos()));
    selected = selected % Max(1, Targets);
    if (last != Display || !Display.egpHasObject(1))
    {
        Display.egpClear();
        Display.egpCircle(1, vec2(256,256), vec2(246,246));
        Display.egpColor(1, vec(11,35,48));
        last = Display;
    }
    if (Targets == 0 && marker.IsValid()) HoloDelete(1);
    for (int i = 0; i < 6; i++)
    {
        if (i >= Targets)
        {
            if (Display.egpHasObject(i+2)) Display.egpRemove(i+2);
            continue;
        }
        Entity target = FindResult(i+1);
        Vector3 p = Entity().ToLocal(target.Pos());
        Vector2 dot = vec2(256 - p.y*0.45f, 256 - p.x*0.45f);
        Display.egpCircle(i+2, dot, vec2(8,8));
        Display.egpColor(i+2, i == selected ? vec(255,195,36) : vec(78,226,194));
        if (i == selected)
        {
            Vector3 above = target.Pos() + Vector3.Up * 40;
            if (!marker.IsValid() && HoloCanCreate())
                marker = HoloCreate(1, above, vec(0.2f));
            if (marker.IsValid())
            {
                HoloPos(1, above);
                HoloColor(1, vec(255,195,36));
            }
        }
    }
}
void OnStop() { HoloDelete(1); }
", " egpcircle egpclear egpcolor egphasobject egpremove entity findcanquery findincludeclass findinsphere findresult findsortbydistance holocancreate holocolor holocreate holodelete holopos interval isvalid max min oninterval onstart onstop onuse pos tolocal vec vec2 " ) );
		items.Add( new SW2Example( "World and players", "Balloon", @"// Target <- Entity Marker.Entity on your own movable prop.
// Lift <- Constant Value.Out. Try 1000. Enable <- Button.Out with Toggle enabled. Frozen props stay still.
[Input] float Enable;
[Input] Entity Target;
[Input] float Lift;

void OnTick()
{
    if (Enable && Target.IsValidPhysics())
    {
        Target.ApplyForce(Vector3.Up * Target.Mass() * Lift);
    }
}
", " applyforce isvalidphysics mass ontick " ) );
		items.Add( new SW2Example( "World and players", "Parcel scale", @"// Drop a movable prop onto this chip. Screen.A <- Mass.
// Optional Label <- Character LCD.Memory. Use the chip to clear the count.
[Input] Wirelink Label;
[Output] float Parcels;
[Output] float Mass;
Entity previous;
float last;
void OnTouch(Entity other)
{
    if (!other.IsValidPhysics() || other.IsPlayer()) return;
    if (previous == other && CurTime() - last < 0.5f) return;
    previous = other;
    last = CurTime();
    Parcels++;
    Mass = Round(other.Mass(), 1);
    if (Label.IsValid())
    {
        Label.WriteString(0, ""Mass "" + Mass + "" kg   "");
        Label[1023] = 1; // Display the new reading.
    }
}
void OnUse() { Parcels = 0; }
", " curtime isplayer isvalid isvalidphysics mass ontouch onuse round writestring " ) );
		items.Add( new SW2Example( "World and players", "Player directory", @"// Screen <- Console Screen.Memory. Use this chip to page through players.
// Optional Search <- Text Entry.Text. Disable Use must be off on Text Entry.
// Type part of a name to select a player. The first row shows name and range.
[Input] Wirelink Screen;
[Input] string Search;
[Output] float Online;
Array roster;
int page;
void Refresh()
{
    roster = Players();
    Online = roster.Count();
    page = page % Max(1, Online);
}
void OnStart() { Refresh(); Interval(500); }
void OnPlayerConnect() { Refresh(); }
void OnPlayerDisconnect() { Refresh(); }
void OnUse() { page = (page + 1) % Max(1, Online); }
void OnInput(string name)
{
    if (name != ""Search"" || Search == """") return;
    int index = roster.IndexOf(FindPlayerByName(Search));
    if (index >= 0) page = index;
}
void OnInterval()
{
    if (!Screen.IsValid()) return;
    Entity person = roster.GetEntity(page);
    string text = ""No player"";
    if (person.IsValid())
        text = person.GetName().Left(14) + ""  "" + Round(Entity().Distance(person)) + "" units"";
    // Cap the work even on a wide console. Each column takes two writes.
    int width = Min(Screen[2023], 30);
    for (int i = 0; i < width; i++)
    {
        Screen[2048+2*i] = i < text.Length ? text.ToUnicodeByte(i+1) : 32;
        Screen[2049+2*i] = 399;
    }
}
", " count distance entity findplayerbyname getentity getname indexof interval isvalid left max min oninput oninterval onplayerconnect onplayerdisconnect onstart onuse players refresh round tounicodebyte " ) );
		items.Add( new SW2Example( "World and players", "Landing records", @"// Jump as the chip owner. Screen.A <- AirMs. Screen.B <- BestMs.
// Best time is saved in this chip's local file. Restart to reload it.
// Use the chip to list the saved record. Deleting the chip removes its files.
[Output] float AirMs;
[Output] float BestMs;
[Output] string Status;
float jumped;
float flying;
float dirty;
float listing;
float loading;
string record = ""jumps/best"";

void OnStart()
{
    loading = FileLoad(record);
    Status = loading ? ""Loading"" : ""Storage unavailable"";
    Interval(200);
}
void OnJump(Entity who)
{
    if (who != Owner()) return;
    flying = 1;
    jumped = CurTime();
}
void OnLand(Entity who, float distance)
{
    if (!flying || who != Owner()) return;
    flying = 0;
    AirMs = Round((CurTime() - jumped) * 1000);
    if (AirMs > BestMs) { BestMs = AirMs; dirty = 1; }
}
void OnUse() { listing = 1; }
void OnInterval()
{
    if (loading) return;
    if (dirty && FileCanWrite())
    {
        if (FileWrite(record, JsonEncode(array(BestMs)))) dirty = 0;
    }
    else if (listing && FileCanList())
    {
        if (FileList(""jumps/"")) listing = 0;
    }
}
void OnFile(string name, float status)
{
    if (name != record) return;
    if (loading)
    {
        loading = 0;
        if (status != 1) { Status = ""No record yet""; return; }
        Array saved = JsonDecodeArray(FileRead());
        if (JsonError() != """" || saved.Count() != 1) { Status = ""Bad record""; return; }
        BestMs = Max(BestMs, saved[0]);
        Status = ""Loaded"";
    }
    else Status = status == 1 ? ""Saved"" : ""Store full"";
}
void OnFileList(string prefix, float status)
{
    Array names = FileReadList();
    Status = names.Count() ? names.GetString(0) : ""No files"";
}
", " array count curtime filecanlist filecanwrite filelist fileload fileread filereadlist filewrite getstring interval jsondecodearray jsonencode jsonerror max onfile onfilelist oninterval onjump onland onstart onuse owner round " ) );
		items.Add( new SW2Example( "World and players", "Damage log", @"// Mount on a damageable prop. Text Screen.Source <- History.
// Prop loss is sampled. Player events below are filtered to the owner.
// Use the chip to clear the last four entries.
[Output] string History;
string a;
string b;
string c;
void Note(string message)
{
    History = message + ""\n"" + a + ""\n"" + b + ""\n"" + c;
    c = b;
    b = a;
    a = message;
}
void OnDamage(float amount) { Note(""Prop -"" + Round(amount)); }
void OnPlayerDamage(Entity who, float amount)
{
    if (who == Owner()) Note(""Owner -"" + Round(amount));
}
void OnDeath(Entity who)
{
    if (who == Owner()) Note(""Down"");
}
void OnSpawn(Entity who)
{
    if (who == Owner()) Note(""Respawn"");
}
void OnUse() { History = """"; a = """"; b = """"; c = """"; }
", " note ondamage ondeath onplayerdamage onspawn onuse owner round " ) );
		return items;
	}
}
