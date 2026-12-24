# AutoCare

**Vehicle Maintenance & Oil Change Reminder System**

## The problem

Car owners forget when they last changed the oil or the filters, and at what mileage.
They miss services, and the car pays for it.

## The idea

The owner records their vehicles and every service they do (oil change, air filter, brakes…).
AutoCare works out when each service is due next and tells the owner whether each vehicle is
**OK**, **Due soon** or **Late**.

## Who uses it

- **Vehicle owner:** adds their own vehicles, records services, updates the odometer and sees what is due.
  An owner only ever sees and changes their own vehicles.
- **Admin:** manages the service types (name and how often each one is needed) and sees a report on all vehicles.
  New accounts are always owners; the admin account is created with the system. The admin has no vehicles, so the vehicle pages are only for owners.

## Service types

Each service type has an interval in **km** and in **months**. For example:

| Service type | Every |
|---|---|
| Oil change | 5,000 km or 3 months |
| Air filter | 15,000 km or 12 months |
| Brakes | 30,000 km or 24 months |

## When is the next service due?

When a service is recorded, the next one is calculated straight away:

- **Next due km** = km at the service + the type's km interval
- **Next due date** = service date + the type's months

The service is due at whichever comes first. Example: an oil change at 85,000 km on 2026-12-16
is due again at **90,000 km** or on **2027-03-16**.

## Status of a service

| Status | When |
|---|---|
| **Late** | the odometer has reached the due km, or the due date has passed |
| **Due soon** | less than 500 km or less than 7 days are left |
| **OK** | anything else |

## Status of a vehicle

- A vehicle has many services of many types. Only the **latest service of each type** counts:
  a new oil change replaces the old one, so an old oil change can never make the car look late.
- The vehicle shows the **worst** status among those latest services (Late, then Due soon, then OK).
- A vehicle with no services yet shows **No records**.

## Rules

- **Odometer:** it can never go down. Recording a service at a higher km than the odometer moves the odometer up.
  A service at a lower km is allowed (an old service being recorded late), but the odometer stays where it is.
- **Service date:** cannot be in the future.
- **Plate numbers** and **emails** are unique.
- **Editing a service** recalculates its next due km and date.
- **Changing a service type's interval** affects new services only. Services already recorded keep their due dates.
- **A service type that is in use** by recorded services cannot be deleted.

## Admin report

- Total number of vehicles
- How many are **OK**, **Due soon**, **Late** and have **No records**
- The list of **late and upcoming services** (late first), with the plate, owner and due date
- The list of all vehicles, with their owner, mileage and status

## User guide

### 1. Log in (both roles)

1. Open the site. The **Login** page opens first.
2. Enter your email and password and press **Log in**.
   - An **owner** goes to **My Vehicles**. An **admin** goes to the **Admin Dashboard**.
   - New owner? Press **Register**, enter your name, email and a password (4 characters or more).
3. Press **Log out** in the top bar when you finish.

### 2. Owner: My Vehicles

- At the top, a **red** box reminds you of vehicles that are **late** for service, and a **yellow** box of services **due soon**.
- Each vehicle shows its mileage, its **next service** (km or date) and its status: **OK** (green), **Due soon** (orange), **Late** (red) or **No records** (grey).
- **Search:** type part of a plate number (for example `12-34`) and press **Search**.

### 3. Owner: add a vehicle and record a service

1. Press **Add Vehicle**, enter the plate number, model, year and current mileage, then **Save**.
2. Next to the vehicle press **Add service**, choose the service type, the date, the km and the cost, then **Save**.
   The message shows when the next service is due.

### 4. Owner: update and history

- **Update km:** enter the new odometer reading. It can only go up. You are asked "Are you sure?" before it is saved.
- **History:** shows every service of the vehicle. Choose a **From** and **To** date and press **Search** to see only the services in those dates. **Clear** shows them all again.
- **Edit** (in History): change a service; its next due km and date are calculated again.

### 5. Admin: dashboard and report

- **Report:** the number of vehicles and how many are OK, Due soon, Late and No records.
- **Late and upcoming services:** every service that is late or due soon, with the plate, owner and due date (late first).
- **All vehicles:** every vehicle with its owner, mileage and status.
- **Service types:** add a type (name, every km, every months), **Edit** it, or **Delete** it (you are asked to confirm).

### 6. Messages

| When | Message |
|---|---|
| Wrong email or password | Wrong email or password. |
| Opening a page without logging in | Please log in first. |
| An owner opens an admin page (or the admin opens an owner page) | You do not have permission to open that page. |
| Adding a plate number that already exists | A vehicle with plate number ... already exists. |
| Negative mileage | Mileage cannot be negative. |
| New mileage lower than the current one | New mileage cannot be less than the current mileage (... km). |
| History search with From after To | The From date cannot be after the To date. |
| Deleting a service type that is in use | Cannot delete ...: it is used in maintenance records. |
| A vehicle or service is saved | Vehicle added successfully. / Maintenance record added. Next ... |

## Technologies

| Part | Technology | Used for |
|---|---|---|
| Language | **C#** | All the server code |
| Framework | **ASP.NET Core MVC** on **.NET 10** (LTS) | Models, Views and Controllers: a form goes to a controller, which reads or saves data and returns a page |
| Database | **PostgreSQL** | Stores users, vehicles, service types and maintenance records |
| Data access | **Entity Framework Core 10** with **Npgsql** | Maps the C# classes to tables; migrations create the tables |
| Pages | **Razor views** (`.cshtml`) | HTML pages filled with data from the controllers |
| Styling | **Bootstrap 5** (from its CDN) | Ready classes for buttons, tables, forms and messages |
| Scripts | One line of **JavaScript** (`confirm`) | "Are you sure?" before deleting or saving changes |
| Passwords | **BCrypt.Net-Next** | Hashing passwords before they are saved |
| Login state | **ASP.NET Core Session** | Keeps the logged-in user's id, name and role |
| Tests | **xUnit** with **EF Core InMemory** | Unit tests for the rules and the controllers, without PostgreSQL |
| Source control | **Git** and **GitHub** | Sharing the code; each member commits from their own account |
| Tools | Visual Studio or VS Code, pgAdmin 4, `dotnet-ef` | Writing code, viewing the database, running migrations |

## Project structure

```text
AutoCare/
├── AutoCare.sln
├── database/
│   ├── schema.sql          the 4 tables as SQL (PostgreSQL)
│   └── seed.sql            test data: the 2 accounts, 3 service types and 3 vehicles
├── AutoCare.Web/           the website (3 tiers)
│   ├── Views/              Tier 1: pages (Razor + Bootstrap)
│   ├── Controllers/        Tier 2: requests, checks and rules
│   ├── Services/           Tier 2: next due date and status (MaintenanceHelper)
│   ├── Models/             Tier 3: the tables as C# classes
│   ├── Data/               Tier 3: AppDbContext and the first data (SeedData)
│   └── Migrations/         Tier 3: creates the tables
└── AutoCare.Tests/         unit tests (xUnit)
```

## How to run

**You need:** [.NET 10 SDK](https://dotnet.microsoft.com/download) and [PostgreSQL](https://www.postgresql.org/download/) (pgAdmin is optional).

1. Get the code:
   ```bash
   git clone https://github.com/mouminaaabu-dot/AutoCare.git
   cd AutoCare
   ```
2. Open `AutoCare.Web/appsettings.json` and put your own PostgreSQL password in the connection string:
   ```json
   "DefaultConnection": "Host=localhost;Port=5432;Database=autocare;Username=postgres;Password=YOUR_PASSWORD"
   ```
3. Run the website:
   ```bash
   dotnet run --project AutoCare.Web
   ```
   On the first run the app creates the `autocare` database and its tables by itself, and adds the first data.
   (You can also create the tables by hand with `database/schema.sql`, then add the test data with `database/seed.sql`.)
4. Open **http://localhost:5049** and log in:

   | Account | Email | Password |
   |---|---|---|
   | Admin | admin@autocare.com | admin123 |
   | Owner (with 3 sample vehicles) | abed@autocare.com | 1234 |

## Tests

Run all the tests (they use an in-memory database, so PostgreSQL is not needed):

```bash
dotnet test
```

| Test | FR | Input | Expected | Result |
|---|---|---|---|---|
| TC-01 | FR-1 | admin@autocare.com / admin123 | Goes to the admin dashboard | Pass |
| TC-02 | FR-1 | Wrong password | "Wrong email or password." | Pass |
| TC-03 | FR-2 | Search "12-34" (part of a plate) | Finds vehicle 12-34567 | Pass |
| TC-04 | FR-3 | A valid new vehicle | "Vehicle added successfully." | Pass |
| TC-05 | FR-3 | Negative mileage (-5) | "Mileage cannot be negative." | Pass |
| TC-06 | FR-3 | A plate number that already exists | Rejected: "already exists" | Pass |
| TC-07 | FR-3 | Oil change at 85,000 km | Next due at 90,000 km and 3 months later | Pass |
| TC-08 | FR-4 | Mileage 85,000 → 86,500 | Saved | Pass |
| TC-09 | FR-4 | Mileage 85,000 → 84,500 | Rejected: cannot be less than the current mileage | Pass |
| TC-10 | FR-4 | Edit an oil change to 41,000 km | Next due becomes 46,000 km and 3 months later | Pass |
| TC-11 | FR-5 | Admin adds, edits and deletes a service type | Saved each time | Pass |
| TC-12 | FR-5 | Delete a service type that is in use | Rejected: "Cannot delete" | Pass |
| TC-13 | FR-5 / NFR-3 | A normal user opens the admin page | Sent back to My Vehicles | Pass |
| TC-14 | FR-2 | 89,600 km, service due at 90,000 km | Status is Due soon | Pass |
| TC-15 | FR-1 / NFR-3 | The admin opens My Vehicles | Sent to the admin dashboard | Pass |
| TC-16 | NFR-5 | Late brakes and an oil change due later | Next service shows the late brakes first | Pass |
| TC-17 | FR-5 | Admin opens the dashboard (demo data) | Lists the late brakes first, then the oil change due soon | Pass |
| TC-18 | FR-2 | History search from 2 months ago to today | Shows only the oil change from last month | Pass |

The tests are in `AutoCare.Tests/ControllerTests.cs` (15 tests) and `AutoCare.Tests/HelperTests.cs` (3 tests).

## Team

| Member | Role |
|---|---|
| Abed (lead) | Tests and submission |
| Kholoud | Views and Bootstrap |
| Momen | Project setup, GitHub and README |
| Muawiya | Controllers and business logic |
| Saleh | Database (models and DbContext) |
