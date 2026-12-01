using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Messaging;

/// <summary>Chooses where a subscription callback executes.</summary>
public enum DfuiMessageDelivery
{
    Caller,
    UiThread
}

/// <summary>A host-local message publisher. Publishing awaits delivery to all current subscriptions.</summary>
public interface IDfuiMessageBus
{
    IDfuiMessageScope CreateScope();
    Task PublishAsync<TMessage>(TMessage message, string? channel = null,
        CancellationToken cancellationToken = default) where TMessage : class;
}

/// <summary>Owns subscriptions for one activation of a page, ViewModel, or module.</summary>
public interface IDfuiMessageScope : IDisposable
{
    void Subscribe<TMessage>(Action<TMessage> handler, string? channel = null,
        DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where TMessage : class;
    void SubscribeAsync<TMessage>(Func<TMessage, CancellationToken, Task> handler, string? channel = null,
        DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where TMessage : class;
}

public static class DfuiMessagingRegistration
{
    /// <summary>Registers one messenger and bus per service provider. Repeated registrations are safe.</summary>
    public static IServiceCollection AddDfuiMessaging(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddLogging();
        services.TryAddSingleton<IDfuiDispatcher, DfuiDispatcher>();
        services.TryAddSingleton<IMessenger>(_ => new WeakReferenceMessenger());
        services.TryAddSingleton<IDfuiMessageBus, DfuiMessageBus>();
        return services;
    }
}

internal sealed class DfuiMessageBus(IMessenger messenger, IDfuiDispatcher dispatcher,
    ILogger<DfuiMessageBus> logger) : IDfuiMessageBus, IDisposable
{
    private readonly IMessenger _messenger = messenger;
    private readonly IDfuiDispatcher _dispatcher = dispatcher;
    private readonly ILogger<DfuiMessageBus> _logger = logger;
    private int _disposed;
    private bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    public IDfuiMessageScope CreateScope()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        return new Scope(this);
    }

    public async Task PublishAsync<TMessage>(TMessage message, string? channel = null,
        CancellationToken cancellationToken = default) where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var envelope = new Envelope<TMessage>(message, cancellationToken);
        _messenger.Send(envelope, channel ?? string.Empty);
        await Task.WhenAll(envelope.Deliveries).ConfigureAwait(false);
    }

    public void Dispose() => Interlocked.Exchange(ref _disposed, 1);

    private sealed record Envelope<TMessage>(TMessage Message, CancellationToken CancellationToken) where TMessage : class
    {
        public List<Task> Deliveries { get; } = [];
    }

    private sealed class Scope(DfuiMessageBus owner) : IDfuiMessageScope
    {
        private readonly object _gate = new();
        private List<IDisposable>? _subscriptions = [];

        public void Subscribe<TMessage>(Action<TMessage> handler, string? channel = null,
            DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where TMessage : class
        {
            ArgumentNullException.ThrowIfNull(handler);
            SubscribeAsync<TMessage>((message, _) =>
            {
                handler(message);
                return Task.CompletedTask;
            }, channel, delivery);
        }

        public void SubscribeAsync<TMessage>(Func<TMessage, CancellationToken, Task> handler, string? channel = null,
            DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where TMessage : class
        {
            ArgumentNullException.ThrowIfNull(handler);
            if (!Enum.IsDefined(delivery))
                throw new ArgumentOutOfRangeException(nameof(delivery));
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_subscriptions is null || owner.IsDisposed, this);
                var subscription = new Subscription<TMessage>(owner, handler, delivery);
                owner.Register(subscription, channel ?? string.Empty);
                _subscriptions.Add(subscription);
            }
        }

        public void Dispose()
        {
            List<IDisposable>? subscriptions;
            lock (_gate)
            {
                subscriptions = _subscriptions;
                _subscriptions = null;
            }
            if (subscriptions is not null)
                foreach (var subscription in subscriptions)
                    subscription.Dispose();
        }
    }

    private void Register<TMessage>(Subscription<TMessage> subscription, string channel) where TMessage : class =>
        _messenger.Register<Subscription<TMessage>, Envelope<TMessage>, string>(subscription, channel,
            static (recipient, envelope) => envelope.Deliveries.Add(recipient.DeliverAsync(envelope)));

    private sealed class Subscription<TMessage>(DfuiMessageBus owner, Func<TMessage, CancellationToken, Task> handler,
        DfuiMessageDelivery delivery) : IDisposable where TMessage : class
    {
        private int _disposed;

        public async Task DeliverAsync(Envelope<TMessage> envelope)
        {
            try
            {
                if (delivery == DfuiMessageDelivery.UiThread)
                    await owner._dispatcher.EnqueueAsync(() => DeliverAsyncCore(envelope)).ConfigureAwait(false);
                else
                    await DeliverAsyncCore(envelope).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception error)
            {
                owner._logger.LogError(error, "DFUI message delivery failed for {MessageType}", typeof(TMessage).FullName);
                throw;
            }
        }

        private Task DeliverAsyncCore(Envelope<TMessage> envelope)
        {
            if (Volatile.Read(ref _disposed) != 0 || owner.IsDisposed)
                return Task.CompletedTask;
            envelope.CancellationToken.ThrowIfCancellationRequested();
            return handler(envelope.Message, envelope.CancellationToken);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner._messenger.UnregisterAll(this);
        }
    }
}
