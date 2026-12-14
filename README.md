# IndustrialTraining

A collection of practical exercises for learning programming and industrial software development. The repository is organized by training phase, moving from C++ and C# fundamentals into data access, industrial communications, HMI/SCADA, and background services.

Traccia e spiegazioni nel pdf.
## What you'll find

| Area | Project(s) | Focus |
| --- | --- | --- |
| C++ fundamentals | `Fase 1 - es1.1 c++`, `Fase 1 -c++`, `Fase 1 es 1.2` | Early programming exercises in Visual Studio C++ projects |
| C# fundamentals | `Fase 1B - c#` | C# exercises and the transition from C++ |
| Data access | `Fase2_DataAccessLayer` | Database access with Dapper and Microsoft.Data.SqlClient |
| TCP communication | `Fase3_Es3_2_TcpSocket` | TCP socket programming |
| Modbus | `Fase3_Es3_3_Modbus` | Modbus communication using FluentModbus |
| HMI / SCADA | `Fase3_Es3_4_HmiScada_WPF` | A WPF desktop application |
| Background services | `Fase3_Es3_5_WorkerService` | A hosted worker service with Windows Service integration and Serilog logging |

## Technology

The C# projects use **modern .NET 10** (`net10.0`); the WPF application targets `net10.0-windows`. These projects do **not** target the older .NET Framework 4.x. The C++ exercises are Visual Studio `.vcxproj` projects.

## Getting started

- Install the .NET 10 SDK to build and run the C# projects.
- Build a C# project from the repository root, for example:

  ```sh
  dotnet build Fase2_DataAccessLayer/Fase2_DataAccessLayer.csproj
  ```

- Run a console project with `dotnet run --project <path-to-project.csproj>`.
- The WPF application requires Windows to run. Open the C++ `.vcxproj` projects in Visual Studio with the C++ development workload installed.

Each exercise is a standalone project; select the project matching the topic you want to explore.
