using LicenseManagementSystem.Api.Data;
using LicenseManagementSystem.Api.DTOs;
using LicenseManagementSystem.Api.Entities;
using LicenseManagementSystem.Api.Validation;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagementSystem.Api.Services;

public class CustomerService : ICustomerService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuthService _auth;

    public CustomerService(ApplicationDbContext db, IAuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    public async Task<(CustomerDto? Customer, string? Error)> CreateAsync(CustomerCreateRequest req)
    {
        var nameErr = InputValidation.ValidateName(req.Name);
        if (nameErr != null) return (null, nameErr);
        var emailErr = InputValidation.ValidateEmail(req.Email);
        if (emailErr != null) return (null, emailErr);
        var phoneErr = InputValidation.ValidatePhone(req.Phone);
        if (phoneErr != null) return (null, phoneErr);
        if (await _db.Users.AnyAsync(u => u.Email == req.Email.Trim()))
            return (null, "Email already registered");
        var user = new User
        {
            Email = req.Email.Trim(),
            PasswordHash = _auth.HashPassword("ChangeMe123!"),
            Role = "customer"
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        var customer = new Customer { UserId = user.Id, Name = req.Name.Trim(), Phone = string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone.Trim() };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return (ToDto(customer, user.Email), null);
    }

    public async Task<CustomerListResponse> ListAsync(int page, int limit, string? search)
    {
        var q = _db.Customers
            .Include(c => c.User)
            .Where(c => c.DeletedAt == null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(c => c.Name.ToLower().Contains(s) || c.User.Email.ToLower().Contains(s));
        }
        var total = await q.CountAsync();
        var list = await q
            .OrderBy(c => c.Name)
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(c => new CustomerDto(c.Id, c.Name, c.User.Email, c.Phone, c.CreatedAt, c.UpdatedAt))
            .ToListAsync();
        return new CustomerListResponse(true, list, new PaginationInfo(page, limit, total));
    }

    public async Task<CustomerDto?> GetByIdAsync(int id)
    {
        var c = await _db.Customers.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);
        return c == null ? null : new CustomerDto(c.Id, c.Name, c.User.Email, c.Phone, c.CreatedAt, c.UpdatedAt);
    }

    public async Task<(CustomerDto? Customer, string? Error)> UpdateAsync(int id, CustomerUpdateRequest req)
    {
        var c = await _db.Customers.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);
        if (c == null) return (null, "Customer not found");
        if (req.Name != null)
        {
            var nameErr = InputValidation.ValidateName(req.Name);
            if (nameErr != null) return (null, nameErr);
            c.Name = req.Name.Trim();
        }
        if (req.Phone != null)
        {
            var phoneErr = InputValidation.ValidatePhone(req.Phone);
            if (phoneErr != null) return (null, phoneErr);
            c.Phone = string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone.Trim();
        }
        await _db.SaveChangesAsync();
        return (ToDto(c, c.User.Email), null);
    }

    public async Task<bool> SoftDeleteAsync(int id)
    {
        var c = await _db.Customers.FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);
        if (c == null) return false;
        c.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    private static CustomerDto ToDto(Customer c, string email) =>
        new(c.Id, c.Name, email, c.Phone, c.CreatedAt, c.UpdatedAt);
}
