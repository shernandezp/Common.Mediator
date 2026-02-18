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

using Microsoft.Extensions.DependencyInjection;

namespace Common.Mediator;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMediator(this IServiceCollection services, Action<MediatorConfiguration> configure)
    {
        var config = new MediatorConfiguration();
        configure(config);

        // Register Mediator as ISender and IPublisher
        services.AddScoped<ISender, MediatorDispatcher>();
        services.AddScoped<IPublisher, MediatorDispatcher>();

        // Register pipeline behaviors
        foreach (var (serviceType, implementationType) in config.Behaviors)
        {
            services.AddScoped(serviceType, implementationType);
        }

        // Register all IRequestHandler<,> and INotificationHandler<> implementations from assembly
        if (config.Assembly is { } assembly)
        {
            var types = assembly.GetTypes()
                .Where(t => !t.IsAbstract && !t.IsInterface);

            var requestHandlerType = typeof(IRequestHandler<,>);
            var notificationHandlerType = typeof(INotificationHandler<>);

            foreach (var type in types)
            {
                foreach (var iface in type.GetInterfaces()
                    .Where(i => i.IsGenericType))
                {
                    var genericDef = iface.GetGenericTypeDefinition();
                    if (genericDef == requestHandlerType || genericDef == notificationHandlerType)
                    {
                        services.AddScoped(iface, type);
                    }
                }
            }
        }

        return services;
    }
}
