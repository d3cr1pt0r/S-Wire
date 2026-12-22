
void CheckStorage( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var a = new GameObject().AddComponent<SWArray>();
			a.Value = 13f;
			a.Append();
			a.Value = 42f;
			a.Append();
			var dupe = new GameObject().AddComponent<SWDupeDrive>();
			dupe.AllowWrite = 1f;
			SWCable.Connect( a, "Array", dupe, "Data" );
			dupe.Store();
			t.Check( dupe.Saved.Count == 2 && dupe.CountUsed == 2, "store actual array length" );
			dupe.AllowWrite = 0f;
			dupe.Clear();
			t.Check( !dupe.WriteCell( 2f, 19f ) && dupe.Saved.Count == 2, "dupe snapshot write protection" );
			a.Clear();
			t.Near( dupe.Read( 2f ), 42f, "array snapshot" );
			t.Near( a.Read( 2f ), 0f, "array clear" );
			var drive = new GameObject().AddComponent<SWDrive>();
			drive.AddrWrite = 3f;
			drive.Data = 15f;
			drive.Clk = 1f;
			drive.Evaluate( 0.02f );
			drive.Clk = 0f;
			var bus = new GameObject().AddComponent<SWExtendedBus>();
			SWCable.Connect( drive, "Memory", bus, "Memory8" );
			bus.WriteCell( 14f, 64f );
			bus.WriteCell( 15f, 67f );
			t.Near( bus.Read( 99f ), 15f, "bank eight offset" );
			t.Check( !bus.WriteCell( 100f, 1f ), "bank range end" );
			t.Check( bus.WriteCell( 98f, 27f ) && drive.Read( 2f ) == 27f, "extended bus write" );
			var disk = GameObject.Clone( "swire/memory/cd_disk.prefab" ).GetComponent<SWDisk>();
			disk.WorldPosition = Vector3.Up * 90f;
			var head = new GameObject().AddComponent<SWDiskHead>();
			head.Range = 100f;
			head.WorldPosition = Vector3.Left * 13f;
			SWSendLevel( head, "Write", 1f );
			SWSendLevel( head, "Value", 9f );
			t.Near( head.Evaluate( 0.02f ), 9f, "optical buffer" );
			t.Near( disk.Read(11264), 9, "optical disk write" );
			SWSendLevel( head, "Write", 0f );
			SWSendLevel( head, "Read", 1f );
			head.WorldPosition = Vector3.Right * 19f;
			t.Near( head.Evaluate( 0.02f ), 0f, "another track" );
			var plug = new GameObject().AddComponent<SWPlug>();
			var socket = new GameObject().AddComponent<SWSocketDevice>();
			var screen = new GameObject().AddComponent<SWScreen>();
			screen.TwoRows = true;
			SWCable.Connect( socket, "H", screen, "B" );
			plug.Input[7] = 18f;
			socket.Evaluate( 0.2f );
			t.Near( screen.B, 18f, "plug to socket" );
			plug.WorldPosition = Vector3.Right * 80f;
			socket.Evaluate( 0.2f );
			t.Near( screen.B, 0f, "pulling plug clears signal" );
			var jack = GameObject.Clone( "swire/connectors/socket.prefab" ).GetComponent<SWSocketDevice>();
			var lead = GameObject.Clone( "swire/connectors/plug.prefab" ).GetComponent<SWPlug>();
			jack.Channel = lead.Channel = 21;
			jack.BreakForce = 50f;
			lead.WorldPosition = jack.Seat;
			lead.Evaluate( 0.2f );
			t.Check( lead.Seated && lead.GetComponent<FixedJoint>().BreakForce == 50f, "optional socket break force" );
			lead.GetComponent<FixedJoint>().Destroy();
			lead.Evaluate( 0.2f );
			t.Check( !lead.Seated && !jack.Peer.IsValid(), "broken socket releases both ends" );
			var data = new GameObject().AddComponent<SWDataPlug>();
			var peer = new GameObject().AddComponent<SWDataSocket>();
			SWCable.Connect( drive, "Memory", peer, "Memory" );
			data.Evaluate( 0.2f );
			t.Check( data.WriteCell( 2f, 68f ) && drive.Read( 2f ) == 68f && data.Read( 2f ) == 68f, "data socket routes memory" );
			SWSendLevel( data, "A", 71f );
			SWSendLevel( peer, "H", 42f );
			data.Evaluate(0.02f); peer.Evaluate(0.02f);
			t.Check( data.Lines[7].Value == 42f && peer.Lines[0].Value == 71f && data.Read(2f) == 68f, "eight-way data lines alongside memory" );
			var left = new GameObject().AddComponent<SWDuplex>();
			var right = new GameObject().AddComponent<SWDuplex>();
			left.Evaluate(0.1f);
			t.Check(!left.Peer.IsValid(),"channel zero never pairs");
			left.Channel = right.Channel = 1;
			left.Input[1] = 3f;
			right.Input[0] = 9f;
			left.Evaluate( 0.1f );
			t.Check( left.Read( 0 ) == 9f && right.Read( 1 ) == 3f, "radio both ways" );
			var first = new GameObject().AddComponent<SWDrive>();
			var second = new GameObject().AddComponent<SWDrive>();
			Ownable.Set( first.GameObject, Connection.Local );
			Ownable.Set( second.GameObject, Connection.Local );
			first.Read( 0f );
			second.Read( 0f );
			t.Check( first.Volume.Path != null && first.Volume == second.Volume, "shared drive owner and ID" );
			second.DriveID = 1;
			second.Read( 0f );
			t.Check( first.Volume != second.Volume && first.Volume.Path != second.Volume.Path, "switch drive before read" );
		}
	}
	finally { scene.Destroy(); }
}
