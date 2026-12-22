// Presets live on this player’s machine. Only normal, validated tool settings
// go to the server. Select a saved name to restore it or type a new one.
public sealed class SWCharacterPreset
{
	public int Housing { get; set; } = SWScreenFit.Monitor;
	public int Columns { get; set; } = 16;
	public int Rows { get; set; } = 2;
	public bool Flat { get; set; }
	public bool Interactive { get; set; } = true;
	public Color Background { get; set; } = new Color(148f/255f,178f/255f,15f/255f);
	public Color Text { get; set; } = new Color(45f/255f,91f/255f,45f/255f);
	public static SWCharacterPreset From( SWPlaceLcd tool )
	{
		return new SWCharacterPreset { Housing=tool.ModelId, Columns=tool.Columns, Rows=tool.Rows,
			Flat=tool.CreateFlat, Interactive=tool.Interactive, Background=tool.BackgroundColour, Text=tool.TextColour };
	}
	public void Apply( SWPlaceLcd tool )
	{
		tool.Housing=SWModel.Select(Housing,SWScreenFit.Monitor);
		tool.Columns=Math.Clamp(Columns,1,56);
		tool.Rows=Math.Clamp(Rows,1,16);
		tool.CreateFlat=Flat;
		tool.Interactive=Interactive;
		tool.BackgroundColour=Background;
		tool.TextColour=Text;
	}
}

public sealed class SWCharacterPresets : Sandbox.UI.Panel
{
	const string Path="swire-character-lcd.json";
	Dictionary<string,SWCharacterPreset> _saved;
	Sandbox.UI.TextEntry _name;
	Sandbox.UI.Panel _choices;
	Sandbox.UI.Label _status;
	SWPlaceLcd _tool;
	void Button( Sandbox.UI.Panel row, string text, Action run )
	{
		var b=row.AddChild<SW2Action>();
		b.Text=text;
		b.Style.Set("padding:5px 8px; margin:2px; background-color:#204765; color:white; cursor:pointer; pointer-events:all;");
		b.Run=run;
	}
	public void Bind( SWPlaceLcd tool )
	{
		_tool=tool;
		Style.Set("flex-direction:column; font-size:13px; flex-shrink:0;");
		var row=AddChild<Sandbox.UI.Panel>();
		_name=row.AddChild<Sandbox.UI.TextEntry>();
		_name.Style.Set("flex-grow:1; background-color:#101d2c; padding:5px; pointer-events:all; color:white;");
		_name.Placeholder="Preset name";
		_name.AcceptsFocus=true;
		_name.Multiline=false;
		_name.MaxLength=32;
		Button(row,"Save",()=>Save(false));
		Button(row,"Delete",()=>Save(true));
		_choices=AddChild<Sandbox.UI.Panel>();
		_choices.Style.Set("flex-wrap:wrap; max-height:105px; overflow-y:scroll;");
		_status=AddChild<Sandbox.UI.Label>();
		try { _saved=FileSystem.Data.ReadJsonOrDefault<Dictionary<string,SWCharacterPreset>>(Path,null); }
		catch ( Exception ) { _status.Text="Could not read LCD presets."; }
		if ( _saved==null ) _saved=new Dictionary<string,SWCharacterPreset>();
		Refresh();
	}
	void Refresh()
	{
		_choices.DeleteChildren(true);
		Button(_choices,"Default",()=>{ new SWCharacterPreset().Apply(_tool); _name.Text=""; _status.Text="Default settings restored."; });
		foreach ( var pair in _saved )
		{
			if ( pair.Value==null ) continue;
			string key=pair.Key;
			Button(_choices,key,()=>{ _saved[key].Apply(_tool); _name.Text=key; _status.Text="Loaded "+key; });
		}
	}
	void Save( bool remove )
	{
		string key=(_name.Text ?? "").Trim();
		if ( key=="" || key.ToLower()=="default" ) { _status.Text="Enter a custom preset name."; return; }
		var next=new Dictionary<string,SWCharacterPreset>(_saved);
		if ( remove )
		{
			if ( !next.Remove(key) ) { _status.Text="Select a saved preset first."; return; }
		}
		else next[key]=SWCharacterPreset.From(_tool);
		try { FileSystem.Data.WriteJson(Path,next); }
		catch ( Exception ) { _status.Text="Could not save LCD presets."; return; }
		_saved=next;
		_status.Text=(remove?"Deleted ":"Saved ")+key;
		Refresh();
	}
}
