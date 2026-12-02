using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Phiếu thu thanh toán công nợ Khách hàng.
/// </summary>
public interface ICustomerDebtPaymentRepository
{
    CustomerDebtPayment? GetById(int paymentId, IUnitOfWork? uow = null);
    CustomerDebtPayment? GetByCode(string paymentCode, IUnitOfWork? uow = null);
    IReadOnlyList<CustomerDebtPayment> Search(
        int? customerId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? status = null,
        IUnitOfWork? uow = null);

    int Insert(CustomerDebtPayment payment, IUnitOfWork? uow = null);
    void Update(CustomerDebtPayment payment, IUnitOfWork? uow = null);
}
