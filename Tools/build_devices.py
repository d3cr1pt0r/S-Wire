"""Rebuild S&Wire spawn entries and prefab sources with stable component IDs."""
import json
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
    "Examples": "0.22,1,0.57,1", "Computing": "0.96,0.45,0.77,1"
}
# Identifier, component, name, category, help, optional serialized preset
DEVICES = [
    ("value", "SWValue", "Value", "Inputs", "Set Value in the Wire Value tool. Click a placed chip with that tool to change its output."),
    ("switch", "SWSwitch", "Switch", "Inputs", "Choose On and the two levels in the tool settings, or wire Set and Toggle."),
    ("input", "SWInput", "Key Input", "Inputs", "Bind positive and negative keys for the creator or driver. Supports analog input and toggling."),
    ("advanced", "SWAdvancedInput", "Advanced Input", "Inputs", "Adjust a bounded value over time with two keys or Direction. Pulse Reset to restore Start Value."),
    ("gate", "SWGate", "Math & Logic", "Gates", "Choose a two-input calculation, comparison, logic or bitwise operation."),
    ("and", "SWGate", "AND", "Gates", "Outputs one while both A and B are positive.", {"Operation":"And"}),
    ("not", "SWFunction", "NOT", "Gates", "Outputs one when A is zero or negative.", {"Operation":"Not"}),
    ("function", "SWFunction", "Function", "Gates", "Choose a single-input math or trigonometric operation.", {"Operation":"Abs"}),
    ("multi", "SWMulti", "Multi Gate", "Gates", "Set Inputs to use A through H. Select mode reads Choice from 1 to 8."),
    ("range", "SWRange", "Range", "Gates", "Clamp a number or test inclusive or exclusive bounds."),
    ("if", "SWIf", "If", "Gates", "Select IfTrue or IfFalse using Condition."),
    ("router", "SWRouter", "Router", "Gates", "Route Data to outputs A through H using Path 1 through 8."),
    ("decoder", "SWDecoder", "Seven Segment", "Gates", "Display the last digit, or turn on Manual to light segments A through G individually."),
    ("latch", "SWLatch", "Latch", "Memory", "Choose edge, transparent, SR, RS or toggle operation."),
    ("counter", "SWCounter", "Counter", "Memory", "Count rising edges up or down. Reset clears the count."),
    ("ram", "SWRam", "RAM", "Memory", "Write Data at AddrWrite while Clk is positive. Read AddrRead. Cell numbering starts at zero."),
    ("read_port", "SWReadPort", "Read Port", "Memory", "Connect a Memory socket and supply an Address."),
    ("rom", "SWRom", "ROM", "Memory", "Enter space or comma separated numbers in Values. Read from address zero. Size gives the cell count."),
    ("bus", "SWAddressBus", "Address Bus", "Memory", "Map four memory devices by start address, size and local offset. Rate counts external accesses per second."),
    ("timer", "SWTimer", "Timer", "Time", "Time Run, accumulate A, derive, smooth or measure change."),
    ("clock", "SWClock", "Clock", "Time", "Adjust period, duty, waveform and levels. Turn off Free Running to use Run."),
    ("delay", "SWDelay", "Delay", "Time", "A pulse on Clk triggers the delay then the hold. Set zero delay for a one-shot."),
    ("screen", "SWScreen", "Screen", "Outputs", "Display A and optionally B. Hold freezes the reading."),
    ("indicator", "SWIndicator", "Indicator", "Outputs", "Interpolate between two colors using A."),
    ("pixel", "SWPixel", "RGB Pixel", "Outputs", "Drive Red, Green and Blue from zero to 255."),
    ("vector", "SWVector", "Vector", "Data", "Assemble X, Y and Z and an editable offset into a single vector."),
    ("vector_gate", "SWVectorGate", "Vector Gate", "Gates", "Connect vector sockets for arithmetic, rotation, latching, calculus and direction operations."),
    ("measure", "SWMeasure", "Vector Measure", "Gates", "Compare vectors or compute length, distance, dot product or angle."),
    ("gps", "SWGps", "GPS", "Sensors", "World position and up to 256 waypoints. Pulse Store, Next or Remove Position."),
    ("gyro", "SWGyroscope", "Gyroscope", "Sensors", "Pitch, yaw and roll in degrees on X, Y and Z. Signed or unsigned."),
    ("speed", "SWSpeedometer", "Speedometer", "Sensors", "Read velocity in world or local space, angular velocity and speed in mph and km/h."),
    ("locator", "SWLocator", "Locator", "Sensors", "Output a beacon position and VX, VY and VZ velocity components."),
    ("waypoint", "SWWaypoint", "Waypoint", "Sensors", "Link the following waypoint to Next. A Beacon Sensor advances within Radius."),
    ("trigger", "SWTrigger", "Trigger", "Sensors", "Count physics objects in a world-aligned box and pulse Entered or Exited on crossings."),
    ("beacon", "SWBeacon", "Beacon Sensor", "Sensors", "Use a GPS position as Target to measure displacement, distance, bearing and elevation."),
    ("ranger", "SWRanger", "Ranger", "Sensors", "Trace up from the glass or along Direction. Read distance, hit, normal and position."),
    ("probe", "SWEntityProbe", "Entity Probe", "Sensors", "Inspect the object under a Ranger. Read mass, frozen state and a vector property."),
    ("water", "SWWater", "Water Sensor", "Sensors", "Detect whether the device is inside water."),
    ("vthruster", "SWVectorThruster", "Vector Thruster", "Physics", "Set direction by vector or XYZ inputs. Mul sets signed force. Link Entity to push a marked prop."),
    ("weight", "SWWeight", "Weight", "Physics", "Adjust mass in kilograms on this module or a linked Entity. Zero uses the configured default."),
    ("freezer", "SWFreezer", "Freezer", "Physics", "Freeze this module or a linked Entity on positive input. Release to unfreeze."),
    ("radio", "SWRadio", "Radio", "Data", "Match channel numbers on a transmitter and receivers belonging to the same player."),
    ("text", "SWText", "Text Gate", "Data", "Set literal text or process linked strings. Out carries length, comparison or conversion results."),
    ("text_screen", "SWTextScreen", "Text Screen", "Outputs", "Display a string from a Text Gate or an editable message."),
    ("expression", "SWExpression", "Numeric Expression", "Computing", "Edit Code to calculate Out and X, Y, Z from A through D. Supports a numeric subset of E2."),
    ("expression2", "SW2Chip", "Expression 2", "Computing", "Right-click with the Expression 2 tool to edit a C# subset program."),
    ("digital", "SWDigital", "Digital Screen", "Outputs", "Set resolution, aspect ratio and screen scale. Pulse Clk at PixelX and PixelY to plot PixelG, or enable RGB for color."),
    ("graphics", "SWGraphics", "Graphics Screen", "Outputs", "Link the EGP socket to a Numeric Expression. Supports 32 retained shapes in 512 by 512 coordinates."),
    ("scope", "SWScope", "Oscilloscope", "Outputs", "Sweep Y across the display or disable Sweep to plot X and Y. Hold pauses sampling."),
    ("lcd", "SWLcd", "Character LCD", "Outputs", "Two lines of 16 characters. Write ASCII codes with CharAddress, Character and Clk."),
    ("write_port", "SWWritePort", "Write Port", "Memory", "Supply Address and Data and pulse Clk to write into a linked memory. Out confirms success."),
    ("store", "SWDataStore", "Data Store", "Data", "Retain eight values for a Data Transferer to read or write. Also accepts memory links."),
    ("transfer", "SWTransfer", "Data Transferer", "Data", "Aim up from the glass at another transferer, a satellite dish or a data store. Send enables store writes."),
    ("dish", "SWDish", "Satellite Dish", "Data", "Link the Receiver socket to a Data Transferer. Aim a second transferer at this dish."),
    ("meter", "SWDataRate", "Data Rate", "Data", "Pass Input to Out. Measure signal changes and addressed transactions per second."),
    ("data_port", "SWDataPort", "Data Port", "Data", "Read In0 through In7 or write to Port0 through Port7 using addressed ports."),
    ("relay", "SWRelay", "Relay", "Data", "Route one pair to A and B. Switch selects 1 through 4 or 0 for off."),
    ("quadratic", "SWQuadratic", "Quadratic", "Gates", "Find both real roots of A x squared plus B x plus C. Valid is zero for no solution."),
    ("units", "SWUnits", "Unit Converter", "Gates", "Convert between length, speed or mass units. Set From and To or use text links."),
    ("sound", "SWSound", "Sound Emitter", "Outputs", "Pulse Play, Stop or Toggle. Set volume and relative pitch in percent.", {"Sample":"sounds/flashlight/flashlight-on.sound"}),
    # storage
    ("array", "SWArray", "Array Gate", "Memory", "Create, read, write and search a one-based numeric array. Count and Found report the length and first matching index."),
    ("dhdd", "SWDupeDrive", "Dupe Drive", "Memory", "Capture an Array into saved device storage. Enable AllowWrite and pulse Store to snapshot the data."),
    ("hdd", "SWDrive", "Flash Drive", "Memory", "Address a host data file scoped to the creator and drive ID. Drive capacity is measured in cells."),
    ("extbus", "SWExtendedBus", "Extended Bus", "Memory", "Configure eight inclusive address ranges through registers 0 to 15. User data starts at register 32 by default."),
    ("cd_disk", "SWDisk", "Optical Disk", "Memory", "Stores 16 tracks with 64 angular sectors each. Aim an Optical Head at the face to read or write a sector."),
    ("cd_ray", "SWDiskHead", "Optical Head", "Memory", "Read or write the disk sector under the ray. Moving or rotating the disk changes the address."),
    # end storage
    # connectors
    ("plug", "SWPlug", "Plug", "Connectors", "Bring this plug within range of a Socket on the same channel for eight bidirectional lines."),
    ("socket", "SWSocketDevice", "Socket", "Connectors", "Receives a nearby Plug. A through H travel both ways. Eject disconnects the pair."),
    ("twoway_radio", "SWDuplex", "Two-way Radio", "Connectors", "Two matching radios exchange A through D in both directions. Use one pair per channel."),
    ("dataplug", "SWDataPlug", "Data Plug", "Connectors", "Plug into a nearby Data Socket and address the memory connected at the other end."),
    ("datasocket", "SWDataSocket", "Data Socket", "Connectors", "Connect a local bank to Memory. The opposite Data Plug can read or write it."),
    # end connectors
    # detection
    ("emarker", "SWMarker", "Entity Marker", "Detection", "Place on a prop to publish its entity and world position. A Ranger can supply the marked object instead."),
    ("marker_list", "SWMarkerList", "Advanced Marker", "Detection", "Store entities from a marker, select by one-based Index, remove one or clear the list."),
    ("target_finder", "SWFinder", "Target Finder", "Detection", "Scan a cone, sphere or box for nearby physics props. Hold locks the current target. Next cycles matches."),
    ("damage_detector", "SWDamage", "Damage Detector", "Detection", "Reports health lost by a mounted or linked prop, with a pulse for each sample."),
    ("friendslist", "SWFriends", "Friends List", "Detection", "Count connected friends of the host or matching names from a comma-separated list. Index selects a player."),
    ("serverinfo", "SWServer", "Server Info", "Detection", "Reports connected players, capacity and session uptime. The host name is shown on the chip."),
    # end detection
    # mechanics
    ("latch_joint", "SWLatchJoint", "Constraint Latch", "Mechanics", "Hold Activate to weld to a marked or traced prop. Lower Activate to release."),
    ("grabber", "SWGrabber", "Grabber", "Mechanics", "Hold Grab to lock the first prop in front of this chip. Release to drop it."),
    ("motor", "SWMotor", "Motor", "Mechanics", "Link Target to an Entity Marker. Mul drives a hinge at the configured angular speed."),
    ("clutch", "SWClutch", "Clutch", "Mechanics", "Use Friction to resist relative rotation around the hinge axis."),
    ("hydraulic", "SWHydraulic", "Hydraulic", "Mechanics", "Set the target length between the chip and a marked body. Constant and Damping tune spring response."),
    ("nailer", "SWFastener", "Fastener", "Mechanics", "Pulse Weld, Axis or Ballsocket to attach an aimed prop. Pulse Release to remove the joint."),
    ("forcer", "SWForcer", "Forcer", "Mechanics", "Apply force, offset force or axial velocity to the prop under the beam."),
    ("buoyancy", "SWBuoyancy", "Buoyancy", "Mechanics", "Mount on a prop or link an Entity. Percent controls how much gravity to counteract while in water."),
    ("gimbal", "SWGimbal", "Gimbal", "Mechanics", "Turn a mounted body toward a position or vector. Angle overrides direction and AngleOffset adjusts alignment."),
    ("teleporter", "SWTeleporter", "Teleporter", "Mechanics", "Pulse Jump to relocate the mounted prop to XYZ or a linked Position. Angle optionally rotates it."),
    # end mechanics
    # controls
    ("button", "SWButton", "Button", "Inputs", "Hold or toggle. Pressed is binary, Out uses your configured values. Pick a model in Tools. Shift + R applies it to an existing button."),
    ("dynamic_button", "SWDynamicButton", "Dynamic Button", "Controls", "Use to press, hold or toggle. Set drives the state. Configure both numeric levels."),
    ("lever", "SWLever", "Lever", "Controls", "Hold Use and move across the face. Min, Max and SetValue control the range and position."),
    ("graphics_tablet", "SWTablet", "Graphics Tablet", "Controls", "Aim at the face for normalized X and Y coordinates. Hold Use to draw."),
    ("interactiveprop", "SWInteractiveProp", "Interactive Panel", "Controls", "Use the top half to toggle two switches. Hold Use across the bottom half to adjust a slider."),
    ("keypad", "SWKeypad", "Keypad", "Controls", "Press digits on the face. The star clears the entry and the hash confirms. Valid and Invalid pulse separately."),
    ("numpad", "SWNumpad", "Numpad", "Controls", "Use digits on the pad or drive Key0 through Key9. Each key has a corresponding output. Channel matches Numpad Output."),
    ("output", "SWKeyOutput", "Numpad Output", "Controls", "Send A to one key on the creator’s matching Wire Numpads. No operating system input is sent."),
    ("user", "SWUser", "User", "Controls", "Pulse Fire to press an interactive Wire device in front of this chip."),
    # end controls
    # entry
    ("textentry", "SWTextEntry", "Text Entry", "Controls", "Use to open a text field. Enter publishes String and a Clk pulse to matching receivers."),
    ("keyboard", "SWKeyboard", "Keyboard", "Controls", "Use to type into a dedicated field. String updates live. Key gives the last character code. Enter submits."),
    ("textreceiver", "SWTextReceiver", "Text Receiver", "Controls", "Receive submitted Wire messages on the same channel, optionally filtered by prefix."),
    # end entry
    # vehicles
    ("pod", "SWPod", "Pod Controller", "Vehicles", "Mount on a chair or link a marked vehicle. Read occupancy, driver, heading, movement and speed."),
    ("eyepod", "SWEyePod", "Eye Pod", "Vehicles", "Read driver yaw and pitch changes. Choose absolute angles or per-step movement."),
    ("exit_point", "SWExit", "Exit Point", "Vehicles", "Mark the seat and place this chip at its exit. Disable to restore the previous exit points."),
    ("vehicle", "SWVehicle", "Vehicle Controller", "Vehicles", "Mount on an empty buggy or wire its marker. Raise Engine to enable throttle, steering and handbrake."),
    ("cam", "SWCameraControl", "Camera Controller", "Vehicles", "Link Camera to a Wire Camera Video output. While Activated, set lens position, rotation and field of view. HitPos follows the view ray."),
    # end vehicles
    # worldtools
    ("balloondeployer", "SWBalloon", "Balloon Deployer", "Mechanics", "Pulse Deploy for a tethered balloon. Set Length, Force and BalloonType. Retract removes only that balloon."),
    ("spawner", "SWSpawner", "Prop Spawner", "Mechanics", "Sample a marked or mounted prop model. Pulse Spawn or Undo. The limit caps the number of live copies."),
    ("colorer", "SWColorer", "Colorer", "Effects", "Read RGBA from the surface in front. Raise Fire to tint it with four channels or a vector."),
    ("materializer", "SWMaterial", "Materializer", "Effects", "Pulse Paint to change the hit prop material. Choose Steel, Tiles, White, Glow or Restore."),
    ("painter", "SWPainter", "Painter", "Effects", "Pulse Paint to stamp a colored mark on a surface. Clear removes the marks made by this chip."),
    ("trail", "SWTrail", "Trail", "Effects", "Set enables a fading trail. Length is in seconds. Width and RGBA are adjustable."),
    # end worldtools
    # media
    ("consolescreen", "SWConsole", "Console Screen", "Media", "Address a 30 by 18 text display. Pulse Clk to store Char and CharParam at CharX and CharY."),
    ("gpulib_switcher", "SWVideoSwitch", "Display Switcher", "Media", "Link a marked Camera Monitor to Target. Select switches its video between cameras A and B."),
    ("hudindicator", "SWHudIndicator", "HUD Indicator", "Media", "Displays A and a percentage bar on the creator’s HUD. Choose a slot, range and label. HideHUD hides the readout."),
    ("las_receiver", "SWLaserReceiver", "Pointer Receiver", "Media", "Choose the Wire Pointer tool and hold primary to send a world position to your matching channel."),
    # end media
    # effects
    ("hologrid", "SWHoloGrid", "Holo Grid", "Effects", "Transform Holo Emitter coordinates relative to the grid, a marked prop, or world coordinates."),
    ("holoemitter", "SWHolo", "Holo Emitter", "Effects", "Use local XYZ or a world Pos. Connect Grid to change the reference frame."),
    ("fx_emitter", "SWEffects", "FX Emitter", "Effects", "Turn On and choose an effect. Delay controls repetition. A Direction vector orients it."),
    ("signal_pop", "SWSignalPop", "Signal Pop", "Effects", "Pulse Trigger for a cosmetic pop at the marked position. Has no effect on props or players."),
    ("timed_pop", "SWTimedPop", "Timed Pop", "Effects", "Cosmetic countdown with Start, Delay and Cancel. Out pulses when the effect plays."),
    ("spark", "SWSpark", "Spark Light", "Effects", "Play a local spark animation while Lit is high."),
    # end effects
    # constants
    ("dual_input", "SWDualInput", "Dual Input", "Controls", "Choose independent values for positive, negative and idle states. Bind keys for the creator or driver."),
    ("values", "SWConstants", "Value Bank", "Controls", "Eight numeric constants and a text value on one chip."),
    # end constants
]
# These are references to installed parent content. Sandbox owns their behavior.
NATIVE = {
    "light": ("Outputs", "Light", "sents/lights/bulblight"),
    "lamp": ("Outputs", "Lamp", "sents/lights/spotlight"),
    "thruster": ("Physics", "Thruster", "thruster/basic"),
    "hoverball": ("Physics", "Hoverball", "hoverball/hoverball"),
    "wheel": ("Physics", "Wheel", "wheel/basic"),
    "camera": ("Sensors", "Camera", "camera/camera_entity"),
    "tv": ("Outputs", "Camera Monitor", "sents/tv/tv"),
}

HELP = {key: description for key, _, _, _, description, *_ in DEVICES}
HELP.update({
    "light": "Wire On to a switch, or pulse TurnOn and TurnOff independently.",
    "lamp": "Wire On to a switch, or pulse Toggle to change the light state.",
    "thruster": "Connect Activate and Reverse to control the Sandbox thruster.",
    "hoverball": "Wire Up and Down to change altitude. Pulse Toggle to switch hovering.",
    "wheel": "Wire Forward, Reverse and Brake to drive the wheel. TurnLeft and TurnRight steer it.",
    "camera": "Select Display on a Camera Monitor, then connect this camera's Video output.",
    "tv": "Connect Display to a Camera's Video output. Wire On to control power.",
    "dial": "An expression chip draws an animated dial. Inspect Code to edit it.",
})

FOLDERS = {key: category.lower() for key, _, _, category, *_ in DEVICES}
FOLDERS.update({key: category.lower() for key, (category, _, _) in NATIVE.items()})
FOLDERS["demo"] = "examples"
FOLDERS["dial"] = "examples"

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

def add(go, kind, *, enabled=True, **settings):
    ident = uid(go["__guid"] + "/" + kind)
    go["Components"].append(dict(__type=kind, __guid=ident, __enabled=enabled, Flags=0, **settings))
    return dict(_type="component", component_id=ident, go=go["__guid"], component_type=kind.split(".")[-1])

def box(go, name, pos, dimensions, tint, material="materials/dev/primary_white.vmat"):
    scale = ",".join(f"{size / 50:g}" for size in dimensions)
    child = obj(go["__guid"] + "/" + name, name, pos, scale)
    go["Children"].append(child)
    return add(child, "Sandbox.ModelRenderer", Model="models/dev/box.vmdl",
               MaterialOverride=material, Tint=tint)

def module_depth(kind):
    if kind == "SWDigital":
        return 3.6 + 18.5 / 2  # 32 × 16 square pixels plus the bezel
    return 22 if kind == "SWGraphics" else 14

def housing(key, category):
    if key in {"screen", "text_screen", "lcd", "indicator", "pixel", "digital", "graphics", "scope",
               "consolescreen", "lever", "graphics_tablet", "interactiveprop", "keypad", "numpad",
               "textentry", "keyboard", "dial", "demo"} or key.startswith("demo/"):
        return 0
    return {"button": 136, "dynamic_button": 250, "expression2": 54, "expression": 49,
            "value": 70, "relay": 71}.get(
        key, {"Memory": 38, "Computing": 5, "Gates": 43, "Time": 3, "Inputs": 4}.get(category, 42))

def module(key, kind, name, category, settings=None):
    go = obj(key, "Wire " + name)
    color = PALETTE[category]
    depth = module_depth(kind)
    model = housing(key, category)
    config = dict(settings or {})
    if model:
        config["DefaultHousing"] = model
        if model < 100 and kind != "SWDecoder":
            return go, add(go, kind, **config)
    else:
        case = box(go, "Case", "0,0,1.3", (depth,20,2.6), "0.036,0.047,0.07,1")
        stripe = box(go, "Stripe", f"{1.25-depth/2:g},0,2.7", (0.65,15,0.24), color)
    emissive = "materials/dev/primary_white_emissive.vmat"
    if kind == "SWConsole":
        config["Lens"] = box(go, "Lens", "0.6,0,2.7", (18.5,10.4,0.3), "1,1,1,1", emissive)
        go["Children"][-1]["Rotation"] = "0,0,-0.70710678,0.70710678"
    elif kind in ("SWIndicator", "SWPixel", "SWDigital", "SWScope", "SWDecoder", "SWGraphics"):
        if kind == "SWDigital":
            config.update(Case=case, Stripe=stripe)
            emissive = "swire/outputs/digital_screen.vmat"
        config["Lens"] = box(go, "Lens", "0.6,0,2.7", (depth-3.6,18.5,0.3), "0.1,0.16,0.18,1", emissive)
    else:
        if not model:
            box(go, "Glass", "0.6,0,2.7", (10.4,18.5,0.24), "0.009,0.014,0.022,1")
        text = obj(key + "/label", "Display", "0.6,0,2.92")
        text["Rotation"] = "0,0.70710678,0,0.70710678"
        go["Children"].append(text)
        button = kind in ("SWButton", "SWDynamicButton")
        config["Display"] = add(text, "Sandbox.TextRenderer", enabled=not button, __version=2, Scale=0.028 if kind == "SWLcd" else 0.035,
                                HorizontalAlignment="Center", VerticalAlignment="Center",
                                TextScope=dict(Text="" if button else name, FontName="Inconsolata" if kind == "SWLcd" else "Poppins", FontSize=56,
                                               FontWeight=700, TextColor=color, LineHeight=1))
    ref = add(go, kind, **config)
    return go, ref

def save(key, root, width=20, depth=14):
    add(root, "Sandbox.BoxCollider", Center="0,0,1.45", Scale=f"{depth},{width},2.9")
    add(root, "Sandbox.Rigidbody", Gravity=True, MotionEnabled=True, MassOverride=4)
    root["__variables"] = []
    write(key + ".prefab", dict(RootObject=root, ResourceVersion=2, ShowInMenu=False,
                                DontBreakAsTemplate=False, __references=[], __version=2))

def entry(key, name, category, help_text, path=None):
    write(key + ".sent", dict(Prefab=path or f"swire/{FOLDERS[key]}/{key}.prefab", Title="Wire " + name,
                              Description=help_text, Category="Wire/" + category, __references=[], __version=0))

def demo():
    # Build from the sink backwards so the serialized links reference the right component ids.
    screen, screen_ref = module("demo/screen", "SWScreen", "Screen", "Outputs", {"Caption":"Total"})
    lamp, lamp_ref = module("demo/led", "SWIndicator", "Indicator", "Outputs")
    counter, counter_ref = module("demo/count", "SWCounter", "Counter", "Memory")
    root, clock_ref = module("demo", "SWClock", "Clock", "Time")
    add(counter, "SWCable", Source=clock_ref, Target=counter_ref, Output="Out", InputName="Increment",
        From="-7,1,3", To="0,9,3")
    add(lamp, "SWCable", Source=clock_ref, Target=lamp_ref, Output="Out", InputName="A",
        From="-1,10,3", To="-6,0,3")
    add(screen, "SWCable", Source=counter_ref, Target=screen_ref, Output="Out", InputName="A",
        From="6,0,3", To="-6,0,3")
    # Two rows of modules on a single rigid body.
    root["Name"] = "Wire Counting Board"
    for child in root["Children"]:
        child["Position"] = ",".join(str(float(v) + d) for v,d in zip(child["Position"].split(","), (-7,10,0)))
    for child, pos in [(counter,"-7,-10,0"), (lamp,"7,10,0"), (screen,"7,-10,0")]:
        child["Position"] = pos
        root["Children"].append(child)
    save("demo", root, 40, 28)
    entry("demo", "Counting Board", "Examples", "A clock flashes an indicator and increments a counter. The screen mirrors its output.")

def dial():
    code = """@name Dial
@inputs EGP:wirelink
@persist T
if (first()) {
    EGP:egpClear()
    EGP:egpCircle(1, vec2(256,256), vec2(232,232))
    EGP:egpColor(1, vec(11,28,44))
    EGP:egpCircleOutline(2, vec2(256,256), vec2(218,218))
    EGP:egpColor(2, vec(44,190,195))
    I = 0
    while (I < 12) {
        EGP:egpCircle(I+3, vec2(256+190*cos(I*30),256+190*sin(I*30)), vec2(7,7))
        I++
    }
}
T = (T + 60*tickInterval()) % 360
X = 256 + 170*sin(T)
Y = 256 - 170*cos(T)
EGP:egpLine(15, vec2(256,256), vec2(X,Y))
EGP:egpColor(15, vec(255,169,66))
EGP:egpCircle(16, vec2(X,Y), vec2(14,14))
EGP:egpColor(16, vec(255,169,66))
EGP:egpCircle(17, vec2(256,256), vec2(12,12))
Out = T"""
    root, screen = module("dial", "SWGraphics", "Dial", "Examples")
    chip = add(root, "SWExpression", Code=code)
    add(root, "SWCable", Source=screen, Target=chip, Output="EGP", InputName="EGP", From="-10,8,2.8", To="-10,9,2.8")
    save("dial", root, depth=22)
    entry("dial", "Dial", "Examples", HELP["dial"])

def build_tools():
    """Give each device a normal Sandbox tool sheet with the chip's own defaults."""
    imports = {}
    source = "\n".join(path.read_text() for path in sorted(OUT.glob("*.csx")))
    for name, base, body in re.findall(r"public (?:sealed )?class (SW\w+) : (\w+)[^\n]*\n\{(.*?)\n\}", source, re.S):
        imports[name] = (base, re.findall(
            r"\[Property, ClientEditable([^\]]*)\] public (\w+) (\w+) \{ get; set; \}([^\n]*)", body))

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
        depth = f"{22 if key == 'dial' else module_depth(kind)}f"
        span = "20f"
        if kind == "SWDigital":
            depth = "SWDigital.Footprint( PixelWidth, PixelHeight, Aspect, ScreenScale ).x"
            span = "SWDigital.Footprint( PixelWidth, PixelHeight, Aspect, ScreenScale ).y"
        lines.extend(["", f'[Title( "Wire {name}" ), Group( "Wire / {category}" ), Icon( "memory" )]',
                      f'public sealed class {cls} : SWPlacement', '{',
                      f'\tpublic override string AssetPath => "{prefab}";',
                      f'\tpublic override string Description => {json.dumps(HELP[key], ensure_ascii=False)};',
                      f'\tpublic override float Depth => {depth};',
                      f'\tpublic override float Span => {span};'])
        if kind:
            if housing(key, category):
                lines.append(f'\tpublic override int DefaultHousing => {housing(key, category)};')
            if kind in {"SWButton", "SWDynamicButton"}:
                enum = kind + "Model"
                lines.extend(['\t[Property, Hide]', f'\tpublic {enum} ButtonModel',
                              '\t{', f'\t\tget => ({enum})ModelId;', '\t\tset => Housing = (int)value;', '\t}'])
            for attrs, tp, field, default in settings(kind):
                if tp == "SoundEvent":
                    continue  # Keep the built-in prefab sample until edited on the entity.
                if preset and field in preset:
                    default = f" = {tp}.{preset[field]};"
                lines.append(f'\t[Property{attrs}] public {tp} {field} {{ get; set; }}{default}')
            # A more specialized module (e.g. Advanced Input) has a tool of its own.
            exclusions = [f"obj.GetComponent<{derived}>() != null"
                          for derived, (base, _) in imports.items() if base == kind]
            guard = " || ".join(exclusions) + " ? null : " if exclusions else ""
            lines.extend([f'\tpublic override string Settings() => WriteConfiguration<{kind}>();',
                          f'\tpublic override SWDevice Match( GameObject obj ) => {guard}obj.GetComponent<{kind}>();'])
        lines.append('}')
        if kind in {"SWButton", "SWDynamicButton"}:
            lines.extend(["", f"public enum {kind}Model", "{", *button_options(kind == "SWDynamicButton"), "}"])

    for key, kind, name, category, help_text, *preset in DEVICES:
        if key == "expression2":  # Custom editor and upload controls in e2/tool.csx
            continue
        mode(key, category, name, f"swire/{FOLDERS[key]}/{key}.prefab", kind, *preset)
    for key, (category, name, prefab) in NATIVE.items():
        mode(key, category, name, f"entities/{prefab}.prefab")
    mode("dial", "Examples", "Dial", "swire/examples/dial.prefab")
    for category, lines in groups.items():
        path = OUT / category.lower() / "tools.csx"
        content = "\n".join(lines) + "\n"
        if path.exists() and path.read_text() == content:
            continue
        if CHECK:
            raise SystemExit(f"Out of date {path}")
        path.write_text(content)

def build():
    if not CHECK:
        OUT.mkdir(exist_ok=True, parents=True)
    for key, kind, name, category, help_text, *preset in DEVICES:
        go, _ = module(key, kind, name, category, *preset)
        save(key, go, depth=module_depth(kind))
        entry(key, name, category, help_text)
    for key, (category, name, prefab) in NATIVE.items():
        entry(key, name, category, HELP[key], f"entities/{prefab}.prefab")
    demo()
    dial()
    build_tools()

if __name__ == "__main__":
    build()
