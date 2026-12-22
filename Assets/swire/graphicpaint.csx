// SVG is generated locally from bounded geometry. Wire text is emitted only
// as numeric character references. Never accept a path or markup from a chip.
public sealed class SWGraphicPaint
{
	public static readonly string[] Fonts = "Inconsolata|Arial|Verdana|Tahoma|Roboto|Consolas|DejaVu Sans|Times New Roman".Split('|');
	public static readonly string[] Materials = " |wiremodels/expression_2_exprssn.png|wiremodels/bull_gates_standard_gate.png".Split('|');
	public static string Header( Vector2 min, Vector2 max )
	{
		var data=new char[4];
		data[0]=(char)(10000+(int)min.x); data[1]=(char)(10000+(int)min.y);
		data[2]=(char)(10000+(int)max.x); data[3]=(char)(10000+(int)max.y);
		return new string(data);
	}
	static string N( float n ) => Math.Clamp(n,-32768f,32768f).ToString("0.###").Replace(",",".");
	static string Escape( string text )
	{
		var parts=new List<string>();
		for ( int i=0; i<text.Length; i++ )
		{
			int c=text[i];
			if ( char.IsSurrogatePair(text,i) ) { c=char.ConvertToUtf32(text,i); i++; }
			else if ( c<32 || (c>=55296 && c<=57343) || c>=65534 ) c=32;
			parts.Add("&#"+c+";");
		}
		return string.Join("",parts);
	}
	static string Text( SWFigure f )
	{
		int size=Math.Clamp(f.Stroke,1,128);
		int columns=f.Kind==13 ? 256 : Math.Clamp((int)(MathF.Abs(f.Size.x)/(size*0.6f)),1,256);
		int limit=f.Kind==13 ? 1 : Math.Clamp((int)(MathF.Abs(f.Size.y)/size),1,32);
		var lines=new List<string>();
		foreach ( var raw in f.Text.Split('\n') )
		{
			string line=raw;
			while ( line.Length>columns && lines.Count<limit )
			{
				int cut=columns;
				for ( int i=columns; i>0; i-- ) if ( line[i]==' ' ) { cut=i; break; }
				lines.Add(line.Substring(0,cut));
				line=line.Substring(cut).TrimStart();
			}
			if ( lines.Count>=limit ) break;
			lines.Add(line);
		}
		string anchor=f.H==0?"start":(f.H==1?"middle":"end");
		float y=size*(0.8f-lines.Count*f.V*0.5f);
		string font=Fonts[Math.Clamp(f.Font,0,Fonts.Length-1)];
		string body="";
		foreach ( var line in lines )
		{
			body+="<text x='0' y='"+N(y)+"' text-anchor='"+anchor+"' font-family='"+font+"' font-size='"+size+"' xml:space='preserve'>"+Escape(line)+"</text>";
			y+=size;
		}
		return body;
	}
	static string Shape( SWFigure f )
	{
		float w=MathF.Abs(f.Size.x), h=MathF.Abs(f.Size.y);
		if ( f.IsText ) return Text(f);
		if ( f.Kind==7 ) return "<line x1='0' y1='0' x2='"+N(f.Size.x)+"' y2='"+N(f.Size.y)+"'/>";
		if ( f.Polygon || f.Ellipse )
		{
			var points=new List<string>();
			if ( f.Ellipse )
			{
				bool wedge=f.Kind>=11;
				int segments=Math.Clamp(f.Fidelity,3,180);
				if ( wedge ) points.Add("0,0");
				for ( int i=0; i<(wedge?segments+1:segments); i++ )
				{
					float t=(wedge?360-f.Stroke:360)*MathF.PI*i/(180*segments);
					points.Add(N(w*MathF.Cos(t))+","+N(h*MathF.Sin(t)));
				}
			}
			else foreach ( var p in f.Vertices ) points.Add(N(p.x)+","+N(p.y));
			return (f.Kind==10?"<polyline":"<polygon")+" points='"+string.Join(" ",points)+"'/>";
		}
		return "<rect x='"+N(-w/2)+"' y='"+N(-h/2)+"' width='"+N(w)+"' height='"+N(h)+"' rx='"+(f.Kind>=5?f.Radius:0)+"'/>";
	}

	static string ObjectSvg( SWFigure f )
	{
		string rgb="rgb("+(int)f.Color.x+","+(int)f.Color.y+","+(int)f.Color.z+")";
		bool stroke=f.Type.EndsWith("Outline") || f.Kind==7 || f.Kind==10;
		string style=stroke?"fill='none' stroke='"+rgb+"' stroke-width='"+(f.Kind==12?2:f.Stroke)+"' stroke-linejoin='round'":"fill='"+rgb+"'";
		return "<g transform='translate("+N(f.Pos.x)+" "+N(f.Pos.y)+") rotate("+N(-f.Angle)+")' opacity='"+N(f.Alpha/255f)+"' "+style+">"+Shape(f)+"</g>";
	}
	void Flush( Bitmap image, List<string> layers, string transform )
	{
		if ( layers.Count==0 ) return;
		string svg="<svg xmlns='http://www.w3.org/2000/svg' width='"+image.Width+"' height='"+image.Height+"'><g transform='"+transform+"'>"+string.Join("",layers)+"</g></svg>";
		using ( var layer=Bitmap.CreateFromSvgString(svg,image.Width,image.Height,null,null,null) )
			if ( layer!=null ) image.DrawBitmap(layer,new Rect(0,0,image.Width,image.Height));
		layers.Clear();
	}

	Bitmap[] _textures=new Bitmap[3];
	Bitmap Source( SWEgpCanvas screen, SWFigure f )
	{
		if ( f.Material>0 && f.Material<Materials.Length )
		{
			string path=Materials[f.Material];
			if ( _textures[f.Material]==null && FileSystem.Mounted.FileExists(path) )
				_textures[f.Material]=Bitmap.CreateFromBytes(FileSystem.Mounted.ReadAllBytes(path).ToArray());
			return _textures[f.Material];
		}
		if ( !screen.Sources.ContainsKey(f.Id) ) return null;
		var source=screen.Sources[f.Id];
		if ( !source.IsValid() || source==screen.GameObject || source.Scene!=screen.Scene || !screen.SharesOwner(source) ) return null;
		var canvas=source.GetComponent<SWCanvas>();
		if ( canvas.IsValid() ) return canvas.Picture;
		var digital=source.GetComponent<SWDigital>();
		if ( digital.IsValid() ) return digital.Picture;
		var console=source.GetComponent<SWConsole>();
		return console.IsValid()?console.Picture:null;
	}

	// Moving a tracker or changing a label should not rasterize all the other
	// direct layers. Live bitmap sources always refresh, even with identical geometry.
	string[] _layerKeys = new string[SWWorldImage.MaxLayers];
	void WorldLayer( Bitmap image, List<string> layers, string transform, int layer, bool textured )
	{
		string key = _direct && !textured ? transform+string.Join("",layers) : null;
		if ( key==null || key!=_layerKeys[layer] )
		{
			Flush(image,layers,transform);
			_projection.SetLayer(layer,image);
			_layerKeys[layer]=key;
		}
		else layers.Clear();
	}

	static Bitmap Home()
	{
		string teeth="";
		for ( int i=0; i<12; i++ )
			teeth+="<rect x='-20' y='-176' width='40' height='54' rx='5' transform='rotate("+i*30+")'/>";
		string svg="<svg xmlns='http://www.w3.org/2000/svg' width='512' height='512'><g transform='translate(256 256)' fill='#962222'>"+teeth+
			"<circle r='110' stroke='#962222' stroke-width='64' fill='none'/><text y='17' fill='#878787' text-anchor='middle' font-family='Inconsolata' font-size='50'>EGP 3</text></g></svg>";
		return Bitmap.CreateFromSvgString(svg,512,512,null,null,null);
	}

	void Display( SWEgpCanvas screen, Bitmap bitmap, Bitmap image )
	{
		if ( bitmap != null )
		{
			bitmap.Clear(screen is SWGraphics monitor && monitor.Transparent ? Color.Transparent : Color.Black);
			using ( var rotated=image.Rotate(90f) ) bitmap.DrawBitmap(rotated,new Rect(0,0,512,512));
		}
		if ( _hud!=null ) _hud.Update(image);
	}

	public void Draw( SWEgpCanvas screen, Bitmap bitmap )
	{
		string frame=screen.Frame;
		bool world = screen is SWGraphicsEmitter;
		if ( frame=="home" )
		{
			using ( var logo=Home() )
			{
				if ( logo==null ) return;
				if ( !world ) Display(screen,bitmap,logo);
				else
				{
					_projection.SetLayer(0,logo);
					_projection.Trim(1);
					Array.Clear(_layerKeys,0,_layerKeys.Length);
				}
			}
			return;
		}
		if ( frame.Length<4 ) return;
		var min=new Vector2(frame[0]-10000,frame[1]-10000);
		var span=new Vector2(frame[2]-frame[0],frame[3]-frame[1]);
		if ( span.x==0 || span.y==0 ) return;
		var scale=new Vector2(512/span.x,512/span.y);
		int w=512, h=512;
		if ( screen is SWGraphicsHud && _hud!=null )
		{
			w=_hud.Width;
			h=_hud.Height;
			scale*=new Vector2(w,h)/_canvas;
		}
		string transform="scale("+N(scale.x)+" "+N(scale.y)+") translate("+N(-min.x)+" "+N(-min.y)+")";
		var layers=new List<string>();
		using ( var image=new Bitmap(w,h) )
		{
			image.Clear(Color.Transparent);
			int at=4, layer=0;
			bool textured=false;
			for ( int index=0; at<frame.Length && index<SWEgpCanvas.Limit; index++ )
			{
				if ( world && _direct && index>0 && layer<SWWorldImage.MaxLayers-1 )
				{
					WorldLayer(image,layers,transform,layer++,textured);
					image.Clear(Color.Transparent);
					textured=false;
				}
				var f=new SWFigure();
				at=f.Decode(frame,at);
				if ( at<0 ) return;
				if ( f.Alpha==0 || !screen.ProjectChild(f) ) continue;
				var source=Source(screen,f);
				if ( source==null ) { layers.Add(ObjectSvg(f)); continue; }
				textured=true;
				Flush(image,layers,transform);
				var center=(f.Pos-min)*scale;
				int width=Math.Clamp((int)MathF.Abs(f.Size.x*scale.x),1,w);
				int height=Math.Clamp((int)MathF.Abs(f.Size.y*scale.y),1,h);
				using ( var resized=source.Resize(f.Material==0?height:width,f.Material==0?width:height,screen is SWGraphics ? f.Filter>=2 : f.Filter!=0) )
				{
					resized.Tint(new Color(f.Color.x/255f,f.Color.y/255f,f.Color.z/255f,f.Alpha/255f));
					using ( var rotated=resized.Rotate((f.Material==0?-90f:0f)-f.Angle) )
						image.DrawBitmap(rotated,new Rect(center.x-rotated.Width/2f,center.y-rotated.Height/2f,rotated.Width,rotated.Height));
				}
			}
			if ( world )
			{
				WorldLayer(image,layers,transform,layer,textured);
				_projection.Trim(layer+1);
				for ( int i=layer+1; i<_layerKeys.Length; i++ ) _layerKeys[i]=null;
				return;
			}
			Flush(image,layers,transform);
			Display(screen,bitmap,image);
		}
	}
	SWWorldImage _projection = new SWWorldImage();
	bool _direct;
	public bool Projecting => _projection.Valid || _hud != null;
	public bool Projection( SWEgpCanvas screen )
	{
		if ( screen is SWGraphicsHud hud && _canvas!=hud.CanvasSize ) Close();
		bool create = _hud == null;
		if ( screen is SWGraphicsEmitter emitter )
		{
			create = !_projection.Valid || _direct==emitter.UseRenderTarget;
			_direct = !emitter.UseRenderTarget;
			_projection.Place( emitter.Center, emitter.Plane, emitter.Width, SWEmitterOptions.Current().ExtraDistance );
			return create;
		}
		else UpdateHud( screen );
		return create && _hud != null;
	}
	GameObject _panel;
	Texture _hud;
	Vector2 _canvas;
	void Close()
	{
		if ( _panel.IsValid() ) _panel.Destroy();
		_panel=null;
		if ( _hud!=null ) _hud.Dispose();
		_hud=null;
	}
	public void UpdateHud( SWEgpCanvas screen )
	{
		var owner=screen.GetComponentInParent<Ownable>();
		bool visible = screen is SWGraphicsHud hud ? hud.Visible() : screen.Overlay && owner.IsValid() && owner.Owner==Connection.Local;
		if ( !visible || Screen.Width<=0 || Screen.Height<=0 || !Hud.IsVisible(HudElement.ToolInfo) )
		{
			if ( _hud!=null ) Close();
			return;
		}
		if ( _panel.IsValid() ) return;
		Close();
		_panel=new GameObject(true,"Wire graphics HUD");
		_panel.NetworkMode=NetworkMode.Never;
		_panel.Flags=GameObjectFlags.Hidden|GameObjectFlags.NotSaved;
		var image=_panel.AddComponent<ScreenPanel>().GetPanel().AddChild<Sandbox.UI.Image>();
		// The default image style crops a square at the bottom of widescreen views.
		image.Style.Set("position:absolute; left:0; top:0; width:100%; height:100%; pointer-events:none; background-size:100% 100%; background-repeat:no-repeat;");
		_canvas=screen is SWGraphicsHud device ? device.CanvasSize : new Vector2(512,512);
		float factor=MathF.Min(1f,2048f/MathF.Max(1f,MathF.Max(_canvas.x,_canvas.y)));
		_hud=Texture.Create(Math.Max(1,(int)(_canvas.x*factor)),Math.Max(1,(int)(_canvas.y*factor))).WithDynamicUsage().Finish();
		image.Texture=_hud;
		screen.Invalidate();
	}
	public void Release()
	{
		_projection.Close();
		Array.Clear(_layerKeys,0,_layerKeys.Length);
		Close();
		for ( int i=0; i<_textures.Length; i++ )
			if ( _textures[i]!=null ) { _textures[i].Dispose(); _textures[i]=null; }
	}
}
