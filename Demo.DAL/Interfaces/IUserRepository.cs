using Demo.DAL.Models;

namespace Demo.DAL.Interfaces;

public interface IUserRepository : IDbRepository
{
    Task<UserModel[]> Insert(UserModel[] models, long? userId, CancellationToken token);

    Task<(long TotalCount, UserModel[] Models)> Select(QueryUserModel query, CancellationToken token);

    Task Update(UserModel[] models, long? userId, CancellationToken token);

    Task Delete(long[] ids, CancellationToken token);

    Task<UserModel[]> GetActiveUsers(CancellationToken token);

    Task<UserModel[]> SearchByEmail(string email, CancellationToken token);
}
