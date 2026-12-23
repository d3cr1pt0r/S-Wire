public sealed class SW2Links
{
	SW2World _world;
	SW2Chip Chip => _world.Chip;
	string _group = "";
	string _globals = "";
	Dictionary<string,SW2Value> _shared = new Dictionary<string,SW2Value>();
	public SW2Graphics Graphics = new SW2Graphics();
	public void Init( SW2World world, SW2Links previous )
	{
		_world = world;
		if ( previous != null ) { _shared = previous._shared; return; }
		foreach ( var other in Chip.Scene.GetAllComponents<SW2Chip>() )
		{
			if ( other == Chip || other.World == null || !Chip.SharesOwner( other.GameObject ) ) continue;
			if ( other.World.Links != null ) { _shared = other.World.Links._shared; break; }
		}
	}
	public SW2Value Run( SW2Signature sig, SW2Value[] args, SW2Runtime vm )
	{
		string op = sig.Name.ToLower();
		var a = args[0];
		var b = args[1];
		var c = args[2];
		if ( sig.Group == "DataSignal" ) return DataSignal(op,sig.Result,args,vm);
		if ( sig.Group == "Signal" ) return Signal( op,sig.Result,args,vm,sig.Args.Length );
		if ( sig.Group == "Graphics" ) return Graphics.Run(_world,sig,args,vm);
		if ( op == "ioinputentity" )
		{
			var cable = SWCable.At(Chip,a.S);
			return SW2Value.Entity(cable.IsValid() && cable.Source.IsValid() ? cable.Source.GameObject : null);
		}
		if ( op == "iooutputentities" )
		{
			var connected = SW2Value.Zero("r");
			var outputs = Chip.GetComponent<SWCableOutputs>();
			if ( !outputs.IsValid() ) return connected;
			foreach ( var wire in outputs.Cables )
			{
				if ( !vm.Charge(2) ) break;
				if ( wire.IsValid() && wire.Active && wire.Source==Chip && wire.Output==a.S && wire.Target.IsValid() )
					connected.Items.Store(connected.Items.Keys.Count.ToString(),SW2Value.Entity(wire.Target.GameObject),true);
			}
			return connected;
		}
		if ( op == "iogetinput" || op == "iosetoutput" )
		{
			int slot = vm.Find(a.S);
			if ( slot<0 || vm.Program.Fields[slot].Kind!="n" ) return SW2Math.N(0);
			if ( op=="iogetinput" ) return vm.Program.Fields[slot].Mode=="Input" ? vm.Fields[slot] : SW2Math.N(0);
			if ( vm.Program.Fields[slot].Mode!="Output" ) return SW2Math.N(0);
			vm.Fields[slot] = b;
			return SW2Math.N(1);
		}
		if ( op == "nowirelink" || op == "wirelink" || op == "createwirelink" || op.StartsWith("getwire") )
		{
			var value = SW2Value.Zero( "w" );
			if ( a.Object.IsValid() && a.Object.Scene == Chip.Scene ) value.Link = a.Object.GetComponent<SWDevice>();
			if ( op=="wirelink" && sig.Args=="" ) value.Link = Chip;
			if ( !op.StartsWith("getwire") ) return value;
			a = value;
			op = op == "getwireinputs" ? "inputs" : "outputs";
		}
		if ( op == "createwire" || op == "deletewire" )
		{
			if ( !_world.Writable( a.Object ) || vm.Stopping ) return SW2Math.B(false);
			var target = a.Object.GetComponent<SWDevice>();
			if ( !target.IsValid() ) return SW2Math.B(false);
			bool ok;
			if ( op == "deletewire" ) ok = SWCable.Unlink( target,b.S );
			else
			{
				if ( !_world.Writable( c.Object ) ) return SW2Math.B(false);
				var sender = c.Object.GetComponent<SWDevice>();
				var old = SWCable.At( target,b.S );
				if ( old != null && old.Source == sender && old.Output == args[3].S ) return SW2Math.B(true);
				ok = SWCable.Connect( sender,args[3].S,target,b.S ) != null;
			}
			if ( ok ) a.Object.Network.Refresh();
			return SW2Math.B(ok);
		}
		var link = a.Link;
		if ( !link.IsValid() || !link.Active || link.Scene != Chip.Scene ) return SW2Value.Zero( sig.Result );
		var memory = link as SWMemory;
		var cpu = link as SW2Chip;
		var camera = link as SWCameraControl;
		bool writable = _world.Writable( link.GameObject ) && link.AcceptsWriteFrom( Chip );
		switch ( op )
		{
			case "entity": return SW2Value.Entity( link.GameObject );
			case "isvalid": return SW2Math.B(true);
			case "ishispeed": return SW2Math.B( memory != null || cpu != null || camera != null );
			case "inputs": case "outputs":
				var array = SW2Value.Zero("r");
				var pins = link.Pins();
				var list = op == "inputs" ? pins.Inputs : pins.Outputs;
				foreach ( var pin in list ) array.Items.Store( array.Items.Keys.Count.ToString(),SW2Value.Text(pin.Name),true );
				return array;
			case "hasinput": case "hasoutput": case "inputtype": case "outputtype": case "readoutput": case "writeinput":
				var port = SWPorts.Find( link,b.S,op.Contains("output") );
				if ( op.EndsWith("type") ) return SW2Value.Text( port == null ? "" : port.Kind.ToString() );
				if ( op.StartsWith("has") ) return SW2Math.B( port != null );
				if ( op == "readoutput" ) return SW2Math.N( port == null || port.Port == null ? 0f : port.Port.Value );
				if ( !writable || port == null || port.Kind != SWLink.Number || SWCable.At(link,b.S) != null ) return SW2Math.B(false);
				new SWPorts().Deliver( link,port,c.N,c.N > 0.5f,null );
				return SW2Math.B(true);
		}
		if ( camera != null && !op.StartsWith("write") ) return SW2Value.Zero(sig.Result);
		if ( (memory == null && cpu == null && camera == null) || (op.StartsWith("write") && !writable) || (cpu != null && !Chip.SharesOwner(cpu.GameObject)) ) return SW2Value.Zero( sig.Result );
		if ( op=="writepixels" )
		{
			if ( !(memory is SWDigital screen) || b.Integers==null || !vm.Charge(b.Length/256) ) return SW2Math.N(0);
			return SW2Math.B(screen.WritePixels(b.Integers,b.NoiseSeed));
		}
		if ( op=="writearray" && c.Kind!="r" )
		{
			int length = c.Length;
			if ( !vm.Charge(length*6) ) return SW2Math.N(0);
			for ( int j=0; j<length; j++ )
				if ( !Write(memory,cpu,camera,b.N+j,c.Kind=="i"?c.IntegerAt(j):c.Numbers[j]) ) return SW2Math.N(j);
			return SW2Math.N(length);
		}
		if ( op == "readcell" ) return SW2Math.N( Read(memory,cpu,b.N) );
		if ( op == "writecell" ) return SW2Math.B( Write(memory,cpu,camera,b.N,c.N) );
		if ( op == "readarray" )
		{
			var array = SW2Value.Zero("r");
			for ( int i = 0; i < Math.Min(128,(int)c.N) && vm.Charge(4); i++ )
				array.Items.Store( i.ToString(),SW2Math.N(Read(memory,cpu,b.N+i)),true );
			return array;
		}
		if ( op == "readstring" )
		{
			string text = "";
			for ( int i = 0; i < 256 && vm.Charge(4); i++ )
			{
				int ch = (int)Read(memory,cpu,b.N+i);
				if ( ch <= 0 || ch > 55295 ) break;
				text += (char)ch;
			}
			return SW2Value.Text(text);
		}
		bool numbers = op == "writearray";
		int count = numbers ? c.Items.Values.Count : Math.Min(256,c.S.Length);
		// A sequential legacy page write must never run into the console's command registers.
		bool legacyPage = memory is SWConsole && b.N < 2048f;
		for ( int i = 0; i < count; i++ )
			if ( (legacyPage && b.N + i >= 2000f) || !vm.Charge(6) || !Write(memory,cpu,camera,b.N+i,numbers ? c.Items.Values[i].N : (float)c.S[i]) ) return SW2Math.N(i);
		if ( !numbers && (!legacyPage || b.N + count < 2000f) ) Write(memory,cpu,camera, b.N+count,0f );
		return SW2Math.N(count);
	}
	float Read( SWMemory memory, SW2Chip cpu, float cell )
	{
		if ( memory != null ) return memory.Read(cell);
		return cell>=0 && cell<cpu.Cells.Length ? cpu.Cells[(int)cell] : 0f;
	}
	bool Write( SWMemory memory, SW2Chip cpu, SWCameraControl camera, float cell, float value )
	{
		if ( camera != null ) return camera.WriteCell(cell,value);
		if ( memory != null ) return memory.WriteCell(cell,value);
		if ( cell<0 || cell>=cpu.Cells.Length ) return false;
		cpu.Cells[(int)cell] = value;
		return true;
	}
	public SW2Message Delivery;
	HashSet<string> _subscriptions = new HashSet<string>();
	bool Transfer( GameObject obj, string name, string group, SW2Value data, bool remote, SW2Runtime vm )
	{
		if ( !obj.IsValid() || obj.Scene!=Chip.Scene || !Chip.SharesOwner(obj) ) return false;
		var target = obj.GetComponent<SW2Chip>();
		if ( !target.IsValid() || !target.Active || target.World==null || target.Problem!="" ) return false;
		if ( group!=null && !target.World.Links._subscriptions.Contains(group) ) return false;
		if ( data.Items!=null && !vm.Charge(data.Items.Keys.Count) ) return false;
		return target.EnqueueData(name,group ?? "",Chip.GameObject,data,remote);
	}
	SW2Value DataSignal( string op, string kind, SW2Value[] args, SW2Runtime vm )
	{
		var a = args[0];
		var b = args[1];
		var data = args[2];
		string name = SWText.Clip(a.S,64);
		string group = SWText.Clip(b.S,64);
		var message = Delivery;
		int sent = 0;
		switch ( op )
		{
			case "dsjoingroup": if ( _subscriptions.Count<16 ) _subscriptions.Add(name); return a;
			case "dsleavegroup": _subscriptions.Remove(name); return a;
			case "dscleargroups": _subscriptions.Clear(); return a;
			case "dsgetgroups":
				var groups = SW2Value.Zero("r");
				foreach ( var id in _subscriptions ) groups.Items.Store(groups.Items.Keys.Count.ToString(),SW2Value.Text(id),true);
				return groups;
			case "dsclk": return SW2Math.B(message!=null && (name=="" || message.Name==name));
			case "dsclkname": return SW2Value.Text(message==null ? "" : message.Name);
			case "dsgettype": return SW2Value.Text(message==null ? "" : SW2Api.TypeName(message.Payload.Kind));
			case "dsgetgroup": return SW2Value.Text(message==null ? "" : message.Group);
			case "dsgetsender": return SW2Value.Entity(message==null ? null : message.Sender);
			case "sendremoteevent": return SW2Math.B(Transfer(a.Object,"",null,b,true,vm));
			case "dssenddirect":
				if ( b.Kind=="e" ) return SW2Math.B(Transfer(b.Object,name,null,data,false,vm));
				foreach ( var item in b.Items.Values )
				{
					if ( !vm.Charge(8) ) break;
					if ( Transfer(item.Object,name,null,data,false,vm) ) sent++;
				}
				return SW2Math.N(sent);
			case "broadcastremoteevent": case "dssend":
				bool remote = op=="broadcastremoteevent";
				foreach ( var other in Chip.Scene.GetAllComponents<SW2Chip>() )
				{
					if ( !vm.Charge(8) ) break;
					if ( other!=Chip && Transfer(other.GameObject,name,remote ? null : group,remote ? a : data,remote,vm) ) sent++;
				}
				return SW2Math.N(sent);
		}
		return message!=null && message.Payload.Kind==kind ? message.Payload : SW2Value.Zero(kind);
	}
	SW2Value Signal( string op, string kind, SW2Value[] args, SW2Runtime vm, int count )
	{
		var a = args[0];
		var b = args[1];
		switch ( op )
		{
			case "signalname": return SW2Value.Text( vm.Event == "OnSignal" ? vm.EventName : "" );
			case "signalclk": return SW2Math.B( vm.Event == "OnSignal" && (count==0 || vm.EventName == a.S) );
			case "signalsender": return SW2Value.Entity( vm.Sender );
			case "signalsetgroup": _group = SWText.Clip( a.S,40 ); return a;
			case "signalgroup": case "signalgetgroup": return SW2Value.Text( _group );
			case "signalsenddirect":
				if ( a.Kind=="s" ) { a=args[1]; b=args[0]; }
				if ( a.Object.IsValid() && a.Object.Scene == Chip.Scene && Chip.SharesOwner(a.Object) )
				{
					var target = a.Object.GetComponent<SW2Chip>();
					if ( target.IsValid() ) target.Enqueue( b.S,args[2].N,Chip.GameObject );
				}
				return a;
			case "signalsend":
				foreach ( var other in Chip.Scene.GetAllComponents<SW2Chip>() )
				{
					if ( !vm.Charge( 4 ) ) break;
					if ( other != Chip && other.World != null && other.World.Links._group == _group && Chip.SharesOwner(other.GameObject) )
						other.Enqueue( a.S,b.N,Chip.GameObject );
				}
				return a;
			case "gsetgroup": _globals = SWText.Clip( a.S,40 ); return a;
			case "ggetgroup": return SW2Value.Text( _globals );
			case "gresetgroup": _globals = ""; return a;
		}
		bool scoped = op == "gdeleteall" ? count == 1 : count == (op.StartsWith("gset") ? 3 : 2);
		string group = scoped ? SWText.Clip(a.S,40) : _globals;
		string prefix = group.Length + ":" + group;
		string key = prefix + SWText.Clip(scoped ? b.S : a.S,64);
		if ( op == "gdelete" ) { _shared.Remove(key); return a; }
		if ( op == "gdeleteall" || op == "gremoveall" )
		{
			var remove = new List<string>();
			foreach ( var id in _shared.Keys ) if ( id.StartsWith(prefix) ) remove.Add(id);
			if ( vm.Charge(_shared.Count) ) foreach ( var item in remove ) _shared.Remove(item);
			return a;
		}
		if ( op.StartsWith("gset") )
		{
			if ( _shared.Count < 256 || _shared.ContainsKey(key) ) _shared[key] = scoped ? args[2] : b;
			else vm.Fail( "Shared storage limit" );
			return a;
		}
		return _shared.ContainsKey(key) && _shared[key].Kind == kind ? _shared[key] : SW2Value.Zero(kind);
	}
}
