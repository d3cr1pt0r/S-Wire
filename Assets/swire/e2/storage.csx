// An E2 file is a chip-local string, serialized with the host's source.
// File names are dictionary keys. There is no path into the OS or addon data.
public sealed class SW2Storage
{
	GameObject _obj;
	Dictionary<string,string> _files = new Dictionary<string,string>();
	string _name = "";
	string _text = "";
	string _pending = "";
	string _argument = "";
	bool _notify = true;
	float _delay;
	int _status;
	SW2Value _list = SW2Value.Zero("r");
	public void Init( GameObject chip )
	{
		_obj = chip;
		var source = chip.GetComponent<SW2Source>();
		if ( !source.IsValid() || source.Files == null ) return;
		var files = source.Files;
		for ( int i=0; i+1<files.Length && i<32; i+=2 )
			if ( Valid(files[i]) && files[i+1] != null && files[i+1].Length<=1024 ) _files[files[i]]=files[i+1];
	}
	bool Valid( string path ) => !string.IsNullOrWhiteSpace(path) && path.Length<=64 && !path.Contains("..") && !path.StartsWith("/");
	void Commit()
	{
		var source = _obj.GetOrAddComponent<SW2Source>();
		source.Flags |= ComponentFlags.NotNetworked;
		var data = new List<string>();
		foreach ( var key in _files.Keys ) { data.Add(key); data.Add(_files[key]); }
		source.Files = data.ToArray();
	}
	public void Update( SW2Runtime vm, float dt )
	{
		_delay -= dt;
		if ( _pending == "" ) return;
		string op = _pending;
		_pending = "";
		if ( !SWLimits.On("ext_Storage") ) { _status = -2; return; }
		bool list = op == "filelist";
		_status = 1;
		if ( list )
		{
			_list = SW2Value.Zero("r");
			foreach ( var path in _files.Keys )
				if ( path.StartsWith(_name) ) _list.Items.Store(_list.Items.Keys.Count.ToString(),SW2Value.Text(path),true);
		}
		else if ( op == "fileload" )
		{
			if ( !_files.ContainsKey(_name) ) { _status = -1; _text = ""; }
			else _text = _files[_name];
		}
		else
		{
			string text = op == "fileappend" && _files.ContainsKey(_name) ? _files[_name]+_argument : _argument;
			if ( text.Length>SWLimits.Get("file_chars") || (!_files.ContainsKey(_name) && _files.Count>=SWLimits.Get("files")) ) _status = -2;
			else { _files[_name] = text; Commit(); }
		}
		if ( _notify ) vm.Fire(list ? "OnFileList" : "OnFile",_name,null,_status);
	}
	public SW2Value Call( SW2Signature sig, SW2Value[] args, SW2Runtime vm )
	{
		string op = sig.Name.ToLower();
		string path = args[0].S;
		bool ready = _pending == "" && _delay<=0 && !vm.Stopping;
		switch ( op )
		{
			case "filecanload": case "filecanwrite": case "filecanlist": return SW2Math.B(ready);
			case "filemaxsize": return SW2Math.N(SWLimits.Get("file_chars"));
			case "filename": return SW2Value.Text(_name);
			case "filestatus": return SW2Math.N(_status);
			case "fileread": return SW2Value.Text(_text);
			case "fileloading": case "fileloadqueued": return SW2Math.B(_pending=="fileload");
			case "fileloadinglist": case "filelistqueued": return SW2Math.B(_pending=="filelist");
			case "filewritequeued": return SW2Math.B(_pending=="filewrite" || _pending=="fileappend");
			case "fileclk": return SW2Math.B(vm.Event=="OnFile" && (sig.Args=="" || vm.EventName==path));
			case "filelistclk": return SW2Math.B(vm.Event=="OnFileList" && (sig.Args=="" || vm.EventName==path));
			case "filereadlist": case "filelisttable":
				var result = SW2Value.Zero(sig.Result);
				foreach ( var item in _list.Items.Values ) result.Items.Store(result.Items.Keys.Count.ToString(),item,sig.Result=="r");
				return result;
			case "runonfile": _notify = args[0].N != 0; return args[0];
		}
		if ( !ready || (!Valid(path) && !(op=="filelist" && path=="")) ) return SW2Math.B(false);
		_pending = op;
		_name = path;
		_argument = args[1].S;
		_status = 0;
		_delay = 0.1f;
		return SW2Math.B(true);
	}
}
