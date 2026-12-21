// Files are local library entries, never paths provided to the engine.
// Recovery is a separate document set and never restores a network target.
public sealed class SW2Document
{
	public string Name = "Untitled";
	// A tab title is only a suggested filename until Open or Save binds it.
	public string File = "";
	public string Code = "";
	public string Saved = "";
	public SW2Chip Target;
	public int Revision;
	public string ChipSource = "";
	public readonly Dictionary<int,string> Submissions = new Dictionary<int,string>();
	public int Caret;
	public bool Dirty => Code != Saved;
	public bool PendingUpload => Target.IsValid() && Code != ChipSource;
	public void Unbind()
	{
		File = "";
		Saved = "";
	}
}
public sealed class SW2Preferences
{
	public int LibraryWidth = 264, ReferenceWidth = 350, ProblemHeight = 192, InspectorHeight = 180;
	public bool Library = true, Reference = true, Problems, Fullscreen;
	public bool AutoComplete = true, Hints = true, Occurrences = true, LineNumbers = true, AutoIndent = true, JumpWarnings = true;

	public void Clamp()
	{
		LibraryWidth = Math.Clamp(LibraryWidth,240,480);
		ReferenceWidth = Math.Clamp(ReferenceWidth,260,560);
		ProblemHeight = Math.Clamp(ProblemHeight,96,540);
		InspectorHeight = Math.Clamp(InspectorHeight,80,480);
	}
}

public class SW2Documents
{
	public List<SW2Document> Tabs = new List<SW2Document>();
	public Dictionary<string,string> Files = new Dictionary<string,string>();
	public SW2Document Active;
	public SW2Preferences Preferences = new SW2Preferences();
	public HashSet<string> Folders = new HashSet<string>();
	const string PreferencePath = "swire-workspace-v1.json";
	public int Font = 18;
	public bool Light;
	public bool Transient;
	public string Notice = "";
	const string LibraryPath = "swire-programs-v1.json";
	const string RecoveryPath = "swire-recovery-v2.json";

	public void Restore()
	{
		if ( Active != null ) return;
		if ( !Transient )
		{
			try
			{
				RestoreLibrary(FileSystem.Data.ReadJsonOrDefault<string[]>(LibraryPath,null));
			}
			catch ( Exception ) { Notice = "Could not read the local script library"; }
			try
			{
				var settings = FileSystem.Data.ReadJsonOrDefault<int[]>(PreferencePath,null);
				RestorePreferences(settings);
			}
			catch ( Exception ) { Notice = "Could not read editor preferences"; }
			try
			{
				var data = FileSystem.Data.ReadJsonOrDefault<string[]>( RecoveryPath,null );
				if ( data != null ) RestoreTabs(data,false);
				else RestoreTabs(FileSystem.Data.ReadJsonOrDefault<string[]>("swire-recovery-v1.json",null),true);
			}
			catch ( Exception ) { Notice = "Could not read the local drafts"; }
		}
		if ( Active == null ) Add( "Adder",SW2Chip.Example );
	}
	public void RestoreTabs( string[] data, bool legacy )
	{
		if ( data == null || data.Length < 3 ) return;
		int size, index;
		if ( int.TryParse(data[0],out size) ) Font = Math.Clamp(size,14,26);
		Light = data[1] == "light";
		int stride = legacy ? 2 : 4;
		for ( int i = 3; i+stride <= data.Length && Tabs.Count < 12; i += stride )
		{
			if ( !Valid(data[i]) || data[i+1] == null || data[i+1].Length > 16384 ) continue;
			var doc = Add(data[i],data[i+1]);
			// Old recovery files store titles only. A changed or missing library
			// entry also needs an explicit Save before it can be replaced.
			doc.Unbind();
			if ( legacy || data[i+2] != doc.Name || !Files.ContainsKey(doc.Name) ||
				Files[doc.Name] != data[i+3] || Tabs.Any(x=>x.File==doc.Name) ) continue;
			doc.File = doc.Name;
			doc.Saved = data[i+3];
		}
		if ( int.TryParse(data[2],out index) && index >= 0 && index < Tabs.Count ) Active = Tabs[index];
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
	// Keep reading pre-workspace file names, including leading spaces in
	// path segments, but prevent creation of ambiguous new tree entries.
	bool ValidDestination( string path )
	{
		return Valid(path) && !path.Split('/').Any(x=>x.Trim()!=x);
	}
	public string[] RecoveryData()
	{
		var data = new List<string>();
		data.Add(Font.ToString());
		data.Add(Light ? "light" : "dark");
		data.Add(Tabs.IndexOf(Active).ToString());
		foreach ( var doc in Tabs )
		{
			data.Add(doc.Name);
			data.Add(doc.Code);
			data.Add(doc.File);
			data.Add(doc.File == "" ? "" : doc.Saved);
		}
		return data.ToArray();
	}
	// Pairs with a trailing slash represent explicit folders.
	// Older readers skip those names. Existing paths imply their parents.
	public void RestoreLibrary( string[] data )
	{
		if ( data==null ) return;
		for ( int i=0; i+1<data.Length; i+=2 )
		{
			string path = data[i];
			if ( path==null || data[i+1]==null ) continue;
			if ( path.EndsWith("/") )
			{
				string folder = path.Substring(0,path.Length-1);
				if ( Folders.Count<128 && Valid(folder) ) Folders.Add(folder);
			}
			else if ( Files.Count<128 && Valid(path) && data[i+1].Length<=16384 ) Files[path] = data[i+1];
		}
	}
	public string[] LibraryData( Dictionary<string,string> files, HashSet<string> folders )
	{
		var data = new List<string>();
		foreach ( var name in files.Keys ) { data.Add(name); data.Add(files[name]); }
		foreach ( var folder in folders ) { data.Add(folder+"/"); data.Add(""); }
		return data.ToArray();
	}
	bool WriteLibrary( Dictionary<string,string> files, HashSet<string> folders )
	{
		if ( files.Count>128 || folders.Count>128 ) { Notice = "Library limit reached (128 files or 128 folders)"; return false; }
		if ( !Transient )
		{
			try { FileSystem.Data.WriteJson(LibraryPath,LibraryData(files,folders)); }
			catch ( Exception ) { Notice = "Local save failed"; return false; }
		}
		Files = files;
		Folders = folders;
		return true;
	}
	public int[] PreferenceData()
	{
		var p = Preferences;
		return new int[] { p.LibraryWidth,p.ReferenceWidth,p.ProblemHeight,p.InspectorHeight,
			p.Library ? 1 : 0,p.Reference ? 1 : 0,p.Problems ? 1 : 0,p.Fullscreen ? 1 : 0,
			p.AutoComplete ? 1 : 0,p.Hints ? 1 : 0,p.Occurrences ? 1 : 0,p.LineNumbers ? 1 : 0,
			p.AutoIndent ? 1 : 0,p.JumpWarnings ? 1 : 0 };
	}
	public void RestorePreferences( int[] data )
	{
		if ( data==null || data.Length!=14 ) return;
		for ( int i=4; i<data.Length; i++ ) if ( data[i]!=0 && data[i]!=1 ) return;
		var p = Preferences;
		p.LibraryWidth = data[0];
		p.ReferenceWidth = data[1];
		p.ProblemHeight = data[2];
		p.InspectorHeight = data[3];
		p.Clamp();
		p.Library = data[4]==1;
		p.Reference = data[5]==1;
		p.Problems = data[6]==1;
		p.Fullscreen = data[7]==1;
		p.AutoComplete = data[8]==1;
		p.Hints = data[9]==1;
		p.Occurrences = data[10]==1;
		p.LineNumbers = data[11]==1;
		p.AutoIndent = data[12]==1;
		p.JumpWarnings = data[13]==1;
	}
	public static string ParentFolder( string path )
	{
		int slash = path.LastIndexOf('/');
		return slash<0 ? "" : path.Substring(0,slash);
	}
	public HashSet<string> AllFolders()
	{
		var result = new HashSet<string>();
		foreach ( var path in Files.Keys.Concat(Folders) )
		{
			string parent = ParentFolder(path);
			while ( parent!="" && result.Add(parent) ) parent = ParentFolder(parent);
		}
		foreach ( var path in Folders ) result.Add(path);
		return result;
	}
	// Stage the whole subtree before committing any changes to open tabs.
	public bool Organize( string action, string source, string destination )
	{
		var files = new Dictionary<string,string>(Files);
		var folders = new HashSet<string>(Folders);
		var tree = AllFolders();
		string path = destination.Trim();
		bool folder = action=="New folder" || action=="Move folder" || action=="Delete folder";
		if ( !folder && path.EndsWith(".cs") ) path = path.Substring(0,path.Length-3);
		if ( action!="Delete folder" && action!="Delete file" && !ValidDestination(path) )
		{ Notice = "Use a path like Vehicles/Motor (up to 60 characters)"; return false; }
		if ( action=="New folder" || action=="Move folder" )
		{
			if ( tree.Contains(path) ) { Notice = "Folder already exists"; return false; }
			if ( action=="New folder" ) folders.Add(path);
			else
			{
				if ( !tree.Contains(source) || path.StartsWith(source+"/") )
				{ Notice = "Choose a destination outside the folder"; return false; }
				foreach ( var name in Files.Keys )
				{
					if ( !name.StartsWith(source+"/") ) continue;
					files.Remove(name);
					files.Add(path+name.Substring(source.Length),Files[name]);
				}
				foreach ( var name in Folders )
				{
					if ( name!=source && !name.StartsWith(source+"/") ) continue;
					folders.Remove(name);
					folders.Add(path+name.Substring(source.Length));
				}
				if ( files.Keys.Any(x=>!Valid(x)) || folders.Any(x=>!Valid(x)) )
				{ Notice = "A child path would exceed 60 characters"; return false; }
			}
		}
		else if ( action=="Delete folder" )
		{
			if ( !folders.Remove(source) || tree.Any(x=>x.StartsWith(source+"/")) || files.Keys.Any(x=>x.StartsWith(source+"/")) )
			{ Notice = "Only empty folders can be deleted"; return false; }
		}
		else if ( action=="Delete file" )
		{
			if ( !files.Remove(source) ) { Notice = "File no longer exists"; return false; }
		}
		else if ( action=="Copy file" || action=="New file" || action=="Move file" )
		{
			if ( files.ContainsKey(path) ) { Notice = "File already exists"; return false; }
			if ( action!="New file" && !files.ContainsKey(source) ) { Notice = "File no longer exists"; return false; }
			files.Add(path,action=="New file" ? "" : files[source]);
			if ( action=="Move file" ) files.Remove(source);
		}
		else return false;
		if ( !WriteLibrary(files,folders) ) return false;
		foreach ( var doc in Tabs )
		{
			if ( doc.File=="" ) continue;
			if ( action=="Move folder" && doc.File.StartsWith(source+"/") )
				doc.Name = doc.File = path+doc.File.Substring(source.Length);
			if ( doc.File!=source ) continue;
			if ( action=="Move file" ) doc.Name = doc.File = path;
			if ( action=="Delete file" ) doc.Unbind();
		}
		Notice = action.StartsWith("Delete") ? "Removed "+source : "Updated "+path;
		return Recover();
	}

	public bool Recover()
	{
		if ( Transient || Active == null ) return true;
		try
		{
			FileSystem.Data.WriteJson( RecoveryPath,RecoveryData() );
		}
		catch ( Exception ) { Notice = "Couldn't save the local drafts"; return false; }
		try { FileSystem.Data.WriteJson(PreferencePath,PreferenceData()); return true; }
		catch ( Exception ) { Notice = "Couldn't save editor preferences"; return false; }
	}
	public bool Save( string path, string action, bool confirm )
	{
		return SaveDocument(Active,path,action,confirm);
	}
	protected bool SaveDocument( SW2Document target, string path, string action, bool confirm )
	{
		if ( path!=target.File ) path = path.Trim();
		if ( path.EndsWith(".cs") ) path = path.Substring(0,path.Length-3);
		string file = target.File;
		if ( action == "Delete" || action == "Rename" )
		{
			if ( file == "" || !Files.ContainsKey(file) || Files[file] != target.Saved ) { Notice = "Save this tab first"; return false; }
		}
		if ( action == "Delete" && !confirm ) { Notice = "Click Delete again to remove " + file + " from the library"; return false; }
		if ( action != "Delete" && (file=="" || path!=file) && !ValidDestination(path) ) { Notice = "Use a name like Vehicles/Motor (letters, digits, spaces, - or _)"; return false; }
		if ( action != "Delete" && Files.ContainsKey(path) && (path != file || Files[path] != target.Saved) && !confirm )
		{
			Notice = "Click again to overwrite " + path;
			return false;
		}
		var next = new Dictionary<string,string>();
		foreach ( var name in Files.Keys )
			if ( action == "Save" || name != file ) next.Add( name,Files[name] );
		if ( action != "Delete" ) next[path] = target.Code;
		if ( !WriteLibrary(next,Folders) ) return false;
		if ( action != "Delete" )
		{
			foreach ( var doc in Tabs )
				if ( doc != target && doc.File == path ) doc.Unbind();
			target.File = path;
			target.Saved = target.Code;
			target.Name = path;
			Notice = "Saved locally    " + path + ".cs";
		}
		else { target.Unbind(); Notice = "Removed from library. Tab kept as a draft."; }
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
