// Visuals are reconstructed locally from the saved endpoints and bend anchors.
public sealed class SWLine
{
	LineRenderer _line;
	public void SetVisible( bool visible )
	{
		if ( _line.IsValid() && _line.Enabled != visible ) _line.Enabled = visible;
	}

	public void Draw( Vector3 start, Vector3 end, List<GameObject> anchors, List<Vector3> offsets, Color tint, float width )
	{
		if ( !_line.IsValid() )
		{
			var obj = new GameObject( true, "Wire cable" );
			obj.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			obj.NetworkMode = NetworkMode.Never;
			_line = obj.AddComponent<LineRenderer>();
			_line.UseVectorPoints = true;
			_line.VectorPoints = new List<Vector3>();
			_line.Face = SceneLineObject.FaceMode.Cylinder;
			_line.CylinderSegments = 6;
			_line.Width = width;
			_line.Color = tint;
			_line.Opaque = true;
			_line.Lighting = false;
			_line.CastShadows = false;
		}
		if ( anchors == null ) { _line.Color = tint; _line.Opaque = tint.a >= 1f; }
		var points = _line.VectorPoints;
		points.Clear();
		points.Add( start );
		for ( int i = 0; anchors != null && offsets != null && i < anchors.Count && i < offsets.Count; i++ )
		{
			var a = anchors[i];
			if ( a.IsValid() ) points.Add( a.WorldTransform.PointToWorld( offsets[i] ) );
		}
		points.Add( end );
	}

	public void Clear()
	{
		if ( _line.IsValid() ) _line.GameObject.Destroy();
		_line = null;
	}
}

// Incoming cables live on their receiver. Keep the reverse links on the
// source for host queries, including reference outputs without an SWOutput.
public sealed class SWCableOutputs : Component
{
	public HashSet<SWCable> Cables = new HashSet<SWCable>();
}

[Title( "Wire Cable" ), Icon( "cable" )]
public sealed class SWCable : Component
{
	[Property, Hide] public Component Source { get; set; }
	[Property, Hide] public Component Target { get; set; }
	// Old prefab instances can inherit new defaults. Their saved cables are
	// the evidence of which formerly permanent measurements they use.
	[Property, Hide] public bool ModePorts { get; set; }
	[Property, Hide] public bool SelectedMeasurements { get; set; }
	[Property, Hide] public string Output { get; set; }
	[Property, Hide] public string InputName { get; set; }
	[Property, Hide] public Vector3 From { get; set; }
	[Property, Hide] public Vector3 To { get; set; }
	[Property, Hide] public Color Tint { get; set; } = new Color( 0.1f, 0.65f, 1f );
	[Property, Hide] public float Width { get; set; } = 0.45f;
	[Property, Hide] public List<GameObject> Anchors { get; set; } = new List<GameObject>();
	[Property, Hide] public List<Vector3> Offsets { get; set; } = new List<Vector3>();

	SWCableOutputs _outgoing;
	void IndexSource()
	{
		_outgoing = Source.GameObject.GetComponent<SWCableOutputs>( true );
		if ( !_outgoing.IsValid() )
		{
			_outgoing = Source.GameObject.AddComponent<SWCableOutputs>( false );
			_outgoing.Flags |= ComponentFlags.NotNetworked | ComponentFlags.NotSaved | ComponentFlags.NotCloned | ComponentFlags.Hidden;
			_outgoing.Enabled = true;
		}
		_outgoing.Cables.Add(this);
	}

	SWPin _input;
	SWDevice _channel;
	SWPorts _delivery = new SWPorts();
	SWOutput _output;
	bool _down;
	SWLine _line = new SWLine();
	// Local tool feedback only. Never disable the cable or interrupt delivery.
	public bool Blinking { get; set; }

	public static SWCable At( Component target, string input )
	{
		if ( !target.IsValid() ) return null;
		foreach ( var cable in target.GameObject.GetComponents<SWCable>() )
			if ( cable.Enabled && cable.Target == target && cable.InputName == input ) return cable;
		return null;
	}

	public static bool Unlink( Component target, string input )
	{
		var old = At( target, input );
		if ( old == null ) return false;
		old.RemoveCable();
		return true;
	}

	void RemoveCable()
	{
		Enabled = false;
		Destroy();
	}

	// Only called on committed layout changes. The bound pin retains the old
	// type and slot for Detach, even after the device has published new pins.
	public static void ReconcileInputs( SWDevice target, SWPorts previous, NetDictionary<string, int> revisions )
	{
		if ( !Networking.IsHost || !target.IsValid() || !target.GameObject.IsValid() ) return;
		// Invalidate pending selections even for an unwired input. A delayed
		// request must not connect a new port that reused the old name.
		foreach ( var pin in previous.Inputs )
		{
			var current = SWPorts.Find( target, pin.Name, false );
			if ( current == null || current.Kind != pin.Kind ) revisions[pin.Name] = target.InputRevision( pin.Name ) + 1;
		}
		bool removed = false;
		foreach ( var cable in target.GameObject.GetComponents<SWCable>( true ).ToList() )
		{
			if ( cable.Target != target || !cable.Enabled || cable._input == null ) continue;
			var current = SWPorts.Find( target, cable.InputName, false );
			if ( current != null && current.Kind == cable._input.Kind &&
				current.Compatible( SWPorts.Find( cable.Source, cable.Output, true ), cable.Source ) )
			{
				cable._input.Slot = current.Slot;
				continue;
			}
			cable.RemoveCable();
			removed = true;
		}
		if ( removed && target.GameObject.Network.Active ) target.GameObject.Network.Refresh();
	}

	// Cables belong to receivers. Include references and indexed views, which
	// never enter SWOutput.Connections. Snapshot once per committed edit.
	public static void ReconcileOutputs( SWDevice source, SWPorts previous, NetDictionary<string, int> revisions )
	{
		if ( !Networking.IsHost || !source.IsValid() || !source.GameObject.IsValid() ) return;
		var retired = new HashSet<string>();
		foreach ( var pin in previous.Outputs )
		{
			var current = SWPorts.Find( source, pin.Name, true );
			if ( current != null && current.Kind == pin.Kind && current.Reference == pin.Reference ) continue;
			retired.Add( pin.Name );
			revisions[pin.Name] = source.OutputRevision( pin.Name ) + 1;
		}
		if ( retired.Count == 0 ) return;
		var owners = new HashSet<GameObject>();
		// Disabled receivers also own saved cables and may be re-enabled later.
		var cables = source.Scene.GetComponentsInChildren<SWCable>( true ).Where( c => c.Source == source && retired.Contains( c.Output ) ).ToList();
		foreach ( var cable in cables )
		{
			if ( !cable.IsValid() || !cable.Enabled ) continue;
			owners.Add( cable.GameObject );
			cable.RemoveCable();
		}
		foreach ( var owner in owners )
			if ( owner.IsValid() && owner.Network.Active ) owner.Network.Refresh();
	}

	public static SWCable Connect( Component source, string output, Component target, string input )
	{
		if ( !Networking.IsHost || !source.IsValid() || !target.IsValid() || source.Scene != target.Scene ) return null;
		var pin = SWPorts.Find( target, input, false );
		if ( pin == null || !pin.Compatible( SWPorts.Find( source, output, true ), source ) ) return null;
		Unlink( target, input );
		var cable = target.GameObject.AddComponent<SWCable>( false );
		cable.Source = source;
		cable.ModePorts = true;
		cable.SelectedMeasurements = source is SWBeacon;
		cable.Target = target;
		cable.Output = output;
		cable.InputName = input;
		cable.Enabled = true;
		return cable;
	}

	void Bind()
	{
		if ( _input != null || !Source.IsValid() || !Target.IsValid() || Target.GameObject != GameObject ) return;
		if ( Target is SWCameraControl && InputName=="Zoom" ) InputName="FOV";
		if ( Source is SWCameraControl && Output=="XYZ" ) Output="HitPos";
		if ( Target is SWLcd )
		{
			if ( InputName=="Character" ) InputName="Char";
			if ( InputName=="Clear" ) InputName="Reset";
		}
		if ( !ModePorts )
		{
			if ( !Source.Active || !Target.Active ) return;
			if ( Target is SWLineConnector receiver && InputName == "In" ) receiver.ArrayInput = true;
			if ( Source is SWLineConnector sender && Output == "Out" ) sender.ArrayInput = true;
			if ( Target is SWVectorThruster jet && (InputName == "Pitch" || InputName == "Yaw") )
				jet.AngleInputs = true;
			if ( Source is SWRanger ranger )
			{
				ranger.RestoreMeasurement( Output );
			}
			if ( Source is SWButtonBase button && (Output == "Entity" || Output == "EntID") )
			{
				button.OutputEntity = true;
			}
			if ( Target is SWAngleGate angles )
			{
				if ( angles.Operation == SWAngleOp.Scale && InputName == "Scalar" ) InputName = "B";
				if ( angles.Operation == SWAngleOp.ClampAngles ) InputName = InputName == "B" ? "Min" : InputName == "C" ? "Max" : InputName;
			}
			if ( Target is SWVectorGate vectorGate )
			{
				InputName = vectorGate.LegacyInput( InputName );
			}
			if ( Target is SWText textGate )
			{
				InputName = textGate.LegacyInput( InputName );
			}
			ModePorts = true;
		}
		if ( Source is SWBeacon beacon && !SelectedMeasurements )
		{
			if ( !Source.Active || !Target.Active ) return;
			beacon.RestoreMeasurement( Output );
			SelectedMeasurements = true;
		}
		var pin = SWPorts.Find( Target, InputName, false );
		var output = SWPorts.Find( Source, Output, true );
		if ( pin == null || !pin.Compatible( output, Source ) ) return;
		_input = pin;
		IndexSource();
		if ( Target is SWDevice device ) device.WireChanged( pin.Name, true );
		// Numbered finder outputs drive a normal flag or a Beacon Sensor by channel.
		if ( output.Reference || pin.BeaconInput && output.Slot > 0 && Source is SWFinder )
		{
			// A cable owns its indexed view. Save the original device and port name
			// so copies reconnect to their own channel, never a transient helper.
			Component provider = output.Provider ?? Source;
			if ( output.Slot > 0 && Source is SWDevice owner )
			{
				var view = new GameObject( true, "Wire channel" );
				view.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
				view.NetworkMode = NetworkMode.Never;
				if ( output.Kind == SWLink.Array )
				{
					var array = view.AddComponent<SWArrayChannel>();
					if ( owner is SWLineConnector ) array.Capacity = 4096;
					array.Device = owner;
					array.Refresh();
					_channel = array;
				}
				else if ( output.Kind == SWLink.Text )
				{
					var text = view.AddComponent<SWTextChannel>();
					text.Device = owner;
					text.Slot = output.Slot;
					_channel = text;
				}
				else
				{
					var channel = view.AddComponent<SWChannelSource>();
					channel.Device = owner;
					channel.Slot = output.Slot;
					_channel = channel;
				}
				provider = _channel;
			}
			_delivery.Deliver( Target, pin, 0f, false, provider );
		}
		else if ( output.Port != null )
		{
			_output = output.Port;
			_output.Connections.Add( this );
			Deliver( _output.Value );
		}
	}

	protected override void OnEnabled()
	{
		if ( Networking.IsHost ) Bind();
	}

	public void Deliver( float value )
	{
		if ( _input == null || !Target.IsValid() || !Target.Active ) return;
		bool down = value > 0.5f;
		_delivery.Deliver( Target, _input, value, down && !_down, null );
		_down = down;
	}

	bool InvalidModeBinding()
	{
		bool dynamicInput = Target is SWDevice device && device.TracksInputChanges;
		bool dynamicOutput = Source is SWDevice sender && sender.TracksOutputChanges;
		if ( !dynamicInput && !dynamicOutput ) return false;
		var input = SWPorts.Find( Target, InputName, false );
		var output = SWPorts.Find( Source, Output, true );
		if ( input == null || output == null ) return dynamicInput && input == null || dynamicOutput && output == null;
		return !input.Compatible( output, Source );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( !Source.IsValid() || !Target.IsValid() )
		{
			// Undo destroys the source object. Its outgoing cables live on
			// surviving receivers, which need their own network refresh.
			var owner = GameObject;
			bool refresh = Source is SWServo || Source is SWDevice a && (a.TracksInputChanges || a.TracksOutputChanges) ||
				Target is SWDevice b && (b.TracksInputChanges || b.TracksOutputChanges);
			RemoveCable();
			if ( refresh && owner.IsValid() && owner.Network.Active ) owner.Network.Refresh();
			return;
		}
		// Rebuild the local index for cables that survived a script hotload.
		if ( _input != null && !_outgoing.IsValid() ) IndexSource();
		if ( _input == null )
		{
			Bind();
			// Older saves can contain inputs absent from the committed layout.
			// Wait until both endpoints are loaded before discarding them.
			if ( _input == null && Source.Active && Target.Active && InvalidModeBinding() )
			{
				var owner = GameObject;
				RemoveCable();
				if ( owner.Network.Active ) owner.Network.Refresh();
				return;
			}
		}
		if ( _channel is SWArrayChannel array && array.Refresh() )
			_delivery.Deliver( Target, _input, 0f, false, array );
		var button = Source as ButtonEntity;
		if ( button != null ) Deliver( button.Active && button.IsPressed ? 1f : 0f );
		else if ( Source is HoverballEntity ball )
		{
			float z = ball.WorldPosition.z;
			Deliver( !ball.Active ? 0f : Output == "Z" ? z : Output == "TargetZ" ? ball.TargetZ : ball.TargetZ - z );
		}
	}

	// Keep the end of a cable on its device after a smaller case is fitted.
	Vector3 Endpoint( Component device, Vector3 local )
	{
		if ( device is SWDevice chip && chip.BodyId != 0 )
		{
			var box = chip.GetComponent<BoxCollider>();
			if ( !box.IsValid() ) return device.WorldTransform.PointToWorld( local );
			var size = box.Scale;
			local.x = Math.Clamp(local.x,-size.x*0.49f,size.x*0.49f);
			local.y = Math.Clamp(local.y,-size.y*0.49f,size.y*0.49f);
			local.z = Math.Clamp(local.z,0f,size.z);
		}
		return device.WorldTransform.PointToWorld(local);
	}
	protected override void OnUpdate()
	{
		if ( !Source.IsValid() || !Target.IsValid() ) { _line.Clear(); return; }
		_line.Draw( Endpoint( Target, To ), Endpoint( Source, From ), Anchors, Offsets, Tint, Width );
		_line.SetVisible( !Blinking || Time.Now % 0.5f < 0.25f );
	}

	public void Rebind()
	{
		if ( !Networking.IsHost || !Active ) return;
		Detach();
		Bind();
		if ( _input == null ) { Enabled = false; Destroy(); }
	}

	protected override void OnDisabled()
	{
		_line.Clear();
		Detach();
	}

	void Detach()
	{
		if ( _outgoing.IsValid() )
		{
			_outgoing.Cables.Remove(this);
			if ( _outgoing.Cables.Count == 0 ) _outgoing.Destroy();
		}
		_outgoing = null;
		if ( _output != null ) _output.Connections.Remove( this );
		if ( _input != null && Target.IsValid() )
		{
			if ( Target is SWDevice device ) device.WireChanged( _input.Name, false );
			_delivery.Release( Target, _input );
		}
		if ( _channel.IsValid() ) _channel.GameObject.Destroy();
		_channel = null;
		_output = null;
		_input = null;
		_down = false;
	}
}
