SW2Value ExampleField( SW2Chip chip, string name )
{
	return chip.Machine.Fields[chip.Machine.Find(name)];
}

void ExampleSteps( SWChecks t, Scene scene, SW2Chip chip, int count, string label )
{
	for ( int i=0; i<count; i++ ) scene.GameTick(0.02);
	t.Check(chip.Problem=="",label+" runtime "+chip.Problem);
}

void CheckExpression2Examples( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var docs = new SW2Documents();
			var chip = new GameObject().AddComponent<SW2Chip>();
			var key = new GameObject().AddComponent<SWButton>();
			var lamp = new GameObject().AddComponent<SWIndicator>();
			var value = new GameObject().AddComponent<SWValue>();
			key.ExposeWirelink = lamp.ExposeWirelink = value.ExposeWirelink = true;
			t.Check(chip.Upload(docs.Template("Port Inspector")),"inspector upload");
			SWCable.Connect(key,"Wirelink",chip,"Device");
			ExampleSteps(t,scene,chip,10,"scan button");
			var index = key.Pins().Inputs.Count + key.Pins().Outputs.FindIndex(p=>p.Name=="Pressed");
			for ( int i=0; i<index; i++ ) chip.Machine.Fire("OnUse");
			key.SetState(1);
			ExampleSteps(t,scene,chip,10,"inspect live port");
			t.Check(ExampleField(chip,"Report").S.Contains("Pressed Number = 1"),"named output changes without rewiring");

			t.Check(chip.Upload(docs.Template("Reaction Lights")),"reaction upload");
			SWCable.Connect(key,"Wirelink",chip,"Key");
			SWCable.Connect(lamp,"Wirelink",chip,"Light");
			ExampleSteps(t,scene,chip,5,"reaction links");
			chip.Machine.Fire("OnUse");
			t.Check(ExampleField(chip,"Status").S=="Release then retry","cannot arm on held press");
			key.SetState(0);
			ExampleSteps(t,scene,chip,3,"release");
			chip.Machine.Fire("OnUse");
			key.SetState(1);
			ExampleSteps(t,scene,chip,3,"false start");
			t.Check(ExampleField(chip,"Status").S=="Too early!" && lamp.A==0,"early press cancels timer");
			key.SetState(0);
			ExampleSteps(t,scene,chip,3,"retry");
			chip.Machine.Fire("OnUse");
			ExampleSteps(t,scene,chip,170,"wait for green");
			t.Near(lamp.A,1,"named write on free port");
			key.SetState(1);
			ExampleSteps(t,scene,chip,4,"score");
			t.Check(ExampleField(chip,"TimeMs").N>0 && lamp.A==0,"reaction scored and lamp released");
			SWCable.Connect(value,"Out",lamp,"A");
			ExampleSteps(t,scene,chip,4,"occupied input");
			chip.Machine.Fire("OnUse");
			t.Check(ExampleField(chip,"Status").S=="Free Indicator.A" && lamp.A==1,"named write respects occupied port");

			t.Check(chip.Upload(docs.Template("Patch panel")),"patch upload");
			SWCable.Connect(value,"Wirelink",chip,"Source");
			ExampleSteps(t,scene,chip,3,"patch source");
			chip.Machine.Fire("OnUse");
			ExampleSteps(t,scene,chip,3,"self patch");
			t.Near(ExampleField(chip,"Echo").N,1,"patch live");
			chip.Machine.Fire("OnUse");
			t.Check(SWCable.At(chip,"Patch")==null,"patch removed");

			var glass = new GameObject().AddComponent<SWMultiSegmentLcd>();
			var direction = new GameObject().AddComponent<SWValue>();
			direction.Value = 1;
			t.Check(chip.Upload(docs.Template("Elevator")),"Elevator upload");
			SWCable.Connect(glass,"Memory",chip,"Screen");
			SWCable.Connect(direction,"Out",chip,"Direction");
			ExampleSteps(t,scene,chip,5,"Elevator up");
			t.Check(glass.Read(0)==102 && glass.Read(1)==1,"floor 4 up");
			direction.Value = -1;
			ExampleSteps(t,scene,chip,5,"Elevator down");
			t.Check(glass.Read(0)==102 && glass.Read(1)==2,"floor 4 down");
			foreach ( string name in new string[]{"LCD stopwatch","Battery gauge","RGB scanner"} )
			{
				t.Check(chip.Upload(docs.Template(name)),name+" upload "+chip.Problem);
				SWCable.Connect(glass,"Memory",chip,"Screen");
				if ( name=="Battery gauge" ) { direction.Value=75; SWCable.Connect(direction,"Out",chip,"Charge"); }
				ExampleSteps(t,scene,chip,5,name);
				if ( name=="Battery gauge" ) t.Check(glass.Read(0)==23,"three bars and battery case");
			}

			var scope = new GameObject().AddComponent<SWScope>();
			t.Check(chip.Upload(docs.Template("Figure eight")),"scope example upload");
			SWCable.Connect(scope,"Memory",chip,"Screen");
			ExampleSteps(t,scene,chip,12,"draw figure eight");
			t.Check(scope.Read(2)==255 && scope.Read(3)==120 && scope.Read(4)==24,"scope amber beam");
			t.Near(scope.Read(6),0.04f,"scope example interval");
			t.Check(scope.X>0 && scope.Y>0 && scope.Frame.Length>=4,"scope example samples both axes");

			var lcd = new GameObject().AddComponent<SWLcd>();
			t.Check(chip.Upload(docs.Template("Pocket ticker")),"ticker upload");
			SWCable.Connect(lcd,"Memory",chip,"Sign");
			ExampleSteps(t,scene,chip,15,"scroll LCD");
			t.Check(lcd.Lines.Contains("S&Wire") && ExampleField(chip,"Written").N==16,"LCD greeting and width");
			lcd.Columns = 56;
			lcd.Rows = 1;
			ExampleSteps(t,scene,chip,16,"resize LCD");
			t.Near(ExampleField(chip,"Written").N,56,"wide LCD");

			var sound = new GameObject().AddComponent<SWSound>();
			t.Check(chip.Upload(docs.Template("Pocket Sequencer")),"sequencer upload");
			SWCable.Connect(sound,"Memory",chip,"Sound");
			ExampleSteps(t,scene,chip,3,"sound link");
			chip.Machine.Fire("OnUse");
			ExampleSteps(t,scene,chip,17,"play notes");
			t.Check(sound.Sequence>=2 && sound.Read(2)>1,"sequencer changes pitch");
			SWCable.Unlink(chip,"Sound");
			ExampleSteps(t,scene,chip,3,"sound disconnect");
			t.Check(!sound.Playing,"disconnect silences original speaker");

			var drive = new GameObject().AddComponent<SWDupeDrive>();
			var plug = new GameObject().AddComponent<SWDataPlug>();
			var socket = new GameObject().AddComponent<SWDataSocket>();
			t.Check(chip.Upload(docs.Template("Cartridge jukebox")),"jukebox upload");
			SWCable.Connect(sound,"Memory",chip,"Sound");
			SWCable.Connect(drive,"Memory",socket,"Memory");
			SWCable.Connect(plug,"Memory",chip,"Slot");
			ExampleSteps(t,scene,chip,16,"dock");
			chip.Receive("Record",1,true,null);
			ExampleSteps(t,scene,chip,60,"record and play");
			t.Check(drive.Read(0)==8 && drive.Read(5)==12 && sound.Playing,"song published and played");
			plug.Eject = 1;
			chip.Receive("Record",0,false,null);
			ExampleSteps(t,scene,chip,4,"eject");
			t.Check(!sound.Playing,"eject stops playback");
			drive.AllowWrite = plug.Eject = 0;
			ExampleSteps(t,scene,chip,15,"redock");
			chip.Receive("Remix",1,true,null);
			chip.Receive("Record",1,true,null);
			ExampleSteps(t,scene,chip,4,"protected recording");
			t.Check(ExampleField(chip,"Status").S=="Record failed" && drive.Read(1)==0,"protected cartridge unchanged");

			var bus = new GameObject().AddComponent<SWExtendedBus>();
			var rom = new GameObject().AddComponent<SWRom>();
			rom.Values = "123 456";
			t.Check(chip.Upload(docs.Template("Extended Bus setup")),"extended bus upload");
			SWCable.Connect(rom,"Memory",bus,"Memory1");
			SWCable.Connect(bus,"Memory",chip,"Bus");
			ExampleSteps(t,scene,chip,4,"fresh bank");
			t.Near(bus.Read(1),0,"no implicit mapping");
			chip.Machine.Fire("OnUse");
			ExampleSteps(t,scene,chip,4,"bank setup");
			t.Check(ExampleField(chip,"A").N==123 && ExampleField(chip,"B").N==456,"extended bus bank values");

			var radio = new GameObject().AddComponent<SWRadio>();
			var receiver = new GameObject().AddComponent<SWRadio>();
			var screen = new GameObject().AddComponent<SWScreen>();
			screen.TwoRows = true;
			t.Check(chip.Upload(docs.Template("Radio scoreboard")),"radio upload");
			SWCable.Connect(radio,"Memory",chip,"RadioLink");
			SWCable.Connect(receiver,"1",screen,"A");
			SWCable.Connect(radio,"1",screen,"B");
			ExampleSteps(t,scene,chip,4,"radio links");
			SWCable.Connect(value,"Out",chip,"ScoreA");
			ExampleSteps(t,scene,chip,8,"score once");
			t.Check(screen.A==1 && screen.B==0,"score at remote radio only");
			chip.Machine.Fire("OnUse");
			ExampleSteps(t,scene,chip,4,"reset score");
			t.Near(screen.A,0,"radio reset");

			var left = new GameObject().AddComponent<SWPlug>();
			var right = new GameObject().AddComponent<SWSocketDevice>();
			left.ExposeWirelink = true;
			right.Input[0] = 45;
			t.Check(chip.Upload(docs.Template("Link tester")),"connector upload");
			SWCable.Connect(left,"Wirelink",chip,"Link");
			ExampleSteps(t,scene,chip,10,"read peer");
			t.Check(ExampleField(chip,"Remote").N==45 && ExampleField(chip,"Pin").N==45,"remote cell matches line A");
			right.Eject = 1;
			ExampleSteps(t,scene,chip,4,"break pair");
			t.Near(ExampleField(chip,"Remote").N,0,"clear disconnected line");

			var peer = new GameObject().AddComponent<SW2Chip>();
			peer.WorldPosition = new Vector3(30,40,0);
			t.Check(chip.Upload(docs.Template("Pit crew")) && peer.Upload(docs.Template("Pit crew")),"crew upload");
			SWCable.Connect(peer,"Wirelink",chip,"Peer");
			SWCable.Connect(chip,"Wirelink",peer,"Peer");
			ExampleSteps(t,scene,chip,4,"pair crew");
			chip.Machine.Fire("OnUse");
			ExampleSteps(t,scene,chip,8,"crew reply");
			t.Check(ExampleField(chip,"Report").S=="Range 50" && ExampleField(peer,"Report").S=="Replied","numeric, vector and table round trip");

			var digital = new GameObject().AddComponent<SWDigital>();
			t.Check(chip.Upload(docs.Template("Pixel garden")),"garden upload");
			SWCable.Connect(digital,"Memory",chip,"Screen");
			ExampleSteps(t,scene,chip,100,"garden frames");
			t.Check(ExampleField(chip,"Frames").N>=2 && digital.Read(15*32+16)==3841627,"grow a plant and publish frames");

			var pad = new GameObject().AddComponent<SWTablet>();
			pad.ExposeWirelink = true;
			t.Check(chip.Upload(docs.Template("Pixel Painter")),"paint upload");
			if ( SWCable.At(chip,"Screen")==null ) SWCable.Connect(digital,"Memory",chip,"Screen");
			SWCable.Connect(pad,"Wirelink",chip,"Pad");
			ExampleSteps(t,scene,chip,3,"paint links");
			float first = digital.Read(0), last = digital.Read(31);
			// Inject two cursor samples between device updates. X=1 clamps to the last column.
			pad.OnScreen.Emit(pad,1);
			pad.Use.Emit(pad,1);
			chip.Machine.Begin(0.02f);
			chip.Machine.End();
			pad.X.Emit(pad,1);
			chip.Machine.Begin(0.02f);
			chip.Machine.End();
			t.Check(digital.Read(0)==16753920 && digital.Read(31)==16753920,"paint two pixels");
			chip.Receive("Undo",1,true,null);
			ExampleSteps(t,scene,chip,4,"undo stroke");
			t.Check(digital.Read(0)==first && digital.Read(31)==last,"restore both previous colors");

			var meter = new GameObject().AddComponent<SWDataRate>();
			meter.Smooth = 0;
			var ram = new GameObject().AddComponent<SWRam>();
			ram.WriteCell(0,8);
			t.Check(chip.Upload(docs.Template("Signal recorder")),"recorder upload");
			SWCable.Connect(ram,"Memory",meter,"Source");
			SWCable.Connect(meter,"Memory",chip,"Log");
			ExampleSteps(t,scene,chip,42,"single read");
			float rate = ExampleField(chip,"Rate").N;
			chip.Machine.Fire("OnUse");
			ExampleSteps(t,scene,chip,42,"burst read");
			t.Check(rate>0 && ExampleField(chip,"Rate").N>rate && ExampleField(chip,"Mean").N==1,"observe increased data rate");

			var console = new GameObject().AddComponent<SWConsole>();
			console.Columns = 120;
			t.Check(chip.Upload(docs.Template("Player directory")),"directory upload");
			SWCable.Connect(console,"Memory",chip,"Screen");
			ExampleSteps(t,scene,chip,38,"wide roster");
			t.Check(console.Read(2048)==78 && console.Read(2049)==399,"no players on console");

			var hud = new GameObject().AddComponent<SWGraphicsHud>();
			t.Check(chip.Upload(docs.Template("Rally dashboard")),"dashboard upload");
			SWCable.Connect(hud,"EGP",chip,"Display");
			chip.Receive("Speed",80,false,null);
			ExampleSteps(t,scene,chip,12,"driver HUD");
			t.Check(hud.HasObject(3) && hud.Item(2).Text.Contains("80 km/h"),"speed and gauge on HUD");
			var sign = new GameObject().AddComponent<SWGraphicsEmitter>();
			t.Check(chip.Upload(docs.Template("Finish line")),"finish upload");
			SWCable.Connect(sign,"EGP",chip,"Board");
			chip.Receive("Result",245,false,null);
			ExampleSteps(t,scene,chip,12,"sign ready");
			chip.Machine.Fire("OnUse");
			ExampleSteps(t,scene,chip,168,"countdown");
			t.Check(sign.HasObject(2) && sign.Item(2).Text=="GO!","emitter start");
			ExampleSteps(t,scene,chip,50,"finish");
			t.Check(sign.HasObject(2) && sign.Item(2).Text=="245 ms","emitter result");
		}
	}
	finally { scene.Destroy(); }
}

// Exercise the real project against the ports of each mounted tool, including
// the Wheel controller that is installed separately from the native prefab.
void CheckInspectorPorts( SWChecks t, SW2Chip inspector, SWDevice device )
{
	bool exposed = device.ExposeWirelink;
	if ( !(device is SW2Chip) ) device.ExposeWirelink = true;
	var ports = device.Pins();
	var input = SWPorts.Find(inspector,"Device",false);
	t.Check(input.Compatible(SWPorts.Find(device,"Wirelink",true),device),device.DeviceName+" inspector socket");
	var link = SW2Value.Zero("w");
	link.Link = device;
	var vm = inspector.Machine;
	vm.InputValue(vm.Find("Device"),link);
	vm.Begin(0.02f);
	vm.End();
	t.Check(vm.Error=="" && ExampleField(inspector,"ins").Items.Values.Select(v=>v.S).SequenceEqual(ports.Inputs.Select(p=>p.Name)) &&
		ExampleField(inspector,"outs").Items.Values.Select(v=>v.S).SequenceEqual(ports.Outputs.Select(p=>p.Name)),
		device.DeviceName+" inspector lists mounted ports "+vm.Error);
	device.ExposeWirelink = exposed;
}
