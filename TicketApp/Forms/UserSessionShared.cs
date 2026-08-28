namespace TicketApp
{
    public static class UserSession
    {
        public static int UserId { get; set; } = 0;
        public static string? Username { get; set; }
        public static string? Role { get; set; }
        public static string? Token { get; set; }

        public static bool IsSupervisor => string.Equals(Role, "Supervisor", System.StringComparison.OrdinalIgnoreCase);
        public static bool IsAdmin => string.Equals(Role, "Admin", System.StringComparison.OrdinalIgnoreCase);
        public static bool IsInventory => string.Equals(Role, "Inventory", System.StringComparison.OrdinalIgnoreCase);
        public static bool IsWorkshop => string.Equals(Role, "Workshop", System.StringComparison.OrdinalIgnoreCase);
    }
}
