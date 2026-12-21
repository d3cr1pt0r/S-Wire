// Files are local library entries, never paths provided to the engine.
// Recovery is a separate document set and never restores a network target.
public sealed class SW2Document
{
	public string Name = "Untitled";
	public string Code = "";
	public string Saved = "";
	public SW2Chip Target;
	public int Revision;
	public int Caret;
	public bool Dirty => Code != Saved;
}
public class SW2Documents
{
	public List<SW2Document> Tabs = new List<SW2Document>();
	public Dictionary<string,string> Files = new Dictionary<string,string>();
	public SW2Document Active;
	public int Font = 18;
	public bool Light;
	public bool Transient;
	public string Notice = "";
	const string LibraryPath = "swire-programs-v1.json";
	const string RecoveryPath = "swire-recovery-v1.json";

	public void Restore()
	{
		if ( Active != null ) return;
		if ( !Transient )
		{
			try
			{
				var files = FileSystem.Data.ReadJsonOrDefault<string[]>( LibraryPath,null );
				if ( files != null )
					for ( int i = 0; i+1 < files.Length && Files.Count < 128; i += 2 )
						if ( Valid(files[i]) && files[i+1] != null && files[i+1].Length <= 16384 ) Files[files[i]] = files[i+1];
				var data = FileSystem.Data.ReadJsonOrDefault<string[]>( RecoveryPath,null );
				if ( data != null && data.Length >= 3 )
				{
					int size;
					if ( int.TryParse(data[0],out size) ) Font = Math.Clamp(size,14,26);
					Light = data[1] == "light";
					for ( int i = 3; i+1 < data.Length && Tabs.Count < 12; i += 2 )
					{
						if ( !Valid(data[i]) || data[i+1] == null || data[i+1].Length > 16384 ) continue;
						var doc = Add(data[i],data[i+1]);
						doc.Saved = Files.ContainsKey(doc.Name) ? Files[doc.Name] : "";
					}
					int index;
					if ( int.TryParse(data[2],out index) && index >= 0 && index < Tabs.Count ) Active = Tabs[index];
				}
			}
			catch ( Exception ) { Notice = "Could not read the local script library"; }
		}
		if ( Active == null ) Add( "Adder",SW2Chip.Example );
	}
	public SW2Document Add( string title, string code )
	{
		if ( Tabs.Count >= 12 ) { Notice = "Close a tab first (12 open)"; return null; }
		var doc = new SW2Document();
		doc.Name = title;
		doc.Code = code;
		doc.Saved = code;
		Tabs.Add(doc);
		Active = doc;
		return doc;
	}
	bool Valid( string name )
	{
		if ( string.IsNullOrWhiteSpace(name) || name.Length > 60 || name.StartsWith("/") || name.EndsWith("/") || name.Contains("//") ) return false;
		foreach ( char c in name ) if ( !SW2Compiler.Letter(c) && !SW2Compiler.Digit(c) && !"/ -".Contains(c) ) return false;
		return true;
	}
	public bool Recover()
	{
		if ( Transient || Active == null ) return true;
		try
		{
			var data = new List<string>();
			data.Add(Font.ToString());
			data.Add(Light ? "light" : "dark");
			data.Add(Tabs.IndexOf(Active).ToString());
			foreach ( var doc in Tabs ) { data.Add(doc.Name); data.Add(doc.Code); }
			FileSystem.Data.WriteJson( RecoveryPath,data.ToArray() );
			return true;
		}
		catch ( Exception ) { Notice = "Couldn't save the local drafts"; return false; }
	}
	public bool Save( string path, string action, bool confirm )
	{
		path = path.Trim();
		if ( path.EndsWith(".cs") ) path = path.Substring(0,path.Length-3);
		if ( !Valid(path) ) { Notice = "Use a name like Vehicles/Motor (letters, digits, spaces, - or _)"; return false; }
		if ( action == "Delete" || action == "Rename" )
		{
			if ( !Files.ContainsKey(Active.Name) ) { Notice = "Save this tab first"; return false; }
		}
		if ( action == "Delete" && !confirm ) { Notice = "Click Delete again to remove " + Active.Name + " from the library"; return false; }
		if ( action != "Delete" && Files.ContainsKey(path) && Files[path] != Active.Saved && !confirm )
		{
			Notice = "Click again to overwrite " + path;
			return false;
		}
		var next = new Dictionary<string,string>();
		foreach ( var name in Files.Keys )
			if ( action == "Save" || name != Active.Name ) next.Add( name,Files[name] );
		if ( action != "Delete" ) next[path] = Active.Code;
		if ( next.Count > 128 ) { Notice = "Script library full"; return false; }
		if ( !Transient )
		{
			try
			{
				var data = new List<string>();
				foreach ( var name in next.Keys ) { data.Add(name); data.Add(next[name]); }
				FileSystem.Data.WriteJson( LibraryPath,data.ToArray() );
			}
			catch ( Exception ) { Notice = "Local save failed"; return false; }
		}
		Files = next;
		if ( action != "Delete" )
		{
			Active.Saved = Active.Code;
			Active.Name = path;
			Notice = "Saved locally    " + path + ".cs";
		}
		else { Active.Saved = ""; Notice = "Removed from library. Tab kept as a draft."; }
		return Recover();
	}
	// One catalog per editor, reused while typing and switching tabs.
	public List<SW2Example> Samples = SW2Example.Build();
	public string Template( string name )
	{
		foreach ( var sample in Samples ) if ( sample.Name == name ) return sample.Code;
		throw new Exception( "Unknown E2 example " + name );
	}
}
