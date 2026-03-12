using System.Collections.Generic;

namespace AssetManagement.Domain.Entities
{
    public class Branch : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        
        // Contact Information
        public string? ContactPerson { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? SecondaryContact { get; set; }
        
        // Organization Details
        public string? OrganizationType { get; set; }
        public string? Notes { get; set; }
        
        // Hierarchy
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
        public int DistrictId { get; set; }
        public District District { get; set; } = null!;
        
        // Navigations
        public ICollection<Department> Departments { get; set; } = new List<Department>();
        public ICollection<User> Users { get; set; } = new List<User>();
        public ICollection<BranchStock> Stocks { get; set; } = new List<BranchStock>();
        public ICollection<StockTransaction> Transactions { get; set; } = new List<StockTransaction>();
    }

    public class Role : BaseEntity
    {
        public string Name { get; set; } = string.Empty; // PlatformAdmin, CompanyAdmin, RegionalManager, BranchManager, ITAdmin, StoreKeeper, Finance, Employee, Auditor
        public string Description { get; set; } = string.Empty;
        public int AccessLevel { get; set; } // Numerical priority (100 for PlatformAdmin, 10 for Employee)
        
        // Navigations
        public ICollection<User> Users { get; set; } = new List<User>();
    }

    public class User : BaseEntity
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;

        // Multitenancy
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        // Direct Branch Link (for branch-scoped users)
        public int? BranchId { get; set; }
        public Branch? Branch { get; set; }

        // Identity Link
        public int? EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        // Scope of Authority
        public int RoleId { get; set; }
        public Role Role { get; set; } = null!;

        public string Scope { get; set; } = "BRANCH"; // GLOBAL, REGIONAL, BRANCH, DEPARTMENT
        public int? ScopeTargetId { get; set; } // ID of Region, Branch, or Dept based on Scope

        // Password Management
        public bool MustChangePassword { get; set; } = false;

        public string? PushToken { get; set; }
        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiryTime { get; set; }
    }

    public class Supplier : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
        
        public string Name { get; set; } = string.Empty;
        public string SupplierCode { get; set; } = string.Empty;
        public string ContactPerson { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        
        public ICollection<AssetMaster> AssetMasterCatalog { get; set; } = new List<AssetMaster>();
    }

    public class AssetCategory : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string PrefixCode { get; set; } = string.Empty;
        
        public ICollection<AssetMaster> AssetMasterCatalog { get; set; } = new List<AssetMaster>();
    }
}

