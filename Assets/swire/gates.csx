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
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	SWUnaryOp _operation;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public SWUnaryOp Operation
	{
		get => _operation;
		set
		{
			if ( value == _operation || (int)value < 0 || (int)value > (int)SWUnaryOp.BitNot ) return;
			var previous = BeforePortEdit();
			if ( previous != null && GameObject.Network.Active && !SWLimits.On( SWLimits.UnaryGroup( value ) ) ) return;
			_operation = value;
			if ( previous != null ) InputsChanged( previous );
			if ( value == SWUnaryOp.Pi ) A = 0;
		}
	}
	protected override int Layout => (int)Operation;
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
		if ( (Operation != SWUnaryOp.Pi || p.Releasing) && p.Number( "A" ) ) A = p.Value;
	}
}

public enum SWBinaryOp
{
	Add, Subtract, Multiply, Divide, Modulo, Power, Round, Percent, AndAdd, Min, Max, Average,
	And, Or, Xor, Nand, Nor, Xnor, Equal, NotEqual, Less, Greater, LessOrEqual, GreaterOrEqual,
	BitAnd, BitOr, BitXor, ShiftLeft, ShiftRight, Atan2, AngleDifference, AngleDifferenceDegrees, Random
}

// Both picker entries share the same A-H reduction. Select always uses
// the original letter positions. Only reductions skip unconnected letters.
public class SWFoldGate : SWNumber
{
	public float A { get; set; }
	public float B { get; set; }
	public float C { get; set; }
	public float D { get; set; }
	public float E { get; set; }
	public float F { get; set; }
	public float G { get; set; }
	public float H { get; set; }

	int _wired;
	int InputMask( int manualInputs ) => _wired == 0 ? (1 << Math.Clamp( manualInputs, 2, 8 )) - 1 : _wired;
	public string TipValues()
	{
		var multi = this as SWMulti;
		if ( multi != null && multi.Operation == SWFold.Select )
			return "Select(" + SWMath.Format( multi.Choice ) + ") = " + SWMath.Format( Out.Value );
		int mask = Extended ? InputMask( multi == null ? 2 : multi.Inputs ) : 3;
		string values = "";
		for ( int i = 0; i < 8; i++ )
		{
			if ( (mask & (1 << i)) == 0 ) continue;
			if ( values != "" ) values += ", ";
			values += SWMath.Format( Channel( i + 1 ) );
		}
		if ( (mask & (mask - 1)) == 0 ) values += ", 0";
		return DeviceName + "(" + values + ") = " + SWMath.Format( Out.Value );
	}

	public override void WireChanged( string name, bool connected )
	{
		base.WireChanged( name, connected );
		if ( name.Length != 1 || name[0] < 'A' || name[0] > 'H' ) return;
		int bit = 1 << (name[0] - 'A');
		_wired = connected ? _wired | bit : _wired & ~bit;
	}

	protected float Channel( int i )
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

	protected float Reduce( SWFold op, int manualInputs )
	{
		// Unwired instances can also be evaluated directly by other scripts.
		int mask = InputMask( manualInputs );
		int count = 0;
		int high = 0;
		float total = 0f;
		float product = 1f;
		float min = 0f;
		float max = 0f;
		for ( int i = 1; mask != 0; i++ )
		{
			bool present = (mask & 1) != 0;
			mask >>= 1;
			if ( !present ) continue;
			float v = Channel( i );
			if ( v > 0f ) high++;
			total += v;
			product *= v;
			if ( count == 0 || v < min ) min = v;
			if ( count == 0 || v > max ) max = v;
			count++;
		}
		// Wiremod supplies a default zero until the two-input minimum is met.
		if ( count < 2 )
		{
			count = 2;
			product = 0f;
			min = MathF.Min( min, 0f );
			max = MathF.Max( max, 0f );
		}
		switch ( op )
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

	protected virtual bool Extended => true;
	protected override int Layout => Extended ? 1 : 0;
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		Operands( p );
	}

	protected virtual void Operands( SWPorts p )
	{
		if ( p.Number( "A" ) ) A = p.Value;
		if ( p.Number( "B" ) ) B = p.Value;
		if ( !Extended && !p.Releasing ) return;
		if ( p.Number( "C" ) ) C = p.Value;
		if ( p.Number( "D" ) ) D = p.Value;
		if ( p.Number( "E" ) ) E = p.Value;
		if ( p.Number( "F" ) ) F = p.Value;
		if ( p.Number( "G" ) ) G = p.Value;
		if ( p.Number( "H" ) ) H = p.Value;
	}
}

[Icon( "calculate" ), Title( "Wire Gate" )]
public sealed class SWGate : SWFoldGate
{
	// Sandbox applies properties individually. Reject the entire request before
	// changing Operation, since rolling it back cannot restore discarded wires.
	public static bool ValidSettings( string settings )
	{
		try
		{
			foreach ( var pair in Json.ParseToJsonObject( settings ) )
			{
				if ( pair.Value == null ) return false;
				switch ( pair.Key )
				{
					case "Operation":
						string name = pair.Value.GetValue<string>();
						if ( !Enum.TryParse<SWBinaryOp>( name, out var op ) || op.ToString() != name ||
							!ValidOperation( op ) || !SWLimits.On( SWLimits.BinaryGroup( op ) ) ) return false;
						break;
					case "Caption": pair.Value.GetValue<string>(); break;
					case "Housing": pair.Value.GetValue<int>(); break;
					default: return false;
				}
			}
			return true;
		}
		catch ( Exception ) { return false; }
	}

	static bool ValidOperation( SWBinaryOp op ) => (int)op >= 0 && (int)op <= (int)SWBinaryOp.Random;
	const int PercentLayout = 2;
	SWBinaryOp _operation;
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public SWBinaryOp Operation
	{
		get => _operation;
		set
		{
			if ( value == _operation || !ValidOperation( value ) ) return;
			bool live = Networking.IsHost && GameObject.IsValid() && Active;
			if ( live && GameObject.Network.Active && !SWLimits.On( SWLimits.BinaryGroup( value ) ) ) return;
			int oldLayout = Layout;
			var previous = live ? Pins() : null;
			_operation = value;
			if ( oldLayout == Layout ) return;
			if ( previous != null ) InputsChanged( previous );
			// Direct Wirelink writes have no cable. Percent shares the two
			// operand fields, but never shares the A and B port identities.
			if ( oldLayout == PercentLayout || Layout == PercentLayout ) A = B = 0;
			C = D = E = F = G = H = 0;
		}
	}

	protected override int Layout => Operation == SWBinaryOp.Percent ? PercentLayout : base.Layout;

	protected override void Operands( SWPorts p )
	{
		if ( Operation == SWBinaryOp.Percent || p.Releasing )
		{
			if ( p.Number( "Value" ) ) A = p.Value;
			if ( p.Number( "Max" ) ) B = p.Value;
			if ( !p.Releasing ) return;
		}
		base.Operands( p );
	}

	public override string DeviceName => Operation.ToString();

	public override float Evaluate( float dt )
	{
		var fold = Fold;
		if ( fold != SWFold.Select ) return Reduce( fold, 2 );
		bool a = A > 0f;
		bool b = B > 0f;
		switch ( Operation )
		{
			case SWBinaryOp.Subtract: return A - B;
			case SWBinaryOp.Divide: return SWMath.Divide( A, B );
			case SWBinaryOp.Modulo: return B == 0f ? 0f : A % B;
			case SWBinaryOp.Power: return MathF.Pow( A, B );
			case SWBinaryOp.Round:
				float scale = MathF.Pow( 10f, SWMath.Limit( (int)B, -7, 7 ) );
				return MathF.Round( A * scale, MidpointRounding.AwayFromZero ) / scale;
			case SWBinaryOp.Percent: return SWMath.Divide( A, B ) * 100f;
			case SWBinaryOp.AndAdd: return a && b ? A + B : 0f;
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

	SWFold Fold
	{
		get
		{
			switch ( Operation )
			{
				case SWBinaryOp.Add: return SWFold.Add;
				case SWBinaryOp.Multiply: return SWFold.Multiply;
				case SWBinaryOp.Min: return SWFold.Min;
				case SWBinaryOp.Max: return SWFold.Max;
				case SWBinaryOp.Average: return SWFold.Average;
				case SWBinaryOp.And: return SWFold.And;
				case SWBinaryOp.Or: return SWFold.Or;
				case SWBinaryOp.Xor: return SWFold.Xor;
				case SWBinaryOp.Nand: return SWFold.Nand;
				case SWBinaryOp.Nor: return SWFold.Nor;
				case SWBinaryOp.Xnor: return SWFold.Xnor;
			}
			return SWFold.Select;
		}
	}
	protected override bool Extended => Fold != SWFold.Select;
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
public sealed class SWMulti : SWFoldGate
{
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	SWFold _operation;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public SWFold Operation
	{
		get => _operation;
		set
		{
			if ( value == _operation || (int)value < 0 || (int)value > (int)SWFold.Select ) return;
			var previous = BeforePortEdit();
			_operation = value;
			if ( previous != null ) InputsChanged( previous );
			if ( value != SWFold.Select ) Choice = 0;
		}
	}
	protected override int Layout => (int)Operation;
	[Property, Hide] public int Inputs { get; set; } = 2;
	public float Choice { get; set; }
	public override string DeviceName => Operation.ToString();
	public override float Evaluate( float dt )
	{
		if ( Operation == SWFold.Select ) return Channel( (int)MathF.Floor( Choice ) );
		return Reduce( Operation, Inputs );
	}

	protected override void Operands( SWPorts p )
	{
		if ( (Operation == SWFold.Select || p.Releasing) && p.Number( "Choice" ) ) Choice = p.Value;
		base.Operands( p );
	}
}
