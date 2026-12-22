void CheckPixel( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlacePixel>();
			var models = SWModel.Choices(tool);
			t.Check( tool.ModelId == 304 && models.Length == 12 && models.Contains(415), "Pixel Siren default and Cola can choice" );
			var obj = tool.Build( new GameObject(), Transform.Zero, false, false, tool.Settings() );
			var pixel = obj.GetComponent<SWPixel>();
			scene.GameTick(0.06);
			var face = pixel.GetComponentInChildren<ModelRenderer>();
			t.Check( pixel.BodyId == 304 && face.Tint == Color.Black && face.MaterialOverride == SWIndicator.Surface(false), "Pixel starts black on the partially emissive surface" );
			t.Check( pixel.Pins().Inputs.Count == 6 && pixel.Pins().Outputs.Count == 0, "Pixel ports" );
			tool.Housing = 415;
			t.Check( !tool.Build(obj,Transform.Zero,false,false,tool.Settings()).IsValid() &&
				!tool.Build(obj,Transform.Zero,false,true,tool.Settings()).IsValid() && pixel.BodyId == 304, "Pixel blocks left-click on itself" );
			var legacy = new GameObject().AddComponent<SWPixel>();
			legacy.DefaultHousing = 326;
			tool.Copy(legacy);
			t.Check( tool.ModelId == 326, "Pixel copies medium housing from older saves" );
			SWSendLevel(pixel,"RGB",123010.75f);
			t.Check( pixel.Red == 34 && pixel.Green == 58 && pixel.Blue == 82, "Pixel decimal gray floors" );
			SWSendLevel(pixel,"PackedRGB",65280);
			SWSendLevel(pixel,"Blue",12.9f);
			t.Check( pixel.Red == 0 && pixel.Green == 255 && pixel.Blue == 12, "Pixel packed then channel" );

			var vector = new GameObject().AddComponent<SWVector>();
			vector.Offset = new Vector3(10,20.75f,30);
			SWCable.Connect(vector,"Vector",pixel,"Color");
			scene.GameTick(0.08);
			var red = new GameObject().AddComponent<SWValue>();
			red.Value = 200;
			SWCable.Connect(red,"Out",pixel,"Red");
			scene.GameTick(0.08);
			t.Check( pixel.Red == 200 && pixel.Green == 20 && pixel.Blue == 30 && MathF.Abs(face.Tint.r - 0.57758f) < 0.001f, "Pixel channel edits vector" );
			vector.Offset = new Vector3(1,2,3);
			scene.GameTick(0.08);
			t.Check( pixel.Red == 1 && pixel.Green == 2 && pixel.Blue == 3, "Pixel changed vector beats steady Red" );
			SWSendLevel(pixel,"PackedRGB",255);
			scene.GameTick(0.08);
			t.Check( face.Tint == Color.Blue, "Pixel packed blue beats steady wires" );
			SWCable.Unlink(pixel,"Color");
			scene.GameTick(0.08);
			t.Check( face.Tint == Color.Black, "Pixel Color disconnect resets all channels" );
		}
	}
	finally { scene.Destroy(); }
}
