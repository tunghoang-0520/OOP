namespace Pharmacy.Shared.Contracts;

/// <summary>
/// Hợp đồng quản lý giao dịch ACID dùng chung xuyên phân hệ TV1 ↔ TV2.
/// Không lộ chi tiết SqlConnection/SqlTransaction ra tầng nghiệp vụ.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    bool HasActiveTransaction { get; }

    void BeginTransaction();
    void Commit();
    void Rollback();
}

/// <summary>
/// Optional post-commit hook contract for deferring domain event publication until an ACID transaction commits.
/// </summary>
public interface IPostCommitHookRegistrar
{
    void RegisterAfterCommit(Action callback);
}
