using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class AssetService : IAssetService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public AssetService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<List<Asset>> CreateAssetsFromProcurementAsync(int procurementRequestId, List<AssetCreationDto> requestedAssets, int receivedById)
        {
            var procurementRequests = await _unitOfWork.Repository<ProcurementRequest>()
                .GetAsync(p => p.Id == procurementRequestId, false, "AssetMaster,Department");
            
            var procurement = procurementRequests.FirstOrDefault();

            if (procurement == null)
                throw new Exception("Procurement request not found.");

            if (procurement.Status == "RECEIVED")
                throw new Exception("This procurement request has already been received.");

            if (requestedAssets.Count != procurement.Quantity)
                throw new Exception($"Received quantity ({requestedAssets.Count}) does not match procurement quantity ({procurement.Quantity}).");

            // Fix: Handle nullable int? from GetCompanyId
            var companyId = _tenantService.GetCompanyId() ?? 1;

            // Check for duplicate serial numbers globally within tenant
            var serials = requestedAssets.Select(a => a.SerialNumber).ToList();
            
            // Note: Repository restriction - we fetch potential duplicates then filter in memory
            // Robust Check: Ignore query filters to catch clashes with deleted records
            var existingAssets = await _unitOfWork.Repository<Asset>()
                .GetAsync(a => serials.Contains(a.SerialNumber), ignoreQueryFilters: true);
                
            var existingSerials = existingAssets.Select(a => a.SerialNumber).ToList();

            if (existingSerials.Any())
                throw new Exception($"Duplicate Serial Numbers found: {string.Join(", ", existingSerials)}");

            var assetMaster = procurement.AssetMaster;
            if (assetMaster == null)
            {
                // Logic adapted from ProcurementService to resolve or create AssetMaster
                // 1. Try to find by name
                if (!string.IsNullOrEmpty(procurement.ItemDescription))
                {
                    var masters = await _unitOfWork.Repository<AssetMaster>().GetAsync(p => p.AssetName == procurement.ItemDescription && p.CompanyId == companyId);
                    assetMaster = masters.FirstOrDefault();
                }

                // 2. If still null, create it
                if (assetMaster == null)
                {
                    // Resolve or create a Category
                    var categories = await _unitOfWork.Repository<AssetCategory>().GetAsync(c => c.CompanyId == companyId);
                    var category = categories.FirstOrDefault();
                    if (category == null)
                    {
                        category = new AssetCategory { CompanyId = companyId, Name = "General", Description = "Auto-created Category" };
                        await _unitOfWork.Repository<AssetCategory>().AddAsync(category);
                        await _unitOfWork.CompleteAsync();
                    }

                    // Resolve or create a Supplier
                    int supplierId = procurement.SupplierId ?? 0;
                    if (supplierId == 0)
                    {
                        var suppliers = await _unitOfWork.Repository<Supplier>().GetAsync(s => s.CompanyId == companyId);
                        var supplier = suppliers.FirstOrDefault();
                        if (supplier == null)
                        {
                            supplier = new Supplier { CompanyId = companyId, Name = "Default Supplier", SupplierCode = "SUP-DEF" };
                            await _unitOfWork.Repository<Supplier>().AddAsync(supplier);
                            await _unitOfWork.CompleteAsync();
                        }
                        supplierId = supplier.Id;
                    }

                    assetMaster = new AssetMaster
                    {
                        CompanyId = companyId,
                        AssetName = procurement.ItemDescription,
                        AssetNumber = $"PN-{Guid.NewGuid().ToString().ToUpper().Substring(0, 8)}",
                        WeightedAverageCost = procurement.EstimatedCost / (procurement.Quantity == 0 ? 1 : procurement.Quantity),
                        SellingPrice = (procurement.EstimatedCost / (procurement.Quantity == 0 ? 1 : procurement.Quantity)) * 1.25m,
                        CategoryId = category.Id,
                        PreferredSupplierId = supplierId
                    };
                    await _unitOfWork.Repository<AssetMaster>().AddAsync(assetMaster);
                    await _unitOfWork.CompleteAsync();
                }

                // Link back to procurement
                procurement.AssetMasterId = assetMaster.Id;
                await _unitOfWork.Repository<ProcurementRequest>().UpdateAsync(procurement);
            }

            // Resolve Target Branch (Default to 1 if not found, but try to be dynamic)
            var targetBranch = procurement.Department?.BranchId > 0 
                ? await _unitOfWork.Repository<Branch>().GetByIdAsync(procurement.Department.BranchId)
                : await _unitOfWork.Repository<Branch>().GetByIdAsync(1);

            if (targetBranch == null)
            {
                // Last ditch: take any branch
                var allBranches = await _unitOfWork.Repository<Branch>().GetAllAsync();
                targetBranch = allBranches.FirstOrDefault();
            }

            if (targetBranch == null)
                throw new Exception("No valid branch found to receive assets into. Please ensure at least one branch exists.");

            var targetBranchId = targetBranch.Id;

            // Ensure User exists (FK constraint safety)
            var receivingUser = await _unitOfWork.Repository<User>().GetByIdAsync(receivedById);
            if (receivingUser == null)
            {
                // Try to find ANY user if 0 was passed, or fallback to first admin
                var allUsers = await _unitOfWork.Repository<User>().GetAllAsync();
                receivingUser = allUsers.FirstOrDefault();
            }

            if (receivingUser == null)
                throw new Exception("No valid user found to attribute this action to.");

            receivedById = receivingUser.Id;

            // Ensure Company exists (FK constraint safety)
            var currentCompany = await _unitOfWork.Repository<Company>().GetByIdAsync(companyId);
            if (currentCompany == null)
            {
                var allCompanies = await _unitOfWork.Repository<Company>().GetAllAsync();
                currentCompany = allCompanies.FirstOrDefault();
            }

            if (currentCompany == null)
                throw new Exception("No valid company / tenant found.");

            companyId = currentCompany.Id;

            // Diagnostic Logging
            System.Console.WriteLine($"[DIAGNOSTIC] Procurement: {procurement.Id}, Branch: {targetBranchId} ({targetBranch.Name}), User: {receivedById} ({receivingUser.Username}), Company: {companyId} ({currentCompany.Name}), PM: {assetMaster?.Id}");

            // --- Financial & Stock Updates ---
            if (assetMaster != null)
            {
                // Calculate WAC
                // Count existing valid assets (InStock, Assigned, Transferred, Repair) - exclude Scrapped/Sold
                var currentQty = await _unitOfWork.Repository<Asset>().CountAsync(a => 
                    a.AssetMasterId == assetMaster.Id && 
                    a.Status != AssetStatus.Scrap && 
                    a.Status != AssetStatus.Sold);
                
                decimal currentWac = assetMaster.WeightedAverageCost;
                decimal newTotalValue = procurement.EstimatedCost; // Total cost for the batch
                int newQty = requestedAssets.Count;

                if (currentQty > 0 || newQty > 0)
                {
                    assetMaster.WeightedAverageCost = ((currentQty * currentWac) + newTotalValue) / (currentQty + newQty);
                    await _unitOfWork.Repository<AssetMaster>().UpdateAsync(assetMaster);
                }

                // Create StockTransaction
                var transaction = new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = targetBranchId, // Central Warehouse or Target Branch. 
                    AssetMasterId = assetMaster.Id,
                    Quantity = newQty,
                    DeltaQuantity = newQty,
                    Type = TransactionType.Purchase,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Serialized Assets Rec'd: {procurement.RequestNumber}",
                    UnitCost = assetMaster.WeightedAverageCost,
                    UnitPrice = 0,
                    CreatedById = receivedById,
                    PurchaseId = procurementRequestId
                };
                await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);

                // ── BranchStock upsert ──────────────────────────────────────────────────
                // Without this, BranchStock.AvailableQuantity stays 0 and the catalog
                // shows "0 TOTAL" even though serialized Asset records exist.
                var branchStocks = await _unitOfWork.Repository<BranchStock>()
                    .GetAsync(bs => bs.AssetMasterId == assetMaster.Id && bs.BranchId == targetBranchId);
                var branchStock = branchStocks.FirstOrDefault();

                if (branchStock == null)
                {
                    branchStock = new BranchStock
                    {
                        CompanyId = companyId,
                        AssetMasterId = assetMaster.Id,
                        BranchId = targetBranchId,
                        AvailableQuantity = newQty,
                        MinimumStockLevel = assetMaster.MinimumStockLevel > 0 ? assetMaster.MinimumStockLevel : 5,
                        CreatedAt = DateTime.UtcNow,
                        RowVersion = new byte[8]
                    };
                    await _unitOfWork.Repository<BranchStock>().AddAsync(branchStock);
                }
                else
                {
                    branchStock.AvailableQuantity += newQty;
                    if (branchStock.RowVersion == null || branchStock.RowVersion.Length == 0)
                        branchStock.RowVersion = new byte[8];
                    await _unitOfWork.Repository<BranchStock>().UpdateAsync(branchStock);
                }
                // ─────────────────────────────────────────────────────────────────────────
            }
            // ---------------------------------


            var newAssets = new List<Asset>();
            // Robust Check: Count ALL assets including deleted to ensure truly unique codes
            var baseCodeCount = await _unitOfWork.Repository<Asset>().CountAsync(a => true, ignoreQueryFilters: true);
            int codeOffset = 1;

            foreach (var dto in requestedAssets)
            {
                var assetCode = $"BJ-AST-{baseCodeCount + codeOffset:D6}";
                codeOffset++;
                
                var asset = new Asset
                {
                    CompanyId = companyId,
                    AssetCode = assetCode,
                    AssetMasterId = (dto.AssetMasterId > 0) ? dto.AssetMasterId : assetMaster!.Id,
                    SerialNumber = dto.SerialNumber,
                    ProcurementRequestId = procurementRequestId,
                    PurchaseDate = DateTime.UtcNow,
                    WarrantyProvider = dto.WarrantyProvider,
                    WarrantyStartDate = dto.WarrantyStartDate,
                    WarrantyEndDate = dto.WarrantyEndDate,
                    InsuranceProvider = dto.InsuranceProvider,
                    InsurancePolicyNumber = dto.InsurancePolicyNumber,
                    InsuranceStartDate = dto.InsuranceStartDate,
                    InsuranceEndDate = dto.InsuranceEndDate,
                    CurrentLocationType = AssetLocationType.Warehouse, 
                    CurrentLocationId = targetBranchId, 
                    Status = AssetStatus.InStock,
                    StatusReason = "Procurement Received"
                };

                newAssets.Add(asset);
                await _unitOfWork.Repository<Asset>().AddAsync(asset);

                // Initial Movement: Procured
                var movement = new AssetMovement
                {
                    CompanyId = companyId,
                    // AssetId set by EF Core navigation fixup
                    Asset = asset,
                    FromLocationType = AssetLocationType.Vendor, 
                    FromLocationId = procurement.SupplierId ?? 0,
                    ToLocationType = AssetLocationType.Warehouse,
                    ToLocationId = targetBranchId, 
                    MovementDate = DateTime.UtcNow,
                    ActionType = AssetMovementAction.Procured,
                    ReferenceType = "ProcurementRequest",
                    ReferenceId = procurementRequestId,
                    Remarks = $"Received via Procurement #{procurement.RequestNumber}"
                };
                await _unitOfWork.Repository<AssetMovement>().AddAsync(movement);

                // Create AssetUnit record
                var unit = new AssetUnit
                {
                    CompanyId = companyId,
                    AssetMasterId = assetMaster!.Id,
                    SerialNumber = dto.SerialNumber,
                    BranchId = targetBranchId,
                    InsurancePolicyNumber = dto.InsurancePolicyNumber,
                    InsuranceStartDate = dto.InsuranceStartDate,
                    InsuranceEndDate = dto.InsuranceEndDate,
                    WarrantyStartDate = dto.WarrantyStartDate,
                    WarrantyEndDate = dto.WarrantyEndDate,
                    Status = "Available",
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.Repository<AssetUnit>().AddAsync(unit);
            }

            // Update Procurement Status
            procurement.Status = "RECEIVED";
            await _unitOfWork.Repository<ProcurementRequest>().UpdateAsync(procurement);
            
            try 
            {
                await _unitOfWork.CompleteAsync();
            }
            catch (Exception ex)
            {
                // Root Cause Logging: EF Core errors often hide the real DB exception in InnerException
                var innerMessage = ex.InnerException?.Message ?? "No inner exception";
                System.Console.WriteLine($"[DB ERROR] Failed to save assets for Procurement {procurementRequestId}. Outer: {ex.Message}. Inner: {innerMessage}");
                throw new Exception($"Database Save Failed: {innerMessage}. See server console for details.", ex);
            }
            
            return newAssets;
        }

        public async Task TransferAssetsAsync(AssetTransferDto transferDto, int performedById)
        {
            // Note: GetAsync with Contains might be limited depending on repo implementation details for arrays
            // But EF Core supports it. GenericRepository Expression should work.
            var assetsList = await _unitOfWork.Repository<Asset>()
                .GetAsync(a => transferDto.AssetIds.Contains(a.Id));
            
            var assets = assetsList.ToList();

            if (assets.Count != transferDto.AssetIds.Count)
                throw new Exception("Some assets could not be found.");

            var companyId = _tenantService.GetCompanyId() ?? 1;
            
            foreach (var asset in assets)
            {
                // NO CLONING. Update existing asset.
                var oldLocationType = asset.CurrentLocationType;
                var oldLocationId = asset.CurrentLocationId;

                asset.CurrentLocationType = (AssetLocationType)transferDto.ToLocationType;
                asset.CurrentLocationId = transferDto.ToLocationId;
                asset.Status = AssetStatus.Transferred; 
                asset.StatusReason = "Transferred"; 

                await _unitOfWork.Repository<Asset>().UpdateAsync(asset);

                // Sync AssetUnit
                var units = await _unitOfWork.Repository<AssetUnit>()
                    .GetAsync(u => u.SerialNumber == asset.SerialNumber && u.AssetMasterId == asset.AssetMasterId);
                var unit = units.FirstOrDefault();
                if (unit != null)
                {
                    unit.BranchId = transferDto.ToLocationId;
                    unit.Status = "Transferred";
                    await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);
                }

                var movement = new AssetMovement
                {
                    CompanyId = companyId,
                    AssetId = asset.Id,
                    FromLocationType = oldLocationType,
                    FromLocationId = oldLocationId,
                    ToLocationType = (AssetLocationType)transferDto.ToLocationType,
                    ToLocationId = transferDto.ToLocationId,
                    MovementDate = DateTime.UtcNow,
                    ActionType = AssetMovementAction.Transferred,
                    ReferenceType = "DirectTransfer", 
                    Remarks = transferDto.Remarks,
                    CreatedById = performedById
                };

                await _unitOfWork.Repository<AssetMovement>().AddAsync(movement);
            }

            await _unitOfWork.CompleteAsync();
        }

        public async Task<Asset?> GetAssetByIdAsync(int id)
        {
            var assets = await _unitOfWork.Repository<Asset>()
                .GetAsync(a => a.Id == id, false, "AssetMaster,ProcurementRequest,Movements,InsuranceHistories,WarrantyHistories");
            
            return assets.FirstOrDefault();
        }

        public async Task<Asset?> GetAssetByCodeAsync(string assetCode)
        {
            var assets = await _unitOfWork.Repository<Asset>()
                .GetAsync(a => a.AssetCode == assetCode, false, "AssetMaster,ProcurementRequest,Movements,InsuranceHistories,WarrantyHistories");
            return assets.FirstOrDefault();
        }

        public async Task<List<Asset>> GetAssetsAsync(int? locationType, int? locationId, int? assetMasterId)
        {
            // Build predicate
            // GenericRepository GetAsync takes ONE predicate.
            // We need to combine them.
            
            // Short-circuit if no filters?
            if (!locationType.HasValue && !locationId.HasValue && !assetMasterId.HasValue)
            {
                var all = await _unitOfWork.Repository<Asset>().GetAsync(a => true, false, "AssetMaster,InsuranceHistories,WarrantyHistories");
                return all.ToList();
            }

            var results = await _unitOfWork.Repository<Asset>().GetAsync(a => 
                (!locationType.HasValue || (int)a.CurrentLocationType == locationType.Value) &&
                (!locationId.HasValue || a.CurrentLocationId == locationId.Value) &&
                (!assetMasterId.HasValue || a.AssetMasterId == assetMasterId.Value),
                false, "AssetMaster,InsuranceHistories,WarrantyHistories");
                
            return results.ToList();
        }

        private async Task<string> GenerateAssetCodeAsync(AssetMaster asset)
        {
            var count = await _unitOfWork.Repository<Asset>().CountAsync(a => true);
            return $"BJ-AST-{count + 1:D6}";
        }

        public async Task<IEnumerable<Asset>> GetExpiringAssetsAsync(int days)
        {
            var threshold = DateTime.UtcNow.AddDays(days);
            var now = DateTime.UtcNow;

            // Note: Expression limit check. 
            // We want assets where WarrantyEndDate is between Now and Threshold OR InsuranceEndDate is between Now and Threshold.
            var assets = await _unitOfWork.Repository<Asset>().GetAsync(a => 
                (a.WarrantyEndDate != null && a.WarrantyEndDate <= threshold && a.WarrantyEndDate >= now) ||
                (a.InsuranceEndDate != null && a.InsuranceEndDate <= threshold && a.InsuranceEndDate >= now),
                false, "AssetMaster");
            
            return assets;
        }

        public async Task<Asset> UpdateAssetAsync(int id, UpdateAssetDto dto)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(id);
            if (asset == null)
                throw new Exception($"Asset with ID {id} not found.");

            // 1. Archive Insurance if changed
            bool insuranceChanged = asset.InsuranceProvider != dto.InsuranceProvider ||
                                   asset.InsurancePolicyNumber != dto.InsurancePolicyNumber ||
                                   asset.InsuranceStartDate != dto.InsuranceStartDate ||
                                   asset.InsuranceEndDate != dto.InsuranceEndDate;

            if (insuranceChanged && !string.IsNullOrEmpty(asset.InsurancePolicyNumber))
            {
                var history = new AssetInsurancePolicy
                {
                    AssetId = asset.Id,
                    CompanyId = asset.CompanyId,
                    InsuranceProvider = asset.InsuranceProvider,
                    InsurancePolicyNumber = asset.InsurancePolicyNumber,
                    InsuranceStartDate = asset.InsuranceStartDate,
                    InsuranceEndDate = asset.InsuranceEndDate,
                    ArchivedAt = DateTime.UtcNow,
                    Remarks = "System Archived on Update"
                };
                await _unitOfWork.Repository<AssetInsurancePolicy>().AddAsync(history);
            }

            // 2. Archive Warranty if changed
            bool warrantyChanged = asset.WarrantyProvider != dto.WarrantyProvider ||
                                  asset.WarrantyStartDate != dto.WarrantyStartDate ||
                                  asset.WarrantyEndDate != dto.WarrantyEndDate;

            if (warrantyChanged && (!string.IsNullOrEmpty(asset.WarrantyProvider) || asset.WarrantyEndDate.HasValue))
            {
                var history = new AssetWarrantyPolicy
                {
                    AssetId = asset.Id,
                    CompanyId = asset.CompanyId,
                    WarrantyProvider = asset.WarrantyProvider,
                    WarrantyStartDate = asset.WarrantyStartDate,
                    WarrantyEndDate = asset.WarrantyEndDate,
                    ArchivedAt = DateTime.UtcNow,
                    Remarks = "System Archived on Update"
                };
                await _unitOfWork.Repository<AssetWarrantyPolicy>().AddAsync(history);
            }

            // Update Fields
            asset.WarrantyProvider = dto.WarrantyProvider;
            asset.WarrantyStartDate = dto.WarrantyStartDate;
            asset.WarrantyEndDate = dto.WarrantyEndDate;

            asset.InsuranceProvider = dto.InsuranceProvider;
            asset.InsurancePolicyNumber = dto.InsurancePolicyNumber;
            asset.InsuranceStartDate = dto.InsuranceStartDate;
            asset.InsuranceEndDate = dto.InsuranceEndDate;

            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);

            // Sync AssetUnit
            var units = await _unitOfWork.Repository<AssetUnit>()
                .GetAsync(u => u.SerialNumber == asset.SerialNumber && u.AssetMasterId == asset.AssetMasterId);
            var unit = units.FirstOrDefault();
            if (unit != null)
            {
                unit.InsuranceProvider = dto.InsuranceProvider;
                unit.InsurancePolicyNumber = dto.InsurancePolicyNumber;
                unit.InsuranceStartDate = dto.InsuranceStartDate;
                unit.InsuranceEndDate = dto.InsuranceEndDate;
                unit.WarrantyProvider = dto.WarrantyProvider;
                unit.WarrantyStartDate = dto.WarrantyStartDate;
                unit.WarrantyEndDate = dto.WarrantyEndDate;
                await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);
            }

            await _unitOfWork.CompleteAsync();

            return asset;
        }

        public async Task<List<Asset>> GetUnitsByAssetMasterAsync(int assetMasterId)
        {
            // We return Asset objects instead of AssetUnit because Asset contains the full
            // insurance and warranty history required by the Branch details view.
            var assets = await _unitOfWork.Repository<Asset>()
                .GetAsync(a => a.AssetMasterId == assetMasterId, false, "InsuranceHistories,WarrantyHistories");
            return assets.ToList();
        }

        public async Task<List<AssetUnit>> GetAssetUnitsWithImagesAsync(int assetMasterId, int branchId)
        {
            var units = await _unitOfWork.Repository<AssetUnit>()
                .GetAsync(u => u.AssetMasterId == assetMasterId && u.BranchId == branchId, false, "TransferImages,AssetMaster");
            return units.ToList();
        }
    }
}
