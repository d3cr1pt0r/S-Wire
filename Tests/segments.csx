void CheckSevenSegment( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceDecoder>();
			tool.Housing = 43;
			var sheet = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<UISheet>();
			sheet.Target = tool;
			sheet.PropertyFilter = UISheet.PropertiesAndButtons;
			sheet.Rebuild();
			t.Check( !sheet.Descendants.OfType<SWModelPicker>().Any(), "no chip picker for seven segment" );
			tool.Ink = Color.Red;
			tool.OffColor = new Color( 0.02f, 0.03f, 0.04f );
			var wall = new GameObject();
			var tx = SWPlacement.Placement( new Vector3( 50, 0, 20 ), Vector3.Backward, Vector3.Forward, 0 );
			tool.Preview( wall, Transform.Zero );
			tool.Preview( wall, tx );
			var preview = scene.GetAllComponents<ModelRenderer>().ToList();
			t.Check( tool.ModelId == 0 && preview.Count == 7 && !scene.GetAllComponents<Collider>().Any(), "seven visual bars in preview, no chip or collision" );
			t.Check( preview.Count( bar => bar.Tint == Color.Red ) == 6, "preview shows zero in the chosen color" );

			var obj = tool.Build( wall, tx, true, true, tool.Settings() );
			var d = obj.GetComponent<SWDecoder>();
			t.Check( d.BodyId == 0 && obj.GetComponents<HullCollider>().Count() == 7 && !obj.GetComponent<BoxCollider>().IsValid(), "seven hulls and no backing plate" );
			t.Check( d.Bars.Length == 7 && obj.GetComponentsInChildren<ModelRenderer>().Count() == 7, "only the segments are visible" );
			t.Near( obj.GetBounds().Size.z, tool.Depth, "upright digit height" );
			t.Near( obj.GetBounds().Size.y, tool.Span, "upright digit width" );
			foreach ( var bar in d.Bars )
			{
				t.Check( !bar.Model.IsError && preview.Any( p => p.Model == bar.Model && (p.WorldPosition - bar.WorldPosition).Length < 0.001f ),
					"preview matches placed bar " + bar.GameObject.Name );
				var hit = scene.Trace.FromTo( bar.WorldPosition + tx.Up * 5, bar.WorldPosition - tx.Up * 5 ).Run();
				t.Check( hit.GameObject == obj && tool.Match( hit.GameObject ) == d, "bar selects the indicator " + bar.GameObject.Name );
			}
			foreach ( float x in new float[] { 5, -5 } )
			{
				var gap = tx.PointToWorld( new Vector3( x, 0, 0 ) );
				t.Check( !scene.Trace.FromTo( gap + tx.Up * 5, gap - tx.Up * 5 ).Run().Hit, "open gap between bars" );
			}
			var tip = tx.PointToWorld( new Vector3( 0, 4.7f, 0 ) );
			var corner = tx.PointToWorld( new Vector3( 0, 5, 0 ) );
			t.Check( scene.Trace.FromTo( tip + tx.Up * 5, tip - tx.Up * 5 ).Run().GameObject == obj &&
				!scene.Trace.FromTo( corner + tx.Up * 5, corner - tx.Up * 5 ).Run().Hit, "beveled end and gap at the junction" );
			tool.Enabled = false;
			scene.GameTick( 0.04 );
			t.Check( scene.GetAllComponents<ModelRenderer>().Count() == 7, "preview removed with tool" );

			var digits = new string[] { "ABCDEF", "BC", "ABDEG", "ABCDG", "BCFG", "ACDFG", "ACDEFG", "ABC", "ABCDEFG", "ABCDFG" };
			for ( int i = 0; i < digits.Length; i++ )
			{
				d.Digit = 10 + i;
				scene.GameTick( 0.04 );
				foreach ( var bar in d.Bars )
				{
					string name = bar.GameObject.Name;
					bool lit = digits[i].Contains( name );
					t.Check( bar.Tint == (lit ? tool.Ink : tool.OffColor) && SWPorts.Find( d, name, true ).Port.Value == (lit ? 1f : 0f),
						"digit " + i + " bar and output " + name );
				}
			}
			var source = new GameObject().AddComponent<SWValue>();
			source.Value = 1;
			d.Manual = true;
			foreach ( var bar in d.Bars )
			{
				string name = bar.GameObject.Name;
				SWCable.Connect( source, "Out", d, name );
				scene.GameTick( 0.06 );
				t.Check( bar.Tint == d.Ink && d.Bars.Count( b => b.Tint == d.Ink ) == 1, "manual bar " + name );
				SWCable.Unlink( d, name );
			}
			scene.GameTick( 0.04 );
			t.Check( d.Lit == 0 && d.Bars.All( bar => bar.Tint == d.OffColor ), "manual bars released" );
			tool.Enabled = true;
			source.Value = 5;
			var wire = SWCable.Connect( source, "Out", d, "Digit" );
			tool.Ink = Color.Green;
			tool.OffColor = Color.Blue;
			tool.Build( obj, tx, true, false, tool.Settings() );
			scene.GameTick( 0.06 );
			t.Check( SWCable.At( d, "Digit" ) == wire && d.Bars[0].Tint == Color.Green && d.Bars[1].Tint == Color.Blue,
				"updating a placed digit changes both colors and preserves wiring" );

			var old = new GameObject( false, "Saved digit" );
			var box = old.AddComponent<BoxCollider>();
			var lens = new GameObject( true, "Lens" );
			lens.Parent = old;
			var saved = old.AddComponent<SWDecoder>();
			saved.DefaultHousing = 43;
			old.Enabled = true;
			saved.Enabled = false;
			saved.Enabled = true;
			t.Check( !box.Enabled && !lens.Enabled && saved.BodyId == 0 && saved.Bars.Length == 7 &&
				old.GetComponents<HullCollider>().Count() == 7, "old chip upgrades once" );
		}
	}
	finally { scene.Destroy(); }
}
