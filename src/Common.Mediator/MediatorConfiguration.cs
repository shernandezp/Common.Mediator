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

using System.Reflection;

namespace Common.Mediator;

public sealed class MediatorConfiguration
{
    internal Assembly? Assembly { get; private set; }
    internal List<(Type ServiceType, Type ImplementationType)> Behaviors { get; } = [];

    public MediatorConfiguration RegisterServicesFromAssembly(Assembly assembly)
    {
        Assembly = assembly;
        return this;
    }

    public MediatorConfiguration AddBehavior(Type serviceType, Type implementationType)
    {
        Behaviors.Add((serviceType, implementationType));
        return this;
    }
}
