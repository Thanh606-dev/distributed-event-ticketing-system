

\# EventBooking - System Architecture



\## 1. Overview



EventBooking is a distributed event ticketing system

built with C# and .NET 10.



The system supports asynchronous ticket booking,

independent services, and containerized deployment.



\## 2. System Components



\### EventBooking.Api

\- ASP.NET Core Minimal API.

\- Event and ticket management.

\- Booking request submission.

\- Booking status and history queries.



\### EventBooking.Gateway

\- YARP reverse proxy.

\- Central entry point for clients.

\- Request routing and load balancing.



\### EventBooking.Worker

\- .NET Worker Service.

\- Consumes booking messages from RabbitMQ.

\- Validates ticket availability.

\- Updates booking status.



\### EventBooking.Client

\- .NET Console Application.

\- Communicates with the system through the gateway.



\### EventBooking.Tests

\- Unit and integration tests.



\## 3. Infrastructure



\- SQL Server for persistent data storage.

\- Entity Framework Core for database access.

\- RabbitMQ for asynchronous communication.

\- Docker for service containerization.

\- Docker Compose for system orchestration.



\## 4. Asynchronous Booking Workflow



1\. Client submits a booking request.

2\. Gateway forwards the request to the Ticket API.

3\. API creates a booking with Pending status.

4\. API publishes a booking message to RabbitMQ.

5\. Booking Worker consumes the message.

6\. Worker checks ticket availability.

7\. Worker updates the booking to Confirmed or Rejected.

8\. Client queries the booking status through the API.



\## 5. Booking States



\- Pending: Waiting for processing.

\- Confirmed: Booking completed successfully.

\- Rejected: Booking could not be completed.



\## 6. Deployment Principles



\- Each service runs independently.

\- Each executable .NET service has its own Dockerfile.

\- Services communicate using Docker service names.

\- Configuration is externalized.

\- Sensitive information is excluded from source control.

\- Logging supports distributed workflow monitoring.

\- Services support recovery from temporary failures.



\## 7. Reliability Considerations



\- Prevent ticket overselling using database transactions

&#x20; and atomic inventory updates.

\- Acknowledge messages after successful processing.

\- Handle duplicate message delivery safely.

\- Address consistency between database writes

&#x20; and message publication.

\- Test service failures and recovery.



\## 8. Architecture Diagram



```mermaid

flowchart TD

&#x20;   Client --> Gateway

&#x20;   Gateway --> API1\[Ticket API Instance 1]

&#x20;   Gateway --> API2\[Ticket API Instance 2]

&#x20;   API1 --> RabbitMQ

&#x20;   API2 --> RabbitMQ

&#x20;   API1 --> Database\[(SQL Server)]

&#x20;   API2 --> Database

&#x20;   RabbitMQ --> Worker\[Booking Worker]

&#x20;   Worker --> Database

```



