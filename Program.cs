using System.Text.Json;

try
{
    if (args.Length is < 1 or > 2 || args.Length == 2 && args[1] != "--summary")
        throw new ArgumentException("Usage: dotnet App.dll input.json [--summary]");
    string path = Path.GetFullPath(args[0]);
    using var data = JsonDocument.Parse(File.ReadAllText(path));
    var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    object report = Analyze(data.RootElement);
    if (args.Length == 2)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        foreach (string line in Summary(JsonSerializer.SerializeToElement(report, options)))
            Console.WriteLine(line);
    }
    else
    {
        Console.WriteLine(JsonSerializer.Serialize(report, options));
    }
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static string RequiredText(JsonElement item, string property)
{
    string? value = item.GetProperty(property).GetString();
    if (string.IsNullOrWhiteSpace(value))
        throw new ArgumentException($"{property} needs a value.");
    return value;
}

static object Analyze(JsonElement input)
{
    var names = new HashSet<string>(StringComparer.Ordinal);
    var batches = new List<object>();
    int totalOutside = 0;
    foreach (JsonElement item in input.GetProperty("batches").EnumerateArray())
    {
        string name = RequiredText(item, "name");
        if (!names.Add(name))
            throw new ArgumentException($"Duplicate batch: {name}.");
        decimal expected = item.GetProperty("expectedGrams").GetDecimal();
        decimal allowance = item.GetProperty("allowanceGrams").GetDecimal();
        if (expected < 0 || allowance < 0)
            throw new ArgumentException($"Batch {name} needs nonnegative expected grams and allowance.");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var readings = new List<decimal>();
        var outside = new List<object>();
        foreach (JsonElement sample in item.GetProperty("readings").EnumerateArray())
        {
            string id = RequiredText(sample, "id");
            decimal grams = sample.GetProperty("grams").GetDecimal();
            if (grams < 0 || !ids.Add(id))
                throw new ArgumentException($"Reading {id} in {name} repeats or has negative grams.");
            readings.Add(grams);
            decimal delta = grams - expected;
            if (Math.Abs(delta) > allowance)
                outside.Add(new { Id = id, Grams = grams, DeltaGrams = delta });
        }
        decimal? minimum = readings.Count > 0 ? readings.Min() : null;
        decimal? maximum = readings.Count > 0 ? readings.Max() : null;
        decimal? mean = readings.Count > 0 ? readings.Average() : null;
        totalOutside = checked(totalOutside + outside.Count);
        batches.Add(new { Name = name, ExpectedGrams = expected, AllowanceGrams = allowance,
            ReadingCount = readings.Count, MinimumGrams = minimum, MaximumGrams = maximum,
            MeanGrams = mean, SpreadGrams = maximum - minimum, Outside = outside });
    }
    return new { TotalOutside = totalOutside, Batches = batches };
}

static IEnumerable<string> Summary(JsonElement report)
{
    yield return $"Flagged readings | {report.GetProperty("totalOutside")}";
    foreach (JsonElement batch in report.GetProperty("batches").EnumerateArray())
    {
        string name = RequiredText(batch, "name");
        int count = batch.GetProperty("readingCount").GetInt32();
        if (count == 0)
        {
            yield return $"{name} | No measurements";
            continue;
        }
        decimal average = batch.GetProperty("meanGrams").GetDecimal();
        decimal spread = batch.GetProperty("spreadGrams").GetDecimal();
        yield return $"{name} | {count} readings | mean {average:0.##} g | spread {spread:0.##} g";
        yield return $"  Target {batch.GetProperty("expectedGrams")} g | allowance +/-{batch.GetProperty("allowanceGrams")} g";
        foreach (JsonElement sample in batch.GetProperty("outside").EnumerateArray())
        {
            decimal delta = sample.GetProperty("deltaGrams").GetDecimal();
            yield return $"  {RequiredText(sample, "id")} | {sample.GetProperty("grams")} g | {delta:+0.##;-0.##;0} g";
        }
    }
}
