// Sweep budgets across block and native charge boundaries. A failure must
// preserve the same partial state and diagnostic as the stack generator.
void CompareBreen( SWChecks t, string label, string src, int events, int sweep = 0 )
{
	var stack = new SW2Compiler();
	var fast = new SW2Compiler();
	bool ok = stack.Compile(src) && stack.Bind(false) && fast.Compile(src) && fast.Bind();
	t.Check(ok && stack.OptimizedEvents==0 && fast.OptimizedEvents==events,
		"Breen selection "+label+" "+fast.OptimizedEvents+" "+stack.Error+fast.Error);
	if ( !ok ) return;
	for ( int i=0; i<=sweep; i++ )
	{
		int budget = i==sweep ? 2048 : i;
		var a = new SW2Runtime();
		var b = new SW2Runtime();
		a.Init(stack,new SW2Host());
		b.Init(fast,new SW2Host());
		a.Budget = budget;
		b.Budget = budget;
		for ( int tick=0; tick<2; tick++ )
		{
			a.Begin(0.02f); a.End();
			b.Begin(0.02f); b.End();
			bool same = a.Error==b.Error && a.Spent==b.Spent && a.Pc==b.Pc && a.Line==b.Line &&
				a.Restart==b.Restart && a.ConsoleText==b.ConsoleText;
			for ( int j=0; j<a.Fields.Length; j++ )
			{
				var x = a.Fields[j];
				var y = b.Fields[j];
				if ( x.Kind=="i" || x.Kind=="f" )
				{
					for ( int k=0; k<x.Length; k++ )
						if ( x.Kind=="i" ? x.IntegerAt(k)!=y.IntegerAt(k) : x.Numbers[k]!=y.Numbers[k] ) same=false;
				}
				else if ( !x.EqualContents(y) ) same=false;
			}
			t.Check(same,"Breen "+label+" budget "+budget+" tick "+tick+" got "+b.Spent+" at "+b.Pc+" "+b.Error+" expected "+a.Spent+" at "+a.Pc+" "+a.Error);
			if ( !same || a.Error!="" ) break;
		}
	}
}

void CheckNumericBreen( SWChecks t )
{
	CompareBreen(t,"loops","float n; void OnTick(){ for(int i=0;i<3;i++){ int j; while(j<2){ if(i==j) n+=i+1; else n-=2; j++; } } }",1,200);
	CompareBreen(t,"nested for","float n; void OnTick(){for(int i=0;i<3;i++)for(int j=0;j<=i;j++)n+=i*j;}",1);
	CompareBreen(t,"interval","float n; void OnStart(){Interval(20);} void OnInterval(){n+=ops();} void OnTick(){n+=ops();}",3,20);
	CompareBreen(t,"empty loop","void OnTick(){for(;;){}}",1,8);
	CompareBreen(t,"early return","float n; void OnTick(){ n++; if(n>1)return; n+=3; }",1);
	CompareBreen(t,"api","float n; void OnStart(){n=ops();}\nvoid OnTick(){n+=min(sin(30),cos(30))+sinr(1)+Math.Cos(0.5);\nn+=perf(50)+ops(); print(n);}",2,52);
	CompareBreen(t,"line","float n; void OnTick(){\n n=1;\n n=sin(n);\n n=2;\n}",1,11);
	CompareBreen(t,"buffers","int[] a=new int[4]; float[] b=new float[4]; float n; void OnTick(){ a[1]=-2.5; b[1]=a[1]/4; n+=b[1]+a.Length;\n a[4]=9; n=10; }",1,36);
	CompareBreen(t,"wire charge","[Input] Wirelink w; float n; void OnTick(){w[0]=n+1;\n n=1+w[0];}",1,32);
	CompareBreen(t,"short circuit","float n; int[] a=new int[1]; void OnTick(){ n+=2+(1 || a[2]); n+=0 && a[3]; if(n && (0 || ops())) n+=3; while(n<9 && perf()) n++; }",1,93);
	CompareBreen(t,"floats","float x; float y; float z; void OnTick(){x=3e38*2+1; y=(1/0)+2; z=(1%0)+3;}",1);
	CompareBreen(t,"bits","float x; float y; float z; void OnTick(){x=(int)3.5+(~1&255); y=(2<<5)^(8>>1)|1; z=(!x)+(0.2<0.7)+(0.7>0.2)+(x!=y);}",1);
	CompareBreen(t,"split","float n; void OnTick(){ n=1+2+3+4+5+6+7+8+9+10+11+12+13+14+15+16+17+18+19+20; }",1,46);
	CompareBreen(t,"exit","float n; void OnStart(){ n=4; exit(); n=7; } void OnTick(){n++;}",2);
	CompareBreen(t,"reset","float n; void OnTick(){ n=4; reset(); n=7; }",1);
	CompareBreen(t,"mixed","float n; float f(float a){return a+1;} void OnStart(){n=f(2);} void OnTick(){n++;}",1);
	CompareBreen(t,"branches","float n; void OnTick(){for(;;){if(n==0 || n>3)break; n++;} n=n>1?2:3;}",0);
	CompareBreen(t,"ternary","float n; void OnTick(){ n=first()?1:2; }",0);
	CompareBreen(t,"types","string a; void OnTick(){a=a+\"x\";}",0);
	string many = new string('a',130).Replace("a","+1");
	CompareBreen(t,"large event","float x; void OnStart(){x=0"+many+";} void OnTick(){x++;}",1);
	string few = new string('a',70).Replace("a","+1");
	CompareBreen(t,"combined size","float x; void OnStart(){x=0"+few+";} void OnTick(){x+=1"+few+";}",1);
}

void CheckBreen( SWChecks t )
{
	CheckNumericBreen(t);
	var scene=new Scene();
	try
	{
		using ( scene.Push() )
		{
			var chip=new GameObject().AddComponent<SW2Chip>();
			var p=new SW2Compiler();
			t.Check(p.Compile("float private_name; void OnTick(){ private_name=876543; print(\"untrusted_marker\"); }") && p.Bind(),"Breen host binding");
			var generated = new SW2Breen().Generate(p,true);
			t.Check(p.OptimizedEvents==1 && !generated.Contains("untrusted_marker") && !generated.Contains("private_name") &&
				!generated.Contains("876543"),"no player identifiers or literals in generated source");
			t.Check(chip.Upload("[Output] float Out; float prior; void OnTick(){Out=3; prior=Out+ioSetOutput(\"Out\",9); Out+=prior;}"),"Breen host side effect");
			scene.GameTick(0.02);
			t.Check(chip.Machine.Program.OptimizedEvents==1 && chip.Machine.Fields[0].N==13,"ordered field loads across host writes");
			t.Check(chip.Upload("[Output] float Out; int[] a=new int[2]; void OnTick(){ float[] b=new float[4]; a[1]=7; b[2]=0.5; Out=a[1]+b[2]+a.Length; }"),"Breen typed buffers");
			scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[0].N,9.5f,"fixed buffer access");
			var previous=chip.Machine;
			foreach ( var invalid in new string[] {
				"int[] x=new int[512*513]; void OnTick(){}", "int[] x=new int[-1]; void OnTick(){}",
				"int[] a=new int[262144]; int[] b=new int[1]; void OnTick(){}",
				"void OnTick(){int[] a=new int[2147483647*999];}",
				"void OnTick(){float[] a=new float[65537];}",
				"void OnTick(){Game.Scripting.Run(1);}", "void OnTick(){e.Pc=0;}",
				"[Input] int[] a=new int[2]; void OnTick(){}" } )
				t.Check(!chip.Upload(invalid) && chip.Machine==previous,"reject invalid compilation and preserve old executable");
			t.Check(chip.Upload("int[] a=new int[2]; void OnTick(){ a[2]=0; }"),"bounds program");
			scene.GameTick(0.02);
			t.Check(chip.Problem.Contains("out of bounds"),"buffer fault");
			t.Check(chip.Upload("void OnTick(){ for(int i=0;i<2;i++){int[] a=new int[40000];} }"),"allocation program");
			scene.GameTick(0.02);
			t.Check(chip.Problem.Contains("Temporary buffer limit"),"temporary buffer limit over loop iterations");

			t.Check(chip.Upload("int[] rgb=new int[256*256]; [Output] float Out; void OnTick(){rgb.Randomize(0,16777215); rgb[1]=-7; Out=rgb[1];}"),"edit seeded buffer");
			scene.GameTick(0.02);
			t.Check(chip.Problem=="" && chip.Machine.Fields[1].N==-7 && chip.Machine.Fields[0].NoiseSeed==0,"edited buffer loses seed and preserves signed value");
			var budget=new SW2Budget();
			budget.Record(Connection.Local,2.1);
			t.Check(!budget.Available(Connection.Local) && budget.Available(null),"owner admission threshold");
			budget.Record(null,3.0);
			t.Check(!budget.Available(null),"scene admission threshold");

			var docs=new SW2Documents();
			var d=GameObject.Clone("swire/outputs/digital.prefab").GetComponent<SWDigital>();
			d.PixelWidth=256; d.PixelHeight=256; d.RGB=true;
			t.Check(chip.Upload(docs.Template("RGB noise")),"noise upload");
			t.Check(chip.Machine.Program.OptimizedEvents==2,"RGB noise uses both optimized events");
			SWCable.Connect(d,"Memory",chip,"Screen");
			for ( int i=0; i<60; i++ ) scene.GameTick(0.02);
			chip.Control("Pause");
			for ( int i=0; i<10; i++ ) scene.GameTick(0.02);
			t.Check(chip.Problem=="" && chip.Machine.Fields[1].N>=10 && d.Tiles.Count==0 && d.NoiseBase>0,"10 Hz seeded RGB writes");
			foreach ( int address in new int[]{0,273,65535} )
			{
				int pixel=d.FramePixel(address);
				t.Check(pixel==d.Read(address) && pixel==chip.Machine.Fields[2].IntegerAt(address),"seeded readback "+address);
				var c=d.Picture.GetPixel(255-address/256,address%256);
				t.Check(MathF.Abs(c.r*255-(pixel>>16))<1 && MathF.Abs(c.g*255-(pixel>>8&255))<1 && MathF.Abs(c.b*255-(pixel&255))<1,"seeded display pixel "+address);
			}
			int neighbor=d.FramePixel(272);
			d.WriteCell(273,0);
			d.Evaluate(0.2f);
			t.Check(d.FramePixel(273)==0 && d.FramePixel(272)==neighbor && d.Tiles.Count==1,"sparse overlay on noise");
			d.PixelWidth=19; d.PixelHeight=17;
			var block=new int[323];
			block[322]=12345;
			t.Check(!d.WritePixels(new int[322]) && d.WritePixels(block) && !d.WritePixels(block),"atomic dimensions and rate");
			block[322]=0;
			d.Evaluate(0.2f);
			t.Check(d.NoiseBase==0 && d.FramePixel(322)==12345 && d.Tiles.Count==1,"partial edge tile and buffer ownership");
			d.PixelWidth=256; d.PixelHeight=256;
			var full=new int[65536];
			Array.Fill(full,16711680);
			full[65535]=123456;
			t.Check(d.WritePixels(full),"large packed frame");
			full[0]=0;
			for ( int i=0; i<6; i++ ) scene.GameTick(0.02);
			t.Check(d.FramePixel(0)==16711680 && d.FramePixel(65535)==123456 && d.Picture.GetPixel(255,0).r>0.9f,"packed first and last chunk");
			Array.Fill(full,65280);
			t.Check(!d.WritePixels(full) && d.Read(0)==16711680,"bandwidth rejection keeps last frame");
			d.WriteCell(0,0);
			for ( int i=0; i<6; i++ ) scene.GameTick(0.02);
			t.Check(d.FramePixel(0)==0 && d.FramePixel(1)==16711680 && d.Picture.GetPixel(255,0).r<0.1f,"black overlay on full frame");
			d.WriteCell(1048574,0);
			for ( int i=0; i<6; i++ ) scene.GameTick(0.02);
			t.Check(d.Tiles.Count==0 && d.FramePixel(1)==0 && d.Picture.GetPixel(255,1).r<0.1f,"full frame cleared");
			t.Check(chip.Upload(docs.Template("Pixel sweep")),"pixel sweep upload");
			t.Check(chip.Machine.Program.OptimizedEvents==2,"pixel sweep uses both optimized events");
			if ( SWCable.At(chip,"Screen")==null ) SWCable.Connect(d,"Memory",chip,"Screen");
			for ( int i=0; i<12; i++ ) scene.GameTick(0.02);
			t.Check(chip.Problem=="" && d.Read(128*256+chip.Machine.Fields[1].N)==16753920,"moving pixel in center row");
			d.GameObject.Destroy();

			var console=GameObject.Clone("swire/media/consolescreen.prefab").GetComponent<SWConsole>();
			t.Check(chip.Upload(docs.Template("Console meter")),"console upload");
			SWCable.Connect(console,"Memory",chip,"Screen");
			for ( int i=0; i<15; i++ ) scene.GameTick(0.02);
			t.Check(chip.Problem=="" && console.Read(2048)==76 && console.Read(2049)==999 && console.Read(2048+2*console.Columns)==35,"console page and color");
			var ram=new GameObject().AddComponent<SWRam>();
			t.Check(chip.Upload(docs.Template("RAM history")),"RAM upload");
			SWCable.Connect(ram,"Memory",chip,"Memory");
			var value=new GameObject().AddComponent<SWValue>();
			value.Value=12;
			SWCable.Connect(value,"Out",chip,"Sample");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			SWCable.Connect(value,"Out",chip,"Clock");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Check(ram.Read(0)==12 && ram.Read(1)==0 && chip.Problem=="","one RAM write per edge");
			var rom=new GameObject().AddComponent<SWRom>();
			rom.Values="123 456";
			t.Check(chip.Upload(docs.Template("ROM lookup")),"ROM upload");
			SWCable.Connect(rom,"Memory",chip,"Memory");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[2].N,123,"read ROM");
			var bus=new GameObject().AddComponent<SWAddressBus>();
			t.Check(chip.Upload(docs.Template("Bus monitor")),"bus upload");
			SWCable.Connect(rom,"Memory",bus,"Memory1");
			SWCable.Connect(bus,"Memory",chip,"Bus");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Check(chip.Machine.Fields[2].N==123 && chip.Machine.Fields[3].N==456,"read mapped bus");
			var port=new GameObject().AddComponent<SWDataPort>();
			t.Check(chip.Upload(docs.Template("Port bridge")),"port upload");
			SWCable.Connect(port,"Memory",chip,"Port");
			SWCable.Connect(value,"Out",port,"Port0");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(port.Port1.Value,24,"bridge writes port 1");
			var store=new GameObject().AddComponent<SWDataStore>();
			store.WriteCell(1,99);
			t.Check(chip.Upload(docs.Template("Store vector")),"store upload");
			SWCable.Connect(store,"Memory",chip,"Store");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[3].V.y,99,"vector readback");
			SWCable.Connect(value,"Out",chip,"Save");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(store.Read(1),0,"vector buffer write");
			var bank=new GameObject().AddComponent<SWArray>();
			t.Check(chip.Upload(docs.Template("Array sequence")),"array upload");
			SWCable.Connect(bank,"Memory",chip,"Bank");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			SWCable.Connect(value,"Out",chip,"Load");
			for ( int i=0; i<16; i++ ) scene.GameTick(0.02);
			t.Check(bank.Read(1)==1 && bank.Read(4)==8 && chip.Machine.Fields[2].N==1,"array sequence one-based");
			var drive=new GameObject().AddComponent<SWDrive>();
			t.Check(chip.Upload(docs.Template("Flash preset")),"drive upload");
			SWCable.Connect(drive,"Memory",chip,"Drive");
			SWCable.Connect(value,"Out",chip,"Value");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			SWCable.Connect(value,"Out",chip,"Save");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			SWCable.Connect(value,"Out",chip,"Load");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[5].N,12,"flash preset round trip");
			var disk=new GameObject().AddComponent<SWDisk>();
			t.Check(chip.Upload(docs.Template("Disk sector")),"disk upload");
			SWCable.Connect(disk,"Memory",chip,"Disk");
			SWCable.Connect(value,"Out",chip,"Data");
			SWCable.Connect(value,"Out",chip,"Track");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			SWCable.Connect(value,"Out",chip,"Write");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(disk.Read(12*64),12,"disk write by track");
			var peer=new GameObject().AddComponent<SW2Chip>();
			t.Check(chip.Upload(docs.Template("Chip mailbox")) && peer.Upload(docs.Template("Chip mailbox")),"mailbox upload");
			SWCable.Connect(peer,"Wirelink",chip,"Peer");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			SWCable.Connect(value,"Out",chip,"Send");
			for ( int i=0; i<6; i++ ) scene.GameTick(0.02);
			t.Check(peer.Machine.Fields[2].S=="Hello from E2","wirelink message");
		}
	}
	finally { scene.Destroy(); }
}
