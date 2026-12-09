using System.Text.Json;
using System.Globalization;
using System.Numerics;

try
{
    if (args.Length != 1) throw new ArgumentException("Pass one JSON input file");
    using var data = JsonDocument.Parse(File.ReadAllText(args[0]));
    Console.WriteLine(JsonSerializer.Serialize(Analyze(data.RootElement)));
    return 0;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or OverflowException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static object Analyze(JsonElement input)
{
    var arm=input.GetProperty("balanceArm").GetDecimal();
    if(arm==0) throw new ArgumentException("Balance arm cannot be zero");
    BigInteger accumulatedTorque = 0;
    var torques=new List<decimal>();
    foreach(var load in input.GetProperty("loads").EnumerateArray())
    {
        if(load.GetArrayLength()!=2) throw new ArgumentException("Expected arm and force");
        var torque=load[0].GetDecimal()*load[1].GetDecimal();
        accumulatedTorque += TorqueUnits(torque);
        torques.Add(torque);
    }
    int scale = 28;
    while (scale > 0 && accumulatedTorque % 10 == 0)
    {
        accumulatedTorque /= 10;
        scale--;
    }
    var netTorque = decimal.Parse(accumulatedTorque.ToString(CultureInfo.InvariantCulture) + $"e-{scale}",
                                  NumberStyles.Float, CultureInfo.InvariantCulture);
    var balanceForce = -netTorque / arm;
    if (input.TryGetProperty("maxBalanceForce", out var limit))
    {
        decimal allowed = limit.GetDecimal();
        if (allowed < 0) throw new ArgumentException("Maximum balance force must be nonnegative");
        decimal forceMargin = allowed - Math.Abs(balanceForce);
        return new { netTorque, balanceForce, torques, maxBalanceForce = allowed,
                     withinLimit = forceMargin >= 0, forceMargin };
    }
    return new { netTorque, balanceForce, torques };
}

static BigInteger TorqueUnits(decimal torque)
{
    int[] bits = decimal.GetBits(torque);
    BigInteger magnitude = (uint)bits[0] | ((BigInteger)(uint)bits[1] << 32) | ((BigInteger)(uint)bits[2] << 64);
    int scale = (bits[3] >> 16) & 0xff;
    BigInteger units = magnitude * BigInteger.Pow(10, 28 - scale);
    return bits[3] < 0 ? -units : units;
}
