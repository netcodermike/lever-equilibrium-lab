using System.Text.Json;

try
{
    if (args.Length != 1) throw new ArgumentException("Pass one JSON input file");
    using var data = JsonDocument.Parse(File.ReadAllText(args[0]));
    Console.WriteLine(JsonSerializer.Serialize(Analyze(data.RootElement)));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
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
    var netTorque=0m;
    var torques=new List<decimal>();
    foreach(var load in input.GetProperty("loads").EnumerateArray())
    {
        if(load.GetArrayLength()!=2) throw new ArgumentException("Expected arm and force");
        var torque=load[0].GetDecimal()*load[1].GetDecimal();
        netTorque+=torque;
        torques.Add(torque);
    }
    return new { netTorque,balanceForce=-netTorque/arm,torques };
}
