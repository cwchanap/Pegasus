using System;
using System.IO;
using Pegasus.Tools;

// dotnet run --project tools/strings: tags new Yarn lines with #line: IDs and rebuilds content/i18n/strings.csv.
var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
while (dir != null && !File.Exists(Path.Combine(dir.FullName, "project.godot"))) dir = dir.Parent;
if (dir == null)
{
    Console.Error.WriteLine("Run this inside the game's folder (no project.godot above here).");
    return 1;
}
Console.Write(StringsTable.Refresh(dir.FullName));
return 0;
