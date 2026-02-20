using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class SalesAndServiceService : ISalesAndServiceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public SalesAndServiceService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<Customer> CreateCustomerAsync(Customer customer)
        {
            customer.CompanyId = _tenantService.GetCompanyId() ?? 0;
            await _unitOfWork.Repository<Customer>().AddAsync(customer);
            await _unitOfWork.CompleteAsync();
            return customer;
        }

        public async Task<IEnumerable<Customer>> GetAllCustomersAsync()
        {
            var customers = await _unitOfWork.Repository<Customer>().GetAllAsync();
            return customers.OrderByDescending(c => c.Id);
        }

        public async Task<Customer> GetCustomerByIdAsync(int id)
        {
            return await _unitOfWork.Repository<Customer>().GetByIdAsync(id);
        }

        public async Task<bool> UpdateCustomerAsync(Customer customer)
        {
            var existingCustomer = await _unitOfWork.Repository<Customer>().GetByIdAsync(customer.Id);
            if (existingCustomer == null) return false;

            // Map updated fields
            existingCustomer.Name = customer.Name;
            existingCustomer.Email = customer.Email;
            existingCustomer.Phone = customer.Phone;
            existingCustomer.BillingAddress = customer.BillingAddress;
            // existingCustomer.ContactPerson = customer.ContactPerson; // Add if exposed in UI
            // existingCustomer.TaxId = customer.TaxId; // Add if exposed in UI

            await _unitOfWork.Repository<Customer>().UpdateAsync(existingCustomer);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> DeleteCustomerAsync(int id)
        {
            var customer = await _unitOfWork.Repository<Customer>()
                .GetAsync(c => c.Id == id, includeProperties: "Invoices,Vehicles");
            var customerEntity = customer.FirstOrDefault();
            
            if (customerEntity == null) return false;

            // 1. Delete Sales Invoices and related functional data
            if (customerEntity.Invoices.Any())
            {
                foreach (var invoice in customerEntity.Invoices.ToList())
                {
                    // Delete Invoice Items
                    var items = await _unitOfWork.Repository<SalesInvoiceItem>().GetAsync(i => i.SalesInvoiceId == invoice.Id);
                    foreach (var item in items.ToList())
                    {
                        await _unitOfWork.Repository<SalesInvoiceItem>().DeleteAsync(item);
                    }

                    // Delete Settlements (Payments)
                    var settlements = await _unitOfWork.Repository<Settlement>().GetAsync(s => s.SalesInvoiceId == invoice.Id);
                    foreach (var settlement in settlements.ToList())
                    {
                        await _unitOfWork.Repository<Settlement>().DeleteAsync(settlement);
                    }

                    // Delete Warranty Claims
                    var claims = await _unitOfWork.Repository<WarrantyClaim>().GetAsync(w => w.OriginalInvoiceId == invoice.Id);
                    foreach (var claim in claims.ToList())
                    {
                        await _unitOfWork.Repository<WarrantyClaim>().DeleteAsync(claim);
                    }

                    // Delete Stock Transactions linked to this invoice
                    var transactions = await _unitOfWork.Repository<StockTransaction>().GetAsync(t => t.SalesInvoiceId == invoice.Id);
                    foreach (var trans in transactions.ToList())
                    {
                        await _unitOfWork.Repository<StockTransaction>().DeleteAsync(trans);
                    }

                    await _unitOfWork.Repository<SalesInvoice>().DeleteAsync(invoice);
                }
            }

            // 2. Delete Service History (via Vehicles)
            if (customerEntity.Vehicles.Any())
            {
                var vehicleIds = customerEntity.Vehicles.Select(v => v.Id).ToList();
                var serviceJobs = await _unitOfWork.Repository<ServiceJob>()
                    .GetAsync(j => j.VehicleId.HasValue && vehicleIds.Contains(j.VehicleId.Value), includeProperties: "UsedParts,Logs,PartTransactions");
                
                foreach (var job in serviceJobs.ToList())
                {
                    // Delete Job Items
                    if (job.UsedParts != null)
                    {
                        foreach (var part in job.UsedParts.ToList())
                        {
                             await _unitOfWork.Repository<ServiceJobItem>().DeleteAsync(part);
                        }
                    }

                    // Delete Logs
                    if (job.Logs != null)
                    {
                        foreach (var log in job.Logs.ToList())
                        {
                            await _unitOfWork.Repository<ServiceJobLog>().DeleteAsync(log);
                        }
                    }

                    // Delete Stock Transactions linked to this Job
                    // Note: Included prop might fill this, or check manually if repository didn't include
                    var jobTransactions = await _unitOfWork.Repository<StockTransaction>().GetAsync(t => t.ServiceJobId == job.Id);
                    foreach (var trans in jobTransactions.ToList())
                    {
                        await _unitOfWork.Repository<StockTransaction>().DeleteAsync(trans);
                    }

                    await _unitOfWork.Repository<ServiceJob>().DeleteAsync(job);
                }

                // 3. Delete Vehicles
                foreach (var vehicle in customerEntity.Vehicles.ToList())
                {
                    await _unitOfWork.Repository<Vehicle>().DeleteAsync(vehicle);
                }
            }
            
            // 4. Delete Customer
            await _unitOfWork.Repository<Customer>().DeleteAsync(customerEntity);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<SalesInvoice> CreateSalesInvoiceAsync(SalesInvoice invoice)
        {
            invoice.CompanyId = _tenantService.GetCompanyId() ?? 0;
            
            // Validate Branch exists
            var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(invoice.BranchId);
            if (branch == null)
            {
                throw new InvalidOperationException($"Branch with ID {invoice.BranchId} does not exist.");
            }
            
            // Safe-guard: Ensure Customer exists, else default to Walk-in
            if (invoice.CustomerId > 0)
            {
                var customer = await _unitOfWork.Repository<Customer>().GetByIdAsync(invoice.CustomerId);
                if (customer == null)
                {
                    // If specific ID was requested but not found, create a default Walk-in
                    var walkIn = new Customer
                    {
                        CompanyId = invoice.CompanyId,
                        Name = "Walk-in Customer",
                        ContactPerson = "General",
                        Phone = "0000000000",
                        Email = "walkin@store.local"
                    };
                    await _unitOfWork.Repository<Customer>().AddAsync(walkIn);
                    await _unitOfWork.CompleteAsync(); // Save to get ID
                    invoice.CustomerId = walkIn.Id;
                }
            }
            else
            {
                // If no customer specified, create walk-in
                var walkIn = new Customer
                {
                    CompanyId = invoice.CompanyId,
                    Name = "Walk-in Customer",
                    ContactPerson = "General",
                    Phone = "0000000000",
                    Email = "walkin@store.local"
                };
                await _unitOfWork.Repository<Customer>().AddAsync(walkIn);
                await _unitOfWork.CompleteAsync(); // Save to get ID
                invoice.CustomerId = walkIn.Id;
            }

            invoice.InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{new Random().Next(1000, 9999)}";
            invoice.InvoiceDate = DateTime.UtcNow;
            
            await _unitOfWork.Repository<SalesInvoice>().AddAsync(invoice);
            await _unitOfWork.CompleteAsync();
            return invoice;
        }

        public async Task<IEnumerable<SalesInvoice>> GetAllInvoicesAsync()
        {
            var invoices = await _unitOfWork.Repository<SalesInvoice>().GetAllAsync();
            return invoices.OrderByDescending(x => x.Id); // Newest first
        }

        public async Task<SalesInvoice?> GetInvoiceByIdAsync(int id)
        {
            var invoices = await _unitOfWork.Repository<SalesInvoice>()
                .GetAsync(i => i.Id == id, includeProperties: "Customer,Branch,LineItems.PartMaster");
            return invoices.FirstOrDefault();
        }

        public async Task<bool> ReservePartsForInvoiceAsync(int invoiceId, Dictionary<int, int> partQuantities)
        {
            var invoice = await _unitOfWork.Repository<SalesInvoice>().GetByIdAsync(invoiceId);
            if (invoice == null) return false;

            invoice.ReservationExpiryDate = DateTime.UtcNow.AddHours(24);
            await _unitOfWork.Repository<SalesInvoice>().UpdateAsync(invoice);

            foreach (var kvp in partQuantities)
            {
                int partMasterId = kvp.Key;
                int quantityRequested = kvp.Value;

                var branchStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(bs => bs.PartMasterId == partMasterId && bs.BranchId == invoice.BranchId);
                var stock = branchStocks.FirstOrDefault();

                if (stock == null)
                {
                    // No stock record exists for this part in this branch
                    var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(partMasterId);
                    throw new InvalidOperationException($"No stock found for part '{part?.PartName ?? partMasterId.ToString()}' in the selected branch. Please add stock first.");
                }
                
                if (stock.AvailableQuantity < quantityRequested)
                {
                    var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(partMasterId);
                    throw new InvalidOperationException($"Insufficient stock for part '{part?.PartName ?? partMasterId.ToString()}'. Available: {stock.AvailableQuantity}, Requested: {quantityRequested}");
                }

                // Move from Available to Reserved
                stock.AvailableQuantity -= quantityRequested;
                stock.ReservedQuantity += quantityRequested;
                
                // Ensure RowVersion is initialized for concurrency control
                if (stock.RowVersion == null || stock.RowVersion.Length == 0)
                {
                    stock.RowVersion = new byte[8];
                }

                await _unitOfWork.Repository<BranchStock>().UpdateAsync(stock);
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> FinalizeInvoiceAndDecreaseStockAsync(int invoiceId)
        {
            var invoice = await _unitOfWork.Repository<SalesInvoice>().GetByIdAsync(invoiceId);
            if (invoice == null || invoice.Status == InvoiceStatus.Paid) return false;

            var items = await _unitOfWork.Repository<SalesInvoiceItem>().GetAsync(i => i.SalesInvoiceId == invoiceId);
            
            foreach (var item in items)
            {
                var partMaster = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(item.PartMasterId);
                var branchStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(bs => bs.PartMasterId == item.PartMasterId && bs.BranchId == invoice.BranchId);
                var stock = branchStocks.FirstOrDefault();

                if (stock == null)
                    return false;

                // Determine deduction strategy: Reserved first, then Available
                int quantityToDeduct = item.Quantity;
                int reservedDeduction = Math.Min(stock.ReservedQuantity, quantityToDeduct);
                
                stock.ReservedQuantity -= reservedDeduction;
                quantityToDeduct -= reservedDeduction;

                if (quantityToDeduct > 0)
                {
                    if (stock.AvailableQuantity < quantityToDeduct)
                        return false; // Still insufficient total stock
                    
                    stock.AvailableQuantity -= quantityToDeduct;
                }

                // Snapshot WAC to CostAtSale for profit reporting
                item.CostAtSale = partMaster?.WeightedAverageCost ?? 0;
                await _unitOfWork.Repository<SalesInvoiceItem>().UpdateAsync(item);
                
                // Ensure RowVersion is initialized for concurrency control
                if (stock.RowVersion == null || stock.RowVersion.Length == 0)
                {
                    stock.RowVersion = new byte[8];
                }
                
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(stock);

                // Audit Trail
                var transaction = new StockTransaction
                {
                    CompanyId = invoice.CompanyId,
                    BranchId = invoice.BranchId,
                    PartMasterId = item.PartMasterId,
                    SalesInvoiceId = invoiceId,
                    Quantity = -item.Quantity, 
                    Type = TransactionType.Sale, // Updated Enum
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Finalized Sale on Invoice {invoice.InvoiceNumber}. Cost snapshot: {item.CostAtSale}",
                    UnitCost = item.CostAtSale,
                    UnitPrice = item.UnitPrice,
                    CreatedById = 0 // Needs User Context
                };
                await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);
            }

            invoice.Status = InvoiceStatus.Paid;
            invoice.ReservationExpiryDate = null; // Clear expiry upon payment
            await _unitOfWork.Repository<SalesInvoice>().UpdateAsync(invoice);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> ProcessExpiredReservationsAsync()
        {
            var now = DateTime.UtcNow;
            
            // Find invoices with expired reservations and still in Draft status
            var expiredInvoices = await _unitOfWork.Repository<SalesInvoice>().GetAsync(i => 
                i.Status == InvoiceStatus.Draft && 
                i.ReservationExpiryDate.HasValue && 
                i.ReservationExpiryDate <= now);

            foreach (var invoice in expiredInvoices)
            {
                var items = await _unitOfWork.Repository<SalesInvoiceItem>().GetAsync(i => i.SalesInvoiceId == invoice.Id);
                
                foreach (var item in items)
                {
                    var stocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.PartMasterId == item.PartMasterId && s.BranchId == invoice.BranchId);
                    var stock = stocks.FirstOrDefault();
                    
                    if (stock != null && stock.ReservedQuantity >= item.Quantity)
                    {
                        stock.ReservedQuantity -= item.Quantity;
                        stock.AvailableQuantity += item.Quantity;
                        await _unitOfWork.Repository<BranchStock>().UpdateAsync(stock);
                    }
                }

                invoice.Status = InvoiceStatus.Cancelled; // Or a specific 'Expired' status if added
                invoice.Notes += $" | Reservation expired on {now:yyyy-MM-dd HH:mm}";
                await _unitOfWork.Repository<SalesInvoice>().UpdateAsync(invoice);
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<StockTransaction>> GetRecentTransactionsAsync()
        {
            return await _unitOfWork.Repository<StockTransaction>().GetAllAsync();
        }

        public async Task<IEnumerable<ServiceJob>> GetAllJobCardsAsync()
        {
            var jobs = await _unitOfWork.Repository<ServiceJob>()
                .GetAsync(null, includeProperties: "Customer,Vehicle,Branch");
            return jobs.OrderByDescending(j => j.ReportedDate);
        }

        public async Task<ServiceJob> CreateJobCardAsync(ServiceJob jobCard) // Renamed Type
        {
            // Handle Vehicle Input (Text Box Scenario)
            if (jobCard.VehicleId == 0 && !string.IsNullOrEmpty(jobCard.VehicleNumberInput) && jobCard.CustomerId > 0)
            {
                var existingVehicles = await _unitOfWork.Repository<Vehicle>().GetAsync(v => v.VehicleNumber == jobCard.VehicleNumberInput && v.CustomerId == jobCard.CustomerId);
                var vehicle = existingVehicles.FirstOrDefault();

                if (vehicle != null)
                {
                    jobCard.VehicleId = vehicle.Id;
                }
                else
                {
                    // Create new vehicle
                    var newVehicle = new Vehicle
                    {
                        CustomerId = jobCard.CustomerId,
                        VehicleNumber = jobCard.VehicleNumberInput,
                        Model = jobCard.VehicleModelInput ?? "Unknown Model",
                        ChassisNumber = "N/A",
                        EngineNumber = "N/A"
                    };
                    await _unitOfWork.Repository<Vehicle>().AddAsync(newVehicle);
                    await _unitOfWork.CompleteAsync();
                    jobCard.VehicleId = newVehicle.Id;
                }
            }

            jobCard.CompanyId = _tenantService.GetCompanyId() ?? 0;
            jobCard.ReportedDate = DateTime.UtcNow;
            jobCard.Status = ServiceJobStatus.Requested; // Updated Enum
            
            // Generate Protocol Number
            var jobCount = await _unitOfWork.Repository<ServiceJob>().CountAsync(j => true, ignoreQueryFilters: true); 
            jobCard.ProtocolNumber = $"SJ-{jobCount + 1:D5}";

            await _unitOfWork.Repository<ServiceJob>().AddAsync(jobCard); // Updated Repo
            await _unitOfWork.CompleteAsync();
            return jobCard;
        }

        public async Task<bool> ConsumePartsForJobCardAsync(int jobCardId, Dictionary<int, int> partQuantities)
        {
            var jobCard = await _unitOfWork.Repository<ServiceJob>().GetByIdAsync(jobCardId); // Updated Repo
            if (jobCard == null) return false;

            foreach (var kvp in partQuantities)
            {
                int partMasterId = kvp.Key;
                int quantityRequested = kvp.Value;

                var partMaster = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(partMasterId);
                var branchStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(bs => bs.PartMasterId == partMasterId && bs.BranchId == jobCard.BranchId);
                var stock = branchStocks.FirstOrDefault();

                if (stock == null || stock.AvailableQuantity < quantityRequested)
                    return false;

                // Snapshot WAC
                decimal currentCost = partMaster?.WeightedAverageCost ?? 0;

                stock.AvailableQuantity -= quantityRequested;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(stock);

                var jobPart = new ServiceJobItem // Renamed Type
                {
                    ServiceJobId = jobCardId, // Updated Prop
                    PartMasterId = partMasterId,
                    Quantity = quantityRequested,
                    UnitPrice = partMaster?.SellingPrice ?? 0, // Updated Prop
                    CostAtUsage = currentCost
                };
                await _unitOfWork.Repository<ServiceJobItem>().AddAsync(jobPart); // Updated Repo

                var transaction = new StockTransaction
                {
                    CompanyId = jobCard.CompanyId,
                    BranchId = jobCard.BranchId,
                    PartMasterId = partMasterId,
                    ServiceJobId = jobCardId, // Updated Prop
                    Quantity = -quantityRequested,
                    Type = TransactionType.ServiceConsumption, // Updated Enum
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Consumed for Job Card {jobCard.Id}. Cost snapshot: {currentCost}",
                    UnitCost = currentCost, // Added
                    UnitPrice = partMaster?.SellingPrice ?? 0, // Added
                    CreatedById = 0
                };
                await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> ResolveJobCardAsync(int jobCardId, string resolutionDetails)
        {
            var jobCard = await _unitOfWork.Repository<ServiceJob>().GetByIdAsync(jobCardId); // Updated Repo
            if (jobCard == null) return false;

            jobCard.Status = ServiceJobStatus.Completed; // Updated Enum
            jobCard.CompletedDate = DateTime.UtcNow;
            jobCard.WorkDone = resolutionDetails;
            
            await _unitOfWork.Repository<ServiceJob>().UpdateAsync(jobCard); // Updated Repo
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> LogWarrantyReturnAsync(int originalInvoiceId, int partMasterId, int quantity, string reason)
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            var invoice = await _unitOfWork.Repository<SalesInvoice>().GetByIdAsync(originalInvoiceId);
            if (invoice == null) return false;

            // 1. Record Claim
            var claim = new WarrantyClaim
            {
                CompanyId = companyId,
                OriginalInvoiceId = originalInvoiceId,
                PartMasterId = partMasterId,
                Quantity = quantity,
                ClaimDate = DateTime.UtcNow,
                FailureReason = reason,
                Status = "Pending"
            };
            await _unitOfWork.Repository<WarrantyClaim>().AddAsync(claim);

            // 2. Increase Defective Stock
            var branchStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(bs => bs.PartMasterId == partMasterId && bs.BranchId == invoice.BranchId);
            var stock = branchStocks.FirstOrDefault();
            if (stock != null)
            {
                stock.DefectiveQuantity += quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(stock);
            }

            // 3. Audit Trail
            var transaction = new StockTransaction
            {
                CompanyId = companyId,
                BranchId = invoice.BranchId,
                PartMasterId = partMasterId,
                Quantity = quantity, 
                Type = TransactionType.Return, // Updated Enum: Return
                TransactionDate = DateTime.UtcNow,
                Remarks = $"Warranty Return from Invoice {invoice.InvoiceNumber}. NO COST RECALC.",
                UnitCost = 0, // No cost change logic for now
                UnitPrice = 0,
                CreatedById = 0
            };
            await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> PerformWarrantyReplacementAsync(int claimId, int replacementPartMasterId, int quantity)
        {
            var claim = await _unitOfWork.Repository<WarrantyClaim>().GetByIdAsync(claimId);
            if (claim == null) return false;

            var invoice = await _unitOfWork.Repository<SalesInvoice>().GetByIdAsync(claim.OriginalInvoiceId);
            if (invoice == null) return false;

            var branchStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(bs => bs.PartMasterId == replacementPartMasterId && bs.BranchId == invoice.BranchId);
            var stock = branchStocks.FirstOrDefault();

            if (stock == null || stock.AvailableQuantity < quantity)
                return false;

            // Decrease Available Stock for replacement
            stock.AvailableQuantity -= quantity;
            await _unitOfWork.Repository<BranchStock>().UpdateAsync(stock);

            // Audit Trail
            var transaction = new StockTransaction
            {
                CompanyId = invoice.CompanyId,
                BranchId = invoice.BranchId,
                PartMasterId = replacementPartMasterId,
                Quantity = -quantity,
                Type = TransactionType.Adjustment, // Updated Enum: Adjustment
                TransactionDate = DateTime.UtcNow,
                Remarks = $"Warranty Replacement for Claim {claimId}. NO COST RECALC.",
                UnitCost = 0,
                UnitPrice = 0,
                CreatedById = 0
            };
            await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);

            claim.Status = "Completed";
            await _unitOfWork.Repository<WarrantyClaim>().UpdateAsync(claim);

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<Settlement> ProcessSettlementAsync(int invoiceId, decimal amount, string paymentMethod)
        {
            var settlement = new Settlement
            {
                CompanyId = _tenantService.GetCompanyId() ?? 0,
                SalesInvoiceId = invoiceId,
                AmountPaid = amount,
                PaymentMethod = paymentMethod,
                PaymentDate = DateTime.UtcNow,
                ReferenceNumber = $"PAY-{DateTime.UtcNow:yyyyMMdd}-{new Random().Next(1000, 9999)}"
            };

            await _unitOfWork.Repository<Settlement>().AddAsync(settlement);
            await _unitOfWork.CompleteAsync();
            return settlement;
        }

        public async Task<IEnumerable<Settlement>> GetCustomerSettlementsAsync(int customerId)
        {
            return await _unitOfWork.Repository<Settlement>()
                .GetAsync(s => s.SalesInvoice.CustomerId == customerId);
        }
    }
}
