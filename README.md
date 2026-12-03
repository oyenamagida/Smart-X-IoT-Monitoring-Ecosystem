# Smart-X – IoT Mesh Management Platform

A full-stack IoT management platform developed to simulate, monitor and manage distributed IoT devices through a centralised system. Smart-X processes sensor telemetry, manages real-time device operations and models mesh network connectivity using advanced data structures and graph algorithms.

The platform is built around a **.NET 10 backend** and a **Blazor Server frontend**, demonstrating backend API development, algorithm implementation, data processing and network topology management.

## Key Features

- **IoT Device Management:** Register and manage simulated IoT devices using unique identifiers, deployment locations and sensor categories.
- **Telemetry Processing:** Handle different sensor data types, including numerical readings and Boolean device states.
- **Generic Data Handling:** Implement a reusable `TelemetryPacket<T>` structure to support strongly typed telemetry without unnecessary boxing and unboxing.
- **Real-Time Device Management:** Process incoming telemetry, manage device states and support operational commands.
- **Advanced Data Structures:** Apply queues, priority queues, stacks, dictionaries and hash sets to organise and optimise data processing.
- **Historical Telemetry Queries:** Use a self-balancing AVL tree to efficiently retrieve timestamped sensor readings over specified ranges.
- **Network Topology Modelling:** Represent IoT devices and their connections using a graph structure.
- **Network Traversal:** Apply Breadth-First Search (BFS) and Depth-First Search (DFS) to identify connected devices and explore network paths.
- **Minimum Spanning Tree:** Implement Prim's algorithm to calculate an efficient network structure based on connection weights.
- **Audit and Monitoring:** Support visibility into system activity and device operations.

## Technology Stack

| Category | Technologies |
|---|---|
| Backend | C#, .NET 10, ASP.NET Core |
| Frontend | Blazor Server |
| API | RESTful Web API |
| Data Structures | AVL Trees, Graphs, Queues, Stacks, Dictionaries, Hash Sets |
| Algorithms | BFS, DFS, Prim's Minimum Spanning Tree |
| Development Tools | Visual Studio, Git, GitHub |

## Architecture

Smart-X uses a layered application architecture, separating the frontend interface from backend processing.

- **SmartX.Api:** Handles backend functionality, API endpoints and application logic.
- **SmartX.Web:** Provides the Blazor Server interface through which users interact with the platform.
- **Services:** Encapsulate reusable application logic and custom data structure implementations.

## Technical Highlights

A major focus of the project was implementing data structures to solve practical IoT processing problems rather than relying exclusively on built-in collections.

The AVL tree supports efficient historical telemetry range queries, while the graph implementation models device connectivity. BFS and DFS provide network traversal capabilities, and Prim's algorithm calculates a minimum spanning tree from a designated gateway.

These implementations demonstrate the application of algorithmic concepts to a simulated IoT environment.

## Running the Project

Clone the repository:

```bash
git clone https://github.com/YOUR_USERNAME/YOUR_REPOSITORY.git
cd YOUR_REPOSITORY
```

Open the solution in Visual Studio and restore the NuGet dependencies.

Build the solution:

```bash
dotnet restore
dotnet build
```

Run the backend API and frontend projects using the configured launch profiles in Visual Studio, or run each project separately using the .NET CLI.

> Add the actual project paths, database configuration and required environment variables here before publishing the repository.

## Project Context

**Institution:** The Independent Institute of Education (IIE)  
**Modules:** Programming 3B (PROG7312) and Advanced Application Development (AAPD7112)  
**Project:** Smart-X IoT Mesh Ecosystem  
**Year:** 2026

---

*This project demonstrates practical experience in .NET application development, REST API integration, advanced data structures, graph algorithms and the application of computer science concepts to real-world IoT scenarios.*
