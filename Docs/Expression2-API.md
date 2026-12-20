# Expression 2 API reference

The [chip language](Expression2.md) exposes 925 names with 1690 registered signatures. Names are case insensitive. A receiver can be written as the first argument, so `length(v)` and `v.Length()` resolve to the same entry. Cost is the base API charge in addition to executing the call instruction. Some operations also charge by work done.

## Wiremod comparison

The [comparison](Expression2-Wiremod.csv) covers 1677 distinct literal keys in a [Wiremod help](https://github.com/wiremod/wire/blob/master/lua/wire/client/e2descriptions.lua) snapshot. 1016 match the name and argument tags, 209 share only a name, and 452 have no entry under that name.

Matching ignores case and treats the receiver as the first argument. It maps the upstream vector2, vector4, wirelink and ranger tags to the local equivalents. Variadic and unmapped tags cannot match a fixed signature. This comparison checks neither return values nor behavior. It excludes dynamically generated help and functions absent from the source snapshot. The in-game API list includes additional C# spellings and overloads.

Regenerate this page and the CSV with Play stopped using `python3 Tools/e2_reference.py --editor "/path/to/sbox"`.

[Algebra](#algebra) · [Bits](#bits) · [Buffers](#buffers) · [Collections](#collections) · [Core](#core) · [DataSignal](#datasignal) · [Entity](#entity) · [Find](#find) · [Graphics](#graphics) · [Math](#math) · [NPC](#npc) · [Physics](#physics) · [Player](#player) · [Server](#server) · [Signal](#signal) · [Sound](#sound) · [Spawn](#spawn) · [Storage](#storage) · [Text](#text) · [Time](#time) · [Trace](#trace) · [Vector](#vector) · [Wire](#wire)

## Algebra

| Call | Returns | Cost |
| --- | --- | ---: |
| `acos(Complex)` | Complex | 6 |
| `adj(Matrix)` | Matrix | 1 |
| `arg(Complex)` | float | 1 |
| `asin(Complex)` | Complex | 6 |
| `atan(Complex)` | Complex | 6 |
| `column(Matrix, float)` | Vector3 | 1 |
| `comp()` | Complex | 1 |
| `comp(float)` | Complex | 1 |
| `comp(float, float)` | Complex | 1 |
| `Complex()` | Complex | 1 |
| `Complex(float)` | Complex | 1 |
| `Complex(float, float)` | Complex | 1 |
| `conj(Complex)` | Complex | 1 |
| `conj(Quaternion)` | Quaternion | 1 |
| `cos(Complex)` | Complex | 6 |
| `cosh(Complex)` | Complex | 6 |
| `cot(Complex)` | Complex | 6 |
| `coth(Complex)` | Complex | 6 |
| `csc(Complex)` | Complex | 6 |
| `csch(Complex)` | Complex | 6 |
| `csqrt(Complex)` | Complex | 1 |
| `csqrt(float)` | Complex | 1 |
| `det(Matrix)` | float | 1 |
| `diagonal(Matrix)` | Vector3 | 1 |
| `element(Matrix, float, float)` | float | 1 |
| `exp(Complex)` | Complex | 1 |
| `exp(Quaternion)` | Quaternion | 6 |
| `forward(Quaternion)` | Vector3 | 1 |
| `i()` | Complex | 1 |
| `i(float)` | Complex | 1 |
| `i(Quaternion)` | float | 1 |
| `identity()` | Matrix | 1 |
| `imag(Complex)` | float | 1 |
| `inv(Quaternion)` | Quaternion | 1 |
| `inverseA(Matrix)` | Matrix | 1 |
| `j(Quaternion)` | float | 1 |
| `k(Quaternion)` | float | 1 |
| `log(Complex)` | Complex | 1 |
| `log(Quaternion)` | Quaternion | 6 |
| `log10(Complex)` | Complex | 6 |
| `log2(Complex)` | Complex | 6 |
| `matrix()` | Matrix | 1 |
| `matrix(Angles)` | Matrix | 1 |
| `matrix(float, float, float, float, float, float, float, float, float)` | Matrix | 1 |
| `matrix(Quaternion)` | Matrix | 1 |
| `matrix(Vector3, Vector3, Vector3)` | Matrix | 1 |
| `nlerp(Quaternion, Quaternion, float)` | Quaternion | 1 |
| `outerProduct(Vector3, Vector3)` | Matrix | 1 |
| `qi()` | Quaternion | 1 |
| `qi(float)` | Quaternion | 1 |
| `qj()` | Quaternion | 1 |
| `qj(float)` | Quaternion | 1 |
| `qk()` | Quaternion | 1 |
| `qk(float)` | Quaternion | 1 |
| `qRotation(Vector3)` | Quaternion | 1 |
| `qRotation(Vector3, float)` | Quaternion | 1 |
| `quat()` | Quaternion | 1 |
| `quat(Angles)` | Quaternion | 1 |
| `quat(Complex)` | Quaternion | 1 |
| `quat(float)` | Quaternion | 1 |
| `quat(float, float, float, float)` | Quaternion | 1 |
| `quat(Vector3)` | Quaternion | 1 |
| `quat(Vector3, Vector3)` | Quaternion | 1 |
| `Quaternion()` | Quaternion | 1 |
| `Quaternion(Angles)` | Quaternion | 1 |
| `Quaternion(Complex)` | Quaternion | 1 |
| `Quaternion(float)` | Quaternion | 1 |
| `Quaternion(float, float, float, float)` | Quaternion | 1 |
| `Quaternion(Vector3)` | Quaternion | 1 |
| `Quaternion(Vector3, Vector3)` | Quaternion | 1 |
| `real(Complex)` | float | 1 |
| `real(Quaternion)` | float | 1 |
| `right(Quaternion)` | Vector3 | 1 |
| `rotationAngle(Quaternion)` | float | 1 |
| `rotationAxis(Quaternion)` | Vector3 | 1 |
| `rotationVector(Quaternion)` | Vector3 | 1 |
| `row(Matrix, float)` | Vector3 | 1 |
| `sec(Complex)` | Complex | 6 |
| `sech(Complex)` | Complex | 6 |
| `setColumn(Matrix, float, float, float, float)` | Matrix | 1 |
| `setColumn(Matrix, float, Vector3)` | Matrix | 1 |
| `setDiagonal(Matrix, float, float, float)` | Matrix | 1 |
| `setDiagonal(Matrix, Vector3)` | Matrix | 1 |
| `setElement(Matrix, float, float, float)` | Matrix | 1 |
| `setRow(Matrix, float, float, float, float)` | Matrix | 1 |
| `setRow(Matrix, float, Vector3)` | Matrix | 1 |
| `sin(Complex)` | Complex | 6 |
| `sinh(Complex)` | Complex | 6 |
| `slerp(Quaternion, Quaternion, float)` | Quaternion | 1 |
| `sqrt(Complex)` | Complex | 6 |
| `swapColumns(Matrix, float, float)` | Matrix | 1 |
| `swapRows(Matrix, float, float)` | Matrix | 1 |
| `tan(Complex)` | Complex | 6 |
| `tanh(Complex)` | Complex | 6 |
| `toAngle(Quaternion)` | Angles | 1 |
| `trace(Matrix)` | float | 1 |
| `transpose(Matrix)` | Matrix | 1 |
| `up(Quaternion)` | Vector3 | 1 |
| `vec(Quaternion)` | Vector3 | 1 |

## Bits

| Call | Returns | Cost |
| --- | --- | ---: |
| `bAnd(float, float)` | float | 1 |
| `bNot(float)` | float | 1 |
| `bOr(float, float)` | float | 1 |
| `bRol(float, float)` | float | 1 |
| `bRor(float, float)` | float | 1 |
| `bShar(float, float)` | float | 1 |
| `bShl(float, float)` | float | 1 |
| `bShr(float, float)` | float | 1 |
| `bSwap(float)` | float | 1 |
| `bToBit(float)` | float | 1 |
| `bToHex(float)` | string | 1 |
| `bToHex(float, float)` | string | 1 |
| `bXor(float, float)` | float | 1 |

## Buffers

| Call | Returns | Cost |
| --- | --- | ---: |
| `length(float[])` | float | 1 |
| `length(int[])` | float | 1 |
| `randomize(int[], float, float)` | void | 16 |

## Collections

| Call | Returns | Cost |
| --- | --- | ---: |
| `add(Array, Angles)` | void | 3 |
| `add(Array, Complex)` | void | 3 |
| `add(Array, Entity)` | void | 3 |
| `add(Array, float)` | void | 3 |
| `add(Array, Matrix)` | void | 3 |
| `add(Array, Quaternion)` | void | 3 |
| `add(Array, Ranger)` | void | 3 |
| `add(Array, string)` | void | 3 |
| `add(Array, Vector2)` | void | 3 |
| `add(Array, Vector3)` | void | 3 |
| `add(Array, Vector4)` | void | 3 |
| `add(Array, Wirelink)` | void | 3 |
| `array()` | Array | 1 |
| `array(float)` | Array | 1 |
| `array(float, float)` | Array | 1 |
| `array(float, float, float)` | Array | 1 |
| `array(float, float, float, float)` | Array | 1 |
| `array(float, float, float, float, float)` | Array | 1 |
| `array(float, float, float, float, float, float)` | Array | 1 |
| `array(float, float, float, float, float, float, float)` | Array | 1 |
| `array(float, float, float, float, float, float, float, float)` | Array | 1 |
| `array(float, float, float, float, float, float, float, float, float)` | Array | 1 |
| `array(float, float, float, float, float, float, float, float, float, float)` | Array | 1 |
| `array(float, float, float, float, float, float, float, float, float, float, float)` | Array | 1 |
| `array(float, float, float, float, float, float, float, float, float, float, float, float)` | Array | 1 |
| `array(Vector2)` | Array | 1 |
| `array(Vector2, Vector2)` | Array | 1 |
| `array(Vector2, Vector2, Vector2)` | Array | 1 |
| `array(Vector2, Vector2, Vector2, Vector2)` | Array | 1 |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 1 |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 1 |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 1 |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 1 |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 1 |
| `array(Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | Array | 1 |
| `average(Array)` | float | 5 |
| `average(Table)` | float | 5 |
| `clear(Array)` | void | 1 |
| `clear(Table)` | void | 1 |
| `clipFromTypeid(Table, string)` | Table | 8 |
| `clipToTypeid(Table, string)` | Table | 8 |
| `clone(Array)` | Array | 10 |
| `clone(Table)` | Table | 10 |
| `concat(Array)` | string | 12 |
| `concat(Array, float)` | string | 12 |
| `concat(Array, float, float)` | string | 12 |
| `concat(Array, string)` | string | 12 |
| `concat(Array, string, float)` | string | 12 |
| `concat(Array, string, float, float)` | string | 12 |
| `concat(Table)` | string | 12 |
| `concat(Table, float)` | string | 12 |
| `concat(Table, float, float)` | string | 12 |
| `concat(Table, string)` | string | 12 |
| `concat(Table, string, float)` | string | 12 |
| `concat(Table, string, float, float)` | string | 12 |
| `copy(Array)` | Array | 10 |
| `copy(Table)` | Table | 10 |
| `count(Array)` | float | 5 |
| `count(Table)` | float | 1 |
| `difference(Table, Table)` | Table | 8 |
| `exists(Array, float)` | float | 1 |
| `exists(Table, float)` | float | 5 |
| `exists(Table, string)` | float | 1 |
| `flip(Table)` | Table | 8 |
| `getAngles(Array, float)` | Angles | 1 |
| `getAngles(Table, string)` | Angles | 1 |
| `getComplex(Array, float)` | Complex | 1 |
| `getComplex(Table, string)` | Complex | 1 |
| `getEntity(Array, float)` | Entity | 1 |
| `getEntity(Table, string)` | Entity | 1 |
| `getMatrix(Array, float)` | Matrix | 1 |
| `getMatrix(Table, string)` | Matrix | 1 |
| `getNumber(Array, float)` | float | 1 |
| `getNumber(Table, string)` | float | 1 |
| `getQuaternion(Array, float)` | Quaternion | 1 |
| `getQuaternion(Table, string)` | Quaternion | 1 |
| `getRanger(Array, float)` | Ranger | 1 |
| `getRanger(Table, string)` | Ranger | 1 |
| `getstring(Array, float)` | string | 1 |
| `getstring(Table, string)` | string | 1 |
| `getVector(Array, float)` | Vector3 | 1 |
| `getVector(Table, string)` | Vector3 | 1 |
| `getVector2(Array, float)` | Vector2 | 1 |
| `getVector2(Table, string)` | Vector2 | 1 |
| `getVector4(Array, float)` | Vector4 | 1 |
| `getVector4(Table, string)` | Vector4 | 1 |
| `getWirelink(Array, float)` | Wirelink | 1 |
| `getWirelink(Table, string)` | Wirelink | 1 |
| `indexOf(Array, Angles)` | float | 5 |
| `indexOf(Array, Complex)` | float | 5 |
| `indexOf(Array, Entity)` | float | 5 |
| `indexOf(Array, float)` | float | 5 |
| `indexOf(Array, Matrix)` | float | 5 |
| `indexOf(Array, Quaternion)` | float | 5 |
| `indexOf(Array, Ranger)` | float | 5 |
| `indexOf(Array, string)` | float | 5 |
| `indexOf(Array, Vector2)` | float | 5 |
| `indexOf(Array, Vector3)` | float | 5 |
| `indexOf(Array, Vector4)` | float | 5 |
| `indexOf(Array, Wirelink)` | float | 5 |
| `insert(Array, float, Angles)` | void | 6 |
| `insert(Array, float, Complex)` | void | 6 |
| `insert(Array, float, Entity)` | void | 6 |
| `insert(Array, float, float)` | void | 6 |
| `insert(Array, float, Matrix)` | void | 6 |
| `insert(Array, float, Quaternion)` | void | 6 |
| `insert(Array, float, Ranger)` | void | 6 |
| `insert(Array, float, string)` | void | 6 |
| `insert(Array, float, Vector2)` | void | 6 |
| `insert(Array, float, Vector3)` | void | 6 |
| `insert(Array, float, Vector4)` | void | 6 |
| `insert(Array, float, Wirelink)` | void | 6 |
| `insertAngles(Array, float, Angles)` | void | 6 |
| `insertComplex(Array, float, Complex)` | void | 6 |
| `insertEntity(Array, float, Entity)` | void | 6 |
| `insertMatrix(Array, float, Matrix)` | void | 6 |
| `insertNumber(Array, float, float)` | void | 6 |
| `insertQuaternion(Array, float, Quaternion)` | void | 6 |
| `insertRanger(Array, float, Ranger)` | void | 6 |
| `insertstring(Array, float, string)` | void | 6 |
| `insertVector(Array, float, Vector3)` | void | 6 |
| `insertVector2(Array, float, Vector2)` | void | 6 |
| `insertVector4(Array, float, Vector4)` | void | 6 |
| `insertWirelink(Array, float, Wirelink)` | void | 6 |
| `intersect(Table, Table)` | Table | 8 |
| `invert(Table)` | Table | 8 |
| `keys(Table)` | Array | 10 |
| `length(Array)` | float | 5 |
| `max(Array)` | float | 5 |
| `max(Table)` | float | 5 |
| `maxIndex(Array)` | float | 5 |
| `maxIndex(Table)` | float | 5 |
| `merge(Array, Array)` | Array | 8 |
| `merge(Table, Table)` | Table | 8 |
| `min(Array)` | float | 5 |
| `min(Table)` | float | 5 |
| `minIndex(Array)` | float | 5 |
| `minIndex(Table)` | float | 5 |
| `ncount(Array)` | float | 5 |
| `ncount(Table)` | float | 1 |
| `pop(Array)` | float | 1 |
| `pop(Table)` | float | 5 |
| `popAngles(Array)` | Angles | 3 |
| `popComplex(Array)` | Complex | 3 |
| `popEntity(Array)` | Entity | 3 |
| `popMatrix(Array)` | Matrix | 3 |
| `popNumber(Array)` | float | 3 |
| `popQuaternion(Array)` | Quaternion | 3 |
| `popRanger(Array)` | Ranger | 3 |
| `popstring(Array)` | string | 3 |
| `popVector(Array)` | Vector3 | 3 |
| `popVector2(Array)` | Vector2 | 3 |
| `popVector4(Array)` | Vector4 | 3 |
| `popWirelink(Array)` | Wirelink | 3 |
| `push(Array, Angles)` | void | 3 |
| `push(Array, Complex)` | void | 3 |
| `push(Array, Entity)` | void | 3 |
| `push(Array, float)` | void | 3 |
| `push(Array, Matrix)` | void | 3 |
| `push(Array, Quaternion)` | void | 3 |
| `push(Array, Ranger)` | void | 3 |
| `push(Array, string)` | void | 3 |
| `push(Array, Vector2)` | void | 3 |
| `push(Array, Vector3)` | void | 3 |
| `push(Array, Vector4)` | void | 3 |
| `push(Array, Wirelink)` | void | 3 |
| `pushAngles(Array, Angles)` | void | 3 |
| `pushComplex(Array, Complex)` | void | 3 |
| `pushEntity(Array, Entity)` | void | 3 |
| `pushMatrix(Array, Matrix)` | void | 3 |
| `pushNumber(Array, float)` | void | 3 |
| `pushQuaternion(Array, Quaternion)` | void | 3 |
| `pushRanger(Array, Ranger)` | void | 3 |
| `pushstring(Array, string)` | void | 3 |
| `pushVector(Array, Vector3)` | void | 3 |
| `pushVector2(Array, Vector2)` | void | 3 |
| `pushVector4(Array, Vector4)` | void | 3 |
| `pushWirelink(Array, Wirelink)` | void | 3 |
| `remove(Array, float)` | float | 1 |
| `remove(Table, float)` | float | 5 |
| `remove(Table, string)` | float | 1 |
| `set(Array, float, Angles)` | void | 3 |
| `set(Array, float, Complex)` | void | 3 |
| `set(Array, float, Entity)` | void | 3 |
| `set(Array, float, float)` | void | 3 |
| `set(Array, float, Matrix)` | void | 3 |
| `set(Array, float, Quaternion)` | void | 3 |
| `set(Array, float, Ranger)` | void | 3 |
| `set(Array, float, string)` | void | 3 |
| `set(Array, float, Vector2)` | void | 3 |
| `set(Array, float, Vector3)` | void | 3 |
| `set(Array, float, Vector4)` | void | 3 |
| `set(Array, float, Wirelink)` | void | 3 |
| `set(Table, string, Angles)` | void | 3 |
| `set(Table, string, Complex)` | void | 3 |
| `set(Table, string, Entity)` | void | 3 |
| `set(Table, string, float)` | void | 3 |
| `set(Table, string, Matrix)` | void | 3 |
| `set(Table, string, Quaternion)` | void | 3 |
| `set(Table, string, Ranger)` | void | 3 |
| `set(Table, string, string)` | void | 3 |
| `set(Table, string, Vector2)` | void | 3 |
| `set(Table, string, Vector3)` | void | 3 |
| `set(Table, string, Vector4)` | void | 3 |
| `set(Table, string, Wirelink)` | void | 3 |
| `setAngles(Array, float, Angles)` | void | 3 |
| `setAngles(Table, string, Angles)` | void | 3 |
| `setComplex(Array, float, Complex)` | void | 3 |
| `setComplex(Table, string, Complex)` | void | 3 |
| `setEntity(Array, float, Entity)` | void | 3 |
| `setEntity(Table, string, Entity)` | void | 3 |
| `setMatrix(Array, float, Matrix)` | void | 3 |
| `setMatrix(Table, string, Matrix)` | void | 3 |
| `setNumber(Array, float, float)` | void | 3 |
| `setNumber(Table, string, float)` | void | 3 |
| `setQuaternion(Array, float, Quaternion)` | void | 3 |
| `setQuaternion(Table, string, Quaternion)` | void | 3 |
| `setRanger(Array, float, Ranger)` | void | 3 |
| `setRanger(Table, string, Ranger)` | void | 3 |
| `setstring(Array, float, string)` | void | 3 |
| `setstring(Table, string, string)` | void | 3 |
| `setVector(Array, float, Vector3)` | void | 3 |
| `setVector(Table, string, Vector3)` | void | 3 |
| `setVector2(Array, float, Vector2)` | void | 3 |
| `setVector2(Table, string, Vector2)` | void | 3 |
| `setVector4(Array, float, Vector4)` | void | 3 |
| `setVector4(Table, string, Vector4)` | void | 3 |
| `setWirelink(Array, float, Wirelink)` | void | 3 |
| `setWirelink(Table, string, Wirelink)` | void | 3 |
| `shift(Array)` | float | 1 |
| `shift(Table)` | float | 5 |
| `shiftAngles(Array)` | Angles | 3 |
| `shiftComplex(Array)` | Complex | 3 |
| `shiftEntity(Array)` | Entity | 3 |
| `shiftMatrix(Array)` | Matrix | 3 |
| `shiftNumber(Array)` | float | 3 |
| `shiftQuaternion(Array)` | Quaternion | 3 |
| `shiftRanger(Array)` | Ranger | 3 |
| `shiftstring(Array)` | string | 3 |
| `shiftVector(Array)` | Vector3 | 3 |
| `shiftVector2(Array)` | Vector2 | 3 |
| `shiftVector4(Array)` | Vector4 | 3 |
| `shiftWirelink(Array)` | Wirelink | 3 |
| `sum(Array)` | float | 5 |
| `sum(Table)` | float | 5 |
| `table()` | Table | 1 |
| `toArray(Table)` | Array | 8 |
| `toTable(Array)` | Table | 8 |
| `toTable(Table)` | Table | 8 |
| `typeids(Table)` | Table | 8 |
| `typeidsArray(Table)` | Array | 8 |
| `unset(Array, float)` | float | 1 |
| `unset(Table, float)` | float | 5 |
| `unset(Table, string)` | float | 1 |
| `unshift(Array, Angles)` | void | 6 |
| `unshift(Array, Complex)` | void | 6 |
| `unshift(Array, Entity)` | void | 6 |
| `unshift(Array, float)` | void | 6 |
| `unshift(Array, Matrix)` | void | 6 |
| `unshift(Array, Quaternion)` | void | 6 |
| `unshift(Array, Ranger)` | void | 6 |
| `unshift(Array, string)` | void | 6 |
| `unshift(Array, Vector2)` | void | 6 |
| `unshift(Array, Vector3)` | void | 6 |
| `unshift(Array, Vector4)` | void | 6 |
| `unshift(Array, Wirelink)` | void | 6 |
| `unshiftAngles(Array, Angles)` | void | 6 |
| `unshiftComplex(Array, Complex)` | void | 6 |
| `unshiftEntity(Array, Entity)` | void | 6 |
| `unshiftMatrix(Array, Matrix)` | void | 6 |
| `unshiftNumber(Array, float)` | void | 6 |
| `unshiftQuaternion(Array, Quaternion)` | void | 6 |
| `unshiftRanger(Array, Ranger)` | void | 6 |
| `unshiftstring(Array, string)` | void | 6 |
| `unshiftVector(Array, Vector3)` | void | 6 |
| `unshiftVector2(Array, Vector2)` | void | 6 |
| `unshiftVector4(Array, Vector4)` | void | 6 |
| `unshiftWirelink(Array, Wirelink)` | void | 6 |
| `values(Table)` | Array | 10 |

## Core

| Call | Returns | Cost |
| --- | --- | ---: |
| `assert(float)` | void | 1 |
| `assert(float, string)` | void | 1 |
| `assertSoft(float)` | void | 1 |
| `assertSoft(float, string)` | void | 1 |
| `changed(string)` | float | 1 |
| `chipUsed()` | Entity | 1 |
| `connected(string)` | float | 1 |
| `curtime()` | float | 1 |
| `date()` | Table | 8 |
| `date(float)` | Table | 8 |
| `dateUTC()` | Table | 8 |
| `dateUTC(float)` | Table | 8 |
| `delta(string)` | float | 1 |
| `error(string)` | void | 1 |
| `exit()` | void | 1 |
| `falling(string)` | float | 1 |
| `first()` | float | 1 |
| `getName()` | string | 1 |
| `hardQuota()` | float | 1 |
| `hint(Angles)` | void | 8 |
| `hint(Array)` | void | 8 |
| `hint(Complex)` | void | 8 |
| `hint(Entity)` | void | 8 |
| `hint(float)` | void | 8 |
| `hint(Matrix)` | void | 8 |
| `hint(Quaternion)` | void | 8 |
| `hint(Ranger)` | void | 8 |
| `hint(string)` | void | 8 |
| `hint(Table)` | void | 8 |
| `hint(Vector2)` | void | 8 |
| `hint(Vector3)` | void | 8 |
| `hint(Vector4)` | void | 8 |
| `hint(Wirelink)` | void | 8 |
| `inputClk()` | float | 1 |
| `inputClk(string)` | float | 1 |
| `inputClkName()` | string | 1 |
| `isStrict()` | float | 1 |
| `keyClk()` | float | 1 |
| `keyClkPressed()` | float | 1 |
| `keyClkPressedBind()` | string | 1 |
| `last()` | float | 1 |
| `lastConnectedPlayer()` | Entity | 1 |
| `lastDisconnectedPlayer()` | Entity | 1 |
| `maxquota()` | float | 1 |
| `minquota()` | float | 1 |
| `opcounter()` | float | 1 |
| `ops()` | float | 1 |
| `perf()` | float | 1 |
| `perf(float)` | float | 1 |
| `playerConnectClk()` | float | 1 |
| `playerDisconnectClk()` | float | 1 |
| `print(Angles)` | void | 8 |
| `print(Array)` | void | 8 |
| `print(Complex)` | void | 8 |
| `print(Entity)` | void | 8 |
| `print(float)` | void | 8 |
| `print(Matrix)` | void | 8 |
| `print(Quaternion)` | void | 8 |
| `print(Ranger)` | void | 8 |
| `print(string)` | void | 8 |
| `print(Table)` | void | 8 |
| `print(Vector2)` | void | 8 |
| `print(Vector3)` | void | 8 |
| `print(Vector4)` | void | 8 |
| `print(Wirelink)` | void | 8 |
| `realtime()` | float | 1 |
| `removing()` | float | 1 |
| `reset()` | void | 1 |
| `rising(string)` | float | 1 |
| `setName(string)` | void | 1 |
| `setOverlayText(Angles)` | void | 8 |
| `setOverlayText(Array)` | void | 8 |
| `setOverlayText(Complex)` | void | 8 |
| `setOverlayText(Entity)` | void | 8 |
| `setOverlayText(float)` | void | 8 |
| `setOverlayText(Matrix)` | void | 8 |
| `setOverlayText(Quaternion)` | void | 8 |
| `setOverlayText(Ranger)` | void | 8 |
| `setOverlayText(string)` | void | 8 |
| `setOverlayText(Table)` | void | 8 |
| `setOverlayText(Vector2)` | void | 8 |
| `setOverlayText(Vector3)` | void | 8 |
| `setOverlayText(Vector4)` | void | 8 |
| `setOverlayText(Wirelink)` | void | 8 |
| `softQuota()` | float | 1 |
| `systime()` | float | 1 |
| `tick()` | float | 1 |
| `tickClk()` | float | 1 |
| `tickInterval()` | float | 1 |
| `tickRealInterval()` | float | 1 |
| `time()` | float | 1 |
| `useClk()` | float | 1 |

## DataSignal

| Call | Returns | Cost |
| --- | --- | ---: |
| `broadcastRemoteEvent(Table)` | float | 96 |
| `dsClearGroups()` | void | 1 |
| `dsClk()` | float | 1 |
| `dsClk(string)` | float | 1 |
| `dsClkName()` | string | 1 |
| `dsGetAngles()` | Angles | 4 |
| `dsGetArray()` | Array | 4 |
| `dsGetComplex()` | Complex | 4 |
| `dsGetEntity()` | Entity | 4 |
| `dsGetGroup()` | string | 1 |
| `dsGetGroups()` | Array | 16 |
| `dsGetMatrix()` | Matrix | 4 |
| `dsGetNumber()` | float | 4 |
| `dsGetQuaternion()` | Quaternion | 4 |
| `dsGetRanger()` | Ranger | 4 |
| `dsGetSender()` | Entity | 1 |
| `dsGetstring()` | string | 4 |
| `dsGetTable()` | Table | 4 |
| `dsGetType()` | string | 1 |
| `dsGetVector()` | Vector3 | 4 |
| `dsGetVector2()` | Vector2 | 4 |
| `dsGetVector4()` | Vector4 | 4 |
| `dsGetWirelink()` | Wirelink | 4 |
| `dsJoinGroup(string)` | void | 1 |
| `dsLeaveGroup(string)` | void | 1 |
| `dsSend(string, string, Angles)` | float | 64 |
| `dsSend(string, string, Array)` | float | 64 |
| `dsSend(string, string, Complex)` | float | 64 |
| `dsSend(string, string, Entity)` | float | 64 |
| `dsSend(string, string, float)` | float | 64 |
| `dsSend(string, string, Matrix)` | float | 64 |
| `dsSend(string, string, Quaternion)` | float | 64 |
| `dsSend(string, string, Ranger)` | float | 64 |
| `dsSend(string, string, string)` | float | 64 |
| `dsSend(string, string, Table)` | float | 64 |
| `dsSend(string, string, Vector2)` | float | 64 |
| `dsSend(string, string, Vector3)` | float | 64 |
| `dsSend(string, string, Vector4)` | float | 64 |
| `dsSend(string, string, Wirelink)` | float | 64 |
| `dsSendDirect(string, Array, Angles)` | float | 64 |
| `dsSendDirect(string, Array, Array)` | float | 64 |
| `dsSendDirect(string, Array, Complex)` | float | 64 |
| `dsSendDirect(string, Array, Entity)` | float | 64 |
| `dsSendDirect(string, Array, float)` | float | 64 |
| `dsSendDirect(string, Array, Matrix)` | float | 64 |
| `dsSendDirect(string, Array, Quaternion)` | float | 64 |
| `dsSendDirect(string, Array, Ranger)` | float | 64 |
| `dsSendDirect(string, Array, string)` | float | 64 |
| `dsSendDirect(string, Array, Table)` | float | 64 |
| `dsSendDirect(string, Array, Vector2)` | float | 64 |
| `dsSendDirect(string, Array, Vector3)` | float | 64 |
| `dsSendDirect(string, Array, Vector4)` | float | 64 |
| `dsSendDirect(string, Array, Wirelink)` | float | 64 |
| `dsSendDirect(string, Entity, Angles)` | float | 32 |
| `dsSendDirect(string, Entity, Array)` | float | 32 |
| `dsSendDirect(string, Entity, Complex)` | float | 32 |
| `dsSendDirect(string, Entity, Entity)` | float | 32 |
| `dsSendDirect(string, Entity, float)` | float | 32 |
| `dsSendDirect(string, Entity, Matrix)` | float | 32 |
| `dsSendDirect(string, Entity, Quaternion)` | float | 32 |
| `dsSendDirect(string, Entity, Ranger)` | float | 32 |
| `dsSendDirect(string, Entity, string)` | float | 32 |
| `dsSendDirect(string, Entity, Table)` | float | 32 |
| `dsSendDirect(string, Entity, Vector2)` | float | 32 |
| `dsSendDirect(string, Entity, Vector3)` | float | 32 |
| `dsSendDirect(string, Entity, Vector4)` | float | 32 |
| `dsSendDirect(string, Entity, Wirelink)` | float | 32 |
| `sendRemoteEvent(Entity, Table)` | float | 64 |

## Entity

| Call | Returns | Cost |
| --- | --- | ---: |
| `aabbWorldMax(Entity)` | Vector3 | 1 |
| `aabbWorldMin(Entity)` | Vector3 | 1 |
| `aabbWorldSize(Entity)` | Vector3 | 1 |
| `aimEntity(Entity)` | Entity | 1 |
| `aimNormal(Entity)` | Vector3 | 1 |
| `aimPos(Entity)` | Vector3 | 1 |
| `ammoCount(Entity)` | float | 1 |
| `angles(Entity)` | Angles | 1 |
| `angVel(Entity)` | Angles | 1 |
| `angVelVector(Entity)` | Vector3 | 1 |
| `bearing(Entity, Vector3)` | float | 1 |
| `bone(Entity, float)` | Entity | 1 |
| `boneCount(Entity)` | float | 4 |
| `bones(Entity)` | Array | 64 |
| `boxCenter(Entity)` | Vector3 | 1 |
| `boxMax(Entity)` | Vector3 | 1 |
| `boxMin(Entity)` | Vector3 | 1 |
| `boxSize(Entity)` | Vector3 | 1 |
| `canPhysgun(Entity)` | float | 1 |
| `canTool(Entity)` | float | 1 |
| `children(Entity)` | Array | 64 |
| `clip1(Entity)` | float | 1 |
| `clip1Size(Entity)` | float | 1 |
| `clip2(Entity)` | float | 1 |
| `deaths(Entity)` | float | 4 |
| `distance(Entity, Entity)` | float | 1 |
| `distance2(Entity, Entity)` | float | 1 |
| `driver(Entity)` | Entity | 1 |
| `elevation(Entity, Vector3)` | float | 1 |
| `entity()` | Entity | 1 |
| `entity(float)` | Entity | 32 |
| `eye(Entity)` | Vector3 | 1 |
| `eyeAngles(Entity)` | Angles | 1 |
| `eyeAnglesVehicle(Entity)` | Angles | 1 |
| `forward(Entity)` | Vector3 | 1 |
| `frags(Entity)` | float | 4 |
| `getAlpha(Entity)` | float | 1 |
| `getBoneName(Entity, float)` | string | 1 |
| `getClass(Entity)` | string | 1 |
| `getColor(Entity)` | Vector3 | 1 |
| `getColor4(Entity)` | Vector4 | 1 |
| `getConnectedEntities(Entity)` | Array | 64 |
| `getForwardSpeed(Entity)` | float | 4 |
| `getModelScale(Entity)` | float | 1 |
| `getName(Entity)` | string | 1 |
| `getSideSpeed(Entity)` | float | 4 |
| `getUpSpeed(Entity)` | float | 4 |
| `hasWeapon(Entity, string)` | float | 12 |
| `heading(Entity, Vector3)` | Angles | 1 |
| `health(Entity)` | float | 1 |
| `height(Entity)` | float | 1 |
| `id(Entity)` | string | 1 |
| `inertia(Entity)` | Vector3 | 1 |
| `inNoclip(Entity)` | float | 4 |
| `inVehicle(Entity)` | float | 1 |
| `isAlive(Entity)` | float | 1 |
| `isAsleep(Entity)` | float | 1 |
| `isCrouch(Entity)` | float | 4 |
| `isFrozen(Entity)` | float | 1 |
| `isGravityEnabled(Entity)` | float | 1 |
| `isNPC(Entity)` | float | 4 |
| `isOnGround(Entity)` | float | 1 |
| `isPlayer(Entity)` | float | 1 |
| `isRagdoll(Entity)` | float | 4 |
| `isUnderWater(Entity)` | float | 1 |
| `isValid(Entity)` | float | 1 |
| `isValidPhysics(Entity)` | float | 1 |
| `isVehicle(Entity)` | float | 1 |
| `isWeapon(Entity)` | float | 4 |
| `isWorld(Entity)` | float | 1 |
| `mass(Entity)` | float | 1 |
| `massCenter(Entity)` | Vector3 | 1 |
| `massCenterL(Entity)` | Vector3 | 1 |
| `matrix(Entity)` | Matrix | 1 |
| `maxHealth(Entity)` | float | 1 |
| `model(Entity)` | string | 1 |
| `name(Entity)` | string | 1 |
| `nearestPoint(Entity, Vector3)` | Vector3 | 1 |
| `noentity()` | Entity | 1 |
| `owner()` | Entity | 1 |
| `owner(Entity)` | Entity | 1 |
| `parent(Entity)` | Entity | 1 |
| `ping(Entity)` | float | 4 |
| `player()` | Entity | 1 |
| `player(float)` | Entity | 32 |
| `pos(Entity)` | Vector3 | 1 |
| `quat(Entity)` | Quaternion | 1 |
| `radius(Entity)` | float | 1 |
| `right(Entity)` | Vector3 | 1 |
| `shootPos(Entity)` | Vector3 | 1 |
| `steamID(Entity)` | string | 1 |
| `steamID64(Entity)` | string | 1 |
| `surfaceArea(Entity)` | float | 4 |
| `toLocal(Entity, Angles)` | Angles | 1 |
| `toLocal(Entity, Vector3)` | Vector3 | 1 |
| `toLocal(Vector3, Vector3, Angles)` | Vector3 | 1 |
| `toLocalAxis(Entity, Vector3)` | Vector3 | 1 |
| `toWorld(Entity, Angles)` | Angles | 1 |
| `toWorld(Entity, Vector3)` | Vector3 | 1 |
| `toWorld(Vector3, Vector3, Angles)` | Vector3 | 1 |
| `toWorldAxis(Entity, Vector3)` | Vector3 | 1 |
| `typeName(Entity)` | string | 1 |
| `up(Entity)` | Vector3 | 1 |
| `vehicle(Entity)` | Entity | 1 |
| `vel(Entity)` | Vector3 | 1 |
| `velAtPoint(Entity, Vector3)` | Vector3 | 1 |
| `velGroundSpeed(Entity)` | float | 4 |
| `velL(Entity)` | Vector3 | 1 |
| `volume(Entity)` | float | 1 |
| `weapon(Entity)` | Entity | 1 |
| `weapon(Entity, string)` | Entity | 12 |
| `weapons(Entity)` | Array | 64 |

## Find

| Call | Returns | Cost |
| --- | --- | ---: |
| `findAllowClass(string)` | void | 4 |
| `findAllowEntities(Array)` | void | 64 |
| `findAllowEntity(Entity)` | void | 4 |
| `findAllowModel(string)` | void | 4 |
| `findAllowPlayer(Entity)` | void | 4 |
| `findAllowPlayerProps(Entity)` | void | 4 |
| `findByClass(string)` | float | 200 |
| `findByModel(string)` | float | 200 |
| `findByName(string)` | float | 200 |
| `findCanQuery()` | float | 1 |
| `findClearBlackClassList()` | void | 8 |
| `findClearBlackEntityList()` | void | 8 |
| `findClearBlackList()` | void | 8 |
| `findClearBlackModelList()` | void | 8 |
| `findClearBlackPlayerPropList()` | void | 8 |
| `findClearWhiteClassList()` | void | 8 |
| `findClearWhiteEntityList()` | void | 8 |
| `findClearWhiteList()` | void | 8 |
| `findClearWhiteModelList()` | void | 8 |
| `findClearWhitePlayerPropList()` | void | 8 |
| `findClipFromBox(Vector3, Vector3)` | float | 20 |
| `findClipFromClass(string)` | float | 20 |
| `findClipFromEntities(Array)` | float | 80 |
| `findClipFromEntity(Entity)` | float | 20 |
| `findClipFromModel(string)` | float | 20 |
| `findClipFromName(string)` | float | 20 |
| `findClipFromPlayerProps(Entity)` | float | 64 |
| `findClipFromSphere(Vector3, float)` | float | 20 |
| `findClipToBox(Vector3, Vector3)` | float | 20 |
| `findClipToClass(string)` | float | 20 |
| `findClipToEntities(Array)` | float | 80 |
| `findClipToEntity(Entity)` | float | 20 |
| `findClipToModel(string)` | float | 20 |
| `findClipToName(string)` | float | 20 |
| `findClipToPlayerProps(Entity)` | float | 64 |
| `findClipToRegion(Vector3, Vector3)` | float | 32 |
| `findClipToSphere(Vector3, float)` | float | 20 |
| `findClosest(Vector3)` | Entity | 24 |
| `findCount()` | float | 1 |
| `findDisallowClass(string)` | void | 4 |
| `findDisallowEntities(Array)` | void | 64 |
| `findDisallowEntity(Entity)` | void | 4 |
| `findDisallowModel(string)` | void | 4 |
| `findDisallowPlayer(Entity)` | void | 4 |
| `findDisallowPlayerProps(Entity)` | void | 4 |
| `findExcludeClass(string)` | void | 4 |
| `findExcludeEntities(Array)` | void | 64 |
| `findExcludeEntity(Entity)` | void | 4 |
| `findExcludeModel(string)` | void | 4 |
| `findExcludePlayer(Entity)` | void | 4 |
| `findExcludePlayerProps(Entity)` | void | 4 |
| `findInBox(Vector3, Vector3)` | float | 160 |
| `findIncludeClass(string)` | void | 4 |
| `findIncludeEntities(Array)` | void | 64 |
| `findIncludeEntity(Entity)` | void | 4 |
| `findIncludeModel(string)` | void | 4 |
| `findIncludePlayer(Entity)` | void | 4 |
| `findIncludePlayerProps(Entity)` | void | 4 |
| `findInCone(Vector3, Vector3, float, float)` | float | 160 |
| `findInSphere(Vector3, float)` | float | 160 |
| `findMax()` | float | 1 |
| `findPlayerByName(string)` | Entity | 32 |
| `findPlayerBySteamID64(string)` | Entity | 32 |
| `findResult(float)` | Entity | 1 |
| `findSortByDistance(Vector3)` | float | 64 |
| `findToArray()` | Array | 32 |
| `findToTable()` | Table | 32 |
| `findUpdateRate()` | float | 1 |

## Graphics

| Call | Returns | Cost |
| --- | --- | ---: |
| `containsPoint(EgpObject, Vector2)` | float | 16 |
| `copyFrom(EgpObject, EgpObject)` | void | 16 |
| `draw(EgpObject)` | void | 16 |
| `egp3DTracker(Wirelink, float, Vector3)` | EgpObject | 12 |
| `egp3DTracker(Wirelink, float, Vector3, float)` | EgpObject | 12 |
| `egpAddVertices(Wirelink, float, Array)` | void | 12 |
| `egpAlign(Wirelink, float, float)` | void | 8 |
| `egpAlign(Wirelink, float, float, float)` | void | 8 |
| `egpAlpha(Wirelink, float)` | float | 1 |
| `egpAlpha(Wirelink, float, float)` | void | 8 |
| `egpAngle(Wirelink, float)` | float | 1 |
| `egpAngle(Wirelink, float, float)` | void | 8 |
| `egpAngle(Wirelink, float, Vector2, Vector2, float)` | void | 8 |
| `egpBox(Wirelink, float, Vector2, Vector2)` | EgpObject | 8 |
| `egpBoxOutline(Wirelink, float, Vector2, Vector2)` | EgpObject | 8 |
| `egpBytesLeft()` | float | 4 |
| `egpCanSendUmsg()` | float | 4 |
| `egpCircle(Wirelink, float, Vector2, Vector2)` | EgpObject | 8 |
| `egpCircleOutline(Wirelink, float, Vector2, Vector2)` | EgpObject | 8 |
| `egpClear(Wirelink)` | void | 16 |
| `egpClearQueue()` | float | 4 |
| `egpColor(Wirelink, float)` | Vector3 | 1 |
| `egpColor(Wirelink, float, float, float, float)` | void | 8 |
| `egpColor(Wirelink, float, float, float, float, float)` | void | 8 |
| `egpColor(Wirelink, float, Vector3)` | void | 8 |
| `egpColor(Wirelink, float, Vector4)` | void | 8 |
| `egpColor4(Wirelink, float)` | Vector4 | 1 |
| `egpConnectedUsers(Wirelink)` | Array | 32 |
| `egpCopy(Wirelink, float, EgpObject)` | EgpObject | 32 |
| `egpCopy(Wirelink, float, float)` | EgpObject | 32 |
| `egpCursor(Wirelink, Entity)` | Vector2 | 12 |
| `egpDrawTopLeft(Wirelink, float)` | void | 8 |
| `egpFidelity(Wirelink, float)` | float | 1 |
| `egpFidelity(Wirelink, float, float)` | void | 8 |
| `egpFiltering(Wirelink, float, float)` | void | 8 |
| `egpFont(Wirelink, float, string)` | void | 8 |
| `egpFont(Wirelink, float, string, float)` | void | 8 |
| `egpGlobalFiltering(Wirelink, float)` | void | 8 |
| `egpGlobalPos(Wirelink, float)` | Vector3 | 1 |
| `egpGlobalVertices(Wirelink, float)` | Array | 32 |
| `egpHasObject(Wirelink, EgpObject)` | float | 1 |
| `egpHasObject(Wirelink, float)` | float | 1 |
| `egpHudEnable(Wirelink, float)` | void | 8 |
| `egpHudToggle(Wirelink)` | void | 16 |
| `egpLine(Wirelink, float, Vector2, Vector2)` | EgpObject | 8 |
| `egpLineStrip(Wirelink, float, Array)` | EgpObject | 12 |
| `egpLineStrip(Wirelink, float, Vector2, Vector2)` | EgpObject | 10 |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2)` | EgpObject | 11 |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 12 |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 13 |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 14 |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 15 |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 16 |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 17 |
| `egpLineStrip(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 18 |
| `egpLoadFrame(Wirelink, float)` | void | 96 |
| `egpLoadFrame(Wirelink, string)` | void | 96 |
| `egpMaterial(Wirelink, float)` | string | 1 |
| `egpMaterial(Wirelink, float, string)` | void | 8 |
| `egpMaterialFromScreen(Wirelink, float, Entity)` | void | 12 |
| `egpMaxObjects()` | float | 4 |
| `egpMaxUmsgPerSecond()` | float | 4 |
| `egpNumObjects(Wirelink)` | float | 1 |
| `egpObject(Wirelink, float)` | EgpObject | 1 |
| `egpObjectContainsPoint(Wirelink, float, Vector2)` | float | 16 |
| `egpObjectIndexes(Wirelink)` | Array | 32 |
| `egpObjectType(Wirelink, float)` | string | 1 |
| `egpObjectTypes(Wirelink)` | Array | 32 |
| `egpOrder(Wirelink, float)` | float | 1 |
| `egpOrder(Wirelink, float, float)` | void | 8 |
| `egpOrderAbove(Wirelink, float, float)` | void | 8 |
| `egpOrderBelow(Wirelink, float, float)` | void | 8 |
| `egpOrigin(Wirelink)` | Vector2 | 1 |
| `egpParent(Wirelink, EgpObject, EgpObject)` | void | 8 |
| `egpParent(Wirelink, float)` | float | 1 |
| `egpParent(Wirelink, float, Entity)` | void | 12 |
| `egpParent(Wirelink, float, float)` | void | 8 |
| `egpParentToCursor(Wirelink, float)` | void | 8 |
| `egpPoly(Wirelink, float, Array)` | EgpObject | 12 |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2)` | EgpObject | 11 |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 12 |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 13 |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 14 |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 15 |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 16 |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 17 |
| `egpPoly(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 18 |
| `egpPolyOutline(Wirelink, float, Array)` | EgpObject | 12 |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2)` | EgpObject | 11 |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 12 |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 13 |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 14 |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 15 |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 16 |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 17 |
| `egpPolyOutline(Wirelink, float, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | EgpObject | 18 |
| `egpPos(Wirelink, float)` | Vector2 | 1 |
| `egpPos(Wirelink, float, Vector2)` | void | 8 |
| `egpPos(Wirelink, float, Vector3)` | void | 8 |
| `egpQueue()` | float | 4 |
| `egpQueueClk()` | float | 4 |
| `egpQueueClk(Entity)` | float | 1 |
| `egpQueueClk(Wirelink)` | float | 1 |
| `egpQueueClkPly(Entity)` | float | 1 |
| `egpQueuePlayer()` | Entity | 1 |
| `egpQueueScreen()` | Entity | 1 |
| `egpQueueScreenWirelink()` | Wirelink | 1 |
| `egpRadius(Wirelink, float)` | float | 1 |
| `egpRadius(Wirelink, float, float)` | void | 8 |
| `egpRemove(Wirelink, EgpObject)` | void | 8 |
| `egpRemove(Wirelink, float)` | void | 8 |
| `egpResolution(Wirelink, Vector2, Vector2)` | void | 8 |
| `egpRoundedBox(Wirelink, float, Vector2, Vector2)` | EgpObject | 8 |
| `egpRoundedBoxOutline(Wirelink, float, Vector2, Vector2)` | EgpObject | 8 |
| `egpRunOnQueue(Wirelink, float)` | void | 8 |
| `egpSaveFrame(Wirelink, float)` | void | 96 |
| `egpSaveFrame(Wirelink, string)` | void | 96 |
| `egpScale(Wirelink, Vector2, Vector2)` | void | 8 |
| `egpScrH()` | float | 4 |
| `egpScrH(Entity)` | float | 1 |
| `egpScrSize()` | Vector2 | 1 |
| `egpScrSize(Entity)` | Vector2 | 1 |
| `egpScrW()` | float | 4 |
| `egpScrW(Entity)` | float | 1 |
| `egpSetText(Wirelink, float, string)` | void | 8 |
| `egpSize(Wirelink)` | Vector2 | 1 |
| `egpSize(Wirelink, float)` | Vector2 | 1 |
| `egpSize(Wirelink, float, float)` | void | 8 |
| `egpSize(Wirelink, float, Vector2)` | void | 8 |
| `egpSizeNum(Wirelink, float)` | float | 1 |
| `egpText(Wirelink, float, string, Vector2)` | EgpObject | 12 |
| `egpTextLayout(Wirelink, float, string, Vector2, Vector2)` | EgpObject | 16 |
| `egpToWorld(Wirelink, Vector2)` | Vector3 | 8 |
| `egpTrackerParent(Wirelink, float)` | Entity | 1 |
| `egpTriangle(Wirelink, float, Vector2, Vector2, Vector2)` | EgpObject | 10 |
| `egpTriangleOutline(Wirelink, float, Vector2, Vector2, Vector2)` | EgpObject | 10 |
| `egpUnParent(Wirelink, float)` | void | 8 |
| `egpVertices(Wirelink, float)` | Array | 32 |
| `egpWedge(Wirelink, float, Vector2, Vector2)` | EgpObject | 8 |
| `egpWedgeOutline(Wirelink, float, Vector2, Vector2)` | EgpObject | 8 |
| `getAlpha(EgpObject)` | float | 16 |
| `getAngle(EgpObject)` | float | 16 |
| `getColor(EgpObject)` | Vector3 | 16 |
| `getColor4(EgpObject)` | Vector4 | 16 |
| `getFidelity(EgpObject)` | float | 16 |
| `getMaterial(EgpObject)` | string | 16 |
| `getObjectType(EgpObject)` | string | 16 |
| `getOrder(EgpObject)` | float | 16 |
| `getPos(EgpObject)` | Vector2 | 16 |
| `getPosAng(EgpObject)` | Vector3 | 16 |
| `getRadius(EgpObject)` | float | 16 |
| `getSize(EgpObject)` | Vector2 | 16 |
| `getSizeNum(EgpObject)` | float | 16 |
| `getVertices(EgpObject)` | Array | 16 |
| `globalPos(EgpObject)` | Vector3 | 16 |
| `globalVertices(EgpObject)` | Array | 16 |
| `hide(EgpObject)` | void | 16 |
| `isVisible(EgpObject)` | float | 16 |
| `modify(EgpObject, Table)` | EgpObject | 128 |
| `noEgpObject()` | EgpObject | 1 |
| `parent(EgpObject)` | EgpObject | 16 |
| `parentIndex(EgpObject)` | float | 16 |
| `parentTo(EgpObject, EgpObject)` | void | 16 |
| `parentTo(EgpObject, float)` | void | 16 |
| `parentToCursor(EgpObject)` | void | 16 |
| `remove(EgpObject)` | void | 16 |
| `rotateAroundAxis(EgpObject, Vector2, Vector2, float)` | void | 16 |
| `setAlign(EgpObject, float)` | void | 16 |
| `setAlign(EgpObject, float, float)` | void | 16 |
| `setAlpha(EgpObject, float)` | void | 16 |
| `setAngle(EgpObject, float)` | void | 16 |
| `setColor(EgpObject, float, float, float, float)` | void | 16 |
| `setColor(EgpObject, Vector3)` | void | 16 |
| `setColor(EgpObject, Vector4)` | void | 16 |
| `setFidelity(EgpObject, float)` | void | 16 |
| `setFiltering(EgpObject, float)` | void | 16 |
| `setFont(EgpObject, string)` | void | 16 |
| `setFont(EgpObject, string, float)` | void | 16 |
| `setMaterial(EgpObject, string)` | void | 16 |
| `setMaterialFromScreen(EgpObject, Entity)` | void | 16 |
| `setOrder(EgpObject, float)` | void | 16 |
| `setOrderAbove(EgpObject, EgpObject)` | void | 16 |
| `setOrderBelow(EgpObject, EgpObject)` | void | 16 |
| `setPos(EgpObject, float, float)` | void | 16 |
| `setPos(EgpObject, float, float, float)` | void | 16 |
| `setPos(EgpObject, float, float, float, float)` | void | 16 |
| `setPos(EgpObject, Vector2)` | void | 16 |
| `setPos(EgpObject, Vector3)` | void | 16 |
| `setSize(EgpObject, float)` | void | 16 |
| `setSize(EgpObject, float, float)` | void | 16 |
| `setSize(EgpObject, Vector2)` | void | 16 |
| `setText(EgpObject, string)` | void | 16 |
| `setText(EgpObject, string, string, float)` | void | 16 |
| `setVertices(EgpObject, Array)` | void | 16 |
| `setVertices(EgpObject, Vector2, Vector2)` | void | 16 |
| `setVertices(EgpObject, Vector2, Vector2, Vector2)` | void | 16 |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2)` | void | 16 |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 16 |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 16 |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 16 |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 16 |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 16 |
| `setVertices(EgpObject, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2, Vector2)` | void | 16 |
| `toString(EgpObject)` | string | 16 |
| `trackerParent(EgpObject)` | Entity | 16 |
| `trackerParent(EgpObject, Entity)` | void | 16 |
| `unparent(EgpObject)` | void | 16 |

## Math

| Call | Returns | Cost |
| --- | --- | ---: |
| `abs(float)` | float | 1 |
| `acos(float)` | float | 1 |
| `acosr(float)` | float | 1 |
| `asin(float)` | float | 1 |
| `asinr(float)` | float | 1 |
| `atan(float)` | float | 1 |
| `atan(float, float)` | float | 1 |
| `atan2(float, float)` | float | 1 |
| `atan2r(float, float)` | float | 1 |
| `atanr(float)` | float | 1 |
| `atanr(float, float)` | float | 1 |
| `cbrt(float)` | float | 1 |
| `ceil(float)` | float | 1 |
| `ceil(float, float)` | float | 1 |
| `ceiling(float)` | float | 1 |
| `clamp(float, float, float)` | float | 1 |
| `cos(float)` | float | 1 |
| `cosh(float)` | float | 1 |
| `coshr(float)` | float | 1 |
| `cosr(float)` | float | 1 |
| `cot(float)` | float | 1 |
| `coth(float)` | float | 1 |
| `cothr(float)` | float | 1 |
| `cotr(float)` | float | 1 |
| `csc(float)` | float | 1 |
| `csch(float)` | float | 1 |
| `cschr(float)` | float | 1 |
| `cscr(float)` | float | 1 |
| `e()` | float | 1 |
| `exp(float)` | float | 1 |
| `factorial(float)` | float | 1 |
| `finite(float)` | float | 1 |
| `floor(float)` | float | 1 |
| `floor(float, float)` | float | 1 |
| `frac(float)` | float | 1 |
| `inrange(float, float, float)` | float | 1 |
| `int(float)` | float | 1 |
| `isFinite(float)` | float | 1 |
| `isinf(float)` | float | 1 |
| `isnan(float)` | float | 1 |
| `lerp(float, float, float)` | float | 1 |
| `ln(float)` | float | 1 |
| `log(float)` | float | 1 |
| `log(float, float)` | float | 1 |
| `log10(float)` | float | 1 |
| `log2(float)` | float | 1 |
| `math.Acos(float)` | float | 1 |
| `math.Asin(float)` | float | 1 |
| `math.Atan(float)` | float | 1 |
| `math.Atan2(float, float)` | float | 1 |
| `math.Cos(float)` | float | 1 |
| `math.Cosh(float)` | float | 1 |
| `math.Lerp(float, float, float)` | float | 1 |
| `math.Sin(float)` | float | 1 |
| `math.Sinh(float)` | float | 1 |
| `math.Tan(float)` | float | 1 |
| `math.Tanh(float)` | float | 1 |
| `max(float, float)` | float | 1 |
| `max(float, float, float)` | float | 1 |
| `max(float, float, float, float)` | float | 1 |
| `min(float, float)` | float | 1 |
| `min(float, float, float)` | float | 1 |
| `min(float, float, float, float)` | float | 1 |
| `mix(float, float, float)` | float | 1 |
| `mod(float, float)` | float | 1 |
| `pi()` | float | 1 |
| `pow(float, float)` | float | 1 |
| `randint(float)` | float | 1 |
| `randint(float, float)` | float | 1 |
| `random()` | float | 1 |
| `random(float)` | float | 1 |
| `random(float, float)` | float | 1 |
| `remap(float, float, float, float, float)` | float | 1 |
| `root(float, float)` | float | 1 |
| `round(float)` | float | 1 |
| `round(float, float)` | float | 1 |
| `sec(float)` | float | 1 |
| `sech(float)` | float | 1 |
| `sechr(float)` | float | 1 |
| `secr(float)` | float | 1 |
| `sign(float)` | float | 1 |
| `sin(float)` | float | 1 |
| `sinh(float)` | float | 1 |
| `sinhr(float)` | float | 1 |
| `sinr(float)` | float | 1 |
| `sqrt(float)` | float | 1 |
| `tan(float)` | float | 1 |
| `tanh(float)` | float | 1 |
| `tanhr(float)` | float | 1 |
| `tanr(float)` | float | 1 |
| `toDeg(float)` | float | 1 |
| `toRad(float)` | float | 1 |
| `trunc(float)` | float | 1 |
| `wrap(float, float)` | float | 1 |

## NPC

| Call | Returns | Cost |
| --- | --- | ---: |
| `npcFace(Entity, Vector3)` | float | 64 |
| `npcGoRun(Entity, Vector3)` | float | 64 |
| `npcGoWalk(Entity, Vector3)` | float | 64 |
| `npcStop(Entity)` | float | 24 |

## Physics

| Call | Returns | Cost |
| --- | --- | ---: |
| `applyAngForce(Angles)` | float | 20 |
| `applyAngForce(Entity, Angles)` | float | 20 |
| `applyAngForce(Entity, Vector3)` | float | 20 |
| `applyForce(Entity, Vector3)` | float | 20 |
| `applyForce(Vector3)` | float | 20 |
| `applyOffsetForce(Entity, Vector3, Vector3)` | float | 20 |
| `applyOffsetForce(Vector3, Vector3)` | float | 20 |
| `applyTorque(Entity, Vector3)` | float | 20 |
| `applyTorque(Vector3)` | float | 20 |
| `axis(Entity, Entity)` | float | 120 |
| `ballsocket(Entity, Entity)` | float | 120 |
| `constraintBreak(Entity, Entity)` | float | 30 |
| `hasConstraints(Entity)` | float | 1 |
| `isConstrained(Entity)` | float | 1 |
| `isConstrainedTo(Entity, Entity)` | float | 30 |
| `propDrag(Entity, float)` | float | 20 |
| `propDraw(Entity, float)` | float | 20 |
| `propFreeze(Entity, float)` | float | 20 |
| `propGravity(Entity, float)` | float | 20 |
| `propSetAngVelocity(Entity, Vector3)` | float | 20 |
| `propSetAngVelocityInstant(Entity, Vector3)` | float | 20 |
| `propSetVelocity(Entity, Vector3)` | float | 20 |
| `propSetVelocityInstant(Entity, Vector3)` | float | 20 |
| `propSleep(Entity, float)` | float | 20 |
| `rope(Entity, Entity)` | float | 120 |
| `setAlpha(Entity, float)` | float | 20 |
| `setAng(Entity, Angles)` | float | 20 |
| `setAngVelocity(Entity, Vector3)` | float | 20 |
| `setAngVelocityInstant(Entity, Vector3)` | float | 20 |
| `setColor(Entity, float, float, float)` | float | 20 |
| `setColor(Entity, float, float, float, float)` | float | 20 |
| `setColor(Entity, Vector3)` | float | 20 |
| `setColor(Entity, Vector3, float)` | float | 20 |
| `setColor(Entity, Vector4)` | float | 20 |
| `setColor(float, float, float)` | float | 20 |
| `setDrag(Entity, float)` | float | 20 |
| `setLocalAng(Entity, Angles)` | float | 20 |
| `setLocalPos(Entity, Vector3)` | float | 20 |
| `setMass(Entity, float)` | float | 20 |
| `setMass(float)` | float | 20 |
| `setPos(Entity, Vector3)` | float | 20 |
| `setVelocity(Entity, Vector3)` | float | 20 |
| `setVelocityInstant(Entity, Vector3)` | float | 20 |
| `weld(Entity, Entity)` | float | 120 |

## Player

| Call | Returns | Cost |
| --- | --- | ---: |
| `deathClk()` | float | 1 |
| `lastDeathAttacker()` | Entity | 1 |
| `lastDeathInflictor()` | Entity | 1 |
| `lastDeathTime()` | float | 1 |
| `lastDeathVictim()` | Entity | 1 |
| `lastSpawnedPlayer()` | Entity | 1 |
| `lastSpawnTime()` | float | 1 |
| `spawnClk()` | float | 1 |

## Server

| Call | Returns | Cost |
| --- | --- | ---: |
| `gamemode()` | string | 1 |
| `gravity()` | float | 1 |
| `hostname()` | string | 1 |
| `isDedicated()` | float | 1 |
| `isSinglePlayer()` | float | 1 |
| `keyAttack1(Entity)` | float | 1 |
| `keyAttack2(Entity)` | float | 1 |
| `keyBack(Entity)` | float | 1 |
| `keyDuck(Entity)` | float | 1 |
| `keyForward(Entity)` | float | 1 |
| `keyJump(Entity)` | float | 1 |
| `keyLeft(Entity)` | float | 1 |
| `keyPressed(Entity, string)` | float | 1 |
| `keyReload(Entity)` | float | 1 |
| `keyRight(Entity)` | float | 1 |
| `keySprint(Entity)` | float | 1 |
| `keyUse(Entity)` | float | 1 |
| `keyWalk(Entity)` | float | 1 |
| `map()` | string | 1 |
| `maxPlayers()` | float | 1 |
| `numPlayers()` | float | 1 |
| `players()` | Array | 32 |

## Signal

| Call | Returns | Cost |
| --- | --- | ---: |
| `gDelete(string)` | void | 1 |
| `gDelete(string, string)` | void | 1 |
| `gDeleteAll()` | void | 1 |
| `gDeleteAll(string)` | void | 1 |
| `gGetAngles(string)` | Angles | 5 |
| `gGetAngles(string, string)` | Angles | 5 |
| `gGetComplex(string)` | Complex | 5 |
| `gGetComplex(string, string)` | Complex | 5 |
| `gGetEntity(string)` | Entity | 5 |
| `gGetEntity(string, string)` | Entity | 5 |
| `gGetGroup()` | string | 1 |
| `gGetMatrix(string)` | Matrix | 5 |
| `gGetMatrix(string, string)` | Matrix | 5 |
| `gGetNumber(string)` | float | 1 |
| `gGetNumber(string, string)` | float | 5 |
| `gGetQuaternion(string)` | Quaternion | 5 |
| `gGetQuaternion(string, string)` | Quaternion | 5 |
| `gGetRanger(string)` | Ranger | 5 |
| `gGetRanger(string, string)` | Ranger | 5 |
| `gGetString(string)` | string | 1 |
| `gGetstring(string, string)` | string | 5 |
| `gGetVector(string)` | Vector3 | 1 |
| `gGetVector(string, string)` | Vector3 | 5 |
| `gGetVector2(string)` | Vector2 | 5 |
| `gGetVector2(string, string)` | Vector2 | 5 |
| `gGetVector4(string)` | Vector4 | 5 |
| `gGetVector4(string, string)` | Vector4 | 5 |
| `gGetWirelink(string)` | Wirelink | 5 |
| `gGetWirelink(string, string)` | Wirelink | 5 |
| `gRemoveAll()` | void | 1 |
| `gResetGroup()` | void | 1 |
| `gSetAngles(string, Angles)` | void | 5 |
| `gSetAngles(string, string, Angles)` | void | 5 |
| `gSetComplex(string, Complex)` | void | 5 |
| `gSetComplex(string, string, Complex)` | void | 5 |
| `gSetEntity(string, Entity)` | void | 5 |
| `gSetEntity(string, string, Entity)` | void | 5 |
| `gSetGroup(string)` | void | 1 |
| `gSetMatrix(string, Matrix)` | void | 5 |
| `gSetMatrix(string, string, Matrix)` | void | 5 |
| `gSetNumber(string, float)` | void | 1 |
| `gSetNumber(string, string, float)` | void | 5 |
| `gSetQuaternion(string, Quaternion)` | void | 5 |
| `gSetQuaternion(string, string, Quaternion)` | void | 5 |
| `gSetRanger(string, Ranger)` | void | 5 |
| `gSetRanger(string, string, Ranger)` | void | 5 |
| `gSetString(string, string)` | void | 1 |
| `gSetstring(string, string, string)` | void | 5 |
| `gSetVector(string, string, Vector3)` | void | 5 |
| `gSetVector(string, Vector3)` | void | 1 |
| `gSetVector2(string, string, Vector2)` | void | 5 |
| `gSetVector2(string, Vector2)` | void | 5 |
| `gSetVector4(string, string, Vector4)` | void | 5 |
| `gSetVector4(string, Vector4)` | void | 5 |
| `gSetWirelink(string, string, Wirelink)` | void | 5 |
| `gSetWirelink(string, Wirelink)` | void | 5 |
| `signalClk()` | float | 1 |
| `signalClk(string)` | float | 1 |
| `signalGetGroup()` | string | 1 |
| `signalGroup()` | string | 1 |
| `signalName()` | string | 1 |
| `signalSend(string, float)` | void | 50 |
| `signalSendDirect(Entity, string, float)` | void | 20 |
| `signalSendDirect(string, Entity)` | void | 20 |
| `signalSender()` | Entity | 1 |
| `signalSetGroup(string)` | void | 1 |

## Sound

| Call | Returns | Cost |
| --- | --- | ---: |
| `soundPitch(float, float)` | void | 1 |
| `soundPlay(float, float, string)` | void | 48 |
| `soundPlaying(float)` | float | 1 |
| `soundPurge()` | void | 1 |
| `soundStop(float)` | void | 1 |
| `soundVolume(float, float)` | void | 1 |

## Spawn

| Call | Returns | Cost |
| --- | --- | ---: |
| `holoAlpha(float, float)` | void | 1 |
| `holoAmount()` | float | 1 |
| `holoAng(float)` | Angles | 1 |
| `holoAng(float, Angles)` | void | 1 |
| `holoCanCreate()` | float | 1 |
| `holoColor(float)` | Vector3 | 1 |
| `holoColor(float, Vector3)` | void | 8 |
| `holoColor(float, Vector3, float)` | void | 8 |
| `holoColor(float, Vector4)` | void | 1 |
| `holoCreate(float)` | Entity | 200 |
| `holoCreate(float, Vector3)` | Entity | 200 |
| `holoCreate(float, Vector3, Vector3)` | Entity | 200 |
| `holoCreate(float, Vector3, Vector3, Angles)` | Entity | 200 |
| `holoCreate(float, Vector3, Vector3, Angles, Vector3)` | Entity | 200 |
| `holoCreate(float, Vector3, Vector3, Angles, Vector3, string)` | Entity | 200 |
| `holoCreate(float, Vector3, Vector3, Angles, Vector4)` | Entity | 200 |
| `holoCreate(float, Vector3, Vector3, Angles, Vector4, string)` | Entity | 200 |
| `holoDelete(float)` | void | 32 |
| `holoDeleteAll()` | void | 200 |
| `holoEntity(float)` | Entity | 1 |
| `holoLocalAng(float)` | Angles | 1 |
| `holoLocalAng(float, Angles)` | void | 1 |
| `holoLocalPos(float)` | Vector3 | 1 |
| `holoLocalPos(float, Vector3)` | void | 8 |
| `holoMaxAmount()` | float | 1 |
| `holoModel(float)` | string | 1 |
| `holoModel(float, string)` | void | 12 |
| `holoModelList()` | Array | 1 |
| `holoParent(float, Entity)` | void | 1 |
| `holoParent(float, float)` | void | 8 |
| `holoPos(float)` | Vector3 | 1 |
| `holoPos(float, Vector3)` | void | 8 |
| `holoRemainingSpawns()` | float | 1 |
| `holoReset(float)` | void | 8 |
| `holoScale(float)` | Vector3 | 1 |
| `holoScale(float, Vector3)` | void | 8 |
| `holoScaleUnits(float)` | Vector3 | 1 |
| `holoScaleUnits(float, Vector3)` | void | 8 |
| `holoUnparent(float)` | void | 1 |
| `holoVisible(float, float)` | void | 1 |
| `propCanCreate()` | float | 1 |
| `propDelete(Entity)` | float | 60 |
| `propDeleteAll()` | void | 200 |
| `propSpawn(string, Vector3, Angles, float)` | Entity | 300 |

## Storage

| Call | Returns | Cost |
| --- | --- | ---: |
| `fileAppend(string, string)` | float | 80 |
| `fileCanList()` | float | 1 |
| `fileCanLoad()` | float | 1 |
| `fileCanWrite()` | float | 1 |
| `fileClk()` | float | 1 |
| `fileClk(string)` | float | 1 |
| `fileList(string)` | float | 40 |
| `fileListClk()` | float | 1 |
| `fileListClk(string)` | float | 1 |
| `fileListQueued()` | float | 1 |
| `fileListTable()` | Table | 20 |
| `fileLoad(string)` | float | 40 |
| `fileLoading()` | float | 1 |
| `fileLoadingList()` | float | 1 |
| `fileLoadQueued()` | float | 1 |
| `fileMaxSize()` | float | 1 |
| `fileName()` | string | 1 |
| `fileRead()` | string | 1 |
| `fileReadList()` | Array | 20 |
| `fileStatus()` | float | 1 |
| `fileWrite(string, string)` | float | 80 |
| `fileWriteQueued()` | float | 1 |
| `runOnFile(float)` | void | 1 |

## Text

| Call | Returns | Cost |
| --- | --- | ---: |
| `contains(string, string)` | float | 5 |
| `convertUnit(string, string, float)` | float | 1 |
| `endsWith(string, string)` | float | 5 |
| `explode(string, string)` | Array | 12 |
| `find(string, string)` | float | 5 |
| `find(string, string, float)` | float | 5 |
| `fromUnit(string, float)` | float | 1 |
| `index(string, float)` | float | 1 |
| `indexOf(string, string)` | float | 5 |
| `indexOf(string, string, float)` | float | 5 |
| `jsonDecode(string)` | Table | 60 |
| `jsonDecodeArray(string)` | Array | 60 |
| `jsonDecodeTable(string)` | Table | 60 |
| `jsonEncode(Array)` | string | 40 |
| `jsonEncode(Table)` | string | 40 |
| `jsonError()` | string | 1 |
| `left(string, float)` | string | 5 |
| `length(string)` | float | 1 |
| `lower(string)` | string | 5 |
| `repeat(string, float)` | string | 5 |
| `replace(string, string, string)` | string | 12 |
| `reverse(string)` | string | 5 |
| `right(string, float)` | string | 5 |
| `split(string, string)` | Array | 12 |
| `startsWith(string, string)` | float | 5 |
| `sub(string, float)` | string | 5 |
| `sub(string, float, float)` | string | 5 |
| `substring(string, float)` | string | 5 |
| `substring(string, float, float)` | string | 5 |
| `toByte(string)` | float | 1 |
| `toByte(string, float)` | float | 1 |
| `toChar(float)` | string | 1 |
| `toLower(string)` | string | 5 |
| `toNumber(string)` | float | 1 |
| `toNumber(string, float)` | float | 1 |
| `toString(Angles)` | string | 1 |
| `toString(Array)` | string | 1 |
| `toString(Complex)` | string | 1 |
| `toString(Entity)` | string | 1 |
| `toString(float)` | string | 1 |
| `toString(float, float)` | string | 1 |
| `toString(Matrix)` | string | 1 |
| `toString(Quaternion)` | string | 1 |
| `toString(Ranger)` | string | 1 |
| `toString(string)` | string | 1 |
| `toString(Table)` | string | 1 |
| `toString(Vector2)` | string | 1 |
| `toString(Vector3)` | string | 1 |
| `toString(Vector4)` | string | 1 |
| `toString(Wirelink)` | string | 1 |
| `toUnicodeByte(string)` | float | 1 |
| `toUnicodeByte(string, float)` | float | 1 |
| `toUnicodeChar(float)` | string | 1 |
| `toUnit(string, float)` | float | 1 |
| `toUpper(string)` | string | 5 |
| `trim(string)` | string | 5 |
| `trimLeft(string)` | string | 5 |
| `trimRight(string)` | string | 5 |
| `type(Angles)` | string | 1 |
| `type(Array)` | string | 1 |
| `type(Complex)` | string | 1 |
| `type(Entity)` | string | 1 |
| `type(float)` | string | 1 |
| `type(Matrix)` | string | 1 |
| `type(Quaternion)` | string | 1 |
| `type(Ranger)` | string | 1 |
| `type(string)` | string | 1 |
| `type(Table)` | string | 1 |
| `type(Vector2)` | string | 1 |
| `type(Vector3)` | string | 1 |
| `type(Vector4)` | string | 1 |
| `type(Wirelink)` | string | 1 |
| `unicodeLength(string)` | float | 1 |
| `upper(string)` | string | 5 |

## Time

| Call | Returns | Cost |
| --- | --- | ---: |
| `clk()` | float | 1 |
| `clk(string)` | float | 1 |
| `clkName()` | string | 1 |
| `getTimers()` | Array | 1 |
| `interval(float)` | void | 1 |
| `runOnTick(float)` | void | 1 |
| `stopAllTimers()` | void | 1 |
| `stoptimer(string)` | void | 1 |
| `timer(string, float)` | void | 1 |
| `timer(string, float, float)` | void | 1 |
| `timerAdjust(string, float, float)` | void | 1 |
| `timerExists(string)` | float | 1 |
| `timerGetDelay(string)` | float | 1 |
| `timerGetReps(string)` | float | 1 |
| `timerPause(string)` | void | 1 |
| `timerRemove(string)` | void | 1 |
| `timerRepsLeft(string)` | float | 1 |
| `timerRestart(string)` | void | 1 |
| `timerResume(string)` | void | 1 |
| `timerSetDelay(string, float)` | void | 1 |
| `timerSetReps(string, float)` | void | 1 |
| `timerStop(string)` | void | 1 |
| `timerTimeLeft(string)` | float | 1 |
| `timerToggle(string)` | void | 1 |

## Trace

| Call | Returns | Cost |
| --- | --- | ---: |
| `distance(Ranger)` | float | 1 |
| `entity(Ranger)` | Entity | 1 |
| `eyeTrace(Entity)` | Ranger | 40 |
| `fraction(Ranger)` | float | 1 |
| `hit(Ranger)` | float | 1 |
| `hitEntity(Ranger)` | Entity | 1 |
| `hitNormal(Ranger)` | Vector3 | 1 |
| `hitPos(Ranger)` | Vector3 | 1 |
| `hitSky(Ranger)` | float | 1 |
| `hitWorld(Ranger)` | float | 1 |
| `noranger()` | Ranger | 1 |
| `pos(Ranger)` | Vector3 | 1 |
| `position(Ranger)` | Vector3 | 1 |
| `ranger(float)` | Ranger | 40 |
| `rangerAngle(float, float, float)` | Ranger | 40 |
| `rangerAngleHull(float, float, float, Vector3)` | Ranger | 60 |
| `rangerFilter(Entity)` | void | 1 |
| `rangerHitEntities(float)` | void | 1 |
| `rangerHull(float, Vector3)` | Ranger | 60 |
| `rangerIgnoreWorld(float)` | void | 1 |
| `rangerOffset(float, Vector3, Vector3)` | Ranger | 40 |
| `rangerOffset(Vector3, Vector3)` | Ranger | 40 |
| `rangerOffsetHull(float, Vector3, Vector3, Vector3)` | Ranger | 60 |
| `rangerOffsetHull(Vector3, Vector3, Vector3)` | Ranger | 60 |
| `rangerPersist(float)` | void | 1 |
| `rangerReset()` | void | 1 |
| `startSolid(Ranger)` | float | 1 |

## Vector

| Call | Returns | Cost |
| --- | --- | ---: |
| `abs(Angles)` | float | 1 |
| `abs(Complex)` | float | 1 |
| `abs(Quaternion)` | float | 1 |
| `abs(Vector2)` | float | 1 |
| `abs(Vector3)` | float | 1 |
| `abs(Vector4)` | float | 1 |
| `ang()` | Angles | 1 |
| `ang(float)` | Angles | 1 |
| `ang(float, float, float)` | Angles | 1 |
| `ang(Vector3)` | Angles | 1 |
| `Angles()` | Angles | 1 |
| `Angles(float)` | Angles | 1 |
| `Angles(float, float, float)` | Angles | 1 |
| `Angles(Vector3)` | Angles | 1 |
| `angnorm(Angles)` | Angles | 1 |
| `angnorm(float)` | float | 1 |
| `bearing(Vector3, Angles, Vector3)` | float | 1 |
| `ceil(Angles)` | Angles | 1 |
| `ceil(Angles, float)` | Angles | 1 |
| `ceil(Complex)` | Complex | 1 |
| `ceil(Quaternion)` | Quaternion | 1 |
| `ceil(Vector2)` | Vector2 | 1 |
| `ceil(Vector2, float)` | Vector2 | 1 |
| `ceil(Vector3)` | Vector3 | 1 |
| `ceil(Vector3, float)` | Vector3 | 1 |
| `ceil(Vector4)` | Vector4 | 1 |
| `ceil(Vector4, float)` | Vector4 | 1 |
| `clamp(Angles, Angles, Angles)` | Angles | 1 |
| `clamp(Angles, float, float)` | Angles | 1 |
| `clamp(Complex, Complex, Complex)` | Complex | 1 |
| `clamp(Quaternion, Quaternion, Quaternion)` | Quaternion | 1 |
| `clamp(Vector2, float, float)` | Vector2 | 1 |
| `clamp(Vector2, Vector2, Vector2)` | Vector2 | 1 |
| `clamp(Vector3, float, float)` | Vector3 | 1 |
| `clamp(Vector3, Vector3, Vector3)` | Vector3 | 1 |
| `clamp(Vector4, float, float)` | Vector4 | 1 |
| `clamp(Vector4, Vector4, Vector4)` | Vector4 | 1 |
| `cross(Vector2, Vector2)` | float | 1 |
| `cross(Vector3, Vector3)` | Vector3 | 1 |
| `distance(Angles, Angles)` | float | 1 |
| `distance(Complex, Complex)` | float | 1 |
| `distance(Quaternion, Quaternion)` | float | 1 |
| `distance(Vector2, Vector2)` | float | 1 |
| `distance(Vector3, Vector3)` | float | 1 |
| `distance(Vector4, Vector4)` | float | 1 |
| `distance2(Angles, Angles)` | float | 1 |
| `distance2(Complex, Complex)` | float | 1 |
| `distance2(Quaternion, Quaternion)` | float | 1 |
| `distance2(Vector2, Vector2)` | float | 1 |
| `distance2(Vector3, Vector3)` | float | 1 |
| `distance2(Vector4, Vector4)` | float | 1 |
| `dot(Angles, Angles)` | float | 1 |
| `dot(Complex, Complex)` | float | 1 |
| `dot(Quaternion, Quaternion)` | float | 1 |
| `dot(Vector2, Vector2)` | float | 1 |
| `dot(Vector3, Vector3)` | float | 1 |
| `dot(Vector4, Vector4)` | float | 1 |
| `elevation(Vector3, Angles, Vector3)` | float | 1 |
| `floor(Angles)` | Angles | 1 |
| `floor(Angles, float)` | Angles | 1 |
| `floor(Complex)` | Complex | 1 |
| `floor(Quaternion)` | Quaternion | 1 |
| `floor(Vector2)` | Vector2 | 1 |
| `floor(Vector2, float)` | Vector2 | 1 |
| `floor(Vector3)` | Vector3 | 1 |
| `floor(Vector3, float)` | Vector3 | 1 |
| `floor(Vector4)` | Vector4 | 1 |
| `floor(Vector4, float)` | Vector4 | 1 |
| `forward(Angles)` | Vector3 | 1 |
| `heading(Vector3, Angles, Vector3)` | Angles | 1 |
| `hsl2rgb(float, float, float)` | Vector3 | 1 |
| `hsl2rgb(Vector3)` | Vector3 | 1 |
| `hsv2rgb(float, float, float)` | Vector3 | 1 |
| `hsv2rgb(Vector3)` | Vector3 | 1 |
| `inrange(Angles, Angles, Angles)` | float | 1 |
| `inrange(Vector2, Vector2, Vector2)` | float | 1 |
| `inrange(Vector3, Vector3, Vector3)` | float | 1 |
| `inrange(Vector4, Vector4, Vector4)` | float | 1 |
| `length(Angles)` | float | 1 |
| `length(Complex)` | float | 1 |
| `length(Quaternion)` | float | 1 |
| `length(Vector2)` | float | 1 |
| `length(Vector3)` | float | 1 |
| `length(Vector4)` | float | 1 |
| `length2(Angles)` | float | 1 |
| `length2(Complex)` | float | 1 |
| `length2(Quaternion)` | float | 1 |
| `length2(Vector2)` | float | 1 |
| `length2(Vector3)` | float | 1 |
| `length2(Vector4)` | float | 1 |
| `lerp(Angles, Angles, float)` | Angles | 1 |
| `lerp(float, Angles, Angles)` | Angles | 1 |
| `lerp(float, Complex, Complex)` | Complex | 1 |
| `lerp(float, Quaternion, Quaternion)` | Quaternion | 1 |
| `lerp(float, Vector2, Vector2)` | Vector2 | 1 |
| `lerp(float, Vector3, Vector3)` | Vector3 | 1 |
| `lerp(float, Vector4, Vector4)` | Vector4 | 1 |
| `lerp(Vector2, Vector2, float)` | Vector2 | 1 |
| `lerp(Vector3, Vector3, float)` | Vector3 | 1 |
| `lerp(Vector4, Vector4, float)` | Vector4 | 1 |
| `max(Angles, Angles)` | Angles | 1 |
| `max(Vector2, Vector2)` | Vector2 | 1 |
| `max(Vector3, Vector3)` | Vector3 | 1 |
| `max(Vector4, Vector4)` | Vector4 | 1 |
| `maxVec(Angles, Angles)` | Angles | 1 |
| `maxVec(Complex, Complex)` | Complex | 1 |
| `maxVec(Quaternion, Quaternion)` | Quaternion | 1 |
| `maxVec(Vector2, Vector2)` | Vector2 | 1 |
| `maxVec(Vector3, Vector3)` | Vector3 | 1 |
| `maxVec(Vector4, Vector4)` | Vector4 | 1 |
| `min(Angles, Angles)` | Angles | 1 |
| `min(Vector2, Vector2)` | Vector2 | 1 |
| `min(Vector3, Vector3)` | Vector3 | 1 |
| `min(Vector4, Vector4)` | Vector4 | 1 |
| `minVec(Angles, Angles)` | Angles | 1 |
| `minVec(Complex, Complex)` | Complex | 1 |
| `minVec(Quaternion, Quaternion)` | Quaternion | 1 |
| `minVec(Vector2, Vector2)` | Vector2 | 1 |
| `minVec(Vector3, Vector3)` | Vector3 | 1 |
| `minVec(Vector4, Vector4)` | Vector4 | 1 |
| `mix(Angles, Angles, float)` | Angles | 1 |
| `mix(float, Angles, Angles)` | Angles | 1 |
| `mix(float, Complex, Complex)` | Complex | 1 |
| `mix(float, Quaternion, Quaternion)` | Quaternion | 1 |
| `mix(float, Vector2, Vector2)` | Vector2 | 1 |
| `mix(float, Vector3, Vector3)` | Vector3 | 1 |
| `mix(float, Vector4, Vector4)` | Vector4 | 1 |
| `mix(Vector2, Vector2, float)` | Vector2 | 1 |
| `mix(Vector3, Vector3, float)` | Vector3 | 1 |
| `mix(Vector4, Vector4, float)` | Vector4 | 1 |
| `mod(Angles, Angles)` | Angles | 1 |
| `mod(Angles, float)` | Angles | 1 |
| `mod(Vector2, float)` | Vector2 | 1 |
| `mod(Vector2, Vector2)` | Vector2 | 1 |
| `mod(Vector3, float)` | Vector3 | 1 |
| `mod(Vector3, Vector3)` | Vector3 | 1 |
| `mod(Vector4, float)` | Vector4 | 1 |
| `mod(Vector4, Vector4)` | Vector4 | 1 |
| `normal(Angles)` | Angles | 1 |
| `normal(Complex)` | Complex | 1 |
| `normal(Quaternion)` | Quaternion | 1 |
| `normal(Vector2)` | Vector2 | 1 |
| `normal(Vector3)` | Vector3 | 1 |
| `normal(Vector4)` | Vector4 | 1 |
| `normalized(Angles)` | Angles | 1 |
| `normalized(Complex)` | Complex | 1 |
| `normalized(Quaternion)` | Quaternion | 1 |
| `normalized(Vector2)` | Vector2 | 1 |
| `normalized(Vector3)` | Vector3 | 1 |
| `normalized(Vector4)` | Vector4 | 1 |
| `pitch(Angles)` | float | 1 |
| `positive(Angles)` | Angles | 1 |
| `positive(Complex)` | Complex | 1 |
| `positive(Quaternion)` | Quaternion | 1 |
| `positive(Vector2)` | Vector2 | 1 |
| `positive(Vector3)` | Vector3 | 1 |
| `positive(Vector4)` | Vector4 | 1 |
| `randvec()` | Vector3 | 1 |
| `randvec(float, float)` | Vector3 | 1 |
| `randvec(Vector3, Vector3)` | Vector3 | 1 |
| `randvec2()` | Vector2 | 1 |
| `randvec2(float, float)` | Vector2 | 1 |
| `randvec2(Vector2, Vector2)` | Vector2 | 1 |
| `randvec4()` | Vector4 | 1 |
| `randvec4(float, float)` | Vector4 | 1 |
| `randvec4(Vector4, Vector4)` | Vector4 | 1 |
| `rgb2digi(Vector3)` | float | 1 |
| `rgb2hsl(float, float, float)` | Vector3 | 1 |
| `rgb2hsl(Vector3)` | Vector3 | 1 |
| `rgb2hsv(float, float, float)` | Vector3 | 1 |
| `rgb2hsv(Vector3)` | Vector3 | 1 |
| `right(Angles)` | Vector3 | 1 |
| `roll(Angles)` | float | 1 |
| `rotate(Vector2, float)` | Vector2 | 1 |
| `rotate(Vector3, Angles)` | Vector3 | 1 |
| `rotate(Vector3, float, float, float)` | Vector3 | 1 |
| `rotateAroundAxis(Angles, Vector3, float)` | Angles | 1 |
| `rotateAroundAxis(Vector3, Vector3, float)` | Vector3 | 1 |
| `round(Angles)` | Angles | 1 |
| `round(Angles, float)` | Angles | 1 |
| `round(Complex)` | Complex | 1 |
| `round(Quaternion)` | Quaternion | 1 |
| `round(Vector2)` | Vector2 | 1 |
| `round(Vector2, float)` | Vector2 | 1 |
| `round(Vector3)` | Vector3 | 1 |
| `round(Vector3, float)` | Vector3 | 1 |
| `round(Vector4)` | Vector4 | 1 |
| `round(Vector4, float)` | Vector4 | 1 |
| `setPitch(Angles, float)` | Angles | 1 |
| `setRoll(Angles, float)` | Angles | 1 |
| `setW(Quaternion, float)` | Quaternion | 1 |
| `setW(Vector4, float)` | Vector4 | 1 |
| `setX(Angles, float)` | Angles | 1 |
| `setX(Complex, float)` | Complex | 1 |
| `setX(Quaternion, float)` | Quaternion | 1 |
| `setX(Vector2, float)` | Vector2 | 1 |
| `setX(Vector3, float)` | Vector3 | 1 |
| `setX(Vector4, float)` | Vector4 | 1 |
| `setY(Angles, float)` | Angles | 1 |
| `setY(Complex, float)` | Complex | 1 |
| `setY(Quaternion, float)` | Quaternion | 1 |
| `setY(Vector2, float)` | Vector2 | 1 |
| `setY(Vector3, float)` | Vector3 | 1 |
| `setY(Vector4, float)` | Vector4 | 1 |
| `setYaw(Angles, float)` | Angles | 1 |
| `setZ(Angles, float)` | Angles | 1 |
| `setZ(Quaternion, float)` | Quaternion | 1 |
| `setZ(Vector3, float)` | Vector3 | 1 |
| `setZ(Vector4, float)` | Vector4 | 1 |
| `shiftL(Angles)` | Angles | 1 |
| `shiftL(Complex)` | Complex | 1 |
| `shiftL(Quaternion)` | Quaternion | 1 |
| `shiftL(Vector2)` | Vector2 | 1 |
| `shiftL(Vector3)` | Vector3 | 1 |
| `shiftL(Vector4)` | Vector4 | 1 |
| `shiftR(Angles)` | Angles | 1 |
| `shiftR(Complex)` | Complex | 1 |
| `shiftR(Quaternion)` | Quaternion | 1 |
| `shiftR(Vector2)` | Vector2 | 1 |
| `shiftR(Vector3)` | Vector3 | 1 |
| `shiftR(Vector4)` | Vector4 | 1 |
| `toAngle(Vector2)` | Angles | 1 |
| `toAngle(Vector3)` | Angles | 1 |
| `toAngle(Vector3, Vector3)` | Angles | 1 |
| `toDeg(Angles)` | Angles | 1 |
| `toDeg(Vector2)` | Vector2 | 1 |
| `toDeg(Vector3)` | Vector3 | 1 |
| `toDeg(Vector4)` | Vector4 | 1 |
| `toRad(Angles)` | Angles | 1 |
| `toRad(Vector2)` | Vector2 | 1 |
| `toRad(Vector3)` | Vector3 | 1 |
| `toRad(Vector4)` | Vector4 | 1 |
| `up(Angles)` | Vector3 | 1 |
| `vec()` | Vector3 | 1 |
| `vec(Angles)` | Vector3 | 1 |
| `vec(float)` | Vector3 | 1 |
| `vec(float, float, float)` | Vector3 | 1 |
| `vec(Vector2, float)` | Vector3 | 1 |
| `vec(Vector4)` | Vector3 | 1 |
| `vec2()` | Vector2 | 1 |
| `vec2(float)` | Vector2 | 1 |
| `vec2(float, float)` | Vector2 | 1 |
| `vec2(Vector3)` | Vector2 | 1 |
| `vec2(Vector4)` | Vector2 | 1 |
| `vec4()` | Vector4 | 1 |
| `vec4(float, float, float, float)` | Vector4 | 1 |
| `vec4(Vector3, float)` | Vector4 | 1 |
| `Vector2()` | Vector2 | 1 |
| `Vector2(float)` | Vector2 | 1 |
| `Vector2(float, float)` | Vector2 | 1 |
| `Vector2(Vector3)` | Vector2 | 1 |
| `Vector2(Vector4)` | Vector2 | 1 |
| `Vector3()` | Vector3 | 1 |
| `Vector3(Angles)` | Vector3 | 1 |
| `Vector3(float)` | Vector3 | 1 |
| `Vector3(float, float, float)` | Vector3 | 1 |
| `Vector3(Vector2, float)` | Vector3 | 1 |
| `Vector3(Vector4)` | Vector3 | 1 |
| `Vector4()` | Vector4 | 1 |
| `Vector4(float, float, float, float)` | Vector4 | 1 |
| `Vector4(Vector3, float)` | Vector4 | 1 |
| `w(Quaternion)` | float | 1 |
| `w(Vector4)` | float | 1 |
| `x(Angles)` | float | 1 |
| `x(Complex)` | float | 1 |
| `x(Quaternion)` | float | 1 |
| `x(Vector2)` | float | 1 |
| `x(Vector3)` | float | 1 |
| `x(Vector4)` | float | 1 |
| `y(Angles)` | float | 1 |
| `y(Complex)` | float | 1 |
| `y(Quaternion)` | float | 1 |
| `y(Vector2)` | float | 1 |
| `y(Vector3)` | float | 1 |
| `y(Vector4)` | float | 1 |
| `yaw(Angles)` | float | 1 |
| `z(Angles)` | float | 1 |
| `z(Quaternion)` | float | 1 |
| `z(Vector3)` | float | 1 |
| `z(Vector4)` | float | 1 |

## Wire

| Call | Returns | Cost |
| --- | --- | ---: |
| `createWire(Entity, string, Entity, string)` | float | 150 |
| `createWirelink(Entity)` | Wirelink | 1 |
| `deleteWire(Entity, string)` | float | 80 |
| `entity(Wirelink)` | Entity | 1 |
| `getWireInputs(Entity)` | Array | 24 |
| `getWireOutputs(Entity)` | Array | 24 |
| `hasInput(Wirelink, string)` | float | 1 |
| `hasOutput(Wirelink, string)` | float | 1 |
| `inputs(Wirelink)` | Array | 24 |
| `inputType(Wirelink, string)` | string | 1 |
| `ioGetInput(string)` | float | 1 |
| `ioInputEntity(string)` | Entity | 4 |
| `ioOutputEntities(string)` | Array | 32 |
| `ioSetOutput(string, float)` | float | 1 |
| `isHiSpeed(Wirelink)` | float | 1 |
| `isValid(Wirelink)` | float | 1 |
| `nowirelink()` | Wirelink | 1 |
| `outputs(Wirelink)` | Array | 24 |
| `outputType(Wirelink, string)` | string | 1 |
| `readArray(Wirelink, float, float)` | Array | 32 |
| `readCell(Wirelink, float)` | float | 4 |
| `readOutput(Wirelink, string)` | float | 1 |
| `readString(Wirelink, float)` | string | 32 |
| `wirelink()` | Wirelink | 1 |
| `wirelink(Entity)` | Wirelink | 1 |
| `writeArray(Wirelink, float, Array)` | float | 32 |
| `writeArray(Wirelink, float, float[])` | float | 32 |
| `writeArray(Wirelink, float, int[])` | float | 32 |
| `writeCell(Wirelink, float, float)` | float | 8 |
| `writeInput(Wirelink, string, float)` | float | 12 |
| `writePixels(Wirelink, int[])` | float | 64 |
| `writeString(Wirelink, float, string)` | float | 32 |
| `writeUnicodeString(Wirelink, float, string)` | float | 32 |
