using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;

namespace Pharmacy.Inventory.Repositories;

public interface INhaCungCapRepo
{
    NhaCungCap? GetById(int nhaCungCapId, IUnitOfWork? uow = null);
    NhaCungCap? GetByCode(string maNCC, IUnitOfWork? uow = null);
    IReadOnlyList<NhaCungCap> GetAll(string? keyword = null, bool includeInactive = false, IUnitOfWork? uow = null);
    int Add(NhaCungCap nhaCungCap, IUnitOfWork? uow = null);
    void Update(NhaCungCap nhaCungCap, IUnitOfWork? uow = null);
}
