using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class InventoryAuditService : IInventoryAuditService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public InventoryAuditService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<bool> RecordStockVerificationAsync(int partMasterId, int branchId, int verifiedQuantity, string notes)
        {
            var stocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.PartMasterId == partMasterId && s.BranchId == branchId);
            var stock = stocks.FirstOrDefault();
            if (stock == null) return false;

            var companyId = _tenantService.GetCompanyId() ?? 0;
            int discrepancy = verifiedQuantity - stock.AvailableQuantity;

            // Update Stock
            stock.AvailableQuantity = verifiedQuantity;
            stock.LastModifiedAt = DateTime.UtcNow;

            // Audit Trail via StockTransaction
            if (discrepancy != 0)
            {
                var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(partMasterId);
                await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = branchId,
                    PartMasterId = partMasterId,
                    Quantity = discrepancy,
                    DeltaQuantity = discrepancy,
                    Type = TransactionType.Adjustment,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"AUDIT ADJUSTMENT: {notes}",
                    UnitCost = part?.WeightedAverageCost ?? 0,
                    UnitPrice = 0,
                    CreatedById = 0 // Context needed
                });
            }

            await _unitOfWork.Repository<BranchStock>().UpdateAsync(stock);
            await _unitOfWork.CompleteAsync();

            return true;
        }

        public async Task<IEnumerable<BranchStock>> GetLowStockPartsAsync()
        {
            return await _unitOfWork.Repository<BranchStock>()
                .GetAsync(p => p.AvailableQuantity <= p.MinimumStockLevel);
        }

        public async Task<AuditCycle> CreateAuditCycleAsync(string name, int? branchId, DateTime startDate, DateTime endDate)
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            var cycle = new AuditCycle
            {
                CompanyId = companyId,
                Name = name,
                TargetBranchId = branchId,
                StartDate = startDate,
                EndDate = endDate,
                Status = "InProgress",
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<AuditCycle>().AddAsync(cycle);
            await _unitOfWork.CompleteAsync();
            return cycle;
        }

        public async Task<IEnumerable<AuditCycle>> GetActiveAuditCyclesAsync()
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            return await _unitOfWork.Repository<AuditCycle>().GetAsync(c => c.CompanyId == companyId && (c.Status == "InProgress" || c.Status == "Planned"));
        }

        public async Task<AuditCycle?> GetAuditCycleByIdAsync(int id)
        {
            return await _unitOfWork.Repository<AuditCycle>().GetByIdAsync(id);
        }

        public async Task<bool> RecordAuditVerificationAsync(AuditVerification verification)
        {
            var cycle = await GetAuditCycleByIdAsync(verification.AuditCycleId);
            if (cycle == null) return false;

            var branchId = cycle.TargetBranchId ?? 1; // Default or specifically set
            var stocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.PartMasterId == verification.PartMasterId && s.BranchId == branchId);
            var stock = stocks.FirstOrDefault();
            
            if (stock != null)
            {
                verification.ExpectedQuantity = stock.AvailableQuantity;
                
                // Adjust stock if discrepancy is reported and resolved immediately
                if (verification.FoundQuantity != verification.ExpectedQuantity && verification.IsResolved)
                {
                    int diff = verification.FoundQuantity - verification.ExpectedQuantity;
                    stock.AvailableQuantity = verification.FoundQuantity;
                    await _unitOfWork.Repository<BranchStock>().UpdateAsync(stock);

                    var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(stock.PartMasterId);
                    await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                    {
                        CompanyId = stock.CompanyId,
                        BranchId = branchId,
                        PartMasterId = stock.PartMasterId,
                        Quantity = diff,
                        DeltaQuantity = diff,
                        Type = TransactionType.Adjustment,
                        TransactionDate = DateTime.UtcNow,
                        Remarks = $"Audit Cycle {cycle.Name} Discrepancy Adjustment",
                        UnitCost = part?.WeightedAverageCost ?? 0,
                        UnitPrice = 0,
                        CreatedById = verification.AuditorId
                    });
                }
            }

            verification.VerificationDate = DateTime.UtcNow;
            await _unitOfWork.Repository<AuditVerification>().AddAsync(verification);
            await _unitOfWork.CompleteAsync();

            return true;
        }
        public async Task<object> VerifyReconciliationAsync(int partMasterId, int branchId)
        {
            var stocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.PartMasterId == partMasterId && s.BranchId == branchId);
            var stock = stocks.FirstOrDefault();
            if (stock == null) return new { Success = false, Message = "Stock record not found." };

            var transactions = await _unitOfWork.Repository<StockTransaction>().GetAsync(t => t.PartMasterId == partMasterId && t.BranchId == branchId);
            int transactionSum = transactions.Sum(t => t.Quantity);
            int systemTotal = stock.AvailableQuantity + stock.ReservedQuantity; // Defective is usually tracked separately or included depending on policy.
            
            // In our system, WarrantyReturnIncoming increases DefectiveQuantity but also system-wide quantity.
            // If StockTransaction tracks TOTAL physical presence at branch:
            int physicalTotal = stock.AvailableQuantity + stock.ReservedQuantity + stock.DefectiveQuantity;

            return new 
            {
                Success = physicalTotal == transactionSum,
                PhysicalTotal = physicalTotal,
                TransactionLedgerSum = transactionSum,
                Discrepancy = physicalTotal - transactionSum,
                Buckets = new { stock.AvailableQuantity, stock.ReservedQuantity, stock.DefectiveQuantity }
            };
        }
    }
}
