"""Rebuild S&Wire spawn entries and prefab sources with stable component IDs."""
import json
import math
import re
from pathlib import Path
import sys
import uuid

ASSETS = Path(__file__).resolve().parents[1] / "Assets"
OUT = ASSETS / "swire"
CHECK = "--check" in sys.argv
PALETTE = {
    "Inputs": "1,0.61,0.14,1", "Gates": "0.12,0.78,1,1",
    "Memory": "0.67,0.48,1,1", "Time": "0.25,0.92,0.69,1",
    "Outputs": "1,0.34,0.44,1", "Sensors": "0.8,0.95,0.3,1",
    "Physics": "1,0.42,0.13,1", "Data": "0.37,0.52,1,1",
    "Detection": "0.68,0.96,0.45,1", "Mechanics": "1,0.56,0.21,1",
    "Controls": "1,0.78,0.28,1", "Media": "0.38,0.9,1,1",
    "Effects": "1,0.4,0.8,1", "Vehicles": "0.26,0.95,0.8,1",
    "Connectors": "0.37,0.52,1,1",
    "Computing": "0.96,0.45,0.77,1"
}
# Identifier, component, name, category, help, optional serialized preset
DEVICES = [
    ("value", "SWValue", "Value", "Inputs", "Set Value in the Wire Value tool. Click a placed chip with that tool to change its output."),
    ("switch", "SWSwitch", "Switch", "Inputs", "Choose On and the two levels in the tool settings, or wire Set and Toggle."),
    ("input", "SWInput", "Key Input", "Inputs", "Bind creator or driver input. Scale sets the full positive value and Off Value sets the idle level."),
    ("advanced", "SWAdvancedInput", "Advanced Input", "Inputs", "Adjust a bounded value over time with two keys or Direction. Pulse Reset to restore Start Value."),
    ("gate", "SWGate", "Gate", "Gates", "Choose an operation. Updating keeps matching inputs and Out. Rewire removed inputs if you switch back."),
    ("function", "SWFunction", "Function", "Gates", "Wire a number into A. Out carries the result of the selected function, including NOT.", {"Operation":"Abs"}),
    ("multi", "SWMulti", "Multi Gate", "Gates", "Use any sockets A through H. Unwired inputs are skipped. Select keeps fixed positions 1 through 8."),
    ("range", "SWRange", "Range", "Gates", "Connect Value, Min and Max. Clamp returns a limited value. Inclusive and Exclusive return 1 for a match."),
    ("if", "SWIf", "If", "Gates", "Select IfTrue or IfFalse using Condition."),
    ("router", "SWRouter", "Router", "Gates", "Route Data to outputs A through H using Path 1 through 8."),
    ("decoder", "SWDecoder", "Seven Segment", "Gates", "Place seven physical bars. Wire Digit for a number or enable Manual to drive A through G. Clear turns every bar off."),
    ("latch", "SWLatch", "Latch", "Memory", "Pulse Clk to sample Data or toggle between two levels. D-Latch follows Data while Clk is high. Toggle While needs a positive While."),
    ("counter", "SWCounter", "Counter", "Memory", "Count rising edges up or down. Connect Clk to sample the direction on each clock pulse. Reset clears the count."),
    ("ram", "SWRam", "RAM", "Memory", "Write Data at AddrWrite while Clk is positive. Read AddrRead. Cell numbering starts at zero."),
    ("read_port", "SWReadPort", "Read Port", "Memory", "Connect a Memory socket and supply an Address."),
    ("rom", "SWRom", "ROM", "Memory", "Enter numbers from address zero or connect an array to Data. Wire zero to AllowWrite to protect the contents. Pulse Clear to erase."),
    ("bus", "SWAddressBus", "Address Bus", "Memory", "Map four memory devices by start address, size and local offset. Rate counts external accesses per second."),
    ("timer", "SWTimer", "Timer", "Time", "In Timer mode, set Run high to count seconds and low to pause. Reset clears the reading. Choose another Time gate for different inputs."),
    ("clock", "SWClock", "Clock", "Time", "Choose a wave and its timing. Run overrides Free Running. Updating the wave disconnects inputs it no longer uses."),
    ("delay", "SWDelay", "Delay", "Time", "A pulse on Clk triggers the delay then the hold. Set zero delay for a one-shot."),
    ("screen", "SWScreen", "Screen", "Outputs", "Display A and optionally B. Hold freezes the reading."),
    ("indicator", "SWIndicator", "Indicator", "Outputs", "Blend two colors using input A. Aim at the indicator to see the reading on a color scale."),
    ("pixel", "SWPixel", "RGB Pixel", "Outputs", "Drive Red, Green and Blue from zero to 255. RGB uses three colour digits and three grey digits. PackedRGB accepts a 24-bit colour."),
    ("vector", "SWVector", "Vector", "Data", "Assemble X, Y and Z and an editable offset into a single vector."),
    ("vector_gate", "SWVectorGate", "Vector Gate", "Gates", "Connect vector sockets for arithmetic, rotation, latching, calculus and direction operations."),
    ("measure", "SWMeasure", "Vector Measure", "Gates", "Compare vectors or compute length, distance, dot product or angle."),
    ("gps", "SWGps", "GPS", "Sensors", "World position and up to 256 waypoints. Pulse Store/Save Pos, Next or Remove Save Position."),
    ("gyro", "SWGyroscope", "Gyroscope", "Sensors", "Pitch, yaw and roll in degrees on X, Y and Z. Signed or unsigned."),
    ("speed", "SWSpeedometer", "Speedometer", "Sensors", "Read velocity in world or local space, angular velocity and speed in mph and km/h."),
    ("locator", "SWLocator", "Locator", "Sensors", "Mount a tracking point on a prop. Right-click a Beacon Sensor, then this Locator to track its position and velocity."),
    ("waypoint", "SWWaypoint", "Waypoint", "Sensors", "Right-click a Waypoint, then click its destination. Reload removes the next link. Enable Auto-link previous to build a route as you place points."),
    ("trigger", "SWTrigger", "Trigger", "Sensors", "Aim to see the zone. Pin it with the Debugging Tool to keep it visible. Filter 0 selects all, 1 players and 2 nonplayers."),
    ("beacon", "SWBeacon", "Beacon Sensor", "Sensors", "The arrow points forward. Right-click the sensor, then a beacon. Aim at the sensor to see its yellow link. Reload clears the link."),
    ("ranger", "SWRanger", "Ranger", "Sensors", "Aim the face or wire a direction or target position. Read Dist and Hit. Choose additional measurements for position, motion, colour, values and identity."),
    ("probe", "SWEntityProbe", "Entity Probe", "Sensors", "Inspect the object under a Ranger. Read mass, frozen state and a vector property."),
    ("water", "SWWater", "Water Sensor", "Sensors", "Detect whether the device is inside water."),
    ("vthruster", "SWVectorThruster", "Vector Thruster", "Physics", "Wire Mul and a direction. Positive Mul pushes against the exhaust. Enable Rotate before welding to aim the local axes with the mouse, then click again. Shift snaps to 45°."),
    ("weight", "SWWeight", "Weight", "Physics", "Adjust mass in kilograms on this module or a linked Entity. Positive Weight sets the mass. Zero leaves it unchanged."),
    ("freezer", "SWFreezer", "Freezer", "Physics", "Freeze the module or linked Entity. Disable Collisions changes solid contacts independently. Release to restore both."),
    ("radio", "SWRadio", "Radio", "Data", "Match Channel and Secure for two-way sharing. Each numbered input sends to the same output on the other radios. Secure limits reception to the same owner."),
    ("text", "SWText", "Text Gate", "Data", "Process linked text. Read text on String or numeric results on Out."),
    ("text_screen", "SWTextScreen", "Text Screen", "Outputs", "Display a string from a Text Gate or an editable message."),
    ("expression2", "SW2Chip", "Expression 2", "Computing", "Right-click to open the editor. Choose an example or type a program, then place the chip or upload changes."),
    ("digital", "SWDigital", "Digital Screen", "Outputs", "Set resolution, aspect ratio and screen scale. Pulse Clk at PixelX and PixelY to plot PixelG, or enable RGB for color."),
    ("graphics", "SWGraphics", "Graphics Screen", "Outputs", "Try Dial in Expression 2. Connect Display to EGP or a Wirelink input to Wirelink. Press Use to send the player through User."),
    ("scope", "SWScope", "Oscilloscope", "Outputs", "Plot X and Y or enable Sweep to watch Y over time. Pause freezes the trace."),
    ("multisegmentlcd", "SWMultiSegmentLcd", "Multi-segment LCD", "Outputs", "Right-click to design and test a layout. Connect a Write Port or E2 to Memory. Each bit lights a segment."),
    ("lcd", "SWLcd", "Character LCD", "Outputs", "Write text with Char and pulse Clk to display it. Use Memory for scrolling, colors and the cursor. Press Use on supported models for controls."),
    ("write_port", "SWWritePort", "Write Port", "Memory", "Supply Address and Data and pulse Clk to write into a linked memory. Out confirms success."),
    ("store", "SWDataStore", "Data Store", "Data", "Retain eight values for a Data Transferer to read or write. Also accepts memory links."),
    ("transfer", "SWTransfer", "Data Transferer", "Data", "Aim at another transferer, a satellite dish or a data store. Raise Send to write to the store."),
    ("dish", "SWDish", "Satellite Dish", "Data", "Link the Receiver socket to a Data Transferer. Aim a second transferer at this dish."),
    ("meter", "SWDataRate", "Data Rate", "Data", "Pass Input to Output. Set Smooth to zero for raw rates. Measure signal changes and addressed transactions per second."),
    ("data_port", "SWDataPort", "Data Port", "Data", "Use addresses 0 through 7 to read each Port input or write the matching output."),
    ("relay", "SWRelay", "Relay", "Data", "Route up to eight poles across ten positions. Wire Switch or bind keys. Zero turns off, unplugging restores Normal Position."),
    ("units", "SWUnits", "Unit Converter", "Gates", "Pick two lengths, speeds or masses. Text wires override the selected units."),
    ("sound", "SWSound", "Sound Emitter", "Outputs", "Pick a sound, then pulse Play, Stop or Toggle. Sample selects square, saw, triangle or sine (1–4). Relative Inputs uses 1 for full volume and normal pitch."),
    # storage
    ("array", "SWArray", "Array Gate", "Memory", "Create, read, write and search a one-based numeric array. Count and Found report the length and first matching index."),
    ("dhdd", "SWDupeDrive", "Dupe Drive", "Memory", "Capture an Array into saved device storage. Pulse Store to take another snapshot. Wire zero to AllowWrite to lock it."),
    ("hdd", "SWDrive", "Flash Drive", "Memory", "Address a host data file scoped to the creator and drive ID. Drive capacity is measured in cells."),
    ("extbus", "SWExtendedBus", "Extended Bus", "Memory", "Configure eight inclusive address ranges through registers 0 to 15. User data starts at register 32 by default."),
    ("cd_disk", "SWDisk", "Optical Disk", "Memory", "Place loose to use a lock. Right-click a disk to copy settings or a physics prop to sample its shape. Size applies to new disks."),
    ("cd_lock", "SWDiskLock", "Optical Disk Lock", "Memory", "Mount the spindle and bring a loose Optical Disk within 16 units. Set Disable to 1 to release it."),
    ("cd_ray", "SWDiskHead", "Optical Head", "Memory", "Read or write the sector under the beam. Right-click a surface to place a Disk Lock or a head to copy settings."),
    # end storage
    # connectors
    ("plug", "SWPlug", "Plug", "Connectors", "Bring this plug within range of a Socket on the same channel for eight bidirectional lines or an array on In and Out."),
    ("socket", "SWSocketDevice", "Socket", "Connectors", "Match the Plug channel. Use A through H or the In and Out arrays. Positive Break Force adds a breakable joint. Eject releases the plug."),
    ("twoway_radio", "SWDuplex", "Two-way Radio", "Connectors", "Use a nonzero channel. Each radio exchanges A through D with its nearest matching partner."),
    ("dataplug", "SWDataPlug", "Data Plug", "Connectors", "Move the loose plug to a matching Data Socket. Use Memory to access the remote bank. Pull away to release."),
    ("datasocket", "SWDataSocket", "Data Socket", "Connectors", "Connect a local bank to Memory. The opposite Data Plug can read or write it."),
    # end connectors
    # detection
    ("emarker", "SWMarker", "Entity Marker", "Detection", "Right-click the marker and a prop to link them. R clears the link. A wired Ranger overrides the target."),
    ("marker_list", "SWMarkerList", "Advanced Marker", "Detection", "Connect Entity and pulse Add Entity or Remove Entity. Read the full Entities list or the first ten numbered outputs."),
    ("target_finder", "SWFinder", "Target Finder", "Detection", "Tracks NPCs by default. Reload to sample an entity class. Wire 1 to a Beacon Sensor and pulse 1-NextTarget to lock onto a spare."),
    ("damage_detector", "SWDamage", "Damage Detector", "Detection", "Wire an entity or list. Clk pulses for each reported hit. Damage totals the sample. Health-only changes lack attacker and impulse data."),
    ("friendslist", "SWFriends", "Friends List", "Detection", "Enter names separated by commas. Check a player or wire a list to Any or All. Checked pulses 1 for a match or -1 for a miss."),
    ("serverinfo", "SWServer", "Server Info", "Detection", "Read Players, MaxPlayers and Uptime. Connect ServerName to the Source input of a Text Screen."),
    # end detection
    # mechanics
    ("latch_joint", "SWLatchJoint", "Constraint Latch", "Mechanics", "Hold Activate to weld to a marked or traced prop. Lower Activate to release."),
    ("grabber", "SWGrabber", "Grabber", "Mechanics", "Hold Grab to lock the first prop in front of this chip. Release to drop it."),
    ("motor", "SWMotor", "Motor", "Mechanics", "Click the hub, then the base, then place the controller. Choose Torque or Constant Speed. Wire Mul to 1 to run or −1 to reverse."),
    ("servo", "SWServo", "Servo", "Mechanics", "Click the pivot on the rotating prop, then the base, then place the controller. Wire A: Angle on the controller."),
    ("clutch", "SWClutch", "Clutch", "Mechanics", "Right-click the controller and two props to pair them. R on a prop removes its pairs. Friction controls resistance."),
    ("hydraulic", "SWHydraulic", "Hydraulic", "Mechanics", "Click two attachment points, then place the controller. Right-click a prop to find the opposite point. R cancels or removes. Drive Length, In or Out."),
    ("nailer", "SWFastener", "Fastener", "Mechanics", "Pulse Weld, Axis or Ballsocket to attach an aimed prop. Pulse Release to remove the joint."),
    ("forcer", "SWForcer", "Forcer", "Mechanics", "Aim at a movable prop. Wire Force for a push, OffsetForce for a push at the hit point, or Velocity for speed along the beam. Enable Reaction for recoil."),
    ("buoyancy", "SWBuoyancy", "Buoyancy", "Mechanics", "Mount on a prop or right-click to link bodies. Percent is a ratio from -10 to 10. Use 1 for normal buoyancy or raise it for extra lift."),
    ("gimbal", "SWGimbal", "Gimbal", "Mechanics", "Turn a mounted body toward a position or vector. Angle overrides direction and AngleOffset adjusts alignment."),
    ("teleporter", "SWTeleporter", "Teleporter", "Mechanics", "Pulse Jump to relocate the mounted prop to XYZ or TargetPos. TargetAngle rotates the assembly. Select single-body movement to leave other bodies behind."),
    # end mechanics
    # controls
    ("button", "SWButton", "Button", "Inputs", "Hold or toggle. Pressed is binary, Out uses your configured values. Pick a model under S&Wire. Shift + R applies it to an existing button."),
    ("dynamic_button", "SWDynamicButton", "Dynamic Button", "Controls", "Use to press, hold or toggle. Set drives the state. Configure both numeric levels."),
    ("lever", "SWLever", "Lever", "Controls", "Drag the handle with Use or the physics gun. Set the angle and value limits. Connect Value or Angle to your device."),
    ("graphics_tablet", "SWTablet", "Graphics Tablet", "Controls", "Set Width and Height in world units. Aim at the surface for normalized X and Y. Hold Use to draw."),
    ("interactiveprop", "SWInteractiveProp", "Interactive Panel", "Controls", "Use to open a configurable panel of switches, knobs and buttons. Turn off Open Panel to use the physical face."),
    ("keypad", "SWKeypad", "Keypad", "Controls", "Press digits on the face. The star clears the entry and the hash confirms. Mask digits with Secure Mode. Valid or Invalid stays high for two seconds."),
    ("numpad", "SWNumpad", "Numpad", "Controls", "Press digits, decimal, Enter or arithmetic keys on the number pad. Toggle latches each key independently. Match the Numpad Output channel."),
    ("output", "SWKeyOutput", "Numpad Output", "Controls", "Choose a key and channel. Hold A to press that key on your matching pads."),
    ("user", "SWUser", "User", "Controls", "Hold Fire to press a Wire control in front of this chip. Release Fire to let go, even if the target has moved."),
    # end controls
    # entry
    ("textentry", "SWTextEntry", "Text Entry", "Controls", "Pulse Prompt near the owner or link a vehicle to prompt its driver. Clear Disable Use to open by hand. Block Input closes the field."),
    ("keyboard", "SWKeyboard", "Keyboard", "Controls", "Use to type into a dedicated field. Output updates live. Memory gives the last character code. Enter submits. Hold Kick to lock the keyboard."),
    ("textreceiver", "SWTextReceiver", "Text Receiver", "Controls", "Receive Wire submissions by channel or enable public chat. Enter one search per line for up to 24 literal or Lua pattern matches."),
    # end entry
    # vehicles
    ("pod", "SWPod", "Pod Controller", "Vehicles", "Read the driver, movement, key states and aim. Pulse Eject to release the driver. Lock prevents entry while the seat is empty."),
    ("eyepod", "SWEyePod", "Eye Pod", "Vehicles", "Measure driver movement or angles. Set the view, freeze individual axes and pulse Reset to center."),
    ("exit_point", "SWExit", "Exit Point", "Vehicles", "Mark a seat and set Position and Angle in world or seat-local coordinates. Disable to restore the previous exits."),
    ("vehicle", "SWVehicle", "Vehicle Controller", "Vehicles", "Mount on an empty buggy or wire its marker. Raise Engine to enable throttle, steering and handbrake."),
    ("cam", "SWCameraControl", "Camera Controller", "Vehicles", "Switch the owner or linked drivers to a wired view. Right-click to link seats. Backspace leaves the view."),
    # end vehicles
    # worldtools
    ("balloondeployer", "SWBalloon", "Balloon Deployer", "Mechanics", "Choose a shape and pulse Deploy for a tethered balloon. Set Length and Force during flight. 500 gives the standard lift. Weld replaces the tether on deployment. Retract removes the balloon."),
    ("spawner", "SWSpawner", "Prop Spawner", "Mechanics", "Spawn copies with optional delay, freeze and automatic removal. Props lists the newest first. Undo removes the oldest. Send a specific prop to UndoEnt to remove it."),
    ("colorer", "SWColorer", "Colorer", "Effects", "Read RGBA from the surface in front. Raise Fire to tint it with four channels or a vector."),
    ("materializer", "SWMaterial", "Materializer", "Effects", "Pulse Paint to change the hit prop material. Choose Steel, Tiles, White, Glow or Restore."),
    ("painter", "SWPainter", "Painter", "Effects", "Pulse Paint to stamp a colored mark on a surface. Clear removes the marks made by this chip."),
    ("trail", "SWTrail", "Trail", "Effects", "Set enables a fading trail. Length is in seconds. Width and RGBA are adjustable."),
    # end worldtools
    # media
    ("consolescreen", "SWConsole", "Console Screen", "Media", "Pulse Clk to store Char and CharParam at CharX and CharY. For Expression 2 connect a Wirelink input to Memory. Character and color pairs start at 2048."),
    ("gpulib_switcher", "SWGpuSwitcher", "GPULib Switcher", "Media", "Right-click the switcher, then a screen. Wire Target to an Entity Marker to move the picture. Reload the switcher to unlink."),
    ("hudindicator", "SWHudIndicator", "HUD Indicator", "Media", "Display A on your HUD or for linked drivers. Right-click another player’s indicator to register. Reload links chairs."),
    ("las_receiver", "SWLaserReceiver", "Pointer Receiver", "Media", "Match your Wire Pointer channel. Hold primary to send position, normal, distance and hit entity. Active drops on release."),
    # end media
    # effects
    ("hologrid", "SWHoloGrid", "Holo Grid", "Effects", "Transform Holo Emitter coordinates relative to the grid, a marked prop, or world coordinates."),
    ("holoemitter", "SWHolo", "Holo Emitter", "Effects", "Project colored dots and light beams. Change Pos or an axis to draw, or send a whole shape through Wirelink."),
    ("fx_emitter", "SWEffects", "FX Emitter", "Effects", "Pick an effect and wire On to play it. Wiring Effect overrides the selection. Delay sets the interval and Direction aims the particles."),
    ("spark", "SWSpark", "Spark Light", "Effects", "Play a local spark animation while Lit is high."),
    # end effects
    # constants
    ("dual_input", "SWDualInput", "Dual Input", "Controls", "Choose independent values for positive, negative and idle states. Bind keys for the creator or driver."),
    ("values", "SWConstants", "Constant Value", "Controls", "Set Value for A and Out. For up to 20 more outputs choose a type and enter a value. Use X,Y,Z for vectors or pitch,yaw,roll for angles. Leave unused values blank."),
    # end constants
    ("signal_bridge", "SWSignalBridge", "Signal Bridge", "Controls", "Wire A drives the native To Sandbox output. The native From Sandbox input drives Wire Out."),
    ("egp_emitter", "SWGraphicsEmitter", "EGP Emitter", "Media", "Project an upright E2 drawing. Connect a Graphics input to EGP. Press Use on the base to send the player to User."),
    ("egp_hud", "SWGraphicsHud", "EGP HUD", "Media", "Press Use to connect or disconnect. Right-click the HUD and then a chair to show the drawing to its driver."),
    ("rt_camera", "SWRenderCamera", "RT Camera", "Media", "Connect Video to an RT Screen or Sandbox TV. Enable Start Active or wire Active."),
    ("rt_screen", "SWRenderScreen", "RT Screen", "Media", "Connect Camera to RT Camera’s Video. Enable both devices with Start Active or wire both Active inputs."),
    ("detonator", "SWDetonator", "Detonator", "Effects", "Pulse Trigger to damage the linked Entity or mounted prop and consume the detonator."),
    ("explosive", "SWExplosive", "Explosive", "Effects", "Set Detonate to the trigger value or damage the charge to zero health. Pulse ResetHealth to repair it. Delay and reload time are in seconds."),
    ("simple_explosive", "SWSimpleExplosive", "Simple Explosive", "Effects", "Trigger an immediate blast with Detonate. Return to zero to rearm or enable Remove After."),
    ("igniter", "SWIgniter", "Igniter", "Effects", "Pulse A to ignite the target ahead for Length seconds. Pulse Extinguish to put the fire out."),
    ("turret", "SWTurret", "Turret", "Effects", "Choose a gun to load its firing sound. Pick a sound to preview it or clear to restore the gun’s sound. Pulse Shoot or hold Fire. HitEntity keeps the last hit."),
    ("calendar", "SWCalendar", "Calendar", "Gates", "Read time and date or decode a supplied pair. Server Time holds the last sample while Clk is low."),
    ("quadratic", "SWQuadratic", "Quadratic Formula", "Gates", "Solve A times x squared plus B times x plus C equals zero. Read both real roots."),
    ("grid_ram", "SWGridRam", "Grid RAM", "Gates", "Read and write a 64 by 64 memory with independent XY addresses. Clk enables writing."),
    ("write_only", "SWWriteOnly", "Write Only Memory", "Gates", "Write Data at AddrWrite while Clk is high. The four cells have no read port and Out stays zero."),
    ("angle_gate", "SWAngleGate", "Angle Gate", "Gates", "Work with pitch, yaw and roll in degrees. Use Choice to select one of eight angles."),
    ("entity_gate", "SWEntityGate", "Entity Gate", "Gates", "Link an entity to A to inspect its motion or transform a vector. Choice selects among A through H."),
    ("hoverball", "SWHover", "Hoverball", "Physics", ""),
    ("lamp", "SWLamp", "Lamp", "Outputs", ""),
    ("light", "SWLight", "Light", "Outputs", ""),
    ("thruster", "SWThruster", "Thruster", "Physics", "Wire A to push into the mounting surface. Choose separate exhaust effects above and below water."),
]
# These are references to installed parent content. Sandbox owns their behavior.
NATIVE = {
    "wheel": ("Physics", "Wheel", "wheel/basic"),
}

HELP = {key: description for key, _, _, _, description, *_ in DEVICES}
HELP.update({
    "wheel": "Pick a wheel and click a surface. Right click changes the suspension axis or copies a wheel. Reload reverses. Shift places another. A: Go selects forward, reverse or stop. B: Break and C: SpeedMod are percentages.",
    "light": "Select Glow, Radiant or Directional. Set On and Sprite Size. Use RGB or separate Red, Green and Blue channels from 0 to 255.",
    "lamp": "Wire On or pulse Toggle. Set Angle, Distance and Brightness. Use RGB or separate Red, Green and Blue channels from 0 to 255.",
    "thruster": "Wire A to push into the surface. Negative A reverses with Bidirectional. Choose exhaust above and below water, or disable either environment.",
    "hoverball": "Use ZVelocity to change height or set ZTarget. HoverMode enables lift. Position and Distance report position and height error.",
})

FOLDERS = {key: category.lower() for key, _, _, category, *_ in DEVICES}
FOLDERS.update({key: category.lower() for key, (category, _, _) in NATIVE.items()})

# Visible groups follow WireToolSetup.setCategory in wiremod/wire d2535e0ae777.
# Keep the file layout independent so existing saved prefab paths stay valid.
# Root order follows wire/client/wiremenus.lua. Tools follows the device groups.
GROUPS = {
    "Chips, Gates": "gate expression2",
    "Visuals": "colorer fx_emitter gpulib_switcher materializer painter trail rt_camera rt_screen",
    "Visuals/Screens": "lcd multisegmentlcd consolescreen digital graphics scope screen text_screen egp_hud egp_emitter",
    "Visuals/Indicators": "decoder hudindicator indicator pixel",
    "Visuals/Lights": "light lamp",
    "Visuals/Holographic": "holoemitter hologrid",
    "Detection": "emarker marker_list damage_detector gps gyro las_receiver ranger speed trigger water",
    "Detection/Beacon": "locator beacon target_finder waypoint",
    "Input, Output": "values button dynamic_button friendslist interactiveprop keypad lever",
    "Input, Output/Data Transfer": "plug socket radio twoway_radio relay signal_bridge",
    "Input, Output/Keyboard Interaction": "advanced dual_input input keyboard numpad output textentry textreceiver",
    "Input, Output/Mouse Interaction": "graphics_tablet",
    "Vehicle Control": "cam exit_point eyepod pod vehicle",
    "Physics": "clutch balloondeployer gimbal spawner teleporter weight spark detonator explosive simple_explosive igniter",
    "Physics/Constraints": "freezer grabber hydraulic latch_joint nailer",
    "Physics/Force": "buoyancy forcer hoverball motor servo thruster vthruster wheel",
    "Other": "user turret",
    "Other/Sound": "sound",
    "Memory": "cd_disk cd_lock cd_ray dish store transfer dhdd",
    "Advanced": "bus dataplug datasocket data_port meter extbus hdd rom",
}
# WireToolSetup.setCategory accepts extra locations. The original spawn menu
# adds these to the same tool. Keep a single tool class and spawn asset.
EXTRA_GROUPS = {
    "cam": "Visuals",
    "keyboard": "Vehicle Control",
    "weight": "Detection",
}

# These tools keep distinct typed ports and saved prefabs. Only Gate is listed.
# Gate family, setting selected by the picker, and display name keyed by
# serialized setting. None marks a single action with no mode setting.
GATE_CHOICES = {
    "serverinfo": ("Server", "Operation", {"SWServerOp.Combined": "Server Info", "SWServerOp.Hostname": "Hostname", "SWServerOp.NumPlayers": "Num Players", "SWServerOp.MaxPlayers": "Max Players", "SWServerOp.Uptime": "Uptime"}),
    "probe": ("Entity", "", {None: "Entity Probe"}),
    "write_port": ("Highspeed", "", {None: "Highspeed Write"}),
    "read_port": ("Highspeed", "", {None: "Highspeed Read"}),
    "ram": ("Memory", "Capacity", {8: "RAM (8 cells)", 64: "RAM (64 cells)", 1024: "RAM (1 KB)", 32768: "RAM (32 KB)", 131072: "RAM (128 KB)", None: "RAM (Custom)"}),
    "vector": ("Vector", "", {None: "Compose"}),
    "timer": ("Time", "Mode", {"SWTimeMode.Timer": "Timer", "SWTimeMode.Accumulator": "Accumulator", "SWTimeMode.Smoother": "Smoother", "SWTimeMode.Derivative": "Derivative", "SWTimeMode.Delta": "Delta", "SWTimeMode.Delta360": "Delta (Rectified)", "SWTimeMode.Monostable": "Monostable Timer"}),
    "latch": ("Memory", "Mode", {"SWLatchMode.Latch": "Latch (Edge triggered)", "SWLatchMode.Transparent": "D-Latch", "SWLatchMode.SR": "SR-Latch", "SWLatchMode.RS": "RS-Latch", "SWLatchMode.Toggle": "Toggle", "SWLatchMode.ToggleWhile": "Toggle While"}),
    "delay": ("Time", "", {None: "Delay"}),
    "counter": ("Memory", "", {None: "Up/Down Counter"}),
    "clock": ("Time", "Wave", {"SWWave.Square": "Square Pulse", "SWWave.Pulse": "Pulser", "SWWave.Saw": "Saw Pulse", "SWWave.Triangle": "Triangle", "SWWave.Sine": "Sine"}),
}
GATE_MODES = "gate function range multi if router vector_gate measure text array units calendar quadratic grid_ram write_only angle_gate entity_gate".split() + list(GATE_CHOICES)
GROUP = {key: group for group, keys in GROUPS.items() for key in keys.split()}
GROUP.update(dict.fromkeys(GATE_MODES, "Chips, Gates"))
# Retain old prefab paths, tool IDs and inspector support for existing builds.
LEGACY_TOOLS = ["switch", "value"]
GROUP.update(dict.fromkeys(LEGACY_TOOLS, "Input, Output"))
assert GROUP.keys() == FOLDERS.keys(), GROUP.keys() ^ FOLDERS.keys()


def uid(key):
    return str(uuid.uuid5(uuid.NAMESPACE_URL, "local.s_wire/" + key))

def write(filename, data):
    path = OUT / FOLDERS[Path(filename).stem] / filename
    text = json.dumps(data, indent=2, ensure_ascii=False) + "\n"
    if path.exists() and path.read_text() == text:
        return
    if CHECK:
        raise SystemExit(f"Out of date {path}")
    path.parent.mkdir(exist_ok=True, parents=True)
    path.write_text(text)

def obj(key, name, pos="0,0,0", scale="1,1,1"):
    return dict(__guid=uid(key), __version=2, Flags=0, Name=name, Position=pos,
                Rotation="0,0,0,1", Scale=scale, Tags="", Enabled=True,
                NetworkMode=2, NetworkFlags=0, NetworkOrphaned=0, NetworkTransmit=True,
                OwnerTransfer=1, Components=[], Children=[])

def add(go, kind, *, enabled=True, suffix="", **settings):
    ident = uid(go["__guid"] + "/" + kind + suffix)
    go["Components"].append(dict(__type=kind, __guid=ident, __enabled=enabled, Flags=0, **settings))
    return dict(_type="component", component_id=ident, go=go["__guid"], component_type=kind.split(".")[-1])

def box(go, name, pos, dimensions, tint, material="materials/dev/primary_white.vmat"):
    scale = ",".join(f"{size / 50:g}" for size in dimensions)
    child = obj(go["__guid"] + "/" + name, name, pos, scale)
    go["Children"].append(child)
    return add(child, "Sandbox.ModelRenderer", Model="models/dev/box.vmdl",
               MaterialOverride=material, Tint=tint)

def module_depth(kind):
    if kind == "SWDecoder":
        return 22
    if kind == "SWKeypad":
        return 20
    if kind == "SWLever":
        return 8
    return 14

def housing(key, category):
    if key in {"turret", "hoverball", "lamp", "light", "lever", "thruster"}:
        return {"turret": 400, "hoverball": 411, "lamp": 416, "light": 421, "lever": 424, "thruster": 336}[key]
    if key in {"screen", "text_screen", "rt_screen", "lcd", "multisegmentlcd", "digital", "graphics", "scope",
            "consolescreen", "lever", "graphics_tablet", "interactiveprop", "keypad", "decoder"}:
        return 0
    # Prefer dedicated housings, retaining the original board families for arithmetic and storage.
    defaults = {
        136: "button", 250: "dynamic_button egp_emitter egp_hud", 54: "expression2", 70: "value values", 71: "relay",
        450: "beacon", 451: "locator", 300: "ranger probe trigger holoemitter", 301: "grabber forcer latch_joint nailer",
        302: "user cd_ray transfer colorer materializer painter fx_emitter igniter", 429: "rt_camera",
        303: "speed", 304: "gpulib_switcher cam spark hologrid hudindicator indicator pixel", 305: "input advanced dual_input switch textentry",
        306: "output textreceiver", 307: "explosive simple_explosive detonator", 308: "gps", 452: "waypoint",
        309: "hydraulic motor servo clutch", 310: "target_finder", 311: "water buoyancy",
        312: "keyboard", 313: "numpad", 314: "gyro gimbal", 316: "bus extbus router dish",
        317: "radio twoway_radio", 318: "las_receiver", 319: "freezer", 320: "sound",
        332: "plug dataplug", 333: "socket datasocket",
        334: "emarker marker_list damage_detector exit_point weight", 335: "spawner teleporter",
        441: "cd_disk", 444: "cd_lock", 336: "vthruster", 38: "store data_port meter", 4: "friendslist serverinfo pod eyepod vehicle",
        3: "timer clock delay", 5: "vector text", 43: "gate function range multi if measure vector_gate units",
    }
    for model, keys in defaults.items():
        if key in keys.split():
            return model
    return 38 if category == "Memory" else 42


def legend(go, name, text, pos, color="0.9,0.98,1,1"):
    child = obj(go["__guid"] + "/" + name, name, pos)
    child["Rotation"] = "0,0.70710678,0,0.70710678"
    go["Children"].append(child)
    return add(child, "Sandbox.TextRenderer", __version=2, Scale=0.052,
               HorizontalAlignment="Center", VerticalAlignment="Center",
               TextScope=dict(Text=text, FontName="Poppins", FontSize=56, FontWeight=700, TextColor=color))


def keypad(go):
    box(go, "Shell", "0,0,1.2", (20, 14, 2.4), "0.025,0.039,0.06,1")
    box(go, "Rim", "0,0,2.4", (19.5, 13.5, 0.18), "0.055,0.083,0.116,1")
    box(go, "LCD", "7.4,0,2.57", (3.4, 12, 0.25), "0.004,0.038,0.033,1")
    display = legend(go, "Readout", "READY", "7.4,0,2.74", "0.24,1,0.74,1")
    for i, label in enumerate("123456789*0#"):
        key = obj(go["__guid"] + "/key" + label, "Key" + str(i), f"{3.25-i//3*3.5},{(1-i%3)*4},2.8")
        go["Children"].append(key)
        box(key, "Cap", "0,0,0", (3.08, 3.52, 0.6), "0.12,0.17,0.23,1")
        legend(key, "Legend", label, "0,0,0.34")
    return go, add(go, "SWKeypad", Display=display)


def lever(go):
    box(go, "Mount", "0,0,1", (8, 18, 2), "0.045,0.06,0.085,1")
    box(go, "Travel", "0,0,2.05", (3, 16, 0.15), "0.009,0.014,0.02,1")
    for i in range(-4, 5):
        box(go, "Mark" + str(i), f"2.55,{i*1.8},2.04", (1 if i%2 == 0 else 0.5, 0.12, 0.12), "0.4,0.9,0.8,1")
    arm = obj("lever/arm", "Handle", "0,0,3")
    go["Children"].append(arm)
    rod = obj("lever/rod", "Valve", scale="1.8,1.8,1.8")
    rod["Rotation"] = "0,0.70710678,0,0.70710678"
    arm["Children"].append(rod)
    add(rod, "Sandbox.ModelRenderer", Model="models/sbox/industrial/modular_pipe_kit/m_pipe_valve_lever.vmdl")
    box(arm, "Grip", "0,0,8.2", (3.4, 2.4, 2.4), "0.95,0.28,0.035,1")
    add(arm, "Sandbox.BoxCollider", Center="0,0,4.7", Scale="2.8,2.4,9.4")
    handle = add(arm, "Sandbox.Rigidbody", Gravity=False, MotionEnabled=True, MassOverride=0.5)
    return go, add(go, "SWLever", Handle=handle, DefaultHousing=424)


def seven_segment(go):
    # Keep the hulls on the device so every bar selects the same wiring and rigid body.
    # The OBJ importer maps file XYZ to model ZXY.
    vertices = []
    for line in (OUT / "gates/segment.obj").read_text().splitlines():
        if line.startswith("v "):
            y, z, x = map(float, line.split()[1:])
            vertices.append((x, y, z))
    bars = []
    # Local +X is up the digit, -Y is the viewer's right.
    for name, x, y in (("A", 10, 0), ("B", 5, -5), ("C", -5, -5), ("D", -10, 0),
                       ("E", -5, 5), ("F", 5, 5), ("G", 0, 0)):
        child = obj("decoder/" + name, name, f"{x},{y},0")
        points = vertices
        if y:
            child["Rotation"] = "0,0,0.70710678,0.70710678"
            points = [(-v, u, z) for u, v, z in vertices]
        go["Children"].append(child)
        bars.append(add(child, "Sandbox.ModelRenderer", Model="swire/gates/segment.vmdl",
                        Tint="0.1,0.95,0.65,1" if name != "G" else "0.04,0.045,0.05,1"))
        add(go, "Sandbox.HullCollider", suffix="/" + name, Type="Points",
            Points=[f"{x+u:g},{y+v:g},{z:g}" for u, v, z in points])
    return go, add(go, "SWDecoder", Bars=bars)


# Screen defaults match SWScreenFit.Preset. Keep the existing child IDs for saved builds.
SCREENS = {"SWConsole": 500, "SWDigital": 500, "SWGraphics": 505, "SWTextScreen": 505,
           "SWScope": 523, "SWLcd": 523, "SWScreen": 502, "SWRenderScreen": 505,
           "SWTablet": 500, "SWInteractiveProp": 502}


def screen_geometry(kind):
    key = "monitor" if SCREENS[kind] == 523 else "big" if SCREENS[kind] == 505 else "wide"
    source = (OUT / "lcd/cases.csx").read_text()
    record = next(line for line in source.splitlines() if f'new SWLcdCase("{key}",' in line)
    w, h, depth, width, height, z = [float(v.rstrip("f")) for v in record.split(", ")[3:9]]
    sx = sy = 1
    if kind == "SWTablet":
        sx, sy = 14 / h, 20 / w
    elif SCREENS[kind] == 500:
        sx = (10.4 if kind == "SWConsole" else 9.25) / height
        sy = 18.5 / width
    return key, (sx, sy, 1), (h*sx, w*sy, depth), (height*sx, width*sy), z


def screen_module(go, key, kind, name, color, config):
    model, scale, _, area, z = screen_geometry(kind)
    config["DefaultHousing"] = SCREENS[kind]
    case = obj(go["__guid"] + "/Case", "Case", scale=",".join(f"{v:.9g}" for v in scale))
    go["Children"].append(case)
    body = add(case, "Sandbox.ModelRenderer", Model=f"wiremodels/lcd/{model}.vmdl")
    text = kind in ("SWTextScreen", "SWScreen", "SWInteractiveProp")
    if text:
        box(go, "Glass", f"0,0,{z-0.005:g}", (*area, 0.01), "0.009,0.014,0.022,1")
        label = obj(key + "/label", "Display", f"0,0,{z+0.01:g}")
        label["Rotation"] = "0,0.70710678,0,0.70710678"
        go["Children"].append(label)
        config["Display"] = add(label, "Sandbox.TextRenderer", __version=2,
                                Scale=0.035,
                                HorizontalAlignment="Center", VerticalAlignment="Center",
                                TextScope=dict(Text=name, FontName="Poppins",
                                               FontSize=56, FontWeight=700, TextColor=color, LineHeight=1))
    elif kind == "SWTablet":
        config["Case"] = body
        config["Glass"] = box(go, "Surface", f"0,0,{z-0.005:g}", (*area, 0.01), "0.023,0.04,0.06,1")
    elif kind == "SWRenderScreen":
        config["StartActive"] = False
        config["Lens"] = box(go, "Glass", f"0,0,{z-0.005:g}", (*area, 0.01), "1,1,1,1", "swire/media/monitor.vmat")
    else:
        if kind in ("SWConsole", "SWDigital"):
            config["Case"] = body
        # Clamp the outermost pixels so the opposite edge never repeats.
        material = {"SWGraphics": "swire/outputs/graphics.vmat", "SWScope": "swire/outputs/scope.vmat"}.get(kind, "swire/outputs/digital_screen.vmat")
        if kind in ("SWConsole", "SWLcd"):
            area = area[::-1]
        config["Lens"] = box(go, "Lens", f"0,0,{z-0.005:g}", (*area, 0.01), "1,1,1,1", material)
        if kind in ("SWConsole", "SWLcd"):
            go["Children"][-1]["Rotation"] = "0,0,-0.70710678,0.70710678"
    return go, add(go, kind, **config)


def module(key, kind, name, category, settings=None):
    go = obj(key, "Wire " + name)
    color = PALETTE[category]
    depth = module_depth(kind)
    model = housing(key, category)
    config = dict(settings or {})
    if kind == "SWKeypad":
        return keypad(go)
    if kind == "SWLever":
        return lever(go)
    if kind == "SWDecoder":
        return seven_segment(go)
    if kind in SCREENS:
        return screen_module(go, key, kind, name, color, config)
    if kind == "SWMultiSegmentLcd":
        return go, add(go, kind, **config)
    if kind == "SWRenderCamera":
        config["StartActive"] = False
        go["Tags"] = "camera_entity"
        lens = obj(key + "/lens", "Lens", "3.5425,0.08125,16.445")
        lens["Rotation"] = "0,-0.70710678,0,0.70710678"
        go["Children"].append(lens)
        view = add(lens, "Sandbox.CameraComponent", enabled=False, IsMainCamera=False,
                   FieldOfView=80, ZNear=1, ZFar=20000)
        config["Feed"] = add(go, "CameraFeed", Lens=view)
    if model:
        config["DefaultHousing"] = model
        if kind == "SWHudIndicator":
            config["HudDescription"] = ""
        if kind not in ("SWButton", "SWDynamicButton"):
            return go, add(go, kind, **config)
    else:
        case = box(go, "Case", "0,0,1.3", (depth,20,2.6), "0.036,0.047,0.07,1")
        stripe = box(go, "Stripe", f"{1.25-depth/2:g},0,2.7", (0.65,15,0.24), color)
    emissive = "materials/dev/primary_white_emissive.vmat"
    if kind in ("SWIndicator", "SWPixel"):
        config["Lens"] = box(go, "Lens", "0.6,0,2.7", (depth-3.6,18.5,0.3), "0.1,0.16,0.18,1", emissive)
    else:
        if not model:
            box(go, "Glass", "0.6,0,2.7", (10.4,18.5,0.24), "0.009,0.014,0.022,1")
        text = obj(key + "/label", "Display", "0.6,0,2.92")
        text["Rotation"] = "0,0.70710678,0,0.70710678"
        go["Children"].append(text)
        button = kind in ("SWButton", "SWDynamicButton")
        config["Display"] = add(text, "Sandbox.TextRenderer", enabled=not button, __version=2, Scale=0.035,
                                HorizontalAlignment="Center", VerticalAlignment="Center",
                                TextScope=dict(Text="" if button else name, FontName="Poppins", FontSize=56,
                                               FontWeight=700, TextColor=color, LineHeight=1))
    ref = add(go, kind, **config)
    return go, ref

def save(key, root, width=20, depth=14):
    height = 3.1 if key == "keypad" else 2.1 if key == "lever" else 2.9
    kind = root["Components"][0]["__type"] if root["Components"] else ""
    if kind in SCREENS:
        depth, width, height = screen_geometry(kind)[2]
    if key == "waypoint":
        depth, width, height = 12, 8, 3
    if key == "locator":
        depth, width, height = 6.4, 6.4, 2.6
    if key == "beacon":
        depth, width, height = 8, 6, 3
    if key == "cd_disk":
        # Medium at its native pivot. The disk refits the same hulls on a size change.
        for i in range(32):
            points = []
            for j in (i, i+1):
                a = j * math.tau / 32
                for z in (1.474599, 2.799153):
                    for r in (6.1634, 35.0705):
                        points.append(f"{r*math.cos(a):.6f},{r*math.sin(a):.6f},{z:.6f}")
            add(root, "Sandbox.HullCollider", suffix=f"/{i}", Type="Points", Points=points)
    elif key == "cd_lock":
        # The source PHY has 18 sides and radius 6.505, wider than every disk bore.
        # Leave clearance after pair collision is restored on release.
        points = []
        for i in range(18):
            a = i * math.tau / 18
            for z in (-0.21639, 5.44216):
                points.append(f"{5.85*math.cos(a):.6f},{5.85*math.sin(a):.6f},{z:.6f}")
        add(root, "Sandbox.HullCollider", Type="Points", Points=points)
    elif key != "decoder":
        add(root, "Sandbox.BoxCollider", Center=f"0,0,{height/2:g}", Scale=f"{depth},{width},{height:g}")
    add(root, "Sandbox.Rigidbody", Gravity=True, MotionEnabled=True, MassOverride={"cd_disk": 14, "cd_lock": 20, "turret": 10, "hoverball": 1, "vthruster": 3}.get(key, 4))
    root["__variables"] = []
    write(key + ".prefab", dict(RootObject=root, ResourceVersion=2, ShowInMenu=False,
                                DontBreakAsTemplate=False, __references=[], __version=2))

def entry(key, name, category, help_text, path=None):
    if key in GATE_MODES[1:] or key in LEGACY_TOOLS:
        return
    write(key + ".sent", dict(Prefab=path or f"swire/{FOLDERS[key]}/{key}.prefab", Title="Wire " + name,
                              Description=help_text, Category="Wire/" + GROUP[key], __references=[], __version=0))

def build_tools():
    """Give each device a normal Sandbox tool sheet with the chip's own defaults."""
    imports = {}
    source = "\n".join(path.read_text() for path in sorted(OUT.glob("*.csx")))
    for name, base, body in re.findall(r"public (?:sealed )?class (SW\w+) : (\w+)[^\n]*\n\{(.*?)\n\}", source, re.S):
        imports[name] = (base, re.findall(
            r"\[Property, ClientEditable([^\]]*)\] public (\w+) (\w+)(?: \{ get; set; \}([^\n]*)|(?=\n\t\{))", body))

    def settings(kind):
        if kind == "Component":
            return []
        base, local = imports[kind]
        return settings(base) + local

    # Keep existing button presets compatible with the inline grid. Use the same
    # stable IDs as the thumbnail picker so presets and right-click copy agree.
    labels = {name: text.split(separator) for name, text, separator in re.findall(
        r"""static readonly string\[\] (\w+) = "([^"]+)"\.Split\('(.)'\);""", (OUT / "models.csx").read_text())}
    def button_options(variable):
        groups = [(250, "Dynamic", labels["dynamicCaps"])] if variable else [
            (100, "Normal", labels["caps"]), (150, "Small", labels["caps"]),
            (200, "Classic", labels["classic"]), (220, "ClassicSmall", labels["caps"][:10]),
            (230, "Switch", labels["switches"])]
        for start, prefix, names in groups:
            for index, name in enumerate(names):
                if not name:
                    continue
                yield f"\t{prefix}{name.replace(' ', '')} = {start + index},"

    groups = {}
    def mode(key, category, name, prefab, kind=None, preset=None):
        cls = "SWPlace" + "".join(part.title() for part in key.split("_"))
        lines = groups.setdefault(category, ["// Generated by Tools/build_devices.py. Edit chip settings in the device scripts."])
        if key == "wheel":
            lines.extend(["", "[HiddenToolMode]", f'[Title( "Wire {name}" ), Group( "Wire / {GROUP[key]}" ), Icon( "tire_repair" )]',
                          f'public sealed class {cls} : ToolMode, IToolActionEvents', '{',
                          f'\tpublic string AssetPath => "{prefab}";'])
            template = (Path(__file__).parent / "templates/wheeltool.csx.in").read_text()
            fields = [f'\t[Property{attrs}] public {tp} {field} {{ get; set; }}{default}'
                      for attrs, tp, field, default in imports["SWWheel"][1]]
            lines.extend(template.replace("\t// WIRE_SETTINGS", "\n".join(fields)).splitlines())
            lines.append('}')
            return
        depth = f"{module_depth(kind)}f"
        span = "14f" if kind == "SWKeypad" else "18f" if kind == "SWLever" else "20f"
        if kind == "SWDecoder":
            span = "12f"
        if kind == "SWRenderCamera":
            depth, span = "SWModel.CameraSize(ModelId).x", "SWModel.CameraSize(ModelId).y"
        if kind in {"SWLocator", "SWWaypoint"}:
            depth, span = "SWModel.Size(ModelId).x", "SWModel.Size(ModelId).y"
        if kind == "SWBeacon":
            depth, span = "8f", "6f"
        if kind == "SWDiskLock":
            depth, span = "14.39688f", "14.38598f"
        if kind == "SWDisk":
            depth, span = "Shape == null ? 0f : Shape.Model.Bounds.Size.x", "Shape == null ? 0f : Shape.Model.Bounds.Size.y"
        if kind in SCREENS:
            depth, span = "ScreenFit().Size.x", "ScreenFit().Size.y"
        icon = {"SWCameraControl": "videocam", "SWRenderCamera": "videocam", "SWRenderScreen": "tv", "SWGraphicsHud": "dashboard", "SWGraphicsEmitter": "cast", "SWIndicator": "lightbulb", "SWHudIndicator": "speed", "SWServo": "rotate_right", "SWDecoder": "looks_one", "SWHydraulic": "unfold_more"}.get(kind, "memory")
        lines.extend(["", "[HiddenToolMode]", f'[Title( "Wire {name}" ), Group( "Wire / {GROUP[key]}" ), Icon( "{icon}" )]',
                      f'public sealed class {cls} : SWPlacement', '{',
                      f'\tpublic override string AssetPath => "{prefab}";',
                      f'\tpublic override string ToolId => "{cls}";',
                      f'\tpublic override string Description => {json.dumps(HELP[key], ensure_ascii=False)};',
                      f'\tpublic override float Depth => {depth};',
                      f'\tpublic override float Span => {span};'])
        if kind == "SWGpuSwitcher":
            lines.append('\tpublic override string Name => "Wire GPULib Screen Switcher";')
        if kind:
            if kind in SCREENS:
                lines.append(f'\tpublic override int DefaultHousing => {SCREENS[kind]};')
                if kind == "SWDigital":
                    lines.append('\tpublic override SWScreenFit ScreenFit() => SWScreenFit.Digital(ModelId,PixelWidth,PixelHeight,Aspect,ScreenScale);')
                if kind == "SWTablet":
                    lines.append('\tpublic override SWScreenFit ScreenFit() => SWScreenFit.Panel(ModelId,SWTablet.Size(Width,Height));')
                if kind == "SWConsole":
                    lines.append('\tpublic override SWScreenFit ScreenFit() => SWScreenFit.Console(ModelId,Columns,Rows,FontSize);')
            if housing(key, category):
                lines.append(f'\tpublic override int DefaultHousing => {housing(key, category)};')
            if key in {"graphics", "egp_emitter", "egp_hud"}:
                lines.append('\t[Property, Title( "Weld to props" )] public bool WeldProps { get => Attach; set => Attach = value; }')
                lines.append('\t[Property, Title( "Weld to world" )] public bool WeldWorld { get => MountToWorld; set => MountToWorld = value; }')
            if key == "vthruster":
                lines.append('\t[Property, Title( "Rotate before welding" )] public bool RotateBeforeWelding { get; set; }')
            if key in {"thruster", "vthruster"}:
                lines.extend([
                    '\tpublic override void ThrustPreset( string name )',
                    '\t{',
                    '\t\tForce = name == "Fine control" ? 150f : 1500f;',
                    '\t\tForceMin = 0f;',
                    '\t\tForceMax = 10000f;',
                    '\t\tBidirectional = Underwater = true;',
                    '\t\tAboveWater = name != "Submarine";',
                    '\t\tExhaust = name == "Fine control" ? SWThrustEffect.Plasma : SWThrustEffect.Fire;',
                    '\t\tUnderwaterEffect = AboveWater ? SWUnderwaterEffect.Same : SWUnderwaterEffect.Bubbles;',
                    '\t\tThrustSound = AboveWater ? SWThrustSound.Off : SWThrustSound.Machine;',
                    '\t}'])
            if kind in {"SWIndicator", "SWHudIndicator"}:
                label = "Rotate segment or station clock 90°" if kind == "SWIndicator" else "Rotate segment 90°"
                lines.append(f'\t[Property, Title( "{label}" )] public bool RotateSegment {{ get; set; }}')
            if kind == "SWLocator":
                lines.append('\t[Property, Title( "Create Flat to Surface" ), Description( "Turn off to stand new Locators on their edge." )] public bool CreateFlat { get; set; } = true;')
            if kind == "SWWaypoint":
                lines.append('\t[Property, Title( "Auto-link previous" )] public bool AutoLink { get; set; }')
                lines.append('\t[Property, Title( "Create Flat to Surface" )] public bool CreateFlat { get; set; } = true;')
            if kind == "SWTrigger":
                lines.append('\t[Property, Title( "Detection Zone Preview" )] public SWZoneMode ZonePreview { get; set; } = SWZoneMode.Contextual;')
            if kind in {"SWButton", "SWDynamicButton"}:
                enum = kind + "Model"
                lines.extend(['\t[Property, Hide]', f'\tpublic {enum} ButtonModel',
                              '\t{', f'\t\tget => ({enum})ModelId;', '\t\tset => Housing = (int)value;', '\t}'])
            if key in {"lcd", "scope"}:
                lines.append('\t[Property, Title( "Interactive (if available)" )] public bool Interactive { get; set; } = true;')
            for attrs, tp, field, default in settings(kind):
                if kind == "SWWaypoint" and field == "Caption":
                    continue
                if key == "indicator":
                    default = {"Low": " = Color.Red;", "High": " = Color.Green;"}.get(field, default)
                if key == "hudindicator" and field == "HudDescription":
                    default = ' = "";'
                if key == "holoemitter" and field == "MaxFadeTime":
                    # Sandbox restores the previous tool's 600-second default from cookies.
                    # Normalize before the sheet or placement serializes the setting.
                    lines.extend([f'\tfloat _maxFadeTime{default}',
                                  f'\t[Property{attrs}] public float MaxFadeTime',
                                  '\t{',
                                  '\t\tget => _maxFadeTime;',
                                  '\t\tset => _maxFadeTime = value == 600f || !float.IsFinite( value ) ? 5f : SWMath.Limit( value, 0, 100 );',
                                  '\t}'])
                    continue
                if field == "ShootSound":
                    # The native sound picker reads the current selection even before placement.
                    lines.extend(['\tstring _shootSound;',
                                  f'\t[Property{attrs}, System.Text.Json.Serialization.JsonIgnore] public string ShootSound',
                                  '\t{',
                                  '\t\tget => string.IsNullOrWhiteSpace(_shootSound) ? SWModel.GunSound(ModelId, "") : _shootSound;',
                                  '\t\tset => _shootSound = value;',
                                  '\t}'])
                    continue
                if key == "relay":
                    default = {"Poles": " = 1;", "Throws": " = 2;"}.get(field, default)
                if key == "radio":
                    default = {"Signals": " = 4;"}.get(field, default)
                if key == "target_finder":
                    default = {"MaxTargets": " = 1;"}.get(field, default)
                    # Saved tool settings bypass slider bounds. Keep the tool and spawn request in sync.
                    if field in {"MinRange", "Radius", "MaxTargets", "MaxBogeys"}:
                        member = "_" + field[0].lower() + field[1:]
                        bound = {"MaxTargets": "Math.Clamp( value, 1, 10 )",
                                 "MaxBogeys": "Math.Clamp( value, 0, 30 )"}.get(
                                     field, "SWMath.Limit( SWMath.Clean( value ), 1f, 10000f )")
                        lines.extend([f'\t{tp} {member}{default}',
                                      f'\t[Property{attrs}] public {tp} {field}',
                                      '\t{', f'\t\tget => {member};',
                                      f'\t\tset => {member} = {bound};', '\t}'])
                        continue
                if key == "interactiveprop":
                    default = {"SwitchCount": " = 2;", "KnobCount": " = 1;", "ButtonCount": " = 1;"}.get(field, default)
                if key == "ranger":
                    default = {"OutputDistance": " = true;"}.get(field, default)
                if key == "textreceiver" and field == "Matches":
                    default = ' = "Hello World";'
                if key == "values" and (slot := re.fullmatch(r"(Type|Value)([0-9]+)", field)):
                    n = int(slot[2])
                    if field == "Type1":
                        lines.append('\tpublic SWConstantSlots Slots { get; private set; } = new SWConstantSlots();')
                    getter, args = ("TypeAt", f"value, Value{n}") if tp == "SWConstantKind" else ("SourceAt", f"Type{n}, value")
                    lines.append(f'\t[Property{attrs}] public {tp} {field} {{ get => Slots.{getter}( {n-1} ); set => Slots.Set( {n-1}, {args} ); }}')
                    continue
                if key == "thruster" and field in {"Force", "ForceMin", "ForceMax"}:
                    attrs = attrs.replace("Step(0.01f)", "Step(1)")
                if key == "beacon" and field == "OutputDistance":
                    default = " = true;"
                if key == "light":
                    # Lamp shares the light driver but starts white and switched on.
                    default = {"Colour": " = Color.Black;", "Brightness": " = 2f;", "Distance": " = 256f;",
                               "StartOn": "", "Radiant": ""}.get(field, default)
                if key == "twoway_radio" and field == "Channel":
                    default = " = 1;"
                if key in GATE_MODES and field == GATE_CHOICES.get(key, (None, "Operation"))[1] and tp != "int":
                    attrs += ", Hide"
                if kind in {"SWHydraulic", "SWMotor"} and field in {"ShowLaser", "Reach"}:
                    continue  # The controller uses the two selected anchors.
                if preset and field in preset:
                    default = f" = {tp}.{preset[field]};"
                lines.append(f'\t[Property{attrs}] public {tp} {field} {{ get; set; }}{default}')
            if key in GATE_MODES:
                lines.append('\tpublic override string Name => "Wire Gate";')
                lines.append('\tpublic override bool IsGate => true;')
                for _, tp, field, _ in settings(kind):
                    if key == "ram" and field == "Capacity":
                        preset = " || ".join(f"Capacity == {n}" for n in GATE_CHOICES[key][2] if n)
                        lines.extend(["\tpublic override int GateIndex", "\t{",
                                      f"\t\tget => {preset} ? Capacity : 0;",
                                      "\t\tset { if ( value != 0 ) Capacity = value; else if ( GateIndex != 0 ) Capacity = 256; }",
                                      "\t}"])
                    elif field == GATE_CHOICES.get(key, (None, "Operation"))[1]:
                        lines.append(f'\tpublic override int GateIndex {{ get => (int){field}; set => {field} = ({tp})value; }}')
            # A more specialized module (e.g. Advanced Input) has a tool of its own.
            exclusions = [f"obj.GetComponent<{derived}>() != null"
                          for derived, (base, _) in imports.items() if base == kind]
            guard = " || ".join(exclusions) + " ? null : " if exclusions else ""
            lookup = "GetComponentInParent" if kind in {"SWHydraulic", "SWMotor", "SWServo"} else "GetComponent"
            if kind != "SWDisk":
                lines.append(f'\tpublic override string Settings() => WriteConfiguration<{kind}>();')
            lines.append(f'\tpublic override SWDevice Match( GameObject obj ) => {guard}obj.{lookup}<{kind}>();')
            if kind in {"SWHydraulic", "SWMotor", "SWServo", "SWDisk"}:
                # Keep the original mounted script path when older Workshop copies are present.
                body = Path(__file__).parent / f"templates/{key}tool.csx.in"
                lines.extend(["", f"\t// Placement behavior from Tools/templates/{key}tool.csx.in", *body.read_text().splitlines()])
        lines.append('}')
        if kind in {"SWButton", "SWDynamicButton"}:
            lines.extend(["", f"public enum {kind}Model", "{", *button_options(kind == "SWDynamicButton"), "}"])

    for key, kind, name, category, help_text, *preset in DEVICES:
        if key in {"expression2","multisegmentlcd"}:  # Custom placement and upload tools
            continue
        mode(key, category, name, f"swire/{FOLDERS[key]}/{key}.prefab", kind, *preset)
    for key, (category, name, prefab) in NATIVE.items():
        mode(key, category, name, f"entities/{prefab}.prefab")
    for category, lines in groups.items():
        path = OUT / category.lower() / "tools.csx"
        content = "\n".join(lines) + "\n"
        if path.exists() and path.read_text() == content:
            continue
        if CHECK:
            raise SystemExit(f"Out of date {path}")
        path.write_text(content)

def build_catalog():
    """Use one source for the spawn list, contextual help, and tab entries."""
    names = {key: title for key, _, title, *_ in DEVICES}
    names.update({k: title for k, (_, title, _) in NATIVE.items()})

    def tool(key):
        if key == "multisegmentlcd":
            return "SWPlaceMultiSegmentLcd"
        return "SWPlace" + "".join(part.title() for part in key.split("_"))

    lines = ["// Generated by Tools/build_devices.py", "public static class SWCatalog", "{",
             "\tpublic static void Fill( SWComponentTree tab )", "\t{"]
    for group, keys in GROUPS.items():
        for key in sorted(keys.split(), key=names.get):
            lines.append(f'\t\ttab.Entry( "{group}", "{names[key]}", "{tool(key)}" );')
    # Emit aliases last so name searches can use the first (primary) location.
    for key, group in EXTRA_GROUPS.items():
        lines.append(f'\t\ttab.Entry( "{group}", "{names[key]}", "{tool(key)}" );')
    # Compiled prefab instances may only carry a file stem. Generate titles
    # from the same catalog as the tools, testing derived types first.
    lines += ["\t}", "\tpublic static string PrintName( SWDevice device )", "\t{",
              f'\t\tif ( device is SWWheel ) return "Wire {names["wheel"]}";']
    bases = ("SWDataPort", "SWArray", "SWInput", "SWGraphics", "SWLight")
    for key, cls, *_ in sorted(DEVICES, key=lambda row: row[1] in bases):
        lines.append(f'\t\tif ( device is {cls} ) return "Wire {names[key]}";')
    # Resolve inspection to exactly the same guide as the placement tool.
    lines += ['\t\treturn "Wire " + device.DeviceName;', "\t}", "\tpublic static string ToolFor( GameObject obj )", "\t{",
              '\t\tif ( !obj.IsValid() ) return "";',
              '\t\tvar device = SWDevice.AtHit( obj );',
              '\t\tif ( !device.IsValid() )',
              '\t\t{']
    lines.append(f'\t\t\tif ( obj.GetComponentInParent<WheelEntity>().IsValid() ) return "{tool("wheel")}";')
    lines += ['\t\t\treturn "";', '\t\t}',
              f'\t\tif ( device is SWWheel ) return "{tool("wheel")}";']
    for key, cls, *_ in sorted(DEVICES, key=lambda row: row[1] in bases):
        lines.append(f'\t\tif ( device is {cls} ) return "{tool(key)}";')
    lines += ['\t\treturn "";', "\t}", "\tpublic static void Gates( SWGatePicker menu )", "\t{"]
    categories = {}

    def gate(key, family, title, index, alias=False):
        categories[family] = None
        suffix = f', "{names[key]}"' if alias else ""
        lines.append(f'\t\tmenu.Item( "{family}", "{title}", "{tool(key)}", {index}{suffix} );')

    source = "\n".join((OUT / f"{n}.csx").read_text() for n in ("gates", "vectors", "text", "advancedgates"))
    for key, enum, category in [
            ("gate", "SWBinaryOp", "Arithmetic"), ("function", "SWUnaryOp", "Functions"),
            ("range", "SWRangeOp", "Comparison"), ("multi", "SWFold", "Multi-input"),
            ("vector_gate", "SWVectorOp", "Vector"), ("measure", "SWMeasureOp", "Vector measures"),
            ("text", "SWTextOp", "Text"), ("calendar", "SWCalendarOp", "Time"),
            ("angle_gate", "SWAngleOp", "Angle"), ("entity_gate", "SWEntityOp", "Entity")]:
        body = re.search(r"enum " + enum + r"\s*\{([^}]+)", source)[1]
        for i, operation in enumerate(re.findall(r"\w+", body)):
            family = category
            if key == "gate":
                if 12 <= i <= 17: family = "Logic"
                if 18 <= i <= 23: family = "Comparison"
                if 24 <= i <= 28: family = "Bitwise"
                if 29 <= i <= 31: family = "Trigonometry"
            if key == "function":
                if operation == "Not": family = "Logic"
                if operation == "BitNot": family = "Bitwise"
                if 13 <= i <= 26: family = "Trigonometry"
            title = re.sub("([a-z])([A-Z])", r"\1 \2", operation)
            title = {"Os Time": "OS Time", "Os Date": "OS Date", "Time Date Decoder": "Time/Date Decoder",
                     "Angles Radians": "Angles (radians)", "To String Value": "To String"}.get(title, title)
            if family == "Logic":
                title = title.upper()
            gate(key, family, title, f"(int){enum}.{operation}")
    for key, family in (("if","Logic"), ("router","Logic"), ("array","Collections"), ("units","Arithmetic"),
                        ("quadratic","Arithmetic"), ("grid_ram","Memory"), ("write_only","Memory")):
        gate(key, family, names[key], 0)
    for key, (family, _, choices) in GATE_CHOICES.items():
        for selection, title in choices.items():
            index = str(selection or 0) if not isinstance(selection, str) else f"(int){selection}"
            gate(key, family, title, index, alias=True)
    lines.extend(["\t}", f'\tpublic const string GateCategories = "{"|".join(categories)}";', "}"])
    path = OUT / "catalog.csx"
    text = "\n".join(lines) + "\n"
    if not path.exists() or path.read_text() != text:
        if CHECK:
            raise SystemExit(f"Out of date {path}")
        path.write_text(text)


def build():
    if not CHECK:
        OUT.mkdir(exist_ok=True, parents=True)
    for key, kind, name, category, help_text, *preset in DEVICES:
        go, _ = module(key, kind, name, category, *preset)
        save(key, go, width=14 if kind == "SWKeypad" else 18 if kind == "SWLever" else 20, depth=module_depth(kind))
        entry(key, name, category, help_text)
    for key, (category, name, prefab) in NATIVE.items():
        entry(key, name, category, HELP[key], f"entities/{prefab}.prefab")
    build_tools()
    build_catalog()

if __name__ == "__main__":
    build()
