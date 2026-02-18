// Copyright (c) 2026 Sergio Hernandez. All rights reserved.
//
//  Licensed under the Apache License, Version 2.0 (the "License").
//  You may not use this file except in compliance with the License.
//  You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
//  Unless required by applicable law or agreed to in writing, software
//  distributed under the License is distributed on an "AS IS" BASIS,
//  WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
//  See the License for the specific language governing permissions and
//  limitations under the License.
//

using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Common.Mediator;

/// <summary>
/// Mediator implementation for sending requests and publishing notifications.
/// Utilizes dependency injection to resolve handlers and pipeline behaviors.
/// </summary>
public class MediatorDispatcher(IServiceProvider provider) : ISender, IPublisher
{
    private readonly IServiceProvider _provider = provider;

    private static readonly ConcurrentDictionary<(Type RequestType, Type ResultType), RequestHandlerDescriptor> _descriptorCache = new();

    /// <summary>
    /// Sends the specified request asynchronously.
    /// </summary>
    /// <param name="request">The request to be sent. Cannot be <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests. The default value is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task Send(IRequest request, CancellationToken cancellationToken = default)
    {
        await Send<Unit>(request, cancellationToken);
    }

    /// <summary>
    /// Sends a request to the appropriate handler and returns the result.
    /// </summary>
    /// <remarks>This method resolves the appropriate handler for the given request type and executes it.  If
    /// any pipeline behaviors are registered, they are executed in reverse order before invoking the handler.</remarks>
    /// <typeparam name="TResult">The type of the result returned by the handler.</typeparam>
    /// <param name="request">The request to be processed. Must implement <see cref="IRequest{TResult}"/>.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests. The default value is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the response of type <typeparamref
    /// name="TResult"/>.</returns>
    public async Task<TResult> Send<TResult>(IRequest<TResult> request, CancellationToken cancellationToken = default)
    {
        var requestType = request.GetType();
        var descriptor = _descriptorCache.GetOrAdd((requestType, typeof(TResult)), static key =>
        {
            var handlerType = typeof(IRequestHandler<,>).MakeGenericType(key.RequestType, key.ResultType);
            var behaviorType = typeof(IPipelineBehavior<,>).MakeGenericType(key.RequestType, key.ResultType);

            var handlerInvoker = BuildHandlerInvoker<TResult>(handlerType, key.RequestType);
            var behaviorInvoker = BuildBehaviorInvoker<TResult>(behaviorType, key.RequestType);

            return new RequestHandlerDescriptor(handlerType, behaviorType, handlerInvoker, behaviorInvoker);
        });

        var handler = _provider.GetRequiredService(descriptor.HandlerType);
        var handlerInvoker = descriptor.GetHandlerInvoker<TResult>();
        var behaviorInvoker = descriptor.GetBehaviorInvoker<TResult>();

        Func<Task<TResult>> handlerDelegate = () =>
            handlerInvoker(handler, request, cancellationToken);

        foreach (var behavior in _provider.GetServices(descriptor.BehaviorType).Reverse())
        {
            var next = handlerDelegate;
            var b = behavior;
            handlerDelegate = () =>
                behaviorInvoker(b!, request, next, cancellationToken);
        }

        return await handlerDelegate();
    }

    /// <summary>
    /// Publishes a notification to all registered notification handlers.
    /// Handlers are executed sequentially; if a handler throws, subsequent handlers will not run.
    /// </summary>
    /// <typeparam name="TNotification">The type of the notification.</typeparam>
    /// <param name="notification">The notification instance.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
        where TNotification : INotification
    {
        var handlers = _provider.GetServices<INotificationHandler<TNotification>>();
        foreach (var handler in handlers)
        {
            await handler.Handle(notification, cancellationToken);
        }
    }

    /// <summary>
    /// Builds a compiled delegate that invokes IRequestHandler&lt;TRequest, TResult&gt;.Handle
    /// without MethodInfo.Invoke or dynamic dispatch.
    /// </summary>
    private static Func<object, object, CancellationToken, Task<TResult>> BuildHandlerInvoker<TResult>(Type handlerType, Type requestType)
    {
        var handleMethod = handlerType.GetMethod("Handle", [requestType, typeof(CancellationToken)])
            ?? throw new InvalidOperationException($"Handler for {handlerType.Name} does not implement required Handle method.");

        // Parameters: (object handler, object request, CancellationToken ct)
        var handlerParam = Expression.Parameter(typeof(object), "handler");
        var requestParam = Expression.Parameter(typeof(object), "request");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        // ((HandlerType)handler).Handle((RequestType)request, ct)
        var call = Expression.Call(
            Expression.Convert(handlerParam, handlerType),
            handleMethod,
            Expression.Convert(requestParam, requestType),
            ctParam);

        return Expression.Lambda<Func<object, object, CancellationToken, Task<TResult>>>(
            call, handlerParam, requestParam, ctParam).Compile();
    }

    /// <summary>
    /// Builds a compiled delegate that invokes IPipelineBehavior&lt;TRequest, TResult&gt;.HandleAsync
    /// without dynamic dispatch.
    /// </summary>
    private static Func<object, object, Func<Task<TResult>>, CancellationToken, Task<TResult>> BuildBehaviorInvoker<TResult>(Type behaviorType, Type requestType)
    {
        var handleAsyncMethod = behaviorType.GetMethod("HandleAsync")
            ?? throw new InvalidOperationException($"Behavior {behaviorType.Name} does not implement HandleAsync.");

        // Parameters: (object behavior, object request, Func<Task<TResult>> next, CancellationToken ct)
        var behaviorParam = Expression.Parameter(typeof(object), "behavior");
        var requestParam = Expression.Parameter(typeof(object), "request");
        var nextParam = Expression.Parameter(typeof(Func<Task<TResult>>), "next");
        var ctParam = Expression.Parameter(typeof(CancellationToken), "ct");

        // ((BehaviorType)behavior).HandleAsync((RequestType)request, next, ct)
        var call = Expression.Call(
            Expression.Convert(behaviorParam, behaviorType),
            handleAsyncMethod,
            Expression.Convert(requestParam, requestType),
            nextParam,
            ctParam);

        return Expression.Lambda<Func<object, object, Func<Task<TResult>>, CancellationToken, Task<TResult>>>(
            call, behaviorParam, requestParam, nextParam, ctParam).Compile();
    }

    private sealed record RequestHandlerDescriptor(
        Type HandlerType,
        Type BehaviorType,
        Delegate HandlerInvoker,
        Delegate BehaviorInvoker)
    {
        public Func<object, object, CancellationToken, Task<TResult>> GetHandlerInvoker<TResult>()
            => (Func<object, object, CancellationToken, Task<TResult>>)HandlerInvoker;

        public Func<object, object, Func<Task<TResult>>, CancellationToken, Task<TResult>> GetBehaviorInvoker<TResult>()
            => (Func<object, object, Func<Task<TResult>>, CancellationToken, Task<TResult>>)BehaviorInvoker;
    }
}
