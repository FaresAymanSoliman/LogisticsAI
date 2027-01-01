# MVP verification

The combined local branch is `integration/mvp`. The base is `develop` at `a99b7c7`. Each branch below builds on the preceding branch. The list records the implementation order, so reviewing an individual commit shows only its own change.

## Acceptance results

| Check | Observed result |
|---|---|
| ASP.NET Core / SQL Server | Six integration scenarios passed. The test harness applied the migration to isolated LocalDB databases. |
| Development data | On `feature/demo-data`, a repeat import preserved existing records and login credentials. The local import produced 16 shipments, 63 status events, five active pairs and seven model scores. A demo driver saw one assignment and its public lookup returned the matching timeline. |
| Allocation conflict | Two simultaneous requests produced one successful assignment and one 409 response. Direct duplicate inserts against all three filtered indexes failed. |
| Shipment integrity | Delivery and cancellation released every assignment. Reassignment linked the replacement, preserved history and advanced the version. |
| Public tracking | The test asserted the complete allowlist of response fields and the two fields in each event. |
| Python | Three tests passed, including invalid inputs, model output and single-class training rejection. |
| React | Five tests passed. TypeScript and the Vite production bundle built successfully. |
| Live services | Tested the PowerShell launcher, initial admin creation, repeated initialization, Vite proxy, SQL writes, Python scoring and prediction history. A new test shipment returned predicted=true. |
| Browser | Checked anonymous tracking, sign-in, the dashboard, filtered shipment list, details, pickup transition, prediction display and mobile menu at 390 CSS pixels. |
| Cleanup | Stopped the test services and dropped the temporary QA database. No test credentials or customer data are included. |

Run the [test commands](../README.md#-testing) to reproduce the automated checks. The manual browser checks used synthetic records. For the SQL Server test matrix and expected behavior see [requirements](requirements.md#integration-coverage).

## Boundaries

This run used Windows, .NET SDK 11.0.100, runtime 11.0.0, SQL Server LocalDB 17, Python 3.14 and Node 24. The NuGet dependency was updated, but the local runtime was left unchanged. Use a patched runtime per the [runtime advisory](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) before deploying. The tests establish functional behavior on this host. They do not measure production throughput or forecast accuracy on real shipments.

## Branch map

| Branch | Commit | Change |
|---|---|---|
| `feature/persistence` | `c743053` | model logistics records and enforce SQL Server constraints |
| `feature/identity` | `d181ae2` | authenticate staff and manage account access |
| `fix/nuget-advisory` | `58763bb` | pin patched cryptography and JWT packages |
| `feature/customers` | `ab64a90` | manage customer contact records |
| `feature/drivers` | `4a0b8fa` | register drivers and expose active assignments |
| `feature/vehicles` | `c38645d` | manage vehicles and validate capacity |
| `feature/shipments` | `1e711da` | create, search and edit versioned shipments |
| `feature/assignments` | `6749fc0` | assign shipments atomically with resource conflict handling |
| `feature/reassignment` | `c6cb8bc` | replace delayed assignments and preserve the release chain |
| `feature/status-transitions` | `40666b6` | enforce the shipment lifecycle and release terminal assignments |
| `feature/public-tracking` | `af95fc1` | expose a restricted public tracking timeline |
| `feature/delay-model` | `01f4188` | train and serve versioned Python delay probabilities |
| `feature/prediction-history` | `0d93b0f` | store validated predictions and support manual retry |
| `feature/reporting` | `f90d612` | report shipment flow, risk and fleet utilization |
| `feature/integration-tests` | `462d649` | verify shipment invariants with isolated SQL Server databases |
| `feature/web-client` | `5a1dce7` | add responsive React client and staff sessions |
| `feature/tracking-page` | `c8253ee` | build a public shipment lookup and live event timeline |
| `feature/accounts-ui` | `ac1f7c7` | add admin account provisioning and activation controls |
| `feature/customer-directory` | `8d5ea19` | add a searchable customer directory |
| `feature/driver-directory` | `0ef93d4` | manage linked driver profiles and availability |
| `feature/vehicle-directory` | `0775e9d` | manage fleet capacity and vehicle availability |
| `feature/shipment-workspace` | `9e57016` | create and review shipments in the staff workspace |
| `feature/dispatch-ui` | `665ea07` | add assignment and replacement controls to shipment details |
| `feature/status-ui` | `1db7e64` | let drivers and dispatch record permitted status changes |
| `feature/prediction-ui` | `cfef086` | display historical delay risk and allow prediction retries |
| `feature/dashboard-ui` | `325536a` | visualize shipment activity and utilization in the dashboard |
| `fix/directory-search` | `e4aeeeb` | narrow generic directory fields before text search |
| `feature/local-runner` | `8315d49` | start the development stack with a PowerShell launcher |
| `fix/prediction-transport` | `8947ee0` | send length-delimited prediction requests to Python WSGI |
| `fix/mobile-navigation` | `31baf09` | keep staff navigation accessible on narrow screens |
| `fix/high-risk-filter` | `f669f08` | match dashboard risk drill-down to open high-risk shipments |
| `docs/operations` | `263eab5` | replace scaffold instructions with setup and operations guides |
| `feature/web-tests` | `1be7457` | exercise React tracking, permission and dispatch workflows |
