$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$dll = Join-Path $root 'lib\HIDMaestro.Core.dll'
if (!(Test-Path $dll)) { throw 'Execute na raiz do projeto BANGPad.' }
# Use the same .NET runtime as BANGPad, not Windows PowerShell's CLR.
$temp = Join-Path ([IO.Path]::GetTempPath()) ('BANGPad-Rumble-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try {
@'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup></Project>
'@ | Set-Content (Join-Path $temp 'Inspect.csproj') -Encoding UTF8
@'
using System.Reflection;
using System.Runtime.Loader;
var path = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (ctx, name) => {
    var candidate = Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll");
    return File.Exists(candidate) ? ctx.LoadFromAssemblyPath(candidate) : null;
};
var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
Console.WriteLine(assembly.FullName);
Type[] types;
try { types = assembly.GetTypes(); }
catch (ReflectionTypeLoadException ex) { types = ex.Types.OfType<Type>().ToArray(); foreach(var e in ex.LoaderExceptions) Console.WriteLine(e?.Message); }
var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
var selected = new HashSet<Type>();
foreach (var t in types.Where(t => t.IsVisible)) {
    foreach (var ev in t.GetEvents(flags).Where(e => e.Name.Contains("Output", StringComparison.OrdinalIgnoreCase) || e.Name.Contains("Rumble", StringComparison.OrdinalIgnoreCase))) {
        Console.WriteLine($"EVENT {t.FullName}.{ev.Name}: {ev.EventHandlerType}");
        var invoke = ev.EventHandlerType?.GetMethod("Invoke");
        Console.WriteLine($"  {invoke}");
        if(invoke != null) foreach(var p in invoke.GetParameters()) selected.Add(p.ParameterType);
    }
    if(t.Name.Contains("Output") || t.Name.Contains("Rumble") || t.Name == "HMContext") selected.Add(t);
}
foreach(var t in selected.OrderBy(t=>t.FullName)) {
    Console.WriteLine($"TYPE {t.FullName}");
    if(t.IsEnum) foreach(var n in Enum.GetNames(t)) Console.WriteLine($"  ENUM {n} = {Enum.Parse(t,n):D}");
    foreach(var p in t.GetProperties(flags)) Console.WriteLine($"  PROPERTY {p.PropertyType} {p.Name}");
    foreach(var f in t.GetFields(flags)) Console.WriteLine($"  FIELD {f.FieldType} {f.Name}");
    foreach(var m in t.GetMethods(flags).Where(m=>!m.IsSpecialName)) Console.WriteLine($"  METHOD {m}");
}
'@ | Set-Content (Join-Path $temp 'Program.cs') -Encoding UTF8
    $log = Join-Path $root 'rumble-api.log'
    dotnet run --project (Join-Path $temp 'Inspect.csproj') -- $dll 2>&1 | Tee-Object -FilePath $log
    if ($LASTEXITCODE -ne 0) { throw "Diagnostico falhou. Consulte $log" }
} finally { Remove-Item -LiteralPath $temp -Recurse -Force }
