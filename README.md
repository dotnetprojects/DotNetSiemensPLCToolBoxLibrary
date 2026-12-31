[![Build status](https://ci.appveyor.com/api/projects/status/j96f95ejg1cj4u6q/branch/master?svg=true)](https://ci.appveyor.com/project/jogibear9988/dotnetsiemensplctoolboxlibrary/branch/master)

DotNetSiemensPLCToolBoxLibrary
==============================

Switch from Codeplex http://siemensplctoolboxlib.codeplex.com/ to GitHub

NuGet
=====
https://www.nuget.org/packages/DotNetProjects.DotNetSiemensPLCToolBoxLibrary/

Description
==============================

A CSharp Library for working with Siemens Step5 and Step7 Projects, connecting to S5 or S7 PLC's. 
This Library also works under Mono/MonoTouch

S5 and S7 communication
==============================

`PLCConnection` uses managed C# for ISO-on-TCP (including S7 routing and CP 243),
NetLink Lite/Pro, serial MPI/PPI and S5 AS511. Existing ISO configurations (122 and 9122)
select the same implementation. No configuration change is needed.

```csharp
using DotNetSiemensPLCToolBoxLibrary.Communication;

using var plc = new PLCConnection(new PLCConnectionConfiguration
{
    CpuIP = "192.168.1.10",
    CpuRack = 0,
    CpuSlot = 2,
    ConnectionType = LibNodaveConnectionTypes.ISO_over_TCP
});
plc.Connect();
var value = plc.ReadValue("DB1.DBW0");
```

Serial adapters use `System.IO.Ports` and require an accessible device.
For MPI, select the variant by its .NET enum name. The old wrapper passed
enum numbers 1 through 4 directly to a C API numbered 0 through 3.
Check the variant on existing serial installations before deployment.

S5 AS511 uses the configured serial port, baud rate and parity. It supports
memory and DB reads and writes plus CPU start/stop. AS511 has no atomic bit
write. Use byte writes only when your application controls the entire byte.

The three S7ONLINE options require Windows and an installed Siemens
`S7onlinx.dll` matching the process architecture. They call the driver directly.
Automatic detection reads the configured access point from the Siemens registry.

No native libnodave files are required or packaged. Direct users of the retired
experimental `Communication.Library` namespace or low-level native wrappers
should switch to `PLCConnection`. Existing enum names and managed conversion
helpers are retained for compatibility.

Run `dotnet test ToolBoxLibUnitTests/ToolBoxLibUnitTests.csproj` with .NET 8.
The tests compare captured request bytes from the former C fork and exercise
local simulated peers. They never connect to a physical controller.

Features
==============================
- Support for Connecting to Siemens S7-300/400 and S5 PLCs
- Support for TIA Portal Projects via the Openness API
- Support for reading S7 DataTypes and Converting them to DotNet ones
- Support for combining multiple different Tags to one Read-Request 
- Support for reading Step5 Projects (*.S5D)
- Support for reading Step7 V5.5 Projects (*.S7P)
- Support for MC5 to AWL or DB
- Support for MC7 to AWL or DB
- Support for all S7 Blocks (DB, FB, FC, OB, SDB, SFC, SFB, UDT, VAT)
- Support for most S5 Types (DB, FB, PB, SB, OB, FX, DX, FK, PK, OK, SK, DKX, FKX, FV, DV, FVX, DVX) (BB is missing at the moment)
- Support for the VarTab Functions of S7 PLCs


Credits
==============================
Thanks go to Human (SPS-Forum) for his work on MC7toAWL and Thomas_V2 (SPS-Forum) for Infos about linkhrs.lnk

And to Brian Duke for his DBF parsing Code: http://www.codeproject.com/KB/bugs/LoadDBF.aspx

SevenMag -> For CP Read Code


Special thanks
==============================
![ReSharper](http://www.jetbrains.com/img/logos/logo_resharper_small.gif)  
[ReSharper](http://www.jetbrains.com/resharper/) - the most advanced productivity add-in for Visual Studio!


Trademarks
==============================
Step 5, Step 7, S7-300, S7-400 are Trademarks of Siemens

