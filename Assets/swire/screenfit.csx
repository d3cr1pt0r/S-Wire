// Local X is up the display, -Y is right. The housing origin is the mount.
// Housing numbers are serialized. Keep this order independent of the LCD picker.
public sealed class SWScreenFit
{
	public const int Auto=500, Landscape=502, Large=505, Last=522, Monitor=523, LastLcd=534;
	static readonly string[] Keys="wide square wide tall small big pcb_0 pcb_1 pcb_2 pcb_3 pcb_4 pcb_5 pcb_6 pcb_7 pcb_8 pcb2_1 pcb2_2 pcb2_3 pcb2_4 pcb2_5 pcb2_6 pcb2_7 pcb2_8 monitor scope receiver receiver2 radio keypad printer lcd1 lcd2 lcd3 lcd5 lcd4".Split(' ');
	static readonly SWLcdCase[] Housings=IndexCases();
	static SWLcdCase[] IndexCases()
	{
		var all=SWLcdCases.All();
		var cases=Keys.Select(key=>all.First(c=>c.Key==key)).ToList();
		SWRTCases.Append(cases);
		return cases.ToArray();
	}
	public static bool Known( int id ) => id>=Auto && id<Auto+Housings.Length;
	public static SWLcdCase Body( int id ) => Housings[id-Auto];
	public static int Preset( SWDevice d )
	{
		if ( d is SWConsole || d is SWDigital || d is SWTablet ) return Auto;
		if ( d is SWClock && d.Display.IsValid() && d.GetComponentInChildren<SWCounter>().IsValid() ) return Auto;
		if ( d is SWRenderScreen ) return Large;
		if ( d is SWScreen || d is SWInteractiveProp ) return Landscape;
		if ( d is SWTextScreen || d is SWGraphics ) return Large;
		if ( d is SWLcd || d is SWScope ) return Monitor;
		return 0;
	}

	public SWLcdCase Housing;
	public Vector3 Scale=Vector3.One;
	public Vector3 Size => Housing.Size*Scale;
	public Vector3 Center => Housing.Center*Scale;
	public Vector2 Opening => new Vector2(Housing.Height*Scale.x,Housing.Width*Scale.y);
	public Vector2 Face;
	Vector2 _labelArea;
	public static SWScreenFit Fixed( int id )
	{
		var fit=new SWScreenFit();
		fit.Housing=Body(id);
		fit.Face=fit.Opening;
		return fit;
	}
	// Resizable tools choose a design, never a nominal size. Map earlier
	// size-specific settings to the same family when opening a saved build.
	public static int Design( int id )
	{
		if ( !Known(id) || id>Last || id<=503 ) return Auto;
		if ( id<=505 ) return Large;
		return id<=514 ? 508 : 519;
	}
	static SWScreenFit Grid( int id, Vector2 area )
	{
		var fit=Fixed(id);
		fit.Scale=new Vector3(area.x/fit.Housing.Height,area.y/fit.Housing.Width,1);
		fit.Face=area;
		return fit;
	}
	public static SWScreenFit Panel( int id, Vector2 size )
	{
		var fit=Fixed(id);
		fit.Scale=new Vector3(size.x/fit.Housing.Size.x,size.y/fit.Housing.Size.y,1);
		fit.Face=fit.Opening;
		return fit;
	}
	public static SWScreenFit Console( int id, int columns, int rows, int font )
	{
		float f=Math.Clamp(font,8,64)/16f;
		return Grid(id,new Vector2(10.4f*Math.Clamp(rows,1,60)/18,18.5f*Math.Clamp(columns,1,120)/30)*f);
	}
	public static SWScreenFit Digital( int id, int width, int height, SWDigitalAspect aspect, float scale )
	{
		return Grid(id,SWDigital.ActiveSize(width,height,aspect,scale));
	}

	// Reuse the prefab renderers so the live texture, text and wiring survive swaps.
	public void Apply( SWDevice device )
	{
		var box=device.GetComponent<BoxCollider>(true);
		if ( !box.IsValid() ) return;
		box.Scale=Size;
		box.Center=Vector3.Up*(Size.z*0.5f);
		bool grid=device is SWDigital || device is SWConsole;
		foreach ( var part in device.GameObject.Children )
		{
			if ( part.Name=="Stripe" ) part.Enabled=false; // legacy saves
			if ( part.Name=="Case" )
			{
				var renderer=part.GetComponent<ModelRenderer>(true);
				if ( !renderer.IsValid() ) continue;
				// Replace the mesh and scale together. The old, thicker model
				// can otherwise cover the new lens for a frame.
				var model=Model.Load(Housing.Path);
				bool swap=renderer.Model!=model;
				if ( swap ) renderer.Enabled=false;
				renderer.MaterialOverride=null;
				renderer.Tint=Color.White;
				renderer.Model=model;
				Housing.FitModel(renderer,Scale);
				if ( device is SWRenderScreen ) renderer.RenderType=ModelRenderer.ShadowRenderType.Off;
				if ( swap ) renderer.Enabled=true;
			}
			if ( part.Name=="Glass" && device is SWRenderScreen )
			{
				var glass=part.GetComponent<ModelRenderer>(true);
				if ( glass.IsValid() ) glass.RenderType=ModelRenderer.ShadowRenderType.Off;
			}
			if ( part.Name=="Glass" && grid ) { part.Enabled=false; continue; }
			if ( part.Name=="Lens" || part.Name=="Glass" || part.Name=="Surface" )
			{
				if ( part.Name=="Lens" )
				{
					// Older prefabs used a wrapping sampler. Keep an existing live texture copy.
					var lens=part.GetComponent<ModelRenderer>(true);
					bool graphics=device is SWGraphics;
					string shader=device is SWScope ? "shaders/swire_scope.shader" : graphics ? "shaders/swire_graphics.shader" : "shaders/swire_digital.shader";
					if ( lens.IsValid() && lens.MaterialOverride?.ShaderName!=shader )
						lens.MaterialOverride=Material.Load(device is SWScope ? "swire/outputs/scope.vmat" : graphics ? "swire/outputs/graphics.vmat" : "swire/outputs/digital_screen.vmat");
				}
				var area=part.Name=="Glass"?Opening:Face;
				if ( (device is SWConsole || device is SWLcd) && part.Name=="Lens" ) area=new Vector2(area.y,area.x);
				part.LocalPosition=Center-Vector3.Up*0.005f;
				part.LocalScale=new Vector3(area.x,area.y,0.01f)/50;
			}
		}
		if ( device is SWClock )
		{
			ArrangeBoard(device);
			return;
		}
		if ( device.Display.IsValid() )
		{
			device.Display.GameObject.LocalPosition=Center+Vector3.Up*0.01f;
			FitText(device.Display,device is SWLcd);
		}
	}
	// The example circuit shares a single collider. Keep each label in its
	// own quadrant without moving the devices or their wire anchors.
	void ArrangeBoard( SWDevice clock )
	{
		var area=Face;
		_labelArea=area*0.46f;
		var counter=clock.GetComponentInChildren<SWCounter>();
		var total=clock.GetComponentInChildren<SWScreen>();
		var lamp=clock.GetComponentInChildren<SWIndicator>();
		foreach ( var part in new SWDevice[]{counter,total,lamp} )
		{
			if ( !part.IsValid() ) continue;
			foreach ( var child in part.GameObject.Children )
				if ( child.Name=="Case" || child.Name=="Glass" || child.Name=="Stripe" ) child.Enabled=false;
		}
		foreach ( var part in new SWDevice[]{clock,counter,total} )
		{
			if ( !part.IsValid() || !part.Display.IsValid() ) continue;
			part.ScreenFace=this;
			var offset=part==clock?Vector3.Zero:part.LocalPosition;
			var center=new Vector3(part==total?area.x:-area.x,part==clock?area.y:-area.y,0)*0.25f;
			part.Display.LocalPosition=Center+center-offset+Vector3.Up*0.01f;
			FitText(part.Display,false);
		}
		if ( lamp.IsValid() && lamp.Lens.IsValid() )
		{
			lamp.Lens.LocalPosition=Center+new Vector3(area.x*0.25f,area.y*0.25f,0.01f)-lamp.LocalPosition;
			lamp.Lens.LocalScale=new Vector3(area.x*0.40f,area.y*0.40f,0.01f)/50;
		}
	}
	public void FitText( TextRenderer display, bool lcd )
	{
		// Measure the renderer's actual font, line spacing and padded LCD rows.
		// The measurement rectangle covers even 128 explicit line breaks.
		var bounds=Graphics.MeasureText(new Rect(0,0,16384,16384),display.TextScope,TextFlag.Center);
		var area=_labelArea.x>0 ? _labelArea : Face;
		float fit=MathF.Min(area.x/MathF.Max(1,bounds.Height),area.y/MathF.Max(1,bounds.Width));
		// Keep short messages readable without making one letter fill the entire screen.
		display.Scale=0.94f*MathF.Min(fit,area.x/(lcd?60f:250f));
	}
}
