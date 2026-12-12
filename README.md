# SBuild

A lightweight C# build system powered by Roslyn. It builds single files, projects and solutions without MSBuild.

```
dotnet tool install --global SBuild.Cli
```

## Commands

| Command | Description |
|---|---|
| `sbuild new solution <name> [-o dir]` | Creates a solution at `<name>/<name>.sbslnx` |
| `sbuild new project <name> [-t Executable\|Library] [-s solution] [-o dir]` | Creates a project and adds it to the solution (from `-s`, or the one in the current directory) |
| `sbuild add project <path> [-s solution]` | Adds an existing project to a solution |
| `sbuild add reference <path> [-p project]` | Adds a reference to another project or to a `.dll` |
| `sbuild build [-p path] [-c Debug\|Release] [-f] [--no-incremental]` | Builds a solution, a project or a single `.cs` file (`-ie` builds a single file as an executable) |
| `sbuild run [-p path] [-c Debug\|Release] [-f] [--no-incremental] [-- args]` | Builds and runs a program |
| `sbuild clean [-p path]` | Removes build output |

`path` can be a `.sbslnx` file, a `.sbproj` file, a `.cs` file or a directory. A directory resolves to the solution inside it if there is one, otherwise to the project.

## Project file (`.sbproj`)

```xml
<Project Name="App" TargetType="Executable">
  <TargetFramework>net10.0</TargetFramework>
  <LangVersion>latest</LangVersion>
  <AllowUnsafe>false</AllowUnsafe>
  <ImplicitUsings>true</ImplicitUsings>
  <Nullable>true</Nullable>
  <OutputPath>bin</OutputPath>
  <DefineConstants>FEATURE_FLAGS;CUSTOM_SYMBOL</DefineConstants>
  <References>
    <Reference>../Lib/Lib.sbproj</Reference>
    <Reference>libs/Other.dll</Reference>
  </References>
  <Excludes>
    <Exclude>Samples</Exclude>
  </Excludes>
</Project>
```

- **Sources:** every `*.cs` file under the project directory is compiled, recursively. `bin`, `obj`, hidden directories, entries from `Excludes` and nested projects (directories with their own `.sbproj`) are skipped.
- **References:** a reference is either a project (a `.sbproj` file or a directory containing one) or a `.dll`. Referenced projects are built automatically and before the projects that use them. Circular references are detected and reported as an error.
- **Output:** binaries are output to `OutputPath/<Configuration>/<TargetFramework>` (e.g. `bin/Debug/net10.0`). Dependencies are copied to the output directory together with their `.pdb` files. For an `Executable`, a `.runtimeconfig.json` is generated, so the program runs with `dotnet <Output>/App.dll`.
- **Configurations:** build with `-c Debug` or `-c Release` (defaults to `Debug`). `Debug` defines `DEBUG` and `TRACE` preprocessor symbols and uses `OptimizationLevel.Debug`. `Release` defines `RELEASE` and `TRACE` and uses `OptimizationLevel.Release`. Custom symbols can be added via `<DefineConstants>`.
- **Language version:** configure with `<LangVersion>` (e.g. `latest`, `preview`, `10.0`, `12.0`). When omitted or set to an empty/unrecognized value, it defaults to the latest language version.
- **Unsafe code:** configure with `<AllowUnsafe>true</AllowUnsafe>` (defaults to `false`) to enable unsafe code compilation.
- **Implicit usings:** `ImplicitUsings` adds the same global usings as the .NET SDK: `System`, `System.Collections.Generic`, `System.IO`, `System.Linq`, `System.Net.Http`, `System.Threading` and `System.Threading.Tasks`.
- **Target framework:** use the `netX.Y` format (X ≥ 5). Compilation always runs against the .NET runtime SBuild itself is running on; a mismatch produces a warning.
- **Paths:** all paths are relative to the project directory, and both `/` and `\` are accepted.

## Solution file (`.sbslnx`)

```xml
<Solution Name="MySolution">
  <Project Path="App/App.sbproj" />
  <Project Path="Lib/Lib.sbproj" />
</Solution>
```

Paths are relative to the solution directory. An entry can point to a `.sbproj` file or to a directory that contains exactly one.

## Notes

- **Incremental build:** SBuild tracks SHA-256 hashes of sources, references, manifests and outputs in a `.sbuildcache` file to skip compilation when inputs and outputs are up to date. Rebuild can be forced using `-f` / `--force` or `--no-incremental`.
- `clean` removes the whole output directory only if it lies inside the project directory. Otherwise it deletes just the project's own `.dll`, `.pdb`, `.runtimeconfig.json` and cache files across all configurations.

---

<p align="center">
  Part of <a href="https://github.com/sabaka-chabaka"><b>sabaka-chabaka's community</b></a> 🐾
</p>