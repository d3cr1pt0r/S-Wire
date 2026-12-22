// Stable ids and source MDL bounds from Tools/import_wire_models.py --optical.
// Visible bounds omit the gap between the spindle origin and lower face.
public sealed class SWDiskShape
{
	public const int Medium = 441;
	public const int Sides = 32;
	static readonly string[] Names = "Small|Medium|Large|Huge".Split('|');
	static readonly string[] Finishes = "Wiremod|Black|Sky|CD-R|Data Disk|BlackFOX|Phoenix|Silver stripe|Bright stripe".Split('|');
	public static bool Known( int id ) => id >= 440 && id <= 443;
	public static string Name( int id ) => Names[id-440];
	public static string Finish( int skin ) => Finishes[skin];
	public static string Group( int skin ) => skin == 0 ? "default" : "finish" + skin;
	public static Model Stock( int id ) => Model.Load( "wiremodels/optical/" + Name(id).ToLowerInvariant() + ".vmdl" );

	public Model Model;
	public BBox Bounds;
	public float Hole, Mass;
	public bool Sampled => Hole == 0;
	public SWDiskShape( int id )
	{
		Model = Stock( id );
		Vector3 size;
		if ( id == 440 ) { size = new Vector3(40.80671f,40.97938f,3.08153f); Hole = 6.1613f; Mass = 6; }
		else if ( id == 441 ) { size = new Vector3(70.62115f,70.92155f,3.09155f); Hole = 6.1634f; Mass = 14; }
		else if ( id == 442 ) { size = new Vector3(100.47172f,100.9f,3.1304f); Hole = 6.1872f; Mass = 20; }
		else { size = new Vector3(200.71021f,201.56788f,3.1317f); Hole = 6.0474f; Mass = 38; }
		Bounds = BBox.FromPositionAndSize( Vector3.Up * size.z * 0.5f, size );
	}
	SWDiskShape( Model model )
	{
		Model = model;
		Bounds = model.Bounds;
		Mass = model.Physics.Parts[0].Mass;
	}

	public static SWDiskShape Sample( string path, string group )
	{
		if ( string.IsNullOrEmpty(path) || !path.EndsWith(".vmdl") || path != path.Trim() || path.Contains(":") ) return null;
		var model = SWModel.Custom( path );
		if ( model == null || model.Physics == null || model.Physics.Parts.Count != 1 ) return null;
		if ( group == null || group.Length > 128 || group != "" && model.GetMaterialGroupIndex(group) < 0 ) return null;
		var size = model.Bounds.Size;
		if ( !(size.x >= 2 && size.y >= 2 && size.z > 0 && model.Bounds.Center.Length <= 1024) ) return null;
		// All possible layouts must fit signed slot addresses, even after reconfiguration.
		var max = new SWDiskLayout( model.Bounds, 1, 0 );
		if ( max.Tracks > 320 || (long)max.Sectors * max.Stacks * SWDiskLayout.Stride > int.MaxValue ) return null;
		return new SWDiskShape( model );
	}

	public void Fit( GameObject obj )
	{
		int i = 0;
		var bounds = Model.Bounds;
		foreach ( var hull in obj.GetComponents<HullCollider>(true) )
		{
			hull.Enabled = false;
			if ( Sampled ) continue;
			var points = new List<Vector3>();
			float rim = bounds.Size.x * 0.5f;
			for ( int j = i; j <= i+1; j++ )
			{
				float a = j * (2f*MathF.PI/Sides);
				var axis = new Vector3( MathF.Cos(a), MathF.Sin(a), 0 );
				for ( int face = 0; face < 2; face++ )
				{
					float z = face == 0 ? bounds.Mins.z : bounds.Maxs.z;
					points.Add( axis * Hole + Vector3.Up * z );
					points.Add( axis * rim + Vector3.Up * z );
				}
			}
			hull.Points = points;
			hull.Enabled = true;
			i++;
		}
		var collider = obj.GetComponent<ModelCollider>(true);
		if ( Sampled )
		{
			if ( !collider.IsValid() ) collider = obj.AddComponent<ModelCollider>(false);
			collider.Model = Model;
			collider.Enabled = true;
		}
		else if ( collider.IsValid() ) collider.Enabled = false;
		var body = obj.GetComponent<Rigidbody>(true);
		if ( body.IsValid() && Mass > 0 ) body.MassOverride = Mass;
	}
}

[Icon( "album" ), Title( "Wire Optical Disk" )]
public sealed class SWDisk : SWMemoryEndpoint
{
	public override string DeviceName => "Optical Disk";
	public SWDiskLock Dock { get; set; }
	[Property, ClientEditable, Title("Block spacing"), Range(1,16), Step(1)] public int Spacing { get; set; } = 4;
	[Property, ClientEditable, Title("Inner radius"), Range(1,48), Step(1)] public float InnerRadius { get; set; } = 10f;
	[Property, Hide] public int Finish { get; set; }
	[Property, Hide] public string PropFinish { get; set; } = "";

	SWDiskShape _shape;
	SWDiskLayout _layout;
	int _id, _finish = -1;
	string _path, _group;
	SWDiskContents _contents;
	public SWDiskContents Contents
	{
		get
		{
			if ( !_contents.IsValid() && Networking.IsHost )
			{
				_contents = GameObject.GetOrAddComponent<SWDiskContents>();
				_contents.Flags |= ComponentFlags.NotNetworked;
			}
			return _contents;
		}
	}
	public SWDiskShape Shape
	{
		get
		{
			int id = SWDiskShape.Known(BodyId) ? BodyId : SWDiskShape.Medium;
			if ( _shape == null || _id != id || _path != CustomModel || _group != PropFinish )
			{
				_id = id;
				_path = CustomModel;
				_group = PropFinish;
				_shape = SWDiskShape.Sample( _path, _group ) ?? new SWDiskShape( id );
				_layout = null;
			}
			return _shape;
		}
	}
	public SWDiskLayout Geometry
	{
		get
		{
			var shape = Shape;
			int spacing = Math.Clamp( Spacing, 1, 64 );
			float radius = Math.Max( 0, SWMath.Clean( InnerRadius ) );
			if ( _layout == null || _layout.Spacing != spacing || _layout.Radius != radius )
				_layout = new SWDiskLayout( shape.Bounds, spacing, radius );
			return _layout;
		}
	}
	// A newly placed weld enters the native joint list at the next physics step.
	public bool Constrained( Rigidbody body )
	{
		if ( !body.MotionEnabled || body.Joints.Any() ) return true;
		var weld = GetComponentInChildren<FixedJoint>();
		return weld.IsValid() && weld.Active && !weld.IsBroken;
	}
	public string Summary()
	{
		string text = Geometry.Summary;
		var body = GetComponent<Rigidbody>();
		if ( !Dock.IsValid() && body.IsValid() && Constrained(body) )
			text += "\nUnfreeze this disk and remove welds or other constraints to seat it.";
		if ( _contents.IsValid() && _contents.Used > SWDiskContents.CopyLimit ) text += "\nToo much data to duplicate. Clear some slots.";
		return text;
	}
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void RejectCopy()
	{
		Notices.AddNotice( "info", "Paste cancelled. Check the disk model and data. A copy can hold 4,096 nonzero slots per disk.", 5f );
	}
	public bool ValidCopy()
	{
		if ( !SWDiskShape.Known(BodyId) || Housing != 0 && Housing != BodyId || Finish < 0 || Finish > 8 ||
			!float.IsFinite(InnerRadius) || InnerRadius < 0 || Spacing < 1 || Spacing > 64 ) return false;
		if ( CustomModel != "" && !Shape.Sampled || CustomModel == "" && PropFinish != "" ) return false;
		if ( GetComponents<SWDiskContents>(true).Count() > 1 ) return false;
		return Contents.Fits( new SWDiskLayout( Shape.Bounds, 1, 0 ) );
	}

	public void FitBody()
	{
		Shape.Fit( GameObject );
		_finish = -1;
		Paint();
	}
	[Rpc.Host]
	public void ChangeFinish( int finish )
	{
		if ( !Networking.IsHost || !Active || Rpc.Caller == null || !OwnableExtensions.HasAccess(GameObject, Rpc.Caller) ||
			GetComponentInParent<Player>().IsValid() || Shape.Sampled || finish < 0 || finish > 8 ) return;
		Finish = finish;
		Paint();
		GameObject.Network.Refresh();
	}
	public void Paint()
	{
		if ( !HousingRenderer.IsValid() ) return;
		_finish = Math.Clamp( Finish, 0, 8 );
		HousingRenderer.MaterialGroup = Shape.Sampled ? PropFinish : SWDiskShape.Group(_finish);
	}
	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( _finish != Math.Clamp(Finish,0,8) ) Paint();
	}

	protected override void ReleaseOutputs()
	{
		if ( Dock.IsValid() ) Dock.DiskRemoved(this);
		base.ReleaseOutputs();
	}

	public int AddressAt( Vector3 point ) => Geometry.AddressAt( WorldTransform.PointToLocal( point ) );
	public override float Read( float address )
	{
		if ( !Networking.IsHost || !(address >= 0 && address < Geometry.Capacity) ) return 0f;
		return Contents.Read( Geometry.Block( (int)address ), (int)address % SWDiskLayout.Stride );
	}
	public override bool WriteCell( float address, float value )
	{
		if ( !Networking.IsHost || !(address >= 0 && address < Geometry.Capacity) ) return false;
		return Contents.Store( Geometry.Block( (int)address ), (int)address % SWDiskLayout.Stride, value );
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Memory" );
	}
}
