namespace Assessment.Domain.Entities
{
    public class Employee
    {
        public int Id { get; set; }
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public int? ManagerId { get; set; }
        public bool IsAdmin { get; set; }
    }
}
