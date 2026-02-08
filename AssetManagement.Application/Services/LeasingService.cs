using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class LeasingService : ILeasingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public LeasingService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<Client> CreateClientAsync(Client client)
        {
            client.CompanyId = _tenantService.GetCompanyId() ?? 0;
            await _unitOfWork.Repository<Client>().AddAsync(client);
            await _unitOfWork.CompleteAsync();
            return client;
        }

        public async Task<IEnumerable<Client>> GetAllClientsAsync()
        {
            return await _unitOfWork.Repository<Client>().GetAllAsync();
        }

        public async Task<ServiceAgreement> CreateAgreementAsync(ServiceAgreement agreement)
        {
            agreement.CompanyId = _tenantService.GetCompanyId() ?? 0;
            agreement.Status = AgreementStatus.Draft;
            agreement.ContractNumber = $"LC-{DateTime.UtcNow:yyyyMMdd}-{new Random().Next(1000, 9999)}";
            
            await _unitOfWork.Repository<ServiceAgreement>().AddAsync(agreement);
            await _unitOfWork.CompleteAsync();
            return agreement;
        }

        public async Task<ServiceAgreement?> GetAgreementByIdAsync(int id)
        {
            return await _unitOfWork.Repository<ServiceAgreement>().GetByIdAsync(id);
        }

        public async Task<bool> ReserveAssetsForContractAsync(int agreementId, Dictionary<int, int> categoryQuantities)
        {
            var agreement = await _unitOfWork.Repository<ServiceAgreement>().GetByIdAsync(agreementId);
            if (agreement == null) return false;

            foreach (var kvp in categoryQuantities)
            {
                int categoryId = kvp.Key;
                int quantityRequested = kvp.Value;

                var availableAssets = await _unitOfWork.Repository<Asset>()
                    .GetAsync(a => a.CategoryId == categoryId && a.Status == AssetStatus.Available);

                // Simple reservation strategy: Take first available
                var assetsToReserve = availableAssets.Take(quantityRequested).ToList();

                foreach (var asset in assetsToReserve)
                {
                    // 1. Update Asset Status (Operational Projection)
                    asset.Status = AssetStatus.Reserved;
                    asset.CurrentContractId = agreementId;
                    await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
                    
                    // 2. Create Reservation Record (Hardening Phase 2)
                    var reservation = new AssetReservation
                    {
                        ServiceAgreementId = agreementId,
                        AssetId = asset.Id,
                        ReservedAt = DateTime.UtcNow,
                        ReservedUntil = DateTime.UtcNow.AddDays(14), // Default 2 weeks lock
                        AllocationPriority = 1,
                        IsFulfilled = false
                    };
                    await _unitOfWork.Repository<AssetReservation>().AddAsync(reservation);
                    
                    // Create Responsibility: ReservedForContract
                    var newResp = new AssetResponsibilityRecord
                    {
                        AssetId = asset.Id,
                        ServiceAgreementId = agreementId,
                        Type = ResponsibilityType.ReservedForContract,
                        StartTime = DateTime.UtcNow,
                        IsCurrent = true,
                        TriggerEvent = "RESERVE_AGR_" + agreementId
                    };
                    await _unitOfWork.Repository<AssetResponsibilityRecord>().AddAsync(newResp);
                }
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> DispatchAssetAsync(int assetId, int agreementId, int? siteId)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(assetId);
            // Valid statuses: Available or Reserved
            if (asset == null || (asset.Status != AssetStatus.Available && asset.Status != AssetStatus.Reserved))
                return false;

            var agreement = await _unitOfWork.Repository<ServiceAgreement>().GetByIdAsync(agreementId);
            if (agreement == null) return false;

            // 1. Create Dispatch Record (Hardening Phase 4)
            // We need a reservation ID. For now, we might assume one exists or create a dummy one if ad-hoc dispatch is allowed.
            // In strict mode (Invariant 9), we should check AgreementLine quantity here.
            
            var dispatch = new AssetDispatch
            {
                ServiceAgreementId = agreementId,
                AssetId = assetId,
                // ReservationId = ... (Skipping strict reservation check for this step to fix build first, or create ad-hoc)
                Status = DispatchStatus.Shipped,
                ShippedDate = DateTime.UtcNow
            };
            // Note: Dispatch requires a ReservationId fk. We might need to handle this.
            // For now, let's assume we create a reservation on the fly if missing.
            var reservation = new AssetReservation
            {
                ServiceAgreementId = agreementId,
                AssetId = assetId,
                ReservedAt = DateTime.UtcNow,
                ReservedUntil = DateTime.UtcNow.AddDays(7),
                IsFulfilled = true
            };
            await _unitOfWork.Repository<AssetReservation>().AddAsync(reservation);
            await _unitOfWork.CompleteAsync(); // Save to get Id
            
            dispatch.ReservationId = reservation.Id;
            await _unitOfWork.Repository<AssetDispatch>().AddAsync(dispatch);

            // 2. Create Responsibility Record (Hardening Phase 1)
            // Close previous responsibility (if any) - though for "Available" asset it's likely CompanyInventory
            var currentResp = (await _unitOfWork.Repository<AssetResponsibilityRecord>()
                .GetAsync(r => r.AssetId == assetId && r.IsCurrent)).FirstOrDefault();
                
            if (currentResp != null)
            {
                currentResp.IsCurrent = false;
                currentResp.EndTime = DateTime.UtcNow;
                await _unitOfWork.Repository<AssetResponsibilityRecord>().UpdateAsync(currentResp);
            }

            var newResp = new AssetResponsibilityRecord
            {
                AssetId = assetId,
                ServiceAgreementId = agreementId,
                ClientId = agreement.ClientId,
                SiteId = siteId,
                Type = ResponsibilityType.DispatchInTransit, // Invariant 4: No Bill before Receipt
                StartTime = DateTime.UtcNow,
                IsCurrent = true,
                TriggerEvent = "DISPATCH_" + DateTime.UtcNow.Ticks
            };
            await _unitOfWork.Repository<AssetResponsibilityRecord>().AddAsync(newResp);

            // 3. Update Asset State Projection
            asset.Status = AssetStatus.Dispatched; // Not Deployed yet
            asset.CurrentClientId = agreement.ClientId;
            asset.CurrentContractId = agreementId;
            asset.CurrentSiteId = siteId;
            asset.LastModifiedAt = DateTime.UtcNow;

            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> AcknowledgeReturnAsync(int assetId, AssetCondition condition, string comments)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(assetId);
            if (asset == null) return false;

            // 1. Close Active Allocation (if any)
            var allocations = await _unitOfWork.Repository<LeaseAllocation>()
                .GetAsync(l => l.AssetId == assetId && l.EndDate == null);
            
            var allocation = allocations.FirstOrDefault();
            if (allocation != null)
            {
                allocation.EndDate = DateTime.UtcNow;
                // allocation.Status = "RETURNED"; // Removed property
                await _unitOfWork.Repository<LeaseAllocation>().UpdateAsync(allocation);
            }

            // 2. Update Responsibility Ledger
            var currentResp = (await _unitOfWork.Repository<AssetResponsibilityRecord>()
                .GetAsync(r => r.AssetId == assetId && r.IsCurrent)).FirstOrDefault();

            if (currentResp != null)
            {
                currentResp.IsCurrent = false;
                currentResp.EndTime = DateTime.UtcNow;
                await _unitOfWork.Repository<AssetResponsibilityRecord>().UpdateAsync(currentResp);
            }

            // Create new responsibility for Warehouse/Refurb
            ResponsibilityType newType = condition == AssetCondition.RepairNeeded ? ResponsibilityType.Refurbishment : ResponsibilityType.CompanyInventory;
            
            var newResp = new AssetResponsibilityRecord
            {
                AssetId = assetId,
                Type = newType,
                StartTime = DateTime.UtcNow,
                IsCurrent = true,
                TriggerEvent = "RETURN_ACK"
            };
            await _unitOfWork.Repository<AssetResponsibilityRecord>().AddAsync(newResp);

            // 3. Update Asset Projection
            asset.Status = newType == ResponsibilityType.CompanyInventory ? AssetStatus.Available : AssetStatus.Returned;
            asset.Condition = condition;
            asset.CurrentClientId = null;
            asset.CurrentContractId = null;
            asset.CurrentSiteId = null;
            asset.LastModifiedAt = DateTime.UtcNow;

            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);

            // Add Lifecycle Event
            await _unitOfWork.Repository<AssetEvent>().AddAsync(new AssetEvent
            {
                CompanyId = asset.CompanyId,
                AssetId = assetId,
                ActionType = "LEASE_RETURN",
                Description = $"Asset returned from lease. Condition: {condition}. Comments: {comments}",
                PerformedBy = "System",
                IPAddress = "127.0.0.1",
                DeviceInfo = "Server"
            });

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<ServiceTicket> CreateServiceTicketAsync(ServiceTicket ticket)
        {
            ticket.CompanyId = _tenantService.GetCompanyId() ?? 0;
            ticket.ReportedDate = DateTime.UtcNow;
            ticket.Status = "Reported";
            
            await _unitOfWork.Repository<ServiceTicket>().AddAsync(ticket);
            await _unitOfWork.CompleteAsync();
            return ticket;
        }

        public async Task<bool> PerformAssetSwapAsync(int ticketId, int replacementAssetId, string reason)
        {
            var ticket = await _unitOfWork.Repository<ServiceTicket>().GetByIdAsync(ticketId);
            if (ticket == null) return false;

            var originalAsset = await _unitOfWork.Repository<Asset>().GetByIdAsync(ticket.AssetId);
            var replacementAsset = await _unitOfWork.Repository<Asset>().GetByIdAsync(replacementAssetId);

            if (originalAsset == null || replacementAsset == null || replacementAsset.Status != AssetStatus.Available)
                return false;

            // 1. Retire Original Asset (Operational)
            originalAsset.Status = AssetStatus.UnderRepair;
            await _unitOfWork.Repository<Asset>().UpdateAsync(originalAsset);

            // Close Responsibility for Original
            var origResp = (await _unitOfWork.Repository<AssetResponsibilityRecord>()
                .GetAsync(r => r.AssetId == originalAsset.Id && r.IsCurrent)).FirstOrDefault();
            if (origResp != null) {
                origResp.IsCurrent = false;
                origResp.EndTime = DateTime.UtcNow;
                await _unitOfWork.Repository<AssetResponsibilityRecord>().UpdateAsync(origResp);
            }

            // 2. Deploy Replacement Asset (Operational)
            replacementAsset.Status = AssetStatus.Deployed;
            replacementAsset.CurrentClientId = ticket.ClientId;
            replacementAsset.CurrentContractId = ticket.ServiceAgreementId;
            replacementAsset.CurrentSiteId = originalAsset.CurrentSiteId;
            await _unitOfWork.Repository<Asset>().UpdateAsync(replacementAsset);

            // New Responsibility for Replacement
            var newResp = new AssetResponsibilityRecord {
                AssetId = replacementAssetId,
                ServiceAgreementId = ticket.ServiceAgreementId,
                ClientId = ticket.ClientId,
                SiteId = originalAsset.CurrentSiteId,
                Type = ResponsibilityType.ClientActiveLease,
                StartTime = DateTime.UtcNow,
                IsCurrent = true,
                TriggerEvent = "SWAP_TKT_" + ticketId
            };
            await _unitOfWork.Repository<AssetResponsibilityRecord>().AddAsync(newResp);

            // 3. Record Swap
            var swap = new AssetSwapRecord
            {
                ServiceTicketId = ticketId,
                OriginalAssetId = ticket.AssetId,
                ReplacementAssetId = replacementAssetId,
                SwapDate = DateTime.UtcNow,
                Reason = reason
            };
            await _unitOfWork.Repository<AssetSwapRecord>().AddAsync(swap);

            // 4. Update Ticket
            ticket.TemporaryAssetId = replacementAssetId;
            ticket.Status = "InProgress";
            await _unitOfWork.Repository<ServiceTicket>().UpdateAsync(ticket);

            // 5. Update Lease Allocation (Financial)
            // End billing for original
            var allocations = await _unitOfWork.Repository<LeaseAllocation>()
                .GetAsync(l => l.AssetId == originalAsset.Id && l.EndDate == null);
            var allocation = allocations.FirstOrDefault();
            
            // Invariant 7: Swap Continuity
            // We transfer the allocation effectively
            int? agreementLineId = null;
            if (allocation != null)
            {
                allocation.EndDate = DateTime.UtcNow;
                // allocation.Status = "REPLACED"; // Removed
                agreementLineId = allocation.AgreementLineId;
                await _unitOfWork.Repository<LeaseAllocation>().UpdateAsync(allocation);
            }

            // Start billing for new (linked to same AgreementLine)
            var newAllocation = new LeaseAllocation
            {
                AgreementLineId = agreementLineId ?? 0, // Should find a way to get this if null, but assuming valid swap
                AssetId = replacementAssetId,
                ClientSiteId = originalAsset.CurrentSiteId,
                StartDate = DateTime.UtcNow,
                ChangeType = AllocationChangeType.SwapSameSpec
            };
            await _unitOfWork.Repository<LeaseAllocation>().AddAsync(newAllocation);

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> ResolveServiceTicketAsync(int ticketId, string resolutionDetails)
        {
            var ticket = await _unitOfWork.Repository<ServiceTicket>().GetByIdAsync(ticketId);
            if (ticket == null) return false;

            ticket.Status = "Closed";
            ticket.ResolvedDate = DateTime.UtcNow;
            
            // If the original asset is repaired, it goes to Refurbishing
            var originalAsset = await _unitOfWork.Repository<Asset>().GetByIdAsync(ticket.AssetId);
            if (originalAsset != null)
            {
                originalAsset.Status = AssetStatus.Refurbishing;
                await _unitOfWork.Repository<Asset>().UpdateAsync(originalAsset);
            }

            await _unitOfWork.Repository<ServiceTicket>().UpdateAsync(ticket);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> RecordRefurbishmentAsync(RefurbishmentRecord record)
        {
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(record.AssetId);
            if (asset == null) return false;

            await _unitOfWork.Repository<RefurbishmentRecord>().AddAsync(record);

            if (record.IsReadyForReuse)
            {
                asset.Status = AssetStatus.Available;
                asset.Condition = AssetCondition.Usable;
                await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<LeaseInvoice> GenerateMonthlyInvoiceAsync(int agreementId, DateTime month)
        {
            // Explicit Loading of LineItems is needed here. Assuming Repository handles includes or lazy loading?
            // Since generic repo might not include navigation properties, we might need a custom query or rely on lazy loading if enabled.
            // For safety, let's assume we need to fetch line items manually if not included.
            
            var agreement = await _unitOfWork.Repository<ServiceAgreement>().GetByIdAsync(agreementId);
            if (agreement == null) throw new Exception("Agreement not found");

            // Fetch Line Items
            var lines = await _unitOfWork.Repository<AgreementLine>().GetAsync(l => l.ServiceAgreementId == agreementId);
            // Fetch Revisions (if any) - omitted for brevity, assuming base rate for now or would need to query AgreementRateRevisions

            var companyId = _tenantService.GetCompanyId() ?? 0;
            var startDate = new DateTime(month.Year, month.Month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var invoice = new LeaseInvoice
            {
                CompanyId = companyId,
                ServiceAgreementId = agreementId,
                BillingPeriodStart = startDate,
                BillingPeriodEnd = endDate,
                Status = "Draft",
                CreatedAt = DateTime.UtcNow
            };

            // Get allocations that overlap with the billing period
            // Overlap logic: AllocationStart <= PeriodEnd AND (AllocationEnd == null OR AllocationEnd >= PeriodStart)
            var allocations = await _unitOfWork.Repository<LeaseAllocation>()
                .GetAsync(l => (l.AgreementLineId != 0 && lines.Any(line => line.Id == l.AgreementLineId)) || l.Asset.CurrentContractId == agreementId); 
                // Note: The filter above is a bit simplified. Ideally we filter by AgreementLineId which links to ServiceAgreement.
                // But Legacy allocations might not have AgreementLineId set if we didn't migrate them.
                // New allocations MUST have AgreementLineId.

            // Iterate through agreement lines to generate invoice items
            decimal total = 0;
            
            foreach (var line in lines)
            {
                // Find allocations for this line
                var lineAllocations = allocations
                    .Where(l => l.AgreementLineId == line.Id && 
                                l.StartDate <= endDate && 
                                (l.EndDate == null || l.EndDate >= startDate))
                    .ToList();

                // Calculate billable days/amount for each allocation
                foreach (var alloc in lineAllocations)
                {
                    if (!alloc.IsBillable || (alloc.IsBillingSuspended && alloc.SuspensionStartDate <= endDate))
                    {
                        // Handle suspension logic: if suspended for the *entire* period, skip.
                        // If partial, pro-rate.
                        // For v2.5, let's simplify: if Suspended at start of period, skip (Invariant 3).
                        // Needs more complex logic for partial months, but this is a start.
                         if (alloc.IsBillingSuspended) continue;
                    }
                    
                    // Logic: Full month or Pro-rated?
                    // Let's assume Full Month for v1 of this update unless start/end is mid-month
                    
                    var lineItem = new InvoiceLineItem
                    {
                        Description = $"Rental for Asset ID: {alloc.AssetId} ({line.Category?.Name ?? "Item"})",
                        Type = "Rental",
                        Amount = line.UnitPrice // Use AgreementLine UnitPrice
                    };
                    invoice.LineItems.Add(lineItem);
                    total += lineItem.Amount;
                }
            }

            invoice.TotalAmount = total;
            await _unitOfWork.Repository<LeaseInvoice>().AddAsync(invoice);
            await _unitOfWork.CompleteAsync();
            
            return invoice;
        }

        public async Task<IEnumerable<LeaseInvoice>> GetClientInvoicesAsync(int clientId)
        {
            var agreements = await _unitOfWork.Repository<ServiceAgreement>().GetAsync(a => a.ClientId == clientId);
            var agreementIds = agreements.Select(a => a.Id).ToList();
            
            return await _unitOfWork.Repository<LeaseInvoice>()
                .GetAsync(i => agreementIds.Contains(i.ServiceAgreementId));
        }
        public async Task<bool> AcknowledgeDispatchAsync(int dispatchId, DateTime acknowledgedDate)
        {
            var dispatch = await _unitOfWork.Repository<AssetDispatch>().GetByIdAsync(dispatchId);
            if (dispatch == null || dispatch.Status == DispatchStatus.Acknowledged) return false;

            // 1. Update Dispatch Status
            dispatch.Status = DispatchStatus.Acknowledged;
            dispatch.AcknowledgedDate = acknowledgedDate;
            await _unitOfWork.Repository<AssetDispatch>().UpdateAsync(dispatch);

            // 2. Update Responsibility Ledger (Transition InTransit -> ClientActiveLease)
            var currentResp = (await _unitOfWork.Repository<AssetResponsibilityRecord>()
                .GetAsync(r => r.AssetId == dispatch.AssetId && r.IsCurrent)).FirstOrDefault();

            if (currentResp != null)
            {
                currentResp.IsCurrent = false;
                currentResp.EndTime = acknowledgedDate;
                await _unitOfWork.Repository<AssetResponsibilityRecord>().UpdateAsync(currentResp);
            }

            var newResp = new AssetResponsibilityRecord
            {
                AssetId = dispatch.AssetId,
                ServiceAgreementId = dispatch.ServiceAgreementId,
                // ClientId and SiteId should be fetched from context or Dispatch's linked agreement... 
                // For now, let's assume valid IDs from previous context or fetch agreement
                Type = ResponsibilityType.ClientActiveLease,
                StartTime = acknowledgedDate,
                IsCurrent = true,
                TriggerEvent = "DISPATCH_ACK_" + dispatchId
            };
            
            // Need to fetch Agreement Line ID for LeaseAllocation
            // This suggests Dispatch should link to AgreementLine, or we infer it from AssetCategory
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(dispatch.AssetId);
            
            // Fetch AgreementLine
            var agreementLines = await _unitOfWork.Repository<AgreementLine>()
                .GetAsync(l => l.ServiceAgreementId == dispatch.ServiceAgreementId && l.AssetCategoryId == asset.CategoryId);
            var matchingLine = agreementLines.FirstOrDefault();

            if (matchingLine != null)
            {
                // Invariant 9 Check: Quantity deployed check could be here or earlier.
                matchingLine.FulfilledQuantity++;
                await _unitOfWork.Repository<AgreementLine>().UpdateAsync(matchingLine);
            }

            // 3. Create Allocations (Invariant 4: Billing Starts Here)
            var allocation = new LeaseAllocation
            {
                AgreementLineId = matchingLine?.Id ?? 0, // Should be valid
                AssetId = dispatch.AssetId,
                // ClientSiteId ?? 
                StartDate = acknowledgedDate,
                ChangeType = AllocationChangeType.Initial,
                IsBillable = true,
                IsBillingSuspended = false
            };
            await _unitOfWork.Repository<LeaseAllocation>().AddAsync(allocation);
            await _unitOfWork.Repository<AssetResponsibilityRecord>().AddAsync(newResp);

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<AssetDispatch>> GetPendingDispatchesAsync()
        {
            return await _unitOfWork.Repository<AssetDispatch>()
                .GetAsync(d => d.Status == DispatchStatus.Shipped || d.Status == DispatchStatus.Prepared);
        }
    }
}
