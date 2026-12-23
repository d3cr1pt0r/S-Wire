public sealed class SWModelTile : Sandbox.UI.Panel
{
	public void Choose()
	{
		var picker = Parent.Parent as SWModelPicker;
		if ( picker != null ) picker.Pick(ModelId,Last);
	}
	public Texture Preview;
	public override void OnDeleted()
	{
		if ( Preview != null ) Preview.Dispose();
		Preview = null;
		base.OnDeleted();
	}
	public int ModelId;
	public int Last;
	protected override void OnClick( Sandbox.UI.MousePanelEvent e ) { Choose(); }
}

public class SWModelPicker : Sandbox.UI.Panel
{
	protected Sandbox.UI.Panel _grid;
	protected Sandbox.UI.Label _title;
	SWPlacement _tool;
	protected int[] _choices;
	int _selected;
	int _first;
	int _last;
	List<SWModelTile> _tabs = new List<SWModelTile>();
	List<SWModelTile> _tiles = new List<SWModelTile>();

	protected void Tab( Sandbox.UI.Panel bar, string name, int first, int last )
	{
		var b = bar.AddChild<SWModelTile>();
		b.Classes = "tab";
		b.ModelId = first;
		b.Last = last;
		b.AddChild<Sandbox.UI.Label>().Text = name;
		_tabs.Add(b);
	}

	protected Sandbox.UI.Panel BuildGrid( SWPlacement tool )
	{
		_tool = tool;
		Classes = "swmodels";
		StyleSheet.AddInline(Sheet,"swire/models");
		_title = AddChild<Sandbox.UI.Label>();
		_title.Classes = "current";
		var bar = AddChild<Sandbox.UI.Panel>();
		bar.Classes = "bar";
		_grid = AddChild<Sandbox.UI.Panel>();
		_grid.Classes = "grid";
		return bar;
	}

	public virtual void Bind( SWPlacement tool )
	{
		var bar = BuildGrid(tool);
		int id = CurrentId();
		if ( SWScreenFit.Known(tool.DefaultHousing) )
		{
			if ( tool.DefaultHousing==SWScreenFit.Auto )
			{
				_choices=new int[]{500,505,508,519};
				Tab(bar,"Models",-2,1);
				SelectModel(id);
				return;
			}
			if ( tool is SWPlaceRtScreen )
			{
				// Keep older housings loadable without listing them in the picker.
				var models=new List<int>();
				for ( int i=535; i<=544; i++ ) models.Add(i);
				for ( int i=501; i<=SWScreenFit.Last; i++ ) models.Add(i);
				_choices=models.ToArray();
				Tab(bar,"Models",-2,1);
				Page(-2,1);
				SelectModel(id);
				return;
			}
			if ( tool is SWPlaceLcd || tool is SWPlaceScope )
			{
				Tab(bar,"Controls",523,529);
				Tab(bar,"Modules",530,534);
			}
			Tab(bar,"Flat panel",501,503);
			Tab(bar,"Framed monitor",504,505);
			Tab(bar,"PCB",506,514);
			Tab(bar,"PCB2",515,522);
			SelectModel(id);
			return;
		}
		_choices = SWModel.Choices( tool );
		if ( _choices != null ) Tab( bar, tool is SWPlaceTurret ? "Gun" : "Models", -2, 1 );
		if ( tool is SWPlaceCdRay || SWModel.Dedicated( tool.DefaultHousing ) ) { Page(-2,1); SelectModel(id); return; }
		if ( tool.DefaultHousing < 100 || tool.DefaultHousing >= 300 )
		{
			if ( tool.DefaultHousing >= 300 ) Tab(bar,"Suggested", -1, 1);
			Tab(bar,"Devices",300,336);
			if ( !tool.IsThruster )
			{
				Tab(bar,"Packages",1,24);
				Tab(bar,"Boards",25,48);
				Tab(bar,"E2",49,66);
				Tab(bar,"Other",67,71);
			}
		}
		else if ( tool.DefaultHousing >= 250 ) Tab(bar,"Dynamic",250,256);
		else
		{
			Tab(bar,"Normal",100,147);
			Tab(bar,"Small",150,197);
			Tab(bar,"Classic",200,229);
			Tab(bar,"Switches",230,232);
		}
		if ( _choices != null && (_choices.Contains(id) || id == tool.DefaultHousing && id >= 300) ) Page(-2,1);
		else if ( tool.DefaultHousing >= 300 && id == tool.DefaultHousing ) Page(-1,1);
		SelectModel(id);
	}

	// Start with a short list of suitable alternatives. Other packages remain available.
	void Suggested( List<int> ids )
	{
		int id = _tool.DefaultHousing;
		ids.Add(id);
		if ( id == 332 || id == 333 ) return;
		if ( id == 320 ) { for ( int i=321; i<=324; i++ ) ids.Add(i); }
		else if ( id == 326 || id == 328 ) { for ( int i=325; i<=331; i++ ) if ( i!=id ) ids.Add(i); }
		else if ( id == 314 ) ids.Add(315);
		else if ( id == 316 || id == 317 ) ids.Add(id == 316 ? 317 : 316);
		else if ( id == 312 || id == 313 || id == 305 || id == 306 )
		{
			if ( id != 312 ) ids.Add(312);
			if ( id != 313 ) ids.Add(313);
			if ( id != 305 ) ids.Add(305);
		}
		else if ( id == 336 || id == 319 ) ids.Add(id == 336 ? 319 : 336);
		else
		{
			if ( id != 300 ) ids.Add(300);
			if ( id != 302 ) ids.Add(302);
			if ( id != 304 ) ids.Add(304);
		}
		if ( id != 334 ) ids.Add(334);
		if ( id != 335 ) ids.Add(335);
	}

	protected virtual bool Bound => _tool.IsValid();
	public void Pick( int id, int last )
	{
		if ( !Bound ) return;
		if ( last > 0 ) { Page(id,last); return; }
		ApplyModel(id);
		SelectModel(CurrentId());
	}

	protected virtual int CurrentId() => _tool.ModelId;
	protected virtual string ModelName( int id ) => _tool.DefaultHousing==SWScreenFit.Auto
		? SWScreenFit.Body(id).Group : SWModel.Name(id);
	protected virtual void ApplyModel( int id )
	{
		if ( _tool is SWPlaceTurret turret && id != _tool.ModelId ) turret.ShootSound = "";
		_tool.Housing = id;
	}

	protected virtual void SelectModel( int id )
	{
		_selected = id;
		string group = id >= 150 && id <= 197 ? "Small " : id >= 200 && id <= 229 ? "Classic " : "";
		if ( SWScreenFit.Known(id) && _tool.DefaultHousing!=SWScreenFit.Auto ) group=SWScreenFit.Body(id).Group+" ";
		_title.Text = "Model   ·   "+group+ModelName(id);
		if ( _choices != null && _choices.Contains(id) && !_tiles.Any( x => x.ModelId == id ) ) Page(-2,1);
		if ( !_tiles.Any( x => x.ModelId == id ) )
		{
			foreach ( var tab in _tabs )
				if ( tab.ModelId > 0 && id >= tab.ModelId && id <= tab.Last ) { tab.Choose(); break; }
		}
		foreach ( var tile in _tiles ) tile.SetClass("selected",tile.ModelId == id);
	}

	public override void Tick()
	{
		base.Tick();
		if ( !Bound ) return;
		int id = CurrentId();
		if ( id != _selected ) SelectModel(id);
	}
	// Render once per page, then crop before UI scaling so each tile
	// samples only its own model at every HUD scale.
	protected void Page( int first, int last )
	{
		if ( _first == first ) return;
		_first = first;
		_last = last;
		foreach ( var tab in _tabs ) tab.SetClass("selected",tab.ModelId == first);
		_tiles.Clear();
		_grid.DeleteChildren(true);
		_grid.ScrollOffset = Vector2.Zero;
		var ids = new List<int>();
		if ( first == -2 )
		{
			ids.AddRange( _choices );
			if ( _tool.IsValid() && !ids.Contains(_tool.DefaultHousing) ) ids.Add( _tool.DefaultHousing );
		}
		else if ( first == -1 ) Suggested( ids );
		else for ( int i=first; i<=last; i++ )
			if ( ModelName(i) != "" ) ids.Add(i);
		int rows = (ids.Count+7)/8;
		var scene = new Scene();
		try
		{
			using ( scene.Push() )
			{
				var camera = new GameObject().AddComponent<CameraComponent>();
				camera.WorldPosition = Vector3.Up*50f;
				camera.WorldRotation = Rotation.LookAt(Vector3.Down,Vector3.Forward);
				camera.Orthographic = true;
				camera.OrthographicHeight = rows*10f;
				camera.ZNear = 0.1f;
				camera.ZFar = 100f;
				camera.BackgroundColor = new Color(0.018f,0.033f,0.057f);
				camera.EnablePostProcessing = false;
				var sun = new GameObject().AddComponent<DirectionalLight>();
				sun.WorldRotation = Rotation.LookAt(new Vector3(1,-1,-2));
				for ( int j=0; j<ids.Count; j++ )
				{
					PreviewModel(ids[j],new Vector3((rows-1)*5f-(j/8)*10f,35f-(j%8)*10f,0));
				}
				using ( var image = new Bitmap(768,rows*96) )
				{
					camera.RenderToBitmap(image,false);
					for ( int i=0; i<ids.Count; i++ )
					{
						using ( var crop = image.Crop(new Rect(96*(i%8),96*(i/8),96,96)) )
							Tile(ids[i],crop.ToTexture(false));
					}
				}
			}
		}
		finally { scene.Destroy(); }
	}
	protected virtual void PreviewModel( int id, Vector3 center )
	{
		var model = new SWModel();
		model.Create( null, id, "", _tool.IsValid() && _tool.IsThruster, _tool is SWPlaceIndicator, _tool is SWPlaceRtCamera );
		PositionModel(model.Root,model.Dimensions,model.Center,center);
	}
	protected void PositionModel( GameObject obj, Vector3 size, Vector3 pivot, Vector3 center )
	{
		float scale = 8.5f/MathF.Max(size.x,MathF.Max(size.y,size.z));
		obj.LocalScale = Vector3.One*scale;
		obj.LocalRotation = Rotation.FromPitch(-25);
		obj.LocalPosition = center - obj.LocalRotation * pivot * scale;
	}
	void Tile( int id, Texture preview )
	{
		var t = _grid.AddChild<SWModelTile>();
		t.Classes = id == _selected ? "tile selected" : "tile";
		t.ModelId = id;
		t.Tooltip = _tool is SWPlaceRtScreen && id>=501 && id<=SWScreenFit.Last
			? SWScreenFit.Body(id).Group+" "+ModelName(id) : ModelName(id);
		_tiles.Add(t);
		t.Preview = preview;
		var picture = t.AddChild<Sandbox.UI.Image>();
		picture.Classes = "thumb";
		picture.Texture = preview;
		string name = t.Tooltip;
		string size = name.StartsWith("Nano ") ? "N" : name.StartsWith("Mini ") ? "M" :
			id >= 254 && id <= 256 || id >= 220 && id <= 229 ? "S" : "";
		if ( size != "" )
		{
			var badge = t.AddChild<Sandbox.UI.Label>();
			badge.Classes = "size";
			badge.Text = size;
		}
	}

	public override void OnDeleted()
	{
		_tool = null;
		base.OnDeleted();
	}
	const string Sheet = """
	.swmodels {
		flex-direction: column; flex-shrink: 0; gap: 6px; margin-bottom: 12px;
		color: #eff7ff; font-weight: 600; font-size: 14px;
		.current { color: #a7e9dd; }
		.bar, .grid { flex-wrap: wrap; gap: 4px; flex-shrink: 0; }
		.grid { max-height: 228px; overflow-y: scroll; }
		.tile, .tab { cursor: pointer; background-color: #233346; border-radius: 5px; align-items: center; justify-content: center; flex-shrink: 0; }
		.tab { font-size: 13px; padding: 5px 8px; flex-grow: 1; }
		.tile { position: relative; width: 54px; height: 54px; }
		.tab.selected { background-color: #226558; }
		.tile.selected { border: 2px solid #6af3cf; }
		.tile:hover, .tab:hover { background-color: #36746d; }
		.thumb { width: 48px; height: 48px; }
		.size { position: absolute; z-index: 2; left: 36px; top: 36px; width: 15px; height: 15px; color: #e2f5ff; background-color: #204461; border-radius: 3px; padding: 0 3px; font-size: 11px; }
		.thumb, label { pointer-events: none; }
	}
	""";
}

public sealed class SWDiskHeadPicker : SWModelPicker
{
	SWDiskHead _head;
	public void Inspect( SWDiskHead head )
	{
		_head = head;
		BuildGrid( null );
		_choices = SWDiskHead.Models;
		Page( -2, 1 );
		SelectModel( CurrentId() );
	}
	protected override bool Bound => _head.IsValid();
	protected override int CurrentId() => _head.BodyId;
	protected override string ModelName( int id ) => SWModel.Name(id);
	protected override void ApplyModel( int id ) => _head.SelectHousing(id);
}
