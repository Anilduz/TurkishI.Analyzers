using System.Globalization;

// The "Turkey test": the same code gives different answers once the culture is tr-TR.
CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

var fileName = "INDEX.HTML";
var userInput = "id";

Console.WriteLine($"\"{fileName}\".ToLower()          = {fileName.ToLower()}");          // TRI001
Console.WriteLine($"\"{fileName}\".ToLowerInvariant() = {fileName.ToLowerInvariant()}");
Console.WriteLine();

Console.WriteLine($"\"id\".ToLower() == \"ID\".ToLower()  = {userInput.ToLower() == "ID".ToLower()}"); // TRI003
Console.WriteLine($"string.Equals(..., OrdinalIgnoreCase) = {string.Equals(userInput, "ID", StringComparison.OrdinalIgnoreCase)}");
Console.WriteLine();

Console.WriteLine($"\"{fileName}\".StartsWith(\"index\") = {fileName.ToLower().StartsWith("index")}"); // TRI001 + TRI002
