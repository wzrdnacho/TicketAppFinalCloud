namespace TicketApp.Server.Dtos
{
    public class LoginResponseDto
    {
        public int UserID { get; set; }
        public string Username { get; set; } = "";
        public string Role { get; set; } = "";
        public string Token { get; set; } = "";
    }
}