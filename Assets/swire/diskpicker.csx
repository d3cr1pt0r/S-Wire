public sealed class SWDiskSizeButton : Sandbox.UI.Label
{
	public SWDiskPicker Picker;
	public int SizeId;
	protected override void OnClick( Sandbox.UI.MousePanelEvent e ) => Picker.ChooseSize( SizeId );
}

// Both sheets use the same rendered finishes. Size always targets the next placement.
public sealed class SWDiskPicker : SWModelPicker
{
	SWPlaceCdDisk _place;
	SWDisk _disk;
	Sandbox.UI.Label _summary;
	SWDiskLayout _last;
	int _lastSize, _lastFinish;
	bool _lastProp, _lastWeld;
	List<SWDiskSizeButton> _sizes = new List<SWDiskSizeButton>();
	protected override bool Bound => _disk.IsValid() || _place.IsValid();
	public void Setup( SWPlaceCdDisk place, SWDisk disk )
	{
		_place = place;
		_disk = disk;
		BuildGrid( place );
		StyleSheet.AddInline( ".swmodels .disksize { cursor: pointer; background-color: #233346; border-radius: 5px; padding: 6px; flex-grow: 1; justify-content: center; pointer-events: all; } .swmodels .disksize:hover { background-color: #36746d; } .swmodels .disksize.selected { background-color: #226558; }", "swire/disksize" );
		Page( 1, 9 );
		AddChild<Sandbox.UI.Label>().Text = "Size for new disks";
		var sizes = AddChild<Sandbox.UI.Panel>();
		sizes.Classes = "bar";
		for ( int i = 440; i <= 443; i++ )
		{
			var button = sizes.AddChild<SWDiskSizeButton>();
			button.SizeId = i;
			button.Picker = this;
			button.Text = SWDiskShape.Name(i);
			button.Classes = "disksize";
			_sizes.Add(button);
		}
		_summary = AddChild<Sandbox.UI.Label>();
		_summary.Style.Set("white-space:pre-wrap; font-size:13px;");
		SelectModel( CurrentId() );
		Refresh();
	}
	public void ChooseSize( int id )
	{
		if ( !_place.IsValid() ) return;
		_place.SamplePath = _place.SampleGroup = "";
		_place.Housing = id;
		Refresh();
	}
	public void Refresh()
	{
		if ( !Bound ) return;
		var geometry = _disk.IsValid() ? _disk.Geometry : _place.Geometry;
		bool prop = _disk.IsValid() ? _disk.Shape.Sampled : _place.SamplePath != "";
		int next = _place.IsValid() && _place.SamplePath == "" ? _place.ModelId : 0;
		bool weld = !_disk.IsValid() && _place.Attach;
		if ( _last == geometry && _lastSize == next && _lastProp == prop && _lastFinish == CurrentId() && _lastWeld == weld ) return;
		_last = geometry;
		_lastSize = next;
		_lastProp = prop;
		_lastFinish = CurrentId();
		_lastWeld = weld;
		int id = _disk.IsValid() ? _disk.BodyId : _place.ModelId;
		string model = prop ? "Sampled prop" : SWDiskShape.Name(id);
		_title.Text = model + (prop ? "  ·  Original finish" : "  ·  " + ModelName(CurrentId()));
		_grid.Style.Display = prop ? Sandbox.UI.DisplayMode.None : Sandbox.UI.DisplayMode.Flex;
		foreach ( var button in _sizes )
			button.SetClass( "selected", next == button.SizeId );
		_summary.Text = geometry == null ? "Prop unavailable. Choose a disk size." : geometry.Summary +
			(weld ? "\nTurn Weld off to seat a loose disk." : "");
	}
	public override void Tick()
	{
		base.Tick();
		Refresh();
	}
	protected override int CurrentId() => 1 + Math.Clamp( _disk.IsValid() ? _disk.Finish : _place.Finish, 0, 8 );
	protected override string ModelName( int id ) => SWDiskShape.Finish( id-1 );
	protected override void SelectModel( int id )
	{
		base.SelectModel( id );
		_lastFinish = 0;
		Refresh();
	}
	protected override void ApplyModel( int id )
	{
		if ( _disk.IsValid() ) _disk.ChangeFinish( id-1 );
		else _place.Finish = id-1;
		Refresh();
	}
	protected override void PreviewModel( int id, Vector3 center )
	{
		var obj = new GameObject();
		var renderer = obj.AddComponent<ModelRenderer>();
		var model = SWDiskShape.Stock( SWDiskShape.Medium );
		renderer.Model = model;
		renderer.MaterialGroup = model.GetMaterialGroupName( id-1 );
		PositionModel( obj, model.Bounds.Size, model.Bounds.Center, center );
	}
}
