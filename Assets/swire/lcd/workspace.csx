public sealed class SWGlassTab
{
	public string Name="", Saved="", Uploaded="", Data="";
	public SWMultiSegmentLcd Target;
	public int Revision;
	public SWGlass Doc;
	public SWGlassPlan Plan;
	public float Zoom, Snap;
	public Vector2 Pan;
	public List<string> Undo=new List<string>(),Redo=new List<string>();
	public Dictionary<int,int> Bytes=new Dictionary<int,int>();
	public bool Dirty => Data!=Saved;
	public bool Pending => Target.IsValid() && Uploaded!=Data;
	public int Value( int cell ) => Bytes.ContainsKey(cell)?Bytes[cell]:0;
	public bool Load( string data )
	{
		var d=SWGlass.Read(data);
		if ( d==null ) return false;
		var plan=d.Compile();
		if ( plan.Error!="" ) return false;
		Doc=d; Plan=plan; Data=data;
		return true;
	}
	public string RejectedId="";
	public string Commit()
	{
		var plan=Doc.Compile();
		RejectedId="";
		if ( plan.Error!="" )
		{
			if ( plan.Invalid!=null ) RejectedId=plan.Invalid.Id;
			Load(Data);
			return plan.Error;
		}
		string next=Doc.Save();
		if ( next!=Data )
		{
			if ( Undo.Count>=64 ) Undo.RemoveAt(0);
			Undo.Add(Data); Redo.Clear(); Data=next;
		}
		Plan=plan;
		return "";
	}
	public void History( bool redo )
	{
		var from=redo?Redo:Undo;
		var to=redo?Undo:Redo;
		if ( from.Count==0 ) return;
		to.Add(Data);
		Load(from[from.Count-1]);
		from.RemoveAt(from.Count-1);
	}
}

public sealed class SWGlassLibrary
{
	const string FilesPath="swire-lcd-library-v1.json", Workspace="swire-lcd-tabs-v1.json";
	public List<SWGlassTab> Tabs=new List<SWGlassTab>();
	public Dictionary<string,string> Files=new Dictionary<string,string>();
	public SWGlassTab Active;
	public int Left=235,Right=320;
	public bool Transient;
	public string Notice="";
	public void Restore()
	{
		if ( Active!=null ) return;
		if ( !Transient ) try
		{
			Files=FileSystem.Data.ReadJsonOrDefault<Dictionary<string,string>>(FilesPath,null) ?? new Dictionary<string,string>();
			var entries=FileSystem.Data.ReadJsonOrDefault<string[]>(Workspace,null);
			if ( entries!=null && entries.Length>=3 )
			{
				int index=int.Parse(entries[0]);
				Left=Math.Clamp(int.Parse(entries[1]),160,430); Right=Math.Clamp(int.Parse(entries[2]),265,520);
				for ( int i=3;i+5<entries.Length && Tabs.Count<16;i+=6 )
				{
					if ( !Open(entries[i+1],entries[i]) ) continue;
					Active.Zoom=float.Parse(entries[i+2]); Active.Snap=float.Parse(entries[i+3]);
					Active.Pan=new Vector2(float.Parse(entries[i+4]),float.Parse(entries[i+5]));
				}
				if ( index>=0 && index<Tabs.Count ) Active=Tabs[index];
			}
		}
		catch ( Exception ) { Notice="Some recovered tabs could not be opened"; }
		if ( Active==null ) Example("Elevator");
	}
	public bool Open( string data, string name="" )
	{
		if ( Tabs.Count>=16 ) { Notice="Close a tab first (16 open)"; return false; }
		var tab=new SWGlassTab { Name=name };
		if ( !tab.Load(data) ) { Notice="Invalid LCD file"; return false; }
		if ( Files.ContainsKey(name) ) tab.Saved=Files[name];
		Tabs.Add(tab); Active=tab;
		return true;
	}
	public bool Example( string name )
	{
		if ( !Open(SWGlass.Preset(name).Save()) ) return false;
		Active.Saved=Active.Data;
		if ( name=="Elevator" ) { Active.Bytes[0]=102; Active.Bytes[1]=1; }
		if ( name=="Battery" ) Active.Bytes[0]=23;
		if ( name=="Clock" ) { Active.Bytes[0]=6; Active.Bytes[1]=91; Active.Bytes[2]=79; Active.Bytes[3]=102; Active.Bytes[4]=1; }
		if ( name=="RGB matrix" ) for ( int i=0;i<24;i++ ) Active.Bytes[i]=1<<(i%8);
		return true;
	}
	public void Recover()
	{
		if ( Transient || Active==null ) return;
		var rows=new List<string>{Tabs.IndexOf(Active).ToString(),Left.ToString(),Right.ToString()};
		foreach ( var t in Tabs )
		{
			rows.Add(t.Name); rows.Add(t.Data); rows.Add(t.Zoom.ToString()); rows.Add(t.Snap.ToString());
			rows.Add(t.Pan.x.ToString()); rows.Add(t.Pan.y.ToString());
		}
		try { FileSystem.Data.WriteJson(Workspace,rows.ToArray()); }
		catch ( Exception ) { Notice="Could not write tab recovery"; }
	}
	public bool DeleteLayout( string path )
	{
		if ( !Files.ContainsKey(path) ) { Notice="Saved layout not found"; return false; }
		var files=new Dictionary<string,string>(Files);
		files.Remove(path);
		try { if ( !Transient ) FileSystem.Data.WriteJson(FilesPath,files); }
		catch ( Exception ) { Notice="Could not delete "+path; return false; }
		Files=files;
		// Keep every open copy editable, including its undo history and panel link.
		foreach ( var tab in Tabs ) if ( tab.Name==path ) tab.Saved="";
		Notice="Deleted "+path;
		return true;
	}
	public bool Save( string path, bool replace )
	{
		path=path.Trim();
		if ( path.Length<1 || path.Length>80 || path.Split('/').Any(s=>string.IsNullOrWhiteSpace(s) || s==".." || s==".") )
		{ Notice="Enter a name such as Cockpit/Fuel"; return false; }
		if ( Files.ContainsKey(path) && !replace && (path!=Active.Name || Files[path]!=Active.Saved) )
		{ Notice="File already exists. Save again to replace it."; return false; }
		var files=new Dictionary<string,string>(Files);
		files[path]=Active.Data;
		try { if ( !Transient ) FileSystem.Data.WriteJson(FilesPath,files); }
		catch ( Exception ) { Notice="Save failed. Your tab remains open."; return false; }
		Files=files; Active.Name=path; Active.Saved=Active.Data; Notice="Saved "+path; Recover();
		return true;
	}
}
