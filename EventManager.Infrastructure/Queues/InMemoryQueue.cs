using EventManager.Application.Services.Interfaces;
using EventManager.Domain.Models;
using System.Threading.Channels;

namespace EventManager.Infrastructure.Queues;

public class InMemoryQueue<TEntity>() : IQueue<TEntity> where TEntity : BaseEntity
{
    private readonly Channel<TEntity> _channel = Channel.CreateUnbounded<TEntity>();

    public ValueTask EnqueueAsync(TEntity entity, CancellationToken cancellationToken = default)
        => _channel.Writer.WriteAsync(entity, cancellationToken);

    public IAsyncEnumerable<TEntity> ReadAllAsync(CancellationToken cancellationToken = default)
        => _channel.Reader.ReadAllAsync(cancellationToken);

    public ValueTask<TEntity?> ReadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return _channel.Reader.TryRead(out var entity)
            ? ValueTask.FromResult<TEntity?>(entity)
            : ValueTask.FromResult<TEntity?>(null);
    }
}
