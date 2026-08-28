using Microsoft.Data.Sqlite;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace TicketApp.Data
{
    public static class Database
    {
        private static readonly string legacyDbPath = Path.Combine(AppContext.BaseDirectory, "ticketapp.db");
        private static readonly string sharedDbDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TicketApp");
        private static readonly string dbPath = Path.Combine(sharedDbDir, "ticketapp.db");
        private static readonly object _initLock = new();
        private static bool _initialized;


        private static void EnsureSharedDbPath()
        {
            if (!Directory.Exists(sharedDbDir))
                Directory.CreateDirectory(sharedDbDir);

            if (!File.Exists(dbPath) && File.Exists(legacyDbPath))
                File.Copy(legacyDbPath, dbPath, overwrite: false);
        }

        public static void Initialize()
        {
            EnsureSharedDbPath();
            lock (_initLock)
            {
                if (_initialized) return;

                using var con = new SqliteConnection($"Data Source={dbPath};Cache=Shared");
                con.Open();

                using (var pragma = con.CreateCommand())
                {
                    pragma.CommandText = @"
PRAGMA journal_mode=WAL;
PRAGMA synchronous=NORMAL;
PRAGMA busy_timeout=6000;
PRAGMA foreign_keys=ON;";
                    pragma.ExecuteNonQuery();
                }

                CreateTables(con);
                EnsureInventoryStockRows(con);

                _initialized = true;
            }
        }

        public static SqliteConnection GetConnection()
        {
            if (!_initialized)
                Initialize();

            var connection = new SqliteConnection($"Data Source={dbPath};Cache=Shared");
            connection.Open();

            using (var pragma = connection.CreateCommand())
            {
                pragma.CommandText = @"
PRAGMA busy_timeout=6000;
PRAGMA foreign_keys=ON;";
                pragma.ExecuteNonQuery();
            }

            return connection;
        }

        public static void CreateTables(SqliteConnection con)
        {
            using var cmd = con.CreateCommand();

            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Users (
    UserID INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL UNIQUE,
    Password TEXT NOT NULL,
    Role TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Customers (
    CustomerID INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerName TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS Branches (
    BranchID INTEGER PRIMARY KEY AUTOINCREMENT,
    BranchName TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS CustomerBranch (
    CustomerBranchID INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerID INTEGER NOT NULL,
    BranchID INTEGER NOT NULL,
    FOREIGN KEY (CustomerID) REFERENCES Customers(CustomerID) ON DELETE CASCADE,
    FOREIGN KEY (BranchID) REFERENCES Branches(BranchID) ON DELETE CASCADE,
    UNIQUE (CustomerID, BranchID)
);

CREATE TABLE IF NOT EXISTS Tickets (
    TicketNumber INTEGER PRIMARY KEY AUTOINCREMENT,
    CallDate TEXT NOT NULL,
    CustomerID INTEGER NOT NULL,
    BranchID INTEGER NOT NULL,
    Status TEXT,
    Issuer TEXT,
    Equipment TEXT,
    SpareParts TEXT,
    Issue TEXT,
    FixDescription TEXT,
    Remarks TEXT,
    StartTime TEXT,
    EndTime TEXT,
    IsFirstTimeFix INTEGER,
    FirstTimeFixReason TEXT,
    SendToWorkshop INTEGER NOT NULL DEFAULT 0,
    SendToMaintenance INTEGER NOT NULL DEFAULT 0,
    NeedsReview INTEGER NOT NULL DEFAULT 0,

    TechApprovalStatus TEXT,
    TechApprovalBy INTEGER,
    TechApprovalAt TEXT,
    TechApprovalNote TEXT,

    FinApprovalStatus TEXT,
    FinApprovalBy INTEGER,
    FinApprovalAt TEXT,
    FinApprovalNote TEXT,

    ApprovalState TEXT,

    FOREIGN KEY (CustomerID) REFERENCES Customers(CustomerID),
    FOREIGN KEY (BranchID) REFERENCES Branches(BranchID)
);

CREATE TABLE IF NOT EXISTS JobOrders (
    JobOrderID INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    CustomerID INTEGER,
    BranchID INTEGER NOT NULL,
    Notes TEXT,
    FOREIGN KEY (CustomerID) REFERENCES Customers(CustomerID),
    FOREIGN KEY (BranchID) REFERENCES Branches(BranchID)
);

CREATE TABLE IF NOT EXISTS JobOrderTickets (
    JobOrderTicketID INTEGER PRIMARY KEY AUTOINCREMENT,
    JobOrderID INTEGER NOT NULL,
    TicketNumber INTEGER NOT NULL,
    UNIQUE (JobOrderID, TicketNumber),
    FOREIGN KEY (JobOrderID) REFERENCES JobOrders(JobOrderID) ON DELETE CASCADE,
    FOREIGN KEY (TicketNumber) REFERENCES Tickets(TicketNumber) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS Technicians (
    TechnicianID INTEGER PRIMARY KEY AUTOINCREMENT,
    TechnicianName TEXT NOT NULL UNIQUE,
    IsActive INTEGER NOT NULL
);

CREATE TABLE IF NOT EXISTS TicketTechnicians (
    TicketTechnicianID INTEGER PRIMARY KEY AUTOINCREMENT,
    TicketNumber INTEGER NOT NULL,
    TechnicianID INTEGER NOT NULL,
    TechOrder INTEGER NOT NULL,
    Role TEXT NOT NULL DEFAULT 'Fixing',
    FOREIGN KEY (TicketNumber) REFERENCES Tickets(TicketNumber) ON DELETE CASCADE,
    FOREIGN KEY (TechnicianID) REFERENCES Technicians(TechnicianID),
    UNIQUE (TicketNumber, TechOrder)
);

CREATE TABLE IF NOT EXISTS TicketImages (
    ImageID INTEGER PRIMARY KEY AUTOINCREMENT,
    TicketNumber INTEGER NOT NULL,
    ImagePath TEXT NOT NULL,
    CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (TicketNumber) REFERENCES Tickets(TicketNumber) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS TicketPartRequests (
    RequestID INTEGER PRIMARY KEY AUTOINCREMENT,
    TicketNumber INTEGER NOT NULL UNIQUE,
    RequestedText TEXT NOT NULL,
    RequestedItemID INTEGER,
    RequestedQty REAL NOT NULL DEFAULT 1,
    RequestComment TEXT,
    Status TEXT NOT NULL,
    InventoryNote TEXT,
    UpdatedAt TEXT NOT NULL,
    UpdatedByUserID INTEGER,
    FOREIGN KEY (TicketNumber) REFERENCES Tickets(TicketNumber) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS TicketSpareParts (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TicketNumber INTEGER NOT NULL,
    PartId INTEGER,
    PartName TEXT NOT NULL,
    Quantity REAL NOT NULL DEFAULT 1,
    FOREIGN KEY (TicketNumber) REFERENCES Tickets(TicketNumber) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS InventoryItems (
    ItemID INTEGER PRIMARY KEY AUTOINCREMENT,
    ItemName TEXT NOT NULL,
    Unit TEXT,
    MinLevel REAL NOT NULL DEFAULT 0,
    IsActive INTEGER NOT NULL DEFAULT 1,
    UNIQUE (ItemName)
);

CREATE TABLE IF NOT EXISTS InventoryStock (
    ItemID INTEGER PRIMARY KEY,
    Qty REAL NOT NULL DEFAULT 0,
    FOREIGN KEY (ItemID) REFERENCES InventoryItems(ItemID) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS InventoryMovements (
    MovementID INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    Type TEXT NOT NULL,
    ItemID INTEGER NOT NULL,
    Qty REAL NOT NULL,
    RefTicketNumber INTEGER,
    Note TEXT,
    FOREIGN KEY (ItemID) REFERENCES InventoryItems(ItemID) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS Notifications (
    NotificationID INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    FromRole TEXT NOT NULL,
    ToRole TEXT NOT NULL,
    TicketNumber INTEGER,
    Message TEXT NOT NULL,
    IsRead INTEGER NOT NULL DEFAULT 0,
    IssueTo TEXT
);

CREATE TABLE IF NOT EXISTS AdminNotifications (
    NotificationID INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    Type TEXT NOT NULL,
    TicketNumber INTEGER,
    Message TEXT NOT NULL,
    FromRole TEXT NOT NULL DEFAULT '',
    IsRead INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS InventoryNotifications (
    NotificationID INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    Type TEXT NOT NULL,
    ItemID INTEGER,
    Message TEXT NOT NULL,
    IsRead INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (ItemID) REFERENCES InventoryItems(ItemID) ON DELETE SET NULL
);
";
            cmd.ExecuteNonQuery();

            EnsureTicketsApprovalColumns(con);
            EnsureTicketPartRequestsColumns(con);
            EnsureTicketSparePartsColumns(con);
            EnsureNotificationsColumns(con);
            EnsureInventoryStockRows(con);

            EnsureUser(con, "admin", "123", "Admin");
            EnsureUser(con, "inventory", "123", "Inventory");
            EnsureUser(con, "workshop", "123", "Workshop");
            EnsureUser(con, "supervisor", "123", "Supervisor");
        }

        private static void EnsureInventoryStockRows(SqliteConnection con)
        {
            using var backfill = con.CreateCommand();
            backfill.CommandText = @"
INSERT INTO InventoryStock (ItemID, Qty)
SELECT i.ItemID, 0
FROM InventoryItems i
LEFT JOIN InventoryStock s ON s.ItemID = i.ItemID
WHERE s.ItemID IS NULL;";
            backfill.ExecuteNonQuery();
        }

        private static void EnsureNotificationsColumns(SqliteConnection con)
        {
            using (var create = con.CreateCommand())
            {
                create.CommandText = @"
CREATE TABLE IF NOT EXISTS Notifications (
    NotificationID INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    FromRole TEXT NOT NULL,
    ToRole TEXT NOT NULL,
    TicketNumber INTEGER,
    Message TEXT NOT NULL,
    IsRead INTEGER NOT NULL DEFAULT 0,
    IssueTo TEXT
);";
                create.ExecuteNonQuery();
            }

            HashSet<string> cols = new(StringComparer.OrdinalIgnoreCase);
            using (var p = con.CreateCommand())
            {
                p.CommandText = "PRAGMA table_info(Notifications);";
                using var r = p.ExecuteReader();
                while (r.Read())
                    cols.Add(Convert.ToString(r["name"]) ?? "");
            }

            void AddCol(string name, string sqlTypeAndDefault)
            {
                if (cols.Contains(name)) return;
                using var a = con.CreateCommand();
                a.CommandText = $"ALTER TABLE Notifications ADD COLUMN {name} {sqlTypeAndDefault};";
                a.ExecuteNonQuery();
            }

            AddCol("IssueTo", "TEXT");
        }

        private static void EnsureTicketSparePartsColumns(SqliteConnection con)
        {
            using (var create = con.CreateCommand())
            {
                create.CommandText = @"
CREATE TABLE IF NOT EXISTS TicketSpareParts (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TicketNumber INTEGER NOT NULL,
    PartId INTEGER,
    PartName TEXT NOT NULL DEFAULT '',
    Quantity REAL NOT NULL DEFAULT 1,
    FOREIGN KEY (TicketNumber) REFERENCES Tickets(TicketNumber) ON DELETE CASCADE
);";
                create.ExecuteNonQuery();
            }

            HashSet<string> cols = new(StringComparer.OrdinalIgnoreCase);
            using (var p = con.CreateCommand())
            {
                p.CommandText = "PRAGMA table_info(TicketSpareParts);";
                using var r = p.ExecuteReader();
                while (r.Read())
                    cols.Add(Convert.ToString(r["name"]) ?? "");
            }

            void AddCol(string name, string sqlTypeAndDefault)
            {
                if (cols.Contains(name)) return;
                using var a = con.CreateCommand();
                a.CommandText = $"ALTER TABLE TicketSpareParts ADD COLUMN {name} {sqlTypeAndDefault};";
                a.ExecuteNonQuery();
            }

            AddCol("PartId", "INTEGER");
            AddCol("PartName", "TEXT NOT NULL DEFAULT ''");
            AddCol("Quantity", "REAL NOT NULL DEFAULT 1");
        }

        private static void EnsureTicketPartRequestsColumns(SqliteConnection con)
        {
            HashSet<string> cols = new(StringComparer.OrdinalIgnoreCase);
            using (var p = con.CreateCommand())
            {
                p.CommandText = "PRAGMA table_info(TicketPartRequests);";
                using var r = p.ExecuteReader();
                while (r.Read())
                    cols.Add(Convert.ToString(r["name"]) ?? "");
            }

            void AddCol(string name, string sqlTypeAndDefault)
            {
                if (cols.Contains(name)) return;
                using var a = con.CreateCommand();
                a.CommandText = $"ALTER TABLE TicketPartRequests ADD COLUMN {name} {sqlTypeAndDefault};";
                a.ExecuteNonQuery();
            }

            AddCol("RequestedItemID", "INTEGER");
            AddCol("RequestedQty", "REAL NOT NULL DEFAULT 1");
            AddCol("RequestComment", "TEXT");
        }

        

        private static void EnsureTicketsApprovalColumns(SqliteConnection con)
        {
            HashSet<string> cols = new(StringComparer.OrdinalIgnoreCase);
            using (var p = con.CreateCommand())
            {
                p.CommandText = "PRAGMA table_info(Tickets);";
                using var r = p.ExecuteReader();
                while (r.Read())
                    cols.Add(r["name"]?.ToString() ?? "");
            }

            void Add(string col, string ddl)
            {
                if (cols.Contains(col)) return;
                using var a = con.CreateCommand();
                a.CommandText = ddl;
                a.ExecuteNonQuery();
            }

            Add("SendToMaintenance", "ALTER TABLE Tickets ADD COLUMN SendToMaintenance INTEGER NOT NULL DEFAULT 0;");
            Add("NeedsReview", "ALTER TABLE Tickets ADD COLUMN NeedsReview INTEGER NOT NULL DEFAULT 0;");

            Add("TechApprovalStatus", "ALTER TABLE Tickets ADD COLUMN TechApprovalStatus TEXT;");
            Add("TechApprovalBy", "ALTER TABLE Tickets ADD COLUMN TechApprovalBy INTEGER;");
            Add("TechApprovalAt", "ALTER TABLE Tickets ADD COLUMN TechApprovalAt TEXT;");
            Add("TechApprovalNote", "ALTER TABLE Tickets ADD COLUMN TechApprovalNote TEXT;");

            Add("FinApprovalStatus", "ALTER TABLE Tickets ADD COLUMN FinApprovalStatus TEXT;");
            Add("FinApprovalBy", "ALTER TABLE Tickets ADD COLUMN FinApprovalBy INTEGER;");
            Add("FinApprovalAt", "ALTER TABLE Tickets ADD COLUMN FinApprovalAt TEXT;");
            Add("FinApprovalNote", "ALTER TABLE Tickets ADD COLUMN FinApprovalNote TEXT;");

            Add("ApprovalState", "ALTER TABLE Tickets ADD COLUMN ApprovalState TEXT;");
        }

        private static void EnsureUser(SqliteConnection con, string username, string password, string role)
        {
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM Users WHERE Username=@u;";
            cmd.Parameters.AddWithValue("@u", username);
            long exists = (long)(cmd.ExecuteScalar() ?? 0);
            if (exists > 0) return;

            using var ins = con.CreateCommand();
            ins.CommandText = "INSERT INTO Users (Username, Password, Role) VALUES (@u, @p, @r);";
            ins.Parameters.AddWithValue("@u", username);
            ins.Parameters.AddWithValue("@p", HashPassword(password));
            ins.Parameters.AddWithValue("@r", role);
            ins.ExecuteNonQuery();
        }

        private static string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}
