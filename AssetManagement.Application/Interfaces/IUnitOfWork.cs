using System;
using System.Threading.Tasks;

namespace AssetManagement.Application.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IGenericRepository<T> Repository<T>() where T : Domain.Entities.BaseEntity;
        Task<int> CompleteAsync();
    }
}

