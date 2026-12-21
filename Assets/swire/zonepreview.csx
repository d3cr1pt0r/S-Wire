public enum SWZoneMode
{
	Off,
	Contextual,
	[Title( "My Triggers" )] MyTriggers
}

// Local, single-frame overlays. Nothing to spawn, save, trace or remove.
public static class SWZonePreview
{
	static readonly Material Fill = Material.Load( "materials/dev/primary_white_trans.vmat" );

	public static void Placement( SWPlaceTrigger tool, Transform tx )
	{
		var bounds = SWTrigger.BoundsAt( tx, tool.Dimensions, tool.LocalOffset );
		Draw( tool.Scene, tx.Position, bounds, "", tool.Filter, tool.SameOwner, -1 );
	}

	public static void Inspect( SWPlaceTrigger tool, GameObject hit )
	{
		if ( tool.ZonePreview == SWZoneMode.Off ) return;
		if ( tool.ZonePreview == SWZoneMode.Contextual )
		{
			var aimed = hit.IsValid() ? hit.GetComponentInParent<SWTrigger>() : null;
			if ( aimed.IsValid() && !Input.Down( "run" ) ) aimed.DrawZone();
			return;
		}
		var eye = tool.Player.EyeTransform.Position;
		foreach ( var zone in tool.Scene.GetAllComponents<SWTrigger>() )
			if ( (zone.WorldPosition - eye).Length <= 4096f ) zone.DrawZone();
	}

	public static void Draw( Scene scene, Vector3 origin, BBox bounds, string name, SWTriggerFilter filter, bool ownerOnly, float count )
	{
		var tint = count < 0 ? new Color( 0.1f, 0.9f, 1f ) :
			count > 0 ? new Color( 0.2f, 1f, 0.45f ) : new Color( 1f, 0.85f, 0.12f );
		var overlay = scene.DebugOverlay;
		var size = bounds.Size;
		var center = bounds.Center;
		var cube = new Transform( center, Rotation.Identity, size / Model.Cube.Bounds.Size );
		overlay.Model( Model.Cube, tint.WithAlpha( 0.08f ), transform: cube, castShadows: false, materialOveride: Fill );
		overlay.Box( bounds, tint, overlay: true );
		if ( center != origin ) overlay.Line( origin, center, tint, overlay: true );

		string label = SWMath.Format( size.x ) + " × " + SWMath.Format( size.y ) + " × " + SWMath.Format( size.z );
		if ( count >= 0 )
		{
			string targets = filter == SWTriggerFilter.Players ? "Players" : filter == SWTriggerFilter.NonPlayers ? "Non-players" : "All";
			if ( ownerOnly ) targets += " · Owner only";
			label = name.Replace( "\n", " " ).Replace( "\r", " " ) + "\n" + label + "\n" + targets + " · Detected " + SWMath.Format( count );
		}
		// Debug text is world-sized. Keep the label on the same sight line at
		// a fixed distance so a distant placement is still readable.
		var anchor = center + Vector3.Up * (size.z * 0.18f);
		var camera = scene.Camera;
		if ( camera.IsValid() )
			anchor = camera.WorldPosition + (anchor - camera.WorldPosition).Normal * 185f;
		var text = new TextRendering.Scope( label, tint, 16f )
		{
			Shadow = new TextRendering.Shadow { Enabled = true, Color = Color.Black, Offset = 1, Size = 3 }
		};
		overlay.Text( anchor, text, TextFlag.CenterBottom, overlay: true );
	}
}
