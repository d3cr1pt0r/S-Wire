# Expression 2 API reference

The [chip language](Expression2.md) exposes 927 names with 1710 registered signatures and 24 host events. Call names are case insensitive. Use the exact spelling for static qualifiers such as `Math` and `MathF`, and for event names. A receiver can be written as the first argument, so `length(v)` and `v.Length()` resolve to the same entry. Cost is the base charge in [weighted ops](Expression2.md#execution-and-world-access) in addition to executing the call instruction. Some operations also charge by work done.

## Wiremod comparison

The [comparison](Expression2-Wiremod.csv) covers 1677 distinct literal keys in a [Wiremod help](https://github.com/wiremod/wire/blob/master/lua/wire/client/e2descriptions.lua) snapshot. 1025 match the name and argument tags, 203 share only a name, and 449 have no entry under that name.

Matching ignores case and treats the receiver as the first argument. It maps the upstream vector2, vector4, wirelink and ranger tags to the local equivalents. Variadic and unmapped tags cannot match a fixed signature. This comparison checks neither return values nor behavior. It excludes dynamically generated help and functions absent from the source snapshot. The in-game API list includes additional C# spellings and overloads.

Regenerate this page and the CSV with Play stopped using `python3 Tools/e2_reference.py --editor "/path/to/sbox"`.

[Events](#events) · [Algebra](#algebra) · [Bits](#bits) · [Buffers](#buffers) · [Collections](#collections) · [Core](#core) · [DataSignal](#datasignal) · [Entity](#entity) · [Find](#find) · [Graphics](#graphics) · [Math](#math) · [NPC](#npc) · [Physics](#physics) · [Player](#player) · [Server](#server) · [Signal](#signal) · [Sound](#sound) · [Spawn](#spawn) · [Storage](#storage) · [Text](#text) · [Time](#time) · [Trace](#trace) · [Vector](#vector) · [Wire](#wire)

## Events

Declare these at file scope. The host calls them. You can omit all parameters by using empty parentheses.

| Declaration | When it runs |
| --- | --- |
| `void OnStart()` | Runs once on the first running step after placement, upload or restart. Initialize state and timers here. |
| `void OnTick()` | Runs at the end of each running fixed step. Call RunOnTick(0) to disable it. |
| `void OnInput(string name)` | Runs for each changed input. The name identifies the port. Use Rising(name) or Falling(name) to detect edges. |
| `void OnInterval()` | Runs repeatedly after Interval(milliseconds) sets a positive delay. |
| `void OnTimer(string name)` | Runs when a named timer expires. The name identifies which timer fired. |
| `void OnStop()` | Runs before a healthy program is replaced, restarted or disabled. Release program state here. |
| `void OnUse(Entity player)` | Runs when a nearby player uses the chip and the host confirms their aim. |
| `void OnTouch(Entity other)` | Runs when a collider enters the chip trigger, up to eight entries per step. |
| `void OnKey(string action)` | Runs when the chip creator presses a supported input action. |
| `void OnDamage(float amount)` | Reports health lost by the supporting prop since the previous sample. |
| `void OnPlayerConnect(Entity player)` | Reports a new player in the half-second connection sample. |
| `void OnPlayerDisconnect(Entity player)` | Reports a player who left. Their entity may already be invalid. |
| `void OnSpawn(Entity player)` | Runs when a player spawns. |
| `void OnDeath(Entity player)` | Runs when a player dies. Use lastDeathAttacker() and lastDeathInflictor() for details. |
| `void OnPlayerDamage(Entity player, float amount)` | Reports a player and the damage they took. |
| `void OnJump(Entity player)` | Runs when a player jumps. |
| `void OnLand(Entity player, float distance)` | Reports the landing player and fall distance. |
| `void OnSignal(string name, float value)` | Receives a named number from a chip with the same owner. |
| `void OnDataSignal(string name)` | Receives a typed message. Check dsGetType() and read it with the matching getter, such as dsGetVector(). |
| `void OnRemote(Entity sender)` | Receives a remote event from another chip. Read its table with dsGetTable(). |
| `void OnFile(string name, float status)` | Reports a load, write or append. Status is 1 on success, -1 if missing or -2 if full. Use fileRead() after a load. |
| `void OnFileList(string prefix, float status)` | Reports a completed file listing. Use fileReadList() for names matching the prefix. |
| `void OnEgpHudConnect(Wirelink screen, Entity player, float connected)` | Reports a HUD viewer joining (1) or leaving (0). Filter by screen to watch one HUD. |
| `void OnEgpQueue()` | Runs after a subscribed Graphics Screen publishes changes. Subscribe with Display.egpRunOnQueue(1). |

## Algebra

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `acos(Complex)` | Complex | 48 | Returns the complex inverse cosine in radians. |
| `adj(Matrix)` | Matrix | 8 | Returns the adjugate matrix. |
| `arg(Complex)` | float | 8 | Returns the complex phase in radians. |
| `asin(Complex)` | Complex | 48 | Returns the complex inverse sine in radians. |
| `atan(Complex)` | Complex | 48 | Returns the complex inverse tangent in radians. |
| `column(Matrix, float)` | Vector3 | 8 | Returns the selected column as a vector. Columns start at 1. |
| `comp()` | Complex | 8 | Builds a complex number from real and imaginary parts. Missing parts default to zero. |
| `comp(float)` | Complex | 8 | Builds a complex number from real and imaginary parts. Missing parts default to zero. |
| `comp(float, float)` | Complex | 8 | Builds a complex number from real and imaginary parts. Missing parts default to zero. |
| `Complex()` | Complex | 8 | Builds a complex number from real and imaginary parts. Missing parts default to zero. |
| `Complex(float)` | Complex | 8 | Builds a complex number from real and imaginary parts. Missing parts default to zero. |
| `Complex(float, float)` | Complex | 8 | Builds a complex number from real and imaginary parts. Missing parts default to zero. |
| `conj(Complex)` | Complex | 8 | Returns the conjugate by negating the imaginary components. |
| `conj(Quaternion)` | Quaternion | 8 | Returns the conjugate by negating the imaginary components. |
| `cos(Complex)` | Complex | 48 | Returns the complex cosine in radians. |
| `cosh(Complex)` | Complex | 48 | Returns the complex hyperbolic cosine. |
| `cot(Complex)` | Complex | 48 | Returns the complex cotangent in radians. |
| `coth(Complex)` | Complex | 48 | Returns the complex hyperbolic cotangent. |
| `csc(Complex)` | Complex | 48 | Returns the complex cosecant in radians. |
| `csch(Complex)` | Complex | 48 | Returns the complex hyperbolic cosecant. |
| `csqrt(Complex)` | Complex | 8 | Returns the principal complex square root. |
| `csqrt(float)` | Complex | 8 | Returns the principal complex square root. |
| `det(Matrix)` | float | 8 | Returns the determinant of the matrix. |
| `diagonal(Matrix)` | Vector3 | 8 | Returns the main diagonal as a vector. |
| `element(Matrix, float, float)` | float | 8 | Reads an entry by row and column, numbered from 1. |
| `exp(Complex)` | Complex | 8 | Returns the exponential of a complex number or quaternion. |
| `exp(Quaternion)` | Quaternion | 48 | Returns the exponential of a complex number or quaternion. |
| `forward(Quaternion)` | Vector3 | 8 | Returns the rotated forward direction. |
| `i()` | Complex | 8 | Returns the imaginary unit, optionally multiplied by a number. |
| `i(float)` | Complex | 8 | Returns the imaginary unit, optionally multiplied by a number. |
| `i(Quaternion)` | float | 8 | Returns the quaternion's i component. |
| `identity()` | Matrix | 8 | Returns the 3 by 3 identity matrix. |
| `imag(Complex)` | float | 8 | Returns the imaginary component. |
| `inv(Quaternion)` | Quaternion | 8 | Divides the quaternion conjugate by the squared magnitude. |
| `inverseA(Matrix)` | Matrix | 8 | Returns the matrix inverse, or a zero matrix if singular. |
| `j(Quaternion)` | float | 8 | Returns the quaternion's j component. |
| `k(Quaternion)` | float | 8 | Returns the quaternion's k component. |
| `log(Complex)` | Complex | 8 | Returns the natural logarithm of a complex number or quaternion. |
| `log(Quaternion)` | Quaternion | 48 | Returns the natural logarithm of a complex number or quaternion. |
| `log10(Complex)` | Complex | 48 | Returns the complex base-10 logarithm. |
| `log2(Complex)` | Complex | 48 | Returns the complex base-2 logarithm. |
| `matrix()` | Matrix | 8 | Returns the 3 by 3 identity matrix. |
| `matrix(Angles)` | Matrix | 8 | Builds a rotation matrix from an orientation. |
| `matrix(float, float, float, float, float, float, float, float, float)` | Matrix | 8 | Builds a matrix from nine entries in row order. |
| `matrix(Quaternion)` | Matrix | 8 | Builds a rotation matrix from an orientation. |
| `matrix(Vector3, Vector3, Vector3)` | Matrix | 8 | Builds a matrix with the three supplied column vectors. |
| `nlerp(Quaternion, Quaternion, float)` | Quaternion | 8 | Interpolates linearly between orientations using the final fraction. |
| `outerProduct(Vector3, Vector3)` | Matrix | 8 | Builds a matrix by multiplying each component of the first vector by the second vector. |
| `qi()` | Quaternion | 8 | Returns the quaternion i basis, optionally scaled. |
| `qi(float)` | Quaternion | 8 | Returns the quaternion i basis, optionally scaled. |
| `qj()` | Quaternion | 8 | Returns the quaternion j basis, optionally scaled. |
| `qj(float)` | Quaternion | 8 | Returns the quaternion j basis, optionally scaled. |
| `qk()` | Quaternion | 8 | Returns the quaternion k basis, optionally scaled. |
| `qk(float)` | Quaternion | 8 | Returns the quaternion k basis, optionally scaled. |
| `qRotation(Vector3)` | Quaternion | 8 | Creates an axis-angle rotation in degrees. Without a separate angle, vector length gives the angle. |
| `qRotation(Vector3, float)` | Quaternion | 8 | Creates an axis-angle rotation in degrees. Without a separate angle, vector length gives the angle. |
| `quat()` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `quat(Angles)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `quat(Complex)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `quat(float)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `quat(float, float, float, float)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `quat(Vector3)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `quat(Vector3, Vector3)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `Quaternion()` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `Quaternion(Angles)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `Quaternion(Complex)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `Quaternion(float)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `Quaternion(float, float, float, float)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `Quaternion(Vector3)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `Quaternion(Vector3, Vector3)` | Quaternion | 8 | Builds a quaternion from real, i, j and k components or converts a value. Two vectors specify forward and up. |
| `real(Complex)` | float | 8 | Returns the real component. |
| `real(Quaternion)` | float | 8 | Returns the real component. |
| `right(Quaternion)` | Vector3 | 8 | Returns the rotated right direction. |
| `rotationAngle(Quaternion)` | float | 8 | Returns the rotation angle in degrees. |
| `rotationAxis(Quaternion)` | Vector3 | 8 | Returns the normalized rotation axis. |
| `rotationVector(Quaternion)` | Vector3 | 8 | Returns the rotation axis scaled by the angle in degrees. |
| `row(Matrix, float)` | Vector3 | 8 | Returns the selected row as a vector. Rows start at 1. |
| `sec(Complex)` | Complex | 48 | Returns the complex secant in radians. |
| `sech(Complex)` | Complex | 48 | Returns the complex hyperbolic secant. |
| `setColumn(Matrix, float, float, float, float)` | Matrix | 8 | Returns a copy with the specified column replaced. Columns start at 1. |
| `setColumn(Matrix, float, Vector3)` | Matrix | 8 | Returns a copy with the specified column replaced. Columns start at 1. |
| `setDiagonal(Matrix, float, float, float)` | Matrix | 8 | Returns a copy with the main diagonal replaced. |
| `setDiagonal(Matrix, Vector3)` | Matrix | 8 | Returns a copy with the main diagonal replaced. |
| `setElement(Matrix, float, float, float)` | Matrix | 8 | Returns a copy with a new value at the given one-based row and column. |
| `setRow(Matrix, float, float, float, float)` | Matrix | 8 | Returns a copy with the specified row replaced. Rows start at 1. |
| `setRow(Matrix, float, Vector3)` | Matrix | 8 | Returns a copy with the specified row replaced. Rows start at 1. |
| `sin(Complex)` | Complex | 48 | Returns the complex sine in radians. |
| `sinh(Complex)` | Complex | 48 | Returns the complex hyperbolic sine. |
| `slerp(Quaternion, Quaternion, float)` | Quaternion | 8 | Interpolates along a spherical arc between orientations using the final fraction. |
| `sqrt(Complex)` | Complex | 48 | Returns the principal complex square root. |
| `swapColumns(Matrix, float, float)` | Matrix | 8 | Returns a copy with two columns exchanged. |
| `swapRows(Matrix, float, float)` | Matrix | 8 | Returns a copy with two rows exchanged. |
| `tan(Complex)` | Complex | 48 | Returns the complex tangent in radians. |
| `tanh(Complex)` | Complex | 48 | Returns the complex hyperbolic tangent. |
| `toAngle(Quaternion)` | Angles | 8 | Converts the quaternion to pitch, yaw and roll. |
| `trace(Matrix)` | float | 8 | Adds the three diagonal entries. |
| `transpose(Matrix)` | Matrix | 8 | Exchanges the matrix rows and columns. |
| `up(Quaternion)` | Vector3 | 8 | Returns the rotated up direction. |
| `vec(Quaternion)` | Vector3 | 8 | Returns the imaginary components of a quaternion as XYZ. |

## Bits

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `bAnd(float, float)` | float | 8 | Keeps bits set in both integers. |
| `bNot(float)` | float | 8 | Inverts all 32 bits. |
| `bOr(float, float)` | float | 8 | Combines bits set in either integer. |
| `bRol(float, float)` | float | 8 | Rotates bits left in a 32-bit word. |
| `bRor(float, float)` | float | 8 | Rotates bits right in a 32-bit word. |
| `bShar(float, float)` | float | 8 | Shifts bits right, preserving the sign. |
| `bShl(float, float)` | float | 8 | Shifts bits left by the given count. |
| `bShr(float, float)` | float | 8 | Shifts bits right, filling high bits with zeros. |
| `bSwap(float)` | float | 8 | Reverses the four bytes of an integer. |
| `bToBit(float)` | float | 8 | Converts the value to a signed 32-bit integer. |
| `bToHex(float)` | string | 8 | Formats the low bits as lowercase hexadecimal, optionally choosing 1 to 8 digits. |
| `bToHex(float, float)` | string | 8 | Formats the low bits as lowercase hexadecimal, optionally choosing 1 to 8 digits. |
| `bXor(float, float)` | float | 8 | Keeps bits set in exactly one integer. |

## Buffers

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `length(float[])` | float | 8 | Returns the allocated number of cells in this fixed buffer. |
| `length(int[])` | float | 8 | Returns the allocated number of cells in this fixed buffer. |
| `randomize(int[], float, float)` | void | 128 | Fills an integer buffer with random values between inclusive bounds from 0 to 16777215. |

## Collections

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `add(Array, Angles)` | void | 24 | Appends a value to the array. |
| `add(Array, Complex)` | void | 24 | Appends a value to the array. |
| `add(Array, Entity)` | void | 24 | Appends a value to the array. |
| `add(Array, float)` | void | 24 | Appends a value to the array. |
| `add(Array, Matrix)` | void | 24 | Appends a value to the array. |
| `add(Array, Quaternion)` | void | 24 | Appends a value to the array. |
| `add(Array, Ranger)` | void | 24 | Appends a value to the array. |
| `add(Array, string)` | void | 24 | Appends a value to the array. |
| `add(Array, Vector2)` | void | 24 | Appends a value to the array. |
| `add(Array, Vector3)` | void | 24 | Appends a value to the array. |
| `add(Array, Vector4)` | void | 24 | Appends a value to the array. |
| `add(Array, Wirelink)` | void | 24 | Appends a value to the array. |
| `array()` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float, float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float, float, float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float, float, float, float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float, float, float, float, float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float, float, float, float, float, float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float, float, float, float, float, float, float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float, float, float, float, float, float, float, float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float, float, float, float, float, float, float, float, float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(float, float, float, float, float, float, float, float, float, float, float, float)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(Vector2)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(Vector2, Vector2)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(Vector2, Vector2, Vector2)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(Vector2, Vector2, Vector2, Vector2)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 8 | Creates a zero-based array containing the supplied values in order. |
| `average(Array)` | float | 40 | Returns the mean of the numeric components, or 0 when empty. |
| `average(Table)` | float | 40 | Returns the mean of the numeric components, or 0 when empty. |
| `clear(Array)` | void | 8 | Removes every entry in place. |
| `clear(Table)` | void | 8 | Removes every entry in place. |
| `clipFromTypeid(Table, string)` | Table | 64 | Copies entries other than those matching the supplied type tag. |
| `clipToTypeid(Table, string)` | Table | 64 | Keeps entries matching the supplied type tag in a new table. |
| `clone(Array)` | Array | 80 | Returns a separate copy of the collection. |
| `clone(Table)` | Table | 80 | Returns a separate copy of the collection. |
| `concat(Array)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Array, float)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Array, float, float)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Array, string)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Array, string, float)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Array, string, float, float)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Table)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Table, float)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Table, float, float)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Table, string)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Table, string, float)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `concat(Table, string, float, float)` | string | 96 | Joins displayed values with an optional separator and optional zero-based first and last positions. |
| `copy(Array)` | Array | 80 | Returns a separate copy of the collection. |
| `copy(Table)` | Table | 80 | Returns a separate copy of the collection. |
| `count(Array)` | float | 40 | Counts stored entries. |
| `count(Table)` | float | 8 | Counts stored entries. |
| `difference(Table, Table)` | Table | 64 | Copies entries whose keys are absent from the second table. |
| `exists(Array, float)` | float | 8 | Checks whether an index or key is present. |
| `exists(Table, float)` | float | 40 | Checks whether an index or key is present. |
| `exists(Table, string)` | float | 8 | Checks whether an index or key is present. |
| `flip(Table)` | Table | 64 | Uses displayed values as keys and original keys as string values. |
| `getAngles(Array, float)` | Angles | 8 | Reads a value of type Angles at an array index or table key. A missing or mismatched value gives the type default. |
| `getAngles(Table, string)` | Angles | 8 | Reads a value of type Angles at an array index or table key. A missing or mismatched value gives the type default. |
| `getComplex(Array, float)` | Complex | 8 | Reads a value of type Complex at an array index or table key. A missing or mismatched value gives the type default. |
| `getComplex(Table, string)` | Complex | 8 | Reads a value of type Complex at an array index or table key. A missing or mismatched value gives the type default. |
| `getEntity(Array, float)` | Entity | 8 | Reads a value of type Entity at an array index or table key. A missing or mismatched value gives the type default. |
| `getEntity(Table, string)` | Entity | 8 | Reads a value of type Entity at an array index or table key. A missing or mismatched value gives the type default. |
| `getMatrix(Array, float)` | Matrix | 8 | Reads a value of type Matrix at an array index or table key. A missing or mismatched value gives the type default. |
| `getMatrix(Table, string)` | Matrix | 8 | Reads a value of type Matrix at an array index or table key. A missing or mismatched value gives the type default. |
| `getNumber(Array, float)` | float | 8 | Reads a value of type Number at an array index or table key. A missing or mismatched value gives the type default. |
| `getNumber(Table, string)` | float | 8 | Reads a value of type Number at an array index or table key. A missing or mismatched value gives the type default. |
| `getQuaternion(Array, float)` | Quaternion | 8 | Reads a value of type Quaternion at an array index or table key. A missing or mismatched value gives the type default. |
| `getQuaternion(Table, string)` | Quaternion | 8 | Reads a value of type Quaternion at an array index or table key. A missing or mismatched value gives the type default. |
| `getRanger(Array, float)` | Ranger | 8 | Reads a value of type Ranger at an array index or table key. A missing or mismatched value gives the type default. |
| `getRanger(Table, string)` | Ranger | 8 | Reads a value of type Ranger at an array index or table key. A missing or mismatched value gives the type default. |
| `getstring(Array, float)` | string | 8 | Reads a value of type string at an array index or table key. A missing or mismatched value gives the type default. |
| `getstring(Table, string)` | string | 8 | Reads a value of type string at an array index or table key. A missing or mismatched value gives the type default. |
| `getVector(Array, float)` | Vector3 | 8 | Reads a value of type Vector at an array index or table key. A missing or mismatched value gives the type default. |
| `getVector(Table, string)` | Vector3 | 8 | Reads a value of type Vector at an array index or table key. A missing or mismatched value gives the type default. |
| `getVector2(Array, float)` | Vector2 | 8 | Reads a value of type Vector2 at an array index or table key. A missing or mismatched value gives the type default. |
| `getVector2(Table, string)` | Vector2 | 8 | Reads a value of type Vector2 at an array index or table key. A missing or mismatched value gives the type default. |
| `getVector4(Array, float)` | Vector4 | 8 | Reads a value of type Vector4 at an array index or table key. A missing or mismatched value gives the type default. |
| `getVector4(Table, string)` | Vector4 | 8 | Reads a value of type Vector4 at an array index or table key. A missing or mismatched value gives the type default. |
| `getWirelink(Array, float)` | Wirelink | 8 | Reads a value of type Wirelink at an array index or table key. A missing or mismatched value gives the type default. |
| `getWirelink(Table, string)` | Wirelink | 8 | Reads a value of type Wirelink at an array index or table key. A missing or mismatched value gives the type default. |
| `indexOf(Array, Angles)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, Complex)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, Entity)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, float)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, Matrix)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, Quaternion)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, Ranger)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, string)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, Vector2)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, Vector3)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, Vector4)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `indexOf(Array, Wirelink)` | float | 40 | Returns the first matching zero-based index, or -1 if absent. |
| `insert(Array, float, Angles)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, Complex)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, Entity)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, float)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, Matrix)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, Quaternion)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, Ranger)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, string)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, Vector2)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, Vector3)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, Vector4)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insert(Array, float, Wirelink)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertAngles(Array, float, Angles)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertComplex(Array, float, Complex)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertEntity(Array, float, Entity)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertMatrix(Array, float, Matrix)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertNumber(Array, float, float)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertQuaternion(Array, float, Quaternion)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertRanger(Array, float, Ranger)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertstring(Array, float, string)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertVector(Array, float, Vector3)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertVector2(Array, float, Vector2)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertVector4(Array, float, Vector4)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `insertWirelink(Array, float, Wirelink)` | void | 48 | Inserts a value at a zero-based index and moves later values up one slot. |
| `intersect(Table, Table)` | Table | 64 | Copies entries whose keys are present in both tables. |
| `invert(Table)` | Table | 64 | Uses displayed values as keys and original keys as string values. |
| `keys(Table)` | Array | 80 | Lists table keys in storage order. |
| `length(Array)` | float | 40 | Counts stored entries. |
| `max(Array)` | float | 40 | Returns the largest numeric component, or 0 when empty. |
| `max(Table)` | float | 40 | Returns the largest numeric component, or 0 when empty. |
| `maxIndex(Array)` | float | 40 | Returns the zero-based position of the largest value, or -1 when empty. |
| `maxIndex(Table)` | float | 40 | Returns the zero-based position of the largest value, or -1 when empty. |
| `merge(Array, Array)` | Array | 64 | Returns the two arrays joined in order. |
| `merge(Table, Table)` | Table | 64 | Combines the tables, taking the second value for shared keys. |
| `min(Array)` | float | 40 | Returns the smallest numeric component, or 0 when empty. |
| `min(Table)` | float | 40 | Returns the smallest numeric component, or 0 when empty. |
| `minIndex(Array)` | float | 40 | Returns the zero-based position of the smallest value, or -1 when empty. |
| `minIndex(Table)` | float | 40 | Returns the zero-based position of the smallest value, or -1 when empty. |
| `ncount(Array)` | float | 40 | Counts stored entries. |
| `ncount(Table)` | float | 8 | Counts stored entries. |
| `pop(Array)` | float | 8 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `pop(Table)` | float | 40 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popAngles(Array)` | Angles | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popComplex(Array)` | Complex | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popEntity(Array)` | Entity | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popMatrix(Array)` | Matrix | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popNumber(Array)` | float | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popQuaternion(Array)` | Quaternion | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popRanger(Array)` | Ranger | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popstring(Array)` | string | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popVector(Array)` | Vector3 | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popVector2(Array)` | Vector2 | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popVector4(Array)` | Vector4 | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `popWirelink(Array)` | Wirelink | 24 | Removes the last entry and returns it if its type matches, otherwise the type default. |
| `push(Array, Angles)` | void | 24 | Appends a value to the array. |
| `push(Array, Complex)` | void | 24 | Appends a value to the array. |
| `push(Array, Entity)` | void | 24 | Appends a value to the array. |
| `push(Array, float)` | void | 24 | Appends a value to the array. |
| `push(Array, Matrix)` | void | 24 | Appends a value to the array. |
| `push(Array, Quaternion)` | void | 24 | Appends a value to the array. |
| `push(Array, Ranger)` | void | 24 | Appends a value to the array. |
| `push(Array, string)` | void | 24 | Appends a value to the array. |
| `push(Array, Vector2)` | void | 24 | Appends a value to the array. |
| `push(Array, Vector3)` | void | 24 | Appends a value to the array. |
| `push(Array, Vector4)` | void | 24 | Appends a value to the array. |
| `push(Array, Wirelink)` | void | 24 | Appends a value to the array. |
| `pushAngles(Array, Angles)` | void | 24 | Appends a value to the array. |
| `pushComplex(Array, Complex)` | void | 24 | Appends a value to the array. |
| `pushEntity(Array, Entity)` | void | 24 | Appends a value to the array. |
| `pushMatrix(Array, Matrix)` | void | 24 | Appends a value to the array. |
| `pushNumber(Array, float)` | void | 24 | Appends a value to the array. |
| `pushQuaternion(Array, Quaternion)` | void | 24 | Appends a value to the array. |
| `pushRanger(Array, Ranger)` | void | 24 | Appends a value to the array. |
| `pushstring(Array, string)` | void | 24 | Appends a value to the array. |
| `pushVector(Array, Vector3)` | void | 24 | Appends a value to the array. |
| `pushVector2(Array, Vector2)` | void | 24 | Appends a value to the array. |
| `pushVector4(Array, Vector4)` | void | 24 | Appends a value to the array. |
| `pushWirelink(Array, Wirelink)` | void | 24 | Appends a value to the array. |
| `remove(Array, float)` | float | 8 | Deletes an entry and returns 1 if it existed. Later array entries shift down. |
| `remove(Table, float)` | float | 40 | Deletes an entry and returns 1 if it existed. Later array entries shift down. |
| `remove(Table, string)` | float | 8 | Deletes an entry and returns 1 if it existed. Later array entries shift down. |
| `set(Array, float, Angles)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, Complex)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, Entity)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, float)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, Matrix)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, Quaternion)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, Ranger)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, string)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, Vector2)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, Vector3)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, Vector4)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Array, float, Wirelink)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, Angles)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, Complex)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, Entity)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, float)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, Matrix)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, Quaternion)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, Ranger)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, string)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, Vector2)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, Vector3)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, Vector4)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `set(Table, string, Wirelink)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setAngles(Array, float, Angles)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setAngles(Table, string, Angles)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setComplex(Array, float, Complex)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setComplex(Table, string, Complex)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setEntity(Array, float, Entity)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setEntity(Table, string, Entity)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setMatrix(Array, float, Matrix)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setMatrix(Table, string, Matrix)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setNumber(Array, float, float)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setNumber(Table, string, float)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setQuaternion(Array, float, Quaternion)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setQuaternion(Table, string, Quaternion)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setRanger(Array, float, Ranger)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setRanger(Table, string, Ranger)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setstring(Array, float, string)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setstring(Table, string, string)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setVector(Array, float, Vector3)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setVector(Table, string, Vector3)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setVector2(Array, float, Vector2)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setVector2(Table, string, Vector2)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setVector4(Array, float, Vector4)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setVector4(Table, string, Vector4)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setWirelink(Array, float, Wirelink)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `setWirelink(Table, string, Wirelink)` | void | 24 | Stores a value at an array index or table key. Arrays grow only at the next index. |
| `shift(Array)` | float | 8 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shift(Table)` | float | 40 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftAngles(Array)` | Angles | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftComplex(Array)` | Complex | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftEntity(Array)` | Entity | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftMatrix(Array)` | Matrix | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftNumber(Array)` | float | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftQuaternion(Array)` | Quaternion | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftRanger(Array)` | Ranger | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftstring(Array)` | string | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftVector(Array)` | Vector3 | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftVector2(Array)` | Vector2 | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftVector4(Array)` | Vector4 | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `shiftWirelink(Array)` | Wirelink | 24 | Removes the first entry and returns it if its type matches, otherwise the type default. |
| `sum(Array)` | float | 40 | Adds the numeric components of all entries. |
| `sum(Table)` | float | 40 | Adds the numeric components of all entries. |
| `table()` | Table | 8 | Creates an empty table with string keys. |
| `toArray(Table)` | Array | 64 | Copies table values into an array in storage order. |
| `toTable(Array)` | Table | 64 | Copies entries into a table, retaining their keys. |
| `toTable(Table)` | Table | 64 | Copies entries into a table, retaining their keys. |
| `typeids(Table)` | Table | 64 | Maps each key to its value's type tag. |
| `typeidsArray(Table)` | Array | 64 | Lists value type tags in storage order. |
| `unset(Array, float)` | float | 8 | Deletes an entry and returns 1 if it existed. Later array entries shift down. |
| `unset(Table, float)` | float | 40 | Deletes an entry and returns 1 if it existed. Later array entries shift down. |
| `unset(Table, string)` | float | 8 | Deletes an entry and returns 1 if it existed. Later array entries shift down. |
| `unshift(Array, Angles)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, Complex)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, Entity)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, float)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, Matrix)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, Quaternion)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, Ranger)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, string)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, Vector2)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, Vector3)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, Vector4)` | void | 48 | Inserts a value at the start of the array. |
| `unshift(Array, Wirelink)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftAngles(Array, Angles)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftComplex(Array, Complex)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftEntity(Array, Entity)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftMatrix(Array, Matrix)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftNumber(Array, float)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftQuaternion(Array, Quaternion)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftRanger(Array, Ranger)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftstring(Array, string)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftVector(Array, Vector3)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftVector2(Array, Vector2)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftVector4(Array, Vector4)` | void | 48 | Inserts a value at the start of the array. |
| `unshiftWirelink(Array, Wirelink)` | void | 48 | Inserts a value at the start of the array. |
| `values(Table)` | Array | 80 | Copies table values into an array in storage order. |

## Core

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `assert(float)` | void | 8 | Faults the chip if the condition is zero. An optional message explains the fault. |
| `assert(float, string)` | void | 8 | Faults the chip if the condition is zero. An optional message explains the fault. |
| `assertSoft(float)` | void | 8 | Prints a message on a false condition and keeps running. |
| `assertSoft(float, string)` | void | 8 | Prints a message on a false condition and keeps running. |
| `changed(string)` | float | 8 | Checks whether the named input changed this step. |
| `chipUsed()` | Entity | 8 | Returns the last player to use the chip. |
| `connected(string)` | float | 8 | Checks whether the named input has a wire. |
| `curtime()` | float | 8 | Returns game time in seconds. |
| `date()` | Table | 64 | Returns local calendar fields for now or a Unix timestamp. |
| `date(float)` | Table | 64 | Returns local calendar fields for now or a Unix timestamp. |
| `dateUTC()` | Table | 64 | Returns UTC calendar fields for now or a Unix timestamp. |
| `dateUTC(float)` | Table | 64 | Returns UTC calendar fields for now or a Unix timestamp. |
| `delta(string)` | float | 8 | Returns the named input’s current value minus its previous value. |
| `error(string)` | void | 8 | Faults the program with the given message. |
| `exit()` | void | 8 | Ends the current handler and skips later events this step. |
| `falling(string)` | float | 8 | Checks if the named input fell to 0.5 or below this step. |
| `first()` | float | 8 | Returns 1 throughout the first running step after initialization. |
| `getName()` | string | 8 | Returns this chip's title. |
| `hardQuota()` | float | 8 | Returns the operation limit per step. |
| `hint(Angles)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Array)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Complex)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Entity)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(float)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Matrix)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Quaternion)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Ranger)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(string)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Table)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Vector2)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Vector3)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Vector4)` | void | 64 | Appends the value to the chip console in the inspector. |
| `hint(Wirelink)` | void | 64 | Appends the value to the chip console in the inspector. |
| `inputClk()` | float | 8 | Checks for OnInput, optionally for a specific port name. |
| `inputClk(string)` | float | 8 | Checks for OnInput, optionally for a specific port name. |
| `inputClkName()` | string | 8 | Returns the port name during OnInput, otherwise an empty string. |
| `isStrict()` | float | 8 | Returns 1. This language always checks types. |
| `keyClk()` | float | 8 | Returns 1 inside OnKey. |
| `keyClkPressed()` | float | 8 | Returns 1 inside OnKey. |
| `keyClkPressedBind()` | string | 8 | Returns the action name during OnKey. |
| `last()` | float | 8 | Checks whether the chip is stopping. |
| `lastConnectedPlayer()` | Entity | 8 | Returns the last player reported as connected. |
| `lastDisconnectedPlayer()` | Entity | 8 | Returns the last player reported as disconnected. Their entity may be invalid. |
| `maxquota()` | float | 8 | Returns the operation limit per step. |
| `minquota()` | float | 8 | Returns the remaining operation budget for this step. |
| `opcounter()` | float | 8 | Returns operations spent so far this step. |
| `ops()` | float | 8 | Returns operations spent so far this step. |
| `perf()` | float | 8 | Checks whether usage is below the given percentage of the budget. Uses the host’s soft threshold by default (80 percent). |
| `perf(float)` | float | 8 | Checks whether usage is below the given percentage of the budget. Uses the host’s soft threshold by default (80 percent). |
| `playerConnectClk()` | float | 8 | Returns 1 inside OnPlayerConnect. |
| `playerDisconnectClk()` | float | 8 | Returns 1 inside OnPlayerDisconnect. |
| `print(Angles)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Array)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Complex)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Entity)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(float)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Matrix)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Quaternion)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Ranger)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(string)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Table)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Vector2)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Vector3)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Vector4)` | void | 64 | Appends the value to the chip console in the inspector. |
| `print(Wirelink)` | void | 64 | Appends the value to the chip console in the inspector. |
| `realtime()` | float | 8 | Returns real time in seconds, independent of game time scaling. |
| `removing()` | float | 8 | Checks whether the chip is stopping. |
| `reset()` | void | 8 | Ends the handler and requests a fresh start. |
| `rising(string)` | float | 8 | Checks if the named input rose above 0.5 this step. |
| `setName(string)` | void | 8 | Sets the chip title, up to 40 characters. |
| `setOverlayText(Angles)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Array)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Complex)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Entity)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(float)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Matrix)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Quaternion)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Ranger)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(string)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Table)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Vector2)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Vector3)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Vector4)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `setOverlayText(Wirelink)` | void | 64 | Sets the chip overlay to the first 80 characters of the displayed value. |
| `softQuota()` | float | 8 | Returns the host’s soft threshold in weighted ops. The default is 80 percent of the step budget. |
| `systime()` | float | 8 | Returns real time in seconds, independent of game time scaling. |
| `tick()` | float | 8 | Counts running steps since the program started. |
| `tickClk()` | float | 8 | Returns 1 inside OnTick. |
| `tickInterval()` | float | 8 | Returns the current step duration in seconds. |
| `tickRealInterval()` | float | 8 | Returns the current step duration in seconds. |
| `time()` | float | 8 | Returns Unix time in seconds. Large timestamps lose precision. |
| `useClk()` | float | 8 | Returns 1 inside OnUse. |

## DataSignal

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `broadcastRemoteEvent(Table)` | float | 768 | Queues a table for OnRemote on other same-owner chips and returns the number reached. |
| `dsClearGroups()` | void | 8 | Removes all typed message subscriptions. |
| `dsClk()` | float | 8 | Checks for a received data message, optionally matching its name. |
| `dsClk(string)` | float | 8 | Checks for a received data message, optionally matching its name. |
| `dsClkName()` | string | 8 | Returns the current data message name. |
| `dsGetAngles()` | Angles | 32 | Reads the current Angles payload or the type default if it does not match. |
| `dsGetArray()` | Array | 32 | Reads the current Array payload or the type default if it does not match. |
| `dsGetComplex()` | Complex | 32 | Reads the current Complex payload or the type default if it does not match. |
| `dsGetEntity()` | Entity | 32 | Reads the current Entity payload or the type default if it does not match. |
| `dsGetGroup()` | string | 8 | Returns the group that received the data message. |
| `dsGetGroups()` | Array | 128 | Returns the names of all subscribed groups. |
| `dsGetMatrix()` | Matrix | 32 | Reads the current Matrix payload or the type default if it does not match. |
| `dsGetNumber()` | float | 32 | Reads the current Number payload or the type default if it does not match. |
| `dsGetQuaternion()` | Quaternion | 32 | Reads the current Quaternion payload or the type default if it does not match. |
| `dsGetRanger()` | Ranger | 32 | Reads the current Ranger payload or the type default if it does not match. |
| `dsGetSender()` | Entity | 8 | Returns the entity that sent the data message. |
| `dsGetstring()` | string | 32 | Reads the current string payload or the type default if it does not match. |
| `dsGetTable()` | Table | 32 | Reads the current Table payload or the type default if it does not match. |
| `dsGetType()` | string | 8 | Returns the payload's chip language type name. |
| `dsGetVector()` | Vector3 | 32 | Reads the current Vector payload or the type default if it does not match. |
| `dsGetVector2()` | Vector2 | 32 | Reads the current Vector2 payload or the type default if it does not match. |
| `dsGetVector4()` | Vector4 | 32 | Reads the current Vector4 payload or the type default if it does not match. |
| `dsGetWirelink()` | Wirelink | 32 | Reads the current Wirelink payload or the type default if it does not match. |
| `dsJoinGroup(string)` | void | 8 | Subscribes this chip to a typed message group. |
| `dsLeaveGroup(string)` | void | 8 | Unsubscribes from the named message group. |
| `dsSend(string, string, Angles)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Array)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Complex)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Entity)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, float)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Matrix)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Quaternion)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Ranger)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, string)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Table)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Vector2)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Vector3)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Vector4)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSend(string, string, Wirelink)` | float | 512 | Sends a named value to a group of same-owner chips and returns the number reached. |
| `dsSendDirect(string, Array, Angles)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Array)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Complex)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Entity)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, float)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Matrix)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Quaternion)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Ranger)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, string)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Table)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Vector2)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Vector3)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Vector4)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Array, Wirelink)` | float | 512 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Angles)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Array)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Complex)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Entity)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, float)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Matrix)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Quaternion)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Ranger)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, string)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Table)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Vector2)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Vector3)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Vector4)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `dsSendDirect(string, Entity, Wirelink)` | float | 256 | Sends a named value to a chip or array of chips and returns the number reached. |
| `sendRemoteEvent(Entity, Table)` | float | 512 | Queues a table for OnRemote on the target chip and reports success. |

## Entity

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `aabbWorldMax(Entity)` | Vector3 | 8 | Returns the maximum corner of the world-aligned box. |
| `aabbWorldMin(Entity)` | Vector3 | 8 | Returns the minimum corner of the world-aligned box. |
| `aabbWorldSize(Entity)` | Vector3 | 8 | Returns the dimensions of the world-aligned bounding box. |
| `aimEntity(Entity)` | Entity | 8 | Returns the object under the aim trace. |
| `aimNormal(Entity)` | Vector3 | 8 | Returns the surface normal at the aim hit. |
| `aimPos(Entity)` | Vector3 | 8 | Returns the end position of the aim trace. |
| `ammoCount(Entity)` | float | 8 | Returns the weapon's primary ammunition count. |
| `angles(Entity)` | Angles | 8 | Returns the world orientation as pitch, yaw and roll. |
| `angVel(Entity)` | Angles | 8 | Returns angular velocity in degrees per second. |
| `angVelVector(Entity)` | Vector3 | 8 | Returns angular velocity in degrees per second. |
| `bearing(Entity, Vector3)` | float | 8 | Returns the horizontal angle to a world position in degrees. |
| `bone(Entity, float)` | Entity | 8 | Returns the bone object at a zero-based index. |
| `boneCount(Entity)` | float | 32 | Returns the skinned model's bone count. |
| `bones(Entity)` | Array | 512 | Lists up to 128 bone objects from the skinned model. |
| `boxCenter(Entity)` | Vector3 | 8 | Returns the world bounding box center relative to the entity position. |
| `boxMax(Entity)` | Vector3 | 8 | Returns the maximum bounding corner relative to the entity position. |
| `boxMin(Entity)` | Vector3 | 8 | Returns the minimum bounding corner relative to the entity position. |
| `boxSize(Entity)` | Vector3 | 8 | Returns the dimensions of the world-aligned bounding box. |
| `canPhysgun(Entity)` | float | 8 | Checks the chip's permission to modify this entity. |
| `canTool(Entity)` | float | 8 | Checks the chip's permission to modify this entity. |
| `children(Entity)` | Array | 512 | Lists direct child entities. |
| `clip1(Entity)` | float | 8 | Returns the primary clip count. |
| `clip1Size(Entity)` | float | 8 | Returns the primary clip capacity. |
| `clip2(Entity)` | float | 8 | Returns the secondary clip count. |
| `deaths(Entity)` | float | 32 | Returns the player's death count. |
| `distance(Entity, Entity)` | float | 8 | Returns the distance between two entity positions. |
| `distance2(Entity, Entity)` | float | 8 | Returns the squared distance between two entity positions. |
| `driver(Entity)` | Entity | 8 | Returns the player occupying the seat. |
| `elevation(Entity, Vector3)` | float | 8 | Returns the vertical angle to a world position in degrees. |
| `entity()` | Entity | 8 | Returns this chip's entity. |
| `entity(float)` | Entity | 256 | Returns a rigid body entity by one-based scene order. |
| `eye(Entity)` | Vector3 | 8 | Returns the world position used to start the eye trace. |
| `eyeAngles(Entity)` | Angles | 8 | Returns the orientation used to aim the eye trace. |
| `eyeAnglesVehicle(Entity)` | Angles | 8 | Returns the orientation used to aim the eye trace. |
| `forward(Entity)` | Vector3 | 8 | Returns the entity's forward direction in world space. |
| `frags(Entity)` | float | 32 | Returns the player's kill count. |
| `getAlpha(Entity)` | float | 8 | Returns the renderer's opacity from 0 to 255. |
| `getBoneName(Entity, float)` | string | 8 | Returns the bone name at a zero-based index. |
| `getClass(Entity)` | string | 8 | Returns the Sandbox class used by entity searches. |
| `getColor(Entity)` | Vector3 | 8 | Returns the renderer's RGB tint from 0 to 255. |
| `getColor4(Entity)` | Vector4 | 8 | Returns the renderer's RGBA tint from 0 to 255. |
| `getConnectedEntities(Entity)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, Array)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string, string, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string, string, string, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string, string, string, string, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string, string, string, string, string, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string, string, string, string, string, string, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string, string, string, string, string, string, string, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string, string, string, string, string, string, string, string, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string, string, string, string, string, string, string, string, string, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getConnectedEntities(Entity, string, string, string, string, string, string, string, string, string, string, string)` | Array | 512 | Lists this entity and its connected group. Filter with Weld, Constraints, Parented or Wires. Use All and -Axis to skip hinges. |
| `getForwardSpeed(Entity)` | float | 32 | Returns velocity along the forward axis. |
| `getModelScale(Entity)` | float | 8 | Returns world scale along the X axis. |
| `getName(Entity)` | string | 8 | Returns the player's display name or the object's name. |
| `getSideSpeed(Entity)` | float | 32 | Returns velocity along the side axis. |
| `getUpSpeed(Entity)` | float | 32 | Returns velocity along the up axis. |
| `hasWeapon(Entity, string)` | float | 96 | Checks for a named weapon in the inventory. |
| `heading(Entity, Vector3)` | Angles | 8 | Returns local angles from the entity toward a world position. |
| `health(Entity)` | float | 8 | Returns current player or prop health. |
| `height(Entity)` | float | 8 | Returns the height of the bounding box. |
| `id(Entity)` | string | 8 | Returns the entity's unique identifier as text. |
| `inertia(Entity)` | Vector3 | 8 | Returns the body's inertia tensor components. |
| `inNoclip(Entity)` | float | 32 | Checks whether the player is moving in noclip mode. |
| `inVehicle(Entity)` | float | 8 | Checks whether the player occupies a seat. |
| `isAlive(Entity)` | float | 8 | Checks for positive health. |
| `isAsleep(Entity)` | float | 8 | Checks whether the body is sleeping. |
| `isCrouch(Entity)` | float | 32 | Checks whether the player is ducking. |
| `isFrozen(Entity)` | float | 8 | Checks whether body motion is disabled. |
| `isGravityEnabled(Entity)` | float | 8 | Checks whether gravity acts on the body. |
| `isNPC(Entity)` | float | 32 | Checks whether the entity has an NPC controller. |
| `isOnGround(Entity)` | float | 8 | Checks whether the player controller is grounded. |
| `isPlayer(Entity)` | float | 8 | Checks whether the entity is a player. |
| `isRagdoll(Entity)` | float | 32 | Checks whether the entity has model physics. |
| `isUnderWater(Entity)` | float | 8 | Checks for water at the entity's position. |
| `isValid(Entity)` | float | 8 | Checks whether the entity exists and can be queried. |
| `isValidPhysics(Entity)` | float | 8 | Checks whether the entity has a valid physics body. |
| `isVehicle(Entity)` | float | 8 | Checks for a vehicle seat or four-wheel vehicle. |
| `isWeapon(Entity)` | float | 32 | Checks whether the object is a combat weapon. |
| `isWorld(Entity)` | float | 8 | Checks whether Sandbox treats the entity as world geometry. |
| `mass(Entity)` | float | 8 | Returns the body's mass. |
| `massCenter(Entity)` | Vector3 | 8 | Returns the center of mass in world space. |
| `massCenterL(Entity)` | Vector3 | 8 | Returns the center of mass in body space. |
| `matrix(Entity)` | Matrix | 8 | Returns the entity's world rotation as a matrix. |
| `maxHealth(Entity)` | float | 8 | Returns maximum player or prop health. |
| `model(Entity)` | string | 8 | Returns the model name of a renderer on the entity. |
| `name(Entity)` | string | 8 | Returns the player's display name or the object's name. |
| `nearestPoint(Entity, Vector3)` | Vector3 | 8 | Clamps the supplied world point to the entity's bounding box. |
| `noentity()` | Entity | 8 | Returns an invalid entity. |
| `owner()` | Entity | 8 | Returns the player who owns the chip. |
| `owner(Entity)` | Entity | 8 | Returns the player who owns the entity. |
| `parent(Entity)` | Entity | 8 | Returns the parent entity. |
| `ping(Entity)` | float | 32 | Returns the player's connection latency. |
| `player()` | Entity | 8 | Returns the player who owns the chip. |
| `player(float)` | Entity | 256 | Returns a player by one-based scene order. |
| `pos(Entity)` | Vector3 | 8 | Returns the entity's world position. |
| `quat(Entity)` | Quaternion | 8 | Returns the entity's world rotation as a quaternion. |
| `radius(Entity)` | float | 8 | Returns half the length of the bounding box diagonal. |
| `right(Entity)` | Vector3 | 8 | Returns the entity's right direction in world space. |
| `shootPos(Entity)` | Vector3 | 8 | Returns the world position used to start the eye trace. |
| `steamID(Entity)` | string | 8 | Returns the player's Steam ID as text. |
| `steamID64(Entity)` | string | 8 | Returns the player's Steam ID as text. |
| `surfaceArea(Entity)` | float | 32 | Returns the surface area of the bounding box. |
| `toLocal(Entity, Angles)` | Angles | 8 | Transforms a world point or orientation into local space. |
| `toLocal(Entity, Vector3)` | Vector3 | 8 | Transforms a world point or orientation into local space. |
| `toLocal(Vector3, Vector3, Angles)` | Vector3 | 8 | Transforms a world point or orientation into local space. |
| `toLocalAxis(Entity, Vector3)` | Vector3 | 8 | Rotates a world direction into local space without translating it. |
| `toWorld(Entity, Angles)` | Angles | 8 | Transforms a local point or orientation into world space. |
| `toWorld(Entity, Vector3)` | Vector3 | 8 | Transforms a local point or orientation into world space. |
| `toWorld(Vector3, Vector3, Angles)` | Vector3 | 8 | Transforms a local point or orientation into world space. |
| `toWorldAxis(Entity, Vector3)` | Vector3 | 8 | Rotates a local direction into world space without translating it. |
| `typeName(Entity)` | string | 8 | Returns the Sandbox class used by entity searches. |
| `up(Entity)` | Vector3 | 8 | Returns the entity's up direction in world space. |
| `vehicle(Entity)` | Entity | 8 | Returns the associated vehicle seat. |
| `vel(Entity)` | Vector3 | 8 | Returns world linear velocity. |
| `velAtPoint(Entity, Vector3)` | Vector3 | 8 | Returns the body's velocity at a world point, including rotation. |
| `velGroundSpeed(Entity)` | float | 32 | Returns horizontal speed, ignoring vertical motion. |
| `velL(Entity)` | Vector3 | 8 | Returns linear velocity relative to the entity's axes. |
| `volume(Entity)` | float | 8 | Returns the volume of the bounding box. |
| `weapon(Entity)` | Entity | 8 | Returns the active weapon or looks up a weapon by name in the inventory. |
| `weapon(Entity, string)` | Entity | 96 | Returns the active weapon or looks up a weapon by name in the inventory. |
| `weapons(Entity)` | Array | 512 | Lists the player's weapon entities. |

## Find

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `findAllowClass(string)` | void | 32 | Removes this class from the exclusion list. |
| `findAllowEntities(Array)` | void | 512 | Removes these entities from the exclusion list. |
| `findAllowEntity(Entity)` | void | 32 | Removes these entities from the exclusion list. |
| `findAllowModel(string)` | void | 32 | Removes this model from the exclusion list. |
| `findAllowPlayer(Entity)` | void | 32 | Removes these entities from the exclusion list. |
| `findAllowPlayerProps(Entity)` | void | 32 | Removes this owner from the exclusion list. |
| `findByClass(string)` | float | 1600 | Searches by Sandbox class and returns the count. |
| `findByModel(string)` | float | 1600 | Searches by model name and returns the count. |
| `findByName(string)` | float | 1600 | Searches by object name and returns the count. |
| `findCanQuery()` | float | 8 | Checks whether the next scene search can run. |
| `findClearBlackClassList()` | void | 64 | Clears excluded classes. |
| `findClearBlackEntityList()` | void | 64 | Clears excluded entities and players. |
| `findClearBlackList()` | void | 64 | Clears all search exclusions. |
| `findClearBlackModelList()` | void | 64 | Clears excluded models. |
| `findClearBlackPlayerPropList()` | void | 64 | Clears excluded owners. |
| `findClearWhiteClassList()` | void | 64 | Clears included classes. |
| `findClearWhiteEntityList()` | void | 64 | Clears included entities and players. |
| `findClearWhiteList()` | void | 64 | Clears all search inclusions. |
| `findClearWhiteModelList()` | void | 64 | Clears included models. |
| `findClearWhitePlayerPropList()` | void | 64 | Clears included owners. |
| `findClipFromBox(Vector3, Vector3)` | float | 160 | Removes results between the given box corners. |
| `findClipFromClass(string)` | float | 160 | Removes results matching the class. |
| `findClipFromEntities(Array)` | float | 640 | Removes the supplied entities from the results. |
| `findClipFromEntity(Entity)` | float | 160 | Removes the supplied entities from the results. |
| `findClipFromModel(string)` | float | 160 | Removes results matching the model. |
| `findClipFromName(string)` | float | 160 | Removes results matching the name. |
| `findClipFromPlayerProps(Entity)` | float | 512 | Removes results owned by the player. |
| `findClipFromSphere(Vector3, float)` | float | 160 | Removes results inside the sphere. |
| `findClipToBox(Vector3, Vector3)` | float | 160 | Keeps results between the given box corners. |
| `findClipToClass(string)` | float | 160 | Keeps results matching the class. |
| `findClipToEntities(Array)` | float | 640 | Keeps only the supplied entities among current results. |
| `findClipToEntity(Entity)` | float | 160 | Keeps only the supplied entities among current results. |
| `findClipToModel(string)` | float | 160 | Keeps results matching the model. |
| `findClipToName(string)` | float | 160 | Keeps results matching the name. |
| `findClipToPlayerProps(Entity)` | float | 512 | Keeps results owned by the player. |
| `findClipToRegion(Vector3, Vector3)` | float | 256 | Keeps results on the positive side of a plane defined by a point and normal. |
| `findClipToSphere(Vector3, float)` | float | 160 | Keeps results inside the sphere. |
| `findClosest(Vector3)` | Entity | 192 | Returns the result nearest to a world position. |
| `findCount()` | float | 8 | Returns the current number of results. |
| `findDisallowClass(string)` | void | 32 | Removes this class from the inclusion list. |
| `findDisallowEntities(Array)` | void | 512 | Removes the supplied entities from the inclusion list. |
| `findDisallowEntity(Entity)` | void | 32 | Removes the supplied entities from the inclusion list. |
| `findDisallowModel(string)` | void | 32 | Removes this model from the inclusion list. |
| `findDisallowPlayer(Entity)` | void | 32 | Removes the supplied entities from the inclusion list. |
| `findDisallowPlayerProps(Entity)` | void | 32 | Removes this owner from the inclusion list. |
| `findExcludeClass(string)` | void | 32 | Excludes this class from subsequent searches. |
| `findExcludeEntities(Array)` | void | 512 | Excludes the supplied entities from subsequent searches. |
| `findExcludeEntity(Entity)` | void | 32 | Excludes the supplied entities from subsequent searches. |
| `findExcludeModel(string)` | void | 32 | Excludes this model from subsequent searches. |
| `findExcludePlayer(Entity)` | void | 32 | Excludes the supplied entities from subsequent searches. |
| `findExcludePlayerProps(Entity)` | void | 32 | Excludes objects owned by the given player. |
| `findInBox(Vector3, Vector3)` | float | 1280 | Searches between two opposite corners and returns the result count. |
| `findIncludeClass(string)` | void | 32 | Adds this class to the inclusion list. |
| `findIncludeEntities(Array)` | void | 512 | Adds the supplied entities to the inclusion list for future searches. |
| `findIncludeEntity(Entity)` | void | 32 | Adds the supplied entities to the inclusion list for future searches. |
| `findIncludeModel(string)` | void | 32 | Adds this model to the inclusion list. |
| `findIncludePlayer(Entity)` | void | 32 | Adds the supplied entities to the inclusion list for future searches. |
| `findIncludePlayerProps(Entity)` | void | 32 | Adds this owner to the inclusion list. |
| `findInCone(Vector3, Vector3, float, float)` | float | 1280 | Searches by origin, direction, distance and half-angle in degrees. Returns the result count. |
| `findInSphere(Vector3, float)` | float | 1280 | Searches around a center within the given radius and returns the result count. |
| `findMax()` | float | 8 | Returns the maximum number of results. |
| `findPlayerByName(string)` | Entity | 256 | Returns the first player whose display name contains the text. |
| `findPlayerBySteamID64(string)` | Entity | 256 | Looks up a player by their full Steam ID string. |
| `findResult(float)` | Entity | 8 | Reads a result by one-based position. |
| `findSortByDistance(Vector3)` | float | 512 | Orders results nearest first relative to a position and returns the count. |
| `findToArray()` | Array | 256 | Copies current results to an array. |
| `findToTable()` | Table | 256 | Copies current results to a table. |
| `findUpdateRate()` | float | 8 | Returns the time in seconds to replenish one scene search. |

## Graphics

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `containsPoint(EgpObject, Vector2)` | float | 128 | Tests whether a screen point lies inside the transformed object. |
| `copyFrom(EgpObject, EgpObject)` | void | 128 | Copies the source object into this object's slot. |
| `draw(EgpObject)` | void | 128 | Makes a hidden object visible again. |
| `egp3DTracker(Wirelink, float, Vector3)` | EgpObject | 96 | Tracks a world point on the screen. The optional final value selects the projection direction. |
| `egp3DTracker(Wirelink, float, Vector3, float)` | EgpObject | 96 | Tracks a world point on the screen. The optional final value selects the projection direction. |
| `egpAddVertices(Wirelink, float, Array)` | void | 96 | Appends an array of points to a polygon or line strip. |
| `egpAlign(Wirelink, float, float)` | void | 64 | Sets horizontal and optional vertical text alignment. Use 0 for start, 1 for center or 2 for end. |
| `egpAlign(Wirelink, float, float, float)` | void | 64 | Sets horizontal and optional vertical text alignment. Use 0 for start, 1 for center or 2 for end. |
| `egpAlpha(Wirelink, float)` | float | 8 | Returns the object's opacity from 0 to 255. |
| `egpAlpha(Wirelink, float, float)` | void | 64 | Sets opacity from 0 for transparent to 255 for opaque. |
| `egpAngle(Wirelink, float)` | float | 8 | Returns the local rotation in degrees. |
| `egpAngle(Wirelink, float, float)` | void | 64 | Sets the local rotation in degrees. |
| `egpAngle(Wirelink, float, Vector2, Vector2, float)` | void | 64 | Sets the angle and places the object at a pivot plus the rotated offset. |
| `egpBox(Wirelink, float, Vector2, Vector2)` | EgpObject | 64 | Draws a filled rectangle by object ID, position and size. |
| `egpBoxOutline(Wirelink, float, Vector2, Vector2)` | EgpObject | 64 | Draws a rectangular border by ID, position and size. |
| `egpBytesLeft()` | float | 32 | Returns the remaining graphics byte budget. |
| `egpCanSendUmsg()` | float | 32 | Checks whether at least 64 graphics bytes remain. |
| `egpCircle(Wirelink, float, Vector2, Vector2)` | EgpObject | 64 | Draws a filled ellipse at a position with the specified radii. |
| `egpCircleOutline(Wirelink, float, Vector2, Vector2)` | EgpObject | 64 | Draws the outline of an ellipse. |
| `egpClear(Wirelink)` | void | 128 | Removes all objects from the screen. |
| `egpClearQueue()` | float | 32 | Cancels eligible pending screen updates. Returns 1 if any were queued. |
| `egpColor(Wirelink, float)` | Vector3 | 8 | Returns the object's RGB channels from 0 to 255. |
| `egpColor(Wirelink, float, float, float, float)` | void | 64 | Sets RGB and optional alpha channels from 0 to 255. |
| `egpColor(Wirelink, float, float, float, float, float)` | void | 64 | Sets RGB and optional alpha channels from 0 to 255. |
| `egpColor(Wirelink, float, Vector3)` | void | 64 | Sets RGB and optional alpha channels from 0 to 255. |
| `egpColor(Wirelink, float, Vector4)` | void | 64 | Sets RGB and optional alpha channels from 0 to 255. |
| `egpColor4(Wirelink, float)` | Vector4 | 8 | Returns the object's RGBA channels from 0 to 255. |
| `egpConnectedUsers(Wirelink)` | Array | 256 | Lists players connected through Use, linked seats or E2. |
| `egpCopy(Wirelink, float, EgpObject)` | EgpObject | 256 | Copies an object into the destination ID supplied before the source and returns its handle. |
| `egpCopy(Wirelink, float, float)` | EgpObject | 256 | Copies an object into the destination ID supplied before the source and returns its handle. |
| `egpCursor(Wirelink, Entity)` | Vector2 | 96 | Returns the player's aim position in screen coordinates. |
| `egpDrawTopLeft(Wirelink, float)` | void | 64 | Uses top-left positioning for new boxes when enabled. Use 0 for centered boxes. |
| `egpFidelity(Wirelink, float)` | float | 8 | Returns the segment count used to draw curves. |
| `egpFidelity(Wirelink, float, float)` | void | 64 | Sets curve detail from 3 to 180 segments. |
| `egpFiltering(Wirelink, float, float)` | void | 64 | Sets the object's texture filtering mode from 0 to 3. |
| `egpFont(Wirelink, float, string)` | void | 64 | Selects a font by name with an optional size. |
| `egpFont(Wirelink, float, string, float)` | void | 64 | Selects a font by name with an optional size. |
| `egpGlobalFiltering(Wirelink, float)` | void | 64 | Sets filtering for the whole screen and all current objects. |
| `egpGlobalPos(Wirelink, float)` | Vector3 | 8 | Returns X, Y and rotation after applying parent transforms. |
| `egpGlobalVertices(Wirelink, float)` | Array | 256 | Returns the vertices in screen coordinates after parent transforms. |
| `egpHasObject(Wirelink, EgpObject)` | float | 8 | Checks whether the given ID or handle belongs to this screen. |
| `egpHasObject(Wirelink, float)` | float | 8 | Checks whether the given ID or handle belongs to this screen. |
| `egpHudEnable(Wirelink, float)` | void | 64 | Connects the chip owner for nonzero values or disconnects for 0. Allow 0.1 seconds between requests. |
| `egpHudToggle(Wirelink)` | void | 128 | Toggles the chip owner’s HUD connection. Allow 0.1 seconds between requests. |
| `egpLine(Wirelink, float, Vector2, Vector2)` | EgpObject | 64 | Draws a line between two points. |
| `egpLineStrip(Wirelink, float, Array)` | EgpObject | 96 | Draws connected line segments through the supplied vertices. |
| `egpLineStrip(Wirelink, float, Vector2, Vector2)` | EgpObject | 80 | Draws connected line segments through the supplied vertices. |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2)` | EgpObject | 88 | Draws connected line segments through the supplied vertices. |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 96 | Draws connected line segments through the supplied vertices. |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 104 | Draws connected line segments through the supplied vertices. |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 112 | Draws connected line segments through the supplied vertices. |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 120 | Draws connected line segments through the supplied vertices. |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 128 | Draws connected line segments through the supplied vertices. |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 136 | Draws connected line segments through the supplied vertices. |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 144 | Draws connected line segments through the supplied vertices. |
| `egpLoadFrame(Wirelink, float)` | void | 768 | Restores a saved snapshot by name or number. |
| `egpLoadFrame(Wirelink, string)` | void | 768 | Restores a saved snapshot by name or number. |
| `egpMaterial(Wirelink, float)` | string | 8 | Returns the selected built-in material name. |
| `egpMaterial(Wirelink, float, string)` | void | 64 | Selects a built-in material by name and disconnects any screen texture. |
| `egpMaterialFromScreen(Wirelink, float, Entity)` | void | 96 | Uses another eligible screen with the same owner as the texture source. |
| `egpMaxObjects()` | float | 32 | Returns the object limit per screen. |
| `egpMaxUmsgPerSecond()` | float | 32 | Returns the chip's graphics budget in bytes per second. |
| `egpNumObjects(Wirelink)` | float | 8 | Counts objects on this screen. |
| `egpObject(Wirelink, float)` | EgpObject | 8 | Returns a handle to an existing object by ID. |
| `egpObjectContainsPoint(Wirelink, float, Vector2)` | float | 128 | Tests whether a screen point lies inside the transformed object. |
| `egpObjectIndexes(Wirelink)` | Array | 256 | Lists object IDs in drawing order. |
| `egpObjectType(Wirelink, float)` | string | 8 | Returns the shape or object type name. |
| `egpObjectTypes(Wirelink)` | Array | 256 | Lists all object types in drawing order. |
| `egpOrder(Wirelink, float)` | float | 8 | Returns the object's position in the drawing order. |
| `egpOrder(Wirelink, float, float)` | void | 64 | Moves this object to the specified drawing position. |
| `egpOrderAbove(Wirelink, float, float)` | void | 64 | Draws this object above the referenced object. |
| `egpOrderBelow(Wirelink, float, float)` | void | 64 | Draws this object below the referenced object. |
| `egpOrigin(Wirelink)` | Vector2 | 8 | Returns the midpoint of the screen's coordinate range. |
| `egpParent(Wirelink, EgpObject, EgpObject)` | void | 64 | Attaches the object to a parent on the same screen. |
| `egpParent(Wirelink, float)` | float | 8 | Returns the parent ID, or -1 for the cursor. |
| `egpParent(Wirelink, float, Entity)` | void | 96 | Attaches a 3D tracker to an entity. |
| `egpParent(Wirelink, float, float)` | void | 64 | Attaches the object to a parent on the same screen. |
| `egpParentToCursor(Wirelink, float)` | void | 64 | Makes an object follow the screen cursor. |
| `egpPoly(Wirelink, float, Array)` | EgpObject | 96 | Draws a filled polygon from a vertex array or individual points. |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2)` | EgpObject | 88 | Draws a filled polygon from a vertex array or individual points. |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 96 | Draws a filled polygon from a vertex array or individual points. |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 104 | Draws a filled polygon from a vertex array or individual points. |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 112 | Draws a filled polygon from a vertex array or individual points. |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 120 | Draws a filled polygon from a vertex array or individual points. |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 128 | Draws a filled polygon from a vertex array or individual points. |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 136 | Draws a filled polygon from a vertex array or individual points. |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 144 | Draws a filled polygon from a vertex array or individual points. |
| `egpPolyOutline(Wirelink, float, Array)` | EgpObject | 96 | Draws a closed polygon outline through the supplied vertices. |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2)` | EgpObject | 88 | Draws a closed polygon outline through the supplied vertices. |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 96 | Draws a closed polygon outline through the supplied vertices. |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 104 | Draws a closed polygon outline through the supplied vertices. |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 112 | Draws a closed polygon outline through the supplied vertices. |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 120 | Draws a closed polygon outline through the supplied vertices. |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 128 | Draws a closed polygon outline through the supplied vertices. |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 136 | Draws a closed polygon outline through the supplied vertices. |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 144 | Draws a closed polygon outline through the supplied vertices. |
| `egpPos(Wirelink, float)` | Vector2 | 8 | Returns the object's position relative to its parent. |
| `egpPos(Wirelink, float, Vector2)` | void | 64 | Sets the object's position or a tracker's 3D point. |
| `egpPos(Wirelink, float, Vector3)` | void | 64 | Sets the object's position or a tracker's 3D point. |
| `egpQueue()` | float | 32 | Counts screens with pending changes from this chip. |
| `egpQueueClk()` | float | 32 | Checks for OnEgpQueue, optionally matching a screen link or entity. |
| `egpQueueClk(Entity)` | float | 8 | Checks for OnEgpQueue, optionally matching a screen link or entity. |
| `egpQueueClk(Wirelink)` | float | 8 | Checks for OnEgpQueue, optionally matching a screen link or entity. |
| `egpQueueClkPly(Entity)` | float | 8 | Checks whether the given player owns the chip during OnEgpQueue. |
| `egpQueuePlayer()` | Entity | 8 | Returns the chip owner during OnEgpQueue. |
| `egpQueueScreen()` | Entity | 8 | Returns the screen entity during OnEgpQueue. |
| `egpQueueScreenWirelink()` | Wirelink | 8 | Returns the screen link during OnEgpQueue. |
| `egpRadius(Wirelink, float)` | float | 8 | Returns the rounded corner radius. |
| `egpRadius(Wirelink, float, float)` | void | 64 | Sets the rounded corner radius. |
| `egpRemove(Wirelink, EgpObject)` | void | 64 | Deletes a screen object. |
| `egpRemove(Wirelink, float)` | void | 64 | Deletes a screen object. |
| `egpResolution(Wirelink, Vector2, Vector2)` | void | 64 | Sets the screen's minimum and maximum coordinate pairs. |
| `egpRoundedBox(Wirelink, float, Vector2, Vector2)` | EgpObject | 64 | Draws a filled rounded rectangle. Set the corner radius with egpRadius. |
| `egpRoundedBoxOutline(Wirelink, float, Vector2, Vector2)` | EgpObject | 64 | Draws a rounded rectangular border. |
| `egpRunOnQueue(Wirelink, float)` | void | 64 | Enables OnEgpQueue after this screen publishes. Pass 0 to unsubscribe. |
| `egpSaveFrame(Wirelink, float)` | void | 768 | Stores a snapshot of the screen under a name or number. A chip holds up to eight snapshots. |
| `egpSaveFrame(Wirelink, string)` | void | 768 | Stores a snapshot of the screen under a name or number. A chip holds up to eight snapshots. |
| `egpScale(Wirelink, Vector2, Vector2)` | void | 64 | Sets the horizontal range and vertical range as separate vectors. |
| `egpScrH()` | float | 32 | Returns the player’s viewport height in pixels, or -1 if unknown. Defaults to the chip owner. |
| `egpScrH(Entity)` | float | 8 | Returns the player’s viewport height in pixels, or -1 if unknown. Defaults to the chip owner. |
| `egpScrSize()` | Vector2 | 8 | Returns the player’s viewport size in pixels, or (-1,-1) if unknown. Defaults to the chip owner. |
| `egpScrSize(Entity)` | Vector2 | 8 | Returns the player’s viewport size in pixels, or (-1,-1) if unknown. Defaults to the chip owner. |
| `egpScrW()` | float | 32 | Returns the player’s viewport width in pixels, or -1 if unknown. Defaults to the chip owner. |
| `egpScrW(Entity)` | float | 8 | Returns the player’s viewport width in pixels, or -1 if unknown. Defaults to the chip owner. |
| `egpSetText(Wirelink, float, string)` | void | 64 | Replaces an object's text, up to 256 characters. |
| `egpSize(Wirelink)` | Vector2 | 8 | Returns the width and height of the screen coordinate range. |
| `egpSize(Wirelink, float)` | Vector2 | 8 | Returns the object's two-dimensional size. |
| `egpSize(Wirelink, float, float)` | void | 64 | Sets the stroke width, font size or wedge gap angle, depending on the object. |
| `egpSize(Wirelink, float, Vector2)` | void | 64 | Sets the object's two-dimensional size. |
| `egpSizeNum(Wirelink, float)` | float | 8 | Returns the stroke width, font size or wedge gap angle. |
| `egpText(Wirelink, float, string, Vector2)` | EgpObject | 96 | Places a text label at a screen position. |
| `egpTextLayout(Wirelink, float, string, Vector2, Vector2)` | EgpObject | 128 | Places text inside a rectangle given its position and size. |
| `egpToWorld(Wirelink, Vector2)` | Vector3 | 64 | Transforms a screen coordinate into a world position. |
| `egpTrackerParent(Wirelink, float)` | Entity | 8 | Returns the entity followed by the tracker. |
| `egpTriangle(Wirelink, float, Vector2, Vector2, Vector2)` | EgpObject | 80 | Draws a filled triangle from three points. |
| `egpTriangleOutline(Wirelink, float, Vector2, Vector2, Vector2)` | EgpObject | 80 | Draws three connected edges forming a triangle. |
| `egpUnParent(Wirelink, float)` | void | 64 | Detaches an object from its parent or tracking target. |
| `egpVertices(Wirelink, float)` | Array | 256 | Returns the object's vertices before applying parent transforms. |
| `egpWedge(Wirelink, float, Vector2, Vector2)` | EgpObject | 64 | Draws a filled circular sector. Numeric size sets the missing angle in degrees. |
| `egpWedgeOutline(Wirelink, float, Vector2, Vector2)` | EgpObject | 64 | Draws the border of a circular sector. |
| `getAlpha(EgpObject)` | float | 128 | Returns the object's opacity from 0 to 255. |
| `getAngle(EgpObject)` | float | 128 | Returns the local rotation in degrees. |
| `getColor(EgpObject)` | Vector3 | 128 | Returns the object's RGB channels from 0 to 255. |
| `getColor4(EgpObject)` | Vector4 | 128 | Returns the object's RGBA channels from 0 to 255. |
| `getFidelity(EgpObject)` | float | 128 | Returns the segment count used to draw curves. |
| `getMaterial(EgpObject)` | string | 128 | Returns the selected built-in material name. |
| `getObjectType(EgpObject)` | string | 128 | Returns the shape or object type name. |
| `getOrder(EgpObject)` | float | 128 | Returns the object's position in the drawing order. |
| `getPos(EgpObject)` | Vector2 | 128 | Returns the object's position relative to its parent. |
| `getPosAng(EgpObject)` | Vector3 | 128 | Returns local X, Y and rotation in degrees as a vector. |
| `getRadius(EgpObject)` | float | 128 | Returns the rounded corner radius. |
| `getSize(EgpObject)` | Vector2 | 128 | Returns the object's two-dimensional size. |
| `getSizeNum(EgpObject)` | float | 128 | Returns the stroke width, font size or wedge gap angle. |
| `getVertices(EgpObject)` | Array | 128 | Returns the object's vertices before applying parent transforms. |
| `globalPos(EgpObject)` | Vector3 | 128 | Returns X, Y and rotation after applying parent transforms. |
| `globalVertices(EgpObject)` | Array | 128 | Returns the vertices in screen coordinates after parent transforms. |
| `hide(EgpObject)` | void | 128 | Hides the object without deleting it. |
| `isVisible(EgpObject)` | float | 128 | Checks whether the object is marked visible. |
| `modify(EgpObject, Table)` | EgpObject | 1024 | Applies a table of property changes and returns the object handle. |
| `noEgpObject()` | EgpObject | 8 | Returns an invalid graphics object handle. |
| `parent(EgpObject)` | EgpObject | 128 | Returns the parent object handle. |
| `parentIndex(EgpObject)` | float | 128 | Returns the parent ID, or -1 for the cursor. |
| `parentTo(EgpObject, EgpObject)` | void | 128 | Attaches the object to a parent on the same screen. |
| `parentTo(EgpObject, float)` | void | 128 | Attaches the object to a parent on the same screen. |
| `parentToCursor(EgpObject)` | void | 128 | Makes an object follow the screen cursor. |
| `remove(EgpObject)` | void | 128 | Deletes a screen object. |
| `rotateAroundAxis(EgpObject, Vector2, Vector2, float)` | void | 128 | Sets the angle and places the object at a pivot plus the rotated offset. |
| `setAlign(EgpObject, float)` | void | 128 | Sets horizontal and optional vertical text alignment. Use 0 for start, 1 for center or 2 for end. |
| `setAlign(EgpObject, float, float)` | void | 128 | Sets horizontal and optional vertical text alignment. Use 0 for start, 1 for center or 2 for end. |
| `setAlpha(EgpObject, float)` | void | 128 | Sets opacity from 0 for transparent to 255 for opaque. |
| `setAngle(EgpObject, float)` | void | 128 | Sets the local rotation in degrees. |
| `setColor(EgpObject, float, float, float, float)` | void | 128 | Sets RGB and optional alpha channels from 0 to 255. |
| `setColor(EgpObject, Vector3)` | void | 128 | Sets RGB and optional alpha channels from 0 to 255. |
| `setColor(EgpObject, Vector4)` | void | 128 | Sets RGB and optional alpha channels from 0 to 255. |
| `setFidelity(EgpObject, float)` | void | 128 | Sets curve detail from 3 to 180 segments. |
| `setFiltering(EgpObject, float)` | void | 128 | Sets the object's texture filtering mode from 0 to 3. |
| `setFont(EgpObject, string)` | void | 128 | Selects a font by name with an optional size. |
| `setFont(EgpObject, string, float)` | void | 128 | Selects a font by name with an optional size. |
| `setMaterial(EgpObject, string)` | void | 128 | Selects a built-in material by name and disconnects any screen texture. |
| `setMaterialFromScreen(EgpObject, Entity)` | void | 128 | Uses another eligible screen with the same owner as the texture source. |
| `setOrder(EgpObject, float)` | void | 128 | Moves this object to the specified drawing position. |
| `setOrderAbove(EgpObject, EgpObject)` | void | 128 | Draws this object above the referenced object. |
| `setOrderBelow(EgpObject, EgpObject)` | void | 128 | Draws this object below the referenced object. |
| `setPos(EgpObject, float, float)` | void | 128 | Sets the object's position or a tracker's 3D point. |
| `setPos(EgpObject, float, float, float)` | void | 128 | Sets X, Y and rotation in degrees. |
| `setPos(EgpObject, float, float, float, float)` | void | 128 | Sets X, Y, width and height. |
| `setPos(EgpObject, Vector2)` | void | 128 | Sets the object's position or a tracker's 3D point. |
| `setPos(EgpObject, Vector3)` | void | 128 | Sets the object's position or a tracker's 3D point. |
| `setSize(EgpObject, float)` | void | 128 | Sets the stroke width, font size or wedge gap angle, depending on the object. |
| `setSize(EgpObject, float, float)` | void | 128 | Sets the object's two-dimensional size. |
| `setSize(EgpObject, Vector2)` | void | 128 | Sets the object's two-dimensional size. |
| `setText(EgpObject, string)` | void | 128 | Replaces an object's text, up to 256 characters. |
| `setText(EgpObject, string, string, float)` | void | 128 | Replaces text and sets the font name and size. |
| `setVertices(EgpObject, Array)` | void | 128 | Replaces the points of a polygon or line strip. |
| `setVertices(EgpObject, Vector2, Vector2)` | void | 128 | Replaces the points of a polygon or line strip. |
| `setVertices(EgpObject, Vector2, Vector2, Vector2)` | void | 128 | Replaces the points of a polygon or line strip. |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2)` | void | 128 | Replaces the points of a polygon or line strip. |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 128 | Replaces the points of a polygon or line strip. |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 128 | Replaces the points of a polygon or line strip. |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 128 | Replaces the points of a polygon or line strip. |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 128 | Replaces the points of a polygon or line strip. |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 128 | Replaces the points of a polygon or line strip. |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 128 | Replaces the points of a polygon or line strip. |
| `toString(EgpObject)` | string | 128 | Formats an object as its type and bracketed ID. |
| `trackerParent(EgpObject)` | Entity | 128 | Returns the entity followed by the tracker. |
| `trackerParent(EgpObject, Entity)` | void | 128 | Attaches a 3D tracker to an entity. |
| `unparent(EgpObject)` | void | 128 | Detaches an object from its parent or tracking target. |

## Math

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `abs(float)` | float | 8 | Returns the magnitude of a number. |
| `acos(float)` | float | 8 | Returns the inverse cosine in degrees. |
| `acosr(float)` | float | 8 | Returns the inverse cosine in radians. |
| `asin(float)` | float | 8 | Returns the inverse sine in degrees. |
| `asinr(float)` | float | 8 | Returns the inverse sine in radians. |
| `atan(float)` | float | 8 | Returns the inverse tangent in degrees. |
| `atan(float, float)` | float | 8 | Returns the signed angle in degrees from the Y and X components, in that order. |
| `atan2(float, float)` | float | 8 | Returns the signed angle in degrees from the Y and X components, in that order. |
| `atan2r(float, float)` | float | 8 | Returns the signed angle in radians from the Y and X components, in that order. |
| `atanr(float)` | float | 8 | Returns the inverse tangent in radians. |
| `atanr(float, float)` | float | 8 | Returns the signed angle in radians from the Y and X components, in that order. |
| `cbrt(float)` | float | 8 | Returns the real cube root, including for negative numbers. |
| `ceil(float)` | float | 8 | Rounds up, optionally to a given number of decimal places. |
| `ceil(float, float)` | float | 8 | Rounds up, optionally to a given number of decimal places. |
| `ceiling(float)` | float | 8 | Rounds up, optionally to a given number of decimal places. |
| `clamp(float, float, float)` | float | 8 | Limits the first number to the range between the other two. |
| `cos(float)` | float | 1 | Returns the cosine of an angle in degrees. |
| `cosh(float)` | float | 8 | Returns the hyperbolic cosine after converting degrees to radians. |
| `coshr(float)` | float | 8 | Returns the hyperbolic cosine of the input. |
| `cosr(float)` | float | 1 | Returns the cosine of an angle in radians. |
| `cot(float)` | float | 8 | Returns the cotangent of an angle in degrees. |
| `coth(float)` | float | 8 | Returns the hyperbolic cotangent after converting degrees to radians. |
| `cothr(float)` | float | 8 | Returns the hyperbolic cotangent of the input. |
| `cotr(float)` | float | 8 | Returns the cotangent of an angle in radians. |
| `csc(float)` | float | 8 | Returns the cosecant of an angle in degrees. |
| `csch(float)` | float | 8 | Returns the hyperbolic cosecant after converting degrees to radians. |
| `cschr(float)` | float | 8 | Returns the hyperbolic cosecant of the input. |
| `cscr(float)` | float | 8 | Returns the cosecant of an angle in radians. |
| `e()` | float | 8 | Returns Euler's number, the base of natural logarithms. |
| `exp(float)` | float | 8 | Raises Euler's number to the given power. |
| `factorial(float)` | float | 8 | Multiplies the integers from 1 to the input. Returns 0 outside 0 through 34. |
| `finite(float)` | float | 8 | Checks whether the number is finite. |
| `floor(float)` | float | 8 | Rounds down, optionally to a given number of decimal places. |
| `floor(float, float)` | float | 8 | Rounds down, optionally to a given number of decimal places. |
| `frac(float)` | float | 8 | Returns the signed fractional part of a number. |
| `inrange(float, float, float)` | float | 8 | Checks whether the value lies between the lower and upper bounds, inclusive. |
| `int(float)` | float | 8 | Truncates a number toward zero. |
| `isFinite(float)` | float | 8 | Checks whether the number is finite. |
| `isinf(float)` | float | 8 | Checks for any nonfinite value. Chip numbers are normally sanitized. |
| `isnan(float)` | float | 8 | Checks for any nonfinite value. Chip numbers are normally sanitized. |
| `lerp(float, float, float)` | float | 8 | Interpolates from the second number to the third using the first as the fraction. |
| `ln(float)` | float | 8 | Returns the natural logarithm or the logarithm in the supplied base. |
| `log(float)` | float | 8 | Returns the natural logarithm or the logarithm in the supplied base. |
| `log(float, float)` | float | 8 | Returns the natural logarithm or the logarithm in the supplied base. |
| `log10(float)` | float | 8 | Returns the base-10 logarithm. |
| `log2(float)` | float | 8 | Returns the base-2 logarithm. |
| `Math.Acos(float)` | float | 8 | Returns the inverse cosine in radians. |
| `Math.Asin(float)` | float | 8 | Returns the inverse sine in radians. |
| `Math.Atan(float)` | float | 8 | Returns the inverse tangent in radians. |
| `Math.Atan2(float, float)` | float | 8 | Returns the signed angle in radians from the Y and X components, in that order. |
| `Math.Cos(float)` | float | 1 | Returns the cosine of an angle in radians. |
| `Math.Cosh(float)` | float | 8 | Returns the hyperbolic cosine of the input. |
| `Math.Lerp(float, float, float)` | float | 8 | Interpolates from the first number to the second using the third as the fraction. |
| `Math.Sin(float)` | float | 1 | Returns the sine of an angle in radians. |
| `Math.Sinh(float)` | float | 8 | Returns the hyperbolic sine of the input. |
| `Math.Tan(float)` | float | 8 | Returns the tangent of an angle in radians. |
| `Math.Tanh(float)` | float | 8 | Returns the hyperbolic tangent of the input. |
| `max(float, float)` | float | 8 | Returns the largest argument. |
| `max(float, float, float)` | float | 8 | Returns the largest argument. |
| `max(float, float, float, float)` | float | 8 | Returns the largest argument. |
| `min(float, float)` | float | 8 | Returns the smallest argument. |
| `min(float, float, float)` | float | 8 | Returns the smallest argument. |
| `min(float, float, float, float)` | float | 8 | Returns the smallest argument. |
| `mix(float, float, float)` | float | 8 | Interpolates from the second number to the third using the first as the fraction. |
| `mod(float, float)` | float | 8 | Returns the remainder after division. |
| `pi()` | float | 8 | Returns the ratio of a circle's circumference to its diameter. |
| `pow(float, float)` | float | 8 | Raises the first number to the power of the second. |
| `randint(float)` | float | 8 | Returns a random integer between inclusive bounds. One bound starts the range at 0. |
| `randint(float, float)` | float | 8 | Returns a random integer between inclusive bounds. One bound starts the range at 0. |
| `random()` | float | 8 | Returns a random number from 0 to 1, from 0 to one bound or between two bounds. |
| `random(float)` | float | 8 | Returns a random number from 0 to 1, from 0 to one bound or between two bounds. |
| `random(float, float)` | float | 8 | Returns a random number from 0 to 1, from 0 to one bound or between two bounds. |
| `remap(float, float, float, float, float)` | float | 8 | Maps a value from the first pair of bounds to the second pair. |
| `root(float, float)` | float | 8 | Returns the specified root of the first number. |
| `round(float)` | float | 8 | Rounds to the nearest value, with ties away from zero. The optional second argument sets decimal places. |
| `round(float, float)` | float | 8 | Rounds to the nearest value, with ties away from zero. The optional second argument sets decimal places. |
| `sec(float)` | float | 8 | Returns the secant of an angle in degrees. |
| `sech(float)` | float | 8 | Returns the hyperbolic secant after converting degrees to radians. |
| `sechr(float)` | float | 8 | Returns the hyperbolic secant of the input. |
| `secr(float)` | float | 8 | Returns the secant of an angle in radians. |
| `sign(float)` | float | 8 | Returns -1, 0 or 1 for a negative, zero or positive input. |
| `sin(float)` | float | 1 | Returns the sine of an angle in degrees. |
| `sinh(float)` | float | 8 | Returns the hyperbolic sine after converting degrees to radians. |
| `sinhr(float)` | float | 8 | Returns the hyperbolic sine of the input. |
| `sinr(float)` | float | 1 | Returns the sine of an angle in radians. |
| `sqrt(float)` | float | 8 | Returns the square root. |
| `tan(float)` | float | 8 | Returns the tangent of an angle in degrees. |
| `tanh(float)` | float | 8 | Returns the hyperbolic tangent after converting degrees to radians. |
| `tanhr(float)` | float | 8 | Returns the hyperbolic tangent of the input. |
| `tanr(float)` | float | 8 | Returns the tangent of an angle in radians. |
| `toDeg(float)` | float | 8 | Converts radians to degrees. |
| `toRad(float)` | float | 8 | Converts degrees to radians. |
| `trunc(float)` | float | 8 | Truncates a number toward zero. |
| `wrap(float, float)` | float | 8 | Wraps a value around zero with the given period. |

## NPC

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `npcFace(Entity, Vector3)` | float | 512 | Requests that an eligible NPC look at a world position. |
| `npcGoRun(Entity, Vector3)` | float | 512 | Requests that an eligible NPC run to a world position. |
| `npcGoWalk(Entity, Vector3)` | float | 512 | Requests that an eligible NPC walk to a world position. |
| `npcStop(Entity)` | float | 192 | Stops the NPC movement request. |

## Physics

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `applyAngForce(Angles)` | float | 160 | Applies torque to the body, defaulting to the chip. |
| `applyAngForce(Entity, Angles)` | float | 160 | Applies torque to the body, defaulting to the chip. |
| `applyAngForce(Entity, Vector3)` | float | 160 | Applies torque to the body, defaulting to the chip. |
| `applyForce(Entity, Vector3)` | float | 160 | Applies a world force to the body, defaulting to the chip. |
| `applyForce(Vector3)` | float | 160 | Applies a world force to the body, defaulting to the chip. |
| `applyOffsetForce(Entity, Vector3, Vector3)` | float | 160 | Applies a force at the given world position. Omit the entity to target the chip. |
| `applyOffsetForce(Vector3, Vector3)` | float | 160 | Applies a force at the given world position. Omit the entity to target the chip. |
| `applyTorque(Entity, Vector3)` | float | 160 | Applies torque to the body, defaulting to the chip. |
| `applyTorque(Vector3)` | float | 160 | Applies torque to the body, defaulting to the chip. |
| `axis(Entity, Entity)` | float | 960 | Creates a hinge joint between two eligible bodies. |
| `ballsocket(Entity, Entity)` | float | 960 | Creates a ball joint between two eligible bodies. |
| `constraintBreak(Entity, Entity)` | float | 240 | Removes the chip-managed joint between the two entities. |
| `getConstraints(Entity)` | Array | 160 | Lists the entire group joined by physical constraints, excluding this entity. |
| `hasConstraints(Entity)` | float | 8 | Counts direct constraints, optionally by type such as Weld or Axis. |
| `hasConstraints(Entity, string)` | float | 40 | Counts direct constraints, optionally by type such as Weld or Axis. |
| `isConstrained(Entity)` | float | 8 | Returns 1 if the entity has any direct constraints. |
| `isConstrainedTo(Entity)` | Entity | 40 | Returns a directly connected entity. Filter by constraint type or choose an index starting at 1. |
| `isConstrainedTo(Entity, Entity)` | float | 240 | Returns 1 if a joint connects these two entities directly. |
| `isConstrainedTo(Entity, float)` | Entity | 40 | Returns a directly connected entity. Filter by constraint type or choose an index starting at 1. |
| `isConstrainedTo(Entity, string)` | Entity | 40 | Returns a directly connected entity. Filter by constraint type or choose an index starting at 1. |
| `isConstrainedTo(Entity, string, float)` | Entity | 40 | Returns a directly connected entity. Filter by constraint type or choose an index starting at 1. |
| `isWeldedTo(Entity)` | Entity | 40 | Returns the first welded neighbour or the one at a given index, starting at 1. |
| `isWeldedTo(Entity, float)` | Entity | 40 | Returns the first welded neighbour or the one at a given index, starting at 1. |
| `propDrag(Entity, float)` | float | 160 | Sets linear damping between 0 and 100. |
| `propDraw(Entity, float)` | float | 160 | Shows the model for nonzero values. Use 0 to hide it. |
| `propFreeze(Entity, float)` | float | 160 | Disables body motion for nonzero values. Use 0 to unfreeze. |
| `propGravity(Entity, float)` | float | 160 | Enables gravity for nonzero values. |
| `propSetAngVelocity(Entity, Vector3)` | float | 160 | Sets angular velocity in degrees per second, capped at 1800. |
| `propSetAngVelocityInstant(Entity, Vector3)` | float | 160 | Sets angular velocity in degrees per second, capped at 1800. |
| `propSetVelocity(Entity, Vector3)` | float | 160 | Sets linear velocity, capped at 2000 units per second. |
| `propSetVelocityInstant(Entity, Vector3)` | float | 160 | Sets linear velocity, capped at 2000 units per second. |
| `propSleep(Entity, float)` | float | 160 | Puts the body to sleep for nonzero values. Use 0 to wake it. |
| `rope(Entity, Entity)` | float | 960 | Connects two eligible bodies with a distance joint. |
| `setAlpha(Entity, float)` | float | 160 | Sets model opacity from 0 to 255. |
| `setAng(Entity, Angles)` | float | 160 | Sets the world rotation of the body. |
| `setAngVelocity(Entity, Vector3)` | float | 160 | Sets angular velocity in degrees per second, capped at 1800. |
| `setAngVelocityInstant(Entity, Vector3)` | float | 160 | Sets angular velocity in degrees per second, capped at 1800. |
| `setColor(Entity, float, float, float)` | float | 160 | Sets model RGB tint and optional alpha from 0 to 255. Omit the entity to tint the chip. |
| `setColor(Entity, float, float, float, float)` | float | 160 | Sets model RGB tint and optional alpha from 0 to 255. Omit the entity to tint the chip. |
| `setColor(Entity, Vector3)` | float | 160 | Sets model RGB tint and optional alpha from 0 to 255. Omit the entity to tint the chip. |
| `setColor(Entity, Vector3, float)` | float | 160 | Sets model RGB tint and optional alpha from 0 to 255. Omit the entity to tint the chip. |
| `setColor(Entity, Vector4)` | float | 160 | Sets model RGB tint and optional alpha from 0 to 255. Omit the entity to tint the chip. |
| `setColor(float, float, float)` | float | 160 | Sets model RGB tint and optional alpha from 0 to 255. Omit the entity to tint the chip. |
| `setDrag(Entity, float)` | float | 160 | Sets linear damping between 0 and 100. |
| `setLocalAng(Entity, Angles)` | float | 160 | Sets the body rotation relative to its parent. |
| `setLocalPos(Entity, Vector3)` | float | 160 | Moves the body relative to its parent. |
| `setMass(Entity, float)` | float | 160 | Overrides body mass from 0.1 to 10000. Omit the entity to target the chip. |
| `setMass(float)` | float | 160 | Overrides body mass from 0.1 to 10000. Omit the entity to target the chip. |
| `setPos(Entity, Vector3)` | float | 160 | Moves the body to a nearby world position. |
| `setVelocity(Entity, Vector3)` | float | 160 | Sets linear velocity, capped at 2000 units per second. |
| `setVelocityInstant(Entity, Vector3)` | float | 160 | Sets linear velocity, capped at 2000 units per second. |
| `weld(Entity, Entity)` | float | 960 | Creates a fixed joint between two eligible bodies. |

## Player

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `deathClk()` | float | 8 | Returns 1 during OnDeath. |
| `lastDeathAttacker()` | Entity | 8 | Returns the instigator of the most recent player death. |
| `lastDeathInflictor()` | Entity | 8 | Returns the weapon involved in the most recent player death. |
| `lastDeathTime()` | float | 8 | Returns the game time of the last player death in seconds. |
| `lastDeathVictim()` | Entity | 8 | Returns the player who most recently died. |
| `lastSpawnedPlayer()` | Entity | 8 | Returns the player in the most recent spawn event. |
| `lastSpawnTime()` | float | 8 | Returns the game time of the last spawn in seconds. |
| `spawnClk()` | float | 8 | Returns 1 during OnSpawn. |

## Server

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `gamemode()` | string | 8 | Returns the Sandbox game identifier. |
| `gravity()` | float | 8 | Returns the magnitude of the scene's gravity. |
| `hostname()` | string | 8 | Returns the server name. |
| `isDedicated()` | float | 8 | Checks whether this is a dedicated server. |
| `isSinglePlayer()` | float | 8 | Checks whether networking is inactive. |
| `keyAttack1(Entity)` | float | 8 | Checks whether the creator holds primary attack. |
| `keyAttack2(Entity)` | float | 8 | Checks whether the creator holds secondary attack. |
| `keyBack(Entity)` | float | 8 | Checks whether the creator holds backward. |
| `keyDuck(Entity)` | float | 8 | Checks whether the creator holds crouch. |
| `keyForward(Entity)` | float | 8 | Checks whether the creator holds forward. |
| `keyJump(Entity)` | float | 8 | Checks whether the creator holds jump. |
| `keyLeft(Entity)` | float | 8 | Checks whether the creator holds left. |
| `keyPressed(Entity, string)` | float | 8 | Checks a named action held by the chip creator. |
| `keyReload(Entity)` | float | 8 | Checks whether the creator holds reload. |
| `keyRight(Entity)` | float | 8 | Checks whether the creator holds right. |
| `keySprint(Entity)` | float | 8 | Checks whether the creator holds run. |
| `keyUse(Entity)` | float | 8 | Checks whether the creator holds use. |
| `keyWalk(Entity)` | float | 8 | Checks whether the creator holds walk. |
| `map()` | string | 8 | Returns the current map name. |
| `maxPlayers()` | float | 8 | Returns the server's connection limit. |
| `numPlayers()` | float | 8 | Counts current player connections. |
| `players()` | Array | 256 | Lists player entities in the scene. |

## Signal

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `gDelete(string)` | void | 8 | Removes a shared key from the default or specified group. |
| `gDelete(string, string)` | void | 8 | Removes a shared key from the default or specified group. |
| `gDeleteAll()` | void | 8 | Deletes all variables in the default or specified group. |
| `gDeleteAll(string)` | void | 8 | Deletes all variables in the default or specified group. |
| `gGetAngles(string)` | Angles | 40 | Reads a value of type Angles from a shared key. An optional leading group overrides the default. |
| `gGetAngles(string, string)` | Angles | 40 | Reads a value of type Angles from a shared key. An optional leading group overrides the default. |
| `gGetComplex(string)` | Complex | 40 | Reads a value of type Complex from a shared key. An optional leading group overrides the default. |
| `gGetComplex(string, string)` | Complex | 40 | Reads a value of type Complex from a shared key. An optional leading group overrides the default. |
| `gGetEntity(string)` | Entity | 40 | Reads a value of type Entity from a shared key. An optional leading group overrides the default. |
| `gGetEntity(string, string)` | Entity | 40 | Reads a value of type Entity from a shared key. An optional leading group overrides the default. |
| `gGetGroup()` | string | 8 | Returns the default shared-variable group. |
| `gGetMatrix(string)` | Matrix | 40 | Reads a value of type Matrix from a shared key. An optional leading group overrides the default. |
| `gGetMatrix(string, string)` | Matrix | 40 | Reads a value of type Matrix from a shared key. An optional leading group overrides the default. |
| `gGetNumber(string)` | float | 8 | Reads a value of type Number from a shared key. An optional leading group overrides the default. |
| `gGetNumber(string, string)` | float | 40 | Reads a value of type Number from a shared key. An optional leading group overrides the default. |
| `gGetQuaternion(string)` | Quaternion | 40 | Reads a value of type Quaternion from a shared key. An optional leading group overrides the default. |
| `gGetQuaternion(string, string)` | Quaternion | 40 | Reads a value of type Quaternion from a shared key. An optional leading group overrides the default. |
| `gGetRanger(string)` | Ranger | 40 | Reads a value of type Ranger from a shared key. An optional leading group overrides the default. |
| `gGetRanger(string, string)` | Ranger | 40 | Reads a value of type Ranger from a shared key. An optional leading group overrides the default. |
| `gGetString(string)` | string | 8 | Reads a value of type string from a shared key. An optional leading group overrides the default. |
| `gGetstring(string, string)` | string | 40 | Reads a value of type string from a shared key. An optional leading group overrides the default. |
| `gGetVector(string)` | Vector3 | 8 | Reads a value of type Vector from a shared key. An optional leading group overrides the default. |
| `gGetVector(string, string)` | Vector3 | 40 | Reads a value of type Vector from a shared key. An optional leading group overrides the default. |
| `gGetVector2(string)` | Vector2 | 40 | Reads a value of type Vector2 from a shared key. An optional leading group overrides the default. |
| `gGetVector2(string, string)` | Vector2 | 40 | Reads a value of type Vector2 from a shared key. An optional leading group overrides the default. |
| `gGetVector4(string)` | Vector4 | 40 | Reads a value of type Vector4 from a shared key. An optional leading group overrides the default. |
| `gGetVector4(string, string)` | Vector4 | 40 | Reads a value of type Vector4 from a shared key. An optional leading group overrides the default. |
| `gGetWirelink(string)` | Wirelink | 40 | Reads a value of type Wirelink from a shared key. An optional leading group overrides the default. |
| `gGetWirelink(string, string)` | Wirelink | 40 | Reads a value of type Wirelink from a shared key. An optional leading group overrides the default. |
| `gRemoveAll()` | void | 8 | Deletes all variables in the default or specified group. |
| `gResetGroup()` | void | 8 | Resets the shared-variable group name to empty text. |
| `gSetAngles(string, Angles)` | void | 40 | Stores a value of type Angles under a shared key. An optional leading group overrides the default. |
| `gSetAngles(string, string, Angles)` | void | 40 | Stores a value of type Angles under a shared key. An optional leading group overrides the default. |
| `gSetComplex(string, Complex)` | void | 40 | Stores a value of type Complex under a shared key. An optional leading group overrides the default. |
| `gSetComplex(string, string, Complex)` | void | 40 | Stores a value of type Complex under a shared key. An optional leading group overrides the default. |
| `gSetEntity(string, Entity)` | void | 40 | Stores a value of type Entity under a shared key. An optional leading group overrides the default. |
| `gSetEntity(string, string, Entity)` | void | 40 | Stores a value of type Entity under a shared key. An optional leading group overrides the default. |
| `gSetGroup(string)` | void | 8 | Selects the default group for shared variables. |
| `gSetMatrix(string, Matrix)` | void | 40 | Stores a value of type Matrix under a shared key. An optional leading group overrides the default. |
| `gSetMatrix(string, string, Matrix)` | void | 40 | Stores a value of type Matrix under a shared key. An optional leading group overrides the default. |
| `gSetNumber(string, float)` | void | 8 | Stores a value of type Number under a shared key. An optional leading group overrides the default. |
| `gSetNumber(string, string, float)` | void | 40 | Stores a value of type Number under a shared key. An optional leading group overrides the default. |
| `gSetQuaternion(string, Quaternion)` | void | 40 | Stores a value of type Quaternion under a shared key. An optional leading group overrides the default. |
| `gSetQuaternion(string, string, Quaternion)` | void | 40 | Stores a value of type Quaternion under a shared key. An optional leading group overrides the default. |
| `gSetRanger(string, Ranger)` | void | 40 | Stores a value of type Ranger under a shared key. An optional leading group overrides the default. |
| `gSetRanger(string, string, Ranger)` | void | 40 | Stores a value of type Ranger under a shared key. An optional leading group overrides the default. |
| `gSetString(string, string)` | void | 8 | Stores a value of type string under a shared key. An optional leading group overrides the default. |
| `gSetstring(string, string, string)` | void | 40 | Stores a value of type string under a shared key. An optional leading group overrides the default. |
| `gSetVector(string, string, Vector3)` | void | 40 | Stores a value of type Vector under a shared key. An optional leading group overrides the default. |
| `gSetVector(string, Vector3)` | void | 8 | Stores a value of type Vector under a shared key. An optional leading group overrides the default. |
| `gSetVector2(string, string, Vector2)` | void | 40 | Stores a value of type Vector2 under a shared key. An optional leading group overrides the default. |
| `gSetVector2(string, Vector2)` | void | 40 | Stores a value of type Vector2 under a shared key. An optional leading group overrides the default. |
| `gSetVector4(string, string, Vector4)` | void | 40 | Stores a value of type Vector4 under a shared key. An optional leading group overrides the default. |
| `gSetVector4(string, Vector4)` | void | 40 | Stores a value of type Vector4 under a shared key. An optional leading group overrides the default. |
| `gSetWirelink(string, string, Wirelink)` | void | 40 | Stores a value of type Wirelink under a shared key. An optional leading group overrides the default. |
| `gSetWirelink(string, Wirelink)` | void | 40 | Stores a value of type Wirelink under a shared key. An optional leading group overrides the default. |
| `signalClk()` | float | 8 | Checks for OnSignal, optionally matching the signal name. |
| `signalClk(string)` | float | 8 | Checks for OnSignal, optionally matching the signal name. |
| `signalGetGroup()` | string | 8 | Returns the current numeric signal group. |
| `signalGroup()` | string | 8 | Returns the current numeric signal group. |
| `signalName()` | string | 8 | Returns the current numeric signal name during OnSignal. |
| `signalSend(string, float)` | void | 400 | Sends a named number to other chips in this signal group with the same owner. |
| `signalSendDirect(Entity, string, float)` | void | 160 | Sends the target chip a named number. Both chips must share an owner. |
| `signalSendDirect(string, Entity)` | void | 160 | Sends a named signal with value zero to the target chip. |
| `signalSender()` | Entity | 8 | Returns the entity that sent the signal. |
| `signalSetGroup(string)` | void | 8 | Selects the group used to send and receive numeric broadcasts. |

## Sound

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `soundPitch(float, float)` | void | 8 | Changes the pitch of a playing slot. |
| `soundPlay(float, float, string)` | void | 384 | Plays an allowed sound in slot 0 to 3 for the given seconds. A nonpositive duration uses five seconds. |
| `soundPlaying(float)` | float | 8 | Checks whether the sound slot still has time remaining. |
| `soundPurge()` | void | 8 | Stops all four sound slots. |
| `soundStop(float)` | void | 8 | Stops the sound in a slot. |
| `soundVolume(float, float)` | void | 8 | Changes the volume of a playing slot. |

## Spawn

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `holoAlpha(float, float)` | void | 8 | Sets hologram opacity from 0 to 255. |
| `holoAmount()` | float | 8 | Counts this chip's active holograms. |
| `holoAng(float)` | Angles | 8 | Reads or sets the hologram's world rotation. |
| `holoAng(float, Angles)` | void | 8 | Reads or sets the hologram's world rotation. |
| `holoCanCreate()` | float | 8 | Checks for a free slot and an expired spawn cooldown. |
| `holoColor(float)` | Vector3 | 8 | Reads RGB tint or sets RGB and optional opacity from 0 to 255. |
| `holoColor(float, Vector3)` | void | 64 | Reads RGB tint or sets RGB and optional opacity from 0 to 255. |
| `holoColor(float, Vector3, float)` | void | 64 | Reads RGB tint or sets RGB and optional opacity from 0 to 255. |
| `holoColor(float, Vector4)` | void | 8 | Reads RGB tint or sets RGB and optional opacity from 0 to 255. |
| `holoCreate(float)` | Entity | 1600 | Creates or retrieves a hologram by one-based slot. Optional values set position, scale, angles, color and model. |
| `holoCreate(float, Vector3)` | Entity | 1600 | Creates or retrieves a hologram by one-based slot. Optional values set position, scale, angles, color and model. |
| `holoCreate(float, Vector3, Vector3)` | Entity | 1600 | Creates or retrieves a hologram by one-based slot. Optional values set position, scale, angles, color and model. |
| `holoCreate(float, Vector3, Vector3, Angles)` | Entity | 1600 | Creates or retrieves a hologram by one-based slot. Optional values set position, scale, angles, color and model. |
| `holoCreate(float, Vector3, Vector3, Angles, Vector3)` | Entity | 1600 | Creates or retrieves a hologram by one-based slot. Optional values set position, scale, angles, color and model. |
| `holoCreate(float, Vector3, Vector3, Angles, Vector3, string)` | Entity | 1600 | Creates or retrieves a hologram by one-based slot. Optional values set position, scale, angles, color and model. |
| `holoCreate(float, Vector3, Vector3, Angles, Vector4)` | Entity | 1600 | Creates or retrieves a hologram by one-based slot. Optional values set position, scale, angles, color and model. |
| `holoCreate(float, Vector3, Vector3, Angles, Vector4, string)` | Entity | 1600 | Creates or retrieves a hologram by one-based slot. Optional values set position, scale, angles, color and model. |
| `holoDelete(float)` | void | 256 | Removes the hologram in a given slot. |
| `holoDeleteAll()` | void | 1600 | Removes all holograms created by this chip. |
| `holoEntity(float)` | Entity | 8 | Returns the hologram entity for a slot. |
| `holoLocalAng(float)` | Angles | 8 | Reads or sets the hologram's rotation relative to its parent. |
| `holoLocalAng(float, Angles)` | void | 8 | Reads or sets the hologram's rotation relative to its parent. |
| `holoLocalPos(float)` | Vector3 | 8 | Reads or sets the hologram's position relative to its parent. |
| `holoLocalPos(float, Vector3)` | void | 64 | Reads or sets the hologram's position relative to its parent. |
| `holoMaxAmount()` | float | 8 | Returns the chip's hologram slot limit. |
| `holoModel(float)` | string | 8 | Reads the hologram model or selects a cube or sphere. |
| `holoModel(float, string)` | void | 96 | Reads the hologram model or selects a cube or sphere. |
| `holoModelList()` | Array | 8 | Lists available hologram models. |
| `holoParent(float, Entity)` | void | 8 | Attaches the hologram to another hologram slot or entity. |
| `holoParent(float, float)` | void | 64 | Attaches the hologram to another hologram slot or entity. |
| `holoPos(float)` | Vector3 | 8 | Reads or sets the hologram's world position. |
| `holoPos(float, Vector3)` | void | 64 | Reads or sets the hologram's world position. |
| `holoRemainingSpawns()` | float | 8 | Counts free hologram slots. |
| `holoReset(float)` | void | 64 | Restores a hologram's transform and appearance defaults. |
| `holoScale(float)` | Vector3 | 8 | Reads or sets the hologram's per-axis scale factors. |
| `holoScale(float, Vector3)` | void | 64 | Reads or sets the hologram's per-axis scale factors. |
| `holoScaleUnits(float)` | Vector3 | 8 | Reads or sets hologram dimensions in world units. |
| `holoScaleUnits(float, Vector3)` | void | 64 | Reads or sets hologram dimensions in world units. |
| `holoUnparent(float)` | void | 8 | Detaches the hologram from its parent. |
| `holoVisible(float, float)` | void | 8 | Shows the hologram for nonzero values or hides it for 0. |
| `propCanCreate()` | float | 8 | Checks the spawn cooldown and the limit of eight props. |
| `propDelete(Entity)` | float | 480 | Removes a prop created by this chip and reports success. |
| `propDeleteAll()` | void | 1600 | Removes all props created by this chip. |
| `propSpawn(string, Vector3, Angles, float)` | Entity | 2400 | Creates a cube or sphere at a position and orientation. A nonzero last argument freezes it. |

## Storage

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `fileAppend(string, string)` | float | 640 | Queues text to append to a chip-local file. Returns 1 if queued. |
| `fileCanList()` | float | 8 | Checks whether the chip can queue a file request now. |
| `fileCanLoad()` | float | 8 | Checks whether the chip can queue a file request now. |
| `fileCanWrite()` | float | 8 | Checks whether the chip can queue a file request now. |
| `fileClk()` | float | 8 | Checks for OnFile, optionally matching the name. |
| `fileClk(string)` | float | 8 | Checks for OnFile, optionally matching the name. |
| `fileList(string)` | float | 320 | Queues a listing of names starting with the prefix. Use empty text for all files. |
| `fileListClk()` | float | 8 | Checks for OnFileList, optionally matching the prefix. |
| `fileListClk(string)` | float | 8 | Checks for OnFileList, optionally matching the prefix. |
| `fileListQueued()` | float | 8 | Checks whether a listing is pending. |
| `fileListTable()` | Table | 160 | Returns a table of names from the last listing. |
| `fileLoad(string)` | float | 320 | Queues a chip-local file read. Check the return value for acceptance and read the result in OnFile. |
| `fileLoading()` | float | 8 | Checks whether a file read is pending. |
| `fileLoadingList()` | float | 8 | Checks whether a listing is pending. |
| `fileLoadQueued()` | float | 8 | Checks whether a file read is pending. |
| `fileMaxSize()` | float | 8 | Returns the maximum characters per chip file. |
| `fileName()` | string | 8 | Returns the last requested file name or prefix. |
| `fileRead()` | string | 8 | Returns text from the last completed load. |
| `fileReadList()` | Array | 160 | Returns an array of names from the last listing. |
| `fileStatus()` | float | 8 | Returns 0 while pending, 1 on success, -1 if missing or -2 if full. |
| `fileWrite(string, string)` | float | 640 | Queues text to create or overwrite a chip-local file. Returns 1 if queued. |
| `fileWriteQueued()` | float | 8 | Checks whether a write or append is pending. |
| `runOnFile(float)` | void | 8 | Enables OnFile and OnFileList notifications for nonzero values. Use 0 to suppress them. |

## Text

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `contains(string, string)` | float | 40 | Checks whether the first string contains the second. |
| `convertUnit(string, string, float)` | float | 8 | Converts a value from the first unit to the second. Unknown units return -1. |
| `endsWith(string, string)` | float | 40 | Checks whether the text ends with the given suffix. |
| `explode(string, string)` | Array | 96 | Splits the text at the given separator and returns an array of strings. |
| `find(string, string)` | float | 40 | Returns the first one-based match or 0 if absent. An optional start position skips earlier matches. |
| `find(string, string, float)` | float | 40 | Returns the first one-based match or 0 if absent. An optional start position skips earlier matches. |
| `fromUnit(string, float)` | float | 8 | Converts a value from the named unit to engine units. |
| `index(string, float)` | float | 8 | Reads a Unicode code point at a one-based UTF-16 position, defaulting to the first. |
| `indexOf(string, string)` | float | 40 | Returns the first zero-based match or -1 if absent. An optional start position skips earlier matches. |
| `indexOf(string, string, float)` | float | 40 | Returns the first zero-based match or -1 if absent. An optional start position skips earlier matches. |
| `jsonDecode(string)` | Table | 480 | Parses a flat JSON object into a table. Check jsonError() for failures. |
| `jsonDecodeArray(string)` | Array | 480 | Parses a flat JSON array. Check jsonError() for failures. |
| `jsonDecodeTable(string)` | Table | 480 | Parses a flat JSON object into a table. Check jsonError() for failures. |
| `jsonEncode(Array)` | string | 320 | Serializes a flat array or table as JSON text. |
| `jsonEncode(Table)` | string | 320 | Serializes a flat array or table as JSON text. |
| `jsonError()` | string | 8 | Returns the last JSON error or empty text on success. |
| `left(string, float)` | string | 40 | Takes the given number of characters from the beginning. |
| `length(string)` | float | 8 | Counts UTF-16 code units in the string. |
| `lower(string)` | string | 40 | Converts the string to lowercase. |
| `repeat(string, float)` | string | 40 | Repeats a string the given number of times. |
| `replace(string, string, string)` | string | 96 | Replaces occurrences of the second string with the third. |
| `reverse(string)` | string | 40 | Reverses the order of UTF-16 code units. |
| `right(string, float)` | string | 40 | Takes the given number of characters from the end. |
| `split(string, string)` | Array | 96 | Splits the text at the given separator and returns an array of strings. |
| `startsWith(string, string)` | float | 40 | Checks whether the text begins with the given prefix. |
| `sub(string, float)` | string | 40 | Extracts from a one-based start through an optional inclusive end. Negative positions count from the end. |
| `sub(string, float, float)` | string | 40 | Extracts from a one-based start through an optional inclusive end. Negative positions count from the end. |
| `substring(string, float)` | string | 40 | Extracts from a zero-based start for an optional length. |
| `substring(string, float, float)` | string | 40 | Extracts from a zero-based start for an optional length. |
| `toByte(string)` | float | 8 | Reads the UTF-16 code unit at a one-based position, defaulting to the first. |
| `toByte(string, float)` | float | 8 | Reads the UTF-16 code unit at a one-based position, defaulting to the first. |
| `toChar(float)` | string | 8 | Builds a character from a number clamped to 0 through 55295. |
| `toLower(string)` | string | 40 | Converts the string to lowercase. |
| `toNumber(string)` | float | 8 | Parses a number or an integer in the given base from 2 to 36. Returns 0 on failure. |
| `toNumber(string, float)` | float | 8 | Parses a number or an integer in the given base from 2 to 36. Returns 0 on failure. |
| `toString(Angles)` | string | 8 | Formats a value for display. |
| `toString(Array)` | string | 8 | Formats a value for display. |
| `toString(Complex)` | string | 8 | Formats a value for display. |
| `toString(Entity)` | string | 8 | Formats a value for display. |
| `toString(float)` | string | 8 | Formats a value for display. |
| `toString(float, float)` | string | 8 | Formats an integer in a base from 2 to 36. |
| `toString(Matrix)` | string | 8 | Formats a value for display. |
| `toString(Quaternion)` | string | 8 | Formats a value for display. |
| `toString(Ranger)` | string | 8 | Formats a value for display. |
| `toString(string)` | string | 8 | Formats a value for display. |
| `toString(Table)` | string | 8 | Formats a value for display. |
| `toString(Vector2)` | string | 8 | Formats a value for display. |
| `toString(Vector3)` | string | 8 | Formats a value for display. |
| `toString(Vector4)` | string | 8 | Formats a value for display. |
| `toString(Wirelink)` | string | 8 | Formats a value for display. |
| `toUnicodeByte(string)` | float | 8 | Reads a Unicode code point at a one-based UTF-16 position, defaulting to the first. |
| `toUnicodeByte(string, float)` | float | 8 | Reads a Unicode code point at a one-based UTF-16 position, defaulting to the first. |
| `toUnicodeChar(float)` | string | 8 | Builds a string from a Unicode code point. Invalid codes yield empty text. |
| `toUnit(string, float)` | float | 8 | Converts a value from engine units to the named unit, such as m, mph or rad. |
| `toUpper(string)` | string | 40 | Converts the string to uppercase. |
| `trim(string)` | string | 40 | Strips whitespace from both ends. |
| `trimLeft(string)` | string | 40 | Strips leading whitespace. |
| `trimRight(string)` | string | 40 | Strips trailing whitespace. |
| `type(Angles)` | string | 8 | Returns the chip language type name of the value. |
| `type(Array)` | string | 8 | Returns the chip language type name of the value. |
| `type(Complex)` | string | 8 | Returns the chip language type name of the value. |
| `type(Entity)` | string | 8 | Returns the chip language type name of the value. |
| `type(float)` | string | 8 | Returns the chip language type name of the value. |
| `type(Matrix)` | string | 8 | Returns the chip language type name of the value. |
| `type(Quaternion)` | string | 8 | Returns the chip language type name of the value. |
| `type(Ranger)` | string | 8 | Returns the chip language type name of the value. |
| `type(string)` | string | 8 | Returns the chip language type name of the value. |
| `type(Table)` | string | 8 | Returns the chip language type name of the value. |
| `type(Vector2)` | string | 8 | Returns the chip language type name of the value. |
| `type(Vector3)` | string | 8 | Returns the chip language type name of the value. |
| `type(Vector4)` | string | 8 | Returns the chip language type name of the value. |
| `type(Wirelink)` | string | 8 | Returns the chip language type name of the value. |
| `unicodeLength(string)` | float | 8 | Counts Unicode code points, counting surrogate pairs once. |
| `upper(string)` | string | 40 | Converts the string to uppercase. |

## Time

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `clk()` | float | 8 | Checks for OnTimer, optionally for a specific timer name. |
| `clk(string)` | float | 8 | Checks for OnTimer, optionally for a specific timer name. |
| `clkName()` | string | 8 | Returns the timer name during OnTimer. |
| `getTimers()` | Array | 8 | Lists names of all current timers, including paused ones. |
| `interval(float)` | void | 8 | Runs OnInterval repeatedly at the given delay in milliseconds. Use 0 to stop. |
| `runOnTick(float)` | void | 8 | Enables OnTick for nonzero values. Pass 0 to stop ticking. |
| `stopAllTimers()` | void | 8 | Removes all named timers. |
| `stoptimer(string)` | void | 8 | Removes the named timer. |
| `timer(string, float)` | void | 8 | Starts a named one-shot timer in milliseconds. Handle it in OnTimer. |
| `timer(string, float, float)` | void | 8 | Starts or replaces a timer by name, delay in milliseconds and repetition count. Zero repeats forever. |
| `timerAdjust(string, float, float)` | void | 8 | Starts or replaces a timer by name, delay in milliseconds and repetition count. Zero repeats forever. |
| `timerExists(string)` | float | 8 | Checks whether a named timer exists, even if paused. |
| `timerGetDelay(string)` | float | 8 | Returns the timer's configured delay in milliseconds. |
| `timerGetReps(string)` | float | 8 | Returns the configured repetition count. |
| `timerPause(string)` | void | 8 | Pauses a timer and preserves its remaining time. |
| `timerRemove(string)` | void | 8 | Removes the named timer. |
| `timerRepsLeft(string)` | float | 8 | Returns the remaining repetition count. |
| `timerRestart(string)` | void | 8 | Restarts the countdown with the original repetition count. |
| `timerResume(string)` | void | 8 | Continues a paused countdown. |
| `timerSetDelay(string, float)` | void | 8 | Changes the named timer's delay in milliseconds and resets its countdown. |
| `timerSetReps(string, float)` | void | 8 | Sets the total and remaining repetitions. Zero repeats forever. |
| `timerStop(string)` | void | 8 | Removes the named timer. |
| `timerTimeLeft(string)` | float | 8 | Returns milliseconds until the timer next fires. |
| `timerToggle(string)` | void | 8 | Switches the timer between running and paused. |

## Trace

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `distance(Ranger)` | float | 8 | Returns distance traveled along the trace. |
| `entity(Ranger)` | Entity | 8 | Returns the entity hit by the trace. |
| `eyeTrace(Entity)` | Ranger | 320 | Traces along the entity's view direction. |
| `fraction(Ranger)` | float | 8 | Returns the fraction of the full trace traveled. |
| `hit(Ranger)` | float | 8 | Checks whether the trace hit anything. |
| `hitEntity(Ranger)` | Entity | 8 | Returns the entity hit by the trace. |
| `hitNormal(Ranger)` | Vector3 | 8 | Returns the surface normal at the hit. |
| `hitPos(Ranger)` | Vector3 | 8 | Returns the trace end position in world space. |
| `hitSky(Ranger)` | float | 8 | Checks whether the trace hit a sky surface. |
| `hitWorld(Ranger)` | float | 8 | Checks whether the trace hit world geometry. |
| `noranger()` | Ranger | 8 | Returns an empty trace result. |
| `pos(Ranger)` | Vector3 | 8 | Returns the trace end position in world space. |
| `position(Ranger)` | Vector3 | 8 | Returns the trace end position in world space. |
| `ranger(float)` | Ranger | 320 | Traces the given distance along the chip's up axis. |
| `rangerAngle(float, float, float)` | Ranger | 320 | Traces a distance along the chip's up axis after applying pitch and yaw. |
| `rangerAngleHull(float, float, float, Vector3)` | Ranger | 480 | Sweeps a box along the angled trace. The last vector sets the size. |
| `rangerFilter(Entity)` | void | 8 | Ignores this entity and its children on the next trace. |
| `rangerHitEntities(float)` | void | 8 | Includes dynamic and keyframed objects when enabled. |
| `rangerHull(float, Vector3)` | Ranger | 480 | Sweeps a box of the supplied size along the chip's up axis. |
| `rangerIgnoreWorld(float)` | void | 8 | Skips static geometry when enabled. |
| `rangerOffset(float, Vector3, Vector3)` | Ranger | 320 | Traces from start to end, or takes a distance, start point and direction. |
| `rangerOffset(Vector3, Vector3)` | Ranger | 320 | Traces from start to end, or takes a distance, start point and direction. |
| `rangerOffsetHull(float, Vector3, Vector3, Vector3)` | Ranger | 480 | Sweeps from start to end or by distance, start and direction. The final vector sets box size. |
| `rangerOffsetHull(Vector3, Vector3, Vector3)` | Ranger | 480 | Sweeps from start to end or by distance, start and direction. The final vector sets box size. |
| `rangerPersist(float)` | void | 8 | Keeps trace settings between traces when enabled. |
| `rangerReset()` | void | 8 | Restores default trace filters and disables persistence. |
| `startSolid(Ranger)` | float | 8 | Checks whether the trace began inside a solid. |

## Vector

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `abs(Angles)` | float | 8 | Returns the Euclidean magnitude. |
| `abs(Complex)` | float | 8 | Returns the Euclidean magnitude. |
| `abs(Quaternion)` | float | 8 | Returns the Euclidean magnitude. |
| `abs(Vector2)` | float | 8 | Returns the Euclidean magnitude. |
| `abs(Vector3)` | float | 8 | Returns the Euclidean magnitude. |
| `abs(Vector4)` | float | 8 | Returns the Euclidean magnitude. |
| `ang()` | Angles | 8 | Builds pitch, yaw and roll in degrees. One number fills all components. No arguments gives zero. |
| `ang(float)` | Angles | 8 | Builds pitch, yaw and roll in degrees. One number fills all components. No arguments gives zero. |
| `ang(float, float, float)` | Angles | 8 | Builds pitch, yaw and roll in degrees. One number fills all components. No arguments gives zero. |
| `ang(Vector3)` | Angles | 8 | Builds pitch, yaw and roll in degrees. One number fills all components. No arguments gives zero. |
| `Angles()` | Angles | 8 | Builds pitch, yaw and roll in degrees. One number fills all components. No arguments gives zero. |
| `Angles(float)` | Angles | 8 | Builds pitch, yaw and roll in degrees. One number fills all components. No arguments gives zero. |
| `Angles(float, float, float)` | Angles | 8 | Builds pitch, yaw and roll in degrees. One number fills all components. No arguments gives zero. |
| `Angles(Vector3)` | Angles | 8 | Builds pitch, yaw and roll in degrees. One number fills all components. No arguments gives zero. |
| `angnorm(Angles)` | Angles | 8 | Wraps each angle around zero with a period of 360 degrees. |
| `angnorm(float)` | float | 8 | Wraps each angle around zero with a period of 360 degrees. |
| `bearing(Vector3, Angles, Vector3)` | float | 8 | Returns the horizontal angle to the target in degrees relative to a position and orientation. |
| `ceil(Angles)` | Angles | 8 | Rounds each component up, optionally to a given decimal precision. |
| `ceil(Angles, float)` | Angles | 8 | Rounds each component up, optionally to a given decimal precision. |
| `ceil(Complex)` | Complex | 8 | Rounds each component up, optionally to a given decimal precision. |
| `ceil(Quaternion)` | Quaternion | 8 | Rounds each component up, optionally to a given decimal precision. |
| `ceil(Vector2)` | Vector2 | 8 | Rounds each component up, optionally to a given decimal precision. |
| `ceil(Vector2, float)` | Vector2 | 8 | Rounds each component up, optionally to a given decimal precision. |
| `ceil(Vector3)` | Vector3 | 8 | Rounds each component up, optionally to a given decimal precision. |
| `ceil(Vector3, float)` | Vector3 | 8 | Rounds each component up, optionally to a given decimal precision. |
| `ceil(Vector4)` | Vector4 | 8 | Rounds each component up, optionally to a given decimal precision. |
| `ceil(Vector4, float)` | Vector4 | 8 | Rounds each component up, optionally to a given decimal precision. |
| `clamp(Angles, Angles, Angles)` | Angles | 8 | Limits each component to the given bounds. |
| `clamp(Angles, float, float)` | Angles | 8 | Limits each component to the given bounds. |
| `clamp(Complex, Complex, Complex)` | Complex | 8 | Limits each component to the given bounds. |
| `clamp(Quaternion, Quaternion, Quaternion)` | Quaternion | 8 | Limits each component to the given bounds. |
| `clamp(Vector2, float, float)` | Vector2 | 8 | Limits each component to the given bounds. |
| `clamp(Vector2, Vector2, Vector2)` | Vector2 | 8 | Limits each component to the given bounds. |
| `clamp(Vector3, float, float)` | Vector3 | 8 | Limits each component to the given bounds. |
| `clamp(Vector3, Vector3, Vector3)` | Vector3 | 8 | Limits each component to the given bounds. |
| `clamp(Vector4, float, float)` | Vector4 | 8 | Limits each component to the given bounds. |
| `clamp(Vector4, Vector4, Vector4)` | Vector4 | 8 | Limits each component to the given bounds. |
| `cross(Vector2, Vector2)` | float | 8 | Returns the signed 2D cross product, X1 times Y2 minus Y1 times X2. |
| `cross(Vector3, Vector3)` | Vector3 | 8 | Returns the vector perpendicular to both inputs using the cross product. |
| `distance(Angles, Angles)` | float | 8 | Returns the distance between two values. |
| `distance(Complex, Complex)` | float | 8 | Returns the distance between two values. |
| `distance(Quaternion, Quaternion)` | float | 8 | Returns the distance between two values. |
| `distance(Vector2, Vector2)` | float | 8 | Returns the distance between two values. |
| `distance(Vector3, Vector3)` | float | 8 | Returns the distance between two values. |
| `distance(Vector4, Vector4)` | float | 8 | Returns the distance between two values. |
| `distance2(Angles, Angles)` | float | 8 | Returns the squared distance between two values. |
| `distance2(Complex, Complex)` | float | 8 | Returns the squared distance between two values. |
| `distance2(Quaternion, Quaternion)` | float | 8 | Returns the squared distance between two values. |
| `distance2(Vector2, Vector2)` | float | 8 | Returns the squared distance between two values. |
| `distance2(Vector3, Vector3)` | float | 8 | Returns the squared distance between two values. |
| `distance2(Vector4, Vector4)` | float | 8 | Returns the squared distance between two values. |
| `dot(Angles, Angles)` | float | 8 | Returns the scalar dot product. |
| `dot(Complex, Complex)` | float | 8 | Returns the scalar dot product. |
| `dot(Quaternion, Quaternion)` | float | 8 | Returns the scalar dot product. |
| `dot(Vector2, Vector2)` | float | 8 | Returns the scalar dot product. |
| `dot(Vector3, Vector3)` | float | 8 | Returns the scalar dot product. |
| `dot(Vector4, Vector4)` | float | 8 | Returns the scalar dot product. |
| `elevation(Vector3, Angles, Vector3)` | float | 8 | Returns the vertical angle to the target in degrees relative to a position and orientation. |
| `floor(Angles)` | Angles | 8 | Rounds each component down, optionally to a given decimal precision. |
| `floor(Angles, float)` | Angles | 8 | Rounds each component down, optionally to a given decimal precision. |
| `floor(Complex)` | Complex | 8 | Rounds each component down, optionally to a given decimal precision. |
| `floor(Quaternion)` | Quaternion | 8 | Rounds each component down, optionally to a given decimal precision. |
| `floor(Vector2)` | Vector2 | 8 | Rounds each component down, optionally to a given decimal precision. |
| `floor(Vector2, float)` | Vector2 | 8 | Rounds each component down, optionally to a given decimal precision. |
| `floor(Vector3)` | Vector3 | 8 | Rounds each component down, optionally to a given decimal precision. |
| `floor(Vector3, float)` | Vector3 | 8 | Rounds each component down, optionally to a given decimal precision. |
| `floor(Vector4)` | Vector4 | 8 | Rounds each component down, optionally to a given decimal precision. |
| `floor(Vector4, float)` | Vector4 | 8 | Rounds each component down, optionally to a given decimal precision. |
| `forward(Angles)` | Vector3 | 8 | Returns the forward direction of this orientation. |
| `heading(Vector3, Angles, Vector3)` | Angles | 8 | Returns the local angles toward the target from a position and orientation. |
| `hsl2rgb(float, float, float)` | Vector3 | 8 | Converts hue in degrees, saturation and lightness into RGB channels from 0 to 255. |
| `hsl2rgb(Vector3)` | Vector3 | 8 | Converts hue in degrees, saturation and lightness into RGB channels from 0 to 255. |
| `hsv2rgb(float, float, float)` | Vector3 | 8 | Converts hue in degrees, saturation and value into RGB channels from 0 to 255. |
| `hsv2rgb(Vector3)` | Vector3 | 8 | Converts hue in degrees, saturation and value into RGB channels from 0 to 255. |
| `inrange(Angles, Angles, Angles)` | float | 8 | Checks that every component lies within its inclusive bounds. |
| `inrange(Vector2, Vector2, Vector2)` | float | 8 | Checks that every component lies within its inclusive bounds. |
| `inrange(Vector3, Vector3, Vector3)` | float | 8 | Checks that every component lies within its inclusive bounds. |
| `inrange(Vector4, Vector4, Vector4)` | float | 8 | Checks that every component lies within its inclusive bounds. |
| `length(Angles)` | float | 8 | Returns the Euclidean magnitude. |
| `length(Complex)` | float | 8 | Returns the Euclidean magnitude. |
| `length(Quaternion)` | float | 8 | Returns the Euclidean magnitude. |
| `length(Vector2)` | float | 8 | Returns the Euclidean magnitude. |
| `length(Vector3)` | float | 8 | Returns the Euclidean magnitude. |
| `length(Vector4)` | float | 8 | Returns the Euclidean magnitude. |
| `length2(Angles)` | float | 8 | Returns the squared magnitude without taking a square root. |
| `length2(Complex)` | float | 8 | Returns the squared magnitude without taking a square root. |
| `length2(Quaternion)` | float | 8 | Returns the squared magnitude without taking a square root. |
| `length2(Vector2)` | float | 8 | Returns the squared magnitude without taking a square root. |
| `length2(Vector3)` | float | 8 | Returns the squared magnitude without taking a square root. |
| `length2(Vector4)` | float | 8 | Returns the squared magnitude without taking a square root. |
| `lerp(Angles, Angles, float)` | Angles | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `lerp(float, Angles, Angles)` | Angles | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `lerp(float, Complex, Complex)` | Complex | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `lerp(float, Quaternion, Quaternion)` | Quaternion | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `lerp(float, Vector2, Vector2)` | Vector2 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `lerp(float, Vector3, Vector3)` | Vector3 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `lerp(float, Vector4, Vector4)` | Vector4 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `lerp(Vector2, Vector2, float)` | Vector2 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `lerp(Vector3, Vector3, float)` | Vector3 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `lerp(Vector4, Vector4, float)` | Vector4 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `max(Angles, Angles)` | Angles | 8 | Takes the larger value on each axis. |
| `max(Vector2, Vector2)` | Vector2 | 8 | Takes the larger value on each axis. |
| `max(Vector3, Vector3)` | Vector3 | 8 | Takes the larger value on each axis. |
| `max(Vector4, Vector4)` | Vector4 | 8 | Takes the larger value on each axis. |
| `maxVec(Angles, Angles)` | Angles | 8 | Takes the larger value on each axis. |
| `maxVec(Complex, Complex)` | Complex | 8 | Takes the larger value on each axis. |
| `maxVec(Quaternion, Quaternion)` | Quaternion | 8 | Takes the larger value on each axis. |
| `maxVec(Vector2, Vector2)` | Vector2 | 8 | Takes the larger value on each axis. |
| `maxVec(Vector3, Vector3)` | Vector3 | 8 | Takes the larger value on each axis. |
| `maxVec(Vector4, Vector4)` | Vector4 | 8 | Takes the larger value on each axis. |
| `min(Angles, Angles)` | Angles | 8 | Takes the smaller value on each axis. |
| `min(Vector2, Vector2)` | Vector2 | 8 | Takes the smaller value on each axis. |
| `min(Vector3, Vector3)` | Vector3 | 8 | Takes the smaller value on each axis. |
| `min(Vector4, Vector4)` | Vector4 | 8 | Takes the smaller value on each axis. |
| `minVec(Angles, Angles)` | Angles | 8 | Takes the smaller value on each axis. |
| `minVec(Complex, Complex)` | Complex | 8 | Takes the smaller value on each axis. |
| `minVec(Quaternion, Quaternion)` | Quaternion | 8 | Takes the smaller value on each axis. |
| `minVec(Vector2, Vector2)` | Vector2 | 8 | Takes the smaller value on each axis. |
| `minVec(Vector3, Vector3)` | Vector3 | 8 | Takes the smaller value on each axis. |
| `minVec(Vector4, Vector4)` | Vector4 | 8 | Takes the smaller value on each axis. |
| `mix(Angles, Angles, float)` | Angles | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `mix(float, Angles, Angles)` | Angles | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `mix(float, Complex, Complex)` | Complex | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `mix(float, Quaternion, Quaternion)` | Quaternion | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `mix(float, Vector2, Vector2)` | Vector2 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `mix(float, Vector3, Vector3)` | Vector3 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `mix(float, Vector4, Vector4)` | Vector4 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `mix(Vector2, Vector2, float)` | Vector2 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `mix(Vector3, Vector3, float)` | Vector3 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `mix(Vector4, Vector4, float)` | Vector4 | 8 | Interpolates between the two values. The scalar argument is the fraction. |
| `mod(Angles, Angles)` | Angles | 8 | Returns the remainder of each component divided by the scalar or matching component. |
| `mod(Angles, float)` | Angles | 8 | Returns the remainder of each component divided by the scalar or matching component. |
| `mod(Vector2, float)` | Vector2 | 8 | Returns the remainder of each component divided by the scalar or matching component. |
| `mod(Vector2, Vector2)` | Vector2 | 8 | Returns the remainder of each component divided by the scalar or matching component. |
| `mod(Vector3, float)` | Vector3 | 8 | Returns the remainder of each component divided by the scalar or matching component. |
| `mod(Vector3, Vector3)` | Vector3 | 8 | Returns the remainder of each component divided by the scalar or matching component. |
| `mod(Vector4, float)` | Vector4 | 8 | Returns the remainder of each component divided by the scalar or matching component. |
| `mod(Vector4, Vector4)` | Vector4 | 8 | Returns the remainder of each component divided by the scalar or matching component. |
| `normal(Angles)` | Angles | 8 | Scales to unit length. A zero value stays zero. |
| `normal(Complex)` | Complex | 8 | Scales to unit length. A zero value stays zero. |
| `normal(Quaternion)` | Quaternion | 8 | Scales to unit length. A zero value stays zero. |
| `normal(Vector2)` | Vector2 | 8 | Scales to unit length. A zero value stays zero. |
| `normal(Vector3)` | Vector3 | 8 | Scales to unit length. A zero value stays zero. |
| `normal(Vector4)` | Vector4 | 8 | Scales to unit length. A zero value stays zero. |
| `normalized(Angles)` | Angles | 8 | Scales to unit length. A zero value stays zero. |
| `normalized(Complex)` | Complex | 8 | Scales to unit length. A zero value stays zero. |
| `normalized(Quaternion)` | Quaternion | 8 | Scales to unit length. A zero value stays zero. |
| `normalized(Vector2)` | Vector2 | 8 | Scales to unit length. A zero value stays zero. |
| `normalized(Vector3)` | Vector3 | 8 | Scales to unit length. A zero value stays zero. |
| `normalized(Vector4)` | Vector4 | 8 | Scales to unit length. A zero value stays zero. |
| `pitch(Angles)` | float | 8 | Returns the X component or pitch. |
| `positive(Angles)` | Angles | 8 | Returns the absolute value of each component. |
| `positive(Complex)` | Complex | 8 | Returns the absolute value of each component. |
| `positive(Quaternion)` | Quaternion | 8 | Returns the absolute value of each component. |
| `positive(Vector2)` | Vector2 | 8 | Returns the absolute value of each component. |
| `positive(Vector3)` | Vector3 | 8 | Returns the absolute value of each component. |
| `positive(Vector4)` | Vector4 | 8 | Returns the absolute value of each component. |
| `randvec()` | Vector3 | 8 | Picks each component independently between the bounds. Defaults to -1 through 1. |
| `randvec(float, float)` | Vector3 | 8 | Picks each component independently between the bounds. Defaults to -1 through 1. |
| `randvec(Vector3, Vector3)` | Vector3 | 8 | Picks each component independently between the bounds. Defaults to -1 through 1. |
| `randvec2()` | Vector2 | 8 | Picks each component independently between the bounds. Defaults to -1 through 1. |
| `randvec2(float, float)` | Vector2 | 8 | Picks each component independently between the bounds. Defaults to -1 through 1. |
| `randvec2(Vector2, Vector2)` | Vector2 | 8 | Picks each component independently between the bounds. Defaults to -1 through 1. |
| `randvec4()` | Vector4 | 8 | Picks each component independently between the bounds. Defaults to -1 through 1. |
| `randvec4(float, float)` | Vector4 | 8 | Picks each component independently between the bounds. Defaults to -1 through 1. |
| `randvec4(Vector4, Vector4)` | Vector4 | 8 | Picks each component independently between the bounds. Defaults to -1 through 1. |
| `rgb2digi(Vector3)` | float | 8 | Packs red, green and blue into decimal groups of three digits. |
| `rgb2hsl(float, float, float)` | Vector3 | 8 | Converts RGB channels from 0 to 255 into hue in degrees, saturation and lightness. |
| `rgb2hsl(Vector3)` | Vector3 | 8 | Converts RGB channels from 0 to 255 into hue in degrees, saturation and lightness. |
| `rgb2hsv(float, float, float)` | Vector3 | 8 | Converts RGB channels from 0 to 255 into hue in degrees, saturation and value. |
| `rgb2hsv(Vector3)` | Vector3 | 8 | Converts RGB channels from 0 to 255 into hue in degrees, saturation and value. |
| `right(Angles)` | Vector3 | 8 | Returns the right direction of this orientation. |
| `roll(Angles)` | float | 8 | Returns the Z component or roll. |
| `rotate(Vector2, float)` | Vector2 | 8 | Rotates the vector by the given angles. A single number specifies yaw in degrees. |
| `rotate(Vector3, Angles)` | Vector3 | 8 | Rotates the vector by the given angles. A single number specifies yaw in degrees. |
| `rotate(Vector3, float, float, float)` | Vector3 | 8 | Rotates the vector by the given angles. A single number specifies yaw in degrees. |
| `rotateAroundAxis(Angles, Vector3, float)` | Angles | 8 | Rotates a vector or orientation around an axis by the given degrees. |
| `rotateAroundAxis(Vector3, Vector3, float)` | Vector3 | 8 | Rotates a vector or orientation around an axis by the given degrees. |
| `round(Angles)` | Angles | 8 | Rounds each component to the nearest value, optionally to a given decimal precision. |
| `round(Angles, float)` | Angles | 8 | Rounds each component to the nearest value, optionally to a given decimal precision. |
| `round(Complex)` | Complex | 8 | Rounds each component to the nearest value, optionally to a given decimal precision. |
| `round(Quaternion)` | Quaternion | 8 | Rounds each component to the nearest value, optionally to a given decimal precision. |
| `round(Vector2)` | Vector2 | 8 | Rounds each component to the nearest value, optionally to a given decimal precision. |
| `round(Vector2, float)` | Vector2 | 8 | Rounds each component to the nearest value, optionally to a given decimal precision. |
| `round(Vector3)` | Vector3 | 8 | Rounds each component to the nearest value, optionally to a given decimal precision. |
| `round(Vector3, float)` | Vector3 | 8 | Rounds each component to the nearest value, optionally to a given decimal precision. |
| `round(Vector4)` | Vector4 | 8 | Rounds each component to the nearest value, optionally to a given decimal precision. |
| `round(Vector4, float)` | Vector4 | 8 | Rounds each component to the nearest value, optionally to a given decimal precision. |
| `setPitch(Angles, float)` | Angles | 8 | Returns a copy with X or pitch replaced. |
| `setRoll(Angles, float)` | Angles | 8 | Returns a copy with Z or roll replaced. |
| `setW(Quaternion, float)` | Quaternion | 8 | Returns a copy with the fourth component replaced. |
| `setW(Vector4, float)` | Vector4 | 8 | Returns a copy with the fourth component replaced. |
| `setX(Angles, float)` | Angles | 8 | Returns a copy with X or pitch replaced. |
| `setX(Complex, float)` | Complex | 8 | Returns a copy with X or pitch replaced. |
| `setX(Quaternion, float)` | Quaternion | 8 | Returns a copy with X or pitch replaced. |
| `setX(Vector2, float)` | Vector2 | 8 | Returns a copy with X or pitch replaced. |
| `setX(Vector3, float)` | Vector3 | 8 | Returns a copy with X or pitch replaced. |
| `setX(Vector4, float)` | Vector4 | 8 | Returns a copy with X or pitch replaced. |
| `setY(Angles, float)` | Angles | 8 | Returns a copy with Y or yaw replaced. |
| `setY(Complex, float)` | Complex | 8 | Returns a copy with Y or yaw replaced. |
| `setY(Quaternion, float)` | Quaternion | 8 | Returns a copy with Y or yaw replaced. |
| `setY(Vector2, float)` | Vector2 | 8 | Returns a copy with Y or yaw replaced. |
| `setY(Vector3, float)` | Vector3 | 8 | Returns a copy with Y or yaw replaced. |
| `setY(Vector4, float)` | Vector4 | 8 | Returns a copy with Y or yaw replaced. |
| `setYaw(Angles, float)` | Angles | 8 | Returns a copy with Y or yaw replaced. |
| `setZ(Angles, float)` | Angles | 8 | Returns a copy with Z or roll replaced. |
| `setZ(Quaternion, float)` | Quaternion | 8 | Returns a copy with Z or roll replaced. |
| `setZ(Vector3, float)` | Vector3 | 8 | Returns a copy with Z or roll replaced. |
| `setZ(Vector4, float)` | Vector4 | 8 | Returns a copy with Z or roll replaced. |
| `shiftL(Angles)` | Angles | 8 | Cycles XYZ components to YZX. |
| `shiftL(Complex)` | Complex | 8 | Cycles XYZ components to YZX. |
| `shiftL(Quaternion)` | Quaternion | 8 | Cycles XYZ components to YZX. |
| `shiftL(Vector2)` | Vector2 | 8 | Cycles XYZ components to YZX. |
| `shiftL(Vector3)` | Vector3 | 8 | Cycles XYZ components to YZX. |
| `shiftL(Vector4)` | Vector4 | 8 | Cycles XYZ components to YZX. |
| `shiftR(Angles)` | Angles | 8 | Cycles XYZ components to ZXY. |
| `shiftR(Complex)` | Complex | 8 | Cycles XYZ components to ZXY. |
| `shiftR(Quaternion)` | Quaternion | 8 | Cycles XYZ components to ZXY. |
| `shiftR(Vector2)` | Vector2 | 8 | Cycles XYZ components to ZXY. |
| `shiftR(Vector3)` | Vector3 | 8 | Cycles XYZ components to ZXY. |
| `shiftR(Vector4)` | Vector4 | 8 | Cycles XYZ components to ZXY. |
| `toAngle(Vector2)` | Angles | 8 | Builds an orientation looking along the vector, with an optional up direction. |
| `toAngle(Vector3)` | Angles | 8 | Builds an orientation looking along the vector, with an optional up direction. |
| `toAngle(Vector3, Vector3)` | Angles | 8 | Builds an orientation looking along the vector, with an optional up direction. |
| `toDeg(Angles)` | Angles | 8 | Converts each component from radians to degrees. |
| `toDeg(Vector2)` | Vector2 | 8 | Converts each component from radians to degrees. |
| `toDeg(Vector3)` | Vector3 | 8 | Converts each component from radians to degrees. |
| `toDeg(Vector4)` | Vector4 | 8 | Converts each component from radians to degrees. |
| `toRad(Angles)` | Angles | 8 | Converts each component from degrees to radians. |
| `toRad(Vector2)` | Vector2 | 8 | Converts each component from degrees to radians. |
| `toRad(Vector3)` | Vector3 | 8 | Converts each component from degrees to radians. |
| `toRad(Vector4)` | Vector4 | 8 | Converts each component from degrees to radians. |
| `up(Angles)` | Vector3 | 8 | Returns the up direction of this orientation. |
| `vec()` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `vec(Angles)` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `vec(float)` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `vec(float, float, float)` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `vec(Vector2, float)` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `vec(Vector4)` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `vec2()` | Vector2 | 8 | Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero. |
| `vec2(float)` | Vector2 | 8 | Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero. |
| `vec2(float, float)` | Vector2 | 8 | Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero. |
| `vec2(Vector3)` | Vector2 | 8 | Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero. |
| `vec2(Vector4)` | Vector2 | 8 | Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero. |
| `vec4()` | Vector4 | 8 | Builds a four-component vector from X, Y, Z and W, from a vector and W, or all zeros. |
| `vec4(float, float, float, float)` | Vector4 | 8 | Builds a four-component vector from X, Y, Z and W, from a vector and W, or all zeros. |
| `vec4(Vector3, float)` | Vector4 | 8 | Builds a four-component vector from X, Y, Z and W, from a vector and W, or all zeros. |
| `Vector2()` | Vector2 | 8 | Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero. |
| `Vector2(float)` | Vector2 | 8 | Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero. |
| `Vector2(float, float)` | Vector2 | 8 | Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero. |
| `Vector2(Vector3)` | Vector2 | 8 | Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero. |
| `Vector2(Vector4)` | Vector2 | 8 | Builds a 2D vector from X and Y. One number fills both axes. No arguments gives zero. |
| `Vector3()` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `Vector3(Angles)` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `Vector3(float)` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `Vector3(float, float, float)` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `Vector3(Vector2, float)` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `Vector3(Vector4)` | Vector3 | 8 | Builds a 3D vector from components or a converted value. One number fills all axes. No arguments gives zero. |
| `Vector4()` | Vector4 | 8 | Builds a four-component vector from X, Y, Z and W, from a vector and W, or all zeros. |
| `Vector4(float, float, float, float)` | Vector4 | 8 | Builds a four-component vector from X, Y, Z and W, from a vector and W, or all zeros. |
| `Vector4(Vector3, float)` | Vector4 | 8 | Builds a four-component vector from X, Y, Z and W, from a vector and W, or all zeros. |
| `w(Quaternion)` | float | 8 | Returns the fourth component. |
| `w(Vector4)` | float | 8 | Returns the fourth component. |
| `x(Angles)` | float | 8 | Returns the X component or pitch. |
| `x(Complex)` | float | 8 | Returns the X component or pitch. |
| `x(Quaternion)` | float | 8 | Returns the X component or pitch. |
| `x(Vector2)` | float | 8 | Returns the X component or pitch. |
| `x(Vector3)` | float | 8 | Returns the X component or pitch. |
| `x(Vector4)` | float | 8 | Returns the X component or pitch. |
| `y(Angles)` | float | 8 | Returns the Y component or yaw. |
| `y(Complex)` | float | 8 | Returns the Y component or yaw. |
| `y(Quaternion)` | float | 8 | Returns the Y component or yaw. |
| `y(Vector2)` | float | 8 | Returns the Y component or yaw. |
| `y(Vector3)` | float | 8 | Returns the Y component or yaw. |
| `y(Vector4)` | float | 8 | Returns the Y component or yaw. |
| `yaw(Angles)` | float | 8 | Returns the Y component or yaw. |
| `z(Angles)` | float | 8 | Returns the Z component or roll. |
| `z(Quaternion)` | float | 8 | Returns the Z component or roll. |
| `z(Vector3)` | float | 8 | Returns the Z component or roll. |
| `z(Vector4)` | float | 8 | Returns the Z component or roll. |

## Wire

| Call | Returns | Cost | Description |
| --- | --- | ---: | --- |
| `createWire(Entity, string, Entity, string)` | float | 1200 | Connects a destination entity and input name to a source entity and output name. Returns 1 on success. |
| `createWirelink(Entity)` | Wirelink | 8 | Gets a Wirelink to the entity's Wire device. |
| `deleteWire(Entity, string)` | float | 640 | Disconnects the named input of an entity and reports success. |
| `entity(Wirelink)` | Entity | 8 | Returns the linked device's entity. |
| `getWireInputs(Entity)` | Array | 192 | Lists input port names on a device. |
| `getWireOutputs(Entity)` | Array | 192 | Lists output port names on a device. |
| `hasInput(Wirelink, string)` | float | 8 | Checks whether a named input exists. |
| `hasOutput(Wirelink, string)` | float | 8 | Checks whether a named output exists. |
| `inputs(Wirelink)` | Array | 192 | Lists input port names on a device. |
| `inputType(Wirelink, string)` | string | 8 | Returns the named input's wire type, or empty text if missing. |
| `ioGetInput(string)` | float | 8 | Reads the current value of this chip's named numeric input. |
| `ioInputEntity(string)` | Entity | 32 | Returns the entity driving this chip's named input. |
| `ioOutputEntities(string)` | Array | 256 | Lists entities wired to this chip's named output. |
| `ioSetOutput(string, float)` | float | 8 | Sets this chip's named numeric output and reports success. |
| `isHiSpeed(Wirelink)` | float | 8 | Checks whether the linked device supports memory cells. |
| `isValid(Wirelink)` | float | 8 | Checks whether the linked device is active in this scene. |
| `nowirelink()` | Wirelink | 8 | Returns an invalid Wirelink. |
| `outputs(Wirelink)` | Array | 192 | Lists output port names on a device. |
| `outputType(Wirelink, string)` | string | 8 | Returns the named output's wire type, or empty text if missing. |
| `readArray(Wirelink, float, float)` | Array | 256 | Reads up to 128 consecutive cells from a starting address for the requested count. |
| `readCell(Wirelink, float)` | float | 32 | Reads a numeric cell at the given memory address. |
| `readOutput(Wirelink, string)` | float | 8 | Reads a linked output by name as a number. |
| `readString(Wirelink, float)` | string | 256 | Reads up to 256 character cells from an address, stopping at zero or an unsupported code. |
| `wirelink()` | Wirelink | 8 | Returns a link to this chip. |
| `wirelink(Entity)` | Wirelink | 8 | Gets a Wirelink to the entity's Wire device. |
| `writeArray(Wirelink, float, Array)` | float | 256 | Writes consecutive values from a starting address. Returns the number of cells written. |
| `writeArray(Wirelink, float, float[])` | float | 256 | Writes consecutive values from a starting address. Returns the number of cells written. |
| `writeArray(Wirelink, float, int[])` | float | 256 | Writes consecutive values from a starting address. Returns the number of cells written. |
| `writeCell(Wirelink, float, float)` | float | 64 | Writes a value at the given memory address and returns 1 on success. |
| `writeInput(Wirelink, string, float)` | float | 96 | Drives an unwired numeric input by name and reports success. |
| `writePixels(Wirelink, int[])` | float | 512 | Submits one complete row-major packed RGB frame to a Digital Screen in mode 2. Returns 1 if accepted. |
| `writeString(Wirelink, float, string)` | float | 256 | Writes up to 256 UTF-16 units from an address, then a zero terminator where possible. Returns the character count. |
| `writeUnicodeString(Wirelink, float, string)` | float | 256 | Writes up to 256 UTF-16 units from an address, then a zero terminator where possible. Returns the character count. |
