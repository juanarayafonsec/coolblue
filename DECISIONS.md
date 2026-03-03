## Decision Architecture ##
### Hey there! ###

I decided to use Polly to retry the delivery of the message to the Notification API three times. If it still fails, it will log an error and continue with the next order in the list. I know this might not be optimal, but for the test I believe it is acceptable.

I also added a circuit breaker so that if the API is down for a while, it won’t keep retrying continuously. Instead, it will wait before attempting again and proceed with the rest of the process.

I also applied other changes, such as making the code asynchronous, since it was previously synchronous, even for HTTP calls and database connections.

Following Hexagonal Architecture principles, I decided to place all external concerns (infrastructure) inside the Notification Adapter, avoiding any impact on the Port or anywhere the Port is injected.

The method `CanBeCompleted` was implemented inside the `Order` entity, following Hexagonal Architecture principles, since it represents business logic (a business rule). As part of this method, idempotency was taken into consideration by checking whether the order was already completed, not just validating the business rules (e.g., 6 months old and all lines delivered).

I also changed the Port methods to be asynchronous, since this improves scalability and avoids issues when communicating with external systems such as databases and APIs.

I enforced the rule "An order cannot be completed if it cannot be notified" by calling the complete order method only after the notification succeeds. If the notification fails, it throws an exception and skips the order completion process.

To improve production observability, I implemented `ILogger` in the `OrderCompletionUseCase`.

I also added two new unit tests: one to check for null orders retrieved from the database, and another to validate that the flow continues even if there is a failure while processing one order.
