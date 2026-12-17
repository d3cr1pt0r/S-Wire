// Numeric operations follow Wiremod's gate families. Sandbox analog ports use floats.
public enum SWUnaryOp
{
	Identity, Negate, Inverse, Sqrt, Log, Log10, Abs, Sign, Floor, Ceiling, Exp, Pi, Not,
	Sin, Cos, Tan, Asin, Acos, Atan, SinDegrees, CosDegrees, TanDegrees,
	AsinDegrees, AcosDegrees, AtanDegrees, ToDegrees, ToRadians, BitNot
}

[Icon( "functions" ), Title( "Wire Function" )]
public sealed class SWFunction : SWNumber
{
	[Property, ClientEditable] public SWUnaryOp Operation { get; set; }
	public float A { get; set; }
	public override string DeviceName => Operation.ToString();

	public override float Evaluate( float dt )
	{
		float rad = MathF.PI / 180f;
		switch ( Operation )
		{
			case SWUnaryOp.Negate: return -A;
			case SWUnaryOp.Inverse: return SWMath.Divide( 1f, A );
			case SWUnaryOp.Sqrt: return MathF.Sqrt( MathF.Abs( A ) );
			case SWUnaryOp.Log: return MathF.Log( A );
			case SWUnaryOp.Log10: return MathF.Log10( A );
			case SWUnaryOp.Abs: return MathF.Abs( A );
			case SWUnaryOp.Sign: return A > 0f ? 1f : (A < 0f ? -1f : 0f);
			case SWUnaryOp.Floor: return MathF.Floor( A );
			case SWUnaryOp.Ceiling: return MathF.Ceiling( A );
			case SWUnaryOp.Exp: return MathF.Exp( A );
			case SWUnaryOp.Pi: return MathF.PI;
			case SWUnaryOp.Not: return A > 0f ? 0f : 1f;
			case SWUnaryOp.Sin: return MathF.Sin( A );
			case SWUnaryOp.Cos: return MathF.Cos( A );
			case SWUnaryOp.Tan: return MathF.Tan( A );
			case SWUnaryOp.Asin: return MathF.Asin( A );
			case SWUnaryOp.Acos: return MathF.Acos( A );
			case SWUnaryOp.Atan: return MathF.Atan( A );
			case SWUnaryOp.SinDegrees: return MathF.Sin( A * rad );
			case SWUnaryOp.CosDegrees: return MathF.Cos( A * rad );
			case SWUnaryOp.TanDegrees: return MathF.Tan( A * rad );
			case SWUnaryOp.AsinDegrees: return MathF.Asin( A ) / rad;
			case SWUnaryOp.AcosDegrees: return MathF.Acos( A ) / rad;
			case SWUnaryOp.AtanDegrees: return MathF.Atan( A ) / rad;
			case SWUnaryOp.ToDegrees: return A / rad;
			case SWUnaryOp.ToRadians: return A * rad;
			case SWUnaryOp.BitNot: return ~(int)A;
		}
		return A;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A" ) ) A = p.Value;
	}
}

public enum SWBinaryOp
{
	Add, Subtract, Multiply, Divide, Modulo, Power, Round, Percent, AndAdd, Min, Max, Average,
	And, Or, Xor, Nand, Nor, Xnor, Equal, NotEqual, Less, Greater, LessOrEqual, GreaterOrEqual,
	BitAnd, BitOr, BitXor, ShiftLeft, ShiftRight, Atan2, AngleDifference, AngleDifferenceDegrees, Random
}

[Icon( "calculate" ), Title( "Wire Gate" )]
public sealed class SWGate : SWNumber
{
	[Property, ClientEditable] public SWBinaryOp Operation { get; set; }
	public float A { get; set; }
	public float B { get; set; }
	public override string DeviceName => Operation.ToString();

	public override float Evaluate( float dt )
	{
		bool a = A > 0f;
		bool b = B > 0f;
		switch ( Operation )
		{
			case SWBinaryOp.Add: return A + B;
			case SWBinaryOp.Subtract: return A - B;
			case SWBinaryOp.Multiply: return A * B;
			case SWBinaryOp.Divide: return SWMath.Divide( A, B );
			case SWBinaryOp.Modulo: return B == 0f ? 0f : A % B;
			case SWBinaryOp.Power: return MathF.Pow( A, B );
			case SWBinaryOp.Round:
				float scale = MathF.Pow( 10f, SWMath.Limit( (int)B, -7, 7 ) );
				return MathF.Round( A * scale, MidpointRounding.AwayFromZero ) / scale;
			case SWBinaryOp.Percent: return SWMath.Divide( A, B ) * 100f;
			case SWBinaryOp.AndAdd: return a && b ? A + B : 0f;
			case SWBinaryOp.Min: return MathF.Min( A, B );
			case SWBinaryOp.Max: return MathF.Max( A, B );
			case SWBinaryOp.Average: return (A + B) * 0.5f;
			case SWBinaryOp.And: return a && b ? 1f : 0f;
			case SWBinaryOp.Or: return a || b ? 1f : 0f;
			case SWBinaryOp.Xor: return a != b ? 1f : 0f;
			case SWBinaryOp.Nand: return a && b ? 0f : 1f;
			case SWBinaryOp.Nor: return a || b ? 0f : 1f;
			case SWBinaryOp.Xnor: return a == b ? 1f : 0f;
			case SWBinaryOp.Equal: return MathF.Abs( A - B ) < 0.001f ? 1f : 0f;
			case SWBinaryOp.NotEqual: return MathF.Abs( A - B ) < 0.001f ? 0f : 1f;
			case SWBinaryOp.Less: return A < B ? 1f : 0f;
			case SWBinaryOp.Greater: return A > B ? 1f : 0f;
			case SWBinaryOp.LessOrEqual: return A <= B ? 1f : 0f;
			case SWBinaryOp.GreaterOrEqual: return A >= B ? 1f : 0f;
			case SWBinaryOp.BitAnd: return (int)A & (int)B;
			case SWBinaryOp.BitOr: return (int)A | (int)B;
			case SWBinaryOp.BitXor: return (int)A ^ (int)B;
			case SWBinaryOp.ShiftLeft: return (int)A << (int)B;
			case SWBinaryOp.ShiftRight: return (uint)(int)A >> (int)B;
			case SWBinaryOp.Atan2: return MathF.Atan2( A, B );
			case SWBinaryOp.AngleDifference: return SWMath.Wrap( A - B, 2f * MathF.PI );
			case SWBinaryOp.AngleDifferenceDegrees: return SWMath.Wrap( A - B, 360f );
			case SWBinaryOp.Random: return A + Game.Random.Float( 0f, 1f ) * (B - A);
		}
		return 0f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A" ) ) A = p.Value;
		if ( p.Number( "B" ) ) B = p.Value;
	}
}

public enum SWRangeOp { Clamp, Inclusive, Exclusive }

[Icon( "straighten" ), Title( "Wire Range" )]
public sealed class SWRange : SWNumber
{
	[Property, ClientEditable] public SWRangeOp Operation { get; set; }
	public float Value { get; set; }
	public float Min { get; set; }
	public float Max { get; set; }
	public override string DeviceName => Operation.ToString();
	public override float Evaluate( float dt )
	{
		float lo = MathF.Min( Min, Max );
		float hi = MathF.Max( Min, Max );
		if ( Operation == SWRangeOp.Inclusive ) return Value >= lo && Value <= hi ? 1f : 0f;
		if ( Operation == SWRangeOp.Exclusive ) return Value > lo && Value < hi ? 1f : 0f;
		return SWMath.Limit( Value, lo, hi );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Value" ) ) Value = p.Value;
		if ( p.Number( "Min" ) ) Min = p.Value;
		if ( p.Number( "Max" ) ) Max = p.Value;
	}
}

[Icon( "alt_route" ), Title( "Wire If" )]
public sealed class SWIf : SWNumber
{
	public float Condition { get; set; }
	public float IfTrue { get; set; }
	public float IfFalse { get; set; }
	public override string DeviceName => "If";
	public override float Evaluate( float dt ) => Condition > 0f ? IfTrue : IfFalse;

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Condition" ) ) Condition = p.Value;
		if ( p.Number( "IfTrue" ) ) IfTrue = p.Value;
		if ( p.Number( "IfFalse" ) ) IfFalse = p.Value;
	}
}

public enum SWFold { Add, Multiply, Average, Min, Max, And, Or, Xor, Nand, Nor, Xnor, Select }

[Icon( "merge" ), Title( "Wire Multi Gate" )]
public sealed class SWMulti : SWNumber
{
	[Property, ClientEditable] public SWFold Operation { get; set; }
	[Property, ClientEditable, Range( 2, 8 )] public int Inputs { get; set; } = 2;
	public float Choice { get; set; }
	public float A { get; set; }
	public float B { get; set; }
	public float C { get; set; }
	public float D { get; set; }
	public float E { get; set; }
	public float F { get; set; }
	public float G { get; set; }
	public float H { get; set; }
	public override string DeviceName => Operation.ToString();

	float Channel( int i )
	{
		switch ( i )
		{
			case 1: return A;
			case 2: return B;
			case 3: return C;
			case 4: return D;
			case 5: return E;
			case 6: return F;
			case 7: return G;
			case 8: return H;
		}
		return 0f;
	}

	public override float Evaluate( float dt )
	{
		if ( Operation == SWFold.Select ) return Channel( (int)MathF.Floor( Choice ) );
		int count = Math.Clamp( Inputs, 2, 8 );
		int high = 0;
		float total = 0f;
		float product = 1f;
		float min = A;
		float max = A;
		for ( int i = 1; i <= count; i++ )
		{
			float v = Channel( i );
			if ( v > 0f ) high++;
			total += v;
			product *= v;
			min = MathF.Min( min, v );
			max = MathF.Max( max, v );
		}
		switch ( Operation )
		{
			case SWFold.Multiply: return product;
			case SWFold.Average: return total / count;
			case SWFold.Min: return min;
			case SWFold.Max: return max;
			case SWFold.And: return high == count ? 1f : 0f;
			case SWFold.Or: return high > 0 ? 1f : 0f;
			case SWFold.Xor: return high % 2;
			case SWFold.Nand: return high == count ? 0f : 1f;
			case SWFold.Nor: return high == 0 ? 1f : 0f;
			case SWFold.Xnor: return 1 - high % 2;
		}
		return total;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Choice" ) ) Choice = p.Value;
		if ( p.Number( "A" ) ) A = p.Value;
		if ( p.Number( "B" ) ) B = p.Value;
		if ( p.Number( "C" ) ) C = p.Value;
		if ( p.Number( "D" ) ) D = p.Value;
		if ( p.Number( "E" ) ) E = p.Value;
		if ( p.Number( "F" ) ) F = p.Value;
		if ( p.Number( "G" ) ) G = p.Value;
		if ( p.Number( "H" ) ) H = p.Value;
	}
}
