using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface ILeasingService
    {
        // Client Management
        Task<Client> CreateClientAsync(Client client);
        Task<IEnumerable<Client>> GetAllClientsAsync();
        
        // Contract Management
        Task<ServiceAgreement> CreateAgreementAsync(ServiceAgreement agreement);
        Task<ServiceAgreement?> GetAgreementByIdAsync(int id);
        
        // Operations
        Task<bool> ReserveAssetsForContractAsync(int agreementId, Dictionary<int, int> categoryQuantities);
        Task<bool> DispatchAssetAsync(int assetId, int agreementId, int? siteId);
        Task<bool> AcknowledgeReturnAsync(int assetId, AssetCondition condition, string comments);
        Task<bool> AcknowledgeDispatchAsync(int dispatchId, DateTime acknowledgedDate);
        Task<IEnumerable<AssetDispatch>> GetPendingDispatchesAsync();

        // Service & Maintenance
        Task<ServiceTicket> CreateServiceTicketAsync(ServiceTicket ticket);
        Task<bool> PerformAssetSwapAsync(int ticketId, int replacementAssetId, string reason);
        Task<bool> ResolveServiceTicketAsync(int ticketId, string resolutionDetails);

        // Refurbishment
        Task<bool> RecordRefurbishmentAsync(RefurbishmentRecord record);

        // Billing
        Task<LeaseInvoice> GenerateMonthlyInvoiceAsync(int agreementId, DateTime month);
        Task<IEnumerable<LeaseInvoice>> GetClientInvoicesAsync(int clientId);
    }
}
