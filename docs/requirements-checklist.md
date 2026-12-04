

\# EventBooking - Requirements Checklist



\## 1. General Technical Requirements



\- \[x] C# programming language

\- \[x] .NET 10 SDK configuration

\- \[ ] ASP.NET Core Minimal API

\- \[ ] Console App or Web App client

\- \[ ] Distributed communication middleware

\- \[ ] Database integration

\- \[x] Git source control

\- \[ ] Independently running services

\- \[ ] Dockerfile for each .NET service

\- \[ ] Docker Compose configuration

\- \[ ] Docker network and service discovery by name

\- \[ ] Externalized environment configuration

\- \[ ] Logging across services

\- \[ ] Service recovery and fault tolerance



\## 2. Event Ticketing Requirements



\- \[ ] Event management

\- \[ ] Ticket management

\- \[ ] Asynchronous booking with RabbitMQ

\- \[ ] Initial booking status: Pending

\- \[ ] Booking Worker

\- \[ ] Confirmed and Rejected booking states

\- \[ ] Booking status lookup

\- \[ ] Booking history by user



\## 3. Project Deliverables



\- \[ ] Complete source code on GitHub

\- \[ ] Meaningful Git commit history

\- \[ ] Installation and deployment guide

\- \[ ] System architecture diagram

\- \[ ] Project report

\- \[ ] Live system demonstration



\## 4. Optional Enhancements



\- \[ ] Retry mechanism

\- \[ ] Dead-letter queue

\- \[ ] Idempotent consumer

\- \[ ] Correlation ID

\- \[ ] Health checks

\- \[ ] Structured logging

\- \[ ] Authentication and authorization

\- \[ ] Additional statistics or audit service



\## 5. Development Principles



\- Complete mandatory requirements first.

\- Keep services independently deployable.

\- Use meaningful incremental commits.

\- Build and test implemented features before pushing.

\- Never commit passwords or secrets.

\- Maintain documentation throughout development.



