using Demo.DAL.Models;

namespace Demo.DAL.Interfaces;

public interface IOrderRepository : IDbRepository
{
    Task<OrderModel[]> Insert(OrderModel[] models, CancellationToken token);

    Task<(long TotalCount, OrderModel[] Models)> Select(QueryOrderModel query, CancellationToken token);

    Task<OrderModel[]> GetByUserId(long userId, CancellationToken token);

    Task Delete(long[] ids, CancellationToken token);
}
