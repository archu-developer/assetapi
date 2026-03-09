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
        public ICollection<AssetMaster> AssetMasters { get; set; } = new List<AssetMaster>();
        public ICollection<User> Users { get; set; } = new List<User>();
    }

    public class Region : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
        
        // Navigations
        public ICollection<District> Districts { get; set; } = new List<District>();
    }

    public class District : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
        public int? RegionId { get; set; }
        public Region? Region { get; set; }
        
        public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    }

    public class CostCenter : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
        
        public ICollection<AssetMaster> AssetMasters { get; set; } = new List<AssetMaster>();
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    }

    public class Department : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;
        
        // Navigations
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
        public ICollection<AssetMaster> AssetMasters { get; set; } = new List<AssetMaster>();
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

        public int? CostCenterId { get; set; }
        public CostCenter? CostCenter { get; set; }
        
        // Navigations
        public ICollection<AssetMaster> AssignedParts { get; set; } = new List<AssetMaster>();
    }
}
