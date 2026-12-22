public sealed class SWGlassRow : Sandbox.UI.Panel
{
	public SWGlassNode Node;
	public Action Press,Release,Context;
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		if ( e.Button=="mouseleft" ) Press();
	}
	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		if ( e.Button=="mouseleft" ) Release();
	}
	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e ) { Context(); }
}

public sealed class SWGlassEditor : SWGlassEdit
{
	SWPlaceMultiSegmentLcd _tool;
	SWGlassLibrary Library => _tool.Library;
	GameObject _window;
	Sandbox.UI.Panel _root,_tabs,_files,_properties,_tree,_left,_right,_bar,_test;
	Sandbox.UI.TextEntry _name,_search;
	Sandbox.UI.Label _notice,_status;
	SWGlassCanvas _canvas;
	string _filter="",_confirm="";
	bool _focus;
	int _resetScroll;
	float _propertyScroll;
	int _restoreProperties;
	float _next;
	string _live;
	public bool Visible => _window.IsValid();
	Sandbox.UI.Panel Row( Sandbox.UI.Panel parent, string css )
	{
		var p=parent.AddChild<Sandbox.UI.Panel>(); p.Classes=css; return p;
	}
	Sandbox.UI.Label Label( Sandbox.UI.Panel parent, string text, string css="label" )
	{
		var p=parent.AddChild<Sandbox.UI.Label>(); p.Classes=css; p.Text=text; return p;
	}
	SW2Action Button( Sandbox.UI.Panel parent, string text, Action run, bool active=false )
	{
		var b=parent.AddChild<SW2Action>(); b.Classes=active?"btn current":"btn"; b.Text=text; b.Run=run;
		return b;
	}
	Sandbox.UI.TextEntry Entry( Sandbox.UI.Panel row, string value, Action<string> run )
	{
		var field=row.AddChild<Sandbox.UI.TextEntry>();
		field.Classes="field"; field.Multiline=false; field.AcceptsFocus=true;
		field.MaxLength=80; field.AllowEmojiReplace=false; field.Text=value;
		if ( run!=null ) field.AddEventListener("onsubmit",()=>run(field.Text));
		return field;
	}
	void Field( string name, string value, Action<string> apply )
	{
		var row=Row(_properties,"row");
		Label(row,name,"key");
		Entry(row,value,apply);
	}
	void Number( string title, float value, Action<float> set )
	{
		Field(title,value.ToString(),s=>{
			if ( !float.TryParse(s,out float x) || !float.IsFinite(x) ) { Message("Enter a finite number"); return; }
			set(x); Commit();
		});
	}
	void Whole( string title, int value, Action<int> set )
	{
		Field(title,value.ToString(),s=>{
			if ( !int.TryParse(s,out int x) ) { Message("Enter a whole number"); return; }
			set(x); Commit();
		});
	}
	void ColorField( string title, string color, Action<string> set )
	{
		Field(title,color,s=>{ set(s); Commit(); });
		var row=Row(_properties,"row");
		foreach ( string hex in new string[]{"#2d5b2dff","#111922ff","#f4f4ffff","#fa4343ff","#ffbd42ff","#35f299ff","#36c4ffff","#bb84ffff"} )
		{
			string choice=hex;
			var b=Button(row," ",()=>{ set(choice); Commit(); });
			b.Style.Set("width:24px; height:21px; background-color:"+choice.Substring(0,7)+";");
		}
		var picker=Row(_properties,"row");
		var fields=new List<Sandbox.UI.TextEntry>();
		for ( int i=0;i<4;i++ )
		{
			var c=Color.Parse(color).Value;
			float channel=i==0?c.r:i==1?c.g:i==2?c.b:c.a;
			var field=Entry(picker,MathF.Round(255*channel).ToString(),null);
			field.Style.Set("width:40px; min-width:32px;"); field.Tooltip=new string[]{"Red","Green","Blue","Alpha"}[i];
			fields.Add(field);
		}
		Button(picker,"RGBA",()=>{
			string hex="#";
			foreach ( var f in fields )
			{
				if ( !int.TryParse(f.Text,out int v) || v<0 || v>255 ) { Message("Use 0–255 per channel"); return; }
				hex+=v.ToString("x2");
			}
			set(hex); Commit();
		});
	}
	public void Message( string text ) { if ( Visible ) { _notice.Text=text; TabBar(); } }
	public void Open( SWPlaceMultiSegmentLcd tool )
	{
		if ( Visible ) return;
		_tool=tool;
		Library.Restore();
		_window=new GameObject(true,"Multi-segment LCD editor");
		_window.NetworkMode=NetworkMode.Never; _window.Flags=GameObjectFlags.Hidden|GameObjectFlags.NotSaved;
		var screen=_window.AddComponent<ScreenPanel>(); screen.ZIndex=210; screen.AutoScreenScale=true;
		var host=screen.GetPanel();
		host.StyleSheet.AddInline(Sheet,"swire/lcd/editor");
		_root=Row(host,"swglass column");
		_root.AcceptsFocus=true; _root.FocusOnClick=true;
		var bar=Row(_root,"row top");
		Label(bar,"LCD","brand");
		Button(bar,"New",()=>Example("Blank"));
		Button(bar,"Save",()=>Save(false,false));
		Button(bar,"Save as",()=>Save(true,false));
		Button(bar,"Save and exit",()=>Save(false,true));
		Button(bar,"Undo",()=>History(false));
		Button(bar,"Redo",()=>History(true));
		_bar=Row(bar,"row expand");
		Button(bar,"Upload",()=>_tool.Upload(Tab.Target),true);
		Button(bar,"Place",()=>{ Close(); _tool.Notify("Left-click to place. Shift + click to place on another LCD."); });
		Button(bar,"Close  Esc",()=>Close());
		_tabs=Row(_root,"tabs");
		var main=Row(_root,"expand");
		_left=Row(main,"column side");
		Label(_left,"Layout name","heading");
		_name=Entry(_left,"",null); _name.Style.Set("flex-grow:0; height:25px;"); _name.Placeholder="Folder / layout name";
		Row(_left,"separator");
		Label(_left,"Library","heading");
		_search=Entry(_left,"",null); _search.Style.Set("flex-grow:0; height:25px;"); _search.Placeholder="Search library";
		_files=Row(_left,"column scroll expand");
		var grip=main.AddChild<SW2Divider>(); grip.Classes="grip";
		grip.Adjust=delta=>{ Library.Left=Math.Clamp(Library.Left+delta,160,430); Resize(); };
		var area=Row(main,"column expand");
		_test=Row(area,"row wrap");
		_canvas=area.AddChild<SWGlassCanvas>();
		_canvas.Edit=this; _canvas.Context=(node,at)=>Context(node,at); _canvas.Body=SWLcdCase.Find(tool.CaseKey);
		_canvas.Classes="canvas expand"; _canvas.AcceptsFocus=true; _canvas.FocusOnClick=true;
		_status=Label(area,"Click a shape to inspect its address.","heading"); _canvas.Status=_status;
		_notice=Label(area,"","note");
		var divider=main.AddChild<SW2Divider>(); divider.Classes="grip";
		divider.Adjust=delta=>{ Library.Right=Math.Clamp(Library.Right-delta,265,520); Resize(); };
		_right=Row(main,"column side");
		Label(_right,"Display order","heading");
		_tree=Row(_right,"column scroll tree");
		// Leave held rows in control of the gesture. Wheel and edge scrolling still apply.
		_tree.CanDragScroll=false;
		_properties=Row(_right,"column scroll expand");
		Resize(); Files(); Switch(Library.Active); _resetScroll=4;
	}
	void Resize()
	{
		_left.Style.Width=Library.Left; _right.Style.Width=Library.Right;
	}
	public void Close()
	{
		if ( !Visible ) return;
		Library.Recover();
		_window.Destroy(); _window=null; _tool.Closed();
	}
	public void Tick()
	{
		if ( !Visible || SpawnMenuHost.IsOpen ) return;
		if ( Input.EscapePressed )
		{
			Input.EscapePressed=false;
			if ( _menu.IsValid() ) HideMenu();
			else if ( _held!=null ) { _held.RemoveClass("moving"); _held=null; ResetDrop(); }
			else Close();
			return;
		}
		if ( _held!=null ) TrackOrder(_tree.MousePosition,Time.Delta);
		if ( _resetScroll>0 ) { _resetScroll--; _tree.ScrollOffset=Vector2.Zero; }
		if ( _restoreProperties>0 )
		{
			_properties.ScrollOffset=new Vector2(0,MathF.Min(_propertyScroll,_properties.ScrollSize.y));
			_restoreProperties--;
		}
		if ( _focus ) { _focus=false; _canvas.Focus(); }
		if ( _filter!=_search.Text ) { _filter=_search.Text; Files(); }
		if ( Time.Now<_next ) return;
		_next=Time.Now+0.12f;
		if ( Mode=="Live" )
		{
			if ( !Tab.Target.IsValid() || Tab.Target.Revision!=Tab.Revision ) { Mode="Design"; Changed("Download the current panel again"); }
			else if ( _live!=Tab.Target.Snapshot )
			{
				_live=Tab.Target.Snapshot;
				_canvas.Dirty=true; _status.Text="Live   ·   Cell "+Cell+" = "+Tab.Target.Live(Cell);
			}
		}
	}
	void Switch( SWGlassTab tab )
	{
		Library.Active=tab; Tab=tab; Mode="Design"; _confirm="";
		_name.Text=tab.Name==""?Doc.Root.Name:tab.Name;
		Select(Doc.Root);
		Changed("Right-click to create. C repeats the last drawing tool. Enter applies a field.");
	}
	void Example( string name )
	{
		if ( Library.Example(name) ) Switch(Library.Active); else Message(Library.Notice);
	}
	void OpenFile( string path )
	{
		if ( !Library.Files.ContainsKey(path) ) { Message("Choose a saved layout"); return; }
		if ( Library.Open(Library.Files[path],path) ) Switch(Library.Active); else Message(Library.Notice);
	}
	void Files()
	{
		_files.DeleteChildren(true);
		Label(_files,"Examples","heading");
		foreach ( string example in SWGlass.Examples() )
		{
			string name=example;
			if ( name.ToLower().Contains(_filter.ToLower()) ) Button(_files,name,()=>Example(name));
		}
		Label(_files,"My layouts","heading");
		string folder="";
		foreach ( string item in Library.Files.Keys.OrderBy(x=>x) )
		{
			string path=item;
			if ( !path.ToLower().Contains(_filter.ToLower()) ) continue;
			int split=path.LastIndexOf('/');
			string group=split<0?"":path.Substring(0,split);
			if ( folder!=group ) { folder=group; Label(_files,group,"heading"); }
			var row=Row(_files,"row");
			var file=Button(row,path.Substring(split+1),()=>OpenFile(path));
			file.AddClass("filename"); file.Tooltip=path;
			file.Context=()=>FileMenu(path,false);
			var more=Button(row,"…",file.Context);
			more.AddClass("more"); more.Tooltip="Layout options";
		}
	}
	void FileMenu( string path, bool confirm )
	{
		BeginMenu();
		Label(_menu,path,"heading filename-title").Tooltip=path;
		if ( confirm )
		{
			Command("Cancel",()=>{});
			Command("Confirm delete",()=>{
				_confirm="";
				if ( Library.DeleteLayout(path) ) Files();
				Message(Library.Notice);
			}).AddClass("danger");
		}
		else
		{
			if ( Tab.Name==path ) Command("Reload saved version",()=>Reload());
			Command("Delete layout…",()=>FileMenu(path,true)).AddClass("danger");
		}
		PlaceMenu();
	}
	void Save( bool saveAs, bool exit )
	{
		string name=saveAs || Tab.Name==""?_name.Text:Tab.Name;
		bool saved=Library.Save(name,_confirm=="save"+name);
		_confirm=saved?"":"save"+name;
		Message(Library.Notice);
		if ( !saved ) return;
		Files();
		if ( Game.IsPlaying && _tool.Player.IsValid() && !Library.Transient ) Sound.Play("sounds/ui/ui.weapon.switch.sound",_tool.Player.EyeTransform.Position);
		if ( exit ) Close();
	}
	void Reload()
	{
		if ( !Library.Files.ContainsKey(Tab.Name) ) { Message("Save this layout first"); return; }
		if ( Tab.Dirty && _confirm!="reload" ) { _confirm="reload"; Message("Reload again to discard changes"); return; }
		if ( Tab.Load(Library.Files[Tab.Name]) ) { Tab.Saved=Tab.Data; Tab.Undo.Clear(); Tab.Redo.Clear(); Switch(Tab); }
	}
	void CloseTab( SWGlassTab tab )
	{
		if ( tab.Dirty && _confirm!="close"+Library.Tabs.IndexOf(tab) )
		{ _confirm="close"+Library.Tabs.IndexOf(tab); Message("Close this tab again to discard unsaved changes"); return; }
		Library.Tabs.Remove(tab);
		if ( Library.Tabs.Count==0 ) Example("Blank");
		else Switch(Tab==tab?Library.Tabs[0]:Tab);
	}
	void TabBar()
	{
		_tabs.DeleteChildren(true);
		foreach ( var item in Library.Tabs )
		{
			var tab=item;
			Button(_tabs,(tab.Name==""?tab.Doc.Root.Name:tab.Name)+(tab.Dirty?" *":"")+(tab.Pending?" ↑":""),()=>Switch(tab),tab==Tab);
			Button(_tabs,"×",()=>CloseTab(tab));
		}
	}
	void SetMode( string mode )
	{
		if ( mode=="Live" && (!Tab.Target.IsValid() || Tab.Target.Revision!=Tab.Revision || Tab.Pending) )
		{ Message("Download a current layout or upload changes first"); return; }
		Mode=mode; Changed(mode=="Test"?"Local test bytes never reach a wired panel.":"");
	}
	void Tools()
	{
		_bar.DeleteChildren(true);
		Button(_bar,"Design",()=>SetMode("Design"),Mode=="Design");
		Button(_bar,"Test",()=>SetMode("Test"),Mode=="Test");
		if ( Tab.Target.IsValid() ) Button(_bar,"Live",()=>SetMode("Live"),Mode=="Live");
		_test.DeleteChildren(true);
		if ( Mode=="Design" )
		{
			Button(_test,"Fit glass",()=>_canvas.Fit(false));
			Button(_test,"Fit selection",()=>_canvas.Fit(true));
			Button(_test,"Grid",()=>{ _canvas.Grid=!_canvas.Grid; Changed(""); },_canvas.Grid);
		}
		else
		{
			Label(_test,"Cell");
			Entry(_test,Cell.ToString(),s=>{ if ( int.TryParse(s,out int x) ) { Cell=Math.Clamp(x,0,4095); Changed(""); } }).Style.Set("width:62px; flex-grow:0;");
			if ( Mode=="Live" ) { Label(_test,"Read only"); return; }
			Label(_test,"Byte");
			Entry(_test,Tab.Value(Cell).ToString(),s=>{ if ( int.TryParse(s,out int x) ) { Tab.Bytes[Cell]=Math.Clamp(x,0,255); Changed(""); } }).Style.Set("width:64px; flex-grow:0;");
			Button(_test,"Previous bit",()=>StepBit(-1)); Button(_test,"Next bit",()=>StepBit(1));
			Button(_test,"All on",()=>{ foreach ( int b in Plan.Driven.Keys ) Tab.Bytes[b>>3]=255; Changed(""); });
			Button(_test,"Clear",()=>{ Tab.Bytes.Clear(); Changed(""); });
		}
	}
	void HideMenu()
	{
		if ( _menu.IsValid() ) _menu.Delete(true);
		if ( _shade.IsValid() ) _shade.Delete(true);
		_menu=_shade=null;
	}
	SW2Action Command( string text, Action run )
	{
		return Button(_menu,text,()=>{ HideMenu(); run(); });
	}
	void Context( SWGlassNode node, Vector2 at, bool fromTree=false )
	{
		if ( Mode!="Design" ) return;
		if ( !Selection.Contains(node) ) Select(node);
		Changed("");
		BeginMenu();
		if ( Selected!=Doc.Root )
		{
			Command("Copy",()=>Copy(fromTree?Plan.Frames[Selected.Id].P:at));
			if ( Selected.Branch ) Command("Ungroup",()=>Ungroup());
		}
		Command("Paste",()=>Paste(at));
		if ( Selected!=Doc.Root ) Command("Delete",()=>Delete(false));
		Label(_menu,"Create","heading");
		foreach ( string type in new string[]{"Polygon","Matrix","Group","Union","Offset","Align"} )
		{
			string kind=type;
			Command(kind,()=>Add(kind,at));
		}
		PlaceMenu();
	}
	void BeginMenu()
	{
		HideMenu();
		var shade=Button(_root,"",()=>HideMenu());
		shade.Classes="shade"; shade.Context=()=>HideMenu(); _shade=shade;
		_menu=Row(_root,"column popup scroll");
	}
	void PlaceMenu()
	{
		float scale=_root.ScaleFromScreen;
		var pos=_root.MousePosition*scale;
		float h=MathF.Min(_root.Box.Rect.Height*scale-8,12+_menu.ChildrenCount*26);
		_menu.Style.Height=h;
		_menu.Style.Left=Math.Clamp(pos.x,0f,MathF.Max(0,_root.Box.Rect.Width*scale-182));
		_menu.Style.Top=Math.Clamp(pos.y,0f,MathF.Max(0,_root.Box.Rect.Height*scale-h-4));
	}
	Sandbox.UI.Panel _menu,_shade;
	List<SWGlassRow> _rows=new List<SWGlassRow>();
	SWGlassRow _held,_target;
	SWGlassNode _dest;
	Vector2 _press;
	int _slot;
	bool _moving;
	void ResetDrop()
	{
		if ( _target!=null )
		{
			_status.Text="Drag to a row edge to reorder or onto a group to nest.";
			_target.RemoveClass("before"); _target.RemoveClass("after"); _target.RemoveClass("inside");
		}
		_target=null; _dest=null;
	}
	public void TrackOrder( Vector2 p, float elapsed )
	{
		if ( _held==null || Mode!="Design" || _held.Node==Doc.Root ) return;
		float scale=_tree.ScaleFromScreen;
		if ( !_moving && (p-_press).Length*scale<4 ) return;
		_moving=true;
		_held.AddClass("moving");
		ResetDrop();
		var view=_tree.Box.Rect;
		if ( p.x<0 || p.x>view.Width || p.y< -24/scale || p.y>view.Height+24/scale ) return;
		float edge=28/scale;
		if ( elapsed>0 && (p.y<edge || p.y>view.Height-edge) )
		{
			float speed=Math.Clamp(p.y<edge?p.y/edge-1:1-(view.Height-p.y)/edge,-1f,1f);
			float y=Math.Clamp(_tree.ScrollOffset.y+speed*420*elapsed/scale,0f,MathF.Max(0,_tree.ScrollSize.y));
			_tree.ScrollOffset=new Vector2(0,y);
		}
		float cursor=view.Top+Math.Clamp(p.y,0f,view.Height);
		foreach ( var row in _rows )
		{
			var rect=row.Box.Rect;
			if ( cursor>rect.Bottom+1/scale && row!=_rows[_rows.Count-1] ) continue;
			var n=row.Node;
			float fraction=(cursor-rect.Top)/MathF.Max(1,rect.Height);
			bool inside=n==Doc.Root || n.Branch && fraction>=0.25f && fraction<=0.75f;
			bool after=!inside && fraction>0.5f;
			// A line directly below an expanded branch precedes its first child.
			// To drop outside a branch, aim left of its last child's indent.
			bool first=after && n.Children.Count>0;
			var dest=inside || first?n:Parent(n);
			float left=rect.Left;
			while ( after && !first && dest!=Doc.Root && dest.Children[dest.Children.Count-1]==n &&
				p.x+view.Left<left )
			{
				n=dest; dest=Parent(n);
				left-=11/scale;
			}
			if ( n==_held.Node || Find(_held.Node,dest.Id)!=null ) return;
			_target=row; _dest=dest;
			_slot=first || n==Doc.Root && fraction<0.5f?0:inside?n.Children.Count:dest.Children.IndexOf(n)+(after?1:0);
			row.AddClass(inside?"inside":after?"after":"before");
			string where=inside || first?(_slot==0?"First in ":"Last in "):after?"After ":"Before ";
			_status.Text=_held.Node.Name+"   →   "+where+n.Name;
			return;
		}
	}
	public void ReleaseOrder( SWGlassRow row, Vector2 p )
	{
		if ( _held!=row ) return;
		TrackOrder(p,0);
		var dest=_dest;
		ResetDrop();
		_held=null;
		if ( _moving && dest==null ) { row.RemoveClass("moving"); _canvas.Dirty=true; return; }
		Select(row.Node);
		if ( _moving ) MoveInto(dest,_slot);
		else Changed("");
	}
	void Tree( SWGlassNode n, int depth )
	{
		int i=Plan.First[n.Id],end=Plan.End[n.Id];
		string range="";
		if ( end>i )
		{
			int a=Plan.Shapes[i].Bit,b=Plan.Shapes[end-1].Bit;
			range="   "+(a>>3)+"."+(a&7)+(a==b?"":" – "+(b>>3)+"."+(b&7));
		}
		else if ( n.Kind=="Align" || n.Kind=="Offset" ) range="   "+n.Bits+" bits";
		var row=_tree.AddChild<SWGlassRow>(); _rows.Add(row);
		row.Node=n; row.Classes=Selection.Contains(n)?"item current":"item";
		row.Style.MarginLeft=depth*11;
		row.Tooltip=n.Kind+"   "+n.Name+range;
		Label(row,n.Branch?"▾":"⠿","handle");
		Label(row,n.Name,"expand");
		Label(row,range,"address");
		row.Press=()=>{ _held=row; _press=_tree.MousePosition; _moving=false; };
		row.Release=()=>ReleaseOrder(row,_tree.MousePosition);
		row.Context=()=>Context(n,_canvas.Center,true);
		foreach ( var child in n.Children ) Tree(child,depth+1);
	}
	void Properties()
	{
		// Rebuilt text entries can scroll their parent during layout. Keep the
		// offset through the first layouts, clamped to the new form's range.
		if ( _restoreProperties==0 ) _propertyScroll=MathF.Max(0,_properties.ScrollOffset.y);
		_restoreProperties=3;
		_properties.DeleteChildren(true);
		var n=Selected;
		Label(_properties,n.Name+"   ·   "+n.Kind,"heading");
		if ( Bit>=0 && Plan.Driven.ContainsKey(Bit) )
			Label(_properties,Plan.Driven[Bit][0].Address+"    ×"+Plan.Driven[Bit].Count,"cell-info");
		if ( Mode!="Design" ) { Label(_properties,Plan.Cells+" cells  ·  "+Plan.Shapes.Count+" shapes"); return; }
		Field("Name",n.Name,s=>{ n.Name=s; Commit(); });
		Number("Position X",n.X,x=>n.X=x); Number("Position Y",n.Y,x=>n.Y=x);
		if ( n.Kind=="Polygon" )
		{
			Label(_properties,"Click an edge to add a vertex. Drag a dot to move it.","note");
			if ( Vertex>=0 && Vertex<n.Points.Count )
			{
				int i=Vertex;
				Number("Vertex X",n.Points[i].x,x=>n.Points[i]=new Vector2(x,n.Points[i].y));
				Number("Vertex Y",n.Points[i].y,x=>n.Points[i]=new Vector2(n.Points[i].x,x));
				Button(_properties,"Remove vertex",()=>Delete(true));
			}
		}
		if ( n.Kind=="Matrix" )
		{
			Whole("Columns",n.Columns,x=>n.Columns=x); Whole("Rows",n.Rows,x=>n.Rows=x);
			Number("Pitch X",n.PitchX,x=>n.PitchX=x); Number("Pitch Y",n.PitchY,x=>n.PitchY=x);
			Number("Cell width",n.Width,x=>n.Width=x); Number("Cell height",n.Height,x=>n.Height=x);
		}
		if ( n.Kind=="Align" || n.Kind=="Offset" ) Whole("Bits",n.Bits,x=>n.Bits=x);
		else
		{
			Number("Rotation °",n.Rotation,x=>n.Rotation=x);
			Number("Shear X",n.ShearX,x=>n.ShearX=x); Number("Shear Y",n.ShearY,x=>n.ShearY=x);
			Button(_properties,n.Ink==""?"Override ink":"Inherit ink",()=>{ n.Ink=n.Ink==""?Doc.Ink:""; Commit(); });
			if ( n.Ink!="" ) ColorField("Override",n.Ink,s=>n.Ink=s);
		}
		Label(_properties,"Glass and address order","heading");
		var order=Row(_properties,"row wrap");
		Button(order,"Low bit first",()=>{ Doc.Xor=0; Commit(); },Doc.Xor==0);
		Button(order,"High bit first",()=>{ Doc.Xor=7; Commit(); },Doc.Xor==7);
		Whole("Custom XOR",Doc.Xor,x=>Doc.Xor=x);
		var snap=Row(_properties,"row");
		foreach ( int value in new int[]{0,1,4,8,16,32} )
		{
			int step=value; Button(snap,step==0?"Off":step.ToString(),()=>{ Tab.Snap=step; Changed(""); },Tab.Snap==step);
		}
		Number("Snap step",Tab.Snap,x=>Tab.Snap=Math.Clamp(x,0,128));
		Number("Min X",Doc.MinX,x=>Doc.MinX=x); Number("Max X",Doc.MaxX,x=>Doc.MaxX=x);
		Number("Min Y",Doc.MinY,x=>Doc.MinY=x); Number("Max Y",Doc.MaxY,x=>Doc.MaxY=x);
		Button(_properties,Doc.Fit?"Keep proportions":"Fill glass",()=>{ Doc.Fit=!Doc.Fit; Commit(); });
		ColorField("Face",Doc.Face,s=>Doc.Face=s);
		ColorField("Ink",Doc.Ink,s=>Doc.Ink=s);
		Button(_properties,"Classic green",()=>{ Doc.Face="#94b20fff"; Doc.Ink="#2d5b2dff"; Commit(); });
	}
	public override void Changed( string message )
	{
		if ( !Visible ) return;
		_confirm=""; _focus=true; _live=null;
		_canvas.Dirty=true;
		HideMenu(); _held=null; ResetDrop(); _rows.Clear();
		_tree.DeleteChildren(true); Tree(Doc.Root,0);
		Tools(); Properties();
		Message(message==""?"* unsaved    ↑ not uploaded    ·    Right-click for options, right-drag to pan, wheel to zoom":message);
		if ( Mode=="Design" ) Library.Recover();
	}
	const string Sheet="""
	.swglass { flex-direction:column; width:100%; height:100%; background-color:#101a27; color:#e4f0fa; font-family:Poppins; font-size:13px; padding:4px; pointer-events:all; }
	.swglass .column { flex-direction:column; }
	.swglass .row { align-items:center; flex-shrink:0; gap:2px; margin-bottom:1px; }
	.swglass .wrap { flex-wrap:wrap; }
	.swglass .expand { flex-grow:1; flex-basis:0; min-height:0; min-width:0; }
	.swglass .top { background-color:#192e40; padding:4px; }
	.swglass .brand { font-size:18px; color:#74edd1; font-weight:bold; padding:0 12px; }
	.swglass .tabs { height:30px; overflow-x:scroll; flex-shrink:0; margin-bottom:3px; }
	.swglass .btn { flex-shrink:0; padding:2px 6px; height:23px; background-color:#253d54; color:#e4f0fa; border-radius:4px; cursor:pointer; pointer-events:all; margin:1px; white-space:nowrap; }
	.swglass .btn:hover { background-color:#34658a; }
	.swglass .current { background-color:#14766c; color:white; }
	.swglass .grip { width:8px; flex-shrink:0; cursor:ew-resize; }
	.swglass .grip:hover { background-color:#339486; }
	.swglass .side { padding:5px; background-color:#17293b; flex-shrink:0; }
	.swglass .separator { height:1px; margin:9px 3px 4px; background-color:#36526a; flex-shrink:0; }
	.swglass .filename { flex-grow:1; flex-basis:0; min-width:0; overflow:hidden; }
	.swglass .filename-title { white-space:nowrap; overflow:hidden; }
	.swglass .more { width:26px; text-align:center; }
	.swglass .danger { color:#ffb6b0; }
	.swglass .danger:hover { color:white; background-color:#993f47; }
	.swglass .heading { padding:3px 4px; color:#80e7d2; font-weight:bold; flex-shrink:0; }
	.swglass .label { padding:4px; }
	.swglass .cell-info { padding:2px 4px; flex-shrink:0; white-space:normal; }
	.swglass .key { width:98px; }
	.swglass .note { white-space:normal; padding:4px; color:#ffd18d; flex-shrink:0; }
	.swglass .scroll { overflow-y:scroll; overflow-x:hidden; }
	.swglass .tree { height:32%; flex-shrink:0; }
	.swglass .item { height:23px; margin-bottom:2px; flex-shrink:0; align-items:center; background-color:#233c52; border-radius:3px; border:2px solid transparent; cursor:pointer; pointer-events:all; }
	.swglass .item label { pointer-events:none; white-space:nowrap; overflow:hidden; }
	.swglass .handle { width:20px; text-align:center; color:#88b9d1; }
	.swglass .address { font-size:11px; color:#c1dfef; padding-right:4px; }
	.swglass .item:hover { background-color:#345675; }
	.swglass .item.current { background-color:#11685f; }
	.swglass .item.moving { opacity:0.5; }
	.swglass .item.before { border-top:2px solid #65ffdd; }
	.swglass .item.after { border-bottom:2px solid #65ffdd; }
	.swglass .item.inside { border:2px solid #65ffdd; background-color:#226558; }
	.swglass .shade { position:absolute; left:0; right:0; top:0; bottom:0; z-index:20; pointer-events:all; }
	.swglass .popup { position:absolute; z-index:21; width:180px; background-color:#15283a; padding:5px; border:1px solid #507187; border-radius:5px; pointer-events:all; }
	.swglass .field { flex-grow:1; min-width:40px; flex-shrink:1; background-color:#0d1926; color:white; height:23px; min-height:23px; font-size:13px; padding:1px 5px; pointer-events:all; margin:1px; }
	.swglass .field:focus { background-color:#234561; }
	.swglass .canvas { position:relative; background-color:#0a111c; overflow:hidden; pointer-events:all; }
	""";
}
