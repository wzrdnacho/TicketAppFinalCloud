using Microsoft.EntityFrameworkCore;
using TicketApp.Server.Models;

namespace TicketApp.Server.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Branch> Branches => Set<Branch>();
        public DbSet<CustomerBranch> CustomerBranches => Set<CustomerBranch>();
        public DbSet<Ticket> Tickets => Set<Ticket>();

        public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
        public DbSet<InventoryStock> InventoryStock => Set<InventoryStock>();
        public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
        public DbSet<TicketPartRequest> TicketPartRequests => Set<TicketPartRequest>();
        public DbSet<AdminNotification> AdminNotifications => Set<AdminNotification>();

        public DbSet<Models.Technician> Technicians { get; set; }

        public DbSet<TicketSparePart> TicketSpareParts { get; set; }
        public DbSet<TicketTechnician> TicketTechnicians => Set<TicketTechnician>();

        public DbSet<TicketImage> TicketImages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(x => x.UserID);

                entity.Property(x => x.Username)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(x => x.Password)
                    .IsRequired()
                    .HasMaxLength(256);

                entity.Property(x => x.Role)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.HasIndex(x => x.Username).IsUnique();
            });

            modelBuilder.Entity<Customer>(entity =>
            {
                entity.ToTable("Customers");
                entity.HasKey(x => x.CustomerID);

                entity.Property(x => x.CustomerName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.HasIndex(x => x.CustomerName).IsUnique();
            });

            modelBuilder.Entity<Branch>(entity =>
            {
                entity.ToTable("Branches");
                entity.HasKey(x => x.BranchID);

                entity.Property(x => x.BranchName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.HasIndex(x => x.BranchName).IsUnique();
            });

            modelBuilder.Entity<CustomerBranch>(entity =>
            {
                entity.ToTable("CustomerBranch");
                entity.HasKey(x => x.CustomerBranchID);

                entity.HasIndex(x => new { x.CustomerID, x.BranchID }).IsUnique();

                entity.HasOne(x => x.Customer)
                    .WithMany(x => x.CustomerBranches)
                    .HasForeignKey(x => x.CustomerID)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.Branch)
                    .WithMany(x => x.CustomerBranches)
                    .HasForeignKey(x => x.BranchID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Ticket>(entity =>
            {
                entity.ToTable("Tickets");
                entity.HasKey(x => x.TicketNumber);

                entity.Property(x => x.CallDate).IsRequired();

                entity.Property(x => x.Status).HasMaxLength(100);
                entity.Property(x => x.Issuer).HasMaxLength(200);
                entity.Property(x => x.Equipment).HasMaxLength(300);
                entity.Property(x => x.SpareParts).HasMaxLength(1000);
                entity.Property(x => x.Issue).HasMaxLength(2000);
                entity.Property(x => x.FixDescription).HasMaxLength(2000);
                entity.Property(x => x.Remarks).HasMaxLength(2000);

                entity.Property(x => x.SendToWorkshop)
                    .HasDefaultValue(false);

                entity.HasOne(x => x.Customer)
                    .WithMany(x => x.Tickets)
                    .HasForeignKey(x => x.CustomerID)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Branch)
                    .WithMany(x => x.Tickets)
                    .HasForeignKey(x => x.BranchID)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(x => x.TechApprovalStatus).HasMaxLength(50);
                entity.Property(x => x.TechApprovalNote).HasMaxLength(2000);
                entity.Property(x => x.FinApprovalStatus).HasMaxLength(50);
                entity.Property(x => x.FinApprovalNote).HasMaxLength(2000);
                entity.Property(x => x.ApprovalState).HasMaxLength(50);

                entity.Property(x => x.TechApprovalStatus).HasDefaultValue("Pending");
                entity.Property(x => x.FinApprovalStatus).HasDefaultValue("Pending");
                entity.Property(x => x.ApprovalState).HasDefaultValue("Pending");
            });

            modelBuilder.Entity<InventoryItem>(entity =>
            {
                entity.ToTable("InventoryItems");
                entity.HasKey(x => x.ItemID);

                entity.Property(x => x.ItemName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(x => x.Unit)
                    .HasMaxLength(50);

                entity.Property(x => x.MinLevel)
                    .HasDefaultValue(0);

                entity.Property(x => x.IsActive)
                    .HasDefaultValue(true);

                entity.HasIndex(x => x.ItemName).IsUnique();
            });

            modelBuilder.Entity<InventoryStock>(entity =>
            {
                entity.ToTable("InventoryStock");
                entity.HasKey(x => x.ItemID);

                entity.Property(x => x.Qty)
                    .HasDefaultValue(0);

                entity.HasOne(x => x.Item)
                    .WithOne(x => x.Stock)
                    .HasForeignKey<InventoryStock>(x => x.ItemID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<InventoryMovement>(entity =>
            {
                entity.ToTable("InventoryMovements");
                entity.HasKey(x => x.MovementID);

                entity.Property(x => x.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");

                entity.Property(x => x.Type)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(x => x.Note)
                    .HasMaxLength(1000);

                entity.HasOne(x => x.Item)
                    .WithMany(x => x.Movements)
                    .HasForeignKey(x => x.ItemID)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Ticket>()
                    .WithMany()
                    .HasForeignKey(x => x.RefTicketNumber)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<TicketPartRequest>(entity =>
            {
                entity.ToTable("TicketPartRequests");
                entity.HasKey(x => x.RequestID);

                entity.HasIndex(x => x.TicketNumber).IsUnique();

                entity.Property(x => x.RequestedQty)
                    .HasDefaultValue(0);

                entity.Property(x => x.RequestedText)
                    .IsRequired()
                    .HasMaxLength(1000);

                entity.Property(x => x.Status)
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasDefaultValue("Requested");

                entity.Property(x => x.InventoryNote)
                    .HasMaxLength(1000);

                entity.Property(x => x.UpdatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");

                entity.HasOne<Ticket>()
                    .WithMany()
                    .HasForeignKey(x => x.TicketNumber)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.Item)
                    .WithMany(x => x.TicketPartRequests)
                    .HasForeignKey(x => x.ItemID)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(x => x.UpdatedByUserID)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<AdminNotification>(entity =>
            {
                entity.ToTable("AdminNotifications");
                entity.HasKey(x => x.NotificationID);

                entity.Property(x => x.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");

                entity.Property(x => x.Type)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(x => x.Message)
                    .IsRequired()
                    .HasMaxLength(2000);

                entity.Property(x => x.FromRole)
                    .IsRequired()
                    .HasMaxLength(50)
                    .HasDefaultValue("");

                entity.Property(x => x.IsRead)
                    .HasDefaultValue(false);

                entity.HasOne<Ticket>()
                    .WithMany()
                    .HasForeignKey(x => x.TicketNumber)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<TicketTechnician>(entity =>
            {
                entity.ToTable("TicketTechnicians");
                entity.HasKey(x => new { x.TicketNumber, x.TechnicianID });

                entity.HasOne(x => x.Ticket)
                    .WithMany(x => x.TicketTechnicians)
                    .HasForeignKey(x => x.TicketNumber)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.Technician)
                    .WithMany()
                    .HasForeignKey(x => x.TechnicianID)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}