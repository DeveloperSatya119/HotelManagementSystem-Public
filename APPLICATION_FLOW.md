# Hotel Management System - Application Flow

## 1. Purpose

The Hotel Management System is an internal application used by hotel staff to manage daily hotel operations from one place.

The application helps the hotel manage:

- Rooms
- Customers
- Bookings
- Check-in and check-out
- Billing and payments
- Daily operations
- Inventory
- Reports
- Users and permissions
- Backup and audit tracking

The system is designed for local hotel use and supports receptionist and admin workflows.

---

## 2. User Login Flow

Every user must log in before using the application.

The system identifies the logged-in user and shows menus based on that user's permissions.

Admin users can access all menus.

Reception users can access only the menus allowed by the admin.

Typical flow:

1. User opens the application.
2. User enters username and password.
3. System verifies the user.
4. User is redirected to the dashboard.
5. Sidebar menus are shown based on user permission.

---

## 3. Dashboard Flow

The dashboard gives a quick operational summary of the hotel.

It helps staff quickly understand:

- Total rooms
- Available rooms
- Occupied rooms
- Revenue summary
- Pending check-outs
- Recent operational status

The dashboard is mainly used as the starting point after login.

---

## 4. Room Management Flow

Room Management is used to maintain hotel room details.

Each room has:

- Room number
- Room type
- Floor
- Rate
- Current status

Room status may be:

- Available
- Occupied
- Cleaning
- Maintenance

Business flow:

1. Admin or allowed user adds rooms.
2. User assigns room type and rate.
3. Room status is updated during booking, check-in, check-out, cleaning, or maintenance.
4. Available rooms are used during booking.
5. Occupied rooms are released after check-out.

Room status is important because booking and check-in depend on room availability.

---

## 5. Customer Management Flow

Customer Management stores guest information.

Customer details may include:

- Full name
- Phone number
- Address
- Age
- ID proof type
- ID proof number
- Customer photo
- ID document scan or upload
- Discount details

Business flow:

1. Staff can add a customer directly from the Customer screen.
2. Staff can also add customers while creating a booking.
3. A customer can have booking history.
4. Customer information can be edited later if required.
5. Customer details are used for booking, check-in, billing, and future reference.

The Customer screen is mainly used for viewing, editing, and managing guest records.

---

## 6. Booking Flow

Booking is used to reserve a room for one or more guests.

A booking includes:

- Room
- Check-in date
- Check-out date
- Main customer
- Additional guests
- Advance payment
- Booking status

Business flow:

1. Receptionist opens Booking.
2. Receptionist selects room and stay dates.
3. System checks room availability.
4. Receptionist selects an existing customer or adds a new customer.
5. Receptionist can add multiple guests for the same booking.
6. Advance payment can be recorded if collected.
7. Booking is saved.
8. Room remains reserved or ready for check-in depending on status.

Example:

One room booking can contain three guests.

The booking is the main operational record before check-in.

---

## 7. Check-In Flow

Check-in starts the guest stay.

Business flow:

1. Receptionist verifies booking details.
2. Customer identity is checked.
3. Room is assigned or confirmed.
4. Check-in is recorded.
5. Room status changes to Occupied.
6. Guest stay officially begins.

Check-in confirms that the guest has arrived and the room is now in use.

---

## 8. Check-Out Flow

Check-out completes the guest stay.

Business flow:

1. Receptionist opens pending check-outs.
2. Guest booking and stay details are reviewed.
3. Charges are calculated.
4. Invoice is generated.
5. Payment is collected.
6. Check-out is completed.
7. Room status changes from Occupied to Cleaning or Available.

Check-out is directly connected to billing and room availability.

---

## 9. Billing and Payment Flow

Billing is used to generate invoices and record payments.

Invoice may include:

- Room charges
- Taxes
- Discounts
- Advance payments
- Final payable amount

Business flow:

1. Invoice is generated during or after check-out.
2. System calculates total amount.
3. Advance amount is adjusted.
4. Final payment is recorded.
5. Once payment is recorded, the payment record button is disabled to avoid duplicate payment entry.
6. Receipt or invoice can be viewed or printed.

Billing helps the hotel track revenue and pending payments.

---

## 10. Reports Flow

Reports help management review hotel performance.

Available report areas include:

- Daily revenue report
- Occupancy report
- Payment report
- Booking report

Business flow:

1. User opens report screen.
2. User selects report type or date range.
3. System displays matching operational data.
4. Report can be reviewed or exported/printed where available.

Reports are mainly used by admin or management users.

---

## 11. SOD and COD Flow

SOD means Start of Day.

COD means Close of Day.

This flow is used to manage daily hotel operations.

Business flow:

1. At the beginning of the day, user performs SOD.
2. System marks the business day as started.
3. Daily transactions such as bookings, check-ins, payments, and reports are tracked for that day.
4. At the end of the day, user performs COD.
5. System marks the business day as closed.
6. If COD is not done manually, the system can auto-close it at 11:59 PM.

SOD/COD helps keep daily operations organized.

---

## 12. Inventory Flow

Inventory is used to manage hotel supplies and stock.

Examples:

- Towels
- Room soap
- Water bottles
- Laundry bags
- Electrical items
- Maintenance items

Inventory contains these main areas:

- Overview
- Items
- Stock
- Stock In
- Stock Out
- Suppliers
- Purchase Orders
- Low Stock Alerts
- Reports

---

## 13. Inventory Items Flow

Items are the inventory master records.

Each item contains:

- SKU
- Item name
- Category
- Unit
- Opening stock
- Reorder level
- Unit cost
- Active status

Business flow:

1. User creates inventory item.
2. User defines opening stock.
3. User defines reorder level.
4. Item becomes available for stock in and stock out transactions.
5. Item can be edited later.
6. Item cannot be deleted if stock transactions already exist.

Items are the base of the inventory system.

---

## 14. Stock Calculation Flow

The system does not manually store current stock as a fixed number.

Current stock is calculated from stock movement.

Formula:

```text
Available Stock = Opening Stock + Stock In - Stock Out
```

Example:

```text
Opening Stock = 60
Stock In = 100
Stock Out = 142

Available Stock = 18
```

This makes stock traceable and easier to audit.

---

## 15. Stock In Flow

Stock In is used when inventory enters the hotel.

Examples:

- Supplier delivers towels.
- Guest supplies are received.
- Maintenance items are purchased.

Business flow:

1. User opens Stock In.
2. User selects item.
3. User selects supplier if applicable.
4. User enters quantity.
5. User enters reference number.
6. User saves the transaction.
7. Available stock increases.

Stock In represents received inventory.

---

## 16. Stock Out Flow

Stock Out is used when inventory is issued or consumed.

Examples:

- Housekeeping takes towels.
- Reception issues guest soap.
- Maintenance uses electrical items.

Business flow:

1. User opens Stock Out.
2. User selects item.
3. User enters department.
4. User enters quantity.
5. User enters issue reference.
6. User saves the transaction.
7. Available stock decreases.

Stock Out represents item usage or issue.

---

## 17. Stock Check Flow

Stock Check is used to compare system stock with physical stock.

Business flow:

1. User opens Stock screen.
2. User clicks Stock Check.
3. System shows current calculated stock.
4. User enters physical stock count.
5. User adds remarks if needed.
6. User completes stock check.

This helps identify mismatch between system stock and actual stock.

---

## 18. Supplier Flow

Suppliers are vendors who provide inventory items.

Supplier details include:

- Supplier name
- Category
- Contact number
- Payment terms
- Preferred supplier status
- Active status

Business flow:

1. User adds supplier.
2. Supplier is used during Stock In or Purchase Order creation.
3. Supplier can be edited.
4. Supplier cannot be deleted if transactions or purchase orders already exist.
5. Supplier can be marked inactive if no longer used.

---

## 19. Purchase Order Flow

Purchase Order is used to request or track items to be purchased.

Important rule:

A purchase order does not increase stock.

Stock increases only after Stock In is recorded.

Business flow:

1. User creates purchase order.
2. User selects supplier.
3. User enters item count, amount, expected date, and status.
4. Purchase order is tracked until delivery.
5. When items are received, user records Stock In.
6. Stock increases after Stock In, not after PO creation.

Purchase Orders help plan purchases but do not affect stock directly.

---

## 20. Low Stock Flow

Low Stock screen shows items that need reorder.

Logic:

```text
Available Stock <= Reorder Level
```

Business flow:

1. System calculates available stock.
2. System compares available stock with reorder level.
3. If stock is low, item appears in Low Stock Alerts.
4. User can create purchase order from this screen.
5. After supplier delivers, user records Stock In.
6. Item moves out of low stock once available stock is above reorder level.

---

## 21. Inventory Reports Flow

Inventory Reports help track stock and usage.

Report areas include:

- Stock ledger
- Consumption report
- Purchase report
- Stock valuation report

Business flow:

1. User opens Inventory Reports.
2. User reviews report summary.
3. User exports stock data if required.
4. Exported report can be used for management review.

---

## 22. User Management Flow

User Management is used by admin to manage application users.

User details include:

- Full name
- Username
- Password
- Role
- Active status

Business flow:

1. Admin creates user.
2. Admin assigns role.
3. Admin can edit user details.
4. Admin can activate or deactivate user.
5. User logs in using assigned credentials.

Currently used roles:

- Admin
- Receptionist

---

## 23. Menu Permission Flow

Menu Settings allow admin to control access person-wise.

This means two reception users can have different menu access.

Business flow:

1. Admin opens Menu Settings.
2. Admin selects user from dropdown.
3. Admin enables or disables menus for that user.
4. User sees only allowed menus after login.

Admin always has access to all menus.

---

## 24. Edit and Delete Permission Flow

Admin can control whether reception users can edit, update, or delete certain records.

Business flow:

1. Admin opens Menu Settings.
2. Admin selects user.
3. Admin enables or disables action permissions.
4. Buttons are shown or hidden based on permission.

This prevents unauthorized changes by reception staff.

---

## 25. Audit Logs Flow

Audit Logs help track important system activity.

Business flow:

1. User performs add, edit, or delete activity.
2. System records the activity.
3. Admin can view audit logs.
4. Logs help understand who changed what and when.

Audit Logs are mainly for admin review.

---

## 26. Exception Logs Flow

Exception Logs help review application errors.

Business flow:

1. Application writes error details to text log files.
2. Admin opens Exception Logs.
3. System reads log files and displays errors.
4. Admin can open a log row to view details.
5. Admin can delete a log row from the text file if needed.

Exception Logs help identify application issues.

---

## 27. Database Backup and Restore Flow

Database screen is used to manage backup and restore.

Business flow:

1. Admin creates database backup.
2. Backup file is saved in the application backup folder.
3. Admin can restore database from a backup file.
4. Admin can delete old backup files.

Backup protects hotel data from accidental loss.

---

## 28. Complete Hotel Operation Flow

A normal hotel day may work like this:

1. Admin or receptionist logs in.
2. SOD is performed.
3. Dashboard is reviewed.
4. New bookings are created.
5. Customers are added or selected.
6. Guests check in.
7. Room status changes to occupied.
8. Inventory is issued if required.
9. Guests check out.
10. Invoice is generated.
11. Payment is recorded.
12. Room is released for cleaning or availability.
13. Reports are reviewed.
14. Low stock is checked.
15. Purchase orders are created if needed.
16. COD is performed.
17. Backup can be created by admin.

---

## 29. Key Business Rules

- Admin can access everything.
- Reception users see menus based on admin permission.
- Room must be available before booking or check-in.
- Check-in makes room occupied.
- Check-out releases the room.
- Payment should not be recorded multiple times for the same invoice.
- Purchase order does not increase stock.
- Stock In increases stock.
- Stock Out decreases stock.
- Low stock is based on reorder level.
- Inventory item or supplier with existing activity should not be deleted directly.
- Exception logs are read from text files.
- Database backup should be taken regularly.

---

## 30. Summary

The application supports the complete internal hotel workflow.

It starts from login and daily operations, then moves through room booking, guest stay, billing, inventory usage, reporting, and administration.

The main goal is to keep hotel operations organized, reduce manual errors, and maintain clear records for rooms, guests, payments, inventory, and system activity.
