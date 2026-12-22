// One host query. Physical neighbours come from the physics bodies, independent
// of which end owns the joint or where the tool put its constraint helpers.
public sealed class SW2Connections
{
	SW2Runtime _vm;
	GameObject _start;
	Dictionary<string,bool> _filters = new Dictionary<string,bool>();
	List<GameObject> _pending;
	HashSet<GameObject> _seen;
	int _limit;
	bool _checkJoints;

	public static bool Visible( GameObject obj )
	{
		return obj.IsValid() && obj != obj.Scene && (obj.Flags & GameObjectFlags.Hidden) == 0 && !obj.Tags.Has("constraint");
	}

	void Filter( string text )
	{
		string key = text.ToLower();
		bool include = !key.StartsWith("-") && !key.StartsWith("!");
		if ( !include ) key = key.Substring(1);
		if ( key == "constraint" ) key = "constraints";
		if ( key == "parent" || key == "parents" ) key = "parented";
		if ( key == "wire" ) key = "wires";
		if ( include && key != "parented" && key != "wires" ) _checkJoints = true;
		if ( key == "all" )
		{
			if ( include ) _filters["constraints"] = _filters["parented"] = _filters["wires"] = true;
		}
		else _filters[key] = include;
	}

	bool Enabled( string key ) => _filters.ContainsKey(key) && _filters[key];

	bool Matches( Joint joint )
	{
		string kind = "other";
		if ( joint is FixedJoint ) kind = "weld";
		else if ( joint is HingeJoint ) kind = "axis";
		else if ( joint is BallJoint ) kind = "ballsocket";
		else if ( joint is SliderJoint ) kind = "slider";
		else if ( joint is WheelJoint ) kind = "wheel";
		else if ( joint is SpringJoint ) kind = joint.GameObject.Name == "elastic" ? "elastic" : "rope";
		return _filters.ContainsKey(kind) ? _filters[kind] : Enabled("constraints");
	}

	GameObject Endpoint( GameObject obj )
	{
		if ( !obj.IsValid() ) return null;
		var body = obj.GetComponentInParent<Rigidbody>();
		return body.IsValid() ? body.GameObject : obj;
	}

	void Add( GameObject obj )
	{
		if ( _pending.Count < _limit && Visible(obj) && obj.Scene == _start.Scene && _seen.Add(obj) )
			_pending.Add(obj);
	}

	// Counts include parallel constraints. Recursive results only visit each entity once.
	SW2Value Joints( GameObject obj, string op, int index, GameObject target )
	{
		int count = 0;
		var body = obj.GetComponent<Rigidbody>();
		var collider = body.IsValid() ? null : obj.GetComponent<Collider>();
		if ( body.IsValid() || collider.IsValid() )
		{
			var joints = body.IsValid() ? body.Joints : collider.Joints;
			foreach ( var joint in joints )
			{
				if ( !_vm.Charge(2) ) break;
				if ( !joint.IsValid() || !joint.Active || joint.IsBroken || !Matches(joint) ) continue;
				var a = Endpoint(joint.Object1);
				// A static map without a Rigidbody can have no native Object2.
				var b = Endpoint(joint.Object2);
				if ( !b.IsValid() && SW2World.IsWorld(joint.Body) ) b = joint.Body;
				var other = a == obj ? b : b == obj ? a : null;
				if ( !Visible(other) || other == obj || other.Scene != obj.Scene ) continue;
				if ( op == "walk" )
				{
					if ( !SW2World.IsWorld(other) ) Add(other);
					continue;
				}
				if ( op == "pair" && other != target ) continue;
				count++;
				if ( op == "pair" || op == "isconstrained" ) return SW2World.N(1);
				if ( count == index ) return SW2World.E(other);
			}
		}
		if ( op == "isweldedto" || op == "isconstrainedto" ) return SW2World.E(null);
		return SW2World.N(count);
	}

	void Wires( GameObject obj )
	{
		foreach ( var cable in obj.GetComponents<SWCable>() )
		{
			if ( !_vm.Charge(2) ) return;
			if ( cable.Active && cable.Source.IsValid() && cable.Target.IsValid() ) Add(cable.Source.GameObject);
		}
		var outputs = obj.GetComponent<SWCableOutputs>();
		if ( !outputs.IsValid() ) return;
		foreach ( var cable in outputs.Cables )
		{
			if ( !_vm.Charge(2) ) return;
			if ( cable.IsValid() && cable.Active && cable.Source.IsValid() && cable.Target.IsValid() ) Add(cable.Target.GameObject);
		}
	}

	SW2Value Children()
	{
		var result = SW2Value.Zero("r");
		foreach ( var child in _start.Children )
		{
			if ( !_vm.Charge(1) ) break;
			if ( Visible(child) && !result.Items.Store(result.Items.Keys.Count.ToString(),SW2World.E(child),true) ) break;
		}
		return result;
	}

	SW2Value Walk( bool includeSelf )
	{
		_pending = new List<GameObject>();
		_seen = new HashSet<GameObject>();
		_limit = includeSelf ? 128 : 129;
		var result = SW2Value.Zero("r");
		Add(_start);
		for ( int i=0; i<_pending.Count && _vm.Charge(4); i++ )
		{
			var obj = _pending[i];
			if ( includeSelf || i > 0 )
				result.Items.Store(result.Items.Keys.Count.ToString(),SW2World.E(obj),true);
			if ( _pending.Count == _limit ) continue;
			if ( Enabled("parented") )
			{
				Add(obj.Parent);
				foreach ( var child in obj.Children )
				{
					if ( !_vm.Charge(1) ) break;
					Add(child);
				}
			}
			if ( Enabled("wires") ) Wires(obj);
			if ( _checkJoints ) Joints(obj,"walk",0,null);
		}
		return result;
	}

	public SW2Value Run( SW2Signature sig, SW2Value[] args, SW2Runtime vm, Scene scene )
	{
		_vm = vm;
		_start = args[0].Object;
		if ( !Visible(_start) || _start.Scene != scene || SW2World.IsWorld(_start) ) return SW2Value.Zero(sig.Result);
		string op = sig.Name.ToLower();
		if ( op == "parent" ) return SW2World.E(Visible(_start.Parent) ? _start.Parent : null);
		if ( op == "children" ) return Children();
		if ( op == "getconnectedentities" )
		{
			if ( sig.Args == "er" )
			{
				foreach ( var value in args[1].Items.Values )
				{
					if ( !vm.Charge(1) ) break;
					if ( value.Kind == "s" ) Filter(value.S);
				}
			}
			else for ( int i=1; i<sig.Args.Length; i++ ) Filter(args[i].S);
			if ( _filters.Count == 0 || _filters.Count == 1 && Enabled("") ) Filter("all");
			return Walk(true);
		}
		if ( op == "isweldedto" ) Filter("weld");
		else if ( sig.Args.Contains("s") && args[1].S != "" ) Filter(args[1].S);
		else Filter("constraints");
		if ( op == "getconstraints" ) return Walk(false);
		if ( sig.Args == "ee" ) return Joints(_start,"pair",0,args[1].Object);
		int index = sig.Result == "e" ? 1 : 0;
		if ( sig.Args.EndsWith("n") ) index = (int)MathF.Floor(args[sig.Args.Length-1].N);
		return Joints(_start,op,index,null);
	}
}
