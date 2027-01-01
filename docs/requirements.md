# LogisticsAI MVP requirements and implementation decisions

The [database design](database-design.md) defines the integrity rules. This document covers API behavior and decisions left open by the original requirements.

## Storage

Use SQL Server with EF Core 11. The initial migration creates eight tables with restrictive foreign keys. All application timestamps use UTC. A filtered unique index for each of shipment, driver and vehicle protects active assignments. Historical rows remain available after release. Development defaults to the LogisticsAI database on Windows LocalDB. Override the connection with `ConnectionStrings__Logistics`.

