# Expression 2 projects

Open **Chips, Gates → Expression 2**, right-click and search the **Library** for a project, device, event or function. Select a project to open a fresh draft. Validate it, close the editor and left-click to place the chip. For each arrow, use the Wiring Tool on the input at the left, then the output at the right. Use the Debugging Tool for numeric results or connect a Screen. Connect a string to Text Screen's `Source`. Right-click a placed chip with Expression 2 to inspect its console.

- Expand **Start here** for the introductory circuits. Select any category to show or hide its examples. **Collapse** closes them all. Search opens matching categories temporarily and **Clear** restores your previous choices.
- A Wirelink input can connect to a device's **Memory**, a second chip's permanent **Wirelink**, or a socket added with **Tools → Wirelink**. A Graphics input connects to **EGP**. Use devices you own. A live link alone does not guarantee a write will work.
- Use fresh memory and spare Drive IDs for recording projects. Some examples overwrite cells. A mounted device's ports can change with its settings. Enable **Two Rows** on Screen before wiring `B`. Use scalar speed for `KPH` and leave **Use array ports** off for `Socket.A`.
- **Reference** shows matching projects alongside call and event help. [Language and limits](Expression2.md) covers the S&Wire C# subset. [Graphics Screen](GraphicsScreen.md) explains the drawing model.

![Reaction Lights open in the Library next to WriteInput help](expression2-examples.png)

## Pick a project

| Build | Project | What to try |
| --- | --- | --- |
| Your first circuit | [Adder](#adder) | Connect two Values and read 5 on a Screen. |
| A tool for any S&Wire device | [Port Inspector](#port-inspector) | Page through the actual ports. Recheck after changing a preset. |
| A two-device game | [Reaction Lights](#reaction-lights) | Wait for green and beat a friend's time. Connect the result to [Finish line](#finish-line). |
| A music player | [Pocket Sequencer](#pocket-sequencer) | Play a tune, then add a [removable cartridge](#cartridge-jukebox). |
| A digital canvas | [Pixel Painter](#pixel-painter) | Paint with a tablet, undo a stroke, then try [growing a garden](#pixel-garden). |
| A race display | [Rally dashboard](#rally-dashboard) | Drive the gauges with Values first, then mount them in a vehicle. |
| A scavenger hunt | [Treasure radar](#treasure-radar) | Find the selected prop by its gold marker. |

## Wirelink index

Use **Port Inspector** for the named inputs and outputs on any S&Wire device, including a placed Wire Wheel. The tool adds a `Wirelink` output. An Expression 2 already has one. The native Sandbox Camera and TV use separate wiring adapters. `WriteInput` works on a free numeric input when you have write access. For other types, use ordinary wiring. Poll changing values with `OnInterval` or `OnTick`. A device can change while its link stays the same.

| Device output | Project |
| --- | --- |
| Multi-segment LCD.Memory | [Elevator](#elevator), [LCD stopwatch](#lcd-stopwatch), [Battery gauge](#battery-gauge), [RGB scanner](#rgb-scanner) |
| Oscilloscope.Memory | [Figure eight](#figure-eight) |
| Character LCD.Memory | [Pocket ticker](#pocket-ticker), [Parcel scale](#parcel-scale) |
| Console Screen.Memory | [Console meter](#console-meter), [Player directory](#player-directory) |
| Digital Screen.Memory | [Pixel sweep](#pixel-sweep), [RGB noise](#rgb-noise), [Pixel Painter](#pixel-painter), [Pixel garden](#pixel-garden), [EGP monitor](#egp-monitor) |
| Sound Emitter.Memory | [Pocket Sequencer](#pocket-sequencer) |
| Dupe Drive.Memory, Data Plug.Memory, Data Socket.Memory | [Cartridge jukebox](#cartridge-jukebox) |
| RAM.Memory, ROM.Memory | [RAM history](#ram-history), [ROM lookup](#rom-lookup) |
| Data Store.Memory, Array Gate.Memory | [Store vector](#store-vector), [Array sequence](#array-sequence) |
| Flash Drive.Memory, Optical Head.Memory | [Flash preset](#flash-preset), [Disk sector](#disk-sector) |
| Address Bus.Memory, Extended Bus.Memory | [Bus monitor](#bus-monitor), [Extended Bus setup](#extended-bus-setup) |
| Data Port.Memory, Data Rate.Memory | [Port bridge](#port-bridge), [Signal recorder](#signal-recorder) |
| Radio.Memory, Data Transferer.Memory | [Radio scoreboard](#radio-scoreboard), [Beam courier](#beam-courier) |
| Plug.Wirelink, Socket.Wirelink, Two-way Radio.Wirelink | [Link tester](#link-tester) |
| Expression 2.Wirelink | [Chip mailbox](#chip-mailbox), [Pit crew](#pit-crew) |
| Holo Emitter.Wirelink | [Holographic atom](#holographic-atom) |
| Graphics Screen.EGP, EGP HUD.EGP, EGP Emitter.EGP | [Dial](#dial), [Rally dashboard](#rally-dashboard), [Finish line](#finish-line) |

## Start here

### Adder

```csharp
// Add two numbers. Set two Values to 2 and 3.
// A and B <- Constant Value.Out. Screen.A <- Out. Expect 5.
[Input] float A;
[Input] float B;
[Output] float Out;

void OnTick()
{
    Out = A + B;
}
```

### Counter

```csharp
// Button and Reset <- separate Button.Pressed outputs.
// Seven Segment.Digit <- Count. Hold to count once. Reset wins a tie.
[Input] float Button;
[Input] float Reset;
[Output] float Count;

void OnInput(string name)
{
    if (name == "Button" && Rising(name)) Count++;
    if (Rising("Reset")) Count = 0;
}
```

### Oscillator

```csharp
// Oscilloscope.Y <- Wave. Enable Sweep for a one-second wave.
// Math.Sin takes radians. Try sin(Phase * 360) in degrees.
[Output] float Wave;
[Local] float Phase;

void OnTick()
{
    Phase = (Phase + TickInterval()) % 1;
    Wave = Math.Sin(Phase * Math.PI * 2f);
}
```

### Timer

```csharp
// Indicator.A <- Pulse. Toggle every half second for one blink per second.
// Try Timer("blink", 500) for just one change.
[Output] float Pulse;

void OnStart()
{
    Timer("blink", 500, 0);
}

void OnTimer(string name)
{
    Pulse = 1 - Pulse;
}
```

### Cruise

```csharp
// Speed <- Speedometer.KPH or Constant Value.Out. Target <- Constant Value.Out set to 50.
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
```

## Wirelink tools

### Port Inspector

```csharp
// Add Wirelink to a Button with Tools > Wirelink. Try any S&Wire device.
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
    if (!Device.IsValid()) { Report = "Connect Device"; Cells = 0; return; }
    if (page < ins.Count())
    {
        string pin = ins.GetString(page);
        Report = "IN " + pin + " " + Device.InputType(pin);
        return;
    }
    string port = outs.GetString(page - ins.Count());
    if (!Device.HasOutput(port)) { Report = "Use to refresh"; return; }
    string kind = Device.OutputType(port);
    Report = "OUT " + port + " " + kind;
    // Some built-in reference sockets also carry the default Number tag.
    if (kind == "Number" && port != "Memory" && port != "EGP")
        Report += " = " + Device.ReadOutput(port);
}
```

### Reaction Lights

```csharp
// Use this chip to arm a round. Wait for green, then press the Button.
// Tools > Wirelink on Button and Indicator. Leave Indicator.A free.
// Key <- Button.Wirelink. Light <- Indicator.Wirelink.
// Screen.A <- TimeMs. Text Screen.Source <- Status. Times use host steps.
[Input] Wirelink Key;
[Input] Wirelink Light;
[Output] float TimeMs;
[Output] string Status = "Use chip to start";
int stage;
float start;
float held;
Wirelink lamp;

void ResetRound(string message)
{
    StopTimer("go");
    if (lamp.IsValid()) lamp.WriteInput("A", 0);
    stage = 0;
    Status = message;
}
void OnUse()
{
    ResetRound("Connect both links");
    if (!Key.HasOutput("Pressed") || !Light.HasInput("A")) return;
    lamp = Light;
    if (!lamp.WriteInput("A", 0)) { Status = "Free Indicator.A"; return; }
    if (Key.ReadOutput("Pressed")) { Status = "Release then retry"; return; }
    held = 0;
    TimeMs = 0;
    stage = 1;
    Status = "Wait for green";
    Timer("go", RandInt(1000, 3000));
}
void OnTimer()
{
    if (!lamp.WriteInput("A", 1)) { ResetRound("Cannot light A"); return; }
    start = CurTime();
    stage = 2;
    Status = "GO!";
}
void OnInput() { if (stage) ResetRound("Link changed"); }
void OnTick()
{
    if (!stage) return;
    float down = Key.ReadOutput("Pressed");
    if (down && !held)
    {
        if (stage == 1) ResetRound("Too early!");
        else
        {
            TimeMs = Round((CurTime() - start) * 1000);
            ResetRound("Use to retry");
        }
    }
    held = down;
}
void OnStop() { ResetRound("Stopped"); }
```

### Trace a wire

```csharp
// Feed <- Constant Value.Out. Screen.A <- Echo. Wire a second screen too.
// Use the chip to count destinations. Compare Feed with the named read.
[Input] float Feed;
[Output] float Echo;
[Output] float Screens;

void OnTick()
{
    Entity source = IoInputEntity("Feed");
    Wirelink device = Wirelink(source);
    Echo = device.ReadOutput("Out");
}
void OnUse() { Screens = IoOutputEntities("Echo").Count(); }
```

### Patch panel

```csharp
// Add Wirelink to a Constant Value set to 7. Source <- Constant Value.Wirelink.
// Leave Patch empty. Screen.A <- Echo. Use this chip to connect its own
// Patch input to Constant Value.Out. Use again to remove only that connection.
[Input] Wirelink Source;
[Input] float Patch;
[Output] float Echo;
[Output] string Status;
Entity patched;

void OnUse()
{
    if (Connected("Patch"))
    {
        if (!patched.IsValid() || IoInputEntity("Patch") != patched)
        {
            Status = "Patch busy";
            return;
        }
        if (DeleteWire(Entity(), "Patch")) Status = "Removed";
        return;
    }
    if (!Source.HasOutput("Out")) { Status = "Check link"; return; }
    if (CreateWire(Entity(), "Patch", Source.Entity(), "Out"))
    {
        patched = Source.Entity();
        Status = "Connected";
    }
    else Status = "Cannot connect";
}
void OnTick() { Echo = Patch; }
```

## Music and cartridges

### Pocket Sequencer

```csharp
// Sound <- Sound Emitter.Memory. Leave Repeat off. Pick a sound in the tool.
// Use this chip to start or stop. Optional Tempo <- Constant Value.Out (60 to 240 BPM).
// The pattern holds semitones above the base pitch. Negative steps are rests.
[Input] Wirelink Sound;
[Input] float Tempo;
[Output] float Step;
[Output] string Status = "Use to play";
Array tune;
Wirelink speaker;
float running;

void Silence()
{
    StopTimer("beat");
    if (speaker.IsValid()) speaker.WriteCell(5, 1);
    running = 0;
    Status = "Stopped";
}
void Beat()
{
    float note = tune[Step];
    if (note < 0) speaker.WriteCell(5, 1);
    else
    {
        speaker.WriteCell(2, Pow(2, note / 12));
        if (!speaker.WriteCell(4, 1)) { Silence(); Status = "Check sound"; return; }
    }
    Step = (Step + 1) % tune.Count();
    float bpm = Connected("Tempo") ? Clamp(Tempo, 60, 240) : 120;
    Timer("beat", 30000 / bpm);
}
void OnUse()
{
    if (running) { Silence(); return; }
    if (!Sound.HasInput("Play")) { Status = "Link sound"; return; }
    speaker = Sound;
    if (!speaker.WriteCell(1, 0.35f)) { Status = "Write denied"; return; }
    tune = array(0, 7, 3, 10, -1, 7, 12, 3);
    running = 1;
    Step = 0;
    Status = "Playing";
    Beat();
}
void OnTimer() { if (running) Beat(); }
void OnInput(string name) { if (name == "Sound" && running) Silence(); }
void OnStop() { Silence(); }
```

### Cartridge jukebox

```csharp
// Slot <- Data Plug.Memory. Data Socket.Memory <- fresh Dupe Drive.Memory.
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
    if (name == "Slot" || name == "Sound") StopSong();
    if (name != "Record" || !Rising(name)) return;
    StopSong();
    Status = "Dock a drive";
    if (!Slot.ReadOutput("Connected")) return;
    Array notes = array(0, 3, 5, 7, 12, 7, 5, 3);
    if (Remix) notes = array(12, -1, 7, 10, 5, 3, 2, 0);
    // Mark incomplete first. Only publish the length after a full write.
    if (!Slot.WriteCell(0, 0) || Slot.WriteArray(1, notes) != 8 || !Slot.WriteCell(0, 8))
        Status = "Record failed";
    else Status = "Saved";
    notice = 1;
    Timer("notice", 750);
}
void OnTimer() { notice = 0; }
void OnTick()
{
    if (ready && !Slot.ReadOutput("Connected")) StopSong();
}
void OnInterval()
{
    if (!Slot.ReadOutput("Connected") || !Sound.HasInput("Play"))
    {
        if (ready) StopSong();
        Status = "Dock and link sound";
        return;
    }
    if (notice) return;
    if (Slot[0] != 8) { if (ready) StopSong(); Status = "Record a song"; return; }
    // Read the current cartridge even if it changed between beats.
    Array song = Slot.ReadArray(1, 8);
    if (!ready)
    {
        speaker = Sound;
        if (!speaker.WriteCell(1, 0.35f)) { Status = "Sound denied"; return; }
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
    Status = "Playing";
}
void OnStop() { StopSong(); }
```

## Pixels and text

### Figure eight

```csharp
// Screen <- Oscilloscope.Memory. Leave Sweep off and Full Scale at 1.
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
```

### Pocket ticker

```csharp
// Sign <- Character LCD.Memory. Watch the greeting scroll on row one.
// Optional Message <- Text Entry.Text and Submit <- Text Entry.Entered.
// Turn off Disable Use on Text Entry. Submit once to keep the message.
[Input] Wirelink Sign;
[Input] string Message;
[Input] float Submit;
[Output] float Written;
string banner = "Hello S&Wire!   ";
int offset;

void OnStart() { Interval(200); }
void OnInput(string name)
{
    if (name == "Submit" && Rising(name))
    {
        banner = Message.Left(160) + "   ";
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
```

### Console meter

```csharp
// Screen <- Console Screen.Memory. Level <- Constant Value.Out (0 to 100).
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
    string title = "LEVEL " + Round(level) + "%    ";
    for (int i = 0; i < Min(columns, title.Length); i++)
        PutChar(i, 0, title.ToUnicodeByte(i + 1), 999);
    if (Screen[2024] < 2) return;
    int width = Min(columns, 12);
    for (int i = 0; i < width; i++)
        PutChar(i, 1, 35, i * 100 < level * width ? 92 : 222);
}
```

### Pixel sweep

```csharp
// Screen <- Digital Screen.Memory. Watch the middle row at any size.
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
```

### RGB noise

```csharp
// Screen <- 256 x 256 Digital Screen.Memory (RGB on).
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
    if (!Screen.IsValid()) { Status = "Link screen"; return; }
    if (Screen[1048573] != 256 || Screen[1048572] != 256)
    {
        Status = "Set 256 x 256";
        return;
    }
    Screen[1048569] = 2;
    pixels.Randomize(0, 16777215);
    if (Screen.WritePixels(pixels)) { Frames++; Status = "Running"; }
    else { Rejected++; Status = "Frame rejected"; }
}
```

### Pixel Painter

```csharp
// Screen <- Digital Screen.Memory. Pad <- Graphics Tablet.Wirelink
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
    if (action == "reload") brush = brush == 16753920 ? 65535 : 16753920;
}
void OnInput(string name)
{
    if (name == "Screen") { count = 0; drawing = 0; }
    if (name == "Undo" && Rising(name)) undoing = 1;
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
        if (count == 0 && !Pad.ReadOutput("Use")) undoing = 0;
        return;
    }
    if (!Pad.ReadOutput("OnScreen") || !Pad.ReadOutput("Use")) { drawing = 0; return; }
    if (!drawing) { count = 0; drawing = 1; }
    if (count == cells.Length) return;
    Screen[1048569] = 2;
    int x = Clamp(Floor(Pad.ReadOutput("X") * w), 0, w - 1);
    int y = Clamp(Floor(Pad.ReadOutput("Y") * h), 0, h - 1);
    int address = y * w + x;
    if (Screen[address] == brush) return;
    colors[count] = Screen[address];
    cells[count] = address;
    count++;
    Screen[address] = brush;
}
```

### Pixel garden

```csharp
// Screen <- default 32 x 16 Digital Screen.Memory. Use the chip to plant.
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
```

## Multi-segment LCD

### Elevator

```csharp
// Pick Elevator and Low bit first. Screen <- Multi-segment LCD.Memory.
// Direction <- Constant Value.Out. Try 1 for up, -1 for down and 0 to stop.
[Input] Wirelink Screen;
[Input] float Direction;

void OnInput(string name)
{
    if (!Screen.IsValid()) return;
    Screen[0] = 102; // B + C + F + G light the digit 4.
    Screen[1] = Direction > 0 ? 1 : (Direction < 0 ? 2 : 0);
}
```

### LCD stopwatch

```csharp
// Pick Clock and Low bit first. Screen <- Multi-segment LCD.Memory.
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
```

### Battery gauge

```csharp
// Pick Battery and Low bit first. Screen <- Multi-segment LCD.Memory.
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
```

### RGB scanner

```csharp
// Pick RGB matrix and Low bit first. Screen <- Multi-segment LCD.Memory.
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
```

## Memory and buses

### RAM history

```csharp
// Memory <- RAM.Memory. Sample <- Constant Value.Out. Clock <- Button.Pressed.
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
    if (name == "Memory") { next = 0; filled = 0; Mean = 0; Saved = 0; }
    if (name != "Clock" || !Rising(name)) return;
    Overwritten = Memory[next];
    Saved = Memory.WriteCell(next, Sample);
    if (!Saved) return;
    filled = Min(8, filled + 1);
    Mean = Memory.ReadArray(0, filled).Average();
    next = (next + 1) % 8;
}
```

### ROM lookup

```csharp
// Memory <- ROM.Memory. Address <- Constant Value.Out. Set ROM Values to 10 20 30.
// Address 1 gives 20. ROM starts writable. Wire 0 to AllowWrite to protect addressed cells.
[Input] Wirelink Memory;
[Input] int Address;
[Output] float Out;

void OnTick()
{
    Out = Memory[Address];
}
```

### Store vector

```csharp
// Store <- Data Store.Memory. Point <- GPS.Vector. Save <- Button.Pressed.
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
    if (Rising("Save"))
    {
        coords[0] = Point.x;
        coords[1] = Point.y;
        coords[2] = Point.z;
        Written = Store.WriteArray(0, coords);
    }
    Saved = vec(Store[0], Store[1], Store[2]);
    Distance = (Saved - Point).Length();
}
```

### Array sequence

```csharp
// Bank <- Array Gate.Memory. Place Gate > Collections > Array Gate.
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
    if (name == "Load" && Rising(name)) Written = Bank.WriteArray(1, array(1, 3, 5, 8));
}

void OnInterval()
{
    Out = Bank[1 + step];
    step = (step + 1) % 4;
}
```

### Flash preset

```csharp
// Drive <- Flash Drive.Memory. Use a spare drive ID. Try a second drive with the same owner and ID.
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
    if (name == "Drive") OK = 0;
    if (!Rising(name) || (name != "Save" && name != "Load")) return;
    OK = 0;
    int address = Floor(Slot);
    if (address < 0 || address >= Drive.ReadOutput("Capacity")) return;
    if (name == "Save") OK = Drive.WriteCell(address, Value);
    else { Preset = Drive[address]; OK = 1; }
}
```

### Port bridge

```csharp
// Port <- Data Port.Memory. Data Port.Port0 <- Constant Value.Out set to 12.
// Screen.A <- Data Port.Port1. Expect 24. Reads sample inputs and writes drive outputs.
[Input] Wirelink Port;
[Output] float Received;

void OnTick()
{
    if (!Port.IsValid()) return;
    Received = Port[0];
    Port[1] = Received * 2;
}
```

### Bus monitor

```csharp
// Bus <- Address Bus.Memory. Address Bus.Memory1 <- ROM.Memory.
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
```

### Extended Bus setup

```csharp
// Bus <- fresh Extended Bus.Memory. Extended Bus.Memory1 <- ROM.Memory.
// Set ROM Values to 123 456. Use the chip once to map the first bank.
// A and B should read 123 and 456. Setup changes the first two registers.
[Input] Wirelink Bus;
[Output] float A;
[Output] float B;
[Output] float Mapped;
void OnUse()
{
    if (!Bus.HasInput("Memory8")) return;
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
```

### Disk sector

```csharp
// Head <- Optical Head.Memory. Leave the head's numeric inputs unwired.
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
    if (name != "Write" || !Rising(name)) return;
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
```

### Signal recorder

```csharp
// Log <- Data Rate.Memory. Data Rate.Source <- RAM.Memory. Set Smooth to 0.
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
    Rate = Log.ReadOutput("HiSpeed_DataRate");
}
```

## Data transfer

### Radio scoreboard

```csharp
// RadioLink <- Radio.Memory. ScoreA and ScoreB <- two Button.Pressed outputs.
// Match Channel and Secure on two Radios. Use a spare secure channel.
// Screen.A and B <- the other Radio's 1 and 2. Use the chip to reset both.
[Input] Wirelink RadioLink;
[Input] float ScoreA;
[Input] float ScoreB;
[Output] float OK;
void OnInput(string name)
{
    if (!Rising(name) || (name != "ScoreA" && name != "ScoreB")) return;
    // Shared cell 0 corresponds to numbered line 1 on receiving radios.
    int line = name == "ScoreA" ? 0 : 1;
    OK = RadioLink.WriteCell(line, RadioLink[line] + 1);
}
void OnUse() { OK = RadioLink.WriteArray(0, array(0, 0)) == 2; }
```

### Beam courier

```csharp
// Link <- Data Transferer.Memory. Aim the transferer at a fresh Data Store.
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
    Linked = Link.ReadOutput("Linked");
    Outgoing = Link[0];
    // Output A is the last incoming value. Default Zero can age it out.
    Received = Link.ReadOutput("A");
}
```

### Link tester

```csharp
// Dock a Plug and Socket on matching channels. Use Tools > Wirelink on the Plug.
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
void OnUse() { index = (index + 1) % (Link.HasOutput("H") ? 8 : 4); }
void OnTick()
{
    Paired = Link.ReadOutput("Connected");
    Line = "ABCDEFGH".Substring(index, 1);
    // Plain connectors only read the other end's inputs. Send using an ordinary wire.
    Remote = Paired ? Link[index] : 0;
    Pin = Paired ? Link.ReadOutput(Line) : 0;
}
```

### Chip mailbox

```csharp
// Place two copies you own. Peer <- the other Expression 2.Wirelink on each.
// Send <- Button.Pressed. Text Screen.Source <- Inbox. Send a reply from chip two.
// Cell 32 counts repeat messages. Reading Wirelink() checks this chip's inbox.
[Input] Wirelink Peer;
[Input] float Send;
[Output] string Inbox;
[Output] float Received;
void OnTick()
{
    if (Rising("Send") && Peer.IsValid()) {
        if (Peer.WriteString(0, "Hello from E2") == 13)
            Peer[32] = Peer[32] + 1;
    }
    Received = Wirelink()[32];
    Inbox = Wirelink().ReadString(0);
}
```

### Pit crew

```csharp
// Two copies with the same owner. Peer <- other chip.Wirelink on BOTH.
// Use either chip. Its peer receives a ready signal and a vector checkpoint,
// then replies with a table. Text Screen.Source <- Report on each.
[Input] Wirelink Peer;
[Output] string Report;
[Output] float Ready;
[Output] Vector3 Checkpoint;
void OnUse()
{
    if (!Peer.IsValid()) { Report = "Wire both chips"; return; }
    SignalSendDirect(Peer.Entity(), "ready", 1);
    Report = DsSendDirect("point", Peer.Entity(), Entity().Pos()) ? "Sent" : "No receiver";
}
void OnSignal(string name, float value)
{
    if (name == "ready" && SignalSender() == Peer.Entity()) Ready = value;
}
void OnDataSignal(string name)
{
    if (name != "point" || DsGetSender() != Peer.Entity() || !Ready) return;
    Checkpoint = DsGetVector();
    Table reply = table();
    reply.SetNumber("distance", Round((Checkpoint - Entity().Pos()).Length()));
    Report = SendRemoteEvent(Peer.Entity(), reply) ? "Replied" : "Reply failed";
    Ready = 0;
}
void OnRemote(Entity sender)
{
    if (sender == Peer.Entity()) Report = "Range " + DsGetTable().GetNumber("distance");
}
```

## Graphics and HUD

### Holographic atom

```csharp
// Place a Holo Emitter facing up. Set Max fade time to 0.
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
```

### Dial

```csharp
// Display <- Graphics Screen.EGP. Leave Degrees open for a six-second sweep.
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
    Out = Connected("Degrees") ? Degrees : (Out + 60*TickInterval()) % 360;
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
```

### EGP compass

```csharp
// Display <- Graphics Screen.EGP. Heading <- Gyroscope.Yaw or Constant Value.Out.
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
        Display.egpText(3,"N",vec2(256,32));
        Display.egpFont(3,"Roboto",30);
        last = Display;
    }
    Display.egpAngle(1, -Heading);
}
```

### EGP chart

```csharp
// Display <- Graphics Screen.EGP. Free-running sine trace until Signal connects.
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
        float sample = Connected("Signal") ? Clamp(Signal, 0, 100) : 50 + 42*sin(phase);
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
    Display.egpText(2, Connected("Signal") ? "SIGNAL" : "DEMO", vec2(256,64));
}
```

### EGP pages

```csharp
// Display <- Graphics Screen.EGP. Page <- Button.Out with Toggle enabled. Flip between Standby and Running.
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
        Display.egpTextLayout(2,"Standby",vec2(256,256),vec2(340,140));
        Display.egpSaveFrame("off");
        Display.egpColor(1,vec(15,129,85));
        Display.egpSetText(2,"Running");
        Display.egpSaveFrame("on");
        current = -1;
        last = Display;
    }
    if (current != Page)
    {
        Display.egpLoadFrame(Page > 0 ? "on" : "off");
        current = Page;
    }
}
```

### EGP cursor

```csharp
// Display <- Graphics Screen.EGP. Aim at the button as the chip owner.
// Press Reload over SELECT to toggle. Indicator.A <- Selected.
[Input] Graphics Display;
[Output] float Hover;
[Output] float Selected;
void OnKey(string action)
{
    if (action == "reload" && Display.IsValid() &&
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
    Display.egpText(2, Selected ? "SELECTED" : "SELECT", vec2(256,256));
    Display.egpCircle(3, cursor, vec2(5,5));
}
```

### EGP tracker

```csharp
// Display <- Graphics Screen.EGP. Target <- Entity Marker.Entity.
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
```

### EGP monitor

```csharp
// Display <- Graphics Screen.EGP. Feed <- your Digital Screen.Memory.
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
        Display.egpText(2, "NO FEED", vec2(256,256));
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
    EgpObject label = Display.egpText(2,"LIVE",vec2(256,40));
    label.setFont("Roboto",28);
    label.setColor(80,230,160,255);
}

void OnEgpQueue()
{
    if (egpQueueClk(Display)) Published++;
}
```

### Rally dashboard

```csharp
// Display <- EGP HUD.EGP. Speed <- Speedometer.KPH. Heading <- Gyroscope.Yaw.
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
        Display.egpText(2, "", vec2(x,y-12));
        Display.egpAlign(2, 1, 1);
        Display.egpFont(2, "Roboto", 23);
        last = Display;
    }
    Display.egpSetText(2, Round(Speed) + " km/h     " + Round((Heading + 360) % 360) + " deg");
    float w = Max(1, 2 * Clamp(Speed, 0, 160));
    Display.egpBox(3, vec2(x-160 + w/2,y+18), vec2(w,10));
    Display.egpColor(3, Speed > 100 ? vec(255,131,75) : vec(61,216,163));
}
```

### Finish line

```csharp
// Board <- EGP Emitter.EGP. Use the chip to count down from 3.
// Result <- Reaction Lights.TimeMs or Constant Value.Out. Try 245.
// Move the sign with the emitter's Position, Angle and Scale inputs.
[Input] Graphics Board;
[Input] float Result;
int seconds;
string message = "READY";
Wirelink last;
void OnUse()
{
    seconds = 3;
    message = "3";
    Timer("race", 1000, 4);
}
void OnTimer()
{
    seconds--;
    if (seconds > 0) message = "" + seconds;
    else if (seconds == 0) message = "GO!";
    else message = "FINISH";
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
        Board.egpText(2, "", vec2(256,256));
        Board.egpFont(2, "Roboto", 60);
        Board.egpAlign(2, 1, 1);
        Board.egpColor(2, vec(255,209,94));
        last = Board;
    }
    string text = message;
    if (seconds < 0 && Result > 0) text = Round(Result) + " ms";
    Board.egpSetText(2, text);
}
```

## World and players

### Rangefinder

```csharp
// Display <- Graphics Screen.EGP. Move a prop above the chip.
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
```

### Beacon

```csharp
// Screen.A <- Distance. Indicator.A <- Found. Move a physics prop within 500.
// Try "player" in the class filter instead to find the nearest player.
[Output] Vector3 Position;
[Output] float Distance;
[Output] float Found;
void OnStart()
{
    FindIncludeClass("prop_physics");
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
```

### Treasure radar

```csharp
// Display <- Graphics Screen.EGP. Place several props within 500 units.
// Use this chip to select one of up to six nearest props. Find its gold marker.
// The map follows the chip's axes. The hologram follows the world target.
[Input] Graphics Display;
[Output] float Targets;
int selected;
Entity marker;
Wirelink last;
void OnStart()
{
    FindIncludeClass("prop_physics");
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
```

### Balloon

```csharp
// Target <- Entity Marker.Entity on your own movable prop.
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
```

### Parcel scale

```csharp
// Drop a movable prop onto this chip. Screen.A <- Mass.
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
        Label.WriteString(0, "Mass " + Mass + " kg   ");
        Label[1023] = 1; // Display the new reading.
    }
}
void OnUse() { Parcels = 0; }
```

### Player directory

```csharp
// Screen <- Console Screen.Memory. Use this chip to page through players.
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
    if (name != "Search" || Search == "") return;
    int index = roster.IndexOf(FindPlayerByName(Search));
    if (index >= 0) page = index;
}
void OnInterval()
{
    if (!Screen.IsValid()) return;
    Entity person = roster.GetEntity(page);
    string text = "No player";
    if (person.IsValid())
        text = person.GetName().Left(14) + "  " + Round(Entity().Distance(person)) + " units";
    // Cap the work even on a wide console. Each column takes two writes.
    int width = Min(Screen[2023], 30);
    for (int i = 0; i < width; i++)
    {
        Screen[2048+2*i] = i < text.Length ? text.ToUnicodeByte(i+1) : 32;
        Screen[2049+2*i] = 399;
    }
}
```

### Landing records

```csharp
// Jump as the chip owner. Screen.A <- AirMs. Screen.B <- BestMs.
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
string record = "jumps/best";

void OnStart()
{
    loading = FileLoad(record);
    Status = loading ? "Loading" : "Storage unavailable";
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
        if (FileList("jumps/")) listing = 0;
    }
}
void OnFile(string name, float status)
{
    if (name != record) return;
    if (loading)
    {
        loading = 0;
        if (status != 1) { Status = "No record yet"; return; }
        Array saved = JsonDecodeArray(FileRead());
        if (JsonError() != "" || saved.Count() != 1) { Status = "Bad record"; return; }
        BestMs = Max(BestMs, saved[0]);
        Status = "Loaded";
    }
    else Status = status == 1 ? "Saved" : "Store full";
}
void OnFileList(string prefix, float status)
{
    Array names = FileReadList();
    Status = names.Count() ? names.GetString(0) : "No files";
}
```

### Damage log

```csharp
// Mount on a damageable prop. Text Screen.Source <- History.
// Prop loss is sampled. Player events below are filtered to the owner.
// Use the chip to clear the last four entries.
[Output] string History;
string a;
string b;
string c;
void Note(string message)
{
    History = message + "\n" + a + "\n" + b + "\n" + c;
    c = b;
    b = a;
    a = message;
}
void OnDamage(float amount) { Note("Prop -" + Round(amount)); }
void OnPlayerDamage(Entity who, float amount)
{
    if (who == Owner()) Note("Owner -" + Round(amount));
}
void OnDeath(Entity who)
{
    if (who == Owner()) Note("Down");
}
void OnSpawn(Entity who)
{
    if (who == Owner()) Note("Respawn");
}
void OnUse() { History = ""; a = ""; b = ""; c = ""; }
```

## Review and acceptance

Based on [Wiremod d2535e0](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce). See the [original link API](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities/gmod_wire_expression2/core/wirelink.lua), [EGP tool](https://github.com/wiremod/wire/blob/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/wire/stools/egp.lua) and [device sources](https://github.com/wiremod/wire/tree/d2535e0ae77755695079c32d7b75c7dba528f3ce/lua/entities). S&Wire provides numeric named writes to free inputs, its own configurable screen grids and a separate transferer memory view. Plain connectors sample the peer's input lines. Use the data pair to access remote storage.

| Workflow | Check |
| --- | --- |
| Library and Reference | Search by device, API and event, open a result with an unsaved draft, then return to the draft. Compile and bind every template. Check all host events have examples. |
| Port Inspector and Reaction Lights | Compare the available names with mounted devices. Test held and early presses, an occupied input, a removed link and successful rearming. |
| Memory and links | Read 123 and 456 through each bus. Check protected writes, a disconnected cartridge, swapping songs, remote signals in both directions, a broken beam and different sampling rates. |
| Pixel, text and audio | Test late wiring and clear, one-row screens, changing dimensions, rejected frames, visible brush strokes, rests, pitch and silence after eject or restart. |
| Players and graphics | Inspect the HUD from the driver and a guest, the world sign from both sides of the finish and a roster after joining and leaving. Check messages between two owned chips and an unrelated owner. |
| World and storage | Check saved records after program restart, missing data, contact with a prop, a disappearing target and cleanup on replacement. Check the host quota with a full scene. |

**Verification on 21 December 2026.** The s&box editor compiled and bound all 49 projects. The tests compared Port Inspector results with mounted device ports, covered all 23 host events in the compiled examples and exercised selected wired projects. In scripted single-player Play, the Library opened Reaction Lights, a simulated press scored and cleared the lamp, Player directory counted the local player, Pixel garden advanced and the jukebox stopped its Sound Emitter on eject. The screenshot above is from that session. Physical input, listening to audio, additional clients and a packaged Workshop build still need separate checks.
