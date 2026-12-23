// The body describes the last published state. Never evaluate a device,
// run a chip, read memory or synthesize a wire input to inspect it.
public static class SWTipText
{
	public static Component Target( GameObject hit )
	{
		if ( !hit.IsValid() ) return null;
		var device = SWDevice.AtHit( hit );
		return device.IsValid() && device.Active ? device : null;
	}

	static string Line( string value, int limit ) => SWText.Clip( value, limit ).Replace( "\r", " " ).Replace( "\n", " " );

	public static string Title( Component target )
	{
		string name = target.GameObject.Name;
		if ( target is SWDevice device )
		{
			// The signal name can be just an operation such as Square or Add.
			name = string.IsNullOrWhiteSpace( device.EffectiveCaption ) ? SWCatalog.PrintName( device ) : device.SignalDisplayName;
		}
		return Line( name, 48 ) + " [" + SWDevice.EntityNumber( target.GameObject ) + "]";
	}

	public static string Owner( Component target )
	{
		var own = target.GetComponentInParent<Ownable>();
		var owner = own.IsValid() ? own.Owner : null;
		return "(" + (owner == null ? "World" : Line( owner.DisplayName, 48 )) + ")";
	}

	static string N( float n ) => SWMath.Format( n );
	static string XYZ( Vector3 v ) => v.x.ToString("F3") + ", " + v.y.ToString("F3") + ", " + v.z.ToString("F3");
	static string Levels( float low, float high, float value ) => "(" + N(low) + " - " + N(high) + ") = " + N(value);
	static string Channels( Color c ) => MathF.Round(c.r*255) + "  " + MathF.Round(c.g*255) + "  " + MathF.Round(c.b*255);
	static string RGB( Color c ) => "RGB  " + Channels(c);
	static string RGBA( Color c ) => "RGBA  " + Channels(c) + "  " + MathF.Round(c.a*255);

	static string Constants( SWConstants bank )
	{
		string text = "";
		foreach ( var pin in bank.Pins().Outputs )
		{
			if ( !pin.Name.StartsWith("Value") ) continue;
			string value = pin.Reference ? Line( bank.TextAt( pin.Slot ), 40 ) : N( pin.Port.Value );
			if ( text != "" ) text += "\n";
			text += pin.Name + " [" + pin.Kind + "] = " + value;
		}
		return text;
	}

	public static string Body( Component target )
	{
		if ( target is SWGpuSwitcher gpu )
		{
			if ( !gpu.Screen.IsValid() ) return "No screen linked";
			return Line(gpu.Screen.Name,48) + (gpu.Target.IsValid() && gpu.Target != gpu.Screen ? " → " + Line(gpu.Target.Name,48) : " · Drawing locally");
		}
		if ( target is SW2Chip chip ) return SWText.Clip( chip.Status, 160 );
		if ( target is SWButtonBase b ) return Levels( b.OffValue, b.OnValue, b.Pushed ? b.OnValue : b.OffValue );
		if ( target is SWTyping entry ) return entry.Blocked ? "Disabled" : entry.User.IsValid() ? "In use" : "Ready";
		if ( target is SWKeypad keypad ) return keypad.Valid.Value > 0 ? "Accepted" : keypad.Invalid.Value > 0 ? "Denied" : "";
		if ( target is SWLever lever ) return Levels( lever.Minimum, lever.Maximum, lever.Position.Value );
		if ( target is SWTablet tablet ) return "X = " + N(tablet.X.Value) + "   Y = " + N(tablet.Y.Value) +
			"\nUse = " + N(tablet.Use.Value) + "   On Screen = " + N(tablet.OnScreen.Value);
		if ( target is SWDualInput dual ) return "(" + N(dual.NegativeValue) + " - " + N(dual.OffValue) + " - " + N(dual.PositiveValue) + ") = " + N(dual.Out.Value);
		if ( target is SWAdvancedInput advanced ) return Levels( advanced.Minimum, advanced.Maximum, advanced.Out.Value );
		if ( target is SWInput input ) return Levels( input.OffValue, input.Scale, input.Out.Value );
		if ( target is SWConstants bank ) return Constants( bank );
		if ( target is SWFoldGate gate ) return gate.TipValues();
		if ( target is SWFunction fn ) return fn.DeviceName + "(" + N(fn.A) + ") = " + N(fn.Out.Value);
		if ( target is SWClock clock ) return clock.DeviceName + " = " + N(clock.Out.Value);
		if ( target is SWRelay relay ) return relay.TipValues();
		if ( target is SWSound sound ) return (sound.Playing ? "Playing" : "Stopped") + "   Volume = " + N(sound.Volume) + "%";
		if ( target is SWCameraControl cam ) return (cam.Activated!=0 ? "Activated" : "Off") + (cam.On.Value!=0 ? " · Viewing" : "") +
			"\nCoordinates " + (cam.ParentLocal ? "local" : "world") + " · Movement " + (cam.ClientMovement ? "mouse" : "wired") +
			(cam.FreeMove ? " · Free" : "") + (cam.LocalMove ? " · Local" : "") + (cam.ClientZoom ? " · Zoom" : "") +
			"\nUnclip " + (!cam.AutoUnclip ? "off" : cam.IgnoreWater ? "solids" : "solids and water") +
			"\nPlayer " + (cam.DrawPlayer ? "visible" : "hidden") + " · Parent " + (cam.DrawParent ? "visible" : "hidden");
		if ( target is SWRenderCamera camera ) return camera.Live ? "Live · " + camera.LensFov + "°" : "Off";
		if ( target is SWRenderScreen view ) return view.SourceCamera.IsValid() ? "Receiving video" : "No video";
		if ( target is SWEgpCanvas graphics ) return "Objects = " + graphics.Order.Count;
		if ( target is SWScreen screen ) return N(screen.First) + (screen.TwoRows ? "\n" + Line(screen.SecondLabel,40) + "  " + N(screen.Second) : "");
		if ( target is SWConsole console ) return console.Columns + " × " + console.Rows + " characters";
		if ( target is SWDiskHead head ) return head.Summary();
		if ( target is SWDiskLock dock ) return dock.Summary();
		if ( target is SWDisk disk ) return disk.Summary();
		if ( target is SWMultiSegmentLcd glass ) return glass.Summary();
		if ( target is SWScope scope && scope.User.IsValid() && scope.User.Network.Owner!=null )
			return "In use by "+scope.User.Network.Owner.DisplayName;
		if ( target is SWLcd lcd )
		{
			string usage=lcd.User.IsValid() && lcd.User.Network.Owner!=null ? " · In use by "+lcd.User.Network.Owner.DisplayName : "";
			return lcd.Columns + " × " + lcd.Rows + " characters" + usage;
		}
		if ( target is SWDigital digital ) return digital.PixelWidth + " × " + digital.PixelHeight + " pixels";
		if ( target is SWHudIndicator gauge ) return (gauge.AllowGuests ? "(Hud) Color = " : "(Hud - Locked) Color = ") +
			(gauge.Fraction(gauge.Reading)*100f).ToString("F1") + "%";
		if ( target is SWIndicator indicator )
		{
			string reading = N(indicator.A) + "  (" + (indicator.Level * 100f).ToString("0.#") + "%)";
			if ( indicator.OffValue == indicator.OnValue ) reading = N(indicator.A) + "  ·  A and B are equal";
			return "A  " + N(indicator.OffValue) + "   " + RGBA(indicator.Low) +
				"\nB  " + N(indicator.OnValue) + "   " + RGBA(indicator.High) + "\n" + reading;
		}
		if ( target is SWPixel pixel ) return RGB( pixel.Pixel );
		if ( target is SWLight bulb ) return RGB( bulb.SpriteTint ) + "   Sprite = " + N( bulb.Diameter ) + (bulb.Glow ? "   Glow = " + N( bulb.GlowIntensity ) + " × " + N( bulb.GlowRadius ) : "");
		if ( target is SWLightDriver light ) return (light.Beam == Color.Black ? "Off" : "On") + "   Distance = " + N(light.Radius) +
			(light is SWLamp ? "   FOV = " + N(light.Cone * 2f) : "");
		if ( target is SWGps gps ) return "Position = " + XYZ( gps.WorldPosition );
		if ( target is SWHoloGrid grid ) return grid.WorldMode ? "(GPS)" : "(Local)";
		if ( target is SWGyroscope gyro ) return "Angles = " + XYZ( gyro.Sample );
		if ( target is SWSpeedometer speed ) return speed.LocalAxes ? "Velocity = " + XYZ(speed.Sample) : "Speed = " + N(speed.Speed.Value);
		if ( target is SWRanger ranger ) return "Max Range = " + N(ranger.Wired("Length") ? ranger.Range : ranger.Distance) +
			"\nRange = " + N(ranger.Dist.Value) + "\nPosition = " + XYZ(ranger.Sample);
		if ( target is SWFinder finder ) return (finder.Acquired ? "Target Acquired" : "No Target") + (finder.Hold > 0 ? " - Locked" : "");
		if ( target is SWTrigger trigger ) return "Detected = " + N(trigger.Out.Value);
		if ( target is SWMarkerList list ) return "Number of entities linked = " + N(list.Count.Value);
		if ( target is SWMarker mark ) return mark.Marked.IsValid() ? "Linked to " + Line(mark.Marked.Name,40) : "No linked mark";
		if ( target is SWWeight weight ) return "Weight: " + N(weight.TipMass);
		if ( target is SWFreezer freezer ) return freezer.Freezing ? "Frozen" : "Unfrozen";
		if ( target is SWWater water ) return water.Out.Value > 0 ? "Submerged" : "Above Water";
		if ( target is SWWheel wheel ) return wheel.TipValues();
		if ( target is SWVectorThruster jet ) return (jet.Axes == SWThrustSpace.World ? "World" : jet.WorldZ ? "Local XY with world Z" : "Local") +
			(jet.AngleInputs ? " · Pitch and Yaw" : " · Vector") + (jet.UseMagnitude ? "\nMagnitude = " : "\nMul = ") +
			N(jet.EffectiveInput) + "   Force applied = " + N(jet.AppliedForce);
		if ( target is SWThrust thrust ) return "Force multiplier = " + N(thrust.Force) + "   Input = " + N(thrust.EffectiveInput) +
			"\nForce applied = " + N(thrust.AppliedForce);
		if ( target is SWHover hover ) return "Speed = " + N(hover.Speed) + "   Resistance = " + N(hover.Resistance) +
			"\nStrength = " + N(hover.Strength) + "\nDistance to target Z = " + N(hover.TargetZ - hover.WorldPosition.z);
		if ( target is SWHydraulic ram ) return ram.DeviceName + " length = " + N(ram.Reading) +
			"\nConstant = " + N(ram.SpringConstant) + "   Damping = " + N(ram.SpringDamping);
		if ( target is SWServo servo )
		{
			if ( !servo.Mounted ) return "Use the Servo tool to pick an arm and its base, then place the controller.";
			return "Angle = " + N(servo.Measured) + "°   Target = " + N(servo.Target) + "°\n" +
				(servo.Locked ? "Locked" : servo.Moving ? "Seeking" : "Free") + "   Acceleration = " + N(servo.Torque) + "°/s²" +
				"\nMax Speed = " + N(servo.MaxSpeed) + "°/s   SpeedMod = " + N(servo.SpeedMod) + "%";
		}
		if ( target is SWMotor motor )
		{
			string motorStatus = motor.DriveMode == SWMotorMode.ConstantSpeed
				? "Constant Speed · Target = " + N(motor.TargetRPM) + " RPM\nMax torque = " + N(motor.TorqueLimit)
				: "Torque = " + N(motor.EffectiveTorque) + "   Mul = " + N(motor.Mul) + "\nHinge friction = " + N(motor.EffectiveFriction);
			return motorStatus + "\nForce limit = " + N(motor.Wired("Strength") ? motor.Strength : motor.ForceLimit);
		}
		if ( target is SWClutch clutch ) return "Pairs = " + clutch.PairCount + "   Friction = " + N(clutch.Friction);
		if ( target is SWLatchJoint latch ) return latch.Welded.Value > 0 ? "Welded" : "Deactivated";
		if ( target is SWPod pod ) return pod.ActiveOutput.Value > 0 ? "Occupied" : "Unoccupied";
		if ( target is SWCharge charge ) return (charge.Armed ? "Armed" : "Inactive") +
			"\nDamage = " + N(charge.Damage) + "   Radius = " + N(charge.Radius);
		if ( target is SWTurret turret ) return "Shots = " + turret.Shots;
		if ( target is SWBalloon balloon ) return balloon.Deployed.Value > 0 ? "Deployed" : "Retracted";
		if ( target is SWSpawner spawner ) return "Spawn delay = " + N(spawner.SpawnDelay) + "\nUndo delay = " +
			N(spawner.UndoDelay) + "\nActive props = " + spawner.Entities.Count;
		if ( target is SWDish dish ) return dish.Out.Value > 0 ? "Linked" : "Unlinked";
		if ( target is SWConnector connector ) return connector.Connected.Value > 0 ? "Connected" : "Disconnected";
		if ( target is SWTransfer transfer ) return transfer.Linked.Value > 0 ? "Linked" : "Unlinked";
		if ( target is SWRadio radio ) return "Channel = " + radio.Frequency + (radio.Secure ? "   Secured" : "");
		if ( target is SWDataRate rate ) return "Memory accesses/s = " + N(rate.MemoryRate.Value) + "\nSignal changes/s = " + N(rate.WireRate.Value);
		if ( target is SWAddressBus bus ) return "Accesses/s = " + N(bus.Rate.Value);
		if ( target is SWExtendedBus ext ) return "Accesses/s = " + N(ext.Rate.Value);
		if ( target is SWRom rom ) return "Size = " + N(rom.Size.Value) + " cells";
		if ( target is SWDrive drive ) return "Capacity = " + N(drive.Size.Value) + " cells";
		if ( target is SWDupeDrive dupe ) return "Size = " + N(dupe.Size.Value) + " cells";
		if ( target is SWArray array ) return "Elements = " + N(array.Count.Value);
		if ( target is SWBeacon beacon ) return beacon.MeasurementsText();
		if ( target is SWVectorSource vector ) return XYZ( vector.Sample );
		// Some devices have no numeric Out. Don't show an inherited, unused
		// register, private entry text or the contents of storage as a fallback.
		if ( target is SWNumber number )
		{
			var pin = SWPorts.Find( number, "Out", true );
			if ( pin != null && !pin.Reference && pin.Port != null ) return "Out = " + N(pin.Port.Value);
		}
		return "";
	}
}
