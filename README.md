# Lead Management System (ASP.NET Core 8 MVC + SQL Server)

## Run it
1. Install the .NET 8 SDK and have SQL Server (or LocalDB / SQL Express) available.
2. Edit `ConnectionStrings:DefaultConnection` in `appsettings.json`.
3. Create the database, either way:
   - **Automatic:** leave `Database:AutoCreate = true`. Tables are created on first start.
   - **Manual:** run `Database/schema.sql` in SSMS, then set `Database:AutoCreate = false`.
4. `dotnet run` and open the URL it prints.
5. Log in as admin: **admin@lms.com / Admin@123** (change it under *Password*, or edit `SeedAdmin` before the first run).

## Features
| Area | What it does |
|---|---|
| Admin | Registers counsellors, edits them, activates/deactivates, resets passwords, sees lead and student counts per counsellor |
| Login | Cookie login for Admin and Counsellor. Deactivated users are signed out on their next request |
| Leads | Add/edit, search, filter by status, state and counsellor. Counsellors only see their own leads |
| Bulk import | Upload `.xlsx` with Lead Name, Mobile, Lead Status (Hot/Warm/Cold). Validates rows, skips duplicate mobiles, lists row errors. Template download included |
| Assign | Admin assigns one or many leads (tick boxes on the list, or on the lead page) |
| Followups | Add followup on a lead (date/time, notes, optionally change status). Followup list page with Today / Overdue / Upcoming / Done tabs. Complete a followup with outcome and optionally schedule the next one |
| Payment → Student | Receive payments on a lead (cash/UPI/card/etc.). Once a payment exists, convert the lead to a student with course and total fee |
| Reports | Lead status wise, Lead converted to student, Payment, Followup, Sale. Each has date and counsellor filters, a Chart.js graph and Excel export |

| LeadBot (chatbot) | Floating chat bubble (bottom-right of every page, also opened from the AI Assistant menu item). Remembers the conversation while you move between pages, shows follow-up suggestion buttons and answers from live data: leads registered today, total leads, today's payments received, pending followups. Rule-based, needs no API key. Counsellors only get their own numbers. Try: "leads today", "total leads", "payment today", "pending followups" |

## Rules worth knowing
- Mobile numbers are unique across all leads (10 digits; `+91` and a leading `0` are stripped).
- Blank status in the Excel file becomes Cold.
- A lead can only be converted once, needs at least one payment and an assigned counsellor.
- Hot/Warm/Cold in the status report count **open** leads; converted leads are shown in their own column.
- Payments can still be received after conversion (instalments).
- Dates use the server's local time.

## Project layout
`Controllers/` MVC controllers · `Models/Entities.cs` tables · `Data/AppDbContext.cs` EF Core mapping ·
`Services/ReportService.cs` all report queries · `Services/ExcelHelper.cs` Excel export/template ·
`Views/` Razor pages · `Database/schema.sql` SQL Server schema.
