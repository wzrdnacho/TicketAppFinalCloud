using TicketApp.Server.Models;
using TicketApp.Server.Security;

namespace TicketApp.Server.Data
{
    public static class DbSeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (!db.Users.Any())
            {
                db.Users.AddRange(
                    new User
                    {
                        Username = "admin",
                        Password = PasswordHasher.Hash("admin123"),
                        Role = "Admin"
                    },
                    new User
                    {
                        Username = "inventory",
                        Password = PasswordHasher.Hash("inventory123"),
                        Role = "Inventory"
                    },
                    new User
                    {
                        Username = "workshop",
                        Password = PasswordHasher.Hash("workshop123"),
                        Role = "Workshop"
                    },
                    new User
                    {
                        Username = "supervisor",
                        Password = PasswordHasher.Hash("supervisor123"),
                        Role = "Supervisor"
                    }
                );
            }

            if (!db.Customers.Any())
            {
                db.Customers.AddRange(
                    new Customer { CustomerName = "Customer A" },
                    new Customer { CustomerName = "Customer B" }
                );
            }

            if (!db.Branches.Any())
            {
                db.Branches.AddRange(
                    new Branch { BranchName = "Main Branch" },
                    new Branch { BranchName = "Second Branch" }
                );
            }

            db.SaveChanges();

            if (!db.CustomerBranches.Any())
            {
                var customerA = db.Customers.First(x => x.CustomerName == "Customer A");
                var customerB = db.Customers.First(x => x.CustomerName == "Customer B");
                var mainBranch = db.Branches.First(x => x.BranchName == "Main Branch");
                var secondBranch = db.Branches.First(x => x.BranchName == "Second Branch");

                db.CustomerBranches.AddRange(
                    new CustomerBranch
                    {
                        CustomerID = customerA.CustomerID,
                        BranchID = mainBranch.BranchID
                    },
                    new CustomerBranch
                    {
                        CustomerID = customerB.CustomerID,
                        BranchID = secondBranch.BranchID
                    }
                );
            }

            if (!db.InventoryItems.Any())
            {
                db.InventoryItems.AddRange(
                    new InventoryItem
                    {
                        ItemName = "Water Pump",
                        Unit = "pcs",
                        MinLevel = 2,
                        IsActive = true
                    },
                    new InventoryItem
                    {
                        ItemName = "Solenoid Valve",
                        Unit = "pcs",
                        MinLevel = 3,
                        IsActive = true
                    },
                    new InventoryItem
                    {
                        ItemName = "Copper Tube",
                        Unit = "m",
                        MinLevel = 5,
                        IsActive = true
                    }
                );
            }

            db.SaveChanges();

            var itemsWithoutStock = db.InventoryItems
                .Where(i => !db.InventoryStock.Any(s => s.ItemID == i.ItemID))
                .ToList();

            if (itemsWithoutStock.Any())
            {
                foreach (var item in itemsWithoutStock)
                {
                    db.InventoryStock.Add(new InventoryStock
                    {
                        ItemID = item.ItemID,
                        Qty = 10
                    });
                }
            }

            db.SaveChanges();
        }
    }
}