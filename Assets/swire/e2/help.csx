// Editor-only text. Each section uses registry names. A :tags suffix selects
// a particular overload, and * expands to the same typed suffixes as the API.
public sealed class SW2Help
{
	Dictionary<string,string> _notes = new Dictionary<string,string>();

	public void Load()
	{
		string group = "";
		foreach ( var raw in Descriptions.Split('\n') )
		{
			string line = raw.Trim();
			if ( line == "" ) continue;
			int separator = line.IndexOf('|');
			if ( separator < 0 ) { group = line+"."; continue; }
			string note = line.Substring(separator+1);
			foreach ( var key in line.Substring(0,separator).Split(' ') )
			{
				if ( !key.Contains("*") ) _notes.Add(group+key.ToLower(),note);
				else foreach ( var suffix in "Number string Vector Vector2 Vector4 Angles Quaternion Complex Matrix Entity Ranger Wirelink Array Table".Split(' ') )
					_notes.Add(group+key.Replace("*",suffix).ToLower(),note.Replace("*",suffix));
			}
		}
	}

	public string Describe( SW2Signature sig )
	{
		string key = sig.Group+"."+sig.Name.ToLower();
		string exact = key+":"+sig.Args;
		if ( _notes.ContainsKey(exact) ) return _notes[exact];
		return _notes.ContainsKey(key) ? _notes[key] : "";
	}

	const string Descriptions = """
	Core
	first|Returns 1 throughout the first running step after initialization.
	tick|Counts running steps since the program started.
	tickClk|Returns 1 inside OnTick.
	tickInterval tickRealInterval|Returns the current step duration in seconds.
	curtime|Returns game time in seconds.
	realtime systime|Returns real time in seconds, independent of game time scaling.
	time|Returns Unix time in seconds. Large timestamps lose precision.
	date|Returns local calendar fields for now or a Unix timestamp.
	dateUTC|Returns UTC calendar fields for now or a Unix timestamp.
	print hint|Appends the value to the chip console in the inspector.
	setOverlayText|Sets the chip overlay to the first 80 characters of the displayed value.
	setName|Sets the chip title, up to 40 characters.
	getName|Returns this chip's title.
	inputClk|Checks for OnInput, optionally for a specific port name.
	inputClkName|Returns the port name during OnInput, otherwise an empty string.
	changed|Checks whether the named input changed this step.
	rising|Checks if the named input rose above 0.5 this step.
	falling|Checks if the named input fell to 0.5 or below this step.
	delta|Returns the named input’s current value minus its previous value.
	connected|Checks whether the named input has a wire.
	chipUsed|Returns the last player to use the chip.
	useClk|Returns 1 inside OnUse.
	keyClk keyClkPressed|Returns 1 inside OnKey.
	keyClkPressedBind|Returns the action name during OnKey.
	playerConnectClk|Returns 1 inside OnPlayerConnect.
	playerDisconnectClk|Returns 1 inside OnPlayerDisconnect.
	lastConnectedPlayer|Returns the last player reported as connected.
	lastDisconnectedPlayer|Returns the last player reported as disconnected. Their entity may be invalid.
	ops opcounter|Returns operations spent so far this step.
	maxquota hardQuota|Returns the operation limit per step.
	softQuota|Returns the host’s soft threshold in weighted ops. The default is 80 percent of the step budget.
	minquota|Returns the remaining operation budget for this step.
	perf|Checks whether usage is below the given percentage of the budget. Uses the host’s soft threshold by default (80 percent).
	isStrict|Returns 1. This language always checks types.
	last removing|Checks whether the chip is stopping.
	assert|Faults the chip if the condition is zero. An optional message explains the fault.
	assertSoft|Prints a message on a false condition and keeps running.
	error|Faults the program with the given message.
	exit|Ends the current handler and skips later events this step.
	reset|Ends the handler and requests a fresh start.

	Time
	runOnTick|Enables OnTick for nonzero values. Pass 0 to stop ticking.
	interval|Runs OnInterval repeatedly at the given delay in milliseconds. Use 0 to stop.
	timer:sn|Starts a named one-shot timer in milliseconds. Handle it in OnTimer.
	timer:snn timerAdjust|Starts or replaces a timer by name, delay in milliseconds and repetition count. Zero repeats forever.
	timerSetDelay|Changes the named timer's delay in milliseconds and resets its countdown.
	timerSetReps|Sets the total and remaining repetitions. Zero repeats forever.
	timerPause|Pauses a timer and preserves its remaining time.
	timerResume|Continues a paused countdown.
	timerToggle|Switches the timer between running and paused.
	timerRestart|Restarts the countdown with the original repetition count.
	stoptimer timerRemove timerStop|Removes the named timer.
	stopAllTimers|Removes all named timers.
	timerExists|Checks whether a named timer exists, even if paused.
	timerGetDelay|Returns the timer's configured delay in milliseconds.
	timerTimeLeft|Returns milliseconds until the timer next fires.
	timerGetReps|Returns the configured repetition count.
	timerRepsLeft|Returns the remaining repetition count.
	getTimers|Lists names of all current timers, including paused ones.
	clk|Checks for OnTimer, optionally for a specific timer name.
	clkName|Returns the timer name during OnTimer.

	Math
	pi|Returns the ratio of a circle's circumference to its diameter.
	e|Returns Euler's number, the base of natural logarithms.
	abs|Returns the magnitude of a number.
	ceil ceiling|Rounds up, optionally to a given number of decimal places.
	floor|Rounds down, optionally to a given number of decimal places.
	round|Rounds to the nearest value, with ties away from zero. The optional second argument sets decimal places.
	int trunc|Truncates a number toward zero.
	frac|Returns the signed fractional part of a number.
	sign|Returns -1, 0 or 1 for a negative, zero or positive input.
	min|Returns the smallest argument.
	max|Returns the largest argument.
	clamp|Limits the first number to the range between the other two.
	inrange|Checks whether the value lies between the lower and upper bounds, inclusive.
	mix lerp|Interpolates from the second number to the third using the first as the fraction.
	math.Lerp|Interpolates from the first number to the second using the third as the fraction.
	remap|Maps a value from the first pair of bounds to the second pair.
	mod|Returns the remainder after division.
	wrap|Wraps a value around zero with the given period.
	pow|Raises the first number to the power of the second.
	root|Returns the specified root of the first number.
	sqrt|Returns the square root.
	cbrt|Returns the real cube root, including for negative numbers.
	exp|Raises Euler's number to the given power.
	log ln|Returns the natural logarithm or the logarithm in the supplied base.
	log2|Returns the base-2 logarithm.
	log10|Returns the base-10 logarithm.
	factorial|Multiplies the integers from 1 to the input. Returns 0 outside 0 through 34.
	isFinite finite|Checks whether the number is finite.
	isinf isnan|Checks for any nonfinite value. Chip numbers are normally sanitized.
	random|Returns a random number from 0 to 1, from 0 to one bound or between two bounds.
	randint|Returns a random integer between inclusive bounds. One bound starts the range at 0.
	toRad|Converts degrees to radians.
	toDeg|Converts radians to degrees.
	sin|Returns the sine of an angle in degrees.
	cos|Returns the cosine of an angle in degrees.
	tan|Returns the tangent of an angle in degrees.
	cot|Returns the cotangent of an angle in degrees.
	sec|Returns the secant of an angle in degrees.
	csc|Returns the cosecant of an angle in degrees.
	asin|Returns the inverse sine in degrees.
	acos|Returns the inverse cosine in degrees.
	atan:n|Returns the inverse tangent in degrees.
	atan:nn atan2|Returns the signed angle in degrees from the Y and X components, in that order.
	sinh|Returns the hyperbolic sine after converting degrees to radians.
	cosh|Returns the hyperbolic cosine after converting degrees to radians.
	tanh|Returns the hyperbolic tangent after converting degrees to radians.
	coth|Returns the hyperbolic cotangent after converting degrees to radians.
	sech|Returns the hyperbolic secant after converting degrees to radians.
	csch|Returns the hyperbolic cosecant after converting degrees to radians.
	sinr math.Sin|Returns the sine of an angle in radians.
	cosr math.Cos|Returns the cosine of an angle in radians.
	tanr math.Tan|Returns the tangent of an angle in radians.
	cotr|Returns the cotangent of an angle in radians.
	secr|Returns the secant of an angle in radians.
	cscr|Returns the cosecant of an angle in radians.
	asinr math.Asin|Returns the inverse sine in radians.
	acosr math.Acos|Returns the inverse cosine in radians.
	atanr:n math.Atan|Returns the inverse tangent in radians.
	atanr:nn atan2r math.Atan2|Returns the signed angle in radians from the Y and X components, in that order.
	sinhr math.Sinh|Returns the hyperbolic sine of the input.
	coshr math.Cosh|Returns the hyperbolic cosine of the input.
	tanhr math.Tanh|Returns the hyperbolic tangent of the input.
	cothr|Returns the hyperbolic cotangent of the input.
	sechr|Returns the hyperbolic secant of the input.
	cschr|Returns the hyperbolic cosecant of the input.

	Bits
	bOr|Combines bits set in either integer.
	bAnd|Keeps bits set in both integers.
	bXor|Keeps bits set in exactly one integer.
	bNot|Inverts all 32 bits.
	bShl|Shifts bits left by the given count.
	bShr|Shifts bits right, filling high bits with zeros.
	bShar|Shifts bits right, preserving the sign.
	bRol|Rotates bits left in a 32-bit word.
	bRor|Rotates bits right in a 32-bit word.
	bSwap|Reverses the four bytes of an integer.
	bToBit|Converts the value to a signed 32-bit integer.
	bToHex|Formats the low bits as lowercase hexadecimal, optionally choosing 1 to 8 digits.

	Buffers
	length|Returns the allocated number of cells in this fixed buffer.
	randomize|Fills an integer buffer with random values between inclusive bounds from 0 to 16777215.

	Vector
	vec Vector3|Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero.
	vec2 Vector2|Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero.
	vec4 Vector4|Builds a four-component vector from X, Y, Z and W, from a vector and W, or all zeros.
	ang Angles|Builds pitch, yaw and roll in degrees. One number fills all components. No arguments gives zero.
	x pitch|Returns the X component or pitch.
	y yaw|Returns the Y component or yaw.
	z roll|Returns the Z component or roll.
	w|Returns the fourth component.
	setX setPitch|Returns a copy with X or pitch replaced.
	setY setYaw|Returns a copy with Y or yaw replaced.
	setZ setRoll|Returns a copy with Z or roll replaced.
	setW|Returns a copy with the fourth component replaced.
	length abs|Returns the Euclidean magnitude.
	length2|Returns the squared magnitude without taking a square root.
	normal normalized|Scales to unit length. A zero value stays zero.
	dot|Returns the scalar dot product.
	cross:vv|Returns the vector perpendicular to both inputs using the cross product.
	cross:22|Returns the signed 2D cross product, X1 times Y2 minus Y1 times X2.
	distance|Returns the distance between two values.
	distance2|Returns the squared distance between two values.
	positive|Returns the absolute value of each component.
	ceil|Rounds each component up, optionally to a given decimal precision.
	floor|Rounds each component down, optionally to a given decimal precision.
	round|Rounds each component to the nearest value, optionally to a given decimal precision.
	shiftL|Cycles XYZ components to YZX.
	shiftR|Cycles XYZ components to ZXY.
	min minVec|Takes the smaller value on each axis.
	max maxVec|Takes the larger value on each axis.
	mod|Returns the remainder of each component divided by the scalar or matching component.
	clamp|Limits each component to the given bounds.
	inrange|Checks that every component lies within its inclusive bounds.
	lerp mix|Interpolates between the two values. The scalar argument is the fraction.
	toRad|Converts each component from degrees to radians.
	toDeg|Converts each component from radians to degrees.
	angnorm|Wraps each angle around zero with a period of 360 degrees.
	rotate|Rotates the vector by the given angles. A single number specifies yaw in degrees.
	rotateAroundAxis|Rotates a vector or orientation around an axis by the given degrees.
	toAngle|Builds an orientation looking along the vector, with an optional up direction.
	forward|Returns the forward direction of this orientation.
	right|Returns the right direction of this orientation.
	up|Returns the up direction of this orientation.
	bearing|Returns the horizontal angle to the target in degrees relative to a position and orientation.
	elevation|Returns the vertical angle to the target in degrees relative to a position and orientation.
	heading|Returns the local angles toward the target from a position and orientation.
	randvec randvec2 randvec4|Picks each component independently between the bounds. Defaults to -1 through 1.
	rgb2digi|Packs red, green and blue into decimal groups of three digits.
	rgb2hsv|Converts RGB channels from 0 to 255 into hue in degrees, saturation and value.
	rgb2hsl|Converts RGB channels from 0 to 255 into hue in degrees, saturation and lightness.
	hsv2rgb|Converts hue in degrees, saturation and value into RGB channels from 0 to 255.
	hsl2rgb|Converts hue in degrees, saturation and lightness into RGB channels from 0 to 255.

	Algebra
	comp Complex|Builds a complex number from real and imaginary parts. Missing parts default to zero.
	i: i:n|Returns the imaginary unit, optionally multiplied by a number.
	i:q|Returns the quaternion's i component.
	j|Returns the quaternion's j component.
	k|Returns the quaternion's k component.
	qi|Returns the quaternion i basis, optionally scaled.
	qj|Returns the quaternion j basis, optionally scaled.
	qk|Returns the quaternion k basis, optionally scaled.
	real|Returns the real component.
	imag|Returns the imaginary component.
	arg|Returns the complex phase in radians.
	conj|Returns the conjugate by negating the imaginary components.
	inv|Divides the quaternion conjugate by the squared magnitude.
	exp|Returns the exponential of a complex number or quaternion.
	log|Returns the natural logarithm of a complex number or quaternion.
	log2|Returns the complex base-2 logarithm.
	log10|Returns the complex base-10 logarithm.
	csqrt sqrt|Returns the principal complex square root.
	sin|Returns the complex sine in radians.
	cos|Returns the complex cosine in radians.
	tan|Returns the complex tangent in radians.
	cot|Returns the complex cotangent in radians.
	sec|Returns the complex secant in radians.
	csc|Returns the complex cosecant in radians.
	asin|Returns the complex inverse sine in radians.
	acos|Returns the complex inverse cosine in radians.
	atan|Returns the complex inverse tangent in radians.
	sinh|Returns the complex hyperbolic sine.
	cosh|Returns the complex hyperbolic cosine.
	tanh|Returns the complex hyperbolic tangent.
	coth|Returns the complex hyperbolic cotangent.
	sech|Returns the complex hyperbolic secant.
	csch|Returns the complex hyperbolic cosecant.
	quat Quaternion|Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up.
	qRotation|Creates an axis-angle rotation in degrees. Without a separate angle, vector length gives the angle.
	rotationAxis|Returns the normalized rotation axis.
	rotationAngle|Returns the rotation angle in degrees.
	rotationVector|Returns the rotation axis scaled by the angle in degrees.
	nlerp|Interpolates linearly between orientations using the final fraction.
	slerp|Interpolates along a spherical arc between orientations using the final fraction.
	forward|Returns the rotated forward direction.
	right|Returns the rotated right direction.
	up|Returns the rotated up direction.
	toAngle|Converts the quaternion to pitch, yaw and roll.
	vec|Returns the imaginary components of a quaternion as XYZ.
	identity matrix:|Returns the 3 by 3 identity matrix.
	matrix:vvv|Builds a matrix with the three supplied column vectors.
	matrix:nnnnnnnnn|Builds a matrix from nine entries in row order.
	matrix:a matrix:q|Builds a rotation matrix from an orientation.
	trace|Adds the three diagonal entries.
	det|Returns the determinant of the matrix.
	transpose|Exchanges the matrix rows and columns.
	adj|Returns the adjugate matrix.
	inverseA|Returns the matrix inverse, or a zero matrix if singular.
	outerProduct|Builds a matrix by multiplying each component of the first vector by the second vector.
	element|Reads an entry by row and column, numbered from 1.
	row|Returns the selected row as a vector. Rows start at 1.
	column|Returns the selected column as a vector. Columns start at 1.
	diagonal|Returns the main diagonal as a vector.
	setRow|Returns a copy with the specified row replaced. Rows start at 1.
	setColumn|Returns a copy with the specified column replaced. Columns start at 1.
	setDiagonal|Returns a copy with the main diagonal replaced.
	setElement|Returns a copy with a new value at the given one-based row and column.
	swapRows|Returns a copy with two rows exchanged.
	swapColumns|Returns a copy with two columns exchanged.

	Text
	length|Counts UTF-16 code units in the string.
	unicodeLength|Counts Unicode code points, counting surrogate pairs once.
	upper toUpper|Converts the string to uppercase.
	lower toLower|Converts the string to lowercase.
	trim|Strips whitespace from both ends.
	trimLeft|Strips leading whitespace.
	trimRight|Strips trailing whitespace.
	reverse|Reverses the order of UTF-16 code units.
	left|Takes the given number of characters from the beginning.
	right|Takes the given number of characters from the end.
	sub|Extracts from a one-based start through an optional inclusive end. Negative positions count from the end.
	substring|Extracts from a zero-based start for an optional length.
	repeat|Repeats a string the given number of times.
	find|Returns the first one-based match or 0 if absent. An optional start position skips earlier matches.
	indexOf|Returns the first zero-based match or -1 if absent. An optional start position skips earlier matches.
	contains|Checks whether the first string contains the second.
	startsWith|Checks whether the text begins with the given prefix.
	endsWith|Checks whether the text ends with the given suffix.
	replace|Replaces occurrences of the second string with the third.
	explode split|Splits the text at the given separator and returns an array of strings.
	index toUnicodeByte|Reads a Unicode code point at a one-based UTF-16 position, defaulting to the first.
	toByte|Reads the UTF-16 code unit at a one-based position, defaulting to the first.
	toChar|Builds a character from a number clamped to 0 through 55295.
	toUnicodeChar|Builds a string from a Unicode code point. Invalid codes yield empty text.
	toNumber|Parses a number or an integer in the given base from 2 to 36. Returns 0 on failure.
	toString|Formats a value for display.
	toString:nn|Formats an integer in a base from 2 to 36.
	type|Returns the chip language type name of the value.
	jsonEncode|Serializes a flat array or table as JSON text.
	jsonDecode jsonDecodeTable|Parses a flat JSON object into a table. Check jsonError() for failures.
	jsonDecodeArray|Parses a flat JSON array. Check jsonError() for failures.
	jsonError|Returns the last JSON error or empty text on success.
	toUnit|Converts a value from engine units to the named unit, such as m, mph or rad.
	fromUnit|Converts a value from the named unit to engine units.
	convertUnit|Converts a value from the first unit to the second. Unknown units return -1.

	Collections
	array|Creates a zero-based array containing the supplied values in order.
	table|Creates an empty table with string keys.
	count ncount length|Counts stored entries.
	get*|Reads a value of type * at an array index or table key. A missing or mismatched value gives the type default.
	set* set|Stores a value at an array index or table key. Arrays grow only at the next index.
	push* push add|Appends a value to the array.
	unshift* unshift|Inserts a value at the start of the array.
	insert* insert|Inserts a value at a zero-based index and moves later values up one slot.
	pop* pop|Removes the last entry and returns it if its type matches, otherwise the type default.
	shift* shift|Removes the first entry and returns it if its type matches, otherwise the type default.
	indexOf|Returns the first matching zero-based index, or -1 if absent.
	exists|Checks whether an index or key is present.
	unset remove|Deletes an entry and returns 1 if it existed. Later array entries shift down.
	clear|Removes every entry in place.
	clone copy|Returns a separate copy of the collection.
	concat|Joins displayed values with an optional separator and optional zero-based first and last positions.
	sum|Adds the numeric components of all entries.
	average|Returns the mean of the numeric components, or 0 when empty.
	min|Returns the smallest numeric component, or 0 when empty.
	max|Returns the largest numeric component, or 0 when empty.
	minIndex|Returns the zero-based position of the smallest value, or -1 when empty.
	maxIndex|Returns the zero-based position of the largest value, or -1 when empty.
	keys|Lists table keys in storage order.
	values toArray|Copies table values into an array in storage order.
	toTable|Copies entries into a table, retaining their keys.
	typeids|Maps each key to its value's type tag.
	typeidsArray|Lists value type tags in storage order.
	flip invert|Uses displayed values as keys and original keys as string values.
	difference|Copies entries whose keys are absent from the second table.
	intersect|Copies entries whose keys are present in both tables.
	merge:rr|Returns the two arrays joined in order.
	merge:tt|Combines the tables, taking the second value for shared keys.
	clipToTypeid|Keeps entries matching the supplied type tag in a new table.
	clipFromTypeid|Copies entries other than those matching the supplied type tag.

	Storage
	fileLoad|Queues a chip-local file read. Check the return value for acceptance and read the result in OnFile.
	fileWrite|Queues text to create or overwrite a chip-local file. Returns 1 if queued.
	fileAppend|Queues text to append to a chip-local file. Returns 1 if queued.
	fileList|Queues a listing of names starting with the prefix. Use empty text for all files.
	fileCanLoad fileCanWrite fileCanList|Checks whether the chip can queue a file request now.
	fileLoading fileLoadQueued|Checks whether a file read is pending.
	fileLoadingList fileListQueued|Checks whether a listing is pending.
	fileWriteQueued|Checks whether a write or append is pending.
	fileClk|Checks for OnFile, optionally matching the name.
	fileListClk|Checks for OnFileList, optionally matching the prefix.
	fileName|Returns the last requested file name or prefix.
	fileStatus|Returns 0 while pending, 1 on success, -1 if missing or -2 if full.
	fileMaxSize|Returns the maximum characters per chip file.
	fileRead|Returns text from the last completed load.
	fileReadList|Returns an array of names from the last listing.
	fileListTable|Returns a table of names from the last listing.
	runOnFile|Enables OnFile and OnFileList notifications for nonzero values. Use 0 to suppress them.

	Wire
	wirelink:|Returns a link to this chip.
	wirelink:e createWirelink|Gets a Wirelink to the entity's Wire device.
	nowirelink|Returns an invalid Wirelink.
	entity|Returns the linked device's entity.
	isValid|Checks whether the linked device is active in this scene.
	isHiSpeed|Checks whether the linked device supports memory cells.
	getWireInputs inputs|Lists input port names on a device.
	getWireOutputs outputs|Lists output port names on a device.
	ioInputEntity|Returns the entity driving this chip's named input.
	ioOutputEntities|Lists entities wired to this chip's named output.
	ioGetInput|Reads the current value of this chip's named numeric input.
	ioSetOutput|Sets this chip's named numeric output and reports success.
	inputType|Returns the named input's wire type, or empty text if missing.
	outputType|Returns the named output's wire type, or empty text if missing.
	hasInput|Checks whether a named input exists.
	hasOutput|Checks whether a named output exists.
	readOutput|Reads a linked output by name as a number.
	writeInput|Drives an unwired numeric input by name and reports success.
	readCell|Reads a numeric cell at the given memory address.
	writeCell|Writes a value at the given memory address and returns 1 on success.
	readArray|Reads up to 128 consecutive cells from a starting address for the requested count.
	writeArray|Writes consecutive values from a starting address. Returns the number of cells written.
	writePixels|Submits one complete row-major packed RGB frame to a Digital Screen in mode 2. Returns 1 if accepted.
	readString|Reads up to 256 character cells from an address, stopping at zero or an unsupported code.
	writeString writeUnicodeString|Writes up to 256 UTF-16 units from an address, then a zero terminator where possible. Returns the character count.
	createWire|Connects a destination entity and input name to a source entity and output name. Returns 1 on success.
	deleteWire|Disconnects the named input of an entity and reports success.

	Signal
	signalSend|Sends a named number to other chips in this signal group with the same owner.
	signalSendDirect:se|Sends a named signal with value zero to the target chip.
	signalSendDirect:esn|Sends the target chip a named number. Both chips must share an owner.
	signalClk|Checks for OnSignal, optionally matching the signal name.
	signalName|Returns the current numeric signal name during OnSignal.
	signalSender|Returns the entity that sent the signal.
	signalSetGroup|Selects the group used to send and receive numeric broadcasts.
	signalGroup signalGetGroup|Returns the current numeric signal group.
	gSetGroup|Selects the default group for shared variables.
	gGetGroup|Returns the default shared-variable group.
	gResetGroup|Resets the shared-variable group name to empty text.
	gSet*|Stores a value of type * under a shared key. An optional leading group overrides the default.
	gGet*|Reads a value of type * from a shared key. An optional leading group overrides the default.
	gDelete|Removes a shared key from the default or specified group.
	gDeleteAll gRemoveAll|Deletes all variables in the default or specified group.

	DataSignal
	dsJoinGroup|Subscribes this chip to a typed message group.
	dsLeaveGroup|Unsubscribes from the named message group.
	dsClearGroups|Removes all typed message subscriptions.
	dsGetGroups|Returns the names of all subscribed groups.
	dsSend|Sends a named value to a group of same-owner chips and returns the number reached.
	dsSendDirect|Sends a named value to a chip or array of chips and returns the number reached.
	dsClk|Checks for a received data message, optionally matching its name.
	dsClkName|Returns the current data message name.
	dsGetGroup|Returns the group that received the data message.
	dsGetSender|Returns the entity that sent the data message.
	dsGetType|Returns the payload's chip language type name.
	dsGet*|Reads the current * payload or the type default if it does not match.
	sendRemoteEvent|Queues a table for OnRemote on the target chip and reports success.
	broadcastRemoteEvent|Queues a table for OnRemote on other same-owner chips and returns the number reached.

	Entity
	entity:|Returns this chip's entity.
	entity:n|Returns a rigid body entity by one-based scene order.
	player: owner:|Returns the player who owns the chip.
	player:n|Returns a player by one-based scene order.
	owner:e|Returns the player who owns the entity.
	noentity|Returns an invalid entity.
	isValid|Returns 1 for an existing non-world entity. Use isWorld() to identify the map.
	id|Returns the entity's unique identifier as text.
	name getName|Returns the player's display name or the object's name.
	getClass typeName|Returns the Sandbox class used by entity searches.
	model|Returns the model name of a renderer on the entity.
	getModelScale|Returns world scale along the X axis.
	parent|Returns the parent entity.
	children|Lists direct child entities.
	getConnectedEntities|Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges.
	bones|Lists up to 128 bone objects from the skinned model.
	boneCount|Returns the skinned model's bone count.
	bone|Returns the bone object at a zero-based index.
	getBoneName|Returns the bone name at a zero-based index.
	isPlayer|Checks whether the entity is a player.
	isNPC|Checks whether the entity has an NPC controller.
	isRagdoll|Checks whether the entity has model physics.
	isWorld|Checks whether Sandbox treats the entity as world geometry.
	isUnderWater|Checks for water at the entity's position.
	isValidPhysics|Checks whether the entity has a valid physics body.
	canTool canPhysgun|Checks the chip's permission to modify this entity.
	isAlive|Checks for positive health.
	health|Returns current player or prop health.
	maxHealth|Returns maximum player or prop health.
	steamID steamID64|Returns the player's Steam ID as text.
	ping|Returns the player's connection latency.
	frags|Returns the player's kill count.
	deaths|Returns the player's death count.
	isCrouch|Checks whether the player is ducking.
	inNoclip|Checks whether the player is moving in noclip mode.
	isOnGround|Checks whether the player controller is grounded.
	isVehicle|Checks for a vehicle seat or four-wheel vehicle.
	inVehicle|Checks whether the player occupies a seat.
	driver|Returns the player occupying the seat.
	vehicle|Returns the associated vehicle seat.
	isWeapon|Checks whether the object is a combat weapon.
	weapon|Returns the active weapon or looks up a weapon by name in the inventory.
	weapons|Lists the player's weapon entities.
	hasWeapon|Checks for a named weapon in the inventory.
	clip1|Returns the primary clip count.
	clip2|Returns the secondary clip count.
	clip1Size|Returns the primary clip capacity.
	ammoCount|Returns the weapon's primary ammunition count.
	pos|Returns the entity's world position.
	angles|Returns the world orientation as pitch, yaw and roll.
	quat|Returns the entity's world rotation as a quaternion.
	matrix|Returns the entity's world rotation as a matrix.
	forward|Returns the entity's forward direction in world space.
	right|Returns the entity's right direction in world space.
	up|Returns the entity's up direction in world space.
	eye shootPos|Returns the world position used to start the eye trace.
	eyeAngles eyeAnglesVehicle|Returns the orientation used to aim the eye trace.
	aimEntity|Returns the object under the aim trace.
	aimPos|Returns the end position of the aim trace.
	aimNormal|Returns the surface normal at the aim hit.
	distance|Returns the distance between two entity positions.
	distance2|Returns the squared distance between two entity positions.
	heading|Returns local angles from the entity toward a world position.
	bearing|Returns the horizontal angle to a world position in degrees.
	elevation|Returns the vertical angle to a world position in degrees.
	toWorld|Transforms a local point or orientation into world space.
	toLocal|Transforms a world point or orientation into local space.
	toWorldAxis|Rotates a local direction into world space without translating it.
	toLocalAxis|Rotates a world direction into local space without translating it.
	vel|Returns world linear velocity.
	velL|Returns linear velocity relative to the entity's axes.
	velAtPoint|Returns the body's velocity at a world point, including rotation.
	angVel angVelVector|Returns angular velocity in degrees per second.
	velGroundSpeed|Returns horizontal speed, ignoring vertical motion.
	getForwardSpeed|Returns velocity along the forward axis.
	getSideSpeed|Returns velocity along the side axis.
	getUpSpeed|Returns velocity along the up axis.
	isFrozen|Checks whether body motion is disabled.
	isAsleep|Checks whether the body is sleeping.
	isGravityEnabled|Checks whether gravity acts on the body.
	mass|Returns the body's mass.
	massCenter|Returns the center of mass in world space.
	massCenterL|Returns the center of mass in body space.
	inertia|Returns the body's inertia tensor components.
	getColor|Returns the renderer's RGB tint from 0 to 255.
	getColor4|Returns the renderer's RGBA tint from 0 to 255.
	getAlpha|Returns the renderer's opacity from 0 to 255.
	boxCenter|Returns the world bounding box center relative to the entity position.
	boxMin|Returns the minimum bounding corner relative to the entity position.
	boxMax|Returns the maximum bounding corner relative to the entity position.
	boxSize aabbWorldSize|Returns the dimensions of the world-aligned bounding box.
	aabbWorldMin|Returns the minimum corner of the world-aligned box.
	aabbWorldMax|Returns the maximum corner of the world-aligned box.
	height|Returns the height of the bounding box.
	radius|Returns half the length of the bounding box diagonal.
	volume|Returns the volume of the bounding box.
	surfaceArea|Returns the surface area of the bounding box.
	nearestPoint|Clamps the supplied world point to the entity's bounding box.

	Player
	spawnClk|Returns 1 during OnSpawn.
	deathClk|Returns 1 during OnDeath.
	lastSpawnedPlayer|Returns the player in the most recent spawn event.
	lastSpawnTime|Returns the game time of the last spawn in seconds.
	lastDeathVictim|Returns the player who most recently died.
	lastDeathAttacker|Returns the instigator of the most recent player death.
	lastDeathInflictor|Returns the weapon involved in the most recent player death.
	lastDeathTime|Returns the game time of the last player death in seconds.

	Server
	hostname|Returns the server name.
	map|Returns the current map name.
	gamemode|Returns the Sandbox game identifier.
	maxPlayers|Returns the server's connection limit.
	numPlayers|Counts current player connections.
	players|Lists player entities in the scene.
	isSinglePlayer|Checks whether networking is inactive.
	isDedicated|Checks whether this is a dedicated server.
	gravity|Returns the magnitude of the scene's gravity.
	keyPressed|Checks a named action held by the chip creator.
	keyForward|Checks whether the creator holds forward.
	keyBack|Checks whether the creator holds backward.
	keyLeft|Checks whether the creator holds left.
	keyRight|Checks whether the creator holds right.
	keyUse|Checks whether the creator holds use.
	keyJump|Checks whether the creator holds jump.
	keyDuck|Checks whether the creator holds crouch.
	keySprint|Checks whether the creator holds run.
	keyWalk|Checks whether the creator holds walk.
	keyAttack1|Checks whether the creator holds primary attack.
	keyAttack2|Checks whether the creator holds secondary attack.
	keyReload|Checks whether the creator holds reload.

	NPC
	npcGoWalk|Requests that an eligible NPC walk to a world position.
	npcGoRun|Requests that an eligible NPC run to a world position.
	npcFace|Requests that an eligible NPC look at a world position.
	npcStop|Stops the NPC movement request.

	Physics
	applyForce|Applies a world force to the body, defaulting to the chip.
	applyTorque applyAngForce|Applies torque to the body, defaulting to the chip.
	applyOffsetForce|Applies a force at the given world position. Omit the entity to target the chip.
	setMass|Overrides body mass from 0.1 to 10000. Omit the entity to target the chip.
	propFreeze|Disables body motion for nonzero values. Use 0 to unfreeze.
	propSleep|Puts the body to sleep for nonzero values. Use 0 to wake it.
	propGravity|Enables gravity for nonzero values.
	propDraw|Shows the model for nonzero values. Use 0 to hide it.
	propDrag setDrag|Sets linear damping between 0 and 100.
	setVelocity propSetVelocity setVelocityInstant propSetVelocityInstant|Sets linear velocity, capped at 2000 units per second.
	setAngVelocity propSetAngVelocity setAngVelocityInstant propSetAngVelocityInstant|Sets angular velocity in degrees per second, capped at 1800.
	setPos|Moves the body to a nearby world position.
	setLocalPos|Moves the body relative to its parent.
	setAng|Sets the world rotation of the body.
	setLocalAng|Sets the body rotation relative to its parent.
	setColor|Sets model RGB tint and optional alpha from 0 to 255. Omit the entity to tint the chip.
	setAlpha|Sets model opacity from 0 to 255.
	weld|Creates a fixed joint between two eligible bodies.
	axis|Creates a hinge joint between two eligible bodies.
	ballsocket|Creates a ball joint between two eligible bodies.
	rope|Connects two eligible bodies with a distance joint.
	hasConstraints|Counts direct constraints, optionally by type such as Weld or Axis.
	isConstrained|Returns 1 if the entity has any direct constraints.
	isWeldedTo|Returns the first welded neighbour or the one at a given index, starting at 1. Use isWorld() on the result to check for a map weld.
	getConstraints|Lists the group joined by physical constraints, excluding this entity and the world.
	isConstrainedTo|Returns a directly connected entity. Filter by constraint type or choose an index starting at 1.
	isConstrainedTo:ee|Returns 1 if a joint connects these two entities directly.
	constraintBreak|Removes the chip-managed joint between the two entities.

	Spawn
	propSpawn|Creates a cube or sphere at a position and orientation. A nonzero last argument freezes it.
	propCanCreate|Checks the spawn cooldown and the limit of eight props.
	propDelete|Removes a prop created by this chip and reports success.
	propDeleteAll|Removes all props created by this chip.
	holoCreate|Creates or retrieves a hologram by one-based slot. Optional values set position, scale, angles, color and model.
	holoEntity|Returns the hologram entity for a slot.
	holoAmount|Counts this chip's active holograms.
	holoMaxAmount|Returns the chip's hologram slot limit.
	holoRemainingSpawns|Counts free hologram slots.
	holoCanCreate|Checks for a free slot and an expired spawn cooldown.
	holoDelete|Removes the hologram in a given slot.
	holoDeleteAll|Removes all holograms created by this chip.
	holoReset|Restores a hologram's transform and appearance defaults.
	holoModelList|Lists available hologram models.
	holoModel|Reads the hologram model or selects a cube or sphere.
	holoPos|Reads or sets the hologram's world position.
	holoLocalPos|Reads or sets the hologram's position relative to its parent.
	holoAng|Reads or sets the hologram's world rotation.
	holoLocalAng|Reads or sets the hologram's rotation relative to its parent.
	holoScale|Reads or sets the hologram's per-axis scale factors.
	holoScaleUnits|Reads or sets hologram dimensions in world units.
	holoColor|Reads RGB tint or sets RGB and optional opacity from 0 to 255.
	holoAlpha|Sets hologram opacity from 0 to 255.
	holoVisible|Shows the hologram for nonzero values or hides it for 0.
	holoParent|Attaches the hologram to another hologram slot or entity.
	holoUnparent|Detaches the hologram from its parent.

	Sound
	soundPlay|Plays an allowed sound in slot 0 to 3 for the given seconds. A nonpositive duration uses five seconds.
	soundPlaying|Checks whether the sound slot still has time remaining.
	soundStop|Stops the sound in a slot.
	soundPurge|Stops all four sound slots.
	soundPitch|Changes the pitch of a playing slot.
	soundVolume|Changes the volume of a playing slot.

	Trace
	ranger|Traces the given distance along the chip's up axis.
	rangerHull|Sweeps a box of the supplied size along the chip's up axis.
	rangerAngle|Traces a distance along the chip's up axis after applying pitch and yaw.
	rangerAngleHull|Sweeps a box along the angled trace. The last vector sets the size.
	rangerOffset|Traces from start to end, or takes a distance, start point and direction.
	rangerOffsetHull|Sweeps from start to end or by distance, start and direction. The final vector sets box size.
	eyeTrace|Traces along the entity's view direction.
	noranger|Returns an empty trace result.
	rangerFilter|Ignores this entity and its children on the next trace.
	rangerIgnoreWorld|Skips static geometry when enabled.
	rangerHitEntities|Includes dynamic and keyframed objects when enabled.
	rangerPersist|Keeps trace settings between traces when enabled.
	rangerReset|Restores default trace filters and disables persistence.
	hit|Checks whether the trace hit anything.
	hitWorld|Checks whether the trace hit world geometry.
	hitSky|Checks whether the trace hit a sky surface.
	startSolid|Checks whether the trace began inside a solid.
	distance|Returns distance traveled along the trace.
	fraction|Returns the fraction of the full trace traveled.
	pos position hitPos|Returns the trace end position in world space.
	hitNormal|Returns the surface normal at the hit.
	entity hitEntity|Returns the entity hit by the trace.

	Find
	findInSphere|Searches around a center within the given radius and returns the result count.
	findInBox|Searches between two opposite corners and returns the result count.
	findInCone|Searches by origin, direction, distance and half-angle in degrees. Returns the result count.
	findByName|Searches by object name and returns the count.
	findByClass|Searches by Sandbox class and returns the count.
	findByModel|Searches by model name and returns the count.
	findPlayerByName|Returns the first player whose display name contains the text.
	findPlayerBySteamID64|Looks up a player by their full Steam ID string.
	findCanQuery|Checks whether the next scene search can run.
	findUpdateRate|Returns the time in seconds to replenish one scene search.
	findMax|Returns the maximum number of results.
	findCount|Returns the current number of results.
	findResult|Reads a result by one-based position.
	findClosest|Returns the result nearest to a world position.
	findToArray|Copies current results to an array.
	findToTable|Copies current results to a table.
	findSortByDistance|Orders results nearest first relative to a position and returns the count.
	findClipToRegion|Keeps results on the positive side of a plane defined by a point and normal.
	findClipToSphere|Keeps results inside the sphere.
	findClipFromSphere|Removes results inside the sphere.
	findClipToBox|Keeps results between the given box corners.
	findClipFromBox|Removes results between the given box corners.
	findClipToName|Keeps results matching the name.
	findClipFromName|Removes results matching the name.
	findClipToClass|Keeps results matching the class.
	findClipFromClass|Removes results matching the class.
	findClipToModel|Keeps results matching the model.
	findClipFromModel|Removes results matching the model.
	findClipToEntity findClipToEntities|Keeps only the supplied entities among current results.
	findClipFromEntity findClipFromEntities|Removes the supplied entities from the results.
	findClipToPlayerProps|Keeps results owned by the player.
	findClipFromPlayerProps|Removes results owned by the player.
	findExcludeEntity findExcludeEntities findExcludePlayer|Excludes the supplied entities from subsequent searches.
	findExcludePlayerProps|Excludes objects owned by the given player.
	findExcludeClass|Excludes this class from subsequent searches.
	findExcludeModel|Excludes this model from subsequent searches.
	findAllowEntity findAllowEntities findAllowPlayer|Removes these entities from the exclusion list.
	findAllowPlayerProps|Removes this owner from the exclusion list.
	findAllowClass|Removes this class from the exclusion list.
	findAllowModel|Removes this model from the exclusion list.
	findIncludeEntity findIncludeEntities findIncludePlayer|Adds the supplied entities to the inclusion list for future searches.
	findIncludePlayerProps|Adds this owner to the inclusion list.
	findIncludeClass|Adds this class to the inclusion list.
	findIncludeModel|Adds this model to the inclusion list.
	findDisallowEntity findDisallowEntities findDisallowPlayer|Removes the supplied entities from the inclusion list.
	findDisallowPlayerProps|Removes this owner from the inclusion list.
	findDisallowClass|Removes this class from the inclusion list.
	findDisallowModel|Removes this model from the inclusion list.
	findClearBlackList|Clears all search exclusions.
	findClearBlackEntityList|Clears excluded entities and players.
	findClearBlackPlayerPropList|Clears excluded owners.
	findClearBlackClassList|Clears excluded classes.
	findClearBlackModelList|Clears excluded models.
	findClearWhiteList|Clears all search inclusions.
	findClearWhiteEntityList|Clears included entities and players.
	findClearWhitePlayerPropList|Clears included owners.
	findClearWhiteClassList|Clears included classes.
	findClearWhiteModelList|Clears included models.

	Graphics
	egpBox|Draws a filled rectangle by object ID, position and size.
	egpBoxOutline|Draws a rectangular border by ID, position and size.
	egpRoundedBox|Draws a filled rounded rectangle. Set the corner radius with egpRadius.
	egpRoundedBoxOutline|Draws a rounded rectangular border.
	egpCircle|Draws a filled ellipse at a position with the specified radii.
	egpCircleOutline|Draws the outline of an ellipse.
	egpWedge|Draws a filled circular sector. Numeric size sets the missing angle in degrees.
	egpWedgeOutline|Draws the border of a circular sector.
	egpLine|Draws a line between two points.
	egpLineStrip|Draws connected line segments through the supplied vertices.
	egpTriangle|Draws a filled triangle from three points.
	egpTriangleOutline|Draws three connected edges forming a triangle.
	egpPoly|Draws a filled polygon from a vertex array or individual points.
	egpPolyOutline|Draws a closed polygon outline through the supplied vertices.
	egpAddVertices|Appends an array of points to a polygon or line strip.
	setVertices|Replaces the points of a polygon or line strip.
	egpText|Places a text label at a screen position.
	egpTextLayout|Places text inside a rectangle given its position and size.
	egp3DTracker|Tracks a world point on the screen. The optional final value selects the projection direction.
	egpObject|Returns a handle to an existing object by ID.
	noEgpObject|Returns an invalid graphics object handle.
	egpHasObject|Checks whether the given ID or handle belongs to this screen.
	egpObjectType getObjectType|Returns the shape or object type name.
	egpObjectTypes|Lists all object types in drawing order.
	egpObjectIndexes|Lists object IDs in drawing order.
	egpNumObjects|Counts objects on this screen.
	egpMaxObjects|Returns the object limit per screen.
	egpCopy|Copies an object into the destination ID supplied before the source and returns its handle.
	copyFrom|Copies the source object into this object's slot.
	modify|Applies a table of property changes and returns the object handle.
	toString|Formats an object as its type and bracketed ID.
	egpClear|Removes all objects from the screen.
	egpRemove remove|Deletes a screen object.
	draw|Makes a hidden object visible again.
	hide|Hides the object without deleting it.
	isVisible|Checks whether the object is marked visible.
	egpSaveFrame|Stores a snapshot of the screen under a name or number. A chip holds up to eight snapshots.
	egpLoadFrame|Restores a saved snapshot by name or number.
	egpSetText setText|Replaces an object's text, up to 256 characters.
	setText:ossn|Replaces text and sets the font name and size.
	egpFont setFont|Selects a font by name with an optional size.
	egpAlign setAlign|Sets horizontal and optional vertical text alignment. Use 0 for start, 1 for center or 2 for end.
	egpPos:wn getPos|Returns the object's position relative to its parent.
	egpPos setPos|Sets the object's position or a tracker's 3D point.
	setPos:onnn|Sets X, Y and rotation in degrees.
	setPos:onnnn|Sets X, Y, width and height.
	getPosAng|Returns local X, Y and rotation in degrees as a vector.
	egpGlobalPos globalPos|Returns X, Y and rotation after applying parent transforms.
	egpAngle:wn getAngle|Returns the local rotation in degrees.
	egpAngle setAngle|Sets the local rotation in degrees.
	egpAngle:wn22n rotateAroundAxis|Sets the angle and places the object at a pivot plus the rotated offset.
	egpSize:w|Returns the width and height of the screen coordinate range.
	egpSize:wn getSize|Returns the object's two-dimensional size.
	egpSize:wnn setSize:on|Sets the stroke width, font size or wedge gap angle, depending on the object.
	egpSize setSize|Sets the object's two-dimensional size.
	egpSizeNum getSizeNum|Returns the stroke width, font size or wedge gap angle.
	egpRadius:wn getRadius|Returns the rounded corner radius.
	egpRadius|Sets the rounded corner radius.
	egpColor:wn getColor|Returns the object's RGB channels from 0 to 255.
	egpColor4 getColor4|Returns the object's RGBA channels from 0 to 255.
	egpColor setColor|Sets RGB and optional alpha channels from 0 to 255.
	egpAlpha:wn getAlpha|Returns the object's opacity from 0 to 255.
	egpAlpha setAlpha|Sets opacity from 0 for transparent to 255 for opaque.
	egpMaterial:wn getMaterial|Returns the selected built-in material name.
	egpMaterial setMaterial|Selects a built-in material by name and disconnects any screen texture.
	egpMaterialFromScreen setMaterialFromScreen|Uses another eligible screen with the same owner as the texture source.
	egpFidelity:wn getFidelity|Returns the segment count used to draw curves.
	egpFidelity setFidelity|Sets curve detail from 3 to 180 segments.
	egpFiltering setFiltering|Sets the object's texture filtering mode from 0 to 3.
	egpGlobalFiltering|Sets filtering for the whole screen and all current objects.
	egpOrder:wn getOrder|Returns the object's position in the drawing order.
	egpOrder setOrder|Moves this object to the specified drawing position.
	egpOrderAbove setOrderAbove|Draws this object above the referenced object.
	egpOrderBelow setOrderBelow|Draws this object below the referenced object.
	egpParent:wn parentIndex|Returns the parent ID, or -1 for the cursor.
	parent|Returns the parent object handle.
	egpParent parentTo|Attaches the object to a parent on the same screen.
	egpParent:wne trackerParent:oe|Attaches a 3D tracker to an entity.
	egpTrackerParent trackerParent:o|Returns the entity followed by the tracker.
	egpParentToCursor parentToCursor|Makes an object follow the screen cursor.
	egpUnParent unparent|Detaches an object from its parent or tracking target.
	egpVertices getVertices|Returns the object's vertices before applying parent transforms.
	egpGlobalVertices globalVertices|Returns the vertices in screen coordinates after parent transforms.
	egpObjectContainsPoint containsPoint|Tests whether a screen point lies inside the transformed object.
	egpDrawTopLeft|Uses top-left positioning for new boxes when enabled. Use 0 for centered boxes.
	egpResolution|Sets the screen's minimum and maximum coordinate pairs.
	egpScale|Sets the horizontal range and vertical range as separate vectors.
	egpOrigin|Returns the midpoint of the screen's coordinate range.
	egpCursor|Returns the player's aim position in screen coordinates.
	egpToWorld|Transforms a screen coordinate into a world position.
	egpScrW|Returns the player’s viewport width in pixels, or -1 if unknown. Defaults to the chip owner.
	egpScrH|Returns the player’s viewport height in pixels, or -1 if unknown. Defaults to the chip owner.
	egpScrSize|Returns the player’s viewport size in pixels, or (-1,-1) if unknown. Defaults to the chip owner.
	egpHudToggle|Toggles the chip owner’s HUD connection. Allow 0.1 seconds between requests.
	egpHudEnable|Connects the chip owner for nonzero values or disconnects for 0. Allow 0.1 seconds between requests.
	egpConnectedUsers|Lists players connected through Use, linked seats or E2.
	egpMaxUmsgPerSecond|Returns the chip's graphics budget in bytes per second.
	egpBytesLeft|Returns the remaining graphics byte budget.
	egpCanSendUmsg|Checks whether at least 64 graphics bytes remain.
	egpQueue|Counts screens with pending changes from this chip.
	egpClearQueue|Cancels eligible pending screen updates. Returns 1 if any were queued.
	egpRunOnQueue|Enables OnEgpQueue after this screen publishes. Pass 0 to unsubscribe.
	egpQueueClk|Checks for OnEgpQueue, optionally matching a screen link or entity.
	egpQueueScreen|Returns the screen entity during OnEgpQueue.
	egpQueueScreenWirelink|Returns the screen link during OnEgpQueue.
	egpQueuePlayer|Returns the chip owner during OnEgpQueue.
	egpQueueClkPly|Checks whether the given player owns the chip during OnEgpQueue.
	""";
}
