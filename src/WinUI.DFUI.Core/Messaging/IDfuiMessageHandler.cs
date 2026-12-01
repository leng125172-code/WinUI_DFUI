using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace WinUI.DFUI.Messaging;

/// <summary>A DI-created handler. Each delivery owns a new asynchronous dependency scope.</summary>
public interface IDfuiMessageHandler<in TMessage> where TMessage : class
{
    Task HandleAsync(TMessage message, CancellationToken cancellationToken);
}

public static class DfuiMessageHandlerRegistration
{
    /// <summary>Registers a host-lifetime subscription activated by Host.StartAsync.</summary>
    public static IServiceCollection AddDfuiMessageHandler<TMessage, THandler>(this IServiceCollection services,
        string? channel = null, DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller)
        where TMessage : class where THandler : class, IDfuiMessageHandler<TMessage>
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!Enum.IsDefined(delivery))
            throw new ArgumentOutOfRangeException(nameof(delivery));
        string key = channel ?? string.Empty;
        var previous = services.Select(item => item.ImplementationInstance)
            .OfType<HandlerRegistration<TMessage, THandler>>().FirstOrDefault(item => item.Channel == key);
        if (previous is not null)
        {
            if (previous.Delivery != delivery)
                throw new InvalidOperationException("A message handler registration cannot have conflicting delivery modes.");
            return services;
        }

        services.AddDfuiMessaging();
        services.TryAddTransient<THandler>();
        services.AddSingleton<IMessageHandlerRegistration>(new HandlerRegistration<TMessage, THandler>(key, delivery));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DfuiMessageHandlerService>());
        return services;
    }

    private sealed record HandlerRegistration<TMessage, THandler>(string Channel, DfuiMessageDelivery Delivery)
        : IMessageHandlerRegistration where TMessage : class where THandler : class, IDfuiMessageHandler<TMessage>
    {
        public void Attach(IDfuiMessageScope scope, IServiceScopeFactory services, DfuiMessageHandlerService lifetime) =>
            scope.SubscribeAsync<TMessage>((message, cancellation) => lifetime.DeliverAsync(async token =>
            {
                var dependencies = services.CreateAsyncScope();
                await using (dependencies.ConfigureAwait(false))
                {
                    var handler = dependencies.ServiceProvider.GetRequiredService<THandler>();
                    await handler.HandleAsync(message, token).ConfigureAwait(false);
                }
            }, cancellation), Channel, Delivery);
    }
}

internal interface IMessageHandlerRegistration
{
    void Attach(IDfuiMessageScope scope, IServiceScopeFactory services, DfuiMessageHandlerService lifetime);
}

internal sealed class DfuiMessageHandlerService(IDfuiMessageBus messages, IServiceScopeFactory services,
    IEnumerable<IMessageHandlerRegistration> registrations) : IHostedService, IDisposable
{
    private readonly object _gate = new();
    private readonly HashSet<Task> _running = [];
    private readonly CancellationTokenSource _stopping = new();
    private IDfuiMessageScope? _scope;
    private bool _accepting;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_scope is not null)
                return Task.CompletedTask;
            if (_stopping.IsCancellationRequested)
                throw new InvalidOperationException("A stopped handler service cannot be restarted.");
            var scope = messages.CreateScope();
            try
            {
                foreach (var registration in registrations)
                    registration.Attach(scope, services, this);
                _scope = scope;
                _accepting = true;
            }
            catch
            {
                scope.Dispose();
                throw;
            }
        }
        return Task.CompletedTask;
    }

    internal async Task DeliverAsync(Func<CancellationToken, Task> handle, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            if (!_accepting)
                return;
            _running.Add(completion.Task);
        }
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stopping.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            await handle(cancellation.Token).ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
            {
                _running.Remove(completion.Task);
                completion.TrySetResult();
            }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        Task[] running;
        lock (_gate)
        {
            _accepting = false;
            _scope?.Dispose();
            _scope = null;
            running = [.. _running];
        }
        try { _stopping.Cancel(); }
        finally { await Task.WhenAll(running).WaitAsync(cancellationToken).ConfigureAwait(false); }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _accepting = false;
            _scope?.Dispose();
            _scope = null;
        }
        _stopping.Cancel();
        // Deliveries can still finish after a host's shutdown deadline expires.
        // Keep the source available to their linked tokens until it is collected.
    }
}
