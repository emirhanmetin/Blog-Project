using Microsoft.AspNetCore.Identity;
namespace Blog.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; }= string.Empty;

    private ApplicationUser() { }
    public ApplicationUser(string firstName, string lastName, string email)
    {
        SetFirstName(firstName);
        SetLastName(lastName);
        Email = email;
        UserName = email;
    }
    public void SetFirstName(string firstName) =>
             FirstName = string.IsNullOrWhiteSpace(firstName)
             ? throw new ArgumentException("Firstname cannot be empty or whitespace.", nameof(firstName)) : firstName.Trim();
    public void SetLastName(string lastName) =>
        LastName = string.IsNullOrWhiteSpace(lastName)
    ? throw new ArgumentException("Lastname cannot be empty or whitespace.", nameof(lastName)) : lastName.Trim();
}