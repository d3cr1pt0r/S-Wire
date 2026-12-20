void CheckFxEmitter( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceFxEmitter>();
			var tab = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<SWTab>();
			tab.Present( tool );
			var sheet = tab.Descendants.OfType<UISheet>().First();
			sheet.Rebuild();
			var control = sheet.Descendants.OfType<ResourceSelectControl>().Single();
			// The editor test scene doesn't run Razor layout. Bind the native grid to the actual tool property.
			var grid = sheet.AddChild<UIResourceGrid>();
			grid.Property = control.Property;
			grid.Rebuild();
			t.Check( control.IsWideMode && grid.HasClass( "scrolls" ) && tool.EffectDef == "entities/particles/sparks.semit", "native FX picker defaults to sparks" );

			tool.EffectDef = "swire/effects/balloon_pop.semit";
			var obj = tool.Build( new GameObject(), Transform.Zero, true, true, tool.Settings() );
			var fx = obj.GetComponent<SWEffects>();
			t.Check( fx.EffectDef == tool.EffectDef, "place with selected effect" );
			var inspector = tab.AddChild<UISheet>();
			inspector.Target = fx;
			inspector.PropertyFilter = UISheet.PropertiesAndButtons;
			inspector.Rebuild();
			t.Check( inspector.Descendants.OfType<ResourceSelectControl>().Single().IsWideMode, "placed emitter uses the same picker" );
			fx.On = 1f;
			foreach ( string path in new string[] { /* EMITTERS */ } )
			{
				tool.EffectDef = path;
				grid.Tick();
				t.Check( grid.Children.Count( x => x.HasClass( "selected" ) ) == 1, "picker contains " + path );
				tool.Build( obj, obj.WorldTransform, false, false, tool.Settings() );
				var def = GameResource.Load<ScriptedEmitter>( path );
				t.Check( def.IsValid() && def.Prefab != null && fx.EffectDef == path, "update effect " + path );
				if ( !def.IsValid() || def.Prefab == null ) continue;
				fx.Evaluate( 1f );
				scene.GameTick( 0.02 );
				scene.GameTick( 0.08 );
				t.Check( fx.ParticlePath == def.Prefab.ResourcePath && scene.GetAllComponents<ParticleEffect>().Any( e => e.ParticleCount > 0 ), "emit particles " + path );
				fx.Enabled = false;
				scene.GameTick( 0.04 );
				t.Check( !scene.GetAllComponents<ParticleEffect>().Any(), "clear FX on disable " + path );
				fx.Enabled = true;
			}

			fx.EffectDef = "entities/particles/emitter/fire.semit";
			tool.Copy( fx );
			t.Check( tool.EffectDef == fx.EffectDef, "copy emitter selection" );
			var direction = new GameObject().AddComponent<SWVector>();
			direction.Offset = Vector3.Right;
			SWCable.Connect( direction, "Vector", fx, "Direction" );
			var source = new GameObject().AddComponent<SWValue>();
			source.Value = 0f;
			SWCable.Connect( source, "Out", fx, "Effect" );
			var names = new string[] { "sparks", "water_splash", "stomper_dust", "energy_orb" };
			for ( int i = 0; i < names.Length; i++ )
			{
				source.Value = i;
				scene.GameTick( 0.06 );
				fx.Evaluate( 1f );
				t.Check( fx.ParticlePath.EndsWith( "/fx_" + names[i] + ".prefab" ), "wired FX override " + i );
				var axis = i == 1 || i == 2 ? fx.Facing.Up : fx.Facing.Forward;
				t.Check( (axis - Vector3.Right).Length < 0.001f, "wired direction " + i );
			}
			SWCable.Unlink( fx, "Effect" );
			fx.Evaluate( 1f );
			t.Check( fx.ParticlePath == "particles/fire.prefab" && fx.EffectDef == tool.EffectDef, "disconnect restores picker" );
			t.Near( fx.Evaluate( 0.01f ), 0f, "respect FX delay" );
			fx.EffectDef = "swire/inputs/value.prefab";
			fx.Evaluate( 1f );
			t.Check( fx.ParticlePath == "entities/particles/fx_sparks.prefab", "reject a raw prefab as an effect" );
		}
	}
	finally { scene.Destroy(); }
}
