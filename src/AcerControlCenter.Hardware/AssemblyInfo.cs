using System.Runtime.InteropServices;
using System.Runtime.Versioning;

[assembly: SupportedOSPlatform("windows")]
// Native libraries are loaded from System32 only, which prevents DLL planting next to the executable.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
