// Test-only reference for the pre-direct execution contract. Walk the IR
// independently of the generator, including the original 32-op block cuts.
// Host calls share their real implementation so we can compare side effects.
public sealed class SW2TestInterpreter : SW2Host
{
	HashSet<int> _starts = new HashSet<int>();

	public bool Bind( SW2Compiler p )
	{
		foreach ( var method in p.Methods.Values ) _starts.Add(method.Entry);
		for ( int i=0; i<p.Code.Count; i++ )
		{
			var ins = p.Code[i];
			bool branch = ins.Op=="if" || ins.Op=="jmp" || ins.Op=="||" || ins.Op=="&&";
			if ( branch ) _starts.Add(ins.Index);
			if ( branch || ins.Op=="api" || ins.Op=="call" || ins.Op=="ret" ||
				ins.Op=="read" || ins.Op=="write" || ins.Op=="buffer" ) _starts.Add(i+1);
		}
		p.Executable = Game.Scripting.CreateScript("return ((SW2TestInterpreter)e.Host).Run(e);");
		p.Executable.SetArgument("e",new SW2Runtime());
		return p.Executable.Compile();
	}

	public bool Run( SW2Runtime vm )
	{
		var p = vm.Program;
		var method = p.Methods[vm.Event];
		var stack = new SW2Value[256];
		var locals = new SW2Value[384];
		var bases = new int[24];
		var returns = new int[24];
		for ( int i=0; i<method.Args.Length; i++ ) locals[i]=vm.EventArgs[i];
		int top=0, frame=0, depth=0, used=method.Size;
		int count=0, full=0;
		while ( vm.Running() )
		{
			int start=vm.Pc;
			int end=start+1;
			while ( end-start<32 && !_starts.Contains(end) ) end++;
			vm.Line=p.Code[start].Line;
			// Independent cumulative ceiling on the full-price instruction count.
			int previous=full;
			for ( int j=start; j<end; j++ ) full+=p.Code[j].FullPrice;
			count+=end-start;
			full=Math.Min(count,full);
			if ( !vm.Spend(end-start+(full-previous)*(SW2Compiler.PriceScale-1)) ) break;
			if ( top+end-start>256 ) { vm.Fail("Stack limit"); break; }
			vm.Pc=end;
			for ( int at=start; at<end; at++ )
			{
				var ins=p.Code[at];
				int i=ins.Index;
				switch ( ins.Op )
				{
					case "push": stack[top++]=ins.Literal; break;
					case "zero": stack[top++]=SW2Value.Zero(ins.Literal.Kind); break;
					case "buffer": stack[top++]=vm.Allocate(start,at,vm.Spent); break;
					case "load": stack[top++]=i>=0 ? vm.Fields[i] : locals[frame-1-i]; break;
					case "store":
						if ( i>=0 ) vm.Fields[i]=stack[--top];
						else locals[frame-1-i]=stack[--top];
						break;
					case "pop": top--; break;
					case "neg": stack[top-1]=SW2Math.Binary("*",SW2Math.N(-1),stack[top-1]); break;
					case "!": stack[top-1]=SW2Math.B(stack[top-1].N==0); break;
					case "~": stack[top-1]=SW2Math.N(~(int)stack[top-1].N); break;
					case "int": stack[top-1]=SW2Math.N((int)stack[top-1].N); break;
					case "bool": stack[top-1]=SW2Math.B(stack[top-1].N!=0); break;
					case "if": if ( stack[--top].N==0 ) vm.Pc=i; break;
					case "jmp": vm.Pc=i; break;
					case "||": case "&&":
						bool yes=stack[--top].N!=0;
						if ( yes==(ins.Op=="||") ) { stack[top++]=SW2Math.B(yes); vm.Pc=i; }
						break;
					case "read": case "write":
						bool write=ins.Op=="write";
						top-=write ? 3 : 2;
						var value=vm.Index(at,vm.Spent,stack[top],stack[top+1],write ? stack[top+2] : null);
						if ( !write ) stack[top++]=value;
						break;
					case "api":
						top-=i;
						for ( int j=0; j<i; j++ ) vm.Args[j]=stack[top+j];
						var result=vm.Native(at,vm.Spent);
						if ( ins.Native.Result!="-" ) stack[top++]=result;
						break;
					case "call":
						if ( depth>=24 || used+ins.Function.Size>384 ) { vm.Fail("Call depth limit"); return true; }
						bases[depth]=frame;
						returns[depth++]=end;
						frame=used;
						used+=ins.Function.Size;
						top-=i;
						for ( int j=0; j<i; j++ ) locals[frame+j]=stack[top+j];
						vm.Pc=ins.Function.Entry;
						break;
					case "ret":
						if ( depth==0 ) { vm.Pc=-1; return true; }
						used=frame;
						frame=bases[--depth];
						vm.Pc=returns[depth];
						break;
					default:
						top--;
						stack[top-1]=SW2Math.Binary(ins.Op,stack[top-1],stack[top]);
						break;
				}
			}
		}
		return true;
	}
}

// Sweep budgets across block and native charge boundaries. A failure must
// preserve the same partial state and diagnostic as the reference.
void CompareBreen( SWChecks t, string label, string src, int sweep = 0 )
{
	var stack = new SW2Compiler();
	var oracle = new SW2TestInterpreter();
	var fast = new SW2Compiler();
	bool ok = stack.Compile(src) && oracle.Bind(stack) && fast.Compile(src) && fast.Bind();
	t.Check(ok,"Breen binding "+label+" "+stack.Error+fast.Error);
	if ( !ok ) return;
	for ( int i=0; i<=2*sweep; i++ )
	{
		// Exercise both single-op boundaries and the rescaled budget range.
		int budget = i==2*sweep ? 2048*SW2Compiler.PriceScale : (i<sweep ? i : (i-sweep)*SW2Compiler.PriceScale);
		var a = new SW2Runtime();
		var b = new SW2Runtime();
		a.Init(stack,oracle);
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

void CheckDirectBreen( SWChecks t )
{
	// Same arithmetic and result, with the original call/return accounting.
	// Wall-clock timings belong to the separate four-player Play benchmark.
	for ( int i=0; i<2; i++ )
	{
		var p = new SW2Compiler();
		string helper = i==0 ? "" : "float Calculate(float x){return x*0.234+1.5;}";
		string term = i==0 ? "i*0.234+1.5" : "Calculate(i)";
		bool ok = p.Compile("[Output] float Out; "+helper+"void OnTick(){float a=0;for(int i=0;i<100;i++)a+="+term+";Out=a;}") && p.Bind();
		t.Check(ok,"Breen arithmetic binding "+p.Error);
		if ( !ok ) continue;
		var vm = new SW2Runtime();
		vm.Init(p,new SW2Host());
		vm.Budget = 4096;
		vm.Begin(0.02f); vm.End();
		t.Check(vm.Error=="" && vm.Spent==(i==0 ? 1911 : 2211)+2*(SW2Compiler.PriceScale-1) && MathF.Abs(vm.Fields[0].N-1308.3f)<0.001f,
			"Breen arithmetic result and charge "+term+" "+vm.Spent+" "+vm.Error);
	}

	CompareBreen(t,"forward","float x; void OnTick(){x+=A(6);} float A(float a){return a?B(a-1):4;} float B(float b){return b?A(b-1):3;}",64);
	CompareBreen(t,"void","float x; void inc(){x++;} void dec(){x--;} void OnTick(){first()?inc():dec();}");
	CompareBreen(t,"vectors","Vector v; float ok; Vector f(Vector a,float b){return -a*b;} void OnTick(){v=f(vec(2,3,4),2);ok=v==vec(-4,-6,-8);}",30);
	CompareBreen(t,"mutable locals","float x; void put(Table t){t[3]=x+1;} void OnTick(){Table a;put(a);x+=a[3];}",30);
	CompareBreen(t,"locals limit","float f(){float a;float b;float c;float d;float e;float h;float i;float j;float k;float l;float m;float n;float o;float p;float q;float r;float s;return f();} void OnTick(){f();}");
	CompareBreen(t,"live values","float sum(float a,float b,float c,float d,float e,float g,float h,float i,float j,float k,float l,float m){return a;} float f(){return sum(1,2,3,4,5,6,7,8,9,10,11,f());} void OnTick(){f();}");
	CompareBreen(t,"function","float x; float step(float a){return a*2+1;} void OnTick(){ for(int i=0;i<5;i++){x+=step(i);} }",127);
	CompareBreen(t,"recur","int x; float rec(float n){if(n==0)return 1;return n*rec(n-1);} void OnTick(){x=rec(5);}",78);
	CompareBreen(t,"depth","float x; float rec(float n){return n+rec(n+1);} void OnTick(){x=rec(0);}",125);
	CompareBreen(t,"continue","int x; void OnTick(){for(int i=0;i<6;i++){if(i==1)continue;int j=0;while(j<4){j++;if(j==2)continue;if(i>2)break;x+=j;} if(i==4)break;}}",360);
	CompareBreen(t,"choose","string a; float x; string key(int i){return i>0?\"abc\":\"def\";} void OnTick(){a+=key(first()?2:0)[1]; x+=4+(first()? (x?3:2) : 1);}",46);
	CompareBreen(t,"halt","float x; float f(){x++;exit();return 5;} void OnTick(){x=2+f();x=1;}",20);
	CompareBreen(t,"local buffer","float x; float f(int i){float[] b=new float[512];b[0]=i;return b[0];} void OnTick(){x+=f(3);}",29);
	CompareBreen(t,"table","Table a; float x; void OnTick(){a[\"ab\"]=x+2;x+=a[\"ab\"];}",16);
	CompareBreen(t,"loops","float n; void OnTick(){ for(int i=0;i<3;i++){ int j; while(j<2){ if(i==j) n+=i+1; else n-=2; j++; } } }",200);
	CompareBreen(t,"nested for","float n; void OnTick(){for(int i=0;i<3;i++)for(int j=0;j<=i;j++)n+=i*j;}");
	CompareBreen(t,"interval","float n; void OnStart(){Interval(20);} void OnInterval(){n+=ops();} void OnTick(){n+=ops();}",20);
	CompareBreen(t,"empty loop","void OnTick(){for(;;){}}",8);
	CompareBreen(t,"early return","float n; void OnTick(){ n++; if(n>1)return; n+=3; }");
	CompareBreen(t,"api","float n; void OnStart(){n=ops();}\nvoid OnTick(){n+=min(sin(30),cos(30))+sinr(1)+Math.Cos(0.5);\nn+=perf(50)+ops(); print(n);}",52);
	CompareBreen(t,"line","float n; void OnTick(){\n n=1;\n n=sin(n);\n n=2;\n}",11);
	CompareBreen(t,"buffers","int[] a=new int[4]; float[] b=new float[4]; float n; void OnTick(){ a[1]=-2.5; b[1]=a[1]/4; n+=b[1]+a.Length;\n a[4]=9; n=10; }",36);
	CompareBreen(t,"wire charge","[Input] Wirelink w; float n; void OnTick(){w[0]=n+1;\n n=1+w[0];}",32);
	CompareBreen(t,"short circuit","float n; int[] a=new int[1]; void OnTick(){ n+=2+(1 || a[2]); n+=0 && a[3]; if(n && (0 || ops())) n+=3; while(n<9 && perf()) n++; }",93);
	CompareBreen(t,"floats","float x; float y; float z; void OnTick(){x=3e38*2+1; y=(1/0)+2; z=(1%0)+3;}");
	CompareBreen(t,"bits","float x; float y; float z; void OnTick(){x=(int)3.5+(~1&255); y=(2<<5)^(8>>1)|1; z=(!x)+(0.2<0.7)+(0.7>0.2)+(x!=y);}");
	CompareBreen(t,"split","float n; void OnTick(){ n=1+2+3+4+5+6+7+8+9+10+11+12+13+14+15+16+17+18+19+20; }",46);
	CompareBreen(t,"exit","float n; void OnStart(){ n=4; exit(); n=7; } void OnTick(){n++;}");
	CompareBreen(t,"reset","float n; void OnTick(){ n=4; reset(); n=7; }");
	CompareBreen(t,"mixed","float n; float f(float a){return a+1;} void OnStart(){n=f(2);} void OnTick(){n++;}");
	CompareBreen(t,"branches","float n; void OnTick(){for(;;){if(n==0 || n>3)break; n++;} n=n>1?2:3;}");
	CompareBreen(t,"ternary","float n; void OnTick(){ n=first()?1:2; }");
	CompareBreen(t,"types","string a; void OnTick(){a=a+\"x\";}");
	string many = new string('a',130).Replace("a","+1");
	CompareBreen(t,"large event","float x; void OnStart(){x=0"+many+";} void OnTick(){x++;}");
	string few = new string('a',70).Replace("a","+1");
	CompareBreen(t,"combined size","float x; void OnStart(){x=0"+few+";} void OnTick(){x+=1"+few+";}");
}

void CheckBreen( SWChecks t )
{
	CheckDirectBreen(t);
	CheckWeightedQuota(t);
	var scene=new Scene();
	try
	{
		using ( scene.Push() )
		{
			var chip=new GameObject().AddComponent<SW2Chip>();
			var p=new SW2Compiler();
			t.Check(p.Compile("float private_name; float secret(float hidden){return hidden;} void OnTick(){ private_name=secret(876543); print(\"untrusted_marker\"); }") && p.Bind(),"Breen host binding");
			var generated = new SW2Breen().Generate(p);
			t.Check(!generated.Contains("untrusted_marker") && !generated.Contains("private_name") &&
				!generated.Contains("secret") && !generated.Contains("hidden") && !generated.Contains("876543"),"no player identifiers or literals in generated source");
			t.Check(generated.Contains("float f0(") && !generated.Contains("switch"),"direct user function without opcode dispatch");
			t.Check(chip.Upload("[Output] float Out; float prior; void OnTick(){Out=3; prior=Out+ioSetOutput(\"Out\",9); Out+=prior;}"),"Breen host side effect");
			scene.GameTick(0.02);
			t.Check(chip.Machine.Fields[0].N==13,"ordered field loads across host writes");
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
			var disk=GameObject.Clone("swire/memory/cd_disk.prefab").GetComponent<SWDisk>();
			disk.GetComponent<Rigidbody>().MotionEnabled=false;
			disk.WorldPosition=Vector3.Forward*800;
			disk.WriteCell(11264,42);
			disk.WriteCell(11775,-7);
			var head=new GameObject().AddComponent<SWDiskHead>();
			head.WorldPosition=disk.WorldPosition+Vector3.Right*13-Vector3.Up*30;
			var sector=new GameObject().AddComponent<SWValue>();
			sector.Value=22;
			t.Check(chip.Upload(docs.Template("Disk sector")),"disk upload "+chip.Problem);
			SWCable.Connect(head,"Memory",chip,"Head");
			SWCable.Connect(value,"Out",chip,"Data");
			SWCable.Connect(sector,"Out",chip,"Sector");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			SWCable.Connect(value,"Out",chip,"Write");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Check(head.Read(8)==1 && disk.Contents.Used==2,"E2 waits off sector");
			head.WorldPosition=disk.WorldPosition+Vector3.Left*13-Vector3.Up*30;
			for ( int i=0; i<8; i++ ) scene.GameTick(0.02);
			t.Check(chip.Problem=="" && disk.Read(11265)==12 && disk.Read(11264)==42 && disk.Read(11775)==-7 &&
				disk.Contents.Used==3 && head.Read(0)==0 && head.Read(8)==0,"E2 targeted second slot "+chip.Problem);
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

// Use the production compiler and fixed prices for all boundary cases.
SW2Runtime QuotaProgram( string src )
{
	var p=new SW2Compiler();
	if ( !p.Compile(src) || !p.Bind() ) throw new Exception(p.Error);
	var vm=new SW2Runtime();
	vm.Init(p,new SW2Host());
	return vm;
}

void CheckWeightedQuota( SWChecks t )
{
	CompareBreen(t,"combined charges","int[] a=new int[8]; float y; float F(float x){return x*2+1;} void OnTick(){for(int i=0;i<8;i++){a[i]=F(i);y+=a[i];}print(y);}",440);
	CompareBreen(t,"buffer fault ordering","int[] a=new int[2]; float[] b=new float[3]; void OnTick(){a[0]=-1;b[2]=a[0];a[1]=b[2];a[-1]=2;}",70);
	CompareBreen(t,"mixed native loop","float a; void OnTick(){for(int i=0;i<8;i++)a+=min(3,i)+cos(i);}",230);
	CompareBreen(t,"multi-event budget","float x; void OnStart(){x=3;} void OnTick(){x+=ops();x+=maxquota()-minquota();}",30);
	int scale=SW2Compiler.PriceScale;
	int cap=2048*scale;
	var vm=QuotaProgram("float hi; float soft; float n; void OnTick(){hi=hardQuota();soft=softQuota();while(perf()){n++;}}");
	vm.Begin(.02f);vm.End();
	t.Check(vm.Budget==cap && vm.Fields[0].N==cap && vm.Fields[1].N==cap*.8f &&
		vm.Spent>=cap*.8f && vm.Spent<=cap && vm.Error=="","perf and quota units "+cap);
	vm=QuotaProgram("float n; void OnStart(){n=1;} void OnTick(){while(true){} n=2;}");
	vm.Begin(.02f);vm.End();
	t.Check(vm.Error.Contains("Instruction limit") && vm.Spent>cap && vm.Spent<=cap+32 && vm.Fields[0].N==1,"loop limit "+cap);
	vm=QuotaProgram("int[] p=new int[2];void OnTick(){p[0]=1;\n p[1]=2;}");
	// First block loads the target, index and value and executes the write.
	vm.Budget=4*scale;
	vm.Begin(.02f);vm.End();
	t.Check(vm.Error.Contains("Line 2") && vm.Error.Contains("Instruction limit") &&
		vm.Fields[0].IntegerAt(0)==1 && vm.Fields[0].IntegerAt(1)==0,"write boundary "+cap);
	vm=QuotaProgram("float n; void OnTick(){for(int j=0;j<107;j++)n+=j*0.234+1.5;}");
	vm.Begin(.02f);vm.End();
	t.Check(vm.Error=="" && vm.Spent<=cap,"existing long update fits "+cap);
	vm=QuotaProgram("float n;void OnTick(){n=1;\n float[] b=new float[65536];n=2;}");
	vm.Budget=512*scale;
	vm.Begin(.02f);vm.End();
	t.Check(vm.Error.Contains("Instruction limit") && vm.Fields[0].N==1,"temporary cost "+cap);
	vm=QuotaProgram("int[] rgb=new int[256*256];float x;void OnTick(){rgb.Randomize(0,16777215);rgb[4]=-7;rgb[9]=91; x=rgb[4]+rgb[9];}");
	for ( int i=0; i<3; i++ )
	{
		vm.Begin(.02f);vm.End();
		var rgb=vm.Fields[0];
		t.Check(vm.Error=="" && vm.Fields[1].N==84 && rgb.Packed && rgb.NoiseSeed==0 &&
			rgb.Edited.Count==2 && rgb.IntegerAt(5)==(rgb.Integers[5]&16777215),"seeded edits "+cap);
	}
	vm=QuotaProgram("float outValue; int[] p=new int[3]; void OnStart(){p[1]=-4;} void OnTick(){outValue=p[1];}");
	vm.Begin(.02f);
	int startup=vm.Spent;
	vm.Budget=startup;
	vm.End();
	t.Check(startup>0 && vm.Error.Contains("Instruction limit") && vm.Fields[0].N==0 &&
		vm.Fields[1].IntegerAt(1)==-4,"all events share one allowance "+cap);
	var scene=new Scene();
	try
	{
		using ( scene.Push() )
		{
			var chip=new GameObject().AddComponent<SW2Chip>();
			var d=GameObject.Clone("swire/outputs/digital.prefab").GetComponent<SWDigital>();
			d.PixelWidth=256;d.PixelHeight=256;d.RGB=true;
			d.GetComponent<Rigidbody>().MotionEnabled=false;
			foreach ( int n in new int[]{75,76,77,340,65536} )
			{
				string src="[Input] Wirelink Screen; float done; ";
				if ( n<100 ) src+="void OnTick(){for(int i=0;i<"+n+";i++)Screen[i]=i*256+1;done=1;}";
				else src+="int[] p=new int["+n+"]; void OnTick(){p[0]=123;done=Screen.WriteArray(0,p);}";
				var p=new SW2Compiler();
				if ( !p.Compile(src) || !p.Bind() ) throw new Exception(p.Error);
				chip.Install(p,src,false);
				if ( SWCable.At(chip,"Screen")==null ) SWCable.Connect(d,"Memory",chip,"Screen");
				d.WriteCell(0,7);
				scene.GameTick(.02);
				if ( n==75 ) t.Check(chip.Problem=="" && d.Read(74)==74*256+1,"75 writes "+cap);
				// The 76th write fits exactly at stock cost. The next
				// block fails. Already committed writes must survive.
				else t.Check(chip.Problem.Contains("Instruction limit") && chip.Machine.Fields[1].N==0 &&
					(n<100 ? d.Read(75)==75*256+1 && d.Read(76)==0 : d.Read(0)==7),
					"bounded wire charge "+cap+" "+n+" "+chip.Problem+" last "+d.Read(75));
			}
		}
	}
	finally { scene.Destroy(); }
}
