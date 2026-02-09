using System;

namespace AssetManagement.Domain.Entities
{
    public class DepreciationSchedule : BaseEntity
    {
        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public int Year { get; set; }
        public int Month { get; set; }
        public decimal OpeningBookValue { get; set; }
        public decimal DepreciationAmount { get; set; }
        public decimal ClosingBookValue { get; set; }
        public bool IsBooked { get; set; }
        public DateTime? PostingDate { get; set; }
    }

    public enum DisposalMethod
    {
        Scrap,
        Auction,
        VendorReturn,
        WriteOff
    }

    public class DisposalRecord : BaseEntity
    {
        public int PartMasterId { get; set; }
        public PartMaster PartMaster { get; set; } = null!;
        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;

        public DisposalMethod Method { get; set; }
        public DateTime DisposalDate { get; set; }
        public decimal SaleValue { get; set; }
        public decimal BookValueAtDisposal { get; set; }
        public decimal PnLAmount { get; set; } // SaleValue - BookValue
        public string Comments { get; set; } = string.Empty;
        
        public int AuthorizedById { get; set; }
        public User AuthorizedBy { get; set; } = null!;
    }
}
