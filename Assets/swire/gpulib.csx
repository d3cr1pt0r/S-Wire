// Wiremod wire/gpulib.lua and wire/wiremonitors.lua use a 1024-unit drawing plane.
// Here X is the picture's vertical axis and -Y points right, as in SWScreenFit.
public sealed class SWGpuFace
{
	public GameObject Target;
	public Vector3 Center;
	public Rotation Tilt = Rotation.Identity;
	public Vector2 Size;
	public Transform Frame
	{
		get
		{
			// A prop can be stretched independently along each local axis.
			var scale = Target.WorldScale;
			var axes = new Vector3((scale*Tilt.Forward).Length,(scale*Tilt.Left).Length,(scale*Tilt.Up).Length);
			return new Transform(Target.WorldTransform.PointToWorld(Center),Target.WorldRotation*Tilt,axes);
		}
	}

	public bool Measure( GameObject obj )
	{
		Target = obj;
		Tilt = Rotation.Identity;
		if ( !obj.IsValid() ) return false;
		var device = obj.GetComponent<SWDevice>();
		var fit = device.IsValid() ? device.ScreenFace : null;
		if ( fit != null )
		{
			Center = fit.Center;
			Size = fit.Face;
			if ( device is SWLcd lcd && !lcd.CreateFlat )
			{
				Tilt = Rotation.FromPitch(-90);
				Center = Vector3.Up * (fit.Size.x * 0.5f) + Tilt * Center;
			}
			return true;
		}

		// WireGPU_FromBox uses the shortest axis as the normal and the longest as width.
		var box = obj.GetComponent<BoxCollider>();
		var renderer = obj.GetComponent<ModelRenderer>();
		Vector3 dim;
		if ( box.IsValid() ) { Center = box.Center; dim = box.Scale; }
		else if ( renderer.IsValid() && renderer.Model != null )
		{
			Center = renderer.Model.Bounds.Center;
			dim = renderer.Model.Bounds.Size;
		}
		else return false;
		var normal = dim.z <= dim.x && dim.z <= dim.y ? Vector3.Up :
			dim.x <= dim.y ? Vector3.Forward : Vector3.Left;
		var vertical = normal == Vector3.Forward ? Vector3.Up : Vector3.Forward;
		var across = Vector3.Cross(normal,vertical);
		if ( MathF.Abs(Vector3.Dot(dim,vertical)) > MathF.Abs(Vector3.Dot(dim,across)) ) vertical = across;
		Tilt = Rotation.LookAt(vertical,normal);
		Center += normal * (Vector3.Dot(dim,normal) * 0.5f);
		Size = new Vector2(MathF.Abs(Vector3.Dot(dim,vertical)),MathF.Abs(Vector3.Dot(dim,Tilt.Left))) - Vector2.One * 0.5f;
		return Size.x > 0 && Size.y > 0;
	}
}

[Icon( "memory" ), Title( "Wire GPULib Switcher" )]
public sealed class SWGpuSwitcher : SWDevice
{
	public override string DeviceName => "GPULib Switcher";
	public static bool Supports( SWDevice d ) => d is SWScreen || d is SWTextScreen || d is SWDigital ||
		d is SWConsole || d is SWLcd || d is SWScope || d is SWGraphics || d is SWTablet;

	[Sync(SyncFlags.FromHost)] public GameObject Screen { get; private set; }
	[Sync(SyncFlags.FromHost)] public GameObject Target { get; private set; }
	[Sync(SyncFlags.FromHost)] public bool Routing { get; private set; }
	public SWDevice InputTarget { get; set; }
	public SWOutput Resolution { get; set; } = new SWOutput();
	public SWGpuFace Face = new SWGpuFace();
	public override GameObject Marked => Screen;
	public override GameObject EntityAt( int slot ) => slot == 1 ? Target : Screen;
	public override Vector3 PositionAt( int slot )
	{
		if ( !Target.IsValid() ) return Vector3.Zero;
		if ( slot == 2 ) return Face.Center;
		var a = Face.Tilt.Angles();
		return new Vector3(a.pitch,a.yaw,a.roll);
	}
	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Link("Target",SWLink.Entity) ) InputTarget = p.Source as SWDevice;
		p.Reference("Screen",SWLink.Entity);
		p.Reference("Target",SWLink.Entity,1);
		p.Reference("LocalPosition",SWLink.Vector,2);
		p.Reference("LocalAngle",SWLink.Angle,3);
		p.Output("Resolution",Resolution);
	}

	protected override void Step( float dt )
	{
		var link = LinkedObject;
		var device = CanChange(link) ? link.GetComponent<SWDevice>() : null;
		Screen = device.IsValid() && device.Active && Supports(device) && device.ScreenFace != null ? link : null;
		// Additional controllers report the screen's actual destination. Only
		// the active controller may move its face, including on joining clients.
		var owner = Screen.IsValid() ? device.Projector : null;
		bool observing = owner.IsValid() && owner != this;
		var requested = observing ? owner.Target : Screen.IsValid() ? Resolve(InputTarget) : null;
		if ( !CanChange(requested) || !Face.Measure(requested) ) Face.Measure(Screen);
		Target = Face.Target;
		Routing = !observing && Target.IsValid() && Target != Screen;
		RefreshRoute();
		Send(Resolution,Target.IsValid() ? Face.Size.x / 1024f : 0f);
	}

	// Only the visual children travel. Text, texture ownership, physics and wires
	// stay with the original screen. Recompute the world frame on each peer.
	SWDevice _source;
	GameObject _surface;
	SWInteractiveAdapter _pointer;
	Vector2 _textSize;
	void RefreshRoute()
	{
		var next = Routing && Screen.IsValid() && Target.IsValid() && Screen != Target ? Screen.GetComponent<SWDevice>() : null;
		if ( _source != next || _pointer.IsValid() && _pointer.GameObject != Target ) Restore();
		if ( !next.IsValid() || !next.Active || next.ScreenFace == null || _source.IsValid() ) return;
		if ( next.Projector.IsValid() && next.Projector != this ) return;
		_source = next;
		next.Projector = this;
		_surface = next.GameObject.Children.FirstOrDefault(x => x.Name == "Lens" || x.Name == "Surface" || x.Name == "Glass");
		if ( next is SWTablet tablet )
		{
			_pointer = Target.AddComponent<SWInteractiveAdapter>(false);
			_pointer.Flags |= ComponentFlags.NotNetworked | ComponentFlags.NotSaved | ComponentFlags.NotCloned | ComponentFlags.Hidden;
			_pointer.Device = tablet;
			_pointer.Enabled = true;
		}
	}
	protected override void OnUpdate()
	{
		if ( !Networking.IsHost )
		{
			if ( !Face.Measure(Target) ) { Restore(); return; }
			RefreshRoute();
		}
		if ( _source == null ) return;
		if ( !_source.IsValid() || !_source.Active || !Target.IsValid() ) { Restore(); return; }
		var frame = Face.Frame;
		var up = frame.Rotation.Up;
		if ( _surface.IsValid() )
		{
			bool rotated = _source is SWConsole || _source is SWLcd;
			var area = new Vector3(Face.Size.x,Face.Size.y,0.01f) * frame.Scale;
			if ( rotated ) area = new Vector3(area.y,area.x,area.z);
			var rotation = rotated ? frame.Rotation * Rotation.FromYaw(-90) : frame.Rotation;
			_surface.WorldTransform = new Transform(frame.Position + up * 0.025f,rotation,area / 50f);
		}
		var text = _source.Display;
		if ( text.IsValid() )
		{
			text.GameObject.WorldTransform = new Transform(frame.Position + up * 0.045f,frame.Rotation * Rotation.FromPitch(90),new Vector3(frame.Scale.z,frame.Scale.y,frame.Scale.x));
			if ( _textSize != Face.Size )
			{
				_textSize = Face.Size;
				SWScreenFit.FitText(text,false,_textSize);
			}
		}
	}
	void Restore()
	{
		if ( _pointer.IsValid() ) _pointer.Destroy();
		_pointer = null;
		if ( _source.IsValid() && _source.Projector == this )
		{
			_source.Projector = null;
			if ( _source is SWLcd lcd ) lcd.ResizeCase();
			else if ( _source.ScreenFace != null ) _source.ScreenFace.Apply(_source);
		}
		_source = null;
		_surface = null;
		_textSize = Vector2.Zero;
	}
	protected override void OnDisabled()
	{
		Restore();
		base.OnDisabled();
	}
	protected override void ReleaseOutputs()
	{
		Routing = false;
		Screen = Target = null;
		Send(Resolution,0);
	}
}
