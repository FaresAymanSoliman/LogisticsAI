# LogisticsAI MVP requirements and implementation decisions

The [database design](database-design.md) defines the integrity rules. This document covers API behavior and decisions left open by the original requirements.

## Storage

Use SQL Server with EF Core 11. The initial migration creates eight tables with restrictive foreign keys. All application timestamps use UTC. A filtered unique index for each of shipment, driver and vehicle protects active assignments. Historical rows remain available after release. Development defaults to the LogisticsAI database on Windows LocalDB. Override the connection with `ConnectionStrings__Logistics`.

## Staff accounts

Run the explicit initialization command once to apply migrations and bootstrap the first admin. No default credentials are distributed. Sign in via `POST /api/auth/login` with email and password. Send the returned one-hour token using the Bearer scheme. Each authorized request rechecks account activity and role. Development generates a new signing key on process restart unless configured. Production requires `Jwt__Key`.

Admins can list and create accounts at `/api/users` and use `PUT /api/users/{id}/activation` with `isActive`. Roles are fixed. An admin cannot disable their own account or a driver with an active assignment. Admins can also perform manager operations. Drivers can only work on their current assignment. Login and public lookups share a per-IP rate limit of 30 per minute.

### Runtime maintenance

The API pins Microsoft.Bcl.Cryptography 11.0.1 to resolve the transitive NuGet warning. Deploy ASP.NET Core and .NET runtimes 11.0.1 or later on the 11.0 line as well. See [Microsoft's advisory](https://github.com/advisories/GHSA-jhxf-6qff-p2jg).

## Customers

Dispatch staff can list and register customers with `GET` and `POST /api/customers`. Update the full contact record with `PUT /api/customers/{id}`. A name, phone and address are required. Email is optional. No customer login is needed. Changes to contact details leave shipment route addresses intact.

## Drivers

`GET /api/drivers/accounts` lists unlinked active Driver accounts. Register a profile with `POST /api/drivers`. Account and license must each be unique. `GET /api/drivers` returns profile and account flags plus the current shipment ID. `PUT /api/drivers/{id}` updates phone, license and activation. A driver is available only when both flags are true and no shipment is assigned.

## Vehicles

Dispatch staff use `GET` and `POST /api/vehicles` for the fleet and `PUT /api/vehicles/{id}` for changes. Plates must be unique. Capacity, distance and weight accept positive values with at most two decimal places. Only active, unassigned vehicles are available. Assigned vehicles cannot be edited.

## Shipments

`GET /api/shipments` accepts status, search (tracking number, customer or city), page and size (1–100). `GET /api/shipments/{id}` returns the route, customer contact, history, assignments and Base64 rowVersion. Drivers can only see their active shipment, without staff notes or previous assignments.

Dispatch uses `POST /api/shipments` to create a Pending shipment with initial history and a random 96-bit tracking number. Edit a Pending shipment with `PUT /api/shipments/{id}`. Send a future delivery time with a UTC offset. Include the rowVersion from the last detail response on edits, assignments and status changes. Refresh after HTTP 409.

## Dispatch

Use `POST /api/shipments/{id}/assignments` with driverId, vehicleId, rowVersion and an optional note. The API checks the shipment state, active resources, current usage and weight in a serializable transaction. The new assignment, Assigned status and history commit together. Capacity errors return 400. Allocation conflicts, stale updates and SQL deadlocks return 409.

## Delayed reassignment

Use the same assignments endpoint on a Delayed shipment with a required reason in note. Change one or both resources. The original pair can stay on the job without calling this endpoint. The previous row closes before insertion, and the new row references it. The shipment version advances, while status stays Delayed and no status event is added.

## Status transitions

Send status, rowVersion and an optional note to `POST /api/shipments/{id}/status`. A reason is required for Delayed and Cancelled. Dispatch staff and the assigned driver can record Assigned → PickedUp → InTransit → Delivered. InTransit can enter Delayed and resume via InTransit. Dispatch can cancel any nonterminal shipment. Pickup and delivery record actual times. Delivered and Cancelled release the assignment in the same transaction and are terminal.

## Public tracking

`GET /api/tracking/{number}` is anonymous and accepts the full tracking number. The response is limited to the number, current status, two cities, estimated delivery time and ordered public events (status and time). The status Delayed is visible. Notes, reasons, staff, customer details, street addresses and predictions stay private. Treat tracking numbers as private links.

## Python model

Run `python ai-service/service.py` for local WSGI inference on 127.0.0.1:8010. The committed logistic regression model uses deterministic synthetic data. Its outputs demonstrate the workflow only. Never interpret its validation score as real-world accuracy. The API sends distanceKm, weightKg, shippingMethod and promisedHours (the interval from creation to estimated delivery). It sends no customer details. Probabilities below 0.35 are Low, from 0.35 to below 0.65 are Medium and from 0.65 are High. The model does not estimate delay minutes.

Reproduce the demo with `python ai-service/train.py`. For real data, use `python ai-service/train.py --csv PATH --output PATH_TO_NEW_MODEL.json` with a chronological UTF-8 CSV containing those four headers plus delayed (1 when actual delivery was later than the original promise, 0 otherwise). Include only completed shipments, exclude cancellations and keep the dataset out of Git. Both outcomes must occur in the first 80%. The last 20% reports a Brier score (mean squared probability error, lower is better). Check calibration and performance by service and route on representative data before operational use. Set LOGISTICS_MODEL to the reviewed JSON and restart. Version strings identify source, feature set and coefficient digest. Use a production WSGI host on a private network for deployment.

## Prediction history

After a shipment is created or edited, the backend attempts inference with a three-second timeout. A failed service call leaves the saved shipment usable and returns predicted=false. Dispatch can request another score on an open shipment with `POST /api/shipments/{id}/predictions`. Invalid scores and stale results are discarded. A failed manual request returns 503. Model results are append-only snapshots and never trigger status changes. The latest recorded score may predate an edit if inference failed. Set `Prediction__Url` to override the local service base URL.

## Reporting

`GET /api/dashboard` returns lifetime totals and status counts, assigned pairs, active drivers and vehicles, open shipments whose latest recorded risk is High, and seven calendar days of creation and delivery counts in UTC. Utilization divides assigned pairs by active resources of each type. Counts are live reads, so concurrent updates can briefly cause differences across metrics.

## Integration coverage

`dotnet test backend` runs xUnit scenarios against the migrated SQL Server schema. Each fixture uses a distinct LogisticsAI_Test_GUID database, checks its name, and removes it at teardown. A fake HTTP transport isolates the model for valid, invalid and offline responses. The default is LocalDB. For another test server set LOGISTICS_TEST_SQL to a connection with database creation privileges. The fixture overrides the catalog. Never use production credentials.

| Design checks | Scenario |
|---|---|
| 1–3, 17 | Direct duplicate inserts against each filtered index and duplicate plate API conflict |
| 4–15, 18–20 | Delayed replacement, rejection cases, public field allowlist, timestamps and terminal release |
| 16 | Concurrent API requests, one winner and one conflict |
| Additional | Role checks, revocation, stale writes, capacity, dashboard and prediction history |
| Sample data | [Development import](operations.md#sample-data), repeated runs, existing record preservation, chronological timelines and driver access |

## Web client

The React 19 client uses strict TypeScript, Vite and a same-origin /api proxy. Navigation uses URL fragments. Sign-in stores the token in memory and clears it on logout, expiry or a 401 response. Reloading signs you out. The API enforces access regardless of which screens are visible. Fonts and icons are bundled locally.

### Tracking screen

Visitors enter a tracking number on the home page. The screen requests an update every 30 seconds, displays events newest first in local time and supports manual refresh. The staff sign-in link opens a separate form.

### Account screen

Admins can search by staff name, email or role, add accounts with a minimum 12-character password, and confirm access changes. Create the Driver account before registering a driver profile.

### Customer directory

Dispatch can create, find and update a recipient from Customers. Register a customer before creating their first shipment.

### Driver directory

The Drivers screen links eligible accounts, updates profile status and displays a link to the active shipment when a driver is occupied.

### Vehicle directory

The Vehicles screen shows capacity, availability and active jobs. Editing is offered for unassigned vehicles only.

### Shipment workspace

Search the paginated list by route, tracking number or customer and filter by status. Select a shipment for addresses, contact details, history and a selectable tracking code. Dispatch can create and edit Pending jobs. Drivers see only their current job. Datetimes use the browser's time zone.

### Dispatch controls

Open a Pending or Delayed shipment to allocate resources. The picker filters by availability and capacity. Reassignment keeps the current pair selectable so dispatch can replace either resource. The API rechecks eligibility on submit.

### Driver and status controls

The shipment view offers actions for the current state and role. Each action asks for confirmation. Delay and cancellation require a reason. A driver returns to My assignment after delivery.

### Risk display

Dispatch can see the latest risk on the shipment list, review timestamped scores on the detail page and request a fresh prediction. Demo scores carry a warning. Drivers and public visitors do not receive scores.

### Operations overview

Admins and managers land on the overview. Review the seven-day activity chart, fleet utilization, status counts and recent shipments. Select a status to open its filtered shipment list. The dashboard refreshes every 30 seconds.

### Search behavior

Directory search checks text values case-insensitively and ignores numeric keys and flags. Clearing the search shows all rows.

## Windows development launcher

Run `./Start-Local.ps1 -Initialize` in a dedicated PowerShell session for first setup. It installs missing npm dependencies, builds the API, runs migrations, prompts for the first admin credentials when absent, clears bootstrap variables, and starts the Python, ASP.NET Core and Vite processes on loopback. Startup checks the health, OpenAPI and web endpoints. Later use `./Start-Local.ps1`. Ctrl+C stops the processes launched by this script.

### Prediction transport verification

The client buffers its four numeric and categorical inputs as a small JSON request with a known Content-Length. The local WSGI server needs that length to read the request body. The HTTP test double checks length and field names. For a live smoke test start all three services, create a shipment and verify the model version appears in shipment details, then run prediction again and check both rows.

### Small screens

Below 851 CSS pixels, use the Menu button in the header to reach every staff page. Selecting a page collapses the menu.

### High risk drill-down

The High risk tile uses `GET /api/shipments?highRisk=true` to show the same open jobs counted on the dashboard. This filter is limited to dispatch roles.

## Web tests

Run `npm --prefix frontend test` for the Vitest and React Testing Library suite. It uses jsdom with mocked HTTP responses to check tracking privacy, driver permissions in the interface, resource filtering, the risk drill-down and case-insensitive customer search. The backend tests independently verify authorization and data integrity.
