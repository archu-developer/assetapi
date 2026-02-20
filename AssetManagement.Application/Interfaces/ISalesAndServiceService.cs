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
        Task<Customer> GetCustomerByIdAsync(int id);
        Task<bool> UpdateCustomerAsync(Customer customer);
        Task<bool> DeleteCustomerAsync(int id);
        
        // Sales Management
        Task<SalesInvoice> CreateSalesInvoiceAsync(SalesInvoice invoice);
        Task<IEnumerable<SalesInvoice>> GetAllInvoicesAsync();
        Task<SalesInvoice?> GetInvoiceByIdAsync(int id);
        
        // Operations & Stock Control
        Task<bool> ReservePartsForInvoiceAsync(int invoiceId, Dictionary<int, int> partQuantities);
        Task<bool> FinalizeInvoiceAndDecreaseStockAsync(int invoiceId);
        Task<bool> ProcessExpiredReservationsAsync();
        Task<IEnumerable<StockTransaction>> GetRecentTransactionsAsync();

        // Job Card & Service
        Task<IEnumerable<ServiceJob>> GetAllJobCardsAsync();
        Task<ServiceJob> CreateJobCardAsync(ServiceJob jobCard);
        Task<bool> ConsumePartsForJobCardAsync(int jobId, Dictionary<int, int> partQuantities);
        Task<bool> ResolveJobCardAsync(int jobId, string resolutionDetails);

        // Warranty & Defective Parts
        Task<bool> LogWarrantyReturnAsync(int originalInvoiceId, int partMasterId, int quantity, string reason);
        Task<bool> PerformWarrantyReplacementAsync(int claimId, int replacementPartMasterId, int quantity);

        // Financials
        Task<Settlement> ProcessSettlementAsync(int invoiceId, decimal amount, string paymentMethod);
        Task<IEnumerable<Settlement>> GetCustomerSettlementsAsync(int customerId);
    }
}
