# Changelog

All notable changes to this project will be documented in this file.

## [0.0.1] - 2026-02-18

### Added
- Mediator pattern implementation with compiled expression tree dispatch
- `IRequest<TResult>` / `IRequest` request abstractions
- `ICommand<TResult>` / `IQuery<TResult>` CQRS marker interfaces
- `IRequestHandler<TRequest, TResult>` with void handler support via `Unit`
- `INotification` / `INotificationHandler<T>` for pub/sub notifications
- `IPipelineBehavior<TInput, TOutput>` middleware pipeline
- `ISender` / `IPublisher` dispatcher interfaces
- `MediatorDispatcher` with cached compiled expression delegates
- `ServiceCollectionExtensions.AddMediator` with assembly scanning and behavior registration
- 38 unit tests covering dispatcher, pipeline, configuration, registration, and Unit struct
