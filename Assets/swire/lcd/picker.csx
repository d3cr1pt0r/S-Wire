// The shared picker uses one-based tile numbers. Only CaseKey is persisted.
public sealed class SWGlassPicker : SWModelPicker
{
	List<SWLcdCase> _cases=SWLcdCases.All();
	SWPlaceMultiSegmentLcd _lcd;
	Sandbox.UI.Label _ports;
	public override void Bind( SWPlacement tool )
	{
		_lcd=tool as SWPlaceMultiSegmentLcd;
		if ( SWLcdCase.Find(_lcd.CaseKey)==null ) _lcd.CaseKey="monitor";
		var bar=BuildGrid(tool);
		_ports=AddChild<Sandbox.UI.Label>();
		_ports.Style.Set("white-space:normal; font-size:12px;");
		for ( int i=0;i<_cases.Count; )
		{
			int first=i;
			string group=_cases[i].Group;
			while ( i<_cases.Count && _cases[i].Group==group ) i++;
			Tab(bar,group,first+1,i);
		}
		SelectModel(CurrentId());
	}
	protected override int CurrentId()
	{
		for ( int i=0;i<_cases.Count;i++ ) if ( _cases[i].Key==_lcd.CaseKey ) return i+1;
		return 1;
	}
	protected override string ModelName( int id ) => _cases[id-1].Title;
	protected override void ApplyModel( int id )
	{
		var c=_cases[id-1];
		_lcd.CaseKey=c.Key;
		_lcd.Upright=c.Group=="Controls" || c.Group=="Framed monitor";
	}
	protected override void SelectModel( int id )
	{
		base.SelectModel(id);
		var c=_cases[id-1];
		string text="Outputs   Memory";
		for ( int i=0;i<c.Buttons+c.Knobs;i++ ) text+=", "+c.Port(i);
		_ports.Text=text;
	}
	protected override void PreviewModel( int id, Vector3 center )
	{
		var obj=new GameObject();
		var model=Model.Load(_cases[id-1].Path);
		obj.AddComponent<ModelRenderer>().Model=model;
		PositionModel(obj,model.Bounds.Size,model.Bounds.Center,center);
	}
}
