using System.Collections.Generic;

namespace AssetManagement.Domain.Entities
{
    public class Company : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string RegistrationNumber { get; set; } = string.Empty;
        public string Industry { get; set; } = string.Empty;
        public string Domain { get; set; } = string.Empty; // For tenant identification
        
        // Navigations
        public ICollection<Region> Regions { get; set; } = new List<Region>();
        public ICollection<Asset> Assets { get; set; } = new List<Asset>();
        public ICollection<User> Users { get; set; } = new List<User>();
    }

    public class Region : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
        
        // Navigations
        public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    }

    public class Department : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;
        
        // Navigations
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
        public ICollection<Asset> Assets { get; set; } = new List<Asset>();
    }

    public class Employee : BaseEntity
    {
        public string EmployeeId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;
        
        // Navigations
        public ICollection<Asset> AssignedAssets { get; set; } = new List<Asset>();
    }
}
