using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface ISalesAndServiceService
    {
        // Customer Management
        Task<Customer> CreateCustomerAsync(Customer customer);
        Task<IEnumerable<Customer>> GetAllCustomersAsync();
        
        // Sales Management
        Task<SalesInvoice> CreateSalesInvoiceAsync(SalesInvoice invoice);
        Task<SalesInvoice?> GetInvoiceByIdAsync(int id);
        
        // Operations & Stock Control
        Task<bool> ReservePartsForInvoiceAsync(int invoiceId, Dictionary<int, int> partQuantities);
        Task<bool> FinalizeInvoiceAndDecreaseStockAsync(int invoiceId);
        Task<bool> ProcessExpiredReservationsAsync();
        Task<IEnumerable<StockTransaction>> GetRecentTransactionsAsync();

        // Job Card & Service
        Task<ServiceJobCard> CreateJobCardAsync(ServiceJobCard jobCard);
        Task<bool> ConsumePartsForJobCardAsync(int jobCardId, Dictionary<int, int> partQuantities);
        Task<bool> ResolveJobCardAsync(int jobCardId, string resolutionDetails);

        // Warranty & Defective Parts
        Task<bool> LogWarrantyReturnAsync(int originalInvoiceId, int partMasterId, int quantity, string reason);
        Task<bool> PerformWarrantyReplacementAsync(int claimId, int replacementPartMasterId, int quantity);

        // Financials
        Task<Settlement> ProcessSettlementAsync(int invoiceId, decimal amount, string paymentMethod);
        Task<IEnumerable<Settlement>> GetCustomerSettlementsAsync(int customerId);
    }
}
