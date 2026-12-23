// Authored separately from the one-line toolgun hints. Only build the selected
// guide, and only while it is open. Keep port spelling identical to the wiring HUD.
public sealed class SWGuideRow
{
	public string Page;
	public string Title;
	public string Text;
	public string Names;
	public string Example;
}

public sealed class SWGuide
{
	public string Summary;
	public List<SWGuideRow> Rows = new List<SWGuideRow>();

	void Row( string page, string title, string text, string names = null, string example = null )
	{
		Rows.Add( new SWGuideRow { Page = page, Title = title, Text = text, Names = names ?? title, Example = example } );
	}
	void Start( string summary, string first )
	{
		Summary = summary;
		Tip( "Try it", first );
	}
	void Tip( string title, string text ) { Row( "Setup", title, text ); }
	void In( string names, string text, string all = null ) { Row( "Inputs", names, text, all ); }
	void Out( string names, string text, string all = null ) { Row( "Outputs", names, text, all ); }
	void Cell( string title, string text ) { Row( "Memory", title, text ); }

	string Series( string prefix, int count, string suffix = "" )
	{
		string names = "";
		for ( int i = 1; i <= count; i++ ) names += (i == 1 ? "" : ", ") + prefix + i + suffix;
		return names;
	}

	const string Lines = "A, B, C, D, E, F, G, H";
	const string WriteAccess = "For E2 writes, the chip and device must have the same owner and be within 8,192 units of each other.";

	void Memory( string map = null )
	{
		In( "AddrRead", "Choose the address to read. The value appears on Out." );
		Out( "Out", "The number stored at AddrRead. An unused address reads as zero." );
		Link( map );
	}
	void Link( string map )
	{
		Out( "Memory", "Connect a Read Port, Write Port or E2 Wirelink input here. Open the Memory tab for the address map." );
		if ( map == null ) return;
		Cell( "Addresses", map );
		Cell( "Read and write from E2", "Connect an E2 Wirelink input named Device to Memory. Read a cell with Device[address]. Use Device.WriteCell(address, value) to write and check whether it succeeded." );
		Cell( "If reads work but writes fail", WriteAccess + " Check any write protection on the device too." );
	}
	void ScreenMemory( string title, string result, string program )
	{
		Memory();
		Cell( "Connect Expression 2", "Paste this into a new E2 chip. Wire the chip’s Screen input to the display’s Memory output. Leave the other inputs free. " + WriteAccess );
		Row( "Memory", title, result, null, "[Input] Wirelink Screen;\n" + program );
	}

	void Displays( string id )
	{
		switch ( id )
		{
			case "SWPlaceDigital":
				Start( "Draw a picture one pixel at a time, or send a whole frame from Expression 2.", "Hold Clk at 0. Set PixelX and PixelY to 0 and PixelG to 255. Send 1 to Clk, then 0. The top left pixel lights up in the Ink color." );
				Tip( "Screen model", "Pick a design, then use Aspect ratio and Screen scale to size the picture. The opening follows the picture on every model." );
				Tip( "Size and sharpness", "The grid starts at 32 × 16. Match resolution keeps pixels square. Change Screen scale to enlarge the panel without losing the picture. Changing resolution or color mode clears it." );
				Tip( "Full color", "Enable RGB for separate red, green and blue wires. Set PixelR and PixelG to 255 and PixelB to 0 for yellow." );
				In( "PixelX, PixelY", "Column from the left and row from the top. Both start at 0." );
				In( "PixelG", "Brightness from 0 to 255 in the default mode. With RGB on, this sets green." );
				In( "PixelR, PixelB", "Red and blue levels from 0 to 255 when using separate channels." );
				In( "Clk", "Starts on. While on, changing a coordinate or color also draws. Set it to 0 between dots to avoid leaving a trail." );
				In( "Clear, Flood", "Pulse Clear for black or Flood to paint every pixel with the current pen color." );
				In( "FillColor", "Changing this number fills the screen. Use the encoding for the current color mode." );
				In( "ClearRow, ClearCol", "Change the row or column number to erase that line, counting from 0." );
				In( "ClearColumn", "Pulse to erase the column at PixelX, even if the pen hasn’t moved." );
				ScreenMemory( "Try a green dot", "Set the color mode to packed RGB and light the top left pixel. Connect a Screen to Width to see how many pixels fit in a row.",
					"[Output] float Width;\nvoid OnTick()\n{\n    Screen[1048569] = 2;\n    Screen[0] = 65280;\n    Width = Screen[1048573];\n}" );
				Cell( "Pixel addresses", "Count across each row. Pixel number = y × width + x. Read or write that cell in every mode except 1. Memory writes work even with Clk at 0." );
				Cell( "1048569  ·  Color mode", "Read or write 0–4. A change clears the picture. The RGB setting starts you in mode 2 when on and 4 when off." );
				Cell( "0  ·  RGB plus gray", "Use six digits. Each of the first three digits adds 28 steps of red, green or blue. The last three add equal brightness to all channels." );
				Cell( "1  ·  Separate channels", "Multiply the pixel number by 3. Write red there, green in the next cell and blue in the third, each from 0 to 255." );
				Cell( "2  ·  Packed RGB", "Use red × 65536 + green × 256 + blue. For a whole frame, call WritePixels with one integer per pixel. Ordinary frames can contain up to 65,536 pixels. If it returns 0, check the size and try again next tick." );
				Cell( "3  ·  Decimal RGB", "Use three digits per channel in red, green, blue order. Large values can lose precision. Use mode 2 for exact colors." );
				Cell( "4  ·  Ink", "Write 0 for black through 255 for the full Ink color." );
				Cell( "1048570, 1048571  ·  Erase a line", "Write the row number to 1048570 or column number to 1048571. These commands read back as 0." );
				Cell( "1048572, 1048573  ·  Resolution", "Read or set height at 1048572 and width at 1048573. Each accepts 1–512. Resize before drawing." );
				Cell( "1048574  ·  Fill", "Write a color to cover the screen. In mode 1 use packed RGB for this command. Write 0 to clear. Reads return 0." );
				Cell( "1048575  ·  Pen clock", "Read or set the wire input clock. Writing this register alone does not draw a dot." );
				break;

			case "SWPlaceConsolescreen":
				Start( "Write colored letters at fixed positions, like a departure board.", "Hold Clk at 0, set CharX and CharY to 0, Char to 65 and CharParam to 90. Pulse Clk for a green A in the top left." );
				Tip( "Screen model", "Choose a design without changing the character size. The opening follows your grid on every model." );
				Tip( "Make room for more text", "Increasing Columns or Rows makes the screen bigger and clears the page. Character size scales the letters and panel together, preserving the text." );
				In( "CharX, CharY", "Column and row, starting at 0 in the top left." );
				In( "Char", "Character code to print. Use 32 for a space or 48–57 for digits." );
				In( "CharParam", "The last three digits set red, green and blue from 0 to 9. Put three background digits in front. Try 900 for red or 900999 for white on red." );
				In( "Clk", "Starts on. Hold at 0 while moving or changing letters, then pulse to print. Otherwise each change prints immediately." );
				In( "Reset", "Pulse to clear the page, hide the cursor and reset the background." );
				ScreenMemory( "Try a green A", "Write the letter to the first cell and its color to the next. Read Screen[2048] to get the letter code back.",
					"void OnTick()\n{\n    Screen[2048] = 65;\n    Screen[2049] = 90;\n}" );
				Cell( "2048 onward  ·  Letters and colors", "For column x and row y use 2048 + 2 × (y × columns + x). Put the character there and its CharParam in the next cell. Advance by 2 per letter. WriteString would overwrite the colors." );
				Cell( "0–1999  ·  Older programs", "These addresses mirror the first 1,000 characters and their colors, up to the size of your screen." );
				Cell( "2022–2024  ·  Read only", "Read height divided by width at 2022, columns at 2023 and rows at 2024." );
				Cell( "2025–2028, 2036  ·  Color", "Set overall brightness at 2025, then blue, green and red multipliers at 2026–2028. They start at 1. Each 28 added at 2036 lifts all channels one level." );
				Cell( "2031–2034  ·  Scrolling area", "Set left, right, top and bottom in order. Both edges count. Write to 2019 to clear just this rectangle." );
				Cell( "2037, 2038  ·  Scroll", "Write a column count to 2037 or a row count to 2038. Positive moves right or up. Negative moves left or down." );
				Cell( "2039–2041  ·  Erase", "Write a row to 2039, a column to 2040 or any value to 2041 for the entire page." );
				Cell( "2042  ·  Background", "Set the three color digits for cells without their own background." );
				Cell( "2043–2046  ·  Cursor", "Set blink interval in seconds, height from 0 to 1, character address and visibility, in order. Write 1 to 2046 to show the cursor." );
				Cell( "2047  ·  Clock", "Read or set the wire input clock. Direct writes to the page still work at 0." );
				break;

			case "SWPlaceMultiSegmentLcd":
				Start( "Draw a symbol once, then light its parts with numbers.", "Pick Elevator and Flat panel → Square. Right-click for Test, then close and left-click a wall. A new panel starts clear." );
				Tip( "Keep a floor lit", "Wire Write Port’s Memory to the panel’s Memory. Set Address to 0 and Data to 102. Pulse Clk with a Button for 4. Set Address to 1, Data to 1 and pulse again for up." );
				Tip( "Edit a panel", "Right-click the panel for a copy. Select a shape to see its cell and mask. Test only affects your draft. Upload preserves wires and stored values. Save keeps a local copy." );
				Tip( "Change the case", "Shift + R applies the chosen housing and scale. Confirm any lost outputs. Use opens the controls on supported cases. Turning controls off releases buttons and keeps the ports." );
				Link( "Cells 0–4095 store numbers. The low eight bits light shapes. Add masks to combine shapes. The editor shows the addresses for your layout and bit order." );
				Cell( "Elevator", "Cell 0 uses bars A through G. Write 63 for 0, 6 for 1, 102 for 4 or 127 for 8. In cell 1 use 1 for up, 2 for down, 3 for both or 0 to clear." );
				Cell( "Clock", "Cells 0–3 are digits from left to right. Write 1 to cell 4 for the colon. Try LCD stopwatch in the E2 Library." );
				Cell( "Battery", "Cell 0 uses 16 for the case. Add 1, 2, 4 and 8 for charge bars. Try 23 for three bars and the case." );
				Cell( "RGB matrix", "Write one byte per row. Red starts at 0, green at 8 and blue at 16. Use 255 for a full row. Try RGB scanner." );
				Row( "Memory", "Show floor 4", "Screen ← Multi-segment LCD.Memory. Use Elevator with low bit first.", null, "[Input] Wirelink Screen;\nvoid OnInput() { Screen[0] = 102; Screen[1] = 1; }" );
				break;

			case "SWPlaceLcd":
				Start( "Display a short message with one memory cell per character.", "Set CharAddress to 0, send 65 to Char and pulse Clk to display A. On the default 16 × 2 display the next row begins at 16." );
				Tip( "Placement", "Stand the display upright or choose Create flat to surface for a wall. Save a named preset to reuse the housing, grid, colors and controls. Default restores the green 16 × 2 monitor." );
				Tip( "Changing models", "Choose a housing and press Shift + R to swap it. Wires to missing controls are removed. Matching outputs keep their wires. Module names suggest a grid size. Set Columns and Rows separately." );
				In( "CharAddress", "Choose a cell from 0, counting across the rows. This also moves the cursor." );
				In( "Char", "Each new character code writes immediately at the cursor and advances it. Try 48 for zero or 146 for a solid block." );
				In( "Clk", "A nonzero change also copies the last Char to CharAddress. Pulse 1 to redraw. For a whole message use Memory and finish with 1 at 1023." );
				In( "Contrast", "Start at 1. Lower it to fade the letters or raise it to darken the cells and then the whole panel." );
				In( "Reset", "Every change, including the return to zero, clears visible memory. Write 1 to 1023 to display the cleared page." );
				ScreenMemory( "Write HI", "The first two cells hold H and I. The final write refreshes the panel.",
					"void OnTick()\n{\n    Screen[0] = 72;\n    Screen[1] = 73;\n    Screen[1023] = 1;\n}" );
				Cell( "0–1002  ·  Text", "Use row × columns + column. Codes 128–160 draw triangles, blocks, lines and dots. WriteString adds a zero, so leave a spare cell after the last letter." );
				Cell( "1003–1008  ·  Colors", "Set background red, green and blue at 1003–1005 and text at 1006–1008. Use 0–255 per channel." );
				Cell( "1009, 1010  ·  Grid", "Set 1–56 columns and 1–42 rows with at most 1,003 visible cells. The placement tool offers up to 16 rows." );
				Cell( "1011  ·  Type at cursor", "Write a code here to print and advance. The cursor wraps around the page." );
				Cell( "1014, 1015  ·  Direction and scroll", "Set 1014 to 1 to go backwards. Set 1015 to 1 to shift the rows instead of moving the cursor when writing to 1011." );
				Cell( "1016–1018  ·  Contrast and erase", "Set contrast at 1016, write a row number to 1017 to erase it or write anything to 1018 to clear the display." );
				Cell( "1019–1022  ·  Cursor", "Set seconds per blink phase, height from 0 to 1, address and visibility. The cursor starts on at quarter height and blinks every half second. Set 1022 to 0 to hide it." );
				Cell( "1023  ·  Refresh", "Write 1 after editing the page to show it. This refreshes without copying Char. Read it to get the last clock value." );
				break;

			case "SWPlaceSound":
				Start( "Turn a button into a doorbell or use a changing signal to bend a note.", "Pick a sound to preview it. Connect A to a Button’s Out. For a sustained tone, enable Repeat and hold the button." );
				In( "A", "A positive signal starts playback. Returning to 0 stops it." );
				In( "Play, Stop, Toggle", "Pulse to start again, stop, or switch between the two." );
				In( "Repeat", "Keep high to replay the sound each time it ends." );
				In( "Sample", "Choose 1 for square, 2 for saw, 3 for triangle or 4 for sine. Disconnect to use the picker." );
				In( "SampleName", "A text wire overrides both Sample and the picker." );
				In( "Volume, PitchRelative", "Scale Gain and Pitch. With Relative Inputs on, 1 means unchanged and 0.5 means half. With it off, use 100 and 50." );
				In( "Level", "Controls how far the sound carries. Starts at 80 and respects the server limit." );
				Out( "Duration", "Length of the original sample in seconds, or 0 if unknown." );
				Out( "Property Sound", "1 when the selected sound loaded successfully." );
				Out( "Properties", "An array containing volume, pitch, sound level and duration, in order." );
				Link( "Cells 0 through 6 control the sound. Read cell 3 for the duration. Writing to that same cell changes the tone." );
				Cell( "0  ·  Playback", "Read the play switch or write 1 to turn it on and 0 to turn it off." );
				Cell( "1, 2  ·  Volume and pitch", "Read or write multipliers. Here 1 always means normal, regardless of Relative Inputs." );
				Cell( "3  ·  Duration or tone", "Read the duration in seconds. Writing selects a tone from 1 to 4, just like Sample." );
				Cell( "4, 5  ·  Play and stop", "Write a nonzero number to 4 to restart or 5 to stop." );
				Cell( "6  ·  Sound level", "Read or set the distance control, from 0 to 140 before server limits." );
				break;
		}
	}

	void Storage( string id, Component subject )
	{
		switch ( id )
		{
			case "SWPlaceRam":
			case "SWPlaceHdd":
				if ( id == "SWPlaceRam" )
				{
					Start( "Remember numbers at separate addresses until you clear the chip.", "Set both addresses to 0, send 22 to Data and pulse Clk. Out stays at 22 when Data changes again." );
					In( "Reset", "Clears every cell and blocks all writes while held high." );
					Memory( $"Addresses run from 0 to {OperationIndex( subject ) - 1}. Adjust Capacity to use a custom size." );
					Cell( "Keep a history", "Store each reading at the next address. To keep the last eight, go back to 0 after writing to 7. A new reading now replaces the oldest one." );
				}
				else
				{
					Start( "Keep numbers on a drive shared by your chips with the same Drive ID.", "Set two Flash Drives to the same ID. Write to address 0 on one and read address 0 on the other. Changes are shared immediately and saved periodically." );
					Memory( "Addresses start at 0 and stop one before Capacity." );
					Cell( "Recall settings", "Reserve one address per setting. Two chips you own can use the same Drive ID to share those settings even when they are far apart." );
					Out( "Data", "A second copy of the value at AddrRead." );
					Out( "Capacity", "Number of accessible cells, up to 8,192." );
					Out( "DriveID", "Which of your drives is selected, from 0 to 31." );
				}
				In( "AddrWrite, Data", "Choose where to write and the number to store there." );
				In( "Clk", "Keep positive to write continuously. Set it back to 0 before changing the address." );
				break;
			case "SWPlaceRom":
				Start( "Look up numbers from a list you enter before placing the chip.", "Enter 10, 20, 30 in Values. Set AddrRead to 1 to get 20. Connect a zero to AllowWrite to protect the list." );
				In( "AllowWrite", "Starts at 1. Below 1 blocks imports and memory writes. Clear still works." );
				In( "Data", "Import a numeric array. This replaces the list and keeps the array’s numbering, starting at 1." );
				In( "Clear", "Send a new nonzero value to erase the list." );
				Memory( "Typed values start at 0. Prefill up to 1,024 numbers. Writes can extend the list through address 4095." );
				Cell( "Protect a lookup table", "Wire 0 to AllowWrite after filling the table. E2 can still read it, but a call to WriteCell will fail." );
				Out( "Size", "Number of cells in the current list, including any gaps." );
				break;
			case "SWPlaceArray":
			case "SWPlaceDhdd":
				if ( id == "SWPlaceDhdd" )
				{
					Start( "Save a list of numbers with a build and restore it when you paste the drive.", "Connect Data to an Array output. This takes a snapshot. Pulse Store to replace it with a fresh copy." );
					In( "AllowWrite", "Starts at 1. Send less than 1 to prevent writes, clearing and imports." );
					In( "Data, Store", "Data selects the list. Connecting it or pulsing Store replaces the saved contents." );
					Out( "Size", "Storage span including address 0, or 0 for an empty drive." );
					Link( "Address 0 is an extra cell outside the list. List entries start at 1." );
					Cell( "Save a length", "Keep a list’s length in cell 0 and its values in cells 1 onward. Only the values travel on the Array output." );
				}
				else
				{
					Start( "Collect a list of numbers and look up an item by position or by value.", "Set Value to 42 and pulse Append. Set Index to 1 to read the first item. Try a second number and watch Count." );
					Link( "Addresses run from 1 through Capacity, up to 4,096." );
					Cell( "Copy a list", "An E2 array starts at 0. Start WriteArray at address 1 on this gate to put the first entry in its first cell." );
				}
				In( "Index", "Select the item to read or replace. Numbering starts at 1." );
				In( "Value", "The number to store or search for." );
				In( "Write, Append", "Pulse Write to replace the selected item or Append to add one at the end." );
				In( "Clear", "Pulse to empty the list." );
				In( "AddrRead", "This shared memory input has no effect here. Use Index for Out." );
				Out( "Out", "The item at Index, or 0 outside the list." );
				Out( "Array", "The entire list for another array input." );
				Out( "Count", "Length up to the last item, including gaps." );
				Out( "Found", "First position matching Value, or 0 if absent. Wire this output to enable the search." );
				break;
			case "SWPlaceReadPort":
			case "SWPlaceWritePort":
				if ( id == "SWPlaceReadPort" )
				{
					Start( "Read a number from another device without changing its own readout.", "Choose Memory on this chip and then Memory on a RAM chip. Set Address to the cell you want to monitor." );
					In( "Clk", "In Clocked mode, raise this to follow the cell and lower it to keep the last reading. Otherwise the port reads continuously." );
					Out( "Out", "Current or held value. Losing the memory connection gives 0." );
				}
				else
				{
					Start( "Store a number or send a command to a device with memory.", "Connect Memory to a Digital Screen’s Memory. Set Address to 1048574, Data to 255 and pulse Clk to fill a default screen." );
					In( "Data", "Number to store or send to a control register." );
					In( "Clk", "Pulse once to write or hold positive to keep writing." );
					Out( "Out", "1 on a successful write. Check the address and write protection if it stays at 0." );
				}
				In( "Memory", "Choose the other device’s Memory output." );
				In( "Address", "Cell or register number on the connected device." );
				break;
			case "SWPlaceBus":
				Start( "Give up to four memory devices a shared set of addresses.", "Connect two RAM chips to Memory1 and Memory2. With the default ranges, 0 reads the first chip’s first cell and 1024 reads the second’s." );
				Tip( "Map a range", "Start picks the first bus address, Size sets how many cells to include and Offset picks the first cell on that device. A read uses the first matching range. A write goes to every matching range." );
				In( "Memory1, Memory2, Memory3, Memory4", "Connect a memory device to each range. A bus cannot be plugged into another bus." );
				Memory( "Use the shared addresses to reach the connected devices." );
				Cell( "Switch banks", "With the default ranges, add 1024 to an address to read the same position in the second bank. An offset on a bank moves its starting point." );
				Out( "Rate", "External reads and writes per second, excluding the bus’s own readout." );
				break;
			case "SWPlaceExtbus":
				Start( "Use E2 or a Write Port to divide an address space between eight devices.", "Connect RAM to Memory1. Write 0 to register 0 and 99 to register 1. With the default base, bus addresses 32–131 now reach RAM cells 0–99." );
				In( "Memory1 to Memory8", "Each input accepts a memory device. Set its first and last addresses under Memory.", Series( "Memory", 8 ) );
				Memory( "Use the low addresses to configure the bus and higher addresses for the connected devices." );
				Out( "Rate", "Mapped reads and successful writes per second, including the on-board readout." );
				Cell( "0–15  ·  Ranges", "Read or write pairs of start and end addresses. Both ends count. Use 0 and 1 for Memory1, 2 and 3 for Memory2, through 14 and 15 for Memory8." );
				Cell( "16  ·  Base address", "Read or set where data begins, from 32 to 65536. Add this to each range. The first address in a range reaches cell 0 on that device." );
				Cell( "18  ·  Rate", "Read the same activity count as the Rate output." );
				Cell( "32–39  ·  Connection check", "Set the base to at least 40 to expose all eight flags. Read 1 for a connected device. Addresses at or above the base access data instead." );
				Cell( "Overlapping ranges", "Reads use the first connected match. Writes go to every matching device. The initial ranges all include address 0." );
				break;
			case "SWPlaceCdDisk":
				Start( "Carry stored numbers between readers.", "Leave Weld off. Slide the disk into a lock and aim a head at the recording ring. The center is open." );
				Tip( "Density", "Smaller block spacing fits more tracks. Inner radius skips whole tracks without changing the physical hole. Check the first track in the preview." );
				Tip( "Keep your data", "Left-click a disk to update its finish and layout. A new layout can hide old sectors or change their addresses. Restore the original settings to reach them again." );
				Tip( "Make a copy", "Right-click a disk for settings only, or a physics prop to use its model and finish. Size applies to new disks. Use the Duplicator for data, up to 4,096 nonzero slots." );
				Memory( "Each sector holds 512 numbers. Use the head’s Address plus an offset from 0 to 511. Empty slots read zero." );
				Cell( "Find a sector", "On a default Medium disk, track 3 and local sector 9 start at slot 11264. Set AddrRead to that number to see slot zero on Out." );
				break;
			case "SWPlaceCdLock":
				Start( "Hold an Optical Disk under a reader.", "Weld the lock to a surface. Leave Weld off for the disk and bring it within 16 units. Keep the whole recording ring clear so it can snap into place." );
				Tip( "Spin the disk", "Mount the lock on a rotating prop. A fixed lock holds the disk still." );
				In( "Disable", "Wire a Button here. A value of 1 or more releases the disk and keeps the lock open. After a release or break the lock waits two seconds before it can catch another disk." );
				Out( "Locked, Out", "Both read 1 while the lock holds a disk." );
				Out( "DiskEntity", "The seated disk for an Entity input. Empty when unlocked." );
				break;
			case "SWPlaceCdRay":
				Start( "Save and load a block of 512 numbers on an Optical Disk.", "Aim at the recording ring within 64 units. Watch Track and Sector while idle. Set Value to 42, pulse Write, then enable Read on another head over the same spot." );
				Tip( "Place a Disk Lock", "Hold right-click on a surface to preview a lock, then release to place it with this tool’s Weld settings. Right-click a head to copy its settings." );
				Tip( "Check the light", "White means idle. Write at 1 turns the head blue. All other active settings turn it red. Show laser only hides or shows the beam. All four models work alike." );
				In( "Read", "Starts off. Any nonzero value loads all 512 slots under the beam, including empty slots." );
				In( "Write", "Starts off. Any nonzero value takes priority over Read and replaces every block you pass with the whole buffer. Pulse briefly to avoid erasing nearby sectors." );
				In( "Value", "Changes the first number in the buffer. Changing Read, Write or Value switches back to continuous transfers." );
				In( "Range", "Set 1–512 units in the tool. A cable overrides this up to 32,000. Zero stops the beam. The first object blocks it." );
				Out( "Data, Out", "Both show the first number in the buffer, even after a miss. Default Zero shows zero on a miss and keeps the buffer intact." );
				Out( "Track, LocalSector", "Track counts outward. LocalSector counts around that track. A larger track holds more sectors." );
				Out( "Sector, Address", "Sector counts across the disk. Address is 512 times Sector. On a miss all position outputs fall to zero." );
				Out( "Stack", "Layer along the disk axis, starting at zero." );
				Link( "Use the Disk sector E2 example. Leave Read, Write and Value unwired while using commands. Cells 0–511 hold commands and readings. Cells 512–1023 hold one block." );
				Cell( "Start a job", "Set 0 for Write or 1 for Read to a nonzero value. Set 9 to zero for one transfer or 1 to repeat. Write 1 to cell 8 to start. A single job clears 8 on success. Write 0 to cancel." );
				Cell( "Choose a spot", "Cells 2–7 give Sector, LocalSector, Track, Stack, Address and the address within this stack. Set 10 to 1 to wait for the in-stack address in 11. Set 12 to 1 to wait for local sector 13 and track 14. Both filters must match when enabled." );
				Cell( "Check the disk", "Cells 21–24 give spin in degrees per second, angle in radians, radius and height. Cells 25–32 give spacing, sectors per stack, track count, first track, slots per block, slots per stack, total blocks and disk ID. Check 32 for a disk even when Sector is zero." );
				break;
		}
	}

	void LineConnector( bool plug, bool array )
	{
		Start( (array ? "Array" : "A–H") + (plug ? " plug." : " socket.") + " Match the channel and bring the plug within Join Distance.",
			(array ? "Set entry 1 of an Array Gate to 4. Wire Array to In." : "Set A to 4.") + " Read 4 on the other end’s A or Out entry 1. Send 7 back on its H or entry 8 to read 7 on " + (array ? "Out entry 8." : "H.") );
		Tip( "Changing ports", "Each end can use either mode. Switching keeps the joint, Connected and Eject. Rewire the data pins. A positive socket Break Force creates a breakable joint." );
		In( "Eject", "Hold positive to separate. Move the plug away and back after releasing it." );
		Out( "Connected", "1 when paired. Ejection resets received values and Connected." );
		if ( array )
		{
			In( "In", "Send an array. A lettered peer takes numeric entries 1–8 in order, leaving missing entries unchanged." );
			Out( "Out", "The received array, or A through H at positions 1 through 8. Empty while disconnected." );
		}
		else
		{
			In( Lines, "Send eight numbers to matching letters or entries 1–8 of the other end’s array." );
			Out( Lines, "Read the returning numbers here. Array entries 1–8 update A through H. Missing entries leave the last number until disconnect." );
		}
		Cell( "With the Wirelink tool", "Read the other end’s numbers at addresses 0 through 7. Missing cells read zero." );
	}

	void Connections( string id, Component subject )
	{
		switch ( id )
		{
			case "SWPlaceDataPort":
			case "SWPlaceTransfer":
				Link( "Read the eight inputs or write the eight outputs at addresses 0–7. The two directions are independent." );
				if ( id == "SWPlaceDataPort" )
				{
					Start( "Read eight wires from E2 and send eight numbers back.", "Connect an E2 Wirelink input named Device to Memory. Read Device[0] for the first input. Assign 42 to Device[0] to send 42 from the first output." );
					In( "Port0 to Port7", "These numbers can be read at addresses 0–7.", "Port0, Port1, Port2, Port3, Port4, Port5, Port6, Port7" );
					Out( "Port0 to Port7", "Each keeps the last number written to its address.", "Port0, Port1, Port2, Port3, Port4, Port5, Port6, Port7" );
				}
				else
				{
					Start( "Beam eight numbers to a receiver or exchange them with a Data Store.", "Aim at a second transferer or a linked Satellite Dish. Wire a number into A and read A on the receiving end. Direct transmission works with Send left empty." );
					Tip( "When the beam breaks", "The receiver keeps its values. Enable Default Zero to clear them after half a second. Ignore Zero skips incoming zeros from direct transmissions." );
					In( Lines, "Eight independent numbers to transmit." );
					In( "Range", "Beam reach in world units. The default is 25,000." );
					In( "Send", "While positive, write to a Data Store after reading it on each pass." );
					Out( Lines, "Latest numbers received from a beam or read from a store." );
					Out( "Linked", "1 when the outgoing beam reaches a compatible target." );
				}
				In( "AddrRead", "Choose an input from 0 to 7 to monitor." );
				Out( "Out", "The selected input value." );
				break;
			case "SWPlaceStore":
				Start( "Leave eight numbers where a passing Data Transferer can read them.", "Aim a transferer here and turn on Send to store its A through H values. Turn Send off to read them back without replacing them." );
				Memory( "Cells 0–7 correspond to A through H. Removing the store loses its contents." );
				Cell( "Remember a position", "Store the X, Y and Z readings from a GPS in cells 0, 1 and 2. A Data Transferer can read them back on A, B and C." );
				break;
			case "SWPlaceDish":
				Start( "Make a separate landing point for a Data Transferer beam.", "Connect Receiver to the receiving transferer’s Memory output. Aim the sending transferer at the dish and read A through H on the receiver." );
				In( "Receiver", "The Data Transferer that should get the incoming numbers." );
				Out( "Out", "1 while a working receiver is connected, even between transmissions." );
				break;
			case "SWPlaceMeter":
				Start( "Find out how often a signal changes or a program accesses memory.", "Put Input and Output in the path of a clock. Set Smooth to 0 to see the raw number of changes per second." );
				In( "Input", "The number to pass through. Sending the same value again does not count as a change." );
				In( "Source", "Connect a memory device here. Route readers and writers through this meter’s Memory output." );
				In( "Interval", "Seconds between measurements, from 0.1 to 2." );
				In( "Smooth", "How much of the previous reading to keep. Use 0 for a fresh sample or 1 to freeze it." );
				In( "AddrRead", "Unused on this meter. A connected reader chooses the address." );
				Out( "Output, Out", "Both repeat Input." );
				Out( "Wire_DataRate", "Number of signal changes per second." );
				Out( "HiSpeed_DataRate", "Number of memory reads and writes per second." );
				Link( "Addresses pass through unchanged to Source." );
				Cell( "Count the traffic", "Connect Source to RAM. Reading four cells through the meter counts as four reads. Reading directly from the RAM bypasses the meter." );
				break;
			case "SWPlaceRadio":
				var radio = subject as SWRadio;
				var radioTool = subject as SWPlaceRadio;
				int signals = Math.Clamp( radio?.Signals ?? radioTool?.Signals ?? 4, 1, 32 );
				int channel = radio?.Channel ?? radioTool?.Channel ?? 1;
				bool secure = radio?.Secure ?? radioTool?.Secure ?? false;
				string signalNames = Series( "", signals );
				Start( $"{signals} signal" + (signals == 1 ? "" : "s") + (secure ? " on secure" : " on public") + $" channel {channel} before wiring.",
					"Match the channel and Secure setting on two radios. Send 7 to input 1 on one to read 7 on output 1 of the other." );
				Tip( "Tuning", "Secure limits sharing to your own radios. Retuning copies the old values within the same group. Reducing Signals removes the higher wires and keeps Channel and Memory." );
				In( signalNames, "Each change transmits to the matching line on other radios." );
				In( "Channel", "Override the configured integer frequency while wired." );
				Out( signalNames, "Values from peers. Transmissions do not echo to the sender." );
				Link( $"Read shared values or write to send. Address 0 is line 1. The last address is {signals - 1} for line {signals}." );
				break;
			case "SWPlaceRelay":
				var relay = subject as SWRelay;
				var relayTool = subject as SWPlaceRelay;
				int lines = Math.Clamp( relay?.Poles ?? relayTool?.Poles ?? 1, 1, 8 );
				int positions = Math.Clamp( relay?.Throws ?? relayTool?.Throws ?? 2, 1, 10 );
				int normal = relay?.NormalPosition ?? relayTool?.NormalPosition ?? 0;
				Start( $"{lines}P{positions}T relay with positions 1 through {positions}.", "Connect 7 to 1A and 1 to Switch. A reads 7. Use 0 to open all poles." );
				if ( !(relay?.NoKeySwitching ?? relayTool?.NoKeySwitching ?? false) )
					Tip( "Keyboard", (relay?.Toggle ?? relayTool?.Toggle ?? true) ? "Press a bound key to override Switch and press it again to release." : "Hold a bound key to override Switch." );
				string poles = "";
				for ( int i = 0; i < lines; i++ )
				{
					string letter = "ABCDEFGH".Substring( i, 1 );
					poles += (i == 0 ? "" : ", ") + letter;
					In( Series( "", positions, letter ), "Select a position to pass its number to " + letter + "." );
				}
				In( "Switch", $"Select a whole position by absolute value. Zero opens. Unplug to use normal position {normal}." );
				Out( poles, "Each letter carries the input at the selected position, or 0 when open." );
				Tip( "Resizing", "Surviving names keep their wires. Reconnect any removed positions and poles after expanding." );
				break;
			case "SWPlaceTwowayRadio":
				Start( "Exchange four numbers with your nearest radio on the same nonzero channel.", "Pick a different channel for each pair. A closer radio can take over the connection. Channel 0 disconnects it." );
				In( "A, B, C, D", "Send each number to the matching output on the other radio." );
				In( "Eject", "Hold positive to stop pairing." );
				Out( "A, B, C, D", "Your partner’s four inputs. These return to 0 when the link breaks." );
				Out( "Connected", "1 when a partner is in range on this channel." );
				Cell( "With the Wirelink tool", "Add a Wirelink output and connect an E2 Wirelink input. Read addresses 0–3 for the other radio’s A through D. These cells are read only." );
				break;
			case "SWPlacePlug":
				LineConnector( true, (subject as SWPlug)?.ArrayInput ?? (subject as SWPlacePlug)?.ArrayInput ?? false );
				break;
			case "SWPlaceSocket":
				LineConnector( false, (subject as SWSocketDevice)?.ArrayInput ?? (subject as SWPlaceSocket)?.ArrayInput ?? false );
				break;
			case "SWPlaceDataplug":
			case "SWPlaceDatasocket":
				Start( id == "SWPlaceDataplug" ? "Carry signals on a loose plug you can move between sockets." : "Make a docking point for a removable connection.",
					"Mount a Data Socket and connect its Memory input to RAM. Bring your Data Plug close on the same channel. A Read Port on the plug can now read the RAM." );
				Tip( "Keeping it seated", "Weld On Plug holds the plug in place. Adjust the strength on the socket." );
				In( "Eject", "Send 1 to release the plug. Keep it high to prevent reconnection." );
				In( Lines, "Send eight independent numbers to the other end." );
				Out( Lines, "Numbers from the matching inputs at the other end. They drop to 0 on disconnect." );
				Out( "Connected", "1 while the plug and socket are paired." );
				In( "Memory", "Connect a local memory device to share it with the other end." );
				Link( "Access the device plugged into the far end. Its addresses and write rules stay the same." );
				break;
		}
	}

	void ButtonMode( bool toggle, bool identity, float on, float off, bool dynamicColor, bool positiveOnly = false, bool startOn = false )
	{
		Start( (toggle ? "Toggle" : "Momentary") + (dynamicColor ? " color button" : " button") + (identity ? " with player identity." : "."),
			toggle && startOn ? $"Connect Out to a Screen. It starts at {on}. Press Use to read {off}." :
			$"Connect Out to a Screen. Press Use to read {on}. " + (toggle ? $"Press again to return to {off}." : $"Release to return to {off}.") );
		if ( toggle )
		{
			In( "Set", positiveOnly ? "Every signal sets the state. Positive turns on. Zero or negative turns off." : "A nonzero change switches on and zero switches off." );
			if ( !dynamicColor ) Tip( "Switch", startOn ? "New toggle buttons start on unless controlled by a wire." : "Enable Start on to place an active switch. Positive Set only gives the original S&Wire switch behavior." );
			In( "Toggle", "Send a positive pulse to flip the state remotely." );
		}
		Out( "Out", $"On Value {on} while on and Off Value {off} otherwise. Defaults are 1 and 0." );
		if ( identity )
		{
			Out( "EntID", "Numeric ID of the player who switched it on. Off or remote activation gives 0." );
			Out( "Entity", "The activating player while on. Off or remote activation gives no player." );
		}
		if ( !dynamicColor ) Out( "Pressed", "Binary state, independent of the configured levels." );
		Tip( "Change the model", "Pick a model, aim at the button and press Shift + R to apply it." );
		Tip( "Changing options", "Out stays connected. Disabling an option removes its wires. Rewire them after enabling it again." );
	}

	void Controls( string id, Component subject )
	{
		switch ( id )
		{
			case "SWPlaceValue":
				Start( "Supply a steady number to one or more devices.", "Set Value to 42 and place the chip. With the Wiring Tool, select A on a Screen, then Out here. Edit Value in the inspector. Use Constant Value for new chips." );
				Out( "Out", "The number you set. You can connect several inputs to this output." );
				break;
			case "SWPlaceValues":
				var bank = subject as SWConstants;
				var bankTool = subject as SWPlaceValues;
				var slots = bank != null ? bank.Slots : bankTool.Slots;
				string types = "";
				string first = "";
				for ( int i = 0; i < SWConstantSlots.Count; i++ )
				{
					if ( string.IsNullOrWhiteSpace( slots.SourceAt( i ) ) ) continue;
					var kind = SWConstants.EffectiveKind( slots.TypeAt( i ), slots.SourceAt( i ) );
					string name = "Value" + (i + 1);
					types += " " + name + " " + kind;
					if ( first == "" ) first = kind == SWConstantKind.Number ? $"Connect {name} to a Screen. Enter 42 to read 42." :
						kind == SWConstantKind.Vector ? $"Set {name} to 3,4,0 and connect it to A of Vector Measure in Length mode to read 5." :
						kind == SWConstantKind.Angle ? $"Set {name} to 0,90,0 and use Angle Gate Decompose to read 90 on Yaw." :
						$"Enter Hello in {name} and connect it to Source on a Text Screen to display Hello.";
					Out( name, kind + " set to " + SWText.Clip( slots.SourceAt( i ), 64 ) + "." );
				}
				Start( types == "" ? "Constant Value with fixed outputs only." : "Set Value for A and Out. Extra outputs include" + types, first == "" ? "Set Value to 7 to read 7 on Out." : first );
				Tip( "Editing", "Use the numbered tabs to set up to 20 values. Use X,Y,Z for vectors or pitch,yaw,roll for angles. Blank slots are hidden. Clearing or retyping a slot removes its wires. Editing a value or label keeps compatible wires." );
				string labels = "";
				var names = SWText.Clip( bank?.OutputNames ?? bankTool?.OutputNames ?? "", 256 ).Split( ',' );
				for ( int i = 0; i < 8; i++ )
					labels += (i == 0 ? "" : ", ") + "ABCDEFGH".Substring( i, 1 ) + (i < names.Length && !string.IsNullOrWhiteSpace( names[i] ) ? " " + SWText.Clip( names[i].Trim(), 20 ) : "");
				Out( labels, "Eight constant numbers, initially 1 through 8.", Lines );
				Out( "Out", "The same number as A." );
				Out( "String", "The text in Message." );
				Out( "Vector, Angle", "The fixed vector and rotation from the settings." );
				break;
			case "SWPlaceSwitch":
				Start( "Remember an on or off state after a short signal ends.", "Choose the starting state with On. Connect Toggle to a Button’s Pressed output. Each press changes the state once." );
				In( "Set", "A positive value selects on. Zero or less selects off." );
				In( "Toggle", "Pulse to flip the current state." );
				Out( "Out", "On Value or Off Value, initially 1 and 0." );
				break;
			case "SWPlaceButton":
				if ( subject is SWButton button ) ButtonMode( button.Toggle, button.OutputEntity, button.OnValue, button.OffValue, false, button.PositiveSetOnly, button.StartOn );
				else if ( subject is SWPlaceButton tool ) ButtonMode( tool.Toggle, tool.OutputEntity, tool.OnValue, tool.OffValue, false, tool.PositiveSetOnly, tool.StartOn );
				break;
			case "SWPlaceDynamicButton":
				if ( subject is SWDynamicButton dynamicButton ) ButtonMode( dynamicButton.Toggle, dynamicButton.OutputEntity, dynamicButton.OnValue, dynamicButton.OffValue, true );
				else if ( subject is SWPlaceDynamicButton dynamicTool ) ButtonMode( dynamicTool.Toggle, dynamicTool.OutputEntity, dynamicTool.OnValue, dynamicTool.OffValue, true );
				Tip( "Show the state", "The cap uses On Color (green by default) while active and Off Color (red) otherwise, including wired changes." );
				break;
			case "SWPlaceInput":
			case "SWPlaceDualInput":
				Start( "Control a circuit from your keyboard or from the driver’s seat.", "Bind the positive and negative actions and choose who controls them. Wire Out to a Screen. Use Toggle to keep a direction selected after releasing the key." );
				Out( "Out", id == "SWPlaceInput" ? "Positive or negative input times Scale. With neither direction active you get Off Value." : "Each key has its own output level. Off Value is the resting level. Scale changes how far each key moves away from it." );
				break;
			case "SWPlaceAdvanced":
				Start( "Turn two keys into a slider that stays where you leave it.", "Bind an increase and a decrease key. The value starts at 5 and moves one unit per second between 0 and 10 by default." );
				In( "Direction", "Add to the key input. Use 1 to increase at Speed, −1 to decrease and 0 for keys alone." );
				In( "Reset", "Pulse to return to Start Value." );
				Out( "Out", "The current value, kept between Minimum and Maximum." );
				break;
			case "SWPlaceLever":
				Start( "Adjust a number by moving a physical handle.", "Drag with Use or the physics gun. Set the angle limits for the travel and the value limits for the numbers at each end." );
				In( "Min, Max", "Values at the two ends of the lever’s travel." );
				In( "SetValue", "Move the handle to the position for this number." );
				Out( "Value, Out", "The number at the current position." );
				Out( "Angle", "Handle angle in degrees." );
				Out( "User", "The player operating the lever." );
				break;
			case "SWPlaceGraphicsTablet":
				Start( "Turn a player’s aim into drawing coordinates.", "Width and Height set the outside size on every model. Aim at the tablet and hold Use to draw. Feed X and Y to your circuit and use OnScreen to ignore the pointer when it leaves the surface." );
				Out( "X, Y", "Normally 0–1 from left to right and top to bottom. Centred Output uses −1 to 1 with positive Y upward." );
				Out( "OnScreen", "1 while a player aims at the tablet." );
				Out( "Use, Out", "Both read 1 while the tablet is pressed." );
				break;
			case "SWPlaceInteractiveprop":
				var panel = subject as SWInteractiveProp;
				var panelTool = subject as SWPlaceInteractiveprop;
				int switches = Math.Clamp( panel?.SwitchCount ?? panelTool?.SwitchCount ?? 2, 0, 16 );
				int knobs = Math.Clamp( panel?.KnobCount ?? panelTool?.KnobCount ?? 1, 0, 16 );
				int buttons = Math.Clamp( panel?.ButtonCount ?? panelTool?.ButtonCount ?? 1, 0, 16 );
				bool popup = panel?.OpenPanel ?? panelTool?.OpenPanel ?? true;
				string action = switches > 0 ? "Toggle Switch1 to read 1, then 0." : knobs > 0 ? "Set Knob halfway to read 0.5 on Out." :
					buttons > 0 && popup ? "Hold Button1 to read 1 and release for 0." : "Wire Out to a Screen to read 0. Add a knob for a variable reading.";
				Start( $"Panel with {switches} switches, {knobs} knobs and {buttons} buttons." + (popup ? "" : " Direct face mode."),
					(popup ? "Press Use to open the panel. " : "Press Use on the face. ") + action );
				if ( !popup ) Tip( "Direct face", "The top corners operate up to two installed switches. The lower half adjusts the first slider if present. Enable Open Panel for all controls." );
				if ( switches > 0 ) Out( Series( "Switch", switches ), "Each press switches that output between 0 and 1." );
				if ( knobs > 0 ) Out( knobs == 1 ? "Knob" : Series( "Knob", knobs ).Replace( "Knob1,", "Knob," ), "Each knob gives a position from 0 to 1." );
				if ( buttons > 0 ) Out( Series( "Button", buttons ), "1 while pressed in the open panel. Closing releases the button." );
				Out( "Out", knobs > 0 ? "The first knob’s position." : "Zero until a knob is added." );
				Tip( "Resizing", "Removed controls lose their values and wires. Reopen the panel after resizing." );
				break;
			case "SWPlaceKeypad":
				Start( "Check a combination and send a short success or failure signal.", "Choose a combination. Press digits on the face with Use, then # to confirm or * to start over. Secure Mode hides the digits on the display." );
				In( "Clear", "Pulse to reset the entry and result." );
				Out( "Valid, Invalid", "The matching result stays at 1 for two seconds." );
				Out( "Out", "1 for correct, −1 for incorrect and 0 while idle." );
				break;
			case "SWPlaceNumpad":
				Start( "Give each key on a number pad its own wire.", "Press the face with Use or drive a key remotely. Turn on Toggle to make each key stay on until you press it again." );
				string keys = "Key0 to Key9, Decimal, Enter, Plus, Minus, Multiply, Divide";
				string all = "Key0, " + Series( "Key", 9 ) + ", Decimal, Enter, Plus, Minus, Multiply, Divide";
				In( keys, "Send a positive number to press the matching key. Lower it to release.", all );
				Out( keys, "Each key sends On Value while active and Off Value otherwise.", all );
				Out( "Out", "Physical key index. Digits give 0–9, then decimal, Enter, +, −, × and ÷ give 10–15. Idle is −1." );
				break;
			case "SWPlaceOutput":
				Start( "Press a key remotely on your Numpads.", "Match the channel, choose a key and connect A to a Button. Each of your pads on that channel receives the press." );
				In( "A", "Keep positive to hold the key. Drop to 0 to release it." );
				Out( "Out", "1 while sending a press, even if no pad is listening." );
				break;
			case "SWPlaceUser":
				Start( "Operate a nearby Wire control as if a player pressed Use.", "Point the face at a button within reach. Connect Fire to a Button with Toggle enabled. Turn it off to release the button even if the target has moved." );
				In( "Fire", "Raise to press and keep high to hold the control." );
				Out( "Out", "1 while the device is pressing a control. Check reach and permissions if it stays at 0." );
				break;
			case "SWPlaceTextentry":
			case "SWPlaceKeyboard":
				if ( id == "SWPlaceTextentry" )
				{
					Start( "Ask a player for a line of text and publish it when they press Enter.", "Pulse Prompt near the owner or link a seat to ask its driver. Turn off Disable Use for manual entry. Hold Seconds controls how long the submitted text stays visible." );
					In( "Block Input", "Keep nonzero to close the field and prevent editing." );
					In( "Reset", "Pulse to clear the text." );
					Out( "Text", "Submitted text. Connect to Source on a Text Screen." );
					Out( "Key", "A brief reading of the final character’s numeric code on submission." );
					Out( "Entered", "A pulse for each submitted line." );
					Out( "In Use", "1 while someone is editing." );
				}
				else
				{
					Start( "Show a line of text as a player types it.", "Connect Source on a Text Screen to Output here, press Use on the keyboard and type. Press Enter to submit." );
					In( "Kick", "Send a nonzero value to close the field and keep it locked." );
					In( "Reset Output String", "Pulse to clear the live text." );
					Out( "Output, OutputChar", "The current line and its last character as text." );
					Out( "Memory", "A brief numeric code for the last character when the line changes. This is a number, so read it with a normal wire." );
					Out( "ActiveKeys", "Array of held key codes while focused. Includes letters, digits, space, backspace and Enter." );
					Out( "InUse", "1 while someone is typing." );
					Out( "Clk", "Pulses on submission." );
				}
				Tip( "Send without a cable", "Set one of your Text Receivers to the same channel. It gets the submitted message when the player presses Enter." );
				In( "Prompt", "Pulse to open the field for the nearby owner or a linked driver." );
				Out( "User", "The player using the field." );
				Out( "Out", "Number of characters in the current text." );
				break;
			case "SWPlaceTextreceiver":
				var receiver = subject as SWTextReceiver;
				var receiverTool = subject as SWPlaceTextreceiver;
				bool patterns = receiver?.LuaPatterns ?? receiverTool?.LuaPatterns ?? false;
				string prefix = receiver?.Prefix ?? receiverTool?.Prefix ?? "";
				var rules = (receiver?.Matches ?? receiverTool?.Matches ?? "Hello World").Replace( "\r", "" ).Split( '\n', StringSplitOptions.RemoveEmptyEntries );
				int count = Math.Min( 24, rules.Length );
				string example = count == 0 ? $"Submit {prefix}hello and read it on Message." :
					patterns ? $"Send text matching {rules[0]} to raise Match 1. For example, set the first rule to (%d+) and submit {prefix}42 to read digits on Matches 1." :
					$"Submit {prefix}{rules[0]} to read 1 on Match 1.";
				Start( (patterns ? "Lua patterns" : "Literal search") + $" with {count} rules on channel {receiver?.Channel ?? receiverTool?.Channel ?? 0}.", example );
				Tip( "Sources", "Submit from Text Entry or Keyboard." + ((receiver?.ListenToChat ?? receiverTool?.ListenToChat ?? false) ? " Public chat is enabled." : "") +
					((receiver?.IgnoreCase ?? receiverTool?.IgnoreCase ?? true) ? " Matching ignores case." : " Matching respects case.") + (prefix.Length == 0 ? "" : " Start with " + prefix + ".") );
				Tip( "Editing", "One rule per line, up to 24. Removing lines or disabling captures removes their wires. Remaining numbers keep theirs." );
				In( "Clear", "Pulse to clear the message and match results." );
				Out( "Message, Player", "Last received line and the player who sent it." );
				Out( "Clk", "Pulses on receipt, even if no rule matched." );
				for ( int i = 1; i <= count; i++ )
				{
					Out( "Match " + i, "1 when the message matches " + rules[i-1] + "." );
					if ( patterns ) Out( "Matches " + i, "Comma-separated captures or the full match for " + rules[i-1] + "." );
				}
				if ( patterns ) Out( "PatternError", "Rule numbers and errors to show on a Text Screen." );
				Out( "Out", "Length of the last message." );
				break;
			case "SWPlaceSignalBridge":
				Start( "Connect a Wire circuit to Sandbox’s own signal system.", "Wire a Button to A with the Wiring Tool. Use the Sandbox connection tool to take To Sandbox to a native input. The return path works independently." );
				In( "A", "Number sent to the native To Sandbox output." );
				Out( "Out", "Last number received on the native From Sandbox input." );
				break;
		}
	}

	void Position( string port )
	{
		Out( port, "World position as a vector. Connect it to a Target input." );
		Out( "X, Y, Z", "The three world coordinates as separate numbers." );
		Out( "Magnitude", "Distance from the world origin." );
	}

	int _measurements;
	bool _localAxes, _unitDirection, _unitVelocity, _autoFind;
	float _searchRange;
	GameObject _linkedBeacon;
	bool _routeFinished;
	SWCable _targetWire;

	// Compare only choices that affect the current instructions. In particular,
	// normalizing a hidden group shouldn't replace the open guide.
	public bool BeaconChanged( Component subject )
	{
		if ( subject is SWPlaceBeacon tool )
			return _measurements != PreviewGroups( tool ) || _localAxes != tool.LocalAxes ||
				(tool.OutputDirection && _unitDirection != tool.NormalizeDirection) ||
				(tool.OutputVelocity && _unitVelocity != tool.NormalizeVelocity) ||
				_autoFind != tool.AutoFind || (_autoFind && _searchRange != tool.MaxRange);
		if ( subject is SWBeacon sensor )
			return _measurements != sensor.Measurements || _localAxes != sensor.LocalAxes ||
				(sensor.OutputDirection && _unitDirection != sensor.NormalizeDirection) ||
				(sensor.OutputVelocity && _unitVelocity != sensor.NormalizeVelocity) ||
				_autoFind != sensor.AutoFind || (_autoFind && _searchRange != sensor.MaxRange) ||
				_targetWire != SWCable.At( sensor, "Target" ) || _linkedBeacon != sensor.ActiveBeacon || _routeFinished != sensor.RouteFinished;
		return false;
	}

	int PreviewGroups( SWPlaceBeacon tool )
	{
		int flags = (tool.OutputDistance ? 1 : 0) | (tool.OutputRelative ? 2 : 0) | (tool.OutputAngles ? 4 : 0) |
			(tool.OutputWorld ? 8 : 0) | (tool.OutputDirection ? 16 : 0) | (tool.OutputVelocity ? 32 : 0);
		return flags == 0 ? 1 : flags;
	}

	void Beacon( Component subject )
	{
		if ( subject is SWBeacon sensor )
		{
			_measurements = sensor.Measurements;
			_localAxes = sensor.LocalAxes;
			_unitDirection = sensor.NormalizeDirection;
			_unitVelocity = sensor.NormalizeVelocity;
			_autoFind = sensor.AutoFind;
			_searchRange = sensor.MaxRange;
			_targetWire = SWCable.At( sensor, "Target" );
			_linkedBeacon = sensor.ActiveBeacon;
			_routeFinished = sensor.RouteFinished;
		}
		else if ( subject is SWPlaceBeacon tool )
		{
			_measurements = PreviewGroups( tool );
			_localAxes = tool.LocalAxes;
			_unitDirection = tool.NormalizeDirection;
			_unitVelocity = tool.NormalizeVelocity;
			_autoFind = tool.AutoFind;
			_searchRange = tool.MaxRange;
		}
		else { _measurements = 1; _localAxes = true; }

		var names = new List<string>();
		string example = "";
		string axes = _localAxes ? "right, forward and up" : "along the world X, Y and Z axes";
		if ( (_measurements & 1) != 0 )
		{
			names.Add( "Distance" );
			Out( "Distance", "Straight-line distance in world units." );
			example += " Distance reads 100.";
		}
		if ( (_measurements & 2) != 0 )
		{
			names.Add( _localAxes ? "local XYZ" : "world-aligned XYZ offset" );
			Out( "X, Y, Z", "Displacement in units, " + axes + "." );
			example += _localAxes ? " X reads 0 and Y reads 100." : " X reads 100.";
		}
		if ( (_measurements & 4) != 0 )
		{
			names.Add( "Bearing and Elevation" );
			Out( "Bearing, Elevation", "Degrees from straight ahead. Right and up are positive." );
			example += " Bearing and Elevation read 0.";
		}
		if ( (_measurements & 8) != 0 )
		{
			names.Add( "world position" );
			Out( "World_X, World_Y, World_Z", "Absolute target coordinates in world units." );
			example += " World_X reads 100 more than the sensor’s world X.";
		}
		if ( (_measurements & 16) != 0 )
		{
			names.Add( _unitDirection ? "unit direction" : "direction" );
			Out( "Direction_X, Direction_Y, Direction_Z", _unitDirection ?
				"Normalize Direction is on. The world displacement has length 1 except at zero distance." :
				"World displacement in units. Normalize Direction is off, so length equals distance." );
			example += _unitDirection ? " Direction_X reads 1." : " Direction_X reads 100.";
		}
		if ( (_measurements & 32) != 0 )
		{
			names.Add( _unitVelocity ? "unit velocity" : "target velocity" );
			Out( "Velocity_X, Velocity_Y, Velocity_Z", _unitVelocity ?
				"Normalize Velocity is on. Motion has length 1 in world axes. At rest all three read 0." :
				"Target motion in world units per second. Normalize Velocity is off." );
			example += " Velocity_X reads 0 at rest, then " + (_unitVelocity ? "1" : "20") + " at 20 units/s along +X.";
		}
		Start( "Measure " + string.Join( ", ", names ) + " from a beacon.",
			"Point the white arrow and lens along world +X, level. Right-click it, then right-click a Locator 100 units ahead. Leave Target unwired. Connect Screen A to " + Rows[0].Names.Split( ',' )[0] + "." + example );
		if ( _routeFinished && !_linkedBeacon.IsValid() ) Tip( "Current target", "Route ended. Pulse Restart to follow it again." );
		else if ( _targetWire.IsValid() ) Tip( "Current target", "Target is wired to " + _targetWire.Output + ". It takes priority over direct links." );
		else if ( _linkedBeacon.IsValid() ) Tip( "Current target", "Tracking " + _linkedBeacon.Name + "." );
		Tip( "Choosing outputs", "Distance is the default and returns if all groups are off. Updates disconnect every wire on removed outputs. Adding them back requires rewiring. Other wires stay connected. Normalizing changes values only." );
		Tip( "Tracking", "Right-click the sensor, then a Locator, Waypoint, Target Finder, Pod Controller or Pointer Receiver. Aim at the sensor to see its yellow link. Reload clears direct links. Shift + right-click copies settings." );
		Tip( "Special targets", "A Pod Controller gives the aim point and vehicle velocity. A Pointer Receiver beacon gives the world origin. Wire its Pos vector to follow the pointer. An empty Finder uses the sensor’s position and velocity with Found at 0." );
		Tip( "Search", _autoFind ? "When unlinked, search for the nearest Locator every 0.2 seconds " +
			(_searchRange > 0 ? "within " + _searchRange + " units." : "at any distance.") : "Automatic search is off. Enable it to find a nearby Locator when unlinked." );
		In( "Target", "Wire a position vector, a numbered Target Finder output such as 2, or a number from a Pod Controller or Pointer Receiver. The wire overrides the direct link, even at zero. A directly linked Finder uses channel 1." );
		In( "Restart", "Pulse to return to the first waypoint." );
		Out( "Magnitude", "Distance in units, always available." );
		Out( "Offset", "Vector displacement in units, " + axes + "." );
		Out( "Found", "1 with a target, otherwise 0." );
		Out( "Arrived", "Pulses once per waypoint reached. The sensor advances one point per physics step and stops at the end." );
	}

	void Detection( string id, Component subject )
	{
		switch ( id )
		{
			case "SWPlaceGps":
				Start( "Read your position and save points to find again later.", "Wire a Button to Store/Save Pos. Press it, move the GPS and compare Z with Recall Z to see how far you climbed." );
				In( "Store/Save Pos", "Pulse to add the current location to a list of up to 256 points." );
				In( "Next", "Pulse to select the next point. After the last one you return to the first." );
				In( "Remove Save Position", "Pulse to delete the selected point." );
				Position( "Vector" );
				Out( "Recall Vector, Recall X, Recall Y, Recall Z", "Selected saved position as a vector or three numbers." );
				Out( "Current Memory", "Selected point number starting at 1, or 0 for an empty list." );
				break;
			case "SWPlaceGyro":
				Start( "Measure how far a prop tilts or turns.", "Mount it on a prop and connect Roll to a Screen. Signed angles let you see a small tilt to either side of level without wrapping around to 359°." );
				Out( "Pitch, Yaw, Roll", "Nose up or down, turn and sideways tilt in degrees. Normally angles wrap at 360°." );
				Out( "X, Y, Z", "Pitch, yaw and roll in that order." );
				Out( "Angle", "All three angles together for an angle or vector input." );
				Out( "Magnitude", "Length of the three angle values treated as a vector." );
				break;
			case "SWPlaceSpeed":
				bool splitSpeed = subject is SWSpeedometer speed ? speed.LocalAxes : subject is SWPlaceSpeed toolSpeed && toolSpeed.LocalAxes;
				bool angularSpeed = subject is SWSpeedometer meter ? meter.Angular : subject is SWPlaceSpeed toolMeter && toolMeter.Angular;
				Start( (splitSpeed ? "Local axes" : "Speed in three units") + (angularSpeed ? " with angular velocity." : "."),
					splitSpeed ? "Drive straight forward at 50 units per second. A Screen on Y reads 50 and X reads 0." : "Move at 50 units per second. A Screen on KPH reads about 3.43." );
				if ( splitSpeed ) Out( "X, Y, Z", "Right, forward and up in local units per second. Reverse motion is negative." );
				else
				{
					Out( "Out", "Speed in units per second." );
					Out( "MPH, KPH", "Miles and kilometers per hour at 0.75 inches per unit." );
				}
				if ( angularSpeed ) Out( "AngVel_P, AngVel_Y, AngVel_R", "Pitch, yaw and roll in degrees per second. Turn around local up to read yaw." );
				Out( "Velocity", splitSpeed ? "Vector of the three local readings." : "World velocity vector." );
				Out( "Magnitude", "Speed in units per second in either mode." );
				Tip( "Changing mode", "Only replaced readings lose their wires. Reconnect them after switching back." );
				break;
			case "SWPlaceLocator":
			case "SWPlaceWaypoint":
				if ( id == "SWPlaceWaypoint" )
				{
					Start( "Lay out a route that a Beacon Sensor can follow.", "Enable Auto Link as you place points, or right-click one point and click the next. Link the sensor to the first point. Entering the radius advances it. Reload clears a link." );
					In( "Next", "Connect to the next Waypoint’s Position. This takes priority over a manual link." );
					Out( "Waypoints", "An entity list starting here and following the route until it ends, repeats or reaches 128 points." );
				}
				else
				{
					Start( "Track a point on a moving prop.", "Weld the Locator to the prop. Right-click a Beacon Sensor, then the Locator, or wire Position to the sensor’s Target." );
					Tip( "Mounting", "Leave Create Flat to Surface on to lay the base against the surface. Turn it off to stand new Locators on edge. Either way, the readings use world axes." );
					Tip( "Finding a Locator", "Enable Locators on a Target Finder to track these beacons. Waypoints are separate route points." );
				}
				Position( "Position" );
				Out( "VX, VY, VZ", "Velocity along each world axis in units per second." );
				break;
			case "SWPlaceBeacon":
				Beacon( subject );
				break;
			case "SWPlaceTargetFinder":
				var finder = subject as SWFinder;
				var finderTool = subject as SWPlaceTargetFinder;
				int slots = Math.Clamp( finder?.MaxTargets ?? finderTool?.MaxTargets ?? 1, 1, 10 );
				Start( $"Track {slots} slot" + (slots == 1 ? "" : "s") + $" with a {finder?.Shape ?? finderTool?.Shape} search every {finder?.ScanInterval ?? finderTool?.ScanInterval} seconds.",
					$"Enable Locators and place {slots + 1} nearby. Connect {slots}_Pos to a Beacon Sensor. Pulse {slots}-NextTarget to follow the spare and raise {slots}-HoldTarget to keep it." );
				Tip( "Resizing", "NPCs are enabled by default. Lowering Max Targets removes the higher slots, highlights and all their wires. Other slots remain connected." );
				In( "Hold, Next", "Hold pauses new searches. Pulse Next to cycle the first target." );
				In( "Ignore Entity, Ignore", "Exclude one entity or a whole list from the search." );
				In( "Origin", "Vector giving the search center in world space." );
				In( Series( "", slots, "-NextTarget" ), "Pulse to cycle only that slot." );
				In( Series( "", slots, "-HoldTarget" ), "Hold high to keep a selection while other slots search." );
				Out( "Count, Valid", "Number of candidates found and whether the first slot has a target." );
				Out( "Distance", "First target’s distance from the search center." );
				Out( "Entity", "First selected target." );
				Position( "Position" );
				Out( Series( "", slots ), "1 for an acquired target. A Beacon Sensor can also track this slot directly." );
				Out( Series( "", slots, "_Ent" ), "The entity selected in each slot." );
				Out( Series( "", slots, "_Pos" ), "The world position vector of each selected target." );
				break;
			case "SWPlaceRanger":
				var ranger = subject as SWRanger;
				var rangerTool = subject as SWPlaceRanger;
				bool zeroMiss = ranger?.ZeroOnMiss ?? rangerTool?.ZeroOnMiss ?? true;
				string readings = "";
				if ( ranger?.OutputDistance ?? rangerTool?.OutputDistance ?? true )
				{
					readings += " Distance";
					Out( "Dist", "Distance to contact in world units." + (zeroMiss ? " Zero on a miss." : " Full reach on a miss.") );
				}
				if ( ranger?.OutputPosition ?? rangerTool?.OutputPosition ?? false )
				{
					readings += " Position";
					Out( "Pos, Pos X, Pos Y, Pos Z", "World contact point as a vector and components. Zero on a miss." );
				}
				if ( ranger?.OutputMotion ?? rangerTool?.OutputMotion ?? false )
				{
					readings += " Velocity";
					Out( "Vel, Vel X, Vel Y, Vel Z", "World velocity vector and components in units per second. Zero without a body." );
				}
				if ( ranger?.OutputAngle ?? rangerTool?.OutputAngle ?? false )
				{
					readings += " Angle";
					Out( "Ang, Ang Pitch, Ang Yaw, Ang Roll", "Orientation and pitch, yaw and roll in degrees. Zero on a miss." );
				}
				if ( ranger?.OutputColour ?? rangerTool?.OutputColour ?? false )
				{
					readings += " Colour";
					Out( "Col RGB, Col R, Col G, Col B, Col A", "RGB vector, color and opacity from 0 to 255. White and opaque on a miss." );
				}
				if ( ranger?.OutputValue ?? rangerTool?.OutputValue ?? false )
				{
					readings += " Value";
					Out( "Val, ValSize", "Selected numeric output and count. Zero if missing or past the end." );
				}
				if ( ranger?.OutputSteamId ?? rangerTool?.OutputSteamId ?? false )
				{
					readings += " Steam ID";
					Out( "SteamID", "Player SteamID64 as text or empty." );
				}
				if ( ranger?.OutputUniqueId ?? rangerTool?.OutputUniqueId ?? false )
				{
					readings += " Unique ID";
					Out( "UniqueID", "Numeric connection identifier or zero without a player." );
				}
				if ( ranger?.OutputIds ?? rangerTool?.OutputIds ?? false )
				{
					readings += " Entity and ID";
					Out( "EntID, Entity", "Object ID and entity, zero and empty on a miss." );
				}
				if ( ranger?.OutputNormal ?? rangerTool?.OutputNormal ?? false )
				{
					readings += " Hit normal";
					Out( "HitNormal, HitNormal X, HitNormal Y, HitNormal Z", "Outward surface normal and components. Zero on a miss." );
				}
				Start( "Ranger measures Hit and RangerData." + readings, "Aim at a nearby prop to read 1 on Hit and aim clear to read 0." + (readings.Contains( "Velocity" ) ? " Move it along world X to read its speed on Vel X." : "") );
				Tip( "Sampling", (ranger?.HighResolution ?? rangerTool?.HighResolution ?? false) ? "Every physics step." : "About every 40 ms." );
				Tip( "Outputs", "Disabling a measurement removes all its wires. Other measurements and trace inputs stay connected." );
				In( "Length", $"Maximum reach in world units. Configured for {ranger?.Distance ?? rangerTool?.Distance ?? 1500}." );
				In( "X, Y", "Tilt the beam toward the device’s right and forward axes." );
				In( "Direction, Target", "A direction vector overrides tilt. A nonzero world target takes priority over both." );
				In( "Ignore Entity, Ignore", "Skip one object or a list of objects." );
				In( "SelectValue", "Select a numeric output counting from 1. Enable value sampling to read it." );
				Out( "Hit", "1 on contact, 0 on a miss." );
				Out( "RangerData", "Trace for a Marker, Probe or E2 input, including a miss." );
				break;
			case "SWPlaceEmarker":
				Start( "Point several devices at the same object without moving their wires.", "Right-click the marker and then a prop. Connect Entity to the device you want to control. Use Reload to clear the link." );
				In( "Ranger", "Connect RangerData to follow the current hit instead of the manually linked prop." );
				Out( "Entity, Valid", "The marked object and a 1 while the reference is usable." );
				Position( "Position" );
				break;
			case "SWPlaceMarkerList":
				Start( "Build a list of up to 128 objects and select one by number.", "Right-click the marker and select props to add them. Select one again to remove it. Wire Entities to a device that accepts a list." );
				In( "Entity", "Object to add or remove." );
				In( "Add Entity, Remove Entity", "Send a nonzero pulse to add or remove the object on Entity. Duplicates are skipped." );
				In( "Clear Entities", "Changing this signal empties the list." );
				In( "Index", "Select an entry starting at 1." );
				Out( "Nr, Entities", "Number of entries and the whole list." );
				Out( "Entity", "The object at Index." );
				Out( "Entity1 to Entity10", "Direct access to the first ten entries, independent of Index.", Series( "Entity", 10 ) );
				Position( "Position" );
				break;
			case "SWPlaceProbe":
				Start( "Check a prop’s mass, motion or orientation from a distance.", "Connect Ranger to a Ranger’s RangerData and choose the property you need. Wire Valid to an Indicator so you can see when the beam misses." );
				In( "Ranger, Entity", "Supply a trace to inspect its hit or an entity to inspect directly." );
				Out( "Valid, Frozen", "Valid means a target exists. Frozen is 1 if it has no moving physics body." );
				Out( "Mass", "Mass of the physics body in kilograms." );
				Out( "Vector, X, Y, Z", "The selected property together or by axis. Try position, velocity, angles, scale or a direction." );
				Out( "Magnitude", "Length of the selected vector." );
				break;
			case "SWPlaceTrigger":
				Start( "Count objects in a box and react when something crosses its boundary.", "Aim to preview the box. Pin it with the Debugging Tool to keep the outline visible. Connect Enter Pulse to a Counter’s Increment." );
				In( "Size, Offset", "Vectors for box dimensions and the shift of its center." );
				In( "Filter", "0 counts all, 1 players only and 2 nonplayers only." );
				In( "Owneronly", "Raise to limit the count to the same owner." );
				In( "Index", "Select a member starting at 1." );
				Out( "EntCount, Out", "Number inside at the latest check. A very fast crossing can occur between checks." );
				Out( "Entities, Entity", "All current members and the one selected by Index." );
				Out( "Entered, Exited", "Objects most recently seen entering and leaving." );
				Out( "Enter Pulse, Exit Pulse", "Short signals for arrivals and departures. Connect these to counters." );
				break;
			case "SWPlaceWater":
				Start( "Find out when a point on your build goes underwater.", "Mount the sensor at the waterline and wire an Indicator to Out. The sensor checks its own position eight times a second." );
				Out( "Out", "1 underwater and 0 above water." );
				Out( "Depth", "Distance below the top of a water box. Other water can trigger Out with a depth of 0." );
				break;
			case "SWPlaceDamageDetector":
				Start( "Measure damage to a prop or a group of linked objects.", "Mount it on the prop or right-click to link targets. Feed Clk to a Counter to count hits and Damage to a Screen to see their size." );
				In( "On", "Keep positive to monitor damage. Turning it off clears the reading." );
				In( "Entity, Entities", "Watch a specific object in place of the mount, or add a list of targets." );
				In( "Reset", "Pulse to clear stored hit information." );
				Out( "Damage, Out", "Total damage during the latest sample." );
				Out( "Clk", "Pulses when a hit is reported." );
				Out( "Victim, Victims", "Last damaged object and the list hit in the same sample." );
				Out( "Attacker, Type", "Who dealt the hit and its damage type, when known." );
				Out( "Position, Force", "Hit location and impulse as vectors. A drop in health alone cannot supply these details." );
				break;
			case "SWPlaceFriendslist":
				Start( "Check who is online from a list of names you enter.", "Separate names with commas. The list refreshes once a second and ignores capitalization. Use Index to pick a connected player." );
				In( "Index", "Select a connected match starting at 1." );
				In( "CheckEntity, CheckEntityID, CheckSteamID", "Check a player by entity, numeric entity ID or SteamID64 text." );
				In( "Any, All", "Test a list of players for at least one match or a match for everyone." );
				Out( "Checked", "Briefly sends 1 for a match or −1 for a miss, then returns to 0." );
				Out( "Friends", "List of matching players who are online." );
				Out( "AmountTotal", "Number of distinct names entered." );
				Out( "AmountConnected, Out", "Number of matching players online." );
				Out( "Player, Connected", "Selected player and a 1 if that entry exists." );
				break;
			case "SWPlaceServerinfo":
				var report = (SWServerOp)OperationIndex( subject );
				if ( report != SWServerOp.Combined )
				{
					string description = report == SWServerOp.Hostname ? "Server name as text." :
						report == SWServerOp.NumPlayers ? "Number of connected players." :
						report == SWServerOp.MaxPlayers ? "Maximum number of players." : "Elapsed game time in seconds.";
					Start( description, report == SWServerOp.Hostname ? "Connect Out to Source on a Text Screen." : "Connect Out to A on a Screen." );
					Out( "Out", description );
					Tip( "Changing report", "A numeric Out keeps its wires between numeric readings. Changing to or from text disconnects them." );
					break;
				}
				Start( "Build a server sign with live player counts.", "Connect a two-row Screen to Players and MaxPlayers. Connect a Text Screen’s Source to ServerName." );
				Out( "Players, Out", "Current connection count." );
				Out( "MaxPlayers", "Server player limit." );
				Out( "Uptime", "Elapsed game time in seconds." );
				Out( "ServerName", "Server title as text." );
				break;
		}
	}

	void Joint()
	{
		In( "Target", "For a single attachment, supply a marked body instead of aiming at it." );
		In( "Range", "How far to look for a body when aiming." );
		In( "Strength", "Breaking force for the joint. Use 0 for no limit." );
		In( "NoCollide", "Keep positive to prevent the joined bodies colliding with each other." );
	}

	void Physics( string id, Component subject )
	{
		switch ( id )
		{
			case "SWPlaceWheel":
				Start( "Mount a powered wheel with steering and a brake.", "Choose a wheel and click the chassis. Right-click to change the suspension axis or copy a wheel. Reload reverses it. Hold Shift to place another." );
				Tip( "Drive it", "Connect A: Go to a Dual Input. Check the direction arrow. The three lettered controls and Out appear on a Wire wheel. An ordinary Sandbox wheel only has the native controls." );
				In( "A: Go", "Match the configured forward, reverse or stop value. Defaults are 1, −1 and 0. This input takes priority over Forward and Reverse." );
				In( "B: Break", "Brake strength in percent. Use 0 to release or 100 for full braking." );
				In( "C: SpeedMod", "Percentage change in drive strength. 0 keeps normal power, −100 stops drive and lower values reverse it." );
				In( "Forward, Reverse", "Drive using the difference between these two signals." );
				In( "Brake", "A positive signal applies the full brake." );
				In( "TurnLeft, TurnRight", "Steer left or right. Equal signals cancel." );
				In( "Speed, Torque", "Set Sandbox wheel speed and power from 0 to 1." );
				Out( "Out", "Signed drive command after braking and reversal. Use a Speedometer for actual speed." );
				break;
			case "SWPlaceMotor":
				if ( OperationIndex( subject ) == (int)SWMotorMode.ConstantSpeed )
				{
					Start( "Constant Speed turns a prop at a chosen RPM relative to its base.", "Click the hub, the base and then a spot for the controller. Unfreeze the prop. Set 60 RPM and wire a Button to Mul for one turn per second while held." );
					In( "Mul", "Multiply RPM by this signal. Try 0.5 for half speed or −1 to reverse. Zero or disconnect brakes to a stop." );
					In( "RPM", "Override the saved revolutions per minute. Final speed is limited to 120 RPM in either direction." );
					In( "Torque", "Override Max torque, the limit on turning and braking force. Increase it if the load slows the axle. Zero lets it coast." );
					Tip( "Changing mode", "Switching to Torque disconnects RPM. Shared wires stay connected." );
				}
				else
				{
					Start( "Torque spins a prop with a chosen turning force.", "Click the hub, the base and then a spot for the controller. Unfreeze the prop. Try Mul at 1, then −1 to reverse." );
					In( "Mul", "Multiply Torque by this signal. Zero or disconnect cuts power and leaves friction active." );
					In( "Torque", "Base turning force before Mul. A heavier load accelerates more slowly." );
					In( "Friction", "Resist rotation even with power off (0–10,000, default 1). Use 0 to coast. Type a small value for light drag or raise it to brake a heavy wheel. Too much can stall the motor." );
					Tip( "Changing mode", "Switching to Constant Speed disconnects Friction. Shared wires stay connected." );
				}
				Joint();
				Out( "Angle", "Current hinge angle." );
				Out( "Out", "1 when the axle is connected, even while stationary." );
				break;
			case "SWPlaceServo":
				Start( "Swing a lever to a chosen angle.", "Click the pivot on the arm, then the base, then place the controller. Unfreeze the arm. Wire a 0/90 switch to A: Angle on the controller and connect its Angle output to a screen." );
				Tip( "Mounting", "Orange marks zero and green shows increasing angles. R cancels either step or removes a finished Servo. Left-click the controller to update, right-click to copy or Shift-click to start another placement. Older two-click builds still use the arm." );
				Tip( "Holding a load", "Start locked holds the initial pose until a turn. Lock at target holds after each turn. Leave it off to brake once and allow pushing." );
				Tip( "Tuning", "Acceleration controls how quickly the arm reaches Max Speed. The servo compensates for the arm’s mass. Friction slows a free arm. A nonzero force limit lets the axle break. Allow collision with the base only if the arm can clear it. Wire Extras default sets friction to 0 instead of 1 and leaves both locks alone." );
				In( "A: Angle", "Target degrees from the base. −10 means 350°. A changed target replaces the move. Disconnect to return to zero." );
				In( "B: Direction", "For the next target, use 0 for the shorter turn, negative for increasing angles or positive for decreasing. A tie goes increasing." );
				In( "C: SpeedMod", "Scale Max Speed on the next turn. −50 halves it and +100 doubles it, up to 1440°/s. −100 cuts drive and lower values reverse the route." );
				Out( "Angle", "Measured degrees from 0 up to 360, sampled every 0.3 seconds even if blocked or pushed." );
				break;
			case "SWPlaceHydraulic":
				Start( "Move two attachment points together or apart with a spring or winch.", "Click two attachment points, then place the controller. Right-click a prop to find the opposite point. Reload cancels placement or removes the link." );
				Tip( "Choosing the motion", "Use a spring to push and pull, or a winch for pull only. A load can stretch the spring beyond its target length." );
				In( "Length", "Set the desired separation directly, at least 1 world unit." );
				In( "In, Out", "Shorten or extend at Speed times the signal. The last change wins. Send 0 to stop." );
				In( "Constant, Damping", "Adjust spring stiffness and resistance to bouncing." );
				Joint();
				Out( "Length, Out", "Measured distance between the ends. Out updates every step." );
				Out( "Target Length", "The requested length, even when the load prevents reaching it." );
				Out( "Constant, Damping", "Current spring stiffness and damping." );
				break;
			case "SWPlaceClutch":
				Start( "Control how strongly a joint resists turning.", "Right-click the controller and then two props to pair them. Repeat for more pairs. Reload on a prop removes its pairs." );
				In( "Friction", "Raise to resist rotation and lower to let the parts turn freely." );
				In( "Pairs", "An entity list for controlling pairs together." );
				Joint();
				Out( "Out", "Number of active pairs, or the hinge angle when driving a single hinge." );
				break;
			case "SWPlaceLatchJoint":
				Start( "Weld two bodies together while a signal is on.", "Point at a prop and connect Activate to a Button with Toggle enabled. If the weld breaks, turn the switch off and on to try again." );
				In( "Activate", "Hold positive to weld. Lower to release." );
				In( "Ent1, Ent2", "Supply the two bodies directly to weld a pair away from the latch." );
				Joint();
				Out( "Welded, Out", "Both read 1 while the weld holds." );
				break;
			case "SWPlaceGrabber":
				Start( "Pick up an object and carry it with your build.", "Aim at a movable prop. Hold Grab to catch it and release to drop it. No Grab Gravity suspends gravity on the held prop." );
				In( "Grab", "Keep high to hold. After a break, release before grabbing again." );
				Joint();
				Out( "Holding, Out", "Both read 1 while holding a body." );
				Out( "Grabbed Entity", "The object currently held." );
				break;
			case "SWPlaceNailer":
				Start( "Fasten a prop in front of the tool and choose how it can move.", "Aim at a prop within reach. Pulse Axis to make a hinge. Pulse Release when you want to detach it." );
				In( "Weld, Axis, Ballsocket", "Pulse one to fix the prop rigidly, allow rotation on one axis or let it swivel freely." );
				In( "Release", "Pulse to remove the current joint." );
				Joint();
				Out( "Out", "1 while attached." );
				break;
			case "SWPlaceFreezer":
				Start( "Stop motion or turn off collisions independently.", "Right-click to link one or more bodies. With no links, supply an Entity or use the module itself. Return each control to 0 to release its restriction." );
				In( "Freeze, Activate", "Either input can lock motion with a positive signal." );
				In( "Disable Collisions", "Raise to let other objects pass through, even if motion is enabled." );
				In( "Entity", "A marked body to control when there are no direct links." );
				break;
			case "SWPlaceWeight":
				Start( "Change a body’s mass while a machine is running.", "Wire a marked prop to Entity and send 10 to Weight. Without an Entity wire the module changes its own mass." );
				In( "Weight", "Mass in kilograms. Zero and negative signals keep the last positive setting." );
				In( "Entity", "Which prop to weigh. Changing targets restores the previous body’s mass setting." );
				Out( "Weight, Out", "Reported physics mass. A frozen body can report 0." );
				break;
			case "SWPlaceBuoyancy":
				Start( "Change how strongly a submerged prop rises or sinks.", "Mount it on a prop or right-click to link several. Try Percent at 1, then increase it for more lift." );
				In( "Percent", "Use a ratio from −10 to 10. Normal lift is 1, double is 2 and a negative value pushes down." );
				In( "Entity", "Choose a body in place of the mount when there are no direct links." );
				Out( "Out", "Number of submerged bodies the device is acting on." );
				break;
			case "SWPlaceForcer":
				Start( "Push or pull a movable prop along a beam.", "Aim at a prop and try Force. Move the beam off center and try OffsetForce to make it turn. Enable Reaction for recoil on the mount." );
				In( "Force", "Push through the center of the body. Negative values pull." );
				In( "OffsetForce", "Apply force at the point where the beam hits." );
				In( "Velocity", "Drive the body along the beam at the requested speed." );
				In( "Length", "How far the beam reaches." );
				Out( "Hit", "The body being acted on." );
				Out( "Out", "1 while applying a command to an eligible body." );
				break;
			case "SWPlaceGimbal":
				Start( "Turn a prop to face a moving target.", "Mount it on the prop, connect Target to a Locator’s Position and enable On. Set Degrees Per Second for the turn speed." );
				In( "On", "Keep positive to turn." );
				In( "X, Y, Z, Target", "World point to face. A Target vector replaces the three coordinates." );
				In( "Direction, Angle", "Direction overrides the target point. An Angle overrides both with a rotation in degrees." );
				In( "AngleOffset", "Add a rotation to align a sideways or upside-down mount." );
				In( "Entity", "Marked body to turn instead of the mount." );
				Out( "Out", "Angular error in degrees before the turn, or 0 when inactive." );
				break;
			case "SWPlaceTeleporter":
				Start( "Move a prop or a connected assembly to a destination.", "Save a point on a GPS, connect TargetPos to Recall Vector and pulse Jump. Choose single-body movement to leave the other parts behind." );
				In( "X, Y, Z, TargetPos", "Destination in world coordinates. A wired position replaces the three numbers." );
				In( "TargetAngle", "Rotation at the destination in pitch, yaw and roll." );
				In( "Entity", "Choose a marked body instead of the mount." );
				In( "Sound", "Control the jump sound." );
				In( "Jump", "Pulse to move once. Allow time between jumps." );
				Out( "Out", "Briefly 1 on a successful move." );
				break;
			case "SWPlaceThruster":
				Start( "Push a build in the direction of the mounting surface.", "Mount it on a movable prop. Connect A to a Button and unfreeze the prop. Choose the exhaust and sound in settings." );
				Tip( "Tune the response", "Force Min ignores weak commands. Force Max caps forward input. Enable Bidirectional for reverse thrust." );
				Tip( "Mount and swap", "R rotates the preview. Right-click copies settings. Shift + R swaps the housing while keeping the weld. Reverse moves the plume to the base." );
				Tip( "Presets", "Standard restores 1500 force and silent fire. Fine control uses 150 and plasma. Submarine runs only underwater with bubbles and a machine sound. Presets keep your model and wiring." );
				Tip( "Water", "Even partial immersion can switch exhaust. Turn off either environment to stop force, exhaust and sound there." );
				In( "A, Mul", "Signed thrust multiplier. A takes priority over Mul." );
				In( "Activate, Reverse", "Without A or Mul, thrust follows Activate minus Reverse." );
				In( "Power", "Extra multiplier from 0 to 4, normally 1." );
				break;
			case "SWPlaceVthruster":
				var jet = subject as SWVectorThruster;
				var nozzle = subject as SWPlaceVthruster;
				bool angled = jet?.AngleInputs ?? nozzle?.AngleInputs ?? false;
				bool length = jet?.UseMagnitude ?? nozzle?.UseMagnitude ?? false;
				var space = jet?.Axes ?? nozzle?.Axes ?? SWThrustSpace.Local;
				string frame = space == SWThrustSpace.World ? "World axes stay fixed." : space == SWThrustSpace.Local ? "Local axes turn with the mount." : "Local XY turns with the mount and Z stays vertical.";
				Start( (angled ? "Pitch and Yaw" : "XYZ or Vector") + " exhaust. " + frame + (length ? " Length sets strength." : " Mul sets strength."),
					(angled ? "Wire Pitch and Yaw to 0" : "Set X to 2 and leave Y and Z at zero") + (length ? "" : " and Mul to 1") + ". Positive force pushes against " + (space == SWThrustSpace.World ? "world X." : "the mount’s forward axis in the selected space.") + " Switching inputs keeps Mul and Entity. Rewire the direction to restart." );
				Tip( "Rotate before welding", "Click the surface and move the mouse to turn the colored axes. Hold Shift to snap to 45°. Click again to place or press R to cancel. A wall’s X points down at zero rotation." );
				Tip( "Force and exhaust", "Negative Mul reverses the push while the exhaust keeps its aim. Force Max limits Force × Mul in both directions. Picking up the thruster or its mount pauses thrust." );
				Tip( "Water and presets", "Standard restores silent fire. Fine control reduces Force to 150. Submarine runs only underwater. Turn off either environment to stop force, sound and exhaust there." );
				In( "Mul", length ? "Ignored while Use Magnitude takes the transformed exhaust length." : "Signed multiplier, initially zero. Reverse needs Bidirectional. Small values up to the minimum or 0.01 stop thrust." );
				if ( angled ) In( "Pitch, Yaw", "Degrees. Zero points along X. Pitch 90 points along Y. With Pitch zero, Yaw 90 points up along Z." );
				else
				{
					In( "X, Y, Z", "Exhaust components. A zero direction stops the thruster." );
					In( "Vector, Direction", "Supply all three components. Vector takes priority over Direction, then the separate components." );
				}
				In( "Entity", "Push an authorized body at the upper face of the thruster. An invalid target stops thrust." );
				break;
			case "SWPlaceHoverball":
				Start( "Hold a height or climb and descend on command.", "Enable HoverMode. Connect ZVelocity to a Dual Input and release the keys to keep the new height. Increase Resistance to reduce bouncing." );
				In( "HoverMode, On, Toggle", "On and HoverMode enable lift with a nonzero signal. Pulse Toggle to switch it." );
				In( "ZTarget, TargetZ", "Set an absolute height in world coordinates." );
				In( "ZVelocity, Up, Down", "Change the target at a rate set by ZVelocity plus Up minus Down." );
				In( "Speed, Resistance", "Scale the climb rate and damp motion." );
				Position( "Position" );
				Out( "Distance, Error", "Target height minus actual height. Positive means below target." );
				Out( "TargetZ", "Current height goal." );
				break;
			case "SWPlaceBalloondeployer":
				Start( "Lift a load with a balloon that you can deploy and retract.", "Choose a shape and pulse Deploy. Adjust Force and Length in flight. To attach it rigidly, enable Weld before deploying." );
				In( "Deploy, Retract", "Pulse to create the balloon or remove it." );
				In( "Length, Force", "Tether length and lift. Start with 64 and 500." );
				In( "Weld?, Popable?", "Choose a rigid attachment or allow the balloon to pop with positive signals." );
				In( "BalloonType", "Select Basic with 0, Heart with 1 or Star with 2." );
				Out( "Deployed, Out", "Both read 1 while a balloon is present." );
				Out( "BalloonEntity", "The deployed balloon." );
				break;
			case "SWPlaceSpawner":
				Start( "Make copies of a prop on demand.", "Mount it on a prop or wire a template. Pulse Spawn and check the copy. Set a delay, a limit and an optional lifetime to control how many stay in the world." );
				In( "Template", "Marked prop to copy instead of the mount." );
				In( "Spawn, SpawnEffect", "Pulse Spawn to request a copy. SpawnEffect controls the visual effect." );
				In( "Undo", "Pulse to remove the oldest copy." );
				In( "UndoEnt, UndoSelected", "Changing UndoEnt to one of the copies removes it. Pulse UndoSelected to act on the current selection." );
				Out( "LastSpawned, Props", "Newest copy and the list of copies in newest-first order." );
				Out( "Out", "Number of remaining copies." );
				break;
		}
	}

	void Vehicles( string id, Component subject )
	{
		switch ( id )
		{
			case "SWPlacePod":
				Start( "Give a seated player control of a circuit.", "Right-click the controller and link a seat. Connect an Indicator to Active and a second one to W. Sit down and move forward." );
				In( "Seat, Vehicle", "Either accepts a marked seat." );
				In( "Disable", "Suspend driver key and aim readings while keeping occupancy available." );
				In( "Lock, Eject", "Lock prevents entry to the empty seat. Pulse Eject to release the driver." );
				Out( "Active, Out", "1 when the seat has a driver." );
				Out( "Driver, Entity, Vehicle", "Driver and Entity give the player. Vehicle gives the seat." );
				Out( "W, S, A, D", "Forward, back, left and right actions. Each is 1 while held." );
				Out( "Space, Shift, Ctrl, Alt, Duck", "Jump, run, duck and walk. Ctrl and Duck both report ducking." );
				Out( "Mouse1, Mouse2, R, E, F, Use, Zoom", "Primary and secondary attack, reload, use, flashlight and view actions. E and Use report the same action." );
				Out( "MouseX, MouseY", "Horizontal and vertical mouse movement." );
				Out( "AimPos, AimVector", "Point the driver aims at and direction of their gaze." );
				Out( "AimEntity, Distance", "Object under the crosshair and distance along the sight line." );
				Out( "Pitch, Yaw", "Driver’s world view angles in degrees." );
				Out( "Bearing, Elevation", "Horizontal and vertical aim relative to the seat." );
				Out( "Speed", "Seat speed in world units per second." );
				break;
			case "SWPlaceEyepod":
				Start( "Turn the driver’s view into a two-axis control.", "Link a seat and raise Enable. Use Absolute to measure angles from a center or turn it off to measure movement since the last update." );
				In( "Vehicle, Vehicles", "One marked seat or a list of seats to monitor." );
				In( "Enable, Reset", "Keep Enable high to track. Pulse Reset to center on the current view." );
				In( "SetPitch, SetYaw", "Hold the vertical or horizontal view at a chosen angle in degrees." );
				In( "SetViewAngle", "Set both angles with one vector, overriding the separate wires." );
				In( "UnfreezePitch, UnfreezeYaw", "Raise to let the driver move that axis again." );
				Out( "X, Y, XY", "Horizontal and vertical readings separately or together. Zero When Inactive controls whether they clear or hold." );
				Out( "Out", "1 when enabled with a driver." );
				break;
			case "SWPlaceExitPoint":
				Start( "Choose where players appear when they leave a seat.", "Link a seat and set Local Position beside it. Use a local angle so the exit turns with the vehicle." );
				In( "Entity, Entities", "Choose one seat or a list of seats." );
				In( "Enable", "Apply the new exit while on. Turn off to restore previous exits." );
				In( "Position, Angle", "Exit point and facing in world coordinates." );
				In( "Local Position, Local Angle", "Exit offset and rotation relative to each seat." );
				Out( "Out", "1 while at least one exit is being controlled." );
				break;
			case "SWPlaceVehicle":
				Start( "Drive an empty buggy using wires.", "Mount the controller on a buggy or link it to one. Raise Engine and feed a small positive value to Throttle. The wheels need ground contact to drive." );
				In( "Vehicle", "A marked vehicle to control." );
				In( "Lock, Engine", "Lock the seat or enable driving. These work independently." );
				In( "Throttle, Steering", "Use −1 to 1 for reverse to forward and left to right. Steering needs motion." );
				In( "Boost, Handbrake", "Boost adds half again as much power. Handbrake overrides acceleration to slow down." );
				Out( "Vehicle, Out", "The controlled car and a 1 when it is available." );
				Out( "Speed, Gear", "The car’s current speed and gear." );
				break;
			case "SWPlaceCam":
				bool mouse=(subject as SWCameraControl)?.ClientMovement ?? (subject as SWPlaceCam)?.ClientMovement ?? false;
				bool owner=(subject as SWCameraControl)?.PlayerView ?? (subject as SWPlaceCam)?.PlayerView ?? true;
				Start( "Switch to a remote view or steer a Sandbox Camera.", owner ?
					"Connect Position to a GPS and Activated to a Button with Toggle enabled. Turn it on to see from the GPS. Backspace leaves the view. Switch off and on to return." :
					"Owner viewing is off. Link a chair to show the view to its driver, or wire Camera to steer a video feed." );
				Tip( "Link drivers", "Right-click the controller, then a chair or an attached prop. Hold Shift to add more. Select the controller and press R on a chair to unlink it, or on the controller to clear all. Yellow lines show linked chairs." );
				Tip( "Status", "Red means unlinked, orange means waiting for a driver or signal, and green means active. Another controller cannot take over an occupied view." );
				Tip( "Aim", mouse ? "Move the mouse to orbit Position. Free movement lets you roll over the top. Move relative to parent makes the orbit turn with the vehicle. Enable mouse wheel zoom to pull back farther." :
					"Use Angle or Direction to point the camera. Enable Client movement to let each viewer orbit Position with the mouse instead." );
				Tip( "Obstacles", "Auto unclip pulls the camera in when a wall blocks it. Ignore water lets it pass through the surface. Turn off Draw Player or Draw Parent if the view is inside a body." );
				Tip( "Smooth speed", "Lower the speed for a softer follow. This preference affects every controller you view and stays with you when you copy a build." );
				In( "Camera", "Connect Video on a Sandbox Camera to steer its lens. Turn off owner viewing for a feed alone." );
				In( "Seat, Vehicles", "Seat adds a single chair. A new Vehicles list replaces the linked chairs. Use an Advanced Marker or an E2 array of entities." );
				In( "Activated", "Any nonzero value starts the view for the owner or linked drivers. Zero releases it." );
				In( "X, Y, Z, Position", "Set the view origin or orbit center. Position supplies all three coordinates together." );
				In( "Pitch, Yaw, Roll, Angle", "Set rotation in degrees. Angle supplies all three together. Mouse control ignores these wires." );
				In( "Direction, UnRoll", "Aim along a vector. In free movement, hold UnRoll to level the view with the parent or horizon." );
				In( "Parent", "Follow a marked prop as it moves and turns. Use parent-local coordinates to supply offsets from the prop instead of world coordinates." );
				In( "Distance, MaxDistance", "Distance pulls back a parented or orbiting view. MaxDistance limits extra wheel zoom. Total pullback stops at 16,000 units." );
				In( "FOV, FLIR", "Set player field of view up to 90°. Zero restores the usual view. FLIR highlights warm objects in grayscale." );
				In( "FilterEntities", "Ignore these objects when aiming, in addition to the connected parts of the parent or controller." );
				Out( "On", "1 while someone is viewing or a video feed is being steered. An empty chair alone gives 0." );
				Out( "CamPos, CamDir, CamAng", "Lens position, forward direction and rotation from the first viewer, updated ten times a second. Wheel zoom is private." );
				Out( "HitPos, X, Y, Z", "End of the sight line as a world position or separate numbers." );
				Out( "Magnitude", "Distance from the world origin to the end of the sight line." );
				Out( "Trace", "Aim result with the object hit, position, normal and distance." );
				Cell( "Wirelink", "Use the Wirelink tool on this controller. Connect your E2 chip’s Cam input to Wirelink. Write Cam[4] = 45 to narrow the view. These cells are write-only. " + WriteAccess );
				Cell( "1–5  ·  View", "1 activates, 2 sets Parent by numeric entity ID, 3 and 4 set FOV, 5 switches FLIR. Use the Parent wire for a marked prop." );
				Cell( "6–13  ·  Pose", "6–8 set X, Y, Z. 9 sets Distance. 10–12 set pitch, yaw and roll. 13 switches UnRoll." );
				Cell( "14–22  ·  Switches", "14 parent-local coordinates, 15 client movement, 16 free movement, 17 localized movement, 18 wheel zoom, 19 auto unclip, 20 ignore water, 21 draw player and 22 draw parent." );
				break;
		}
	}

	void Visuals( string id, Component subject )
	{
		switch ( id )
		{
			case "SWPlaceScreen":
				var screen = subject as SWScreen;
				var screenTool = subject as SWPlaceScreen;
				bool rows = screen?.TwoRows ?? screenTool?.TwoRows ?? false;
				bool floor = screen?.RoundDown ?? screenTool?.RoundDown ?? false;
				string label = screen?.Caption ?? screenTool?.Caption;
				label = string.IsNullOrWhiteSpace( label ) ? "Screen" : SWText.Clip( label, 40 );
				string second = SWText.Clip( screen?.SecondLabel ?? screenTool?.SecondLabel ?? "", 40 );
				Start( (rows ? "Two readings" : "One reading") + (floor ? " rounded down." : " with decimals."),
					$"Wire a Constant Value of 3.5 to A. {label} shows " + (floor ? "3." : "3.5.") + (rows ? $" Connect 8 to B to show 8 on {second}." : "") );
				In( "A", "First reading under " + label + "." );
				if ( rows ) In( "B", "Second reading under " + second + "." );
				In( "Hold", "Keep positive to freeze. Release to resume sampling every 0.05 seconds." );
				Tip( "Two Rows", "A and Hold stay wired. Disabling the second row removes its cable and reading." );
				break;
			case "SWPlaceTextScreen":
				Start( "Display a sign or a changing message.", "Enter a Message for a fixed sign. For live text, connect Source to Output on a Keyboard and type." );
				Tip( "Screen model", "Text wraps every 20 characters and shrinks to fit the glass. Add line breaks for a narrow panel." );
				In( "Source", "Text to display, up to 128 characters. Disconnect to show Message again." );
				In( "Blank", "Raise to hide the text without erasing it." );
				break;
			case "SWPlaceScope":
				Start( "Plot a path with X and Y, or follow a signal over time.", "Enable Sweep and connect Y to Wave on the Oscillator E2 example. The default 50 samples at 0.08 seconds show about four seconds. For XY mode, turn Sweep off and connect the Figure eight example to Memory." );
				Tip( "Placement", "Stand the monitor upright or choose Create flat to surface for a wall. A square screen gives X and Y equal spacing. Changing models removes wires to missing controls." );
				In( "X, Y", "X moves right and Y moves up. The edges are ±Full Scale. In XY mode a jump of one Full Scale or more lifts the pen. Sweep replaces X with time." );
				In( "Length", "Keep at least one sample, up to the server limit (normally 100). Zero restores 50." );
				In( "Update Frequency", "Seconds between samples. A positive value overrides Sample Seconds. Zero or less restores 0.08 seconds." );
				In( "R, G, B", "Override Ink with channels from 0 to 255. All zero brings back the green beam." );
				In( "Pause, Hold, Clear", "Any nonzero Pause or Hold freezes sampling. Pulse Clear to erase the trace, even while paused." );
				Memory( "Read or write X at 0, Y at 1, red at 2, green at 3, blue at 4, Length at 5 and seconds between samples at 6." );
				break;
			case "SWPlaceIndicator":
				Start( "Show a number as a color between two endpoints.", "With the Wiring Tool select A here, then Pressed on a Button. Press Use on the button to change the light from red to green." );
				In( "A", "Send 0 for red, 1 for green or 0.5 for a halfway blend. Change the two values and colors to suit your sensor. Readings outside the range keep the nearest color." );
				Tip( "Color scale", "Aim at the indicator to see the reading and percentage. Swap the values to reverse the scale. Equal values keep A color. Adjust either color’s alpha to fade the model." );
				Tip( "Mounting", "Choose Matte, Shiny or Metal. Use the 90° option to turn either segment or the station clock before placing it." );
				break;
			case "SWPlacePixel":
				Start( "Show a bright color on the model, even in shadow. It does not light the room.", "Send 255 to Red and 128 to Green for orange. The last wire to change wins. A single channel leaves the other two alone." );
				In( "Red, Green, Blue", "Separate levels from 0 to 255." );
				In( "Color", "Set all three channels at once. Values round down. Disconnecting Color clears all three." );
				In( "RGB", "Six decimal digits. The first three add 24 per step of red, green and blue. The final three add gray to all channels." );
				In( "PackedRGB", "Red × 65536 + green × 256 + blue. For example, 65280 gives pure green." );
				break;
			case "SWPlaceDecoder":
				Start( "Light seven physical bars to show a digit or a custom pattern.", "Feed 8 into Digit to light all seven bars. Turn on Manual to control them individually." );
				In( "Digit", "Choose 0–9 in automatic mode." );
				In( "A, B, C, D, E, F, G", "In Manual, a positive number lights a bar. A starts at the top, B through F run clockwise and G is the middle." );
				In( "Clear", "Hold high to turn every bar off in either mode." );
				Out( "A, B, C, D, E, F, G", "1 for each lit bar. Use these to drive a second display." );
				break;
			case "SWPlaceLight":
			case "SWPlaceLamp":
				if ( id == "SWPlaceLamp" )
				{
					Start( "Shine a cone of light onto a surface.", "Point the lamp at a wall and pick a projected texture. Narrow the beam for a spotlight." );
					In( "Angle, FOV", "Either sets the full cone angle from 2° to 180°." );
					In( "Texture", "A text source can override the projected texture. Disconnect to use the picker." );
				}
				else
				{
					var light = subject as SWLight;
					var tool = subject as SWPlaceLight;
					bool glow = light?.Glow ?? tool?.Glow ?? false;
					Start( (glow ? "Glow on." : "Glow off.") + " The sprite follows the light colour." +
						((light?.Directional ?? tool?.Directional ?? false) ? " Directional adds a 90° cone." : "") +
						((light?.Radiant ?? tool?.Radiant ?? false) ? " Radiant lights the area." : ""),
						"Set Red to 255 and On to 1. Set SpriteSize to 32 for a red flare." + (glow ? " Wire GlowSize to 128 and GlowBrightness to 4 to light nearby surfaces. Disabling Glow removes only those two wires." : " Other wires survive changes to the light components.") );
					In( "SpriteSize", "Flare diameter, 0–256. Set 0 to hide just the sprite." );
					if ( glow )
					{
						In( "GlowBrightness", "Glow strength 0–10, otherwise the Brightness setting." );
						In( "GlowSize", "Glow radius 0–1024, otherwise the Distance setting. Zero hides the glow." );
					}
				}
				In( "On", "Nonzero turns on the light. Zero switches it off." );
				In( "TurnOn, TurnOff", "Pulse to turn the light on or off until the next command." );
				In( "Toggle, Trigger", "Pulse either to reverse the current state." );
				In( "Red, Green, Blue, RGB", "Set individual channels from 0 to 255. An RGB vector takes priority over all three." );
				In( "Brightness, Distance", "Intensity from 0 to 100 and reach from 1 to 8192 world units." );
				break;
			case "SWPlaceGraphics":
			case "SWPlaceEgpEmitter":
			case "SWPlaceEgpHud":
				if ( id == "SWPlaceGraphics" )
				{
					bool transparent=(subject as SWGraphics)?.Transparent ?? (subject as SWPlaceGraphics)?.Transparent ?? false;
					bool flat=(subject as SWGraphics)?.CreateFlat ?? (subject as SWPlaceGraphics)?.CreateFlat ?? true;
					Start( "Draw shapes, text and gauges from Expression 2.", "Open Dial in an Expression 2 chip. Wire Display to EGP. Press Use on the monitor to send the player through User." );
					Tip( "Placement", (flat ? "New screens lie flat against the surface. " : "New screens stand upright on their bottom edge. ") + "Turn Freeze off for a loose screen or to follow a welded prop. Weld to world works independently." );
					Tip( "Background", transparent ? "Empty areas show the housing underneath." : "Empty areas are black. Enable Transparent background to reveal the housing." );
					Tip( "Controls", "Left-click to update the screen. Right-click to copy its settings. Press R on a screen to redraw your view or Shift + R to apply the selected model." );
					Out( "User", "The player who pressed Use on the screen, for one simulation tick." );
					Out( "Wirelink", "Connect an E2 Wirelink input here to draw on the screen." );
					Tip( "Screen model", "The drawing fills the glass. Choose a square model for round dials on the default 512 × 512 canvas." );
				}
				if ( id == "SWPlaceEgpEmitter" )
				{
					bool cached = (subject as SWGraphicsEmitter)?.UseRenderTarget ?? (subject as SWPlaceEgpEmitter)?.UseRenderTarget ?? true;
					Start( "Project an upright E2 drawing above the base.", "Connect your chip’s Graphics input to EGP or its Wirelink input to Wirelink. Try Finish line. Use the chip to start the countdown." );
					Tip( "Placement", "New emitters start frozen. Turn Freeze off for a loose base or to follow a welded prop. Weld to world works independently." );
					Tip( "Use render target", cached ? "Cached drawing. Position places the center. Scale grows the drawing around it." : "Direct drawing. The top left stays 64 units back and 64 units above Position as the drawing grows." );
					Tip( "Visibility", "Draw emitters and extra draw distance affect your view only. Aim at the base and press R to reload its drawing. Shift + R applies the model." );
					In( "Position", "Replace the center offset of (0, 0, 71) in local units. Each axis is limited to ±150. Disconnect to reset to zero." );
					In( "Angle", "Replace the initial 90° roll with local pitch, yaw and roll in degrees. Disconnect for zero rotation." );
					In( "Scale", "1 gives a 128-unit square. Values range from 0.04 to 2. Disconnecting sends zero and leaves the smallest size." );
					Out( "User", "The player who pressed Use on the base, for one simulation tick." );
					Out( "Wirelink", "Connect an E2 Wirelink input to draw on this emitter." );
				}
				if ( id == "SWPlaceEgpHud" )
				{
					var hud=subject as SWGraphicsHud;
					var tool=subject as SWPlaceEgpHud;
					bool owner=hud?.ShowOwner ?? tool?.ShowOwner ?? false;
					bool guests=hud?.AllowGuests ?? tool?.AllowGuests ?? true;
					Start( "Draw an E2 overlay on a player’s screen.", "Try Rally dashboard. Wire Display to EGP, then press Use on the base. Right-click the HUD and a chair to link its driver. Hold Shift on the chair to keep linking." );
					Tip( "Viewers", (owner ? "The owner starts connected. " : "The owner starts disconnected. ") + (guests ? "Guests can press Use." : "Guests can only join through a seat.") );
					Tip( "Placement", "Starts frozen. Turn Freeze off to follow a welded prop. World welding is independent." );
					Tip( "Controls", "Aim at the base and press R to redraw. Right-click the base, then press R on a linked chair to unlink it or on the base to clear links. Disconnect all in the HUD tool to leave overlays." );
					In( "0 to 512", (hud?.Scaled==true ? "Fitting 512 × 512 to the screen. " : "Using screen pixels. ") + "Wire a nonzero value to stretch a 512 × 512 drawing. Zero restores pixels. Use egpScrSize to read your viewport." );
					In( "Vehicles", "Adds chairs from an Advanced Marker or E2 array. Removing a chair from the list leaves it linked." );
					In( "Seat, Seats", "Show the HUD to drivers while these live seat references are connected." );
					Out( "Wirelink", "Connect an E2 Wirelink input. Use egpConnectedUsers to list viewers." );
				}
				Tip( "Update a drawing", "Objects persist between updates. Reuse an object’s number to move or recolor it. A running program can draw again after a clear." );
				In( "Clear", "Pulse to remove all objects on this canvas." );
				Out( "EGP", "Connect an E2 Graphics input here so the program can draw on this canvas." );
				break;
			case "SWPlaceHudindicator":
				var hudTool = subject as SWPlaceHudindicator;
				var gauge = subject as SWHudIndicator;
				var style = gauge?.Style ?? hudTool?.Style ?? SWGaugeStyle.Number;
				bool show = gauge?.ShowOwner ?? hudTool?.ShowOwner ?? false;
				var valueMode = gauge?.ShowValue ?? hudTool?.ShowValue ?? SWGaugeValue.None;
				string how = style == SWGaugeStyle.Bar ? "Percent Bar fills from the left with the high colour." :
					style == SWGaugeStyle.Gradient ? "Gradient blends the background between your two colours." :
					style == SWGaugeStyle.Circle ? "Full Circle turns clockwise from your start angle. Zero points right." :
					style == SWGaugeStyle.SemiCircle ? "Semi-circle sweeps from left to right. Start angle only affects Full Circle." :
					"Basic shows a text readout.";
				how += show ? " You see this gauge." : " Enable Show in my HUD to see it yourself.";
				how += valueMode == SWGaugeValue.Value ? " The number shows A even outside the range." :
					valueMode == SWGaugeValue.Percent || show && style == SWGaugeStyle.Number ? " It shows a percentage of the range." : " Only the description appears as text.";
				Start( "Put a gauge on a player’s screen.", how + " Gauges stack by description at your HUD X and Y. Press Reload on the indicator then a chair to toggle its link, or twice on the indicator to clear links. Right-click or Use another player’s gauge to register. Shift + right-click copies settings." );
				In( "A", "Sets the prop colour and gauge between the low and high values. Reverse the values to reverse the gauge." );
				In( "Seat, Seats", "Show the gauge to drivers of one chair or a list of chairs." );
				In( "HideHUD", "Positive hides the owner’s readout and guests who opted in before registering. Drivers who only have seat access still see it." );
				Out( "Out", "The original A value, even while hidden." );
				break;
			case "SWPlaceRtCamera":
				Start( "Create a video feed with a configurable resolution and field of view.", "Connect Camera on an RT Screen to Video here. Enable Start Active on both or wire both Active inputs. Apply personal settings to change all your camera views." );
				In( "Active", "Any nonzero signal enables the camera. It starts off." );
				In( "FOV", "10 to 120 degrees, initially 80. Smaller angles zoom in. Unplugging sets the lens to 10°. Reapply the initial angle to reset it." );
				Tip( "Mounting", "Camera and CCTV look away from the surface. Aim the lens at the area you want to watch." );
				Tip( "Rendering slowdown", "Zero renders every frame. At 0.8, two visible cameras render every other frame. Several screens can share one camera." );
				Out( "Video", "The camera picture for an RT Screen or Sandbox TV." );
				break;
			case "SWPlaceRtScreen":
				var effect = (subject as SWRenderScreen)?.Effect ?? (subject as SWPlaceRtScreen)?.Effect ?? SWMonitorEffect.Normal;
				int mode = Math.Clamp( (int)effect, 0, 10 );
				string[] effects = { "Normal", "Projector", "Noisy projector", "Flicker 128", "Flicker 256", "Combine display", "Combine interface", "Combine hologram", "Security noise", "TV noise", "Scanlines" };
				string[] looks = { "Original picture without filtering.", "Pale, jittering double exposure.", "A washed-out image with moving grain.", "Coarse bands flicker at 24 frames per second.", "Fine bands flicker at 24 frames per second.", "Fast scanlines with a pulsing tint.", "A grid rolls across the picture.", "Slow luminous bands with a pulsing tint.", "Cool monochrome surveillance picture with static.", "Interlaced television interference.", "Moving horizontal stripes with a flickering tint." };
				bool tint = mode == 5 || mode == 7;
				Start( effects[mode] + ". " + looks[mode], "Wire Camera to Video on an RT Camera. Enable Start Active on both or wire both Active inputs. " +
					(tint ? "Set Param Color1 to (1,0,0), Param Color2 to (0,0,1) and Param ColorPeriod to 2 for a two-second red to blue cycle." :
					mode == 1 ? "Set Param NoiseScale to zero to steady the image, then raise it to see the picture shake." :
					"Set both scales to 0.5 and both scroll values to 0.25 for a centered close-up.") );
				Tip( "Models", "Choose a TV, flat panel, framed monitor or circuit board. Hover over a board to see its size." );
				Tip( "Change effect", "The six camera and framing wires stay connected. Shared parameters survive. Rewire removed parameters when switching back." );
				In( "Camera", "The video feed to show. A direct tool link takes priority." );
				In( "Active", "Nonzero shows the picture. Apply a larger personal render range if it disappears at a distance." );
				In( "Scale X, Scale Y", "Starts at 1. Smaller values zoom in. Negative values flip the picture. Unplugging sets that axis to zero. Wire 1 to restore it." );
				In( "Scroll X, Scroll Y", "Start of the visible area as fractions from the left and top." );
				if ( tint )
				{
					In( "Param Color1, Param Color2", "RGB tint vectors in 0–1 units. Defaults are 0.99 on all channels and white. Unplugging a tint sets it to black." );
					In( "Param ColorPeriod", "Seconds for a full sine cycle. Defaults to 0.1. Zero or unplugging holds the first tint." );
				}
				if ( mode == 1 ) In( "Param NoiseScale", "Multiplier for horizontal jitter. Starts at 8. Unplugging stops the jitter." );
				break;
			case "SWPlaceGpulibSwitcher":
				Start( "Move a live picture from a screen to another surface.", "Right-click the switcher, then a Screen, Text Screen, Digital Screen, Console Screen, Character LCD, Oscilloscope, Graphics Screen or Graphics Tablet. Mark a flat prop and wire the marker’s Entity to Target. Press R on the switcher to unlink." );
				In( "Target", "Where to draw. Disconnect to return the picture to the linked screen." );
				Out( "Screen", "The original screen. Keep its wires connected." );
				Out( "Target", "The entity currently showing the picture." );
				Out( "LocalPosition", "Center of the picture relative to the target." );
				Out( "LocalAngle", "Orientation of the picture relative to the target." );
				Out( "Resolution", "Local height of the picture divided by 1024. Zero when unlinked." );
				break;
			case "SWPlaceLasReceiver":
				Start( "Use a handheld Wire Pointer to send an aim point to a circuit.", "Match the Pointer channel or right-click this receiver with the Pointer. Hold primary fire on a surface. Check Active before using the coordinates." );
				Out( "Active, Distance", "1 while receiving and distance from the pointer to the hit. Both drop to 0 when updates stop." );
				Position( "Pos" );
				Out( "Normal", "Direction out of the hit surface." );
				Out( "Entity, RangerData", "Object under the pointer and the trace for other devices." );
				break;
		}
	}

	void Effects( string id, Component subject )
	{
		switch ( id )
		{
			case "SWPlaceHologrid":
				bool gpsMode = (subject as SWHoloGrid)?.WorldMode ?? (subject as SWPlaceHologrid)?.StartGPS ?? false;
				Start( gpsMode ? "GPS mode keeps dots at world coordinates." : "Local mode moves and turns dots with the grid or its reference.",
					"Right-click a Holo Emitter, then this grid. Press Use on the grid to switch modes. Try moving the grid in each mode." );
				Tip( "Link", "Choose the same emitter again or the world to unlink. Reload cancels selection. A direct link overrides a wired Grid. Shift + right-click copies settings." );
				In( "UseGPS", "Any nonzero value selects GPS. Zero or disconnect selects local. Use overrides a steady signal until the value changes." );
				In( "Reference", "Connect an Entity Marker’s Entity output to follow a prop in local mode. Reload on the grid disconnects Reference only." );
				Out( "Grid", "Connect to Grid on one or more Holo Emitters. This removes their Local input and its wire while the grid controls them." );
				Out( "Out", "1 in world mode and 0 in local mode." );
				break;
			case "SWPlaceHoloemitter":
				var emitter = subject as SWHolo;
				var holoTool = subject as SWPlaceHoloemitter;
				int frame = emitter?.FrameMode ?? 0;
				bool keep = emitter?.KeepLatestDot ?? holoTool?.KeepLatestDot ?? false;
				float cutoff = emitter?.MaxFadeTime ?? holoTool?.MaxFadeTime ?? 5;
				string projection = frame == 3 ? "Grid GPS uses world coordinates." : frame == 2 ? "Grid uses its reference or its own axes." : frame == 1 ? "Local follows the linked object." : "Local follows the emitter.";
				Start( projection + (keep ? " The latest dot stays bright." : " Each dot has its own lifetime."),
					(frame < 2 ? "Set Local to 1, then change Z to 50." : "Change Z to 50.") + " Turn on LineBeam before drawing two points to connect them." );
				Tip( "Link", "Right-click the emitter then a prop or grid. Choose the emitter again or the world to unlink. Reload cancels selection. A direct link takes priority over wired Grid." );
				Tip( "Max fade time", cutoff == 0 ? "No extra time limit. Set FadeTime to zero for a persistent drawing." : $"Dots disappear after {cutoff} seconds even if still bright. Set this limit to zero to disable it." );
				In( "Active", "Zero hides the drawing. New points still arrive and older ones keep aging." );
				In( "X, Y, Z, Pos", "Each changed axis adds a dot. Use Pos to change all three at once without drawing intermediate dots." );
				if ( frame < 2 ) In( "Local", "World coordinates by default. Use a nonzero value to attach new dots to the moving frame." );
				In( "Grid", "A Holo Grid disconnects Local. Other wires survive. Press Use on the grid to toggle GPS." );
				In( "Color, Size", "Set RGB from 0 to 255 per channel and a size from 0 to 100. New dots start white at size 1." );
				In( "Draw, Clear", "Pulse Draw to repeat the current dot. Hold Clear to erase the drawing and block new dots." );
				In( "FadeTime", "Seconds for a new dot to fade, from 0 to 100. Default 1. Zero stops fading. Max fade time still applies." );
				In( "LineBeam, GroundBeam", "LineBeam connects this dot to the next using this dot’s color and twice its size. GroundBeam shines from the frame origin to this dot." );
				Out( "Out", "1 while active and clear is low." );
				Out( "Memory", "Number of retained dots. Use the Wirelink tool for register access." );
				Cell( "Wirelink", "Stage XYZ at 1–3, Local at 4, RGB at 5–7, fade at 8, line at 9, ground at 10 and size at 11. Write any value to cell 0 for each dot. Cells 12 and 13 control Clear and Active." );
				break;
			case "SWPlaceFxEmitter":
				Start( "Repeat a particle effect at a chosen interval.", "Pick a thumbnail, wire On to a Button with Toggle enabled and set Delay to 1 for one burst per second." );
				In( "On", "Keep positive to repeat." );
				In( "Effect", "Override the picker with 0 for sparks, 1 for water splash, 2 for stomper dust or 3 for energy orb. Disconnect to restore the picker." );
				In( "Delay", "Seconds between bursts, from 0.05 to 20." );
				In( "Direction", "Aim the effect with a vector. Leave empty to follow the emitter." );
				Out( "Out", "Briefly 1 for each burst." );
				break;
			case "SWPlaceSpark":
				Start( "Show a recurring spark effect.", "Connect Lit to a Button with Toggle enabled. While on, the light makes a fresh burst of sparks about once a second." );
				In( "Lit", "Keep positive for sparks." );
				Out( "Out", "1 for the entire time the effect is enabled." );
				break;
			case "SWPlaceColorer":
				bool channels = subject is SWColorer colorer ? colorer.OutputColour : subject is SWPlaceColorer colorTool && colorTool.OutputColour;
				if ( channels )
				{
					Start( "Read four color channels from the target.", "Aim at a red prop and read R on a Screen. Pure red gives 255 on R and 0 on G and B." );
					Out( "R, G, B, A", "Red, green, blue and opacity every 0.1 seconds. All four read 255 on a miss." );
				}
				else
				{
					Start( "Hit detection with a paint beam.", "Aim at a visible prop to read 1 on Out. Aim clear to read 0." );
					Out( "Out", "1 on a renderer hit and 0 on a miss." );
				}
				In( "Fire", "Change to a nonzero value to paint a permitted prop." );
				In( "Length", "Reach along local up, initially 2000 units and capped at 8192." );
				In( "R, G, B, A", "Red, green, blue and opacity from 0 to 255. Each starts at 255." );
				In( "RGB", "A vector overrides the three individual color inputs." );
				Tip( "Output Colour", "Switching replaces all output wires. Input wires stay connected." );
				break;
			case "SWPlaceMaterializer":
				Start( "Replace a prop’s surface finish.", "Pick a finish, aim at a prop and pulse Paint. Choose Restore and pulse again to remove the override." );
				In( "Length", "Maximum distance to the prop." );
				In( "Material", "Text override for the picker. Use Steel, Tiles, White, Glow or Restore." );
				In( "Paint", "Pulse to apply the selected material." );
				Out( "Out", "Briefly 1 on success." );
				break;
			case "SWPlacePainter":
				Start( "Stamp colored marks on a surface.", "Choose the size and ink, aim at the surface and pulse Paint. A stamp on a prop moves with it." );
				In( "Paint, Clear", "Pulse Paint for one stamp or Clear to remove this painter’s marks." );
				In( "Length", "Maximum stamping distance." );
				In( "Decal", "Text to print on the stamp, up to 10 characters." );
				Out( "Out", "Number of marks kept by this painter." );
				break;
			case "SWPlaceTrail":
				Start( "Leave a fading ribbon behind a moving object.", "Mount it on a vehicle and raise Set. Make StartSize wider than EndSize for a tapered trail." );
				In( "Set", "Keep positive to leave a trail." );
				In( "Length", "How long each part stays visible, in seconds." );
				In( "StartSize, EndSize", "Widths at the beginning and end of the ribbon." );
				In( "R, G, B, A", "Red, green, blue and opacity from 0 to 255." );
				Out( "Out", "1 while emitting." );
				break;
			case "SWPlaceTurret":
				Start( "Fire single shots or a repeating burst along the barrel.", "Choose a gun to load its firing sound. Try a single shot with Damage and Force set to 0. A muzzle flash still appears with tracers off." );
				Tip( "Sound and tracers", "Pick a sound to preview it. Clear the selection to use the gun’s sound again. The server can limit firing speed and pellet count." );
				In( "Shoot, Fire", "Pulse Shoot once or hold Fire to repeat. Shots during the cooldown are skipped." );
				In( "Delay", "Minimum seconds between shots." );
				In( "Damage, Force", "Damage per hit and the push applied on impact." );
				In( "NumBullets, Spread", "Projectiles per shot from 1 to 10 and spread from 0 for straight ahead to 1 for the widest pattern." );
				In( "Sound, Tracer", "Text overrides for the gun sound and tracer style. Disconnect to return to the menu choices." );
				Out( "Out", "1 on an update that fires." );
				Out( "HitEntity, Bullet", "Last hit object and the shot trace." );
				break;
			case "SWPlaceDetonator":
				Start( "Trigger a linked charge or apply damage to one object.", "Mount it on the target or right-click to link it. A successful trigger consumes the detonator." );
				In( "Entity", "A marked object takes priority over the link or mount." );
				In( "Trigger", "Pulse to set off a charge or apply the configured damage." );
				Out( "Out", "Idle at 0. The detonator removes itself on success, so use Trigger to time another device." );
				break;
			case "SWPlaceExplosive":
			case "SWPlaceSimpleExplosive":
				if ( id == "SWPlaceExplosive" )
				{
					Start( "Start a timed blast with a signal or by depleting the charge’s health.", "Set Delay and Reload Time in seconds. Connect a Screen to Out to see the countdown. Enable Remove After for a single use." );
					In( "ResetHealth", "Pulse to repair the charge." );
					Out( "Health", "Remaining health of the charge." );
					Out( "Out", "Seconds left before the blast, or 0 when idle." );
				}
				else
				{
					Start( "Trigger an immediate blast with a matching signal.", "Wire a Button to Detonate. Return to 0 and allow time to reload before triggering again. Remove After makes it single-use." );
					Out( "Out", "Countdown time. With no delay this stays at 0." );
				}
				In( "Detonate", "Change to a nonzero number matching the size of Trigger Value. Either sign works. The default is 1." );
				break;
			case "SWPlaceIgniter":
				Start( "Start or put out a fire on an eligible target in front of the device.", "Aim within the configured range. Use separate buttons for A and Extinguish. Server settings and permissions limit which targets respond." );
				In( "A, Extinguish", "Pulse A to ignite or Extinguish to put the fire out." );
				In( "Length", "Duration of the fire in seconds." );
				Out( "Out", "Briefly 1 when the action succeeds." );
				break;
		}
	}

	void Timer( SWTimeMode mode )
	{
		switch ( mode )
		{
			case SWTimeMode.Timer:
				Start( "Measure elapsed time in seconds.", "Connect Run to a Button with Toggle enabled, Reset to a Button and Out to a Screen. Turn the Button off to pause and on to resume." );
				In( "Run", "Count while positive. Zero or a negative value pauses the timer." );
				In( "Reset", "Keep positive through an update to clear the timer. It stays at zero until released." );
				Out( "Out", "Elapsed seconds, excluding pauses." );
				break;
			case SWTimeMode.Accumulator:
				Start( "Add a changing amount each second.", "Connect a Constant Value of 2 to A to add two units per second. Use a negative value to subtract." );
				In( "A", "Amount to add per second." );
				In( "Hold", "Keep positive to freeze the total." );
				In( "Reset", "Keep positive to clear the total, even while held." );
				Out( "Out", "Running total." );
				break;
			case SWTimeMode.Smoother:
				Start( "Limit how quickly a number changes.", "Set Default Rate to 2 and switch A from 0 to 10. Out takes five seconds to reach 10." );
				In( "A", "Target value." );
				In( "Rate", "Maximum change per second. Zero stops movement. Disconnect to use Default Rate." );
				Out( "Out", "Smoothed value." );
				break;
			case SWTimeMode.Monostable:
				Start( "Turn a short press into a timed pulse.", "Connect Run to a Button and Out to an Indicator. Set Duration in seconds or wire Time." );
				In( "Run", "Pulse to start. Hold positive to repeat with one update off between pulses." );
				In( "Time", "Pulse length in seconds. Disconnect to use Duration." );
				In( "Reset", "Keep positive to cancel the pulse and prevent another one." );
				Out( "Out", "1 during a pulse and 0 otherwise." );
				break;
			default:
				Start( "Measure how a number changes.", "Connect a changing sensor reading to A and display Out on a Screen." );
				In( "A", "Number to sample each update." );
				if ( mode == SWTimeMode.Derivative ) Out( "Out", "Change per second." );
				else if ( mode == SWTimeMode.Delta360 ) Out( "Out", "Change since the last update, wrapped to −180 up to but excluding 180 degrees." );
				else Out( "Out", "Current value minus the previous sample." );
				break;
		}
	}

	// Only the settings printed in the open Clock guide participate in refresh.
	bool _free;
	float _seconds;
	float _duty;
	float _min;
	float _max;
	public bool ClockChanged( Component subject )
	{
		if ( subject is SWClock clock )
			return _free != clock.FreeRunning || _seconds != clock.Seconds || _min != clock.Min || _max != clock.Max ||
				(clock.Wave == SWWave.Square && _duty != clock.Duty);
		if ( subject is SWPlaceClock tool )
			return _free != tool.FreeRunning || _seconds != tool.Seconds || _min != tool.Min || _max != tool.Max ||
				(tool.Wave == SWWave.Square && _duty != tool.Duty);
		return false;
	}

	void Clock( SWWave wave, Component subject )
	{
		var clock = subject as SWClock;
		var tool = subject as SWPlaceClock;
		_free = clock != null ? clock.FreeRunning : tool == null || tool.FreeRunning;
		_seconds = clock != null ? clock.Seconds : tool == null ? 1f : tool.Seconds;
		_duty = clock != null ? clock.Duty : tool == null ? 0.5f : tool.Duty;
		_min = clock != null ? clock.Min : tool == null ? 0f : tool.Min;
		_max = clock != null ? clock.Max : tool == null ? 1f : tool.Max;
		switch ( wave )
		{
			case SWWave.Square:
				Start( "Square alternates between two steady levels.", "Feed 0.25 to PulseTime and 0.75 to GapTime from two Values. The light stays on for a quarter second and off for three quarters." );
				Tip( "Without timing wires", "Square duty sets the high fraction of each cycle. The current value is " + _duty + " (default 0.5)." );
				Out( "Out", "Square sends Max through the end of the high time, then Min during the gap." );
				break;
			case SWWave.Saw:
				Start( "Saw rises and falls in straight ramps with optional holds.", "Send 1 to SlopeRaiseTime and 1 to SlopeDescendTime. Leave both holds free. Out climbs for one second and falls for one second." );
				Tip( "Without timing wires", "Out rises from Min towards Max and jumps back to Min each cycle." );
				Out( "Out", "Saw reports the current ramp value or the level of the active hold." );
				break;
			case SWWave.Pulse:
				Start( "Pulse sends a single high update at regular intervals.", "Connect Out to a Counter’s Increment and send 0.5 to TickTime. With levels 0 and 1 the counter advances twice per second." );
				Out( "Out", "Pulse sends the high level for one update, then the low level until the next tick." );
				break;
			case SWWave.Triangle:
				Start( "Triangle climbs and descends at a constant speed.", "Feed 2 to Period. A Screen on Out shows a straight rise to Max in one second and a straight fall to Min in the next." );
				Out( "Out", "Triangle reaches Max halfway through each cycle and returns to Min at the end." );
				break;
			case SWWave.Sine:
				Start( "Sine moves smoothly between two levels.", "Feed 4 to Period. Watch Out on an Oscilloscope’s Y input. The smooth curve starts halfway up, peaks after one second and bottoms out after three." );
				Out( "Out", "Sine starts at the midpoint and slows near Max and Min." );
				break;
		}
		Tip( "Before trying it", "Use a fresh Clock with levels 0 and 1. Connect an Indicator’s A to Out. " +
			(_free ? "Free Running is on by default. Leave Run free." : "Free Running is off. Send 1 to Run.") );
		Tip( "Settings", "Seconds per cycle is " + _seconds + " (default 1). The shortest fallback cycle takes two updates and the longest takes one day. The low and high settings are " + _min + " and " + _max + "." );
		Tip( "Changing Wave", "Changing the wave restarts the cycle. Matching inputs and Out keep their wires. Other inputs disconnect and need rewiring if you switch back." );
		In( "Run", "A connected number overrides Free Running. Positive runs, zero or negative pauses at the low level." );
		In( "Reset", "Hold positive to clear elapsed time and stay low, even while Run is high." );
		if ( wave == SWWave.Pulse )
		{
			In( "TickTime", "Seconds between ticks. Zero or less sends high every update. Leave free to use Seconds per cycle." );
			return;
		}
		if ( wave == SWWave.Square || wave == SWWave.Saw )
		{
			Tip( "Stage timing", "Connecting any stage replaces cycle timing. Unconnected or negative stages last zero seconds. If all durations are zero, Out stays at Min." );
			if ( wave == SWWave.Saw ) In( "SlopeRaiseTime", "Seconds to climb from Min to Max." );
			In( "PulseTime", "Seconds to hold Max." );
			if ( wave == SWWave.Saw ) In( "SlopeDescendTime", "Seconds to fall from Max to Min." );
			In( "GapTime", "Seconds to hold Min before repeating." );
		}
		else In( "Period", "Seconds per complete cycle. A positive number overrides Seconds per cycle. Zero or less uses the setting." );
		In( "Min", "Override the configured low level, initially 0." );
		In( "Max", "Override the configured high level, initially 1." );
	}

	void Latch( SWLatchMode mode, Component subject )
	{
		if ( mode == SWLatchMode.Latch || mode == SWLatchMode.Transparent )
		{
			bool edge = mode == SWLatchMode.Latch;
			Start( edge ? "Latch samples Data when Clk rises." : "D-Latch (Transparent) follows Data while Clk is positive.",
				"Set Data to 4, raise Clk and change Data to 7. Out " + (edge ? "stays 4 until the next rising edge." : "follows to 7. Lower Clk to hold 7.") );
			In( "Data", "Number to store. Starts at zero." );
			In( "Clk", edge ? "Raise above zero to capture once. Lower to rearm." : "Hold positive to track changes. Zero or less freezes the reading." );
			Out( "Out", "Stored number, initially zero." );
		}
		else if ( mode == SWLatchMode.SR || mode == SWLatchMode.RS )
		{
			bool sr = mode == SWLatchMode.SR;
			Start( sr ? "SR holds its bit when both controls are high." : "RS gives reset priority at 1 or above.",
				"Raise S to 1, then raise R to 1. Out " + (sr ? "stays 1 until you lower S." : "becomes 0 even with S held.") );
			In( "S", sr ? "Positive sets the bit if R is zero or lower." : "Positive sets the bit while R is below 1." );
			In( "R", sr ? "Positive clears the bit when S is zero or lower." : "Positive clears the bit unless S is positive and R is below 1." );
			Out( "Out", "Stored bit, initially 0. Lower both controls to hold it." );
		}
		else
		{
			bool enabled = mode == SWLatchMode.ToggleWhile;
			float on = subject is SWLatch d ? d.OnValue : ((SWPlaceLatch)subject).OnValue;
			float off = subject is SWLatch chip ? chip.OffValue : ((SWPlaceLatch)subject).OffValue;
			Start( enabled ? "Toggle While switches levels only when enabled." : "Toggle switches levels on each rising edge.",
				(enabled ? "Set While to 1. " : "") + $"With level pins free, pulse Clk once for {on} on Out. A second pulse returns it to {off}." );
			In( "Clk", "Raise above zero to flip. Lower to rearm." );
			In( "OnValue", $"Override the on level ({on}). A wired zero counts." );
			In( "OffValue", $"Override the off level ({off})." );
			if ( enabled ) In( "While", "Zero or less forces off. Enabling while Clk is high also flips the switch." );
			Out( "Out", "Selected number. Starts off." );
		}
		Tip( "Changing mode", "Shared pins keep their wires. Rewire removed pins when you return. A held clock gives no extra edge." );
	}

	void Timing( string id, int index, Component subject )
	{
		switch ( id )
		{
			case "SWPlaceCounter":
				Start( "Count events, one step at a time.", "Wire Increment to a Button’s Pressed output and a Screen to Out. Each press adds one. Keep Clk disconnected for simple counting." );
				In( "Increment, Decrement", "Pulse to add or subtract one step." );
				In( "Data", "Step size when Use Data is on. Otherwise Amount sets the step." );
				In( "Clk", "For clocked counting, hold exactly one direction and pulse Clk. Changing direction while Clk is high can also count." );
				In( "Reset", "Hold positive to clear the total and prevent counting." );
				Out( "Out", "Running total." );
				break;
			case "SWPlaceLatch":
				Latch( (SWLatchMode)index, subject );
				break;
			case "SWPlaceTimer":
				Timer( (SWTimeMode)index );
				Tip( "Changing mode", "Updating a chip clears its reading and disconnects wires for inputs the new mode lacks. Shared inputs and Out stay connected. Switching back requires rewiring the removed inputs." );
				break;
			case "SWPlaceClock":
				Clock( (SWWave)index, subject );
				break;
			case "SWPlaceDelay":
				Start( "Wait before sending a timed pulse.", "Connect Clk to a Button. Set Delay to 2 seconds and Hold to 1. The output turns on two seconds after the press and stays on for one second." );
				In( "Clk", "Pulse to start. A held signal repeats after the cycle finishes." );
				In( "Delay, Hold", "Seconds to wait and seconds to stay on. Zero Hold still gives one brief pulse." );
				In( "Reset", "Cancel the current cycle and block starts while high." );
				Out( "Out", "1 during the hold and 0 otherwise." );
				Out( "TimeElapsed", "Seconds into the current wait or hold phase." );
				Out( "Remaining", "Seconds left before the hold starts." );
				break;
		}
	}

	void Gate( SWBinaryOp op )
	{
		string name = op.ToString();
		string rule = "";
		string result = "";
		string a = "2", b = "3";
		string first = "First number", second = "Second number";
		bool fold = false;
		switch ( op )
		{
			case SWBinaryOp.Add: fold = true; rule = "Add the connected numbers."; result = "5"; break;
			case SWBinaryOp.Multiply: fold = true; rule = "Multiply the connected numbers."; result = "6"; break;
			case SWBinaryOp.Min: fold = true; rule = "Pick the smallest connected number."; result = "2"; break;
			case SWBinaryOp.Max: fold = true; rule = "Pick the largest connected number."; result = "3"; break;
			case SWBinaryOp.Average: fold = true; rule = "Divide the sum by the number of operands."; result = "2.5"; break;
			case SWBinaryOp.And: fold = true; name = "AND"; rule = "Send 1 if all inputs are positive, otherwise 0."; result = "1"; break;
			case SWBinaryOp.Or: fold = true; name = "OR"; rule = "Send 1 if any input is positive, otherwise 0."; result = "1"; break;
			case SWBinaryOp.Xor: fold = true; name = "XOR"; rule = "Send 1 for an odd count of positive inputs, otherwise 0."; result = "0"; break;
			case SWBinaryOp.Nand: fold = true; name = "NAND"; rule = "Send 0 if all inputs are positive, otherwise 1."; result = "0"; break;
			case SWBinaryOp.Nor: fold = true; name = "NOR"; rule = "Send 1 if no inputs are positive, otherwise 0."; result = "0"; break;
			case SWBinaryOp.Xnor: fold = true; name = "XNOR"; rule = "Send 1 for an even count of positive inputs, including zero, otherwise 0."; result = "1"; break;
			case SWBinaryOp.Subtract: rule = "Subtract B from A."; second = "Amount to subtract"; result = "-1"; break;
			case SWBinaryOp.Divide: rule = "Divide A by B. If the magnitude of B is below 0.0001, send 0."; first = "Dividend"; second = "Divisor"; a = "6"; result = "2"; break;
			case SWBinaryOp.Modulo: rule = "Take the remainder of A divided by B. A zero divisor gives 0."; first = "Dividend"; second = "Divisor"; a = "7"; result = "1"; break;
			case SWBinaryOp.Power: rule = "Raise A to the power B."; first = "Base"; second = "Exponent"; result = "8"; break;
			case SWBinaryOp.Round: rule = "Round A to B decimal places. Use 0 for whole numbers or −1 for tens."; first = "Number to round"; second = "Decimal places from −7 to 7"; a = "2.56"; b = "1"; result = "2.6"; break;
			case SWBinaryOp.Percent: rule = "Divide Value by Max and multiply by 100. If the magnitude of Max is below 0.0001, send 0."; first = "Part"; second = "Whole representing 100%"; a = "3"; b = "4"; result = "75"; break;
			case SWBinaryOp.AndAdd: name = "And Add"; rule = "Add A and B only if both are positive. Otherwise send 0."; result = "5"; break;
			case SWBinaryOp.Equal: rule = "Send 1 if A and B differ by less than 0.001, otherwise 0."; result = "0"; break;
			case SWBinaryOp.NotEqual: name = "Not Equal"; rule = "Send 1 if A and B differ by at least 0.001, otherwise 0."; result = "1"; break;
			case SWBinaryOp.Less: rule = "Send 1 if A is below B, otherwise 0."; result = "1"; break;
			case SWBinaryOp.Greater: rule = "Send 1 if A is above B, otherwise 0."; result = "0"; break;
			case SWBinaryOp.LessOrEqual: name = "Less Or Equal"; rule = "Send 1 if A is at or below B, otherwise 0."; result = "1"; break;
			case SWBinaryOp.GreaterOrEqual: name = "Greater Or Equal"; rule = "Send 1 if A is at or above B, otherwise 0."; result = "0"; break;
			case SWBinaryOp.BitAnd: name = "Bit And"; rule = "Keep the bits set in both whole numbers."; result = "2"; break;
			case SWBinaryOp.BitOr: name = "Bit Or"; rule = "Keep the bits set in either whole number."; result = "3"; break;
			case SWBinaryOp.BitXor: name = "Bit Xor"; rule = "Keep the bits set in exactly one whole number."; result = "1"; break;
			case SWBinaryOp.ShiftLeft: name = "Shift Left"; rule = "Move the bits of A left by B places."; first = "Whole number"; second = "Bit count"; a = "6"; b = "1"; result = "12"; break;
			case SWBinaryOp.ShiftRight: name = "Shift Right"; rule = "Move the bits of A right by B places, filling with zeros."; first = "Whole number"; second = "Bit count"; a = "6"; b = "1"; result = "3"; break;
			case SWBinaryOp.Atan2: rule = "Find the direction of the point (B, A) in radians."; first = "Vertical coordinate"; second = "Horizontal coordinate"; a = "1"; b = "0"; result = "about 1.5708 radians"; break;
			case SWBinaryOp.AngleDifference: name = "Angle Difference"; rule = "Wrap A minus B to the shortest signed turn in radians."; first = "Target in radians"; second = "Start in radians"; result = "-1 radian"; break;
			case SWBinaryOp.AngleDifferenceDegrees: name = "Angle Difference Degrees"; rule = "Wrap A minus B to the shortest signed turn in degrees."; first = "Target in degrees"; second = "Start in degrees"; a = "10"; b = "350"; result = "20 degrees"; break;
			case SWBinaryOp.Random: rule = "Sample a new number between A and B each physics step."; first = "First endpoint"; second = "Second endpoint"; result = "a number between 2 and 3"; break;
		}

		bool percent = op == SWBinaryOp.Percent;
		string left = percent ? "Value" : "A";
		string right = percent ? "Max" : "B";
		string inputs = left + " = " + a + " and " + right + " = " + b;
		Start( name + " · " + rule, "Use two Value chips. Wire only " + inputs + ". Connect Out to a Screen to see " + result + "." );
		Tip( "Changing operation", "Add is the default. Out and matching inputs stay wired. " +
			(percent ? "Switching to or from Percent disconnects all inputs." :
			fold ? "Switching to two letters removes C through H. Percent removes all letter wires." :
			"Switching here keeps A and B and removes other inputs. Percent uses different names.") +
			" Reconnect removed wires if you switch back." );
		if ( fold ) In( Lines, "Connect any letters to numbers. Empty inputs are skipped. A wired zero counts. Fewer than two numbers are padded with zeros." );
		else
		{
			In( left, first + ". Defaults to 0." );
			In( right, second + ". Defaults to 0." );
		}
		Out( "Out", name + " sends " + result + " for " + inputs + ". " + rule );
	}

	void Multi( SWFold operation )
	{
		string op = operation.ToString();
		switch ( op )
		{
			case "Add": Summary = "Add the connected numbers together. Try 2 and 3 for a total of 5."; break;
			case "Multiply": Summary = "Multiply the connected values. Feeding 2 and 3 gives 6."; break;
			case "Min": Summary = "Pick the smallest connected number, useful for finding the lowest level in a group."; break;
			case "Max": Summary = "Pick the largest connected number. Try it with two temperature readings."; break;
			case "Average": Summary = "Add the readings and divide by their count. Inputs of 2 and 4 give 3."; break;
			case "And": Summary = "Turn on only when every connected input is positive."; break;
			case "Or": Summary = "Turn on when at least one connected input is positive."; break;
			case "Xor": Summary = "Turn on when an odd number of inputs are positive. With two switches, exactly one must be on."; break;
			case "Nand": Summary = "Turn off only when all connected inputs are positive."; break;
			case "Nor": Summary = "Turn on only when none of the connected inputs are positive."; break;
			case "Xnor": Summary = "Turn on when an even number of inputs are positive, including zero."; break;
			case "Select": Summary = "Choose one input by its letter position. Choice 3 always picks C."; break;
		}
		Summary = op + " · " + Summary;
		if ( operation == SWFold.Select )
		{
			Tip( "Try it", "Wire 3 to H and set Choice to 8. Out gives 3 even with A through G empty." );
			In( "Choice", "Round down to select 1 for A through 8 for H. Other positions return 0." );
			In( Lines, "Fixed positions. Unwired inputs read as zero." );
		}
		else
		{
			string result = new string[] { "5","6","2.5","2","3","1","1","0","0","0","1" }[(int)operation];
			Tip( "Try it", $"Connect 2 to B and 3 to H. With the other letters empty, Out gives {result}." );
			In( Lines, "Skip empty letters but count wired zeros. One wire is paired with zero." );
		}
		Out( "Out", (int)operation >= 5 && (int)operation <= 10 ? "1 for true and 0 for false." : "Numeric result." );
		Tip( "Changing operation", "Letter wires and Out stay connected. Leaving Select removes Choice until you rewire it." );
	}

	void VectorOperation( SWVectorOp op )
	{
		string[] examples = {
			"A (1,2,3) gives X 1, Y 2 and Z 3.", "Connect A (1,0,0) and H (0,1,0) for (1,1,0).",
			"A (3,0,0) minus B (1,0,0) gives (2,0,0).", "A (1,0,0) gives (-1,0,0).",
			"A (1,2,3) and B (1,1,0) give (1,2,0).", "A (2,4,6) and B (1,2,3) give (2,2,2).",
			"A (1,0,0) with B 2 gives (2,0,0).", "A (2,0,0) with B 2 gives (1,0,0).",
			"A (0,4,0) gives (0,1,0).", "A (1,0,0) and B (0,1,0) give (0,0,1).",
			"A (-2,1,0) gives (2,1,0).", "A (1.2,2.7,0) gives (1,3,0).",
			"A (3,0,0) beats B (0,2,0).", "A (1,0,0) beats B (0,2,0).",
			"A (1,2,3) gives (2,3,1).", "A (1,2,3) gives (3,1,2).",
			"A (-2,4,1) with Min 0 and Max 2 gives (0,2,1).", "A (1,0,0) and Scalar 1 give (1,0,0).",
			"Hold A still. After the first update the result is zero.", "Hold A at (1,0,0) for one second after Clear to get approximately (1,0,0).",
			"Apply (1,2,3) to In and pulse Clk to hold (1,2,3).", "Apply (2,0,0) to In with Clk high. Lower Clk to hold (2,0,0).",
			"A (350,0,0) gives (-10,0,0).", "A (0,0,0) gives (1,0,0).", "A (0,0,0) gives (0,-1,0).", "A (0,0,0) gives (0,0,1).",
			"A (1,0,0) with B at yaw 90° gives (0,1,0).", "A (0,1,0) gives Yaw 90°.",
			"Connect Magnitude to a Screen. It reads 1 with no input cables.",
			"Leave A empty. Connect just H (1,2,3) and set Sel to 1 for (1,2,3).",
			"Apply (1,2,3) to In and set Sel to 3. C gets (1,2,3) and A stays zero.",
			"Leave A empty. Connect H (3,0,0) and set Choice to 8 for (3,0,0).",
			"A (3,4,5) between Min (0,0,0) and Max (1,2,3) gives (1,2,3).",
			"A (0,1,0) gives Yaw about 1.57.", "A (1,2,3) displays [1,2,3] on a Text Screen." };
		Summary = op + " · " + Summary;
		Tip( "Try it", examples[(int)op] );
		bool latch = op == SWVectorOp.Latch || op == SWVectorOp.Transparent;
		if ( op == SWVectorOp.Multiplexer || op == SWVectorOp.Demultiplexer ) In( "Sel", "Round down to select a channel from 1 to 8. Invalid or missing positions give zero." );
		if ( op == SWVectorOp.SelectEight ) In( "Choice", "Fixed index from 1 to 8. The default 0 selects A." );
		if ( op == SWVectorOp.Add || op == SWVectorOp.Multiplexer || op == SWVectorOp.SelectEight ) In( Lines, "Vector inputs in letter order." );
		else if ( latch || op == SWVectorOp.Demultiplexer ) In( "In", "Vector to store or route." );
		else if ( op != SWVectorOp.RandomUnit ) In( "A", "First vector, initially zero." );
		switch ( op )
		{
			case SWVectorOp.Select: In( "Scalar", "Positive selects A. Otherwise select B." ); In( "B", "Second vector, initially zero." ); break;
			case SWVectorOp.Subtract: case SWVectorOp.Multiply: case SWVectorOp.Divide: case SWVectorOp.Cross:
			case SWVectorOp.Longer: case SWVectorOp.Shorter: In( "B", "Second vector, initially zero." ); break;
			case SWVectorOp.Rotate: In( "B", "Angle in degrees." ); break;
			case SWVectorOp.Scale: case SWVectorOp.DivideBy: In( "B", "Numeric factor. Division by zero returns zero." ); break;
			case SWVectorOp.Clamp: case SWVectorOp.ClampVectors: In( "Min, Max", op == SWVectorOp.Clamp ? "Two numbers, in either order." : "Two vectors giving opposite corners." ); break;
		}
		if ( latch ) In( "Clk", "Raise above zero to capture." );
		if ( latch || op == SWVectorOp.Integral ) In( "Clear", "Pulse to clear stored values." );
		if ( op == SWVectorOp.Demultiplexer ) Out( Lines, "Selected output receives In. The rest are zero vectors." );
		else if ( op == SWVectorOp.ToStringValue ) Out( "String", "Text in square brackets." );
		else if ( op == SWVectorOp.ToAngles || op == SWVectorOp.AnglesRadians )
		{
			Out( "Yaw, Pitch", op == SWVectorOp.ToAngles ? "Direction in degrees." : "Direction in radians." );
			Out( "Angle", "Combined pitch, yaw and roll in the chosen units." );
		}
		else
		{
			Out( "X, Y, Z", "Individual numeric components." );
			Out( "Magnitude", "Length of the result." );
			Out( "Vector", "Combined vector result." );
		}
		Tip( "Changing operation", "Keep matching wires. Rewire removed pins and any pin that changes type, including numeric and vector bounds." );
	}

	void TextOperation( SWTextOp op )
	{
		string[] descriptions = {
			"Send the configured Literal.", "Pass A through unchanged.", "Join connected messages in letter order.",
			"Capitalize A.", "Convert A to lowercase.", "Strip whitespace from both ends of A.", "Reverse the characters in A.",
			"Pick one character.", "Keep an inclusive range of characters.", "Replace all matches of a Lua pattern.",
			"Repeat whole copies of a message.", "Choose one of eight messages.", "Format a number as text.", "Convert a character code to text.",
			"Check for identical text.", "Check for different text.", "Count characters, including spaces.", "Find the first literal match.",
			"Read a number from text.", "Read the code of the first character." };
		string[] examples = {
			"Set Literal to Wire to display Wire.", "Feed Wire to A to display Wire.", "Feed Wire to A and 42 to B to display Wire42.",
			"Feed Wire to A to display WIRE.", "Feed Wire to A to display wire.", "Put spaces around Wire on A to display Wire.",
			"Feed Wire to A to display eriW.", "Set A to Wire and Index to 2 to display i.", "Set A to Wire, Start to 2 and End to 3 to display ir.",
			"Supply Wire, i and o in input order to display Wore.", "Set A to Wire and Num to 2 to display WireWire.",
			"Set Choice to 2 and send the text 42 to B to display 42.", "Set A to 42 to display the text 42.", "Set A to 65 to display A.",
			"Compare Wire with 42 for 0.", "Compare Wire with 42 for 1.", "Feed Wire to A for 4.", "Set A to Wire, B to i and StartIndex to 2 for 2.",
			"Send the text 42 to A for 42.", "Feed Wire to A for 87." };
		bool numeric = (int)op >= 14;
		Start( op + " · " + descriptions[(int)op], examples[(int)op] + (numeric ? " Read Out on a Screen." : " Connect String to Source on a Text Screen.") );
		switch ( op )
		{
			case SWTextOp.Literal: Tip( "Literal", "The initial message is Wire." ); break;
			case SWTextOp.Select:
				In( "Choice", "Choose 1 for A through 8 for H. Zero selects A." );
				In( Lines, "Fixed text positions. Empty choices give empty text." ); break;
			case SWTextOp.Concat: In( Lines, "Text fragments, including any spaces. Empty positions contribute nothing." ); break;
			case SWTextOp.Replace:
				In( "String", "Text to search." );
				In( "ToBeReplaced", "Lua pattern, up to 128 characters. Use %d for a digit." );
				In( "Replacer", "Replacement text. Use %1 for the first capture. Unwired uses Literal." ); break;
			case SWTextOp.FromNumber: In( "A", "Number, initially zero." ); break;
			case SWTextOp.FromCode: In( "A", "Character code from 0 to 255. Invalid values give code zero." ); break;
			default:
				In( "A", "Text to process. Unwired uses Literal, initially Wire." );
				if ( op == SWTextOp.Equal || op == SWTextOp.NotEqual || op == SWTextOp.Find ) In( "B", "Case-sensitive text to compare or find. Defaults to empty." );
				if ( op == SWTextOp.Index ) In( "Index", "1 is first and −1 is last. Zero or out of range gives empty text." );
				if ( op == SWTextOp.Substring ) In( "Start, End", "First and last positions. Use 1 and −1 for the whole message. End 0 gives empty text." );
				if ( op == SWTextOp.Find ) In( "StartIndex", "Search from this position. Zero starts at the beginning and −1 at the last character." );
				if ( op == SWTextOp.Repeat ) In( "Num", "Number of copies. Zero or less gives empty text." );
				break;
		}
		if ( numeric ) Out( "Out", op == SWTextOp.Find ? "One-based position or 0 if absent." : op == SWTextOp.Equal || op == SWTextOp.NotEqual ? "1 for true and 0 for false." : "Number, or 0 for empty or invalid text." );
		else Out( "String", "Text result, limited to 256 characters." );
		Tip( "Changing operation", "Matching names and types keep their wires. Changing result type disconnects all receivers. Rewire removed pins when switching back." );
	}

	void AngleOperation( SWAngleOp op )
	{
		string[] examples = {
			"Yaw 10 on A and 20 on H gives 30.", "Yaw 30 on A and 10 on B gives 20.",
			"Yaw 30 on A gives −30.", "Yaw 3 on A and 2 on B gives 6.", "Yaw 30 on A with B 2 gives 60.",
			"Yaw 30 on A and 2 on B gives 15.", "Set Yaw to 90. Connect Angle to a Decompose gate and read 90 on Yaw.",
			"Feed (10,20,30) to A and read 10 on Pitch, 20 on Yaw and 30 on Roll.",
			"Feed (0,90,0) to A. Forward points along +Y, Up along +Z and Right along +X.",
			"Yaw 350 on A gives −10.", "Yaw 2.7 on A gives 3.", "Yaw 10 on A gives 10.",
			"Keep A still for two updates to get zero.", "With Choice 1 and yaw 30 on A, read yaw 30.",
			"Connect the same angle to A and B for 1 on Out.", "Connect the same angle to A and B for 0 on Out.",
			"A (1,2,3) gives (2,3,1).", "A (1,2,3) gives (3,1,2).",
			"With Min 0 and Max 10, yaw 20 on A gives 10.", "With Min (0,0,0) and Max (1,2,3), A (5,5,5) gives (1,2,3).",
			"Send (1,2,3) to A to display [1,2,3]." };
		Summary = op + " · " + Summary;
		Tip( "Try it", examples[(int)op] );
		if ( op == SWAngleOp.Select ) In( "Choice", "Fixed position, 1 to 8. Zero selects A." );
		if ( op == SWAngleOp.Select || op == SWAngleOp.Add ) In( Lines, "Angles in degrees. Missing angles are zero." );
		else if ( op == SWAngleOp.Compose ) In( "Pitch, Yaw, Roll", "Three numbers in degrees, initially zero." );
		else In( "A", "Rotation in degrees from a Compose gate." );
		if ( op == SWAngleOp.Subtract || op == SWAngleOp.Multiply || op == SWAngleOp.Divide || op == SWAngleOp.Equal || op == SWAngleOp.NotEqual ) In( "B", "Second angle." );
		if ( op == SWAngleOp.Scale ) In( "B", "Numeric factor, initially zero." );
		if ( op == SWAngleOp.ClampAngles || op == SWAngleOp.ClampNumbers ) In( "Min, Max", op == SWAngleOp.ClampAngles ? "Two angle limits." : "Two numeric limits." );
		switch ( op )
		{
			case SWAngleOp.Directions: Out( "Forward, Up, Right", "Unit vectors along the rotated axes." ); break;
			case SWAngleOp.Decompose: Out( "Pitch, Yaw, Roll", "Separate degree readings." ); break;
			case SWAngleOp.Equal: case SWAngleOp.NotEqual: Out( "Out", "1 for true and 0 for false." ); break;
			case SWAngleOp.ToStringValue: Out( "String", "Text in pitch, yaw, roll order." ); break;
			default: Out( "Angle", op == SWAngleOp.Delta ? "Change in degrees per second." : "Combined rotation in degrees." ); break;
		}
		Tip( "Changing operation", "Keep matching ports. Rewire removed pins or changed types. Compose and Decompose swap directions and share no wires." );
	}

	void EntityOperation( SWEntityOp op )
	{
		string[] examples = {
			"Move it up 10 units. Vector rises by 10.", "Turn it 90° in yaw. Read the change on Angle.",
			"Hold it still to get a zero Vector.", "Move it forward to get a positive first component on Vector.",
			"Stop rotating it to get a zero Vector.", "At zero rotation Forward is (1,0,0).",
			"Select a body with mass 10 to read 10 on Out.", "Lift the body 10 units. Vector rises by 10.",
			"Feed its world position to Point to get a zero Vector.", "Set Point to zero to get its world position.",
			"Set Point directly ahead to read 0 on Out.", "Set Point directly above it to read 90 on Out.",
			"Connect Name to a Text Screen to read the prop name.", "Remove the prop to see Out change from 1 to 0.",
			"A prop gives 0 on Out. A player gives 1.", "Connect the same marker to B to read 1 on Out.",
			"Connect the same marker to B to read 0 on Out.", "Set Choice to 1 to pass A to Entity.",
			"Freeze and release the prop to switch Out between 1 and 0.", "Double its size to see (2,2,2) on Vector." };
		Summary = op + " · " + Summary;
		Tip( "Try it", "Connect an Entity Marker on a prop to A. " + examples[(int)op] );
		if ( op == SWEntityOp.Select )
		{
			In( "Choice", "Whole position 1 to 8. Invalid positions, including zero, give no entity." );
			In( Lines, "Fixed entity positions." );
		}
		else
		{
			In( "A", "Entity to inspect." );
			if ( op == SWEntityOp.Equal || op == SWEntityOp.NotEqual ) In( "B", "Second entity. Two empty inputs match." );
			if ( (int)op >= 8 && (int)op <= 11 ) In( "Point", op == SWEntityOp.LocalToWorld ? "Local vector offset." : "World position vector." );
		}
		switch ( op )
		{
			case SWEntityOp.Select: Out( "Entity", "Selected object, empty if missing." ); break;
			case SWEntityOp.Angles: Out( "Angle", "Pitch, yaw and roll in degrees. Zero without a target." ); break;
			case SWEntityOp.Name: Out( "Name", "Player or object name as text. Empty without a target." ); break;
			case SWEntityOp.Directions: Out( "Forward, Right, Up", "World direction vectors. Zero without a target." ); break;
			case SWEntityOp.Mass: Out( "Out", "Mass or 0 without a physics body." ); break;
			case SWEntityOp.Bearing: case SWEntityOp.Elevation: Out( "Out", "Degrees or 0 without a target." ); break;
			case SWEntityOp.IsFrozen: case SWEntityOp.IsValidEntity: case SWEntityOp.IsPlayer: case SWEntityOp.Equal: case SWEntityOp.NotEqual:
				Out( "Out", "1 for true and 0 for false." ); break;
			default: Out( "Vector", op == SWEntityOp.AngularVelocity ? "Degrees per second around each axis. Zero without a body." : "Three components, all zero without a target." ); break;
		}
		Tip( "Changing operation", "A stays connected. Rewire removed inputs and receivers of removed results." );
	}

	void Gates( string id, int index )
	{
		switch ( id )
		{
			case "SWPlaceGate":
				Gate( (SWBinaryOp)index );
				break;
			case "SWPlaceMulti":
				Multi( (SWFold)index );
				break;
			case "SWPlaceFunction":
				switch ( (SWUnaryOp)index )
				{
					case SWUnaryOp.Not: Summary = "Reverse a switch signal. Positive becomes 0, and zero or negative becomes 1."; break;
					case SWUnaryOp.Negate: Summary = "Reverse the sign. Try 4 for −4."; break;
					case SWUnaryOp.Abs: Summary = "Remove the sign. Both 4 and −4 give 4."; break;
					case SWUnaryOp.Sign: Summary = "Reduce A to its direction. Negative gives −1, positive gives 1 and zero stays 0."; break;
					case SWUnaryOp.Sqrt: Summary = "Take the square root of the absolute value. Both 9 and −9 give 3."; break;
					case SWUnaryOp.Inverse: Summary = "Divide 1 by A. For example, turn 2 cycles per second into a period of 0.5 seconds."; break;
					case SWUnaryOp.Identity: Summary = "Pass the number straight through unchanged."; break;
					case SWUnaryOp.Floor: Summary = "Round down to the next whole number. For example, −1.2 gives −2."; break;
					case SWUnaryOp.Ceiling: Summary = "Round up to the next whole number. For example, 1.2 gives 2."; break;
					case SWUnaryOp.Log: Summary = "Find the natural logarithm of a positive number. Log of 1 is 0."; break;
					case SWUnaryOp.Log10: Summary = "Find the base-10 logarithm. A value of 100 gives 2."; break;
					case SWUnaryOp.Exp: Summary = "Raise the constant e to the power A. This reverses the natural logarithm."; break;
					case SWUnaryOp.BitNot: Summary = "Flip the bits of a whole number. Zero becomes −1."; break;
					case SWUnaryOp.Pi: Summary = "Supply the constant π, about 3.14159. No input is needed."; break;
					case SWUnaryOp.ToDegrees: Summary = "Convert radians to degrees. π radians gives 180°."; break;
					case SWUnaryOp.ToRadians: Summary = "Convert degrees to radians. 180° gives π."; break;
					case SWUnaryOp.Sin: case SWUnaryOp.SinDegrees: Summary = "Find the vertical component of a unit circle at the input angle."; break;
					case SWUnaryOp.Cos: case SWUnaryOp.CosDegrees: Summary = "Find the horizontal component of a unit circle at the input angle."; break;
					case SWUnaryOp.Tan: case SWUnaryOp.TanDegrees: Summary = "Turn an angle into a slope, measured as rise divided by run."; break;
					case SWUnaryOp.Asin: case SWUnaryOp.AsinDegrees: Summary = "Find the angle whose sine is A. Keep A between −1 and 1."; break;
					case SWUnaryOp.Acos: case SWUnaryOp.AcosDegrees: Summary = "Find the angle whose cosine is A. Keep A between −1 and 1."; break;
					case SWUnaryOp.Atan: case SWUnaryOp.AtanDegrees: Summary = "Turn a slope into an angle using inverse tangent."; break;
				}
				var unary = (SWUnaryOp)index;
				string[] samples = { "4|4", "4|-4", "2|0.5", "-9|3", "1|0", "100|2", "-4|4", "-4|-1", "-1.2|-2", "1.2|2", "0|1", "", "3|0",
					"0|0", "0|1", "0|0", "1|1.5708", "1|0", "1|0.7854", "90|1", "60|0.5", "45|1", "1|90", "0|90", "1|45", "π|180", "180|π", "0|-1" };
				bool pi = unary == SWUnaryOp.Pi;
				Summary = (pi ? "PI" : unary.ToString()) + " · " + Summary;
				if ( pi ) Tip( "Try it", "Connect Out to a Screen to read π (about 3.14159). Leave the input side empty." );
				else
				{
					var pair = samples[index].Split( '|' );
					Tip( "Try it", $"Connect a Constant Value of {pair[0]} to A. Read {pair[1]} on Out." );
					In( "A", index >= 13 && index <= 15 || index == 25 ? "Angle in radians." : index >= 19 && index <= 21 || index == 26 ? "Angle in degrees." : "Number to transform, initially 0." );
				}
				Out( "Out", index >= 16 && index <= 18 || index == 26 ? "Angle in radians." : index >= 22 && index <= 24 || index == 25 ? "Angle in degrees." : "Numeric result." );
				Tip( "Changing operation", "Out stays connected. Choosing PI removes A. Rewire it when returning to another operation." );
				break;
			case "SWPlaceRange":
				Start( (SWRangeOp)index == SWRangeOp.Clamp ? "Keep a number inside a safe range." : (SWRangeOp)index == SWRangeOp.Inclusive ? "Check if a number is inside the range, including the endpoints." : "Check if a number is strictly between the endpoints.",
					"Set Min to 2 and Max to 5. Try Value at 1, 2 and 3 to see how the lower limit works." );
				In( "Value", "Number to limit or test." );
				In( "Min, Max", "The two bounds. Either order works." );
				Out( "Out", (SWRangeOp)index == SWRangeOp.Clamp ? "Value or the nearest bound if outside." : "1 for a match, otherwise 0." );
				break;
			case "SWPlaceIf":
				Start( "Choose between two numbers with a switch.", "Set IfTrue to 100 and IfFalse to 20 using Value chips. Connect Condition to a Button to change between them." );
				In( "Condition", "Positive selects IfTrue. Zero or negative selects IfFalse." );
				In( "IfTrue, IfFalse", "The two numbers to choose from." );
				Out( "Out", "The currently selected number." );
				break;
			case "SWPlaceRouter":
				Start( "Send one number to a chosen output.", "Set Data to 1 and switch Path between 1 and 2 to light two Indicators in turn." );
				In( "Data", "Number to send." );
				In( "Path", "Use 1 for A through 8 for H. Choose 0 to switch all outputs off." );
				Out( Lines, "The selected letter carries Data. All others give 0." );
				break;
			case "SWPlaceUnits":
				Start( "Convert a length, speed or mass between units.", "Choose meters and centimeters, then send 2 to Value. Out gives 200. Keep both units in the same family." );
				In( "Value", "Amount in the starting unit." );
				In( "FromUnit, ToUnit", "Text wires override the starting and destination units from the pickers." );
				Out( "Out", "Converted amount, or 0 for incompatible units." );
				break;
			case "SWPlaceVector":
				Start( "Combine three numbers into a position, direction or color.", "Set InX to 3 and InY to 4. With zero offset and no Z input, Magnitude reads 5." );
				In( "InX, InY, InZ", "Three numbers added to the matching components of Offset." );
				Out( "Vector, X, Y, Z", "The combined vector and its individual components after adding Offset." );
				Out( "Magnitude", "Length of the resulting vector." );
				break;
			case "SWPlaceVectorGate":
				switch ( (SWVectorOp)index )
				{
					case SWVectorOp.Identity: Summary = "Pass A through unchanged. Use the individual X, Y and Z outputs to split it into numbers."; break;
					case SWVectorOp.Add: Summary = "Add the vectors on A through H. Use one for a position and another for an offset."; break;
					case SWVectorOp.Subtract: Summary = "Subtract B from A. Put a target position on A and your GPS position on B. Vector points to the target and Magnitude gives its distance."; break;
					case SWVectorOp.Negate: Summary = "Reverse A. For example, a force pointing up becomes an equally strong force pointing down."; break;
					case SWVectorOp.Multiply: Summary = "Multiply matching parts of A and B. Use (1, 1, 0) on B to flatten a position to the ground plane."; break;
					case SWVectorOp.Divide: Summary = "Divide each part of A by the matching part of B. A zero divisor gives 0 on that axis."; break;
					case SWVectorOp.Scale: Summary = "Multiply A by B. Set B to 2 to double its length or −1 to reverse it."; break;
					case SWVectorOp.DivideBy: Summary = "Divide all three parts of A by B. Try 2 to halve a velocity."; break;
					case SWVectorOp.Normalize: Summary = "Keep the direction of A and give it a length of 1. This lets you set the speed separately."; break;
					case SWVectorOp.Cross: Summary = "Find a vector perpendicular to A and B. Swap the inputs to reverse it. Parallel inputs give zero."; break;
					case SWVectorOp.Absolute: Summary = "Remove the minus signs from X, Y and Z."; break;
					case SWVectorOp.Round: Summary = "Round each part of A to the nearest whole number."; break;
					case SWVectorOp.Longer: Summary = "Pass through the longer of A and B. A tie picks B."; break;
					case SWVectorOp.Shorter: Summary = "Pass through the shorter of A and B. A tie picks B."; break;
					case SWVectorOp.LeftShift: Summary = "Move each part one place left. An input of (1, 2, 3) becomes (2, 3, 1)."; break;
					case SWVectorOp.RightShift: Summary = "Move each part one place right. An input of (1, 2, 3) becomes (3, 1, 2)."; break;
					case SWVectorOp.Clamp: Summary = "Keep every part of A between Min and Max. Try 0 and 255 to limit color values."; break;
					case SWVectorOp.Select: Summary = "Switch between A and B. A positive Scalar picks A. Zero or less picks B."; break;
					case SWVectorOp.Derivative: Summary = "Measure how quickly A changes per second. Feed in a moving GPS position to estimate velocity."; break;
					case SWVectorOp.Integral: Summary = "Add up A over time. A velocity becomes a distance traveled along each axis. Pulse Clear to start over."; break;
					case SWVectorOp.Latch: Summary = "Remember In when Clk rises above 0. Lower Clk before taking the next reading."; break;
					case SWVectorOp.Transparent: Summary = "Follow In while Clk is positive. Drop Clk to 0 to freeze the last reading."; break;
					case SWVectorOp.NormalizeAngles: Summary = "Wrap each angle in A to within half a turn of zero. For example, 350° becomes −10°."; break;
					case SWVectorOp.Forward: Summary = "Read A as pitch, yaw and roll in degrees. Get a unit vector pointing forward."; break;
					case SWVectorOp.Right: Summary = "Read A as pitch, yaw and roll in degrees. Get a unit vector pointing right."; break;
					case SWVectorOp.Up: Summary = "Read A as pitch, yaw and roll in degrees. Get a unit vector pointing up."; break;
					case SWVectorOp.Rotate: Summary = "Turn vector A by the pitch, yaw and roll on B. Try (0, 90, 0) to turn it a quarter turn around the vertical axis."; break;
					case SWVectorOp.ToAngles: Summary = "Find the pitch, yaw and roll in degrees for looking along A. A zero vector gives zero angles."; break;
					case SWVectorOp.RandomUnit: Summary = "Generate a new direction of length 1 on each update. All three components are nonnegative."; break;
					case SWVectorOp.Multiplexer: Summary = "Use Sel to pick a connected vector in letter order. Skip empty positions."; break;
					case SWVectorOp.Demultiplexer: Summary = "Route In to one of eight outputs. Set Sel to 3 to send it to C. All other letters give zero."; break;
					case SWVectorOp.SelectEight: Summary = "Pick one vector from A through H using Choice. Values below 1 choose A and above 8 choose H."; break;
					case SWVectorOp.ClampVectors: Summary = "Keep each part of A between the matching parts of Min and Max. Use opposite corners to keep a position inside a box."; break;
					case SWVectorOp.AnglesRadians: Summary = "Find the rotation for looking along A. The three numbers are in radians. A quarter turn is about 1.57."; break;
					case SWVectorOp.ToStringValue: Summary = "Send the three parts of A as a line of text. Connect String to a Text Screen."; break;
				}
				VectorOperation( (SWVectorOp)index );
				break;
			case "SWPlaceMeasure":
				switch ( (SWMeasureOp)index )
				{
					case SWMeasureOp.Length: Summary = "Measure the length of A. A velocity gives speed. A vector of (3, 4, 0) gives 5."; break;
					case SWMeasureOp.Dot: Summary = "Multiply matching parts of A and B and add the three products. For unit vectors, 1 means aligned, 0 perpendicular and −1 opposite."; break;
					case SWMeasureOp.Distance: Summary = "Measure the straight-line distance between two positions, such as a pair of GPS sensors."; break;
					case SWMeasureOp.Degrees: Summary = "Measure the angle between two directions in degrees. Perpendicular vectors give 90."; break;
					case SWMeasureOp.Radians: Summary = "Measure the angle between two directions in radians. Opposite vectors give π."; break;
					case SWMeasureOp.Equal: Summary = "Send 1 if all three components match exactly. Equal length alone is insufficient."; break;
					case SWMeasureOp.NotEqual: Summary = "Send 1 if at least one component differs."; break;
					case SWMeasureOp.Greater: Summary = "Send 1 if A is longer than B."; break;
					case SWMeasureOp.Less: Summary = "Send 1 if A is shorter than B."; break;
					case SWMeasureOp.GreaterOrEqual: Summary = "Send 1 if A is at least as long as B."; break;
					case SWMeasureOp.LessOrEqual: Summary = "Send 1 if A is no longer than B."; break;
				}
				Summary = ((SWMeasureOp)index).ToString() + " · " + Summary;
				string measured = new string[] { "5","0","about 7.071","90°","about 1.571 radians","0","1","0","0","1","1" }[index];
				Tip( "Try it", "Connect a Vector set to (3, 4, 0) to A" + (index == 0 ? "" : " and (0, 0, 5) to B") + ". Read " + measured + " on Out." );
				In( "A", "First vector, initially zero." );
				if ( index != 0 ) In( "B", "Second vector, initially zero." );
				Out( "Out", index >= 5 ? "1 for true and 0 for false." : index == 3 || index == 4 ? "Angle in the selected units. A zero direction gives 0." : "Numeric measurement." );
				Tip( "Changing operation", "A and Out stay connected. Length removes B. Rewire B when returning to a two-vector operation." );
				break;
			case "SWPlaceText":
				TextOperation( (SWTextOp)index );
				break;
			case "SWPlaceAngleGate":
				switch ( (SWAngleOp)index )
				{
					case SWAngleOp.Add: Summary = "Add the pitch, yaw and roll values from A through H, one axis at a time."; break;
					case SWAngleOp.Subtract: Summary = "Subtract the pitch, yaw and roll of B from A. The differences can span more than one turn."; break;
					case SWAngleOp.Negate: Summary = "Reverse the sign of each angle on A."; break;
					case SWAngleOp.Multiply: Summary = "Multiply each angle on A by the matching angle on B."; break;
					case SWAngleOp.Scale: Summary = "Multiply all three angles on A by B. Set B to 0.5 for half the turn."; break;
					case SWAngleOp.Divide: Summary = "Divide each angle on A by the matching angle on B. A zero divisor gives 0 on that axis."; break;
					case SWAngleOp.Compose: Summary = "Build one rotation from three numbers. Read the combined result on Angle."; break;
					case SWAngleOp.Decompose: Summary = "Split A into Pitch, Yaw and Roll in degrees."; break;
					case SWAngleOp.Directions: Summary = "Find the forward, right and up directions for the rotation on A. Each has a length of 1."; break;
					case SWAngleOp.Normalize: Summary = "Wrap each angle in A to within half a turn of zero. For example, 350° becomes −10°."; break;
					case SWAngleOp.Round: Summary = "Round each angle in A to the nearest degree."; break;
					case SWAngleOp.Identity: Summary = "Pass rotation A straight through to Angle."; break;
					case SWAngleOp.Delta: Summary = "Measure the change in each angle per second. Crossing from 179° to −179° produces a jump."; break;
					case SWAngleOp.Select: Summary = "Choose one of eight rotations with Choice. A is 1 and H is 8."; break;
					case SWAngleOp.Equal: Summary = "Send 1 on Out when the three angle values on A and B match."; break;
					case SWAngleOp.NotEqual: Summary = "Send 1 on Out when any angle differs between A and B."; break;
					case SWAngleOp.ShiftLeft: Summary = "Move yaw into pitch, roll into yaw and pitch into roll."; break;
					case SWAngleOp.ShiftRight: Summary = "Move roll into pitch, pitch into yaw and yaw into roll."; break;
					case SWAngleOp.ClampNumbers: Summary = "Keep all three angles of A between Min and Max."; break;
					case SWAngleOp.ClampAngles: Summary = "Give each axis its own limits. Set Min and Max to the lower and upper angles for A."; break;
					case SWAngleOp.ToStringValue: Summary = "Show pitch, yaw and roll together on a Text Screen connected to String."; break;
				}
				AngleOperation( (SWAngleOp)index );
				break;
			case "SWPlaceEntityGate":
				switch ( (SWEntityOp)index )
				{
					case SWEntityOp.Position: Summary = "Send the world position of A to Vector. Move the object to track it."; break;
					case SWEntityOp.Angles: Summary = "Read the rotation of A in degrees. Connect Angle to a Decompose gate to see pitch, yaw and roll."; break;
					case SWEntityOp.Velocity: Summary = "Send the speed and direction of A through Vector in world coordinates. A stationary prop gives zero."; break;
					case SWEntityOp.LocalVelocity: Summary = "Measure motion along the object’s own axes. The first component of Vector measures forward speed."; break;
					case SWEntityOp.AngularVelocity: Summary = "Read how quickly the body is spinning around the world axes. Use the Vector output."; break;
					case SWEntityOp.Directions: Summary = "Read the object’s Forward, Right and Up directions in world coordinates."; break;
					case SWEntityOp.Mass: Summary = "Send the mass of the physics body on A to Out. An object without a body gives 0."; break;
					case SWEntityOp.MassCenter: Summary = "Find the center of mass in world coordinates. Connect Vector to a Holo Emitter to mark it."; break;
					case SWEntityOp.WorldToLocal: Summary = "Convert the world position on Point to a position relative to A. A point at the object’s origin gives zero."; break;
					case SWEntityOp.LocalToWorld: Summary = "Convert an offset from A to world coordinates. A Point of (100, 0, 0) follows a spot in front of the object."; break;
					case SWEntityOp.Bearing: Summary = "Find the horizontal angle from A to the world position on Point. Out is in degrees, with 0 straight ahead."; break;
					case SWEntityOp.Elevation: Summary = "Find the vertical angle from A to the world position on Point. Positive degrees mean above the object’s horizon."; break;
					case SWEntityOp.Name: Summary = "Send the object’s name to a Text Screen through Name."; break;
					case SWEntityOp.IsFrozen: Summary = "Read 1 when the physics body on A is frozen. A missing body gives 0."; break;
					case SWEntityOp.Scale: Summary = "Read the world scale of A along all three axes."; break;
					case SWEntityOp.IsValidEntity: Summary = "Out gives 1 while A points to an object that still exists. Remove the object to see it fall to 0."; break;
					case SWEntityOp.IsPlayer: Summary = "Send 1 on Out when A belongs to a player. Use a Button with its entity output enabled."; break;
					case SWEntityOp.Equal: Summary = "Check whether A and B refer to the same object. Two empty inputs also match."; break;
					case SWEntityOp.NotEqual: Summary = "Send 1 if A and B refer to different objects, or if only one points to an object."; break;
					case SWEntityOp.Select: Summary = "Send one of eight objects to Entity. Set Choice to 1 for A through 8 for H."; break;
				}
				EntityOperation( (SWEntityOp)index );
				break;
			case "SWPlaceCalendar":
				switch ( (SWCalendarOp)index )
				{
					case SWCalendarOp.ServerTime:
						Start( "Server Time samples elapsed game seconds.", "Set Clk to 1 to see Out advance. Set it to 0 to freeze the reading." );
						In( "Clk", "Any nonzero number samples each step. Zero holds the last reading, initially 0." );
						Out( "Out", "Sampled game time in seconds." );
						break;
					case SWCalendarOp.OsTime:
						Start( "OS Time reads the host’s local clock.", "Wire Out to a Screen. At noon it reads 43200." );
						Out( "Out", "Whole seconds since midnight." );
						break;
					case SWCalendarOp.OsDate:
						Start( "OS Date encodes the host’s local date.", "Connect Out to Date on a decoder. January 1 gives Day 1." );
						Out( "Out", "Year × 366 plus day of year, starting at 1." );
						break;
					case SWCalendarOp.TimeDateDecoder:
						Start( "Time/Date Decoder splits encoded numbers into clock and date readings.", "Set Time to 3723 and Date to 741738. Read 1 hour, 2 minutes and 3 seconds, year 2026 and day 222." );
						In( "Time", "Seconds since midnight from OS Time, initially zero." );
						In( "Date", "Encoded number from OS Date, initially zero." );
						Out( "Hours", "Whole hours, without wrapping at 24." );
						Out( "Minutes, Seconds", "Whole minutes and seconds within the hour and minute." );
						Out( "Year, Day", "Whole groups of 366 and the remainder. Day 366 rolls into the next year as day 0." );
						break;
				}
				Tip( "Changing operation", "The three time sources share Out. Leaving Server Time drops Clk. Switching to or from the decoder requires rewiring both sides." );
				break;
			case "SWPlaceQuadratic":
				Start( "Solve A × x² + B × x + C = 0 for real values of x.", "Try A = 1, B = −5 and C = 6. The answers are 3 and 2." );
				In( "A, B, C", "Squared term, linear term and constant. A must be nonzero." );
				Out( "Out", "1 when the equation has real roots." );
				Out( "Pos, Neg", "Roots using plus and minus in the formula. Both read 0 for an invalid equation." );
				break;
			case "SWPlaceGridRam":
				Start( "Store numbers on a 64 × 64 grid.", "Choose the same read and write coordinates, set Data and pulse Clk. Change the read coordinates to look at another cell." );
				In( "AddrReadX, AddrReadY", "Column and row to read, both from 0 to 63." );
				In( "AddrWriteX, AddrWriteY", "Column and row to change, both from 0 to 63." );
				In( "Data, Clk", "Write Data to the chosen cell while Clk is positive." );
				In( "Reset", "Clear the grid and block writes while high." );
				Out( "Out", "Value at the read position. Outside the grid gives 0." );
				break;
			case "SWPlaceWriteOnly":
				Start( "Send numbers to four cells with no way to read them back.", "Choose address 0 and pulse Clk with a number on Data. This gate intentionally has no readout. Use RAM if you need to retrieve the number." );
				In( "AddrWrite", "Destination cell from 0 to 3." );
				In( "Data, Clk", "Store Data while Clk is positive." );
				Out( "Out", "Always 0, even after a write." );
				break;
		}
	}

	void Tools( string id, Component subject )
	{
		switch ( id )
		{
			case "SWWiringTool":
				Start( "Connect a device that needs a signal to the one that supplies it.", "Aim at an Indicator. Select input A and left-click. Aim at a Button, choose Pressed and left-click. A single compatible output connects automatically." );
				Tip( "Choosing ports", "Right-click or scroll to cycle through ports. Hold Shift to choose multiple inputs. A pulse means sending 1 and then 0. Keep a wire high by leaving it positive." );
				Tip( "Routing and removal", "While routing, right-click a surface to bend the wire and middle-click to undo the last bend. Reload cancels. With no pending wire, Reload disconnects the selected input and Alt + Reload disconnects all inputs." );
				break;
			case "SWDebugger":
				Start( "See what each wire carries without changing the circuit.", "Aim at a device to see inputs and outputs. Left-click to pin its readings while you move around. Pin a Trigger to keep its zone visible." );
				Tip( "Clean up", "Right-click a device to unpin it. Reload clears all watches. With Quick Switch enabled, Shift + F swaps between debugging and wiring." );
				break;
			case "SWPointer":
				Start( "Send the point under your crosshair to a Pointer Receiver.", "Match the channel on your receivers and hold primary fire over a surface. Connect a Holo Emitter’s Pos to the receiver’s Pos to mark the spot." );
				Tip( "One receiver", "Right-click a receiver for a direct link. Reload unlinks it. Change channel to resume broadcasts." );
				break;
			case "SWWirelinkTool":
				Start( "Give Expression 2 access to a device through one extra output.", "Click a device to add Wirelink. Connect an E2 Wirelink input to it. Use Inputs() and Outputs() on that connection to list the ports by name." );
				Tip( "Reading and writing", "ReadOutput reads a named numeric output. WriteInput controls a free numeric input when you have permission. For devices with Memory, connect to that output directly to use numbered cells." );
				Tip( "Write access", WriteAccess );
				Tip( "Remove the link", "Click again to remove the added port and its wires. An E2 chip’s own Wirelink is permanent." );
				break;
			case "SWPlaceExpression2":
				Start( "Program a chip and give it the inputs and outputs your build needs.", "Right-click to open the editor. Declare the ports your program needs, then close the editor and left-click to place the chip. Inspect the placed chip to see its current ports." );
				Tip( "Edit a running chip", "Right-click your chip. Save keeps a local copy. Upload replaces the running program." );
				Tip( "Custom wires", "Declare an input with [Input] or an output with [Output]. The program chooses each port’s name and type. Use a Graphics input for EGP or a Wirelink input for Memory." );
				In( "Restart", "Pulse to start the program again." );
				In( "Pause", "Hold positive to suspend execution. Lower to resume." );
				Out( "Fault", "1 when the program has a problem. Open the editor to see the error." );
				Out( "Wirelink", "Permanent connection for another E2 chip. Use it for named ports or shared memory." );
				Cell( "0–255  ·  Chip memory", "Connect a Wirelink input on another chip you own to this chip’s Wirelink. Keep them within 8,192 units to exchange numbers in these 256 cells. Reloading the program clears them." );
				Cell( "Send text", "WriteString stores one character per cell and adds a zero at the end. Reserve space for that zero before putting another value after a message." );
				if ( subject is SW2Chip chip )
				{
					foreach ( var pin in chip.Pins().Inputs )
						if ( pin.Name != "Restart" && pin.Name != "Pause" )
							In( pin.Name, "The running program receives " + TypeName( pin.Kind ) + " here." );
					foreach ( var pin in chip.Pins().Outputs )
						if ( pin.Name != "Wirelink" && pin.Name != "Fault" )
							Out( pin.Name, "The running program sends " + TypeName( pin.Kind ) + " here." );
				}
				else
				{
					In( "A, B", "The default chip takes two numbers. Your input declarations replace these ports." );
					Out( "Out", "Default numeric output. Your program decides its value and can give it a different name." );
				}
				break;
		}
	}

	string TypeName( SWLink kind )
	{
		switch ( kind )
		{
			case SWLink.Wire: return "a Wirelink";
			case SWLink.Text: return "text";
			case SWLink.Entity: return "an entity";
			case SWLink.Graphics: return "a graphics canvas";
			case SWLink.Array: return "an array";
			case SWLink.Trace: return "a trace result";
			case SWLink.Vector4: return "a four-component vector";
			case SWLink.Complex: return "a complex number";
			default: return "a " + kind.ToString().ToLower();
		}
	}

	public static SWGuide Build( string id, Component subject )
	{
		var guide = new SWGuide();
		guide.Tools( id, subject );
		guide.Displays( id );
		if ( id=="SWPlaceLcd" || id=="SWPlaceScope" )
		{
			var lcd=subject as SWLcdPanel;
			var tool=subject as SWPlacement;
			var body=lcd!=null ? lcd.Body : SWScreenFit.Body(tool!=null ? tool.ModelId : SWScreenFit.Monitor);
			bool enabled=lcd!=null ? lcd.Interactive : tool is SWPlaceLcd character ? character.Interactive : !(tool is SWPlaceScope scope) || scope.Interactive;
			if ( body.Buttons+body.Knobs==0 ) guide.Tip("Controls","This housing has no controls. Choose a model under Controls to add them.");
			else guide.Tip("Controls",enabled ? "Press Use to open this panel. Only one player can adjust it at a time." : "Interaction is disabled. Control outputs stay connected. Enable Interactive to use them again.");
			if ( body.Buttons>0 ) guide.Out(guide.Series(body.Key=="keypad"?"":"Button",body.Buttons),"Hold a key for 1. Release it or close the controls for 0.");
			if ( body.Knobs>0 ) guide.Out(guide.Series("Knob",body.Knobs),"Drag a knob from −1 to +1. It stays there after you close the controls.");
		}
		if ( id=="SWPlaceMultiSegmentLcd" || subject is SWMultiSegmentLcd )
		{
			guide.Out("Knob1–Knob8","Use the panel and drag a knob from −1 to +1. It stays there when you close the controls.",guide.Series("Knob",8));
			guide.Out("Button1–Button12","Hold a button for 1. Release for 0. Available buttons depend on the housing.",guide.Series("Button",12));
			guide.Out("1–9","Use the Keypad housing and hold a numbered key for 1. Release for 0.",guide.Series("",9));
		}
		guide.Storage( id, subject );
		guide.Connections( id, subject );
		guide.Controls( id, subject );
		guide.Detection( id, subject );
		guide.Physics( id, subject );
		guide.Vehicles( id, subject );
		guide.Visuals( id, subject );
		guide.Effects( id, subject );
		int index = OperationIndex( subject );
		guide.Timing( id, index, subject );
		guide.Gates( id, index );
		if ( guide.Rows.Any( r => (r.Page == "Setup" || r.Page == "Inputs") && (r.Text.Contains( "pulse " ) || r.Text.StartsWith( "Pulse " )) ) )
			guide.Tip( "Sending a pulse", "Connect the input to a Button’s Pressed output. Press and release it once to send 1 and then 0." );
		if ( subject is SWDevice device && device.ExposeWirelink && !(device is SW2Chip || device is SWEgpCanvas) )
			guide.Out( "Wirelink", "Connect an E2 Wirelink input here. ReadOutput reads numeric outputs by name. WriteInput can drive free numeric inputs. " + WriteAccess );
		return guide;
	}

	public static int OperationIndex( Component subject )
	{
		if ( subject is SWPlaceMotor motorTool ) return (int)motorTool.DriveMode;
		if ( subject is SWMotor motor ) return (int)motor.DriveMode;
		if ( subject is SWPlaceLatch latchTool ) return (int)latchTool.Mode;
		if ( subject is SWLatch latch ) return (int)latch.Mode;
		if ( subject is SWPlaceClock preview ) return (int)preview.Wave;
		if ( subject is SWClock clock ) return (int)clock.Wave;
		if ( subject is SWPlaceTimer placement ) return (int)placement.Mode;
		if ( subject is SWTimer timer ) return (int)timer.Mode;
		if ( subject is SWPlaceRam ramTool ) return ramTool.Capacity;
		if ( subject is SWRam ram ) return ram.Capacity;
		if ( subject is SWPlacement tool ) return tool.GateIndex;
		if ( subject is SWGate gate ) return (int)gate.Operation;
		if ( subject is SWFunction function ) return (int)function.Operation;
		if ( subject is SWMulti multi ) return (int)multi.Operation;
		if ( subject is SWRange range ) return (int)range.Operation;
		if ( subject is SWVectorGate vector ) return (int)vector.Operation;
		if ( subject is SWMeasure measure ) return (int)measure.Operation;
		if ( subject is SWText text ) return (int)text.Operation;
		if ( subject is SWAngleGate rotation ) return (int)rotation.Operation;
		if ( subject is SWEntityGate entity ) return (int)entity.Operation;
		if ( subject is SWServer server ) return (int)server.Operation;
		if ( subject is SWCalendar time ) return (int)time.Operation;
		return 0;
	}
}
