// Wiremod 7d8a345. See Docs/CharacterLCD.md for the server/client discrepancies.
void CheckCharacterLcd( SWChecks t )
{
	var scene=new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool=new GameObject().AddComponent<SWPlaceLcd>();
			t.Check(tool.ModelId==523 && !tool.CreateFlat && tool.Interactive && tool.Columns==16 && tool.Rows==2,"LCD fresh tool defaults");
			new SWCharacterPreset().Apply(tool);
			var obj=tool.Build(new GameObject(),new Transform(Vector3.Zero,Rotation.Identity),false,true,tool.Settings());
			var lcd=obj.GetComponent<SWLcd>();
			obj.GetComponent<Rigidbody>().MotionEnabled=false;
			var box=obj.GetComponent<BoxCollider>();
			t.Check(lcd.Body.Key=="monitor" && lcd.Interactive && !lcd.CreateFlat && box.Scale.z==16,"LCD default monitor upright");
			t.Check(lcd.Read(1003)==148 && lcd.Read(1004)==178 && lcd.Read(1005)==15 &&
				lcd.Read(1006)==45 && lcd.Read(1007)==91 && lcd.Read(1008)==45,"LCD original RGB palette");
			t.Check(lcd.Read(1009)==16 && lcd.Read(1010)==2 && lcd.Read(1016)==1 && lcd.Read(1019)==0.5f &&
				lcd.Read(1020)==0.25f && lcd.Read(1022)==1 && lcd.Read(1023)==1,"LCD initial registers");
			t.Check(SWPorts.Find(lcd,"Knob3",true)!=null && SWPorts.Find(lcd,"Character",false)==null &&
				SWPorts.Find(lcd,"Clear",false)==null,"LCD original port names");
			void InputValue(string name,float v) { new SWPorts().Deliver(lcd,SWPorts.Find(lcd,name,false),v,v>0,null); }
			void Frame() { lcd.WriteCell(1023,1); scene.GameTick(0.02); scene.GameTick(0.02); }
			Frame();
			InputValue("Clk",0); InputValue("CharAddress",0); InputValue("Char",65); InputValue("Char",66);
			lcd.Evaluate(0);
			t.Check(lcd.Read(0)==65 && lcd.Read(1)==66 && lcd.Read(1021)==2 && lcd.Lines[0]==' ',"LCD low clock buffers AB");
			InputValue("Clk",1); InputValue("Clk",0); lcd.Evaluate(0);
			t.Check(lcd.Lines.StartsWith("BB") && lcd.Read(1023)==0,"LCD addressed write and short pulse");
			InputValue("Clk",1); lcd.Evaluate(0); lcd.WriteCell(0,90); lcd.Evaluate(0);
			t.Check(lcd.Read(0)==90 && lcd.Lines[0]=='B',"LCD held high never rewrites");
			Frame();
			t.Check(lcd.Lines[0]=='Z',"LCD direct refresh does not send Char");
			InputValue("Reset",0);
			t.Check(lcd.Read(0)==0 && lcd.Read(1)==0 && lcd.Read(1021)==2,"LCD reset even on zero");
			lcd.WriteCell(1021,0); lcd.WriteCell(1014,1); lcd.WriteCell(1011,65);
			t.Check(lcd.Read(1021)==31,"LCD reverse wrap");
			lcd.WriteCell(1021,0); lcd.WriteCell(1015,1); lcd.WriteCell(1,66); lcd.WriteCell(1011,67);
			t.Check(lcd.Read(0)==67 && lcd.Read(1)==65 && lcd.Read(2)==66 && lcd.Read(1021)==0,"LCD client right scroll");
			t.Check(lcd.WriteCell(1010,42) && !lcd.WriteCell(1009,24) && !lcd.WriteCell(1010,43) &&
				!lcd.WriteCell(1009,0) && !lcd.WriteCell(1017,42) && !lcd.WriteCell(-1,1),"LCD valid dimensions");
			lcd.WriteCell(1010,3); lcd.WriteCell(1022,0);
			for ( int i=0;i<33;i++ ) lcd.WriteCell(i,128+i);
			lcd.WriteCell(33,65); lcd.WriteCell(34,0x3a9); lcd.WriteCell(35,0x1f601);
			Frame();
			var image=lcd.Picture;
			t.Check(image!=null && image.Width==288 && image.Height==72,"LCD bitmap 18 by 24 per cell");
			if ( image!=null )
			{
				for ( int i=0;i<34;i++ )
				{
					int count=0;
					for ( int y=0;y<24;y++ )
						for ( int x=0;x<18;x++ )
							if ( image.GetPixel(i%16*18+x,i/16*24+y).g<0.45f ) count++;
					t.Check(count>0 && (i!=18 || count>=360),"LCD glyph "+i+" pixels "+count);
				}
				lcd.WriteCell(1021,33); lcd.WriteCell(1019,0); lcd.WriteCell(1022,1); Frame();
				t.Check(image.GetPixel(18+6,48+3).g<0.45f && image.GetPixel(18+9,48+21).g<0.45f,"LCD cursor overlays A");
			}
			t.Check(!SWCharacterView.Blink(0.6f,3) && SWCharacterView.Blink(3.2f,3) && !SWCharacterView.Blink(6.1f,3),"LCD variable blink timing");
			InputValue("Contrast",2.8f); Frame();
			t.Check(lcd.Ink.g==lcd.Shade.g && lcd.Ink.g==lcd.Paper.g,"LCD full contrast");
			var source=new GameObject().AddComponent<SWValue>();
			source.Value=84;
			scene.GameTick(0.02);
			lcd.WriteCell(1015,0); lcd.WriteCell(1014,0); lcd.WriteCell(1021,8);
			var data=SWCable.Connect(source,"Out",lcd,"Char");
			for ( int i=0;i<6;i++ ) scene.GameTick(0.02);
			t.Check(data.IsValid() && lcd.Read(8)==84 && lcd.Read(1021)==9,"LCD steady wire does not repeat Char");
			source.Value=85;
			Frame();
			t.Check(lcd.Read(9)==85 && lcd.Read(1021)==10,"LCD changed wire types once");
			SWCable.Unlink(lcd,"Char");
			var screen=new GameObject().AddComponent<SWScreen>();
			var wire=SWCable.Connect(lcd,"Knob1",screen,"A");
			var reader=new GameObject().AddComponent<SWReadPort>();
			var link=SWCable.Connect(lcd,"Memory",reader,"Memory");
			tool.Housing=524; tool.Interactive=false; tool.CreateFlat=true;
			tool.Build(obj,obj.WorldTransform,false,false,tool.Settings());
			t.Check(wire.IsValid() && !lcd.Interactive && lcd.Body.Buttons==4 && box.Scale.z==lcd.Body.Size.z,"LCD model changes preserve shared controls");
			t.Check(lcd.Read(1010)==2 && lcd.Read(1023)==1,"LCD tool update reapplies grid and refreshes");
			var slots=new Dictionary<string,SWCharacterPreset>();
			slots["Bench"]=SWCharacterPreset.From(tool);
			var preset=Json.Deserialize<Dictionary<string,SWCharacterPreset>>(Json.Serialize(slots))["Bench"];
			tool.Housing=531;
			tool.Build(obj,obj.WorldTransform,false,false,tool.Settings());
			t.Check(SWCable.At(screen,"A")==null && link.IsValid() && lcd.Read(0)==128 && lcd.Body.Key=="lcd2","LCD obsolete output retired, memory preserved");
			preset.Apply(tool);
			t.Check(tool.ModelId==524 && !tool.Interactive && tool.CreateFlat,"LCD preset restores enclosure and controls");
			t.Check(tool.Build(obj,obj.WorldTransform,false,false,"{\"Rows\":17}")==null,"LCD tool row bounds");
			var copy=obj.Clone().GetComponent<SWLcd>();
			Frame();
			t.Check(copy.Read(0)==0,"LCD duplicate starts blank");
			var legacy=copy.GameObject.AddComponent<SWCable>(false);
			legacy.Source=source; legacy.Target=copy; legacy.Output="Out"; legacy.InputName="Character"; legacy.ModePorts=true;
			legacy.Enabled=true;
			t.Check(legacy.InputName=="Char" && copy.Wired("Char") && copy.Read(0)==85,"LCD saved Character wire rebinds");
			legacy.Enabled=false;
			legacy.InputName="Clear"; legacy.Enabled=true;
			t.Check(legacy.InputName=="Reset" && copy.Wired("Reset") && copy.Read(0)==0,"LCD saved Clear wire rebinds");
			t.Check(copy.BodyId==531 && !copy.Interactive && copy.CreateFlat && copy.Read(0)==0 && copy.Picture!=null && copy.Picture!=lcd.Picture,"LCD copy keeps settings with independent memory and view");
			lcd.Enabled=false;
			t.Check(lcd.Picture==null,"LCD release texture");
			lcd.Enabled=true;
			Frame();
			t.Check(lcd.Picture!=null && lcd.Read(0)==128,"LCD re-enable");
		}
	}
	finally { scene.Destroy(); }
}
