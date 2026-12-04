# Snow Dream (Pegasus). Needs the .NET 8 SDK and Godot 4.7.2 .NET (mono), the version the project pins (CI uses it).
# Put it at the default path below, or point GODOT at your copy: GODOT=/path/to/Godot just run
# Not Godot 4.6: it rewrites Pegasus.csproj and the .import files.

godot := env("GODOT", env("HOME") / ".local/share/godot/4.7.2-stable-mono/Godot_mono.app/Contents/MacOS/Godot")

default:
    @just --list

# Build the C# code (writes it where Godot loads it from)
build:
    dotnet build Pegasus.sln

# Import assets and compile the .yarn scripts; two passes, since a fresh checkout fails the first
import: build
    {{godot}} --headless --import
    {{godot}} --headless --import

# Run the game
run: import
    {{godot}} --path .

# Tag new Yarn lines and rebuild content/i18n/strings.csv
strings:
    dotnet run --project tools/strings

# Run the unit tests
test:
    dotnet test Pegasus.sln
